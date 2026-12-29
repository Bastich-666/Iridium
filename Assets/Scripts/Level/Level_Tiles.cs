// --------------------------------------------------------------------------------------------------------------
// A level's tile layers during play (refactor Phase 3d): what the game used the loaded TMX map for once the level
// was set up (C++ TMX Control.cpp): the collision and floor scale lookups, the bottom offset, and drawing the layers.
//
// Built from the level prefab (Level_Map) and its baked grids (Level_Grids, refactor Phase 3f) when the levels are
// set up. The current level's prefab is instantiated when it is set up (Instantiate), one instance at a time, and
// its Tilemaps are what the layers draw.
// Refactor Phase 5: that instance is the level in the game world (Game_World), at the origin on the World layer,
// with its markers at their depths; the world camera shows it (the backend's flat copy went after the switch).
// Editor/LevelCheck.cs compares this with the same values worked out from a fresh parse of the original .tmx.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Iridium
{
	public class Level_Tiles
	{
		public Level_Map          m_map;						// the prefab
		public uint               m_width, m_height;			// tiles
		public uint               m_tile_width, m_tile_height;	// pixels per tile

		public uint               m_num_layers;
		public Level_Tile_Layer[] m_layers;

		public Level_Tile_Layer   m_coll_player;				// Worth checking shortcut
		public Level_Tile_Layer   m_coll_nme;					// Worth checking shortcut

		public byte[]             m_scale_layer;				// per cell: the layer whose scale Find_Scale gives (Level_Grids)

		public float              m_bottom_offset;

		// The one instance of a level prefab (the current level's): the level in the world (Game_World), at the
		// origin on the World layer
		static Level_Tiles        s_instance_of;
		static Level_Map          s_world;

		// The layers drawn this frame and in the last (Level_Tile_Layer.Show)
		static HashSet<Level_Tile_Layer> s_shown = new HashSet<Level_Tile_Layer>();
		static HashSet<Level_Tile_Layer> s_drawn = new HashSet<Level_Tile_Layer>();

		public static int s_tile_draws;			// tile layers shown in the last frame (smoke test)

		public static void Begin_Frame()
		{
			s_drawn.Clear();

			s_tile_draws      = 0;
			Tile_Glow.s_shown = 0;
		}

		public static void Drawn( Level_Tile_Layer layer )
		{
			s_drawn.Add( layer );
		}

		// After the frame has drawn: the layers shown before and not in it are hidden
		public static void End_Frame()
		{
			foreach( Level_Tile_Layer l in s_shown )
			{
				if( !s_drawn.Contains( l ) )
					l.Hide();
			}

			s_tile_draws = s_drawn.Count;

			HashSet<Level_Tile_Layer> t = s_shown;

			s_shown = s_drawn;
			s_drawn = t;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Level_Tiles()
		{
			m_map           = null;
			m_width         =
			m_height        = 0;
			m_tile_width    =
			m_tile_height   = 0;
			m_num_layers    = 0;
			m_layers        = null;
			m_coll_player   = null;
			m_coll_nme      = null;
			m_scale_layer   = null;
			m_bottom_offset = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Level_Tiles( Level_Map map, Level_Grids grids ) : this()
		{
			if( (grids == null) || (grids.m_width != map.m_width) || (grids.m_height != map.m_height) || (grids.m_num_layers != map.m_tile_layers.Length) )
				App.Error( true, "Level grids missing or out of date for \"" + map.name + "\" (run Iridium > Bake Level Grids)" );

			m_map         = map;
			m_width       = map.m_width;
			m_height      = map.m_height;
			m_tile_width  = map.m_tile_width;
			m_tile_height = map.m_tile_height;

			m_num_layers = (uint)map.m_tile_layers.Length;
			m_layers     = new Level_Tile_Layer[ m_num_layers ];

			for( int i=0; i<m_num_layers; i++ )
			{
				// The layer's own width (layer 0 of Level 05 Stage 01 is narrower than the map), in slots of the map's
				bool[] columns = new bool[ map.m_tile_layers[ i ].m_width ];

				for( int x=0; x<columns.Length; x++ )
					columns[ x ] = (grids.m_columns[ (i * m_width) + x ] != 0);

				m_layers[ i ] = new Level_Tile_Layer( map.m_tile_layers[ i ], columns );
			}

			Find_Layers();

			// The collision layers' values
			if( m_coll_player != null )
				m_coll_player.m_data = (uint[])grids.m_coll_player.Clone();

			if( m_coll_nme != null )
				m_coll_nme.m_data = (uint[])grids.m_coll_nme.Clone();

			m_scale_layer = (byte[])grids.m_scale_layer.Clone();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The collision layers by name, the last match of each (Find_Layers; the grid bake uses the same rule)
		public static void Find_Coll_Layers( string[] names, out int player, out int nme )
		{
			player = -1;
			nme    = -1;

			for( int i=0; i<names.Length; i++ )
			{
				if( string.Equals( names[ i ], "Coll_Player", StringComparison.OrdinalIgnoreCase ) )
					player = i;

				if( string.Equals( names[ i ], "Coll_NME", StringComparison.OrdinalIgnoreCase ) )
					nme = i;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The collision layers and the bottom offset, as the C++ TMX::Load did once the layers were in
		public void Find_Layers()
		{
			uint             i;
			Level_Tile_Layer bottom;

			// Find paths layer if any
			for( i=0; i<m_num_layers; i++ )
			{
				if( (m_layers[i] != null) && string.Equals( m_layers[i].m_name, "Coll_Player", StringComparison.OrdinalIgnoreCase ) )
					m_coll_player = m_layers[i];

				if( (m_layers[i] != null) && string.Equals( m_layers[i].m_name, "Coll_NME", StringComparison.OrdinalIgnoreCase ) )
					m_coll_nme = m_layers[i];
			}

			// Bottom offset
			bottom          = m_layers[0];
			m_bottom_offset = 1.01f - bottom.m_scale;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Show_Layer( uint layer, float scale, bool glow, Draw_Order.Tile_Pass pass )
		{
			scale += m_bottom_offset;

			if( layer < m_num_layers )
			{
				Level_Tile_Layer l = m_layers[ layer ];

				l.Show( scale, glow, pass, (int)layer );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The rock drawn under a point of the screen, for a scorch mark: the depth factor of the nearest layer at or
		// behind depth factor k with a tile there, or failing that within reach (screen widths) of it. Things stand up
		// to ROCK_GAP in front of their rock. Additive layers are light, not rock
		public bool Rock_Under( v2d osp, float k, float reach, out float rock_k )
		{
			const float ROCK_GAP = 0.26f;

			rock_k = 0.0f;

			if( !Game_World.Active() )
				return( false );

			float up = reach * App.app.m_window.Get_Aspect();

			for( int pass = 0; pass < 2; pass++ )
			{
				bool found = false;

				for( uint i=0; i<m_num_layers; i++ )
				{
					Level_Tile_Layer l = m_layers[ i ];

					if( (l == null) || !l.m_visible || l.m_add || (l.m_map == null) )
						continue;

					float lk = l.m_scale + m_bottom_offset;

					if( (lk > (k + 0.005f)) || (lk < (k - ROCK_GAP)) || (found && (lk <= rock_k)) )
						continue;

					bool here = (pass == 0) ? Tile_At( l, osp, lk )
					                        : Tile_At( l, osp + new v2d(-reach, 0.0f), lk ) || Tile_At( l, osp + new v2d(reach, 0.0f), lk ) ||
					                          Tile_At( l, osp + new v2d(0.0f, -up),    lk ) || Tile_At( l, osp + new v2d(0.0f, up),    lk );

					if( here )
					{
						found  = true;
						rock_k = lk;
					}
				}

				if( found )
					return( true );
			}

			return( false );
		}

		static bool Tile_At( Level_Tile_Layer layer, v2d osp, float k )
		{
			Vector3 at = Game_World.From_Screen( osp, k );

			at.z = layer.m_map.transform.position.z;

			return( layer.m_map.HasTile( layer.m_map.WorldToCell( at ) ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Show_Background()
		{
			uint             i;
			Level_Tile_Layer l;

			for( i=0; i<m_num_layers; i++ )
			{
				l = m_layers[ i ];

				if( (l != null) && (l.m_scale < 1.0f) )
					Show_Layer( i, l.m_scale, l.m_glow, Draw_Order.Tile_Pass.Far );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Show_Middle_First()
		{
			uint             i;
			Level_Tile_Layer l;

			for( i=0; i<m_num_layers; i++ )
			{
				l = m_layers[ i ];

				if( (l != null) && (l.m_scale == 1.0f) )
					Show_Layer( i, l.m_scale, l.m_glow, Draw_Order.Tile_Pass.Middle );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Show_Middle_Remaining()
		{
			uint             i;
			Level_Tile_Layer l;

			for( i=0; i<m_num_layers; i++ )
			{
				l = m_layers[ i ];

				if( (l != null) && (l.m_scale > 1.0f) && (l.m_scale <= 1.04f) )
					Show_Layer( i, l.m_scale, l.m_glow, Draw_Order.Tile_Pass.Near );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Show_Foreground()
		{
			App              app = App.app;
			uint             i, glow;
			Level_Tile_Layer l;

			if( app.m_proximity == 0 )
				glow = m_num_layers;
			else if( app.m_proximity == 1 )
				glow = 1;
			else
				glow = 0;

			for( i=0; i<m_num_layers; i++ )
			{
				l = m_layers[ i ];

				if( (l != null) && (l.m_scale > 1.04f) )
				{
					if( glow > 0 )
					{
						if( l.m_glow )
						{
							glow--;
							Show_Layer( i, l.m_scale, true, Draw_Order.Tile_Pass.Front );
						}
						else
						{
							Show_Layer( i, l.m_scale, false, Draw_Order.Tile_Pass.Front );
						}
					}
					else
					{
						Show_Layer( i, l.m_scale, false, Draw_Order.Tile_Pass.Front );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll( Level_Tile_Layer layer, v2d pos )
		{
			if( layer != null )
			{
				App app = App.app;

				if( pos.x < 0.0f ) pos.x = 0.0f;
				if( pos.y < 0.0f ) pos.y = 0.0f;

				v2d sz = new v2d( m_width * app.m_level.m_tile_width, m_height * app.m_level.m_tile_width );

				if( pos.x >= sz.x ) pos.x = sz.x-0.01f;
				if( pos.y >= sz.y ) pos.y = sz.y-0.01f;

				v2d  p  = pos / sz;
				uint ix = (uint)(p.x * (float)m_width);
				uint iy = (uint)(p.y * (float)m_height);

				uint offset = (iy * m_width) + ix;
				uint id     = layer.m_data[ offset ];

				return( id );
			}

			return( 0 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll_Player( v2d pos )
		{
			return( Check_Coll( m_coll_player, pos ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll_NME( v2d pos )
		{
			return( Check_Coll( m_coll_nme, pos ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The C++ walked the layers from 1 up and took the scale of the last with a value in the cell (else layer 0's);
		// that layer is baked per cell. ORIGINAL BUG: it read every layer at the map's offsets, so a layer narrower than
		// the map (Level 05 Stage 01: 700 of 720 tiles) is read with its rows shifted (baked as the C++ read it)
		public float Find_Scale( uint ix, uint iy )
		{
			uint offset = (iy * m_width) + ix;

			return( m_layers[ m_scale_layer[ offset ] ].m_scale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Find_Scale( v2d pos )
		{
			App app = App.app;

			if( pos.x < 0.0f ) pos.x = 0.0f;
			if( pos.y < 0.0f ) pos.y = 0.0f;

			v2d sz = new v2d( m_width * app.m_level.m_tile_width, m_height * app.m_level.m_tile_width );

			if( pos.x >= sz.x ) pos.x = sz.x-0.01f;
			if( pos.y >= sz.y ) pos.y = sz.y-0.01f;

			v2d  p  = pos / sz;
			uint ix = (uint)(p.x * (float)m_width);
			uint iy = (uint)(p.y * (float)m_height);

			float scale = Find_Scale( ix, iy );

			return( scale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Make this level's instance the one drawn (the C++ built its section sprites here: Generate_Buffers)
		// Refactor Phase 5 step 5: a fresh copy every level set up, as the enemies live on its objects
		public void Instantiate()
		{
			Release_Instance();

			s_instance_of = this;

			// At the origin: the prefab's own space is the world. What is placed in the level is read from the
			// prefab asset (Enemy_Spawner.Setup); the instance's markers show where it went (Place_Markers).
			s_world = UnityEngine.Object.Instantiate( m_map );

			s_world.name      = "World: " + m_map.name;
			s_world.hideFlags = HideFlags.DontSave;
			s_world.transform.SetPositionAndRotation( Vector3.zero, Quaternion.identity );
			s_world.transform.localScale = Vector3.one;

			Game_World.Set_Layer( s_world.gameObject, Game_World.World_Layer() );
			Game_World.Set_Level( s_world.GetComponent<Grid>().cellSize.x );

			for( uint i=0; i<m_num_layers; i++ )
			{
				Level_Tile_Layer l     = m_layers[i];
				Map_Tile_Layer   world = s_world.m_tile_layers[ i ];

				if( (l != null) && l.m_visible )
					l.Setup_Tilemap( world, l.m_scale + m_bottom_offset );
				else
					world.GetComponent<TilemapRenderer>().enabled = false;		// not drawn in the game either
			}

			Place_Markers();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The game is closing: the glow halos' textures are no scene objects, so they are freed here
		public static void Shutdown()
		{
			s_shown.Clear();
			s_drawn.Clear();

			if( s_instance_of == null )
				return;

			foreach( Level_Tile_Layer l in s_instance_of.m_layers )
				l?.Release_Tilemap();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static Level_Map World_Copy()
		{
			return( s_world );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Everything placed in the world copy (spawns, paths, collision polygons, checkpoints, the exit) goes where
		// the game puts what it makes from it: its game position as Enemy_Spawner.Setup works it out, at the depth of
		// its scale (Game_World.From_Game). A path or polygon keeps its points as offsets in the object's own units,
		// which land on the path the enemy flies (the world scale per game unit is the pixel scale per game unit).
		void Place_Markers()
		{
			App   app = App.app;
			float s   = (float)m_tile_width;

			foreach( Level_Placed p in s_world.GetComponentsInChildren<Level_Placed>( true ) )
			{
				v2d pos = ((p.Pixel_Pos() + p.Handle_Offset()) / s) * app.m_level.m_tile_width;

				p.transform.position = Game_World.From_Game( pos, Game_World.Depth_K( p.m_scale ) );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		static void Release_Instance()
		{
			if( s_instance_of != null )
			{
				for( uint i=0; i<s_instance_of.m_num_layers; i++ )
				{
					Level_Tile_Layer l = s_instance_of.m_layers[i];

					if( l != null )
						l.Release_Tilemap();
				}
			}

			if( s_world != null )
			{
				// The enemies living on the copy go with it (the game's list is cleared by the set up that follows)
				foreach( Object o in s_world.GetComponentsInChildren<Object>( true ) )
					Objects.Release( o );

				// Destroy waits for the end of the frame: hidden at once
				s_world.gameObject.SetActive( false );

				if( Application.isPlaying )
					UnityEngine.Object.Destroy( s_world.gameObject );
				else
					UnityEngine.Object.DestroyImmediate( s_world.gameObject );
			}

			s_instance_of = null;
			s_world       = null;

			Game_World.Set_Level( 0.0f );
		}
	}
}
