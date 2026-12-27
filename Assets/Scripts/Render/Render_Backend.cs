// --------------------------------------------------------------------------------------------------------------
// Render backend (refactor Phase 2): draws the frame's recorded commands (Render_Backend.Commands.cs) with ordinary
// Unity renderers.
//
// Called once per frame at the end of the game update (Game_Window.End_Frame), after everything has recorded
// its draws, and before Unity's cameras render.
//
// Screen space
//   The game draws in JEng space: pixels of the swap chain (the Unity output size), origin at the centre, y up.
//   A root transform scales that to Unity units, so the whole screen is SCREEN_W x SCREEN_H (16 x 9) units
//   centred on the origin, whatever the output size. The camera is orthographic over that area and its rect is
//   the JEng viewport (the letterbox), as the C++ drew its offscreen buffer into the viewport. A second camera
//   clears the bars around it.
//   Game positions (0-1 of the screen, top left origin) map to Unity units through Game_To_World().
//   Refactor Phase 5: in a level the root and the camera follow the world camera, so the screen stands in the game
//   world over what it shows, at the depth of the player (Place_Screen); what the camera sees is unchanged.
//   Refactor Phase 5 step 2: in a level the world camera shows the game's picture (what App.Render_Game draws,
//   Begin_Game_Picture / End_Game_Picture): those draws are still recorded, placed and ordered (their world copies
//   take that order) with their screen renderers off, and the screen camera is an overlay in the world camera's
//   stack for the rest (the HUD, game over, the quit menu). A draw of the game's picture with nothing in the world
//   is counted (s_screen_only_quads) and its sprite named in the log.
//
// Draws
//   Each Draw command into the screen becomes a pooled MeshRenderer under the root, with sortingOrder = its
//   position in the frame, so Unity draws them in the original order. The transform holds the draw's JEng world
//   matrix and the mesh holds that draw's quads. Meshes are kept per sprite and only rebuilt when the vertices
//   or the cull side change, so static sprites (level sections, star fields) are uploaded once.
//   Render state: one material per JEng blend and Z mode (Iridium/Sprite). Shader state (pixel shader, clip
//   rectangle, colour, effect values) goes in each renderer's MaterialPropertyBlock.
//   A level's tile layers draw themselves (Level_Tile_Layer, their TilemapRenderers); the list only gives each its
//   place in the order, and the layers not in it are turned off.
//
// Depth
//   App.Render_Game clears depth to 0 before the ground objects, and only draws after that test or write depth.
//   The camera's own depth clear stands in for that clear (see Iridium/Sprite), so depth commands are checked,
//   not replayed: anything that breaks that assumption is counted in s_depth_warnings and logged once.
//
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Iridium
{
	public static partial class Render_Backend
	{
		public const float SCREEN_W = 16.0f;
		public const float SCREEN_H = 9.0f;

		// Stats for the last frame (smoke test)
		public static int s_draws;
		public static int s_tile_draws;			// tile layers shown
		public static int s_meshes_built;
		public static int s_meshes_kept;
		public static int s_depth_warnings;
		public static int s_clear_warnings;

		// ----------------------------------------------------------------------------------------------------------
		class Slot
		{
			public Transform             transform;
			public MeshFilter            filter;
			public MeshRenderer          renderer;
			public MaterialPropertyBlock props;
		}

		class Cached_Mesh
		{
			public Mesh           mesh;
			public Sprite_VType[] verts = new Sprite_VType[ 0 ];
			public int            count;		// vertices
			public int            cull;			// sign of the world matrix determinant the indices were built for
			public bool           empty;		// every triangle culled
		}

		class Sprite_Meshes
		{
			public List<Cached_Mesh> meshes = new List<Cached_Mesh>();
			public int               frame;		// last frame drawn
			public int               used;		// draws this frame
		}

		[StructLayout( LayoutKind.Sequential )]
		struct Mesh_Vertex
		{
			public Vector3 position;
			public Color   colour;
			public Vector2 uv;
		}

		static readonly VertexAttributeDescriptor[] s_layout =
		{
			new VertexAttributeDescriptor( VertexAttribute.Position,  VertexAttributeFormat.Float32, 3 ),
			new VertexAttributeDescriptor( VertexAttribute.Color,     VertexAttributeFormat.Float32, 4 ),
			new VertexAttributeDescriptor( VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2 ),
		};

		const MeshUpdateFlags MESH_FLAGS = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds |
		                                   MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

		static readonly Bounds s_bounds = new Bounds( Vector3.zero, new Vector3( 1.0e6f, 1.0e6f, 1.0e6f ) );

		static Transform    s_root;
		static Camera       s_camera;
		static Camera       s_letterbox;
		static Material[]   s_materials;
		static List<Slot>   s_slots  = new List<Slot>();
		static Dictionary<Sprite, Sprite_Meshes> s_meshes = new Dictionary<Sprite, Sprite_Meshes>();
		static List<Sprite> s_prune  = new List<Sprite>();
		static int          s_frame;
		static int          s_slots_used;

		// Refactor Phase 5: where the screen stands (its centre) and its size over SCREEN_W x SCREEN_H, set each frame by
		// Place_Screen
		static Vector3      s_screen_origin;
		static float        s_screen_scale = 1.0f;

		static Mesh_Vertex[] s_vtemp = new Mesh_Vertex[ 4096 ];
		static int[]         s_itemp = new int[ 6144 ];

		static HashSet<Level_Tile_Layer> s_tiles_shown = new HashSet<Level_Tile_Layer>();	// last frame
		static HashSet<Level_Tile_Layer> s_tiles_drawn = new HashSet<Level_Tile_Layer>();	// this one

		static readonly int ID_MainTex  = Shader.PropertyToID( "_MainTex" );
		static readonly int ID_Lightmap = Shader.PropertyToID( "_Lightmap" );
		static readonly int ID_UVOffset = Shader.PropertyToID( "_UVOffset" );
		static readonly int ID_Colour   = Shader.PropertyToID( "_Colour" );
		static readonly int ID_MinAlpha = Shader.PropertyToID( "_MinAlpha" );
		static readonly int ID_Sampler  = Shader.PropertyToID( "_Sampler" );
		static readonly int ID_VShader  = Shader.PropertyToID( "_VShader" );
		static readonly int ID_PShader  = Shader.PropertyToID( "_PShader" );
		static readonly int ID_Clip     = Shader.PropertyToID( "_Clip" );
		static readonly int ID_JTime    = Shader.PropertyToID( "_JTime" );
		static readonly int ID_PosSize  = Shader.PropertyToID( "_PosSize" );
		static readonly int ID_V12      = Shader.PropertyToID( "_V12" );
		static readonly int ID_V34      = Shader.PropertyToID( "_V34" );
		static readonly int ID_Flags    = Shader.PropertyToID( "_Flags" );
		static readonly int ID_Data     = Shader.PropertyToID( "_Data" );
		static readonly int ID_JSpace   = Shader.PropertyToID( "_JSpace" );
		static readonly int ID_JOrigin  = Shader.PropertyToID( "_JOrigin" );

		// ----------------------------------------------------------------------------------------------------------
		// Game position (0-1 of the screen, top left origin, y down) to Unity world units
		public static Vector3 Game_To_World( v2d pos, float z = 0.0f )
		{
			return( s_screen_origin + new Vector3( (pos.x - 0.5f) * SCREEN_W * s_screen_scale, (0.5f - pos.y) * SCREEN_H * s_screen_scale, z ) );
		}

		// What screen space is drawn under, in pixels about the screen's middle (Screen_Pictures)
		public static Transform Screen_Root()
		{
			return( Setup() ? s_root : null );
		}

		public static Camera Get_Camera()
		{
			return( s_camera );
		}

		// ----------------------------------------------------------------------------------------------------------
		// swap - output size in pixels (JEng swap chain)
		public static void Render_Frame( v2d swap )
		{
			if( !Setup() )
				return;

			s_frame++;

			s_draws          = 0;
			s_tile_draws     = 0;
			Tile_Glow.s_shown = 0;
			s_meshes_built   = 0;
			s_meshes_kept    = 0;

			s_slots_used     = 0;

			s_tiles_drawn.Clear();

			float w = Mathf.Max( 1.0f, swap.x );
			float h = Mathf.Max( 1.0f, swap.y );

			// Refactor Phase 5 step 2: in a level the world camera shows the game's picture (App.Render_Game)
			bool world = Game_World.Active() && (s_game_first >= 0) && (s_game_end >= s_game_first);

			s_screen_only_quads = 0;

			Place_Screen();
			Setup_Cameras( s_viewport_pos, s_viewport_size, world );

			float sx = s_screen_scale * SCREEN_W / w;
			float sy = s_screen_scale * SCREEN_H / h;

			s_root.SetPositionAndRotation( s_screen_origin, Quaternion.identity );
			s_root.localScale = new Vector3( sx, sy, 1.0f );

			Shader.SetGlobalVector( ID_JSpace,  new Vector4( sx, sy, w, h ) );
			Shader.SetGlobalVector( ID_JOrigin, s_root.position );

			var commands = s_commands;

			bool           depth_zero  = false;		// depth cleared to 0 (App.Render_Game)
			bool           depth_used  = false;		// a Z draw since that clear
			s_flush++;

			int            order       = 0;

			for( int i=0; i<commands.Count; i++ )
			{
				Command c = commands[ i ];

				switch( c.type )
				{
					case Cmd_Type.Clear_Colour:
						if( i != 0 )
							Warn( ref s_clear_warnings, "colour clear of the screen in mid frame (command " + i + ")" );
						break;

					case Cmd_Type.Clear_Depth:
						if( c.depth == 0.0f )
						{
							if( depth_zero && depth_used )
								Warn( ref s_depth_warnings, "second depth clear after Z draws (command " + i + ")" );

							depth_zero = true;
							depth_used = false;
						}
						else if( i != 1 )
						{
							Warn( ref s_depth_warnings, "depth clear to " + c.depth + " in mid frame (command " + i + ")" );
						}
						break;

					case Cmd_Type.Mark:
						Place_Mark( c.sprite, c.flags != 0, order );
						// Room after a sheet's mark for the pictures to draw one over another
						order += c.quads;
						break;

					case Cmd_Type.Tiles:
						order = c.layer.Show( order, c.halo );
						s_tiles_drawn.Add( c.layer );
						break;

					case Cmd_Type.Draw:
						if( (c.pass % 3) != Z_Off )
						{
							if( !depth_zero )
								Warn( ref s_depth_warnings, "Z draw before the depth clear (command " + i + ")" );

							depth_used = true;
						}

						// The game's picture is the world camera's in a level: it has no screen renderers, but
						// each draw still takes its place in the order
						bool hide = world && (i >= s_game_first) && (i < s_game_end);

						if( Draw_Screen( c, order, hide ) )
						{
							if( hide )
								Count_Screen_Only( c );

							order++;
						}
						break;
				}
			}

			// Hide the slots not used this frame
			for( int i=s_slots_used; i<s_slots.Count; i++ )
			{
				if( s_slots[ i ].renderer.enabled )
					s_slots[ i ].renderer.enabled = false;
			}

			End_Tiles();

			s_draws = order;

			Prune_Meshes();
		}

		// ----------------------------------------------------------------------------------------------------------
		// hide: the game's picture in a level, which the world camera shows (the draw's world copies): it takes its
		// place in the order (if it draws anything) but no screen renderer.
		static bool Draw_Screen( Command c, int order, bool hide )
		{
			float det  = (c.world.m00 * c.world.m11) - (c.world.m01 * c.world.m10);
			int   cull = (det > 0.0f) ? 1 : (det < 0.0f) ? -1 : 0;

			// The game's picture in a level: nothing shows its screen mesh, so none is built
			if( hide )
				return( Draws_Something( c, cull ) );

			Cached_Mesh cm = Get_Mesh( c, cull );

			if( (cm == null) || cm.empty )
				return( false );

			// Slots are used in order (tile layers and marks take places in the order but no slot)
			if( s_slots_used >= s_slots.Count )
				s_slots.Add( New_Slot( s_slots.Count ) );

			Slot s = s_slots[ s_slots_used++ ];

			// World matrix (scale, rotate about z, translate) as a transform
			float sx    = Mathf.Sqrt( (c.world.m00 * c.world.m00) + (c.world.m10 * c.world.m10) );
			float angle = (sx > 0.0f) ? Mathf.Atan2( c.world.m10, c.world.m00 ) : 0.0f;
			float sy    = (-c.world.m01 * Mathf.Sin( angle )) + (c.world.m11 * Mathf.Cos( angle ));

			s.transform.localPosition = new Vector3( c.world.m03, c.world.m13, c.world.m23 );
			s.transform.localRotation = Quaternion.Euler( 0.0f, 0.0f, angle * Mathf.Rad2Deg );
			s.transform.localScale    = new Vector3( sx, sy, 1.0f );

			s.filter.sharedMesh         = cm.mesh;
			s.renderer.sharedMaterial   = s_materials[ c.pass ];
			s.renderer.sortingOrder     = Math.Min( order, short.MaxValue );

			Set_Props( s.props, c );
			s.renderer.SetPropertyBlock( s.props );

			if( !s.renderer.enabled )
				s.renderer.enabled = true;

			return( true );
		}

		// The tile layers shown last frame and not in this one
		static void End_Tiles()
		{
			foreach( Level_Tile_Layer l in s_tiles_shown )
			{
				if( !s_tiles_drawn.Contains( l ) )
					l.Hide();
			}

			s_tile_draws = s_tiles_drawn.Count;

			HashSet<Level_Tile_Layer> t = s_tiles_shown;

			s_tiles_shown = s_tiles_drawn;
			s_tiles_drawn = t;
		}

		static void Set_Props( MaterialPropertyBlock p, Command c )
		{
			UnityEngine.Texture tex = c.texture;

			p.Clear();
			p.SetTexture( ID_MainTex,  (tex != null) ? tex : Texture2D.blackTexture );
			p.SetTexture( ID_Lightmap, (c.lightmap != null) ? c.lightmap : Texture2D.blackTexture );
			p.SetVector ( ID_UVOffset, c.uv_offset );
			p.SetVector ( ID_Colour,   c.colour );
			p.SetFloat  ( ID_MinAlpha, c.min_alpha );
			p.SetInteger( ID_Sampler,  c.sampler );
			p.SetInteger( ID_VShader,  c.vshader );
			p.SetInteger( ID_PShader,  c.pshader );
			p.SetVector ( ID_Clip,     c.clip );
			p.SetFloat  ( ID_JTime,    c.time );
			p.SetVector ( ID_PosSize,  c.pos_size );
			p.SetVector ( ID_V12,      c.v12 );
			p.SetVector ( ID_V34,      c.v34 );
			p.SetInteger( ID_Flags,    c.flags );
			p.SetInteger( ID_Data,     c.data );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The n'th draw of a sprite this frame uses the sprite's n'th mesh
		static Cached_Mesh Get_Mesh( Command c, int cull )
		{
			if( c.sprite == null )
				return( null );

			if( !s_meshes.TryGetValue( c.sprite, out Sprite_Meshes sm ) )
			{
				sm = new Sprite_Meshes();
				s_meshes.Add( c.sprite, sm );
			}

			if( sm.frame != s_frame )
			{
				sm.frame = s_frame;
				sm.used  = 0;
			}

			if( sm.used >= sm.meshes.Count )
			{
				Cached_Mesh n = new Cached_Mesh();

				n.mesh           = new Mesh();
				n.mesh.name      = "Iridium " + c.sprite.Get_Name();
				n.mesh.hideFlags = HideFlags.DontSave;
				n.mesh.MarkDynamic();
				n.count          = -1;

				sm.meshes.Add( n );
			}

			Cached_Mesh cm    = sm.meshes[ sm.used++ ];
			int         verts = c.quads * 4;

			ReadOnlySpan<Sprite_VType> src = new ReadOnlySpan<Sprite_VType>( s_vertices, c.base_vertex, verts );

			if( (cm.count == verts) && (cm.cull == cull) &&
			    MemoryMarshal.AsBytes( src ).SequenceEqual( MemoryMarshal.AsBytes( new ReadOnlySpan<Sprite_VType>( cm.verts, 0, verts ) ) ) )
			{
				s_meshes_kept++;
				return( cm );
			}

			// Rebuild
			if( cm.verts.Length < verts )
				cm.verts = new Sprite_VType[ verts ];

			src.CopyTo( cm.verts );

			cm.count = verts;
			cm.cull  = cull;

			Build_Mesh( cm, c.quads );

			s_meshes_built++;

			return( cm );
		}

		static void Build_Mesh( Cached_Mesh cm, int quads )
		{
			int verts = quads * 4;

			if( s_vtemp.Length < verts )
				Array.Resize( ref s_vtemp, Mathf.NextPowerOfTwo( verts ) );

			if( s_itemp.Length < quads * 6 )
				Array.Resize( ref s_itemp, Mathf.NextPowerOfTwo( quads * 6 ) );

			Sprite_VType[] v = cm.verts;

			for( int i=0; i<verts; i++ )
			{
				s_vtemp[ i ].position = new Vector3( v[ i ].px, v[ i ].py, v[ i ].pz );
				s_vtemp[ i ].colour   = new Color( v[ i ].r, v[ i ].g, v[ i ].b, v[ i ].a );
				s_vtemp[ i ].uv       = new Vector2( v[ i ].u, v[ i ].v );
			}

			// JEng index pattern (0,1,2, 0,2,3). D3D culls back faces with clockwise fronts: a triangle is kept when
			// its signed area (y up) after the world matrix is negative. The matrix scales the area by its
			// determinant, so only the sign of that is needed here.
			int indices = 0;

			if( cm.cull != 0 )
			{
				for( int q=0; q<quads; q++ )
				{
					int b = q * 4;

					Add_Triangle( v, b, b+1, b+2, cm.cull, ref indices );
					Add_Triangle( v, b, b+2, b+3, cm.cull, ref indices );
				}
			}

			Mesh m = cm.mesh;

			m.SetVertexBufferParams( verts, s_layout );
			m.SetVertexBufferData( s_vtemp, 0, 0, verts, 0, MESH_FLAGS );
			m.SetIndexBufferParams( Math.Max( indices, 3 ), IndexFormat.UInt32 );
			m.SetIndexBufferData( s_itemp, 0, 0, indices, MESH_FLAGS );
			m.subMeshCount = 1;
			m.SetSubMesh( 0, new SubMeshDescriptor( 0, indices, MeshTopology.Triangles ), MESH_FLAGS );
			m.bounds = s_bounds;

			cm.empty = (indices == 0);
		}

		static void Add_Triangle( Sprite_VType[] v, int a, int b, int c, int cull, ref int indices )
		{
			float area = ((v[ b ].px - v[ a ].px) * (v[ c ].py - v[ a ].py)) - ((v[ b ].py - v[ a ].py) * (v[ c ].px - v[ a ].px));

			if( area * cull >= 0.0f )
				return;

			s_itemp[ indices++ ] = a;
			s_itemp[ indices++ ] = b;
			s_itemp[ indices++ ] = c;
		}

		// What Get_Mesh's cm.empty tells, without building the mesh: has the draw a triangle that is not culled?
		static bool Draws_Something( Command c, int cull )
		{
			if( (c.sprite == null) || (cull == 0) )
				return( false );

			for( int q=0; q<c.quads; q++ )
			{
				int b = c.base_vertex + (q * 4);

				if( Front( b, b+1, b+2, cull ) || Front( b, b+2, b+3, cull ) )
					return( true );
			}

			return( false );
		}

		// Add_Triangle's test, on the frame's vertices
		static bool Front( int a, int b, int c, int cull )
		{
			Sprite_VType[] v = s_vertices;

			float area = ((v[ b ].px - v[ a ].px) * (v[ c ].py - v[ a ].py)) - ((v[ b ].py - v[ a ].py) * (v[ c ].px - v[ a ].px));

			return( (area * cull) < 0.0f );
		}

		// Free the meshes of sprites not drawn for a few seconds (levels and front end pages come and go)
		static void Prune_Meshes()
		{
			if( (s_frame % 120) != 0 )
				return;

			s_prune.Clear();

			foreach( KeyValuePair<Sprite, Sprite_Meshes> kv in s_meshes )
			{
				if( s_frame - kv.Value.frame > 240 )
					s_prune.Add( kv.Key );
			}

			foreach( Sprite spr in s_prune )
			{
				foreach( Cached_Mesh cm in s_meshes[ spr ].meshes )
					Destroy( cm.mesh );

				s_meshes.Remove( spr );
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		static bool Setup()
		{
			if( s_materials == null )
			{
				Shader sh = Shader.Find( "Iridium/Sprite" );

				if( sh == null )
				{
					if( s_frame++ == 0 )
						Debug.LogError( "Render_Backend: shader Iridium/Sprite not found" );

					return( false );
				}

				s_materials = new Material[ 12 ];

				for( int blend=0; blend<4; blend++ )
				{
					for( int z=0; z<3; z++ )
					{
						Material m = new Material( sh );

						m.name      = "Iridium Sprite " + blend + "_" + z;
						m.hideFlags = HideFlags.DontSave;

						Set_Render_State( m, blend, z );

						s_materials[ (blend * 3) + z ] = m;
					}
				}
			}

			if( s_root == null )
			{
				GameObject go = new GameObject( "Iridium Render" );

				go.hideFlags = HideFlags.DontSave;
				s_root       = go.transform;

				s_slots.Clear();
			}

			return( true );
		}

		// JEng states (D3D_SwapChain Turn_*_Blending / Turn_ZBuffer_*). Z tests are flipped for the depth mapping
		// in Iridium/Sprite (JEng depth d is drawn at 1 - d).
		static void Set_Render_State( Material m, int blend, int z )
		{
			BlendMode     src  = BlendMode.SrcAlpha, dst  = BlendMode.OneMinusSrcAlpha;
			BlendMode     srca = BlendMode.SrcAlpha, dsta = BlendMode.OneMinusSrcAlpha;
			BlendOp       op   = BlendOp.Add,        opa  = BlendOp.Add;

			switch( blend )
			{
				case B_Opaque:
					src  = BlendMode.One;  dst  = BlendMode.Zero;
					srca = BlendMode.One;  dsta = BlendMode.Zero;
					break;

				case B_Alpha:
					break;

				case B_Add:
					src  = BlendMode.SrcAlpha;  dst  = BlendMode.One;
					srca = BlendMode.One;       dsta = BlendMode.One;
					break;

				case B_Sub:
					src  = BlendMode.SrcAlpha;  dst  = BlendMode.One;
					srca = BlendMode.One;       dsta = BlendMode.One;
					op   = BlendOp.ReverseSubtract;
					opa  = BlendOp.Subtract;
					break;
			}

			CompareFunction test  = CompareFunction.Always;
			bool            write = false;

			if( z == Z_On )       { test = CompareFunction.Greater;   write = true; }	// JEng Less
			if( z == Z_Reverse )  { test = CompareFunction.LessEqual; write = true; }	// JEng GreaterEqual

			m.SetFloat( "_SrcBlend",  (float)src );
			m.SetFloat( "_DstBlend",  (float)dst );
			m.SetFloat( "_SrcBlendA", (float)srca );
			m.SetFloat( "_DstBlendA", (float)dsta );
			m.SetFloat( "_BlendOp",   (float)op );
			m.SetFloat( "_BlendOpA",  (float)opa );
			m.SetFloat( "_ZTest",     (float)test );
			m.SetFloat( "_ZWrite",    write ? 1.0f : 0.0f );

			m.renderQueue = (int)RenderQueue.Transparent;
		}

		static Slot New_Slot( int index )
		{
			GameObject go = new GameObject( "Draw " + index );

			go.hideFlags = HideFlags.DontSave;
			go.transform.SetParent( s_root, false );

			// Refactor Phase 5: the backend's drawing is on the Screen layer (the Scene view can hide it)
			if( Game_World.Screen_Layer() >= 0 )
				go.layer = Game_World.Screen_Layer();

			Slot s = new Slot();

			s.transform = go.transform;
			s.filter    = go.AddComponent<MeshFilter>();
			s.renderer  = go.AddComponent<MeshRenderer>();
			s.props     = new MaterialPropertyBlock();

			s.renderer.shadowCastingMode    = ShadowCastingMode.Off;
			s.renderer.receiveShadows       = false;
			s.renderer.lightProbeUsage      = LightProbeUsage.Off;
			s.renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			s.renderer.allowOcclusionWhenDynamic = false;

			return( s );
		}

		// Where the game's picture is on the screen (0..1, bottom left origin), for the UI
		public static Rect Viewport => (s_camera != null) ? s_camera.rect : new Rect( 0, 0, 1, 1 );

		// world: the world camera shows the game's picture this frame (Phase 5 step 2)
		static void Setup_Cameras( Vector2 vp_pos, Vector2 vp_size, bool world )
		{
			if( s_camera == null )
			{
				s_camera = Camera.main;

				if( s_camera == null )
				{
					GameObject go = new GameObject( "Iridium Camera" );

					go.hideFlags = HideFlags.DontSave;
					go.tag       = "MainCamera";
					s_camera     = go.AddComponent<Camera>();
				}

				s_camera.orthographic     = true;
				s_camera.nearClipPlane    = 0.1f;
				s_camera.farClipPlane     = 100.0f;
				s_camera.clearFlags       = CameraClearFlags.SolidColor;
				s_camera.backgroundColor  = new Color( 0, 0, 0, 0 );		// m_buffer->Clear( RGBA(0,0,0,0), 1.0f )
			}

			// Over the screen where it stands (Place_Screen)
			s_camera.orthographicSize = SCREEN_H * 0.5f * s_screen_scale;
			s_camera.transform.SetPositionAndRotation( s_screen_origin + new Vector3( 0.0f, 0.0f, -10.0f ), Quaternion.identity );

			if( s_letterbox == null )
			{
				GameObject go = new GameObject( "Iridium Letterbox" );

				go.hideFlags = HideFlags.DontSave;

				s_letterbox                 = go.AddComponent<Camera>();
				s_letterbox.cullingMask     = 0;
				s_letterbox.orthographic    = true;
				s_letterbox.clearFlags      = CameraClearFlags.SolidColor;
				s_letterbox.backgroundColor = Color.black;
				s_letterbox.depth           = s_camera.depth - 1.0f;
			}

			// Refactor Phase 5: the game world is the world camera's, never the screen camera's
			if( Game_World.World_Layer() >= 0 )
				s_camera.cullingMask = ~(1 << Game_World.World_Layer());

			// Viewport rectangle: JEng's top left origin to Unity's bottom left
			s_camera.rect   = new Rect( vp_pos.x, 1.0f - vp_pos.y - vp_size.y, vp_size.x, vp_size.y );
			s_camera.aspect = SCREEN_W / SCREEN_H;

			// Refactor Phase 5 step 2: in a level the world camera draws the game's picture over the same viewport,
			// cleared as the screen was (m_buffer->Clear( RGBA(0,0,0,0), 1.0f )), and the screen camera is an overlay in
			// its URP camera stack: it clears only depth and draws what is left on the screen (the HUD) over the world.
			// (Two base cameras do not composite: each copies its whole viewport to the output.) Out of a level the
			// world camera is off and the screen camera is a base camera drawing everything, as before.
			Camera                         wc = Game_World.World_Camera();
			UniversalAdditionalCameraData  wd = wc.GetUniversalAdditionalCameraData();
			UniversalAdditionalCameraData  sd = s_camera.GetUniversalAdditionalCameraData();

			if( world )
			{
				wc.rect            = s_camera.rect;
				wc.depth           = s_camera.depth - 0.5f;
				wc.clearFlags      = CameraClearFlags.SolidColor;
				wc.backgroundColor = new Color( 0, 0, 0, 0 );
				wc.cullingMask     = (Game_World.World_Layer() >= 0) ? (1 << Game_World.World_Layer()) : 0;

				Game_World.Update_Camera();

				// (An overlay camera clears depth by default)
				if( sd.renderType != CameraRenderType.Overlay )
					sd.renderType = CameraRenderType.Overlay;

				if( !wd.cameraStack.Contains( s_camera ) )
					wd.cameraStack.Add( s_camera );

				if( !wc.enabled )
					wc.enabled = true;
			}
			else
			{
				if( wc.enabled )
					wc.enabled = false;

				if( wd.cameraStack.Contains( s_camera ) )
					wd.cameraStack.Remove( s_camera );

				if( sd.renderType != CameraRenderType.Base )
					sd.renderType = CameraRenderType.Base;

				s_camera.clearFlags = CameraClearFlags.SolidColor;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// Phase 5 step 2: the quads of a hidden draw (the game's picture) that nothing draws in the game world, so
		// that nothing goes missing from the picture unnoticed: each sprite is named once in the log
		public static int s_screen_only_quads;

		static HashSet<string> s_screen_only_logged = new HashSet<string>();

		static void Count_Screen_Only( Command c )
		{
			if( c.quads == 0 )
				return;

			s_screen_only_quads += c.quads;

			string name = (c.sprite != null) ? c.sprite.Get_Name() : "?";

			if( s_screen_only_logged.Add( name ) )
				Debug.LogWarning( "Render_Backend: drawn only on the screen, missing from the world camera's picture: " + name );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Refactor Phase 5: in a level the screen stands in the game world where the world camera sees it: centred on
		// the world camera, at the depth of the objects with m_scale 1 (the player and most enemies, k = Depth_K(1)),
		// one world screen across at that depth (Game_World.Units() / k). The Scene view then shows the frame over
		// those objects, in 2D (orthographic) as well; things at other depths (parallax layers, other scales) line
		// up with it only seen from the world camera. Out of a level it is SCREEN_W x SCREEN_H units at the origin.
		// Only where the screen stands changes, never what it shows: its camera moves and scales with it, and the
		// shader reads JEng depth about the root (_JOrigin.z).
		static void Place_Screen()
		{
			if( Game_World.Active() )
			{
				Vector3 c = Game_World.Camera_Position();
				float   k = Game_World.Depth_K( 1.0f );

				s_screen_origin = new Vector3( c.x, c.y, Game_World.Depth( k ) );
				s_screen_scale  = Game_World.Units() / (k * SCREEN_W);
			}
			else
			{
				s_screen_origin = Vector3.zero;
				s_screen_scale  = 1.0f;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Warn( ref int count, string what )
		{
			if( count++ == 0 )
				Debug.LogWarning( "Render_Backend: " + what );
		}

		static void Destroy( UnityEngine.Object o )
		{
			if( o == null )
				return;

			if( Application.isPlaying )
				UnityEngine.Object.Destroy( o );
			else
				UnityEngine.Object.DestroyImmediate( o );
		}

		public static void Shutdown()
		{
			UI_Screen.Shutdown();

			foreach( Sprite_Meshes sm in s_meshes.Values )
				foreach( Cached_Mesh cm in sm.meshes )
					Destroy( cm.mesh );

			s_meshes.Clear();

			Level_Tiles.Shutdown();
			s_tiles_shown.Clear();
			s_tiles_drawn.Clear();

			if( s_root != null )
				Destroy( s_root.gameObject );

			if( s_letterbox != null )
				Destroy( s_letterbox.gameObject );

			// Refactor Phase 5: and the world camera
			Game_World.Release();

			s_root      = null;
			s_letterbox = null;
			s_camera    = null;
			s_slots.Clear();
		}
	}
}
