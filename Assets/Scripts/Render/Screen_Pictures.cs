// --------------------------------------------------------------------------------------------------------------
// The front end's pictures: the video, the backgrounds, the title logo, the level intro's art and name entry's
// fireworks. Each is an object in the scene (Screen_Picture) under "Iridium Screen", in front of the screen camera
// (Game_Cameras), made by Iridium > Setup Scene. Each has its place in the draw order (below); the screen that wants
// one shows it each frame, and what is not shown is switched off. Text and widgets are on the UI, over them.
//
// App.LateUpdate calls Begin_Frame and End_Frame round Render.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium
{
	using static SpriteDefs;

	public class Screen_Pictures : MonoBehaviour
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
			public Anchor anchor;
		}

		// The draw order, back to front. The highlights and fireworks are several pictures, one after another
		const int ORDER_VIDEO        = 0;
		const int ORDER_SHOP         = 10;
		const int ORDER_INTRO        = 11;
		const int ORDER_INTRO_MAP    = 12;
		const int ORDER_HIGHLIGHTS   = 20;
		const int ORDER_INTRO_BOTTOM = 100;
		const int ORDER_INTRO_TOP    = 101;
		const int ORDER_LOGO         = 110;
		const int ORDER_NAME_ENTRY   = 120;
		const int ORDER_FIREWORKS    = 130;

		[SerializeField] Screen_Picture m_video;
		[SerializeField] Screen_Picture m_shop_background;
		[SerializeField] Screen_Picture m_intro_background;
		[SerializeField] Screen_Picture m_intro_map;
		[SerializeField] Screen_Picture m_intro_bottom;
		[SerializeField] Screen_Picture m_intro_top;
		[SerializeField] Screen_Picture m_logo;
		[SerializeField] Screen_Picture m_name_entry_background;

		// Pools: the scene holds the first of each, more are copied from it as they are wanted
		[SerializeField] List<Screen_Picture> m_highlights = new List<Screen_Picture>();
		[SerializeField] List<Screen_Picture> m_fireworks  = new List<Screen_Picture>();

		readonly List<Effect> m_effects = new List<Effect>();		// waiting for Show_Effects

		int m_highlights_used, m_fireworks_used;

		static Screen_Pictures s_scene;

		public static int Frame { get; private set; }

		public static Screen_Picture Video                 => Scene().m_video;
		public static Screen_Picture Shop_Background       => Scene().m_shop_background;
		public static Screen_Picture Intro_Background      => Scene().m_intro_background;
		public static Screen_Picture Intro_Map             => Scene().m_intro_map;
		public static Screen_Picture Intro_Bottom          => Scene().m_intro_bottom;
		public static Screen_Picture Intro_Top             => Scene().m_intro_top;
		public static Screen_Picture Logo                  => Scene().m_logo;
		public static Screen_Picture Name_Entry_Background => Scene().m_name_entry_background;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static void Begin_Frame()
		{
			Screen_Pictures scene = Scene();

			Frame++;

			scene.m_highlights_used = 0;
			scene.m_fireworks_used  = 0;
			scene.m_effects.Clear();

			// The root spreads the output's pixels over the screen camera's SCREEN_W x SCREEN_H units
			v2d     screen = App.app.m_window.Get_Size();
			Vector3 scale  = new Vector3( Game_Cameras.SCREEN_W / Mathf.Max( 1.0f, screen.x ),
			                              Game_Cameras.SCREEN_H / Mathf.Max( 1.0f, screen.y ), 1.0f );

			if( !scene.transform.localScale.Equals( scale ) )
				scene.transform.localScale = scale;
		}

		// Switches off what this frame did not show
		public static void End_Frame()
		{
			foreach( Screen_Picture p in Scene().All() )
				p.Hide_Unless_Shown( Frame );
		}

		// Everything off, to be set up from nothing when next shown
		public static void Shutdown()
		{
			if( s_scene != null )
			{
				foreach( Screen_Picture p in s_scene.All() )
					p.Hide();

				s_scene.m_effects.Clear();
			}

			s_scene = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The frame's next task highlight on the level intro's map
		public static Screen_Picture Next_Highlight()
		{
			Screen_Pictures scene = Scene();

			return( Next( scene.m_highlights, ref scene.m_highlights_used, ORDER_HIGHLIGHTS ) );
		}

		// A firework's frame, held until Show_Effects (as many of a sheet as the sheet has frames)
		public static void Add_Effect( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, Anchor anchor )
		{
			if( gfx != null )
				Scene().m_effects.Add( new Effect { gfx = gfx, cell = cell, pos = pos, size = size, angle = angle, colour = colour,
				                                    anchor = anchor } );
		}

		// The fireworks, added: a sheet's frames over those of the sheets named before it
		public static void Show_Effects( params Sprite[] sheets )
		{
			Screen_Pictures scene = Scene();

			foreach( Sprite sheet in sheets )
			{
				int shown = 0;

				foreach( Effect e in scene.m_effects )
				{
					if( (e.gfx != sheet) || (shown >= sheet.Get_Num_Frames()) )
						continue;

					Next( scene.m_fireworks, ref scene.m_fireworks_used, ORDER_FIREWORKS )
						.Show( e.gfx, e.cell, e.pos, e.size, e.angle, e.colour, e.anchor, Blend.Add );
					shown++;
				}
			}

			scene.m_effects.Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The scene's pictures, made as the game runs if the scene has none
		static Screen_Pictures Scene()
		{
			if( s_scene == null )
				s_scene = UnityEngine.Object.FindFirstObjectByType<Screen_Pictures>();

			if( s_scene == null )
			{
				Debug.LogWarning( "Iridium: the scene has no front end pictures (Iridium > Setup Scene)" );
				s_scene = Make();
			}

			return( s_scene );
		}

		IEnumerable<Screen_Picture> All()
		{
			yield return m_video;
			yield return m_shop_background;
			yield return m_intro_background;
			yield return m_intro_map;
			yield return m_intro_bottom;
			yield return m_intro_top;
			yield return m_logo;
			yield return m_name_entry_background;

			foreach( Screen_Picture p in m_highlights )
			{
				if( p != null )
					yield return p;
			}

			foreach( Screen_Picture p in m_fireworks )
			{
				if( p != null )
					yield return p;
			}
		}

		static Screen_Picture Next( List<Screen_Picture> pool, ref int used, int order )
		{
			// Copies go when the game that made them does
			while( (pool.Count > 1) && (pool[ pool.Count - 1 ] == null) )
				pool.RemoveAt( pool.Count - 1 );

			if( used == pool.Count )
			{
				Screen_Picture copy = Instantiate( pool[ 0 ], pool[ 0 ].transform.parent );

				copy.name      = pool[ 0 ].name.TrimEnd( ' ', '0' ) + " " + pool.Count;
				copy.hideFlags = HideFlags.DontSave;
				copy.GetComponent<MeshRenderer>().sortingOrder = order + pool.Count;
				copy.Hide();

				pool.Add( copy );
			}

			return( pool[ used++ ] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The "Iridium Screen" object and its pictures, all switched off (Iridium > Setup Scene saves them in the scene)
		public static Screen_Pictures Make()
		{
			Screen_Pictures scene = new GameObject( "Iridium Screen" ).AddComponent<Screen_Pictures>();
			Transform       root  = scene.transform;

			scene.m_video                 = Picture( root, "Video",                  ORDER_VIDEO );
			scene.m_shop_background       = Picture( root, "Shop Background",        ORDER_SHOP );
			scene.m_intro_background      = Picture( root, "Level Intro Background", ORDER_INTRO );
			scene.m_intro_map             = Picture( root, "Level Intro Map",        ORDER_INTRO_MAP );
			scene.m_highlights            = new List<Screen_Picture> { Picture( root, "Level Intro Highlight 0", ORDER_HIGHLIGHTS ) };
			scene.m_intro_bottom          = Picture( root, "Level Intro Bottom",     ORDER_INTRO_BOTTOM );
			scene.m_intro_top             = Picture( root, "Level Intro Top",        ORDER_INTRO_TOP );
			scene.m_logo                  = Picture( root, "Title Logo",             ORDER_LOGO );
			scene.m_name_entry_background = Picture( root, "Name Entry Background",  ORDER_NAME_ENTRY );
			scene.m_fireworks             = new List<Screen_Picture> { Picture( root, "Firework 0", ORDER_FIREWORKS ) };

			return( scene );
		}

		static Screen_Picture Picture( Transform root, string name, int order )
		{
			GameObject go = new GameObject( name );

			go.transform.SetParent( root, false );

			if( Game_World.Screen_Layer() >= 0 )
				go.layer = Game_World.Screen_Layer();

			go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>( "Quad.fbx" );

			MeshRenderer r = go.AddComponent<MeshRenderer>();

			r.shadowCastingMode         = ShadowCastingMode.Off;
			r.receiveShadows            = false;
			r.lightProbeUsage           = LightProbeUsage.Off;
			r.reflectionProbeUsage      = ReflectionProbeUsage.Off;
			r.allowOcclusionWhenDynamic = false;
			r.sortingOrder              = order;
			r.enabled                   = false;

			return( go.AddComponent<Screen_Picture>() );
		}
	}
}
