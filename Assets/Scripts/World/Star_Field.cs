// --------------------------------------------------------------------------------------------------------------
// One star layer of the level background: its stars in a mesh that is built once and only moved. The mesh is in
// screen units (a screen wide and high, x right, y down the screen), the stars laid out over 2 x 2 screens so that
// scrolling by up to a screen in x and y never runs out; its GameObject is scaled to the screen's size at the back
// of the world (Game_World.BACKGROUND_K).
//
// Made and kept by Effect_Looks, which Star_Layer.Render tells what to show (Stars).
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium
{
	public class Star_Field : MonoBehaviour
	{
		MeshRenderer m_renderer;
		Mesh         m_mesh;

		float m_built_aspect, m_built_size;		// what the mesh was built with
		v2d[] m_built_stars;

		int    m_id;			// the star layer's number, which places it in the draw order
		v2d    m_offset;
		bool   m_show;

		public static Star_Field Make( int id, Transform parent )
		{
			string     name = "Background Stars " + id;
			GameObject go   = new GameObject( name );

			go.hideFlags = HideFlags.DontSave;
			go.transform.SetParent( parent, false );

			if( Game_World.World_Layer() >= 0 )
				go.layer = Game_World.World_Layer();

			Star_Field f = go.AddComponent<Star_Field>();

			f.m_id             = id;
			f.m_mesh           = new Mesh();
			f.m_mesh.name      = name;
			f.m_mesh.hideFlags = HideFlags.DontSave;

			go.AddComponent<MeshFilter>().sharedMesh = f.m_mesh;

			f.m_renderer                      = go.AddComponent<MeshRenderer>();
			f.m_renderer.sharedMaterial       = GameData.Get().m_stars;
			f.m_renderer.shadowCastingMode    = ShadowCastingMode.Off;
			f.m_renderer.receiveShadows       = false;
			f.m_renderer.lightProbeUsage      = LightProbeUsage.Off;
			f.m_renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			f.m_renderer.enabled              = false;

			return( f );
		}

		// Show this frame: stars (screen positions, the sheet's cell cell, size screens wide), moved by offset
		public void Show( Sprite gfx, v2d[] stars, int cell, float size, v2d offset )
		{
			float aspect = App.app.m_window.Get_Viewport_Aspect();

			if( (stars != m_built_stars) || (aspect != m_built_aspect) || (size != m_built_size) )
				Build( gfx, stars, cell, size, aspect );

			m_offset = offset;
			m_show   = true;
		}

		// shown: in a level. Puts the layer where this frame's Show wants it (hidden with none)
		public void Apply( bool shown )
		{
			bool show = m_show && shown && Game_World.Active();

			m_show = false;

			if( m_renderer.enabled != show )
				m_renderer.enabled = show;

			if( !show )
				return;

			float k = Game_World.BACKGROUND_K;
			float g = Game_World.Units() / k;

			transform.position   = Game_World.From_Screen( m_offset, k );
			transform.localScale = new Vector3( g, g * App.app.m_window.Get_Aspect(), 1.0f );

			Draw_Order.Place place = Draw_Order.Stars( m_id );

			m_renderer.sortingLayerID = place.Layer_ID;
			m_renderer.sortingOrder   = place.order;
		}

		void Build( Sprite gfx, v2d[] stars, int cell, float size, float aspect )
		{
			m_built_stars  = stars;
			m_built_aspect = aspect;
			m_built_size   = size;

			UnityEngine.Sprite picture = gfx.Unity_Sprite( cell, out bool flip_x, out bool flip_y );
			Sprite_Cell        c       = gfx.Clamped_Cell( cell );

			m_mesh.Clear();

			if( (picture == null) || (c == null) )
				return;

			Rect      rect = picture.textureRect;
			Texture2D tex  = picture.texture;
			float     u0   = rect.xMin / tex.width,  u1 = rect.xMax / tex.width;
			float     v0   = rect.yMin / tex.height, v1 = rect.yMax / tex.height;
			float     hw   = size * 0.5f;
			float     hh   = (size / c.paspect * aspect) * 0.5f;

			if( flip_x ) { float t = u0; u0 = u1; u1 = t; }
			if( flip_y ) { float t = v0; v0 = v1; v1 = t; }

			List<Vector3> verts = new List<Vector3>( stars.Length * 16 );
			List<Vector2> uvs   = new List<Vector2>( stars.Length * 16 );
			List<int>     tris  = new List<int>( stars.Length * 24 );

			foreach( v2d star in stars )
			{
				for( int copy=0; copy<4; copy++ )
				{
					float x = star.x + ((copy == 1) || (copy == 2) ? 1.0f : 0.0f);
					float y = star.y + ((copy == 2) || (copy == 3) ? 1.0f : 0.0f);
					int   b = verts.Count;

					verts.Add( new Vector3( x - hw, -(y - hh), 0.0f ) );
					verts.Add( new Vector3( x + hw, -(y - hh), 0.0f ) );
					verts.Add( new Vector3( x + hw, -(y + hh), 0.0f ) );
					verts.Add( new Vector3( x - hw, -(y + hh), 0.0f ) );

					uvs.Add( new Vector2( u0, v1 ) );
					uvs.Add( new Vector2( u1, v1 ) );
					uvs.Add( new Vector2( u1, v0 ) );
					uvs.Add( new Vector2( u0, v0 ) );

					tris.Add( b+0 );  tris.Add( b+1 );  tris.Add( b+2 );
					tris.Add( b+0 );  tris.Add( b+2 );  tris.Add( b+3 );
				}
			}

			m_mesh.SetVertices( verts );
			m_mesh.SetUVs( 0, uvs );
			m_mesh.SetTriangles( tris, 0 );
			m_mesh.RecalculateBounds();

			MaterialPropertyBlock props = new MaterialPropertyBlock();

			props.SetTexture( "_MainTex", tex );
			m_renderer.SetPropertyBlock( props );
		}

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
