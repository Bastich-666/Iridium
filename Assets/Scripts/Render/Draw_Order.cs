// --------------------------------------------------------------------------------------------------------------
// Draw order (rendering stage 7b): the game world draws back to front by sorting layer (Background, Ground,
// Assemblies, Air, Foreground, then Ripple), and inside a layer by the order in layer worked out here from the
// lists of sheets below. The lists are written in the order the sheets draw: a new enemy sheet is added to the one
// for where it flies or sits.
//
// Each sheet has SPAN places, so that what one object shows of a sheet can draw one over another. The assemblies
// draw one after another (the one nearest the ground first), each with its own shadow, engine flames, parts and
// everything mounted on it, so those places depend on the frame's assemblies (Assembly).
//
// Where a picture draws can depend on when it was shown (Now): a sheet with places on the ground, on an assembly
// and in the air (the mines) goes by which of those the object was being drawn for.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	using static GFX_Types;

	public static class Draw_Order
	{
		// The places a sheet has for what one object shows of it, later ones over earlier
		public const int SPAN = 16;

		// The sorting layers, back to front, as Project Settings > Tags and Layers has them
		public enum Layer { Background, Ground, Assemblies, Air, Foreground }

		// The tile layer passes, back to front (Level_Tiles)
		public enum Tile_Pass { Far, Middle, Near, Front }

		// The tile places of one pass: two a level layer (its warning glow, then the layer)
		const int TILE_BLOCK = 128;

		public struct Place
		{
			public Layer layer;
			public int   order;

			public Place( Layer layer, int order )
			{
				this.layer = layer;
				this.order = Mathf.Min( order, short.MaxValue );
			}

			public int  Layer_ID => IDs()[ (int)layer ];

			public bool Over( Place other ) => (layer != other.layer) ? (layer > other.layer) : (order > other.order);

			public bool Same( Place other ) => (layer == other.layer) && (order == other.order);
		}

		// ----------------------------------------------------------------------------------------------------------
		// Background, back to front
		static readonly GFX_Types[] s_background =
		{
			GFX_Background_Nebula, GFX_Background_Blob, GFX_Background_Objects,
		};

		// Then the star layers, each with a sheet of its own, so placed by the layer's number (Stars)

		// Ground, back to front: the far and middle tile layers, these flames, the near middle tile layers, the
		// ground objects, the structures (their ground sheets), then the ground shields and blasts
		static readonly GFX_Types[] s_ground_flames =
		{
			GFX_NME_Engine, GFX_NME_Pusher,
		};

		static readonly GFX_Types[] s_ground_objects =
		{
			GFX_NME_Greeble, GFX_NME_Silo, GFX_NME_Pilon, GFX_Glow_Back, GFX_NME_Homer_Back,
			GFX_NME_Turret_Single, GFX_NME_Turret_Double, GFX_NME_Turret_Triple, GFX_NME_Turret_Gatling,
			GFX_NME_Turret_Up, GFX_NME_Turret_Down, GFX_NME_Turret_Left, GFX_NME_Turret_Right,
			GFX_NME_Silo_b,
		};

		static readonly GFX_Types[] s_ground_effects =
		{
			GFX_Shield_Back, GFX_Explosion_Back,
		};

		// What is mounted on an assembly, over its parts, back to front; then the structures (their mounted sheets)
		static readonly GFX_Types[] s_mounted =
		{
			GFX_NME_Greeble2, GFX_NME_Pilon2, GFX_NME_Homer_Back2, GFX_NME_Silo2,
			GFX_NME_Mines, GFX_NME_Mines_Homing, GFX_NME_Mines_Metal_Sphere,
			GFX_NME_Turret_Single_b, GFX_NME_Turret_Double_b, GFX_NME_Turret_Triple_b, GFX_NME_Turret_Gatling_b,
			GFX_NME_Turret_Up_b, GFX_NME_Turret_Down_b, GFX_NME_Turret_Left_b, GFX_NME_Turret_Right_b,
			GFX_NME_Silo2_b,
		};

		// Air, back to front: the ground smoke, then every flying thing's shadow (one place each)...
		static readonly GFX_Types[] s_air_shadows =
		{
			GFX_Player_Rocket, GFX_Player_Orb, GFX_Player_OutRig,
			GFX_NME_Mines, GFX_NME_Mines_Homing, GFX_NME_Mines_Metal_Sphere,
			GFX_NME_Rocket, GFX_NME_Rocket2, GFX_NME_Rocket3, GFX_NME_Rocket4,
			GFX_NME_Scorpion, GFX_NME_GreenViper, GFX_NME_Vulkron, GFX_NME_PacFlyer, GFX_NME_ScorpionRazzor, GFX_NME_Stripper,
			GFX_NME_StarBlade, GFX_NME_CYD_Spinner, GFX_NME_AngelSpark, GFX_NME_Brooder, GFX_NME_Carper, GFX_NME_SpinSquid,
			GFX_NME_DeathBride, GFX_NME_DestroyerDrone, GFX_NME_Donny, GFX_NME_Drammer, GFX_NME_Fizzer, GFX_NME_Nork,
			GFX_NME_FlyingGrazer, GFX_NME_GroundScout, GFX_NME_Hizzorsaur, GFX_NME_Jerry, GFX_NME_KarStinger, GFX_NME_YellowTorpedo,
			GFX_NME_Krak, GFX_NME_OceanScout, GFX_NME_OctoRan, GFX_NME_Pulsar, GFX_NME_Quadopper, GFX_NME_Vixx_Orton,
			GFX_NME_QuadSquire, GFX_NME_RingScorn, GFX_NME_RojanZipper, GFX_NME_Vulcar, GFX_NME_Hoarder, GFX_NME_Shelley,
			GFX_NME_Asteroid, GFX_NME_Asteroid_2, GFX_NME_Asteroid_3,
			GFX_Player_X360, GFX_Player_Y360, GFX_Player_Enterance,
		};

		// ...then the shots, the ships, the player, and the effects
		static readonly GFX_Types[] s_air =
		{
			GFX_Player_Blaster, GFX_Player_Plasama, GFX_Player_Laser, GFX_Player_Beam, GFX_Player_Rocket, GFX_Player_Orb,

			GFX_NME_Mines, GFX_NME_Mines_Homing, GFX_NME_Mines_Metal_Sphere,
			GFX_NME_Rocket, GFX_NME_Rocket2, GFX_NME_Rocket3, GFX_NME_Rocket4,
			GFX_NME_Scorpion, GFX_NME_GreenViper, GFX_NME_Vulkron, GFX_NME_PacFlyer, GFX_NME_ScorpionRazzor, GFX_NME_Stripper,
			GFX_NME_StarBlade, GFX_NME_CYD_Spinner, GFX_NME_AngelSpark, GFX_NME_Brooder, GFX_NME_Carper, GFX_NME_SpinSquid,
			GFX_NME_DeathBride, GFX_NME_DestroyerDrone, GFX_NME_Donny, GFX_NME_Drammer, GFX_NME_Fizzer, GFX_NME_Nork,
			GFX_NME_FlyingGrazer, GFX_NME_GroundScout, GFX_NME_Hizzorsaur, GFX_NME_Jerry, GFX_NME_KarStinger, GFX_NME_YellowTorpedo,
			GFX_NME_Krak, GFX_NME_OceanScout, GFX_NME_OctoRan, GFX_NME_Pulsar, GFX_NME_Quadopper, GFX_NME_Vixx_Orton,
			GFX_NME_QuadSquire, GFX_NME_RingScorn, GFX_NME_RojanZipper, GFX_NME_Vulcar, GFX_NME_Hoarder, GFX_NME_Shelley,
			GFX_NME_Asteroid, GFX_NME_Asteroid_2, GFX_NME_Asteroid_3,

			GFX_Player_OutRig, GFX_Player_Jets, GFX_Player_X360, GFX_Player_Y360, GFX_Player_Enterance,
			GFX_NME_Shot, GFX_NME_OrbOrange, GFX_NME_OrbSilver, GFX_NME_Laser_Wall,
			GFX_Shield, GFX_Glow, GFX_Explosion, GFX_Bonus, GFX_Smoke, GFX_Shockwave,
		};

		// ----------------------------------------------------------------------------------------------------------
		// A sheet's places outside the assembly it may be mounted on
		struct Sheet_Places
		{
			public bool  has_ground, has_air, has_shadow;
			public Place ground, air, shadow;
			public int   mounted;		// its places among what is mounted on an assembly, -1: none
		}

		static readonly Dictionary<Sprite, Sheet_Places> s_places = new Dictionary<Sprite, Sheet_Places>();

		static App    s_app;						// the sheets s_places was made from
		static Sprite s_engine_mounted;				// the flames of an engine on an assembly
		static int    s_tiles_middle, s_tiles_near, s_stars;

		static int[] s_ids;

		static int[] IDs()
		{
			if( s_ids == null )
			{
				string[] names = System.Enum.GetNames( typeof( Layer ) );

				s_ids = new int[ names.Length ];

				for( int i=0; i<names.Length; i++ )
					s_ids[ i ] = SortingLayer.NameToID( names[ i ] );
			}

			return( s_ids );
		}

		// ----------------------------------------------------------------------------------------------------------
		// This frame's assemblies, in the order they draw: where each one's places start
		struct Block
		{
			public Sprite gfx;		// the assembly's own sheet
			public int    first;
			public int    parts;
			public bool   shadow, engine;
		}

		// A block: the shadow, the engine flames, the parts, then what is mounted
		const int BLOCK_SHADOW = 0;
		const int BLOCK_ENGINE = 1;
		const int BLOCK_PARTS  = BLOCK_ENGINE + SPAN;

		static readonly List<Block> s_blocks = new List<Block>( 8 );
		static int                  s_next_block;
		static int                  s_mounted_count;

		// What App is drawing as a picture is shown
		public enum Stage
		{
			Passes,		// the effects, the ground pass, and what the objects show as they update
			Flames,		// the ground engine flames, shown once before the objects
			Assembly,	// an assembly's parts and what is mounted on it
			Air,		// the air pass
			After,		// after the passes (the objects' own looks, Update_Look)
		}

		public struct Moment
		{
			public Stage stage;
			public int   assembly;
			public int   mounted_on;	// shown after the passes by what is on an assembly: which, counted from 1 (0: none)
		}

		public static Moment Now { get; private set; }

		// App.Render_Game ran this frame: without it no object or effect picture draws
		public static bool Game_Drawn { get; private set; }

		public static void Begin_Frame()
		{
			s_blocks.Clear();

			s_next_block = 0;
			Game_Drawn   = false;
			Now          = new Moment { stage = Stage.Passes };
		}

		public static void Game_Picture()
		{
			Game_Drawn = true;
		}

		public static void Set_Stage( Stage stage )
		{
			Now = new Moment { stage = stage };
		}

		// The next assembly of the frame: its sheet, its parts, and whether it casts a shadow and shows engine flames
		public static void Assembly( Sprite gfx, int parts, bool shadow, bool engine )
		{
			Build();

			parts = Mathf.Max( parts, 1 );

			s_blocks.Add( new Block { gfx = gfx, first = s_next_block, parts = parts, shadow = shadow, engine = engine } );

			s_next_block += BLOCK_PARTS + parts + (s_mounted_count * SPAN);
			Now           = new Moment { stage = Stage.Assembly, assembly = s_blocks.Count - 1 };
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Build()
		{
			App app = App.app;

			if( (s_app == app) && (s_places.Count > 0) )
				return;

			s_app = app;
			s_places.Clear();

			// Background
			int order = 0;

			foreach( GFX_Types g in s_background )
				Add_Air_Or_Ground( app.m_gfx[ g ], new Place( Layer.Background, order++ * SPAN ), true );

			s_stars = order * SPAN;

			// Ground
			s_tiles_middle = TILE_BLOCK;
			order          = TILE_BLOCK * 2;

			foreach( GFX_Types g in s_ground_flames )
			{
				Add_Air_Or_Ground( app.m_gfx[ g ], new Place( Layer.Ground, order ), true );
				order += SPAN;
			}

			s_tiles_near = order;
			order       += TILE_BLOCK;

			foreach( GFX_Types g in s_ground_objects )
			{
				Add_Air_Or_Ground( app.m_gfx[ g ], new Place( Layer.Ground, order ), true );
				order += SPAN;
			}

			for( uint i=0; i<NME_Structure.num_structure_types; i++ )
			{
				Add_Air_Or_Ground( NME_Structure.structure_types[ i ].m_gfx[ 0 ], new Place( Layer.Ground, order ), true );
				order += SPAN;
			}

			foreach( GFX_Types g in s_ground_effects )
			{
				Add_Air_Or_Ground( app.m_gfx[ g ], new Place( Layer.Ground, order ), true );
				order += SPAN;
			}

			// Assemblies: the places within a block
			int mounted = 0;

			foreach( GFX_Types g in s_mounted )
				Add_Mounted( app.m_gfx[ g ], mounted++ );

			for( uint i=0; i<NME_Structure.num_structure_types; i++ )
				Add_Mounted( NME_Structure.structure_types[ i ].m_gfx[ 1 ], mounted++ );

			s_mounted_count  = mounted;
			s_engine_mounted = app.m_gfx[ GFX_NME_Engine2 ];

			// Air
			Add_Air_Or_Ground( app.m_gfx[ GFX_Smoke_Back ], new Place( Layer.Air, 0 ), false );

			order = SPAN;

			foreach( GFX_Types g in s_air_shadows )
				Add_Shadow( app.m_gfx[ g ], new Place( Layer.Air, order++ ) );

			foreach( GFX_Types g in s_air )
			{
				Add_Air_Or_Ground( app.m_gfx[ g ], new Place( Layer.Air, order ), false );
				order += SPAN;
			}
		}

		static Sheet_Places Places( Sprite sheet )
		{
			return( s_places.TryGetValue( sheet, out Sheet_Places p ) ? p : new Sheet_Places { mounted = -1 } );
		}

		static void Add_Air_Or_Ground( Sprite sheet, Place place, bool ground )
		{
			if( sheet == null )
				return;

			Sheet_Places p = Places( sheet );

			if( ground )
			{
				p.has_ground = true;
				p.ground     = place;
			}
			else
			{
				p.has_air = true;
				p.air     = place;
			}

			s_places[ sheet ] = p;
		}

		static void Add_Shadow( Sprite sheet, Place place )
		{
			if( sheet == null )
				return;

			Sheet_Places p = Places( sheet );

			p.has_shadow = true;
			p.shadow     = place;

			s_places[ sheet ] = p;
		}

		static void Add_Mounted( Sprite sheet, int slot )
		{
			if( sheet == null )
				return;

			Sheet_Places p = Places( sheet );

			p.mounted = slot;

			s_places[ sheet ] = p;
		}

		// ----------------------------------------------------------------------------------------------------------
		// sheet's place on an assembly: on the first one from 'from' that shows it, else the last that does
		static bool On_Assembly( Sprite sheet, in Sheet_Places p, int from, out Place place, out int found )
		{
			found = -1;
			place = default;

			for( int i=0; i<s_blocks.Count; i++ )
			{
				Block b     = s_blocks[ i ];
				int   order;

				if( p.mounted >= 0 )
					order = b.first + BLOCK_PARTS + b.parts + (p.mounted * SPAN);
				else if( sheet == s_engine_mounted )
				{
					if( !b.engine )
						continue;

					order = b.first + BLOCK_ENGINE;
				}
				else if( sheet == b.gfx )
					order = b.first + BLOCK_PARTS;
				else
					continue;

				found = i;
				place = new Place( Layer.Assemblies, order );

				if( i >= from )
					break;
			}

			return( found >= 0 );
		}

		// Where a picture of sheet shown at 'when' draws, and its shadow if it has one. False: the sheet has no place
		// this frame, so the picture is not drawn
		public static bool Of( Sprite sheet, Moment when, out Place body, out Place shadow, out bool shadowed )
		{
			body     = default;
			shadow   = default;
			shadowed = false;

			if( !Game_Drawn || (sheet == null) )
				return( false );

			Build();

			Sheet_Places p = Places( sheet );
			Place        place;
			int          found;

			if( when.stage == Stage.Assembly )
			{
				// The assembly's own parts, with their shadow
				if( (when.assembly < s_blocks.Count) && (sheet == s_blocks[ when.assembly ].gfx) )
				{
					Block b = s_blocks[ when.assembly ];

					body     = new Place( Layer.Assemblies, b.first + BLOCK_PARTS );
					shadow   = new Place( Layer.Assemblies, b.first + BLOCK_SHADOW );
					shadowed = b.shadow;
					return( true );
				}

				if( On_Assembly( sheet, p, when.assembly, out place, out found ) )
				{
					body = place;
					return( true );
				}

				// Something of the air fired from what is mounted here keeps its shadow
				if( p.has_air )
				{
					body     = p.air;
					shadow   = p.shadow;
					shadowed = p.has_shadow;
					return( true );
				}

				body = p.ground;
				return( p.has_ground );
			}

			if( (when.stage == Stage.After) || (when.stage == Stage.Air) )
			{
				// What is mounted: on its own assembly. Anything else: on the top one
				int from = (when.mounted_on > 0) ? when.mounted_on - 1 : int.MaxValue;

				if( !p.has_air && On_Assembly( sheet, p, from, out place, out found ) )
				{
					body = place;
					return( true );
				}
			}
			else
			{
				if( p.has_ground )
				{
					body = p.ground;
					return( true );
				}

				if( On_Assembly( sheet, p, 0, out place, out found ) )
				{
					body = place;
					return( true );
				}
			}

			if( p.has_air )
			{
				body     = p.air;
				shadow   = p.shadow;
				shadowed = p.has_shadow;
				return( true );
			}

			body = p.ground;
			return( p.has_ground );
		}

		// The highest of sheet's places, for what draws with the sheet as a whole (the bursts, the debris, the
		// smoke); the back of everything if it has none
		public static Place Top( Sprite sheet )
		{
			Build();

			if( sheet == null )
				return( default );

			Sheet_Places p = Places( sheet );

			if( p.has_air )
				return( p.air );

			if( On_Assembly( sheet, p, int.MaxValue, out Place place, out int found ) )
				return( place );

			return( p.has_ground ? p.ground : default );
		}

		// A star layer's place
		public static Place Stars( int id )
		{
			Build();

			return( new Place( Layer.Background, s_stars + (id * SPAN) ) );
		}

		// A level tile layer's place in its pass (index: the layer's number in the level), and its warning glow's,
		// just under it
		public static void Tiles( Tile_Pass pass, int index, out Place glow, out Place tiles )
		{
			Build();

			int   first = (pass == Tile_Pass.Middle) ? s_tiles_middle : ((pass == Tile_Pass.Near) ? s_tiles_near : 0);
			Layer layer = (pass == Tile_Pass.Front) ? Layer.Foreground : Layer.Ground;

			index = Mathf.Min( index, (TILE_BLOCK / 2) - 1 );

			glow  = new Place( layer, first + (index * 2) );
			tiles = new Place( layer, first + (index * 2) + 1 );
		}
	}
}
