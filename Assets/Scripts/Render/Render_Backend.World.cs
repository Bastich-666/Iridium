// --------------------------------------------------------------------------------------------------------------
// Object draws in the game world (refactor Phase 5 step 2): each object's own renderers.
//
// While an object renders, the sprite frames it adds are marked as its own (App.Render_Owned, Sprite.s_owner).
// The backend still draws every quad on the screen as before. The quads an object owns are drawn a second time
// by MeshRenderers that are children of the object's GameObject, on the World layer, so the object is seen where
// it stands in the game world (the Scene view now; the Game view once everything in play draws this way).
//
// Each quad corner goes from JEng space (the draw's world matrix, pixels about the screen centre) to its screen
// position, then into the world at the object's depth (Game_World.From_Screen): the world camera sees it exactly
// where the screen draw put it. Same material, shader state and sorting order as the screen draw, with _World = 1
// so the shader keeps the real depth and works out the C++ pixel position from where the camera sees it.
//
// The effects App draws and the background have their own looks (Effect_Looks). Tile layers are in the world
// through the level's world copy (Level_Tile_Layer). The tile layer glow outlines, drawn on the screen from their
// glow buffers, are drawn again here under "Iridium Glow" (Draw_Glow_World).
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium
{
	public static partial class Render_Backend
	{
		public static int s_world_draws;		// renderers used this frame
		public static int s_world_quads;		// quads they hold

		class World_Slot
		{
			public Transform             transform;
			public MeshFilter            filter;
			public MeshRenderer          renderer;
			public MaterialPropertyBlock props;
			public Mesh                  mesh;
		}

		class World_Owner
		{
			public Object           owner;
			public List<World_Slot> slots = new List<World_Slot>();
			public int              used;
			public int              frame = -1;
			public bool             shown;			// in s_world_shown
		}

		static readonly int ID_World       = Shader.PropertyToID( "_World" );
		static readonly int ID_ShadowDepth = Shader.PropertyToID( "_ShadowDepth" );

		static Object[]                        s_quad_owners = new Object[ 16384 ];
		static Dictionary<Object, World_Owner> s_world_owners = new Dictionary<Object, World_Owner>();
		static List<World_Owner>               s_world_shown  = new List<World_Owner>();	// with slots enabled
		static List<World_Owner>               s_world_keep   = new List<World_Owner>();
		static List<Object>                    s_world_gone   = new List<Object>();
		static Vector3[]                       s_jtemp        = new Vector3[ 4096 ];	// corners in JEng space

		// ----------------------------------------------------------------------------------------------------------
		// The owners of a draw's quads, from the sprite's frames (quad n is frame n); true if any has one
		static bool Snapshot_Owners( Sprite spr, int quads, int first )
		{
			if( spr.m_owners == null )
				return( false );

			if( first + quads > s_quad_owners.Length )
				Array.Resize( ref s_quad_owners, Mathf.NextPowerOfTwo( first + quads ) );

			bool any = false;
			int  n   = Math.Min( quads, spr.m_owners.Length );

			for( int i=0; i<n; i++ )
			{
				Object o = spr.m_owners[ i ];

				s_quad_owners[ first + i ] = o;

				if( (object)o != null )
					any = true;
			}

			for( int i=n; i<quads; i++ )
				s_quad_owners[ first + i ] = null;

			return( any );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Begin_World()
		{
			s_world_draws = 0;
			s_world_quads = 0;
			s_world_glows = 0;
			s_glow_used   = 0;
		}

		// Hide what was drawn last frame and not this one
		static void End_World()
		{
			End_Glow_World();

			s_world_keep.Clear();

			foreach( World_Owner wo in s_world_shown )
			{
				int used = (wo.frame == s_frame) ? wo.used : 0;

				for( int i=used; i<wo.slots.Count; i++ )
				{
					World_Slot s = wo.slots[ i ];

					if( (s.renderer != null) && s.renderer.enabled )
						s.renderer.enabled = false;
				}

				if( used > 0 )
					s_world_keep.Add( wo );
				else
					wo.shown = false;
			}

			List<World_Owner> t = s_world_shown;

			s_world_shown = s_world_keep;
			s_world_keep  = t;

			// Forget owners that have been destroyed (their renderers go with them, or with the next owner on the
			// same pooled GameObject: Owner_Slot)
			if( (s_frame % 120) == 0 )
			{
				s_world_gone.Clear();

				foreach( KeyValuePair<Object, World_Owner> kv in s_world_owners )
				{
					if( !Alive( kv.Key ) )
						s_world_gone.Add( kv.Key );
				}

				foreach( Object o in s_world_gone )
				{
					World_Owner wo = s_world_owners[ o ];

					foreach( World_Slot s in wo.slots )
					{
						Destroy( s.mesh );

						if( s.transform != null )
							Destroy( s.transform.gameObject );
					}

					s_world_shown.Remove( wo );
					s_world_owners.Remove( o );
				}
			}
		}

		// The "World Draw n" children left under a GameObject by an owner that is gone
		static void Remove_World_Draws( Transform t )
		{
			for( int i=t.childCount-1; i>=0; i-- )
			{
				Transform c = t.GetChild( i );

				if( c.name.StartsWith( "World Draw ", StringComparison.Ordinal ) )
					Destroy( c.gameObject );
			}
		}

		static bool Alive( Object o )
		{
			return( ((object)o != null) && ((UnityEngine.Object)o != null) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A screen draw's owned quads again, each run of quads with the same owner as one of that owner's renderers
		static void Draw_World( Command c, RenderTexture[] glow, int order, float w, float h )
		{
			if( !Game_World.Active() )
				return;

			int first = c.base_vertex / 4;
			int q     = 0;

			while( q < c.quads )
			{
				Object o = s_quad_owners[ first + q ];

				int end = q + 1;

				while( (end < c.quads) && ReferenceEquals( s_quad_owners[ first + end ], o ) )
					end++;

				// (Object's == compares references: a destroyed owner needs Unity's test)
				if( Alive( o ) )
					Draw_Owned( o, c, glow, order, w, h, q, end - q );

				q = end;
			}
		}

		static void Draw_Owned( Object o, Command c, RenderTexture[] glow, int order, float w, float h, int q0, int quads )
		{
			// The object's transform for this frame (the backend runs before Objects.Sync_Transforms)
			o.Sync_Transform();

			int indices = World_Mesh( c, w, h, q0, quads, Game_World.Depth_K( o.m_scale ), o.transform );

			if( indices == 0 )
				return;

			World_Slot slot = Owner_Slot( o );

			Show_World( slot, c, glow, order, quads, indices );

			// An assembly's body (the only object drawn reverse Z) is drawn over the tile layers before it. In the
			// original all of them share one depth, so its test always passed; here each layer has its own, and a
			// part further away than one was lost behind it
			if( (c.pass % 3) == Z_Reverse )
				slot.renderer.sharedMaterial = s_over[ c.pass / 3 ];
		}

		// A draw's quads q0 .. q0 + quads - 1 into the world at depth k, relative to ot, in s_vtemp / s_itemp; the
		// index count (0 if every triangle is a back face)
		static int World_Mesh( Command c, float w, float h, int q0, int quads, float k, Transform ot )
		{
			// Corners into the world, relative to ot
			int verts = quads * 4;

			if( s_vtemp.Length < verts )
				Array.Resize( ref s_vtemp, Mathf.NextPowerOfTwo( verts ) );

			if( s_itemp.Length < quads * 6 )
				Array.Resize( ref s_itemp, Mathf.NextPowerOfTwo( quads * 6 ) );

			if( s_jtemp.Length < verts )
				Array.Resize( ref s_jtemp, Mathf.NextPowerOfTwo( verts ) );

			int vb = c.base_vertex + (q0 * 4);

			for( int i=0; i<verts; i++ )
			{
				Sprite_VType v = s_vertices[ vb + i ];

				Vector3 j   = c.world.MultiplyPoint3x4( new Vector3( v.px, v.py, v.pz ) );
				v2d     osp = new v2d( (j.x / w) + 0.5f, 0.5f - (j.y / h) );

				s_jtemp[ i ]           = j;
				s_vtemp[ i ].position = ot.InverseTransformPoint( Game_World.From_Screen( osp, k ) );
				s_vtemp[ i ].colour   = new Color( v.r, v.g, v.b, v.a );
				s_vtemp[ i ].uv       = new Vector2( v.u, v.v );
			}

			// Back faces removed as on the screen (JEng culls clockwise backs: keep a negative area, y up)
			int indices = 0;

			for( int i=0; i<quads; i++ )
			{
				int b = i * 4;

				World_Triangle( b, b+1, b+2, ref indices );
				World_Triangle( b, b+2, b+3, ref indices );
			}

			return( indices );
		}

		// The mesh World_Mesh built, shown by slot s with the draw's material, shader state and place in the order
		static void Show_World( World_Slot s, Command c, RenderTexture[] glow, int order, int quads, int indices )
		{
			int  verts = quads * 4;
			Mesh m     = s.mesh;

			m.SetVertexBufferParams( verts, s_layout );
			m.SetVertexBufferData( s_vtemp, 0, 0, verts, 0, MESH_FLAGS );
			m.SetIndexBufferParams( indices, IndexFormat.UInt32 );
			m.SetIndexBufferData( s_itemp, 0, 0, indices, MESH_FLAGS );
			m.subMeshCount = 1;
			m.SetSubMesh( 0, new SubMeshDescriptor( 0, indices, MeshTopology.Triangles ), MESH_FLAGS );
			m.RecalculateBounds();

			s.filter.sharedMesh       = m;
			s.renderer.sharedMaterial = s_materials[ c.pass ];
			s.renderer.sortingOrder   = Math.Min( order, short.MaxValue );

			Set_Props( s.props, c, glow );
			s.props.SetFloat( ID_World, 1.0f );

			// The only draws that test with JEng Less are the shadows (S_Use_Z); m23 is their JEng depth
			s.props.SetFloat( ID_ShadowDepth, ((c.pass % 3) == Z_On) ? c.world.m23 : 0.0f );

			s.renderer.SetPropertyBlock( s.props );

			if( !s.renderer.enabled )
				s.renderer.enabled = true;

			s_world_draws++;
			s_world_quads += quads;
		}

		static void World_Triangle( int a, int b, int c, ref int indices )
		{
			Vector3 pa = s_jtemp[ a ], pb = s_jtemp[ b ], pc = s_jtemp[ c ];

			float area = ((pb.x - pa.x) * (pc.y - pa.y)) - ((pb.y - pa.y) * (pc.x - pa.x));

			if( area >= 0.0f )
				return;

			s_itemp[ indices++ ] = a;
			s_itemp[ indices++ ] = b;
			s_itemp[ indices++ ] = c;
		}

		// ----------------------------------------------------------------------------------------------------------
		// The owner's next renderer this frame (made the first time: "World Draw n" under the object)
		static World_Slot Owner_Slot( Object o )
		{
			if( !s_world_owners.TryGetValue( o, out World_Owner wo ) )
			{
				wo = new World_Owner();
				wo.owner = o;
				s_world_owners.Add( o, wo );

				// A pooled GameObject gets a fresh component each time it is made: the renderers of the component
				// it had before are still under it (switched off, with that life's shapes), so they go
				Remove_World_Draws( o.transform );
			}

			if( wo.frame != s_frame )
			{
				if( !wo.shown )
				{
					wo.shown = true;
					s_world_shown.Add( wo );
				}

				wo.frame = s_frame;
				wo.used  = 0;
			}

			if( wo.used >= wo.slots.Count )
				wo.slots.Add( New_World_Slot( "World Draw " + wo.slots.Count, o.transform, "Iridium World " + o.name ) );

			return( wo.slots[ wo.used++ ] );
		}

		static World_Slot New_World_Slot( string name, Transform parent, string mesh_name )
		{
			GameObject go = new GameObject( name );

			go.hideFlags = HideFlags.DontSave;
			go.transform.SetParent( parent, false );

			if( Game_World.World_Layer() >= 0 )
				go.layer = Game_World.World_Layer();

			World_Slot s = new World_Slot();

			s.transform = go.transform;
			s.filter    = go.AddComponent<MeshFilter>();
			s.renderer  = go.AddComponent<MeshRenderer>();
			s.props     = new MaterialPropertyBlock();
			s.mesh      = new Mesh();

			s.mesh.name      = mesh_name;
			s.mesh.hideFlags = HideFlags.DontSave;
			s.mesh.MarkDynamic();

			s.renderer.shadowCastingMode    = ShadowCastingMode.Off;
			s.renderer.receiveShadows       = false;
			s.renderer.lightProbeUsage      = LightProbeUsage.Off;
			s.renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			s.renderer.allowOcclusionWhenDynamic = false;

			return( s );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Glow (Phase 5 step 2): a screen draw that samples its glow sequence's buffers and has no owner (the tile
		// layer outline, Game_Window.Glow_Outline) again in the world, under "Iridium Glow", at depth factor 1 and
		// at the screen place it covers, so it moves with the camera. It keeps its sequence's pair of glow buffers,
		// drawn for the screen: the world camera sees the screen exactly, so a buffer pixel is the same pixel there.
		static GameObject       s_glow_root;
		static List<World_Slot> s_glow_slots = new List<World_Slot>();
		static int              s_glow_used;

		public static int s_world_glows;		// glow draws in the world this frame

		// The shadows (S_Use_Z, the only draws that test with JEng Less) go into the world the same way, whole,
		// whether or not their quads have owners: those of shots that draw themselves (Object_Look) have none
		static bool Shadow_Draw( Command c )
		{
			return( (c.tilemap == null) && ((c.pass % 3) == Z_On) );
		}

		static bool Glow_Draw( Command c, RenderTexture[] glow )
		{
			return( (glow != null) && ((c.glow == 0) || (c.glow == 1)) );
		}

		static void Draw_Glow_World( Command c, RenderTexture[] glow, int order, float w, float h )
		{
			if( !Game_World.Active() )
				return;

			if( s_glow_root == null )
			{
				s_glow_root = new GameObject( "Iridium Glow" );
				s_glow_root.hideFlags = HideFlags.DontSave;

				if( Game_World.World_Layer() >= 0 )
					s_glow_root.layer = Game_World.World_Layer();

				s_glow_slots.Clear();
			}

			int indices = World_Mesh( c, w, h, 0, c.quads, 1.0f, s_glow_root.transform );

			if( indices == 0 )
				return;

			if( s_glow_used >= s_glow_slots.Count )
				s_glow_slots.Add( New_World_Slot( "Glow " + s_glow_slots.Count, s_glow_root.transform, "Iridium World Glow" ) );

			Show_World( s_glow_slots[ s_glow_used++ ], c, glow, order, c.quads, indices );

			if( !Shadow_Draw( c ) )
				s_world_glows++;
		}

		static void End_Glow_World()
		{
			for( int i=s_glow_used; i<s_glow_slots.Count; i++ )
			{
				World_Slot s = s_glow_slots[ i ];

				if( (s.renderer != null) && s.renderer.enabled )
					s.renderer.enabled = false;
			}
		}

		static void Release_Glow_World()
		{
			foreach( World_Slot s in s_glow_slots )
				Destroy( s.mesh );

			if( s_glow_root != null )
				Destroy( s_glow_root );

			s_glow_root = null;
			s_glow_slots.Clear();
			s_glow_used = 0;
		}

		// ----------------------------------------------------------------------------------------------------------
		// Objects that draw themselves (Object_Look): the state of their sprite batch's last screen draw (material,
		// shader state, place in the frame's order), or the state its flags give before it has been drawn
		struct Sprite_Draw
		{
			public Command c;
			public int     order;
		}

		static Dictionary<Sprite, Sprite_Draw> s_sprite_draws = new Dictionary<Sprite, Sprite_Draw>();

		// Sprite batches that looks draw in the game world (Look_State): their quads have world copies
		static HashSet<Sprite> s_look_sprites = new HashSet<Sprite>();

		static void Remember_Draw( Command c, int order )
		{
			if( c.sprite != null )
				s_sprite_draws[ c.sprite ] = new Sprite_Draw { c = c, order = order };
		}

		// The place in the world's order of a look that stands in for the batch drawn (which then needs no world
		// copy): that of the batch with (additive, so which of the two goes first makes no difference)
		public static int Look_Order( Sprite drawn, Sprite with )
		{
			s_look_sprites.Add( drawn );

			return( ((with != null) && s_sprite_draws.TryGetValue( with, out Sprite_Draw d )) ? Math.Min( d.order, short.MaxValue ) : 0 );
		}

		// A batch whose frames looks draw in the game world: said before the batch is first drawn, for a look that
		// does not set its state every frame (Count_Screen_Only)
		public static void Has_Look( Sprite spr )
		{
			s_look_sprites.Add( spr );
		}

		// Enhancement: a look already set by Look_State, drawn by colour addition instead, over its batch
		public static void Make_Additive( MeshRenderer r )
		{
			int i = System.Array.IndexOf( s_materials, r.sharedMaterial );

			if( i < 0 )
				return;

			r.sharedMaterial = s_materials[ (B_Add * 3) + (i % 3) ];
			r.sortingOrder   = Math.Min( r.sortingOrder + 1, short.MaxValue );
		}

		public static bool Look_State( Sprite spr, uint batch_flags, MeshRenderer r, MaterialPropertyBlock p )
		{
			if( (s_materials == null) || (spr == null) )
				return( false );

			Command c;
			int     order;

			if( s_sprite_draws.TryGetValue( spr, out Sprite_Draw d ) )
			{
				c     = d.c;
				order = d.order;
			}
			else
			{
				Draw_State( batch_flags, out int blend, out int zmode, out bool filter, out int mode );

				Texture tex = spr.Get_Texture( 0 );

				c           = new Command();
				c.texture   = (tex != null) ? tex.Get_Texture() : null;
				c.glow      = (tex != null) ? tex.Get_Glow_Buffer() : -1;
				c.colour    = Color.white;
				c.pass      = (blend * 3) + zmode;
				c.sampler   = (filter ? 3 : 0) + mode;
				c.clip      = new Vector4( -1, 0, 0, 0 );
				order       = 0;
			}

			r.sharedMaterial = s_materials[ c.pass ];
			r.sortingOrder   = Math.Min( order, short.MaxValue );

			s_look_sprites.Add( spr );

			Set_Props( p, c, null );
			p.SetFloat( ID_World, 1.0f );
			r.SetPropertyBlock( p );

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Release_World()
		{
			foreach( World_Owner wo in s_world_owners.Values )
			{
				foreach( World_Slot s in wo.slots )
				{
					Destroy( s.mesh );

					if( s.transform != null )
						Destroy( s.transform.gameObject );
				}
			}

			s_world_owners.Clear();
			s_world_shown.Clear();
			s_world_keep.Clear();

			Release_Glow_World();

			Array.Clear( s_quad_owners, 0, s_quad_owners.Length );
		}
	}
}
