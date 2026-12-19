// --------------------------------------------------------------------------------------------------------------
// An object's own renderer in the game world (refactor Phase 5 step 2): one sprite frame as a quad.
//
// The object sets it every frame from Update_Look (called by Objects.Sync_Transforms after the object's transform
// is synced), whether or not it is on the screen: Unity culls what the camera cannot see. The quad is built by
// the same code as the sprite batch (Sprite.Quad), taken through the batch's world matrix to its screen position
// and into the world at the object's depth (Game_World.From_Screen), so the world camera sees it exactly where the
// game draws it. Material, shader state and sorting order are the batch's (Render_Backend.Look_State).
//
// Lives on a child "Look" of the object's GameObject (World layer), made on first use; a pooled object that is
// released is deactivated, and the look with it.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium
{
	public class Object_Look : MonoBehaviour
	{
		MeshFilter            m_filter;
		MeshRenderer          m_renderer;
		MaterialPropertyBlock m_props;
		Mesh                  m_mesh;

		readonly Vector3[] m_verts   = new Vector3[ 4 ];
		readonly Color[]   m_colours = new Color[ 4 ];
		readonly Vector2[] m_uvs     = new Vector2[ 4 ];

		static readonly int[]          s_tris = { 0, 1, 2, 0, 2, 3 };
		static readonly Sprite_VType[] s_quad = new Sprite_VType[ 4 ];
		static readonly v3d[]          s_rect = new v3d[ 4 ];
		static readonly RGBA[]         s_clrs = new RGBA[ 4 ];

		// ----------------------------------------------------------------------------------------------------------
		// The object's look (made the first time)
		public static Object_Look Of( Object o )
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

			l.m_filter   = go.AddComponent<MeshFilter>();
			l.m_renderer = go.AddComponent<MeshRenderer>();
			l.m_props    = new MaterialPropertyBlock();
			l.m_mesh     = new Mesh();

			l.m_mesh.name      = "Iridium Look " + o.name;
			l.m_mesh.hideFlags = HideFlags.DontSave;
			l.m_mesh.MarkDynamic();

			l.m_filter.sharedMesh = l.m_mesh;

			l.m_renderer.shadowCastingMode    = ShadowCastingMode.Off;
			l.m_renderer.receiveShadows       = false;
			l.m_renderer.lightProbeUsage      = LightProbeUsage.Off;
			l.m_renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			l.m_renderer.enabled              = false;

			o.m_look = l;

			return( l );
		}

		// ----------------------------------------------------------------------------------------------------------
		// One frame of gfx as Set_Frame( f, cell, o.m_osp, size, angle, colour, flags ) would add it, drawn by a batch
		// rendered with batch_flags
		public void Show( Object o, Sprite gfx, int cell, v2d size, float angle, RGBA colour, uint flags, uint batch_flags )
		{
			Sprite_Cell sc = (gfx != null) ? gfx.Clamped_Cell( cell ) : null;

			if( (sc == null) || !Game_World.Active() )
			{
				Hide();
				return;
			}

			App app = App.app;
			v2d sw  = app.m_jwin.Get_Swap_Chain().Get_Size();
			float w = Mathf.Max( 1.0f, sw.x );
			float h = Mathf.Max( 1.0f, sw.y );

			s_clrs[0] = s_clrs[1] = s_clrs[2] = s_clrs[3] = colour;

			gfx.Quad( sc, o.m_osp, size, angle, s_clrs, flags, s_rect, s_quad, 0 );

			Matrix4x4 world = Render_Backend.World_Matrix( app.m_jwin, new v2d(0,0), new v2d(1,1), 0.0f, batch_flags, 1.0f );
			float     k     = Game_World.Depth_K( o.m_scale );
			Transform t     = transform;

			for( int i=0; i<4; i++ )
			{
				Sprite_VType v = s_quad[ i ];

				Vector3 j   = world.MultiplyPoint3x4( new Vector3( v.px, v.py, v.pz ) );
				v2d     osp = new v2d( (j.x / w) + 0.5f, 0.5f - (j.y / h) );

				m_verts[ i ]   = t.InverseTransformPoint( Game_World.From_Screen( osp, k ) );
				m_colours[ i ] = new Color( v.r, v.g, v.b, v.a );
				m_uvs[ i ]     = new Vector2( v.u, v.v );
			}

			m_mesh.vertices  = m_verts;
			m_mesh.colors    = m_colours;
			m_mesh.uv        = m_uvs;
			m_mesh.triangles = s_tris;
			m_mesh.RecalculateBounds();

			if( !Render_Backend.Look_State( gfx, batch_flags, m_renderer, m_props ) )
			{
				Hide();
				return;
			}

			if( !m_renderer.enabled )
				m_renderer.enabled = true;
		}

		public void Hide()
		{
			if( (m_renderer != null) && m_renderer.enabled )
				m_renderer.enabled = false;
		}

		void OnDestroy()
		{
			if( m_mesh != null )
			{
				if( Application.isPlaying )
					Destroy( m_mesh );
				else
					DestroyImmediate( m_mesh );
			}
		}
	}
}
