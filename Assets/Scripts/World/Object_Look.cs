// --------------------------------------------------------------------------------------------------------------
// An object's own renderers in the game world (refactor Phase 5 step 2): the sprite frames its Render adds, one
// part (child renderer) per frame.
//
// The object sets them every frame from Update_Look (called by Objects.Sync_Transforms after the object's transform
// is synced), whether or not it is on the screen: Unity culls what the camera cannot see.
//
//   Object_Look l = Object_Look.Begin( this );
//   l.Frame( gfx, cell, pos, size, angle, colour, flags, batch_flags );		// as gfx.Set_Frame( f, cell, ... )
//   l.End();																// hides the parts not used
//
// Each quad is built by the same code as the sprite batch (Sprite.Quad), taken through the batch's world matrix to
// its screen position and into the world at the object's depth (Game_World.From_Screen), so the world camera sees
// it exactly where the game draws it. Material, shader state and sorting order are the batch's
// (Render_Backend.Look_State).
//
// Lives on a child "Look" of the object's GameObject (World layer), made on first use, with its parts as children
// "Part n"; a pooled object that is released is deactivated, and the look with it.
//
// An effect App draws (a shield, a shockwave and so on) has no object: its look is a pooled GameObject of its own
// (Effect_Looks), begun with Begin_Effect at the depth of the game scale it is drawn at.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium
{
	public class Object_Look : MonoBehaviour
	{
		class Part
		{
			public Transform             transform;
			public MeshFilter            filter;
			public MeshRenderer          renderer;
			public MaterialPropertyBlock props;
			public Mesh                  mesh;
		}

		readonly List<Part> m_parts = new List<Part>();
		int                 m_used;
		bool                m_begun;
		float               m_k;			// depth (Game_World.Depth_K) of this frame's quads

		readonly Vector3[] m_verts   = new Vector3[ 4 ];
		readonly Color[]   m_colours = new Color[ 4 ];
		readonly Vector2[] m_uvs     = new Vector2[ 4 ];

		const int MAX_SHARED = 4096;

		static readonly Dictionary<(Sprite_Cell, float, float, RGBA, uint, uint, float, float, float, float, int), Mesh> s_shared =
			new Dictionary<(Sprite_Cell, float, float, RGBA, uint, uint, float, float, float, float, int), Mesh>();

		static readonly int[]          s_tris = { 0, 1, 2, 0, 2, 3 };
		static readonly Sprite_VType[] s_quad = new Sprite_VType[ 4 ];
		static readonly v3d[]          s_rect = new v3d[ 4 ];
		static readonly RGBA[]         s_clrs = new RGBA[ 4 ];

		// ----------------------------------------------------------------------------------------------------------
		// The object's look for this frame, with no parts used yet (made the first time)
		public static Object_Look Begin( Object o )
		{
			Object_Look l = Of( o );

			l.m_begun = true;
			l.m_k     = Game_World.Depth_K( o.m_scale );
			l.m_used  = 0;

			return( l );
		}

		static Object_Look Of( Object o )
		{
			Object_Look l = o.m_look;

			if( l != null )
				return( l );

			// A pooled instance keeps its look when it gets a fresh component
			Transform old = o.transform.Find( "Look" );

			if( (old != null) && old.TryGetComponent( out l ) )
			{
				o.m_look = l;
				return( l );
			}

			GameObject go = new GameObject( "Look" );

			go.hideFlags = HideFlags.DontSave;
			go.transform.SetParent( o.transform, false );

			if( Game_World.World_Layer() >= 0 )
				go.layer = Game_World.World_Layer();

			l = go.AddComponent<Object_Look>();

			o.m_look = l;

			return( l );
		}

		// An effect's look (from Effect_Looks) for this frame, at the depth of game scale scale, its GameObject moved
		// to the effect's screen position osp in the world (so it can be picked in the Scene view)
		public void Begin_Effect( float scale, v2d osp )
		{
			m_begun = true;
			m_k     = Game_World.Depth_K( scale );
			m_used  = 0;

			if( Game_World.Active() )
				transform.position = Game_World.From_Screen( osp, m_k );
		}

		// ----------------------------------------------------------------------------------------------------------
		// One frame of gfx as gfx.Set_Frame( f, cell, pos, size, angle, colour, flags ) would add it, drawn by a batch
		// rendered with batch_flags (S_Alpha, S_Addition and so on, used until the batch has been drawn once)
		// add: by colour addition, whatever the batch's own blend
		public void Frame( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags, uint batch_flags, bool add = false )
		{
			Sprite_Cell sc = (gfx != null) ? gfx.Clamped_Cell( cell ) : null;

			if( (sc == null) || !m_begun || !Game_World.Active() )
				return;

			Part p = Next_Part();

			World_Quad( gfx, cell, pos, size, angle, colour, flags, batch_flags, m_k, p.transform, m_verts, m_colours, m_uvs );

			p.mesh.vertices  = m_verts;
			p.mesh.colors    = m_colours;
			p.mesh.uv        = m_uvs;
			p.mesh.triangles = s_tris;
			p.mesh.RecalculateBounds();

			p.filter.sharedMesh = p.mesh;

			if( !Render_Backend.Look_State( gfx, batch_flags, p.renderer, p.props ) )
			{
				m_used--;
				return;
			}

			if( add )
				Render_Backend.Make_Additive( p.renderer );

			if( !p.renderer.enabled )
				p.renderer.enabled = true;
		}

		// As Frame, for a quad many objects share: its shape is built once, centred and unturned, and the part is
		// only moved and turned (no mesh is uploaded frame by frame). For objects there are many of (path walkers,
		// asteroids). copies: the quad that many times over, one draw (App renders a child object in two passes, so
		// its batch holds it twice, which makes its soft edges stronger)
		public void Frame_Shared( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags, uint batch_flags, int copies )
		{
			Sprite_Cell sc = (gfx != null) ? gfx.Clamped_Cell( cell ) : null;

			if( (sc == null) || !m_begun || !Game_World.Active() )
				return;

			Part p = Next_Part();

			p.filter.sharedMesh = Shared_Quad( gfx, sc, cell, size, colour, flags, batch_flags, m_k, copies );

			p.transform.SetPositionAndRotation( Game_World.From_Screen( pos, m_k ),
			                                    Quaternion.Euler( 0.0f, 0.0f, angle * Mathf.Rad2Deg ) );

			if( !Render_Backend.Look_State( gfx, batch_flags, p.renderer, p.props ) )
			{
				m_used--;
				return;
			}

			if( !p.renderer.enabled )
				p.renderer.enabled = true;
		}

		static Mesh Shared_Quad( Sprite gfx, Sprite_Cell sc, int cell, v2d size, RGBA colour, uint flags, uint batch_flags, float k, int copies )
		{
			v2d sw = App.app.m_window.Get_Size();

			// Everything the shape depends on
			var key = (sc, size.x, size.y, colour, flags, batch_flags, k, sw.x, sw.y, Game_World.Units(), copies);

			if( s_shared.TryGetValue( key, out Mesh mesh ) && (mesh != null) )
				return( mesh );

			// Levels and window sizes come and go (the parts in use are given a mesh again every frame)
			if( s_shared.Count >= MAX_SHARED )
			{
				foreach( Mesh old in s_shared.Values )
				{
					if( Application.isPlaying )
						Destroy( old );
					else
						DestroyImmediate( old );
				}

				s_shared.Clear();
			}

			s_clrs[0] = s_clrs[1] = s_clrs[2] = s_clrs[3] = colour;

			v2d centre = new v2d( 0.5f, 0.5f );

			gfx.Quad( sc, centre, size, 0.0f, s_clrs, flags, s_rect, s_quad, 0 );

			Matrix4x4 world  = Render_Backend.World_Matrix( App.app.m_window, new v2d(0,0), new v2d(1,1), 0.0f, batch_flags, 1.0f );
			Vector3   origin = Game_World.From_Screen( centre, k );

			float w = Mathf.Max( 1.0f, sw.x );
			float h = Mathf.Max( 1.0f, sw.y );

			Vector3[] verts   = new Vector3[ 4 * copies ];
			Color[]   colours = new Color[ 4 * copies ];
			Vector2[] uvs     = new Vector2[ 4 * copies ];
			int[]     tris    = new int[ 6 * copies ];

			for( int i=0; i<4*copies; i++ )
			{
				Sprite_VType v = s_quad[ i % 4 ];

				Vector3 j   = world.MultiplyPoint3x4( new Vector3( v.px, v.py, v.pz ) );
				v2d     osp = new v2d( (j.x / w) + 0.5f, 0.5f - (j.y / h) );

				verts[ i ]   = Game_World.From_Screen( osp, k ) - origin;
				colours[ i ] = new Color( v.r, v.g, v.b, v.a );
				uvs[ i ]     = new Vector2( v.u, v.v );
			}

			for( int i=0; i<tris.Length; i++ )
				tris[ i ] = ((i / 6) * 4) + s_tris[ i % 6 ];

			mesh           = new Mesh();
			mesh.name      = "Iridium Look " + gfx.Get_Name() + " " + cell;
			mesh.hideFlags = HideFlags.DontSave;
			mesh.vertices  = verts;
			mesh.colors    = colours;
			mesh.uv        = uvs;
			mesh.triangles = tris;

			mesh.RecalculateBounds();

			s_shared[ key ] = mesh;

			return( mesh );
		}

		// The quad of one frame of gfx (as gfx.Set_Frame( f, cell, pos, size, angle, colour, flags ) adds it to a batch
		// rendered with batch_flags) in the world at depth k, in space's local coordinates: verts, colours and uvs
		// get 4 entries. False (nothing written) for a cell gfx does not have, or out of a level
		public static bool World_Quad( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags, uint batch_flags,
		                               float k, Transform space, Vector3[] verts, Color[] colours, Vector2[] uvs )
		{
			Sprite_Cell sc = (gfx != null) ? gfx.Clamped_Cell( cell ) : null;

			if( (sc == null) || !Game_World.Active() )
				return( false );

			App app = App.app;

			s_clrs[0] = s_clrs[1] = s_clrs[2] = s_clrs[3] = colour;

			gfx.Quad( sc, pos, size, angle, s_clrs, flags, s_rect, s_quad, 0 );

			Matrix4x4 world = Render_Backend.World_Matrix( app.m_window, new v2d(0,0), new v2d(1,1), 0.0f, batch_flags, 1.0f );

			Quad_To_World( s_quad, 0, world, k, space, verts, colours, uvs );

			return( true );
		}

		// Four quad corners from src[ index ] (JEng space, as a batch holds them), drawn with the batch's world matrix
		// world, into the world at depth k, in space's local coordinates: verts, colours and uvs get 4 entries
		public static void Quad_To_World( Sprite_VType[] src, int index, Matrix4x4 world, float k, Transform space,
		                                  Vector3[] verts, Color[] colours, Vector2[] uvs )
		{
			v2d   sw = App.app.m_window.Get_Size();
			float w  = Mathf.Max( 1.0f, sw.x );
			float h  = Mathf.Max( 1.0f, sw.y );

			for( int i=0; i<4; i++ )
			{
				Sprite_VType v = src[ index + i ];

				Vector3 j   = world.MultiplyPoint3x4( new Vector3( v.px, v.py, v.pz ) );
				v2d     osp = new v2d( (j.x / w) + 0.5f, 0.5f - (j.y / h) );

				verts[ i ]   = space.InverseTransformPoint( Game_World.From_Screen( osp, k ) );
				colours[ i ] = new Color( v.r, v.g, v.b, v.a );
				uvs[ i ]     = new Vector2( v.u, v.v );
			}
		}

		// Hide the parts not used this frame
		public void End()
		{
			for( int i=m_used; i<m_parts.Count; i++ )
			{
				if( m_parts[ i ].renderer.enabled )
					m_parts[ i ].renderer.enabled = false;
			}
		}

		// Nothing to show this frame
		public void Hide()
		{
			m_used = 0;
			End();
		}

		// ----------------------------------------------------------------------------------------------------------
		Part Next_Part()
		{
			if( m_used >= m_parts.Count )
			{
				GameObject go = new GameObject( "Part " + m_parts.Count );

				go.hideFlags = HideFlags.DontSave;
				go.layer     = gameObject.layer;
				go.transform.SetParent( transform, false );

				Part p = new Part();

				p.transform = go.transform;
				p.filter    = go.AddComponent<MeshFilter>();
				p.renderer  = go.AddComponent<MeshRenderer>();
				p.props     = new MaterialPropertyBlock();
				p.mesh      = new Mesh();

				p.mesh.name      = "Iridium Look";
				p.mesh.hideFlags = HideFlags.DontSave;
				p.mesh.MarkDynamic();

				p.filter.sharedMesh = p.mesh;

				p.renderer.shadowCastingMode    = ShadowCastingMode.Off;
				p.renderer.receiveShadows       = false;
				p.renderer.lightProbeUsage      = LightProbeUsage.Off;
				p.renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				p.renderer.enabled              = false;

				m_parts.Add( p );
			}

			return( m_parts[ m_used++ ] );
		}

		void OnDestroy()
		{
			foreach( Part p in m_parts )
			{
				if( p.mesh == null )
					continue;

				if( Application.isPlaying )
					Destroy( p.mesh );
				else
					DestroyImmediate( p.mesh );
			}
		}
	}
}
