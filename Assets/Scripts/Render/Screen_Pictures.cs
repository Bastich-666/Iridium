// --------------------------------------------------------------------------------------------------------------
// The front end's pictures: the video, the backgrounds, the title logo, the level intro's art and name entry's
// fireworks, each a quad of its own in front of the screen camera (Game_Cameras). They draw in the order shown in a frame, and what is not
// shown is switched off. Text and widgets are on the UI, over them.
//
// App.LateUpdate calls Begin_Frame and End_Frame round Render. Placement is as for a sprite frame: screen
// coordinates 0..1 from the top left, pos the point of the picture the S_ flags name, a negative height taking it
// from the cell's shape, angles turning about that point in pixels.
//
// The Sprite is only read, for its cells and texture.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium
{
	using static SpriteDefs;

	public static class Screen_Pictures
	{
		// The title logo's wobble: its strength, the three pairs of wave numbers and speeds, and its clock
		public struct Distortion
		{
			public v2d   size, v1, v2, v3;
			public float time;
		}

		struct Effect
		{
			public Sprite gfx;
			public int    cell;
			public v2d    pos, size;
			public float  angle;
			public RGBA   colour;
			public uint   flags;
		}

		static readonly List<MeshRenderer> s_quads   = new List<MeshRenderer>();
		static readonly List<Effect>       s_effects = new List<Effect>();		// waiting for Show_Effects

		static int                   s_used;
		static Transform             s_root;		// at the origin, scaled so the quads are placed in output pixels
		static Mesh                  s_mesh;
		static MaterialPropertyBlock s_block;

		static readonly int ID_MainTex     = Shader.PropertyToID( "_MainTex" );
		static readonly int ID_UVRect      = Shader.PropertyToID( "_UVRect" );
		static readonly int ID_Colour      = Shader.PropertyToID( "_Colour" );
		static readonly int ID_Clamp       = Shader.PropertyToID( "_Clamp" );
		static readonly int ID_Distort     = Shader.PropertyToID( "_Distort" );
		static readonly int ID_DistortSize = Shader.PropertyToID( "_DistortSize" );
		static readonly int ID_V12         = Shader.PropertyToID( "_V12" );
		static readonly int ID_V3          = Shader.PropertyToID( "_V3" );
		static readonly int ID_LogoTime    = Shader.PropertyToID( "_LogoTime" );

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static void Begin_Frame()
		{
			s_used = 0;
			s_effects.Clear();
		}

		// Switches off what this frame did not show
		public static void End_Frame()
		{
			for( int i=s_used; i<s_quads.Count; i++ )
			{
				if( (s_quads[ i ] != null) && s_quads[ i ].enabled )
					s_quads[ i ].enabled = false;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A cell of a sheet (clamped to those it has). flags: S_Addition adds it, S_Clamp clamps the texture
		public static void Show( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags )
		{
			Show_Cell( gfx, cell, pos, size, angle, colour, flags, null );
		}

		// The first cell of a sheet, wobbling
		public static void Show( Sprite gfx, v2d pos, v2d size, RGBA colour, uint flags, Distortion distortion )
		{
			Show_Cell( gfx, 0, pos, size, 0.0f, colour, flags, distortion );
		}

		// All of a texture (a video frame)
		public static void Show( UnityEngine.Texture texture, v2d pos, v2d size, uint flags )
		{
			if( texture != null )
				Place( texture, new Vector4( 0, 0, 1, 1 ), pos, size, 0.0f, RGBA.WHITE, flags, null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A firework's frame, held until Show_Effects (as many of a sheet as the sheet has frames)
		public static void Add_Effect( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags )
		{
			if( gfx != null )
				s_effects.Add( new Effect { gfx = gfx, cell = cell, pos = pos, size = size, angle = angle, colour = colour, flags = flags } );
		}

		// The fireworks, added: a sheet's frames over those of the sheets named before it
		public static void Show_Effects( params Sprite[] sheets )
		{
			foreach( Sprite sheet in sheets )
			{
				int shown = 0;

				foreach( Effect e in s_effects )
				{
					if( (e.gfx != sheet) || (shown >= sheet.Get_Num_Frames()) )
						continue;

					Show( e.gfx, e.cell, e.pos, e.size, e.angle, e.colour, e.flags | S_Addition );
					shown++;
				}
			}

			s_effects.Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		static void Show_Cell( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags, Distortion? distortion )
		{
			if( gfx == null )
				return;

			Sprite_Cell         c       = gfx.Clamped_Cell( cell );
			UnityEngine.Texture texture = gfx.Get_Texture( 0 )?.Get_Texture();

			if( (c == null) || (texture == null) )
				return;

			// Height from the cell's shape
			if( size.y < 0.0f )
			{
				size.y  = size.x / c.paspect;
				size.y *= App.app.m_window.Get_Viewport_Aspect();
			}

			Vector4 uv = new Vector4( c.pos.x, c.pos.y, c.size.x, c.size.y );

			if( c.mirror_u || ((flags & S_Mirror_X) != 0) )   { uv.x += uv.z; uv.z = -uv.z; }
			if( c.mirror_v || ((flags & S_Mirror_Y) != 0) )   { uv.y += uv.w; uv.w = -uv.w; }

			Place( texture, uv, pos, size, angle, colour, flags, distortion );
		}

		static void Place( UnityEngine.Texture texture, Vector4 uv, v2d pos, v2d size, float angle, RGBA colour, uint flags,
		                   Distortion? distortion )
		{
			GameData     data = GameData.Get();
			MeshRenderer quad = Next_Quad();

			if( quad == null )
				return;

			// In pixels, about the screen's middle with y up, as the root has them
			v2d   screen = App.app.m_window.Get_Size();
			float width  = size.x * screen.x;
			float height = size.y * screen.y;

			// The picture's middle from the point the flags put at pos, turned with it
			float cx = 0.0f, cy = 0.0f;

			if( (flags & S_Top)    != 0 )   cy -= height * 0.5f;
			if( (flags & S_Bottom) != 0 )   cy += height * 0.5f;
			if( (flags & S_Left)   != 0 )   cx += width * 0.5f;
			if( (flags & S_Right)  != 0 )   cx -= width * 0.5f;

			float s = MathF.Sin( angle );
			float c = MathF.Cos( angle );

			float x = (pos.x * screen.x) + (cx * c) - (cy * s);
			float y = (pos.y * screen.y) - ((cx * s) + (cy * c));

			Transform t = quad.transform;

			t.localPosition = new Vector3( x - (screen.x * 0.5f), (screen.y * 0.5f) - y, 0.0f );
			t.localRotation = Quaternion.Euler( 0.0f, 0.0f, angle * Mathf.Rad2Deg );
			t.localScale    = new Vector3( width, height, 1.0f );

			quad.sharedMaterial = ((flags & S_Addition) != 0) ? data.m_screen_add : data.m_screen;
			quad.sortingOrder   = s_used - 1;

			if( s_block == null )
				s_block = new MaterialPropertyBlock();

			s_block.Clear();
			s_block.SetTexture( ID_MainTex, texture );
			s_block.SetVector ( ID_UVRect,  uv );
			s_block.SetVector ( ID_Colour,  new Vector4( colour.x, colour.y, colour.z, colour.w ) );
			s_block.SetFloat  ( ID_Clamp,   ((flags & S_Clamp) != 0) ? 1.0f : 0.0f );
			s_block.SetFloat  ( ID_Distort, distortion.HasValue ? 1.0f : 0.0f );

			if( distortion.HasValue )
			{
				Distortion d = distortion.Value;

				s_block.SetVector( ID_DistortSize, new Vector4( d.size.x, d.size.y, 0, 0 ) );
				s_block.SetVector( ID_V12,         new Vector4( d.v1.x, d.v1.y, d.v2.x, d.v2.y ) );
				s_block.SetVector( ID_V3,          new Vector4( d.v3.x, d.v3.y, 0, 0 ) );
				s_block.SetFloat ( ID_LogoTime,    d.time );
			}

			quad.SetPropertyBlock( s_block );

			if( !quad.enabled )
				quad.enabled = true;
		}

		// The quads' root: it spreads the output's pixels over the screen camera's SCREEN_W x SCREEN_H units
		static Transform Root()
		{
			if( s_root == null )
			{
				GameObject go = new GameObject( "Iridium Screen" );

				go.hideFlags = HideFlags.DontSave;
				s_root       = go.transform;
			}

			v2d screen = App.app.m_window.Get_Size();

			s_root.localScale = new Vector3( Game_Cameras.SCREEN_W / Mathf.Max( 1.0f, screen.x ),
			                                 Game_Cameras.SCREEN_H / Mathf.Max( 1.0f, screen.y ), 1.0f );

			return( s_root );
		}

		public static void Shutdown()
		{
			if( s_root != null )
			{
				if( Application.isPlaying )
					UnityEngine.Object.Destroy( s_root.gameObject );
				else
					UnityEngine.Object.DestroyImmediate( s_root.gameObject );
			}

			s_root = null;
			s_used = 0;
			s_quads.Clear();
			s_effects.Clear();
		}

		// The frame's next quad
		static MeshRenderer Next_Quad()
		{
			Transform root = Root();

			if( s_used < s_quads.Count )
			{
				if( s_quads[ s_used ] != null )
					return( s_quads[ s_used++ ] );

				s_quads.Clear();		// their root went with them
				s_used = 0;
			}

			GameObject go = new GameObject( "Screen Picture " + s_quads.Count );

			go.hideFlags = HideFlags.DontSave;
			go.transform.SetParent( root, false );

			if( Game_World.Screen_Layer() >= 0 )
				go.layer = Game_World.Screen_Layer();

			go.AddComponent<MeshFilter>().sharedMesh = Quad_Mesh();

			MeshRenderer r = go.AddComponent<MeshRenderer>();

			r.shadowCastingMode         = ShadowCastingMode.Off;
			r.receiveShadows            = false;
			r.lightProbeUsage           = LightProbeUsage.Off;
			r.reflectionProbeUsage      = ReflectionProbeUsage.Off;
			r.allowOcclusionWhenDynamic = false;

			s_quads.Add( r );
			s_used++;

			return( r );
		}

		// One unit square about the origin
		static Mesh Quad_Mesh()
		{
			if( s_mesh == null )
			{
				s_mesh = new Mesh { name = "Iridium Screen Quad", hideFlags = HideFlags.DontSave };

				s_mesh.vertices  = new[] { new Vector3( -0.5f, 0.5f ), new Vector3( 0.5f, 0.5f ), new Vector3( 0.5f, -0.5f ), new Vector3( -0.5f, -0.5f ) };
				s_mesh.uv        = new[] { new Vector2( 0, 1 ), new Vector2( 1, 1 ), new Vector2( 1, 0 ), new Vector2( 0, 0 ) };
				s_mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
			}

			return( s_mesh );
		}
	}
}
