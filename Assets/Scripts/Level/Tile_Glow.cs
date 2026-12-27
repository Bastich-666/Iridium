// --------------------------------------------------------------------------------------------------------------
// The proximity warning glow of one tile layer: a soft halo just outside the layer's silhouette (Iridium/Tile
// Glow). The halo only depends on the layer's tiles, so it is worked out once, when the level is set up, into
// small textures, and shown on quads that are children of the layer's Tilemap: they move with it.
//
// The layer is cut into chunks across, so that no texture is large and empty stretches take none. For each, the
// tiles are drawn as a silhouette, and the halo is made from that (Tile Glow Bake.shader).
//
// The halo keeps the width it had when it was a screen effect (OUTLINE_WIDTH of the screen's height), given here
// in tiles (Level_Tile_Layer works it out from the layer's scale).
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace Iridium
{
	public class Tile_Glow
	{
		public const float OUTLINE_WIDTH    = 56.0f / 1080.0f;		// halo width, of the screen height
		public const float OUTLINE_SOFTNESS = 1.0f;					// 0 hard edge, 1 fades to nothing at the outer edge

		const int CHUNK       = 64;			// tiles across one texture
		const int MARGIN      = 2;			// tiles of halo round the layer (more than the halo is wide)
		const int MASK_TEXELS = 12;			// per tile: the silhouette
		const int HALO_TEXELS = 6;			// per tile: the halo, which is soft

		class Chunk
		{
			public RectInt       cells;		// the area the halo texture covers
			public Mesh          tiles;		// the tiles that reach into it, in the Tilemap's units
			public RenderTexture halo;
			public MeshRenderer  renderer;
		}

		readonly List<Chunk> m_chunks = new List<Chunk>();
		readonly Tilemap     m_map;
		readonly Vector2     m_radius;		// the halo's width in tiles, across and down
		readonly Material    m_bake;
		UnityEngine.Texture  m_texture;		// the tile sheet (Texture alone is the port's)
		bool                 m_shown;

		static Mesh s_quad;					// (0, 0) to (1, 1)

		static readonly int ID_MainTex = Shader.PropertyToID( "_MainTex" );
		static readonly int ID_Map     = Shader.PropertyToID( "_Map" );
		static readonly int ID_Radius  = Shader.PropertyToID( "_Radius" );

		public static int s_shown;			// quads on this frame (the checks)

		// ----------------------------------------------------------------------------------------------------------
		public Tile_Glow( Tilemap tm, Vector2 radius, Material show, Material bake )
		{
			m_map    = tm;
			m_radius = radius;
			m_bake   = bake;

			if( (show == null) || (bake == null) || (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) )
				return;

			// The layer's tiles
			List<Vector3Int> cells = new List<Vector3Int>();

			foreach( Vector3Int p in tm.cellBounds.allPositionsWithin )
			{
				UnityEngine.Sprite s = tm.GetSprite( p );

				if( s == null )
					continue;

				cells.Add( p );
				m_texture = s.texture;
			}

			if( cells.Count == 0 )
				return;

			int left = int.MaxValue, right = int.MinValue;

			foreach( Vector3Int p in cells )
			{
				left  = Mathf.Min( left,  p.x );
				right = Mathf.Max( right, p.x );
			}

			Make_Quad();

			Vector3 cell  = tm.layoutGrid.cellSize;
			int     layer = tm.gameObject.layer;

			for( int x0=left - MARGIN; x0<(right + 1 + MARGIN); x0+=CHUNK )
			{
				List<Vector3Int> near = new List<Vector3Int>();
				int              x1 = int.MaxValue, x2 = int.MinValue, y1 = int.MaxValue, y2 = int.MinValue;

				foreach( Vector3Int p in cells )
				{
					if( (p.x < (x0 - MARGIN)) || (p.x >= (x0 + CHUNK + MARGIN)) )
						continue;

					near.Add( p );

					x1 = Mathf.Min( x1, p.x );
					x2 = Mathf.Max( x2, p.x );
					y1 = Mathf.Min( y1, p.y );
					y2 = Mathf.Max( y2, p.y );
				}

				if( near.Count == 0 )
					continue;

				int from = Mathf.Max( x0, x1 - MARGIN );
				int to   = Mathf.Min( x0 + CHUNK, x2 + 1 + MARGIN );

				if( to <= from )
					continue;

				Chunk c = new Chunk();

				c.cells = new RectInt( from, y1 - MARGIN, to - from, (y2 - y1) + 1 + (2 * MARGIN) );
				c.tiles = Tile_Mesh( near );

				c.halo            = new RenderTexture( c.cells.width * HALO_TEXELS, c.cells.height * HALO_TEXELS, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear );
				c.halo.name       = "Iridium Halo " + tm.name + " " + m_chunks.Count;
				c.halo.filterMode = FilterMode.Bilinear;
				c.halo.wrapMode   = TextureWrapMode.Clamp;
				c.halo.hideFlags  = HideFlags.DontSave;

				Bake( c );

				GameObject go = new GameObject( "Glow " + m_chunks.Count );

				go.hideFlags = HideFlags.DontSave;
				go.layer     = layer;
				go.transform.SetParent( tm.transform, false );
				go.transform.localPosition = tm.CellToLocal( new Vector3Int( c.cells.x, c.cells.y, 0 ) );
				go.transform.localScale    = new Vector3( c.cells.width * cell.x, c.cells.height * cell.y, 1.0f );

				go.AddComponent<MeshFilter>().sharedMesh = s_quad;

				c.renderer = go.AddComponent<MeshRenderer>();

				c.renderer.sharedMaterial            = show;
				c.renderer.shadowCastingMode         = ShadowCastingMode.Off;
				c.renderer.receiveShadows            = false;
				c.renderer.lightProbeUsage           = LightProbeUsage.Off;
				c.renderer.reflectionProbeUsage      = ReflectionProbeUsage.Off;
				c.renderer.allowOcclusionWhenDynamic = false;
				c.renderer.enabled                   = false;

				MaterialPropertyBlock props = new MaterialPropertyBlock();

				props.SetTexture( ID_MainTex, c.halo );
				c.renderer.SetPropertyBlock( props );

				m_chunks.Add( c );
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// This frame: shown at its place in the draw order (just under its layer), or not at all
		public void Show( bool show, Draw_Order.Place place )
		{
			if( !show && !m_shown )
				return;

			m_shown = show;

			foreach( Chunk c in m_chunks )
			{
				if( c.renderer == null )
					continue;

				if( show )
				{
					// A lost device takes render textures with it
					if( !c.halo.IsCreated() )
						Bake( c );

					c.renderer.sortingLayerID = place.Layer_ID;
					c.renderer.sortingOrder   = place.order;
					s_shown++;
				}

				c.renderer.enabled = show;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		public void Release()
		{
			foreach( Chunk c in m_chunks )
			{
				if( c.halo != null )
				{
					c.halo.Release();
					Destroy( c.halo );
				}

				Destroy( c.tiles );

				if( c.renderer != null )
					Destroy( c.renderer.gameObject );
			}

			m_chunks.Clear();
		}

		// ----------------------------------------------------------------------------------------------------------
		void Bake( Chunk c )
		{
			// The silhouette takes a margin more, for the samples round the halo's edge
			RectInt area = new RectInt( c.cells.x - MARGIN, c.cells.y - MARGIN, c.cells.width + (2 * MARGIN), c.cells.height + (2 * MARGIN) );

			RenderTexture mask = RenderTexture.GetTemporary( area.width * MASK_TEXELS, area.height * MASK_TEXELS, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear );

			mask.filterMode = FilterMode.Bilinear;
			mask.wrapMode   = TextureWrapMode.Clamp;

			Vector3 low  = m_map.CellToLocal( new Vector3Int( area.xMin, area.yMin, 0 ) );
			Vector3 high = m_map.CellToLocal( new Vector3Int( area.xMax, area.yMax, 0 ) );

			MaterialPropertyBlock tiles = new MaterialPropertyBlock();
			MaterialPropertyBlock halo  = new MaterialPropertyBlock();
			CommandBuffer         cmd   = new CommandBuffer();

			cmd.name = "Iridium Tile Glow";

			tiles.SetTexture( ID_MainTex, m_texture );

			cmd.SetRenderTarget( mask );
			cmd.ClearRenderTarget( false, true, Color.clear );
			cmd.SetViewProjectionMatrices( Matrix4x4.identity, Matrix4x4.Ortho( low.x, high.x, low.y, high.y, -1.0f, 1.0f ) );
			cmd.DrawMesh( c.tiles, Matrix4x4.identity, m_bake, 0, 0, tiles );

			halo.SetTexture( ID_MainTex, mask );
			halo.SetVector( ID_Map,    new Vector4( (float)c.cells.width / area.width, (float)c.cells.height / area.height, (float)MARGIN / area.width, (float)MARGIN / area.height ) );
			halo.SetVector( ID_Radius, new Vector4( m_radius.x / area.width, m_radius.y / area.height, OUTLINE_SOFTNESS, 0.0f ) );

			cmd.SetRenderTarget( c.halo );
			cmd.SetViewProjectionMatrices( Matrix4x4.identity, Matrix4x4.Ortho( 0.0f, 1.0f, 0.0f, 1.0f, -1.0f, 1.0f ) );
			cmd.DrawMesh( s_quad, Matrix4x4.identity, m_bake, 0, 1, halo );

			Graphics.ExecuteCommandBuffer( cmd );

			cmd.Release();
			RenderTexture.ReleaseTemporary( mask );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The tiles as one mesh, as the TilemapRenderer draws them
		Mesh Tile_Mesh( List<Vector3Int> cells )
		{
			List<Vector3> pos = new List<Vector3>();
			List<Color>   col = new List<Color>();
			List<Vector2> uv  = new List<Vector2>();
			List<int>     idx = new List<int>();

			foreach( Vector3Int p in cells )
			{
				UnityEngine.Sprite spr = m_map.GetSprite( p );

				Matrix4x4 m      = m_map.GetTransformMatrix( p );
				Vector3   centre = m_map.CellToLocalInterpolated( p + m_map.tileAnchor );
				Color     clr    = m_map.color * m_map.GetColor( p );
				int       first  = pos.Count;

				Vector2[] v = spr.vertices;
				Vector2[] t = spr.uv;
				ushort[]  i = spr.triangles;

				for( int j=0; j<v.Length; j++ )
				{
					pos.Add( centre + m.MultiplyPoint3x4( v[ j ] ) );
					col.Add( clr );
					uv.Add ( t[ j ] );
				}

				for( int j=0; j<i.Length; j++ )
					idx.Add( first + i[ j ] );
			}

			Mesh mesh = new Mesh();

			mesh.name        = "Iridium glow " + m_map.name;
			mesh.hideFlags   = HideFlags.DontSave;
			mesh.indexFormat = (pos.Count > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16;

			mesh.SetVertices ( pos );
			mesh.SetColors   ( col );
			mesh.SetUVs      ( 0, uv );
			mesh.SetTriangles( idx, 0 );

			return( mesh );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Make_Quad()
		{
			if( s_quad != null )
				return;

			s_quad = new Mesh();

			s_quad.name      = "Iridium glow quad";
			s_quad.hideFlags = HideFlags.DontSave;
			s_quad.vertices  = new Vector3[] { new Vector3( 0, 0 ), new Vector3( 0, 1 ), new Vector3( 1, 1 ), new Vector3( 1, 0 ) };
			s_quad.uv        = new Vector2[] { new Vector2( 0, 0 ), new Vector2( 0, 1 ), new Vector2( 1, 1 ), new Vector2( 1, 0 ) };
			s_quad.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Destroy( UnityEngine.Object o )		// (Object alone is the game's)
		{
			if( o == null )
				return;

			if( Application.isPlaying )
				UnityEngine.Object.Destroy( o );
			else
				UnityEngine.Object.DestroyImmediate( o );
		}
	}
}
