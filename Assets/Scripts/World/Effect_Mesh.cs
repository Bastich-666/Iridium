// --------------------------------------------------------------------------------------------------------------
// Effect mesh (refactor Phase 5 step 2): one renderer in the game world for every frame an effect system adds to one
// sprite batch (the explosions, the smoke, the background), rebuilt every frame. Each quad is built as an
// Object_Look part's (Object_Look.World_Quad, Quad_To_World), at its own depth; material, shader state and sorting
// order are the batch's (Render_Backend.Look_State).
//
// Made and kept by Effect_Looks (one per sprite batch, under "Iridium Effects", World layer), which begins every
// mesh before the systems add their quads and ends them after: a mesh with no quads that frame is hidden.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium
{
	public class Effect_Mesh : MonoBehaviour
	{
		Sprite                m_gfx;
		uint                  m_batch_flags;
		MeshRenderer          m_renderer;
		MaterialPropertyBlock m_props;
		Mesh                  m_mesh;

		readonly List<Vector3> m_verts   = new List<Vector3>();
		readonly List<Color>   m_colours = new List<Color>();
		readonly List<Vector2> m_uvs     = new List<Vector2>();
		readonly List<int>     m_tris    = new List<int>();

		readonly Vector3[] m_qv = new Vector3[ 4 ];
		readonly Color[]   m_qc = new Color[ 4 ];
		readonly Vector2[] m_qu = new Vector2[ 4 ];

		public int m_quads;			// quads this frame

		// Effects upgrade: drawn with this material in place of the batch's, its texture a PUFF_TILES x PUFF_TILES
		// flipbook (Puff); null: the batch's own look
		public Material m_puff;

		const int   PUFF_TILES = 5;
		const int   PUFF_FIRST = 5;		// the flipbook's thick, billowing frames (the first are dots, the last all
		const int   PUFF_LAST  = 16;	// but gone: the particle has its own fade)
		const float PUFF_SIZE  = 1.1f;	// a puff fills about this much less of its cell than the sprite it replaces

		// Enhancement (James, 2026-12-23): a puff starts black and turns white before its fade out
		const float PUFF_BLACK = 0.25f;	// progress it is black until
		const float PUFF_WHITE = 0.85f;	// and white from

		// ----------------------------------------------------------------------------------------------------------
		// The mesh for sprite batch gfx, drawn with batch_flags (used until the batch has been drawn once)
		public static Effect_Mesh Make( Sprite gfx, uint batch_flags, string name, Transform parent )
		{
			GameObject go = new GameObject( name );

			go.hideFlags = HideFlags.DontSave;
			go.transform.SetParent( parent, false );

			if( Game_World.World_Layer() >= 0 )
				go.layer = Game_World.World_Layer();

			Effect_Mesh m = go.AddComponent<Effect_Mesh>();

			m.m_gfx         = gfx;
			m.m_batch_flags = batch_flags;
			m.m_props       = new MaterialPropertyBlock();
			m.m_mesh        = new Mesh();

			m.m_mesh.name      = "Iridium Effect Mesh";
			m.m_mesh.hideFlags = HideFlags.DontSave;
			m.m_mesh.MarkDynamic();

			go.AddComponent<MeshFilter>().sharedMesh = m.m_mesh;

			m.m_renderer                      = go.AddComponent<MeshRenderer>();
			m.m_renderer.shadowCastingMode    = ShadowCastingMode.Off;
			m.m_renderer.receiveShadows       = false;
			m.m_renderer.lightProbeUsage      = LightProbeUsage.Off;
			m.m_renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			m.m_renderer.enabled              = false;

			return( m );
		}

		// ----------------------------------------------------------------------------------------------------------
		// No quads yet this frame
		public void Begin()
		{
			m_verts.Clear();
			m_colours.Clear();
			m_uvs.Clear();
			m_tris.Clear();

			m_quads = 0;
		}

		// One frame as m_gfx.Set_Frame( f, cell, pos, size, angle, colour, flags ) adds it, at the depth of game
		// scale scale
		public void Frame( int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags, float scale )
		{
			Frame_K( cell, pos, size, angle, colour, flags, Game_World.Depth_K( scale ) );
		}

		// One smoke particle with the flipbook: as Frame draws the sprite's cell 0, at progress 0..1 of its life
		public void Puff( float progress, v2d pos, float size, float angle, RGBA colour, uint flags, float scale )
		{
			if( !Object_Look.World_Quad( m_gfx, 0, pos, new v2d( size * PUFF_SIZE, -1 ), angle, colour, flags, m_batch_flags,
			                             Game_World.Depth_K( scale ), transform, m_qv, m_qc, m_qu ) )
				return;

			int frame = PUFF_FIRST + (int)(Mathf.Clamp01( progress ) * (PUFF_LAST - PUFF_FIRST) + 0.5f);

			// The frames read left to right from the top row
			Vector2 cell = new Vector2( frame % PUFF_TILES, PUFF_TILES - 1 - (frame / PUFF_TILES) );
			Vector2 lo   = Vector2.Min( Vector2.Min( m_qu[ 0 ], m_qu[ 1 ] ), Vector2.Min( m_qu[ 2 ], m_qu[ 3 ] ) );
			Vector2 hi   = Vector2.Max( Vector2.Max( m_qu[ 0 ], m_qu[ 1 ] ), Vector2.Max( m_qu[ 2 ], m_qu[ 3 ] ) );

			for( int i=0; i<4; i++ )
			{
				float u = (m_qu[ i ].x > (lo.x + hi.x) * 0.5f) ? 1.0f : 0.0f;
				float v = (m_qu[ i ].y > (lo.y + hi.y) * 0.5f) ? 1.0f : 0.0f;

				m_qu[ i ] = (cell + new Vector2( u, v )) / PUFF_TILES;

				float shade = Mathf.InverseLerp( PUFF_BLACK, PUFF_WHITE, progress );

				m_qc[ i ] = new Color( shade, shade, shade, m_qc[ i ].a );
			}

			Add_Quad();
		}

		// The same at depth factor k (the background, at the back of the world)
		public void Frame_K( int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags, float k )
		{
			if( !Object_Look.World_Quad( m_gfx, cell, pos, size, angle, colour, flags, m_batch_flags, k, transform, m_qv, m_qc, m_qu ) )
				return;

			Add_Quad();
		}

		// Every frame m_gfx holds, as m_gfx.Render( pos, (1,1), 0, 0, m_batch_flags ) draws them, at depth factor k
		// (the star layers: their frames are made once and drawn every frame at a scrolled position)
		public void Batch_K( v2d pos, float k )
		{
			if( (m_gfx == null) || (m_gfx.m_vbuffer == null) || !Game_World.Active() )
				return;

			Matrix4x4 world = Render_Backend.World_Matrix( App.app.m_jwin, pos, new v2d(1,1), 0.0f, m_batch_flags, 1.0f );
			int       n     = System.Math.Min( m_gfx.Get_Count(), m_gfx.m_vbuffer.Length / 4 );

			for( int f=0; f<n; f++ )
			{
				Object_Look.Quad_To_World( m_gfx.m_vbuffer, 4 * f, world, k, transform, m_qv, m_qc, m_qu );
				Add_Quad();
			}
		}

		void Add_Quad()
		{
			int b = m_verts.Count;

			m_verts.AddRange( m_qv );
			m_colours.AddRange( m_qc );
			m_uvs.AddRange( m_qu );

			m_tris.Add( b+0 );
			m_tris.Add( b+1 );
			m_tris.Add( b+2 );
			m_tris.Add( b+0 );
			m_tris.Add( b+2 );
			m_tris.Add( b+3 );

			m_quads++;
		}

		// Build the mesh from this frame's quads; hidden with none
		public void End()
		{
			if( m_quads == 0 )
			{
				if( m_renderer.enabled )
					m_renderer.enabled = false;

				return;
			}

			m_mesh.Clear();
			m_mesh.SetVertices( m_verts );
			m_mesh.SetColors( m_colours );
			m_mesh.SetUVs( 0, m_uvs );
			m_mesh.SetTriangles( m_tris, 0 );
			m_mesh.RecalculateBounds();

			if( m_puff != null )
			{
				m_renderer.sharedMaterial = m_puff;
				m_renderer.sortingOrder   = Render_Backend.Look_Order( m_gfx, m_gfx );
			}
			else if( !Render_Backend.Look_State( m_gfx, m_batch_flags, m_renderer, m_props ) )
			{
				m_renderer.enabled = false;
				return;
			}

			if( !m_renderer.enabled )
				m_renderer.enabled = true;
		}

		// ----------------------------------------------------------------------------------------------------------
		void OnDestroy()
		{
			if( m_mesh == null )
				return;

			if( Application.isPlaying )
				Destroy( m_mesh );
			else
				DestroyImmediate( m_mesh );
		}
	}
}
