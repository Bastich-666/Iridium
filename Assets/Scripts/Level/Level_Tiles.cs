// --------------------------------------------------------------------------------------------------------------
// A level's tile layers during play (refactor Phase 3d): what the game used the loaded TMX map for once the level
// was set up (C++ TMX Control.cpp): the collision and floor scale lookups, the bottom offset, and drawing the layers.
//
// Built from the level prefab (Level_Map) when the levels are set up. The current level's prefab is instantiated
// when it is set up (Instantiate), one instance at a time, and its Tilemaps are what the layers draw.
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
		public Sprite             m_gfx;						// the first tileset's sheet (the tiles drawn)

		public uint               m_num_layers;
		public Level_Tile_Layer[] m_layers;

		public Level_Tile_Layer   m_coll_player;				// Worth checking shortcut
		public Level_Tile_Layer   m_coll_nme;					// Worth checking shortcut

		public float              m_bottom_offset;

		// The one instance of a level prefab (the current level's)
		static Level_Map          s_instance;
		static Level_Tiles        s_instance_of;

		public Level_Tiles()
		{
			m_map           = null;
			m_width         =
			m_height        = 0;
			m_tile_width    =
			m_tile_height   = 0;
			m_gfx           = null;
			m_num_layers    = 0;
			m_layers        = null;
			m_coll_player   = null;
			m_coll_nme      = null;
			m_bottom_offset = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Level_Tiles( Level_Map map, JEng_Window jwin ) : this()
		{
			m_map         = map;
			m_width       = map.m_width;
			m_height      = map.m_height;
			m_tile_width  = map.m_tile_width;
			m_tile_height = map.m_tile_height;

			if( (map.m_tilesets != null) && (map.m_tilesets.Length > 0) && !string.IsNullOrEmpty( map.m_tilesets[ 0 ].m_gfx ) )
			{
				m_gfx = new Sprite( jwin );

				if( !m_gfx.Load( map.m_tilesets[ 0 ].m_gfx ) )
					App.Error( false, "Unable to load texture \"" + map.m_tilesets[ 0 ].m_gfx + "\"\n" );
			}

			Dictionary<TileBase, uint> ids = map.Tile_Ids();

			m_num_layers = (uint)map.m_tile_layers.Length;
			m_layers     = new Level_Tile_Layer[ m_num_layers ];

			for( int i=0; i<m_num_layers; i++ )
				m_layers[ i ] = new Level_Tile_Layer( map.m_tile_layers[ i ], Level_Map.Layer_Data( map.m_tile_layers[ i ], ids ) );

			Find_Layers();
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
		public void Render_Layer( uint layer, float scale, bool add, bool glow )
		{
			scale += m_bottom_offset;

			if( layer < m_num_layers )
			{
				Level_Tile_Layer l = m_layers[ layer ];

				l.Render( scale, add, glow );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Background()
		{
			uint             i;
			Level_Tile_Layer l;

			for( i=0; i<m_num_layers; i++ )
			{
				l = m_layers[ i ];

				if( (l != null) && (l.m_scale < 1.0f) )
					Render_Layer( i, l.m_scale, l.m_add, l.m_glow );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Middle_First()
		{
			uint             i;
			Level_Tile_Layer l;

			for( i=0; i<m_num_layers; i++ )
			{
				l = m_layers[ i ];

				if( (l != null) && (l.m_scale == 1.0f) )
					Render_Layer( i, l.m_scale, l.m_add, l.m_glow );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Middle_Remaining()
		{
			uint             i;
			Level_Tile_Layer l;

			for( i=0; i<m_num_layers; i++ )
			{
				l = m_layers[ i ];

				if( (l != null) && (l.m_scale > 1.0f) && (l.m_scale <= 1.04f) )
					Render_Layer( i, l.m_scale, l.m_add, l.m_glow );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Foreground()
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
							Render_Layer( i, l.m_scale, l.m_add, true );
						}
						else
						{
							Render_Layer( i, l.m_scale, l.m_add, false );
						}
					}
					else
					{
						Render_Layer( i, l.m_scale, l.m_add, false );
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
		public float Find_Scale( uint ix, uint iy )
		{
			uint             l, offset;
			Level_Tile_Layer lyr;
			float            scale;

			offset = (iy * m_width) + ix;

			lyr   = m_layers[ 0 ];
			scale = lyr.m_scale;

			for( l=1; l<m_num_layers; l++ )
			{
				lyr = m_layers[ l ];

				if( lyr.m_data[ offset ] > 0 )
				{
					scale = lyr.m_scale;
				}
			}

			return( scale );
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
		public void Instantiate()
		{
			if( (s_instance_of == this) && (s_instance != null) )
				return;

			Release_Instance();

			s_instance_of = this;
			s_instance    = UnityEngine.Object.Instantiate( m_map );

			s_instance.name      = m_map.name;
			s_instance.hideFlags = HideFlags.DontSave;

			Render_Backend.Adopt( s_instance.transform );

			Texture texture = (m_gfx != null) ? m_gfx.Get_Texture(0) : null;

			for( uint i=0; i<m_num_layers; i++ )
			{
				Level_Tile_Layer l = m_layers[i];

				if( (l != null) && l.m_visible )
					l.Setup_Tilemap( texture, s_instance.m_tile_layers[ i ] );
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

			if( s_instance != null )
			{
				if( Application.isPlaying )
					UnityEngine.Object.Destroy( s_instance.gameObject );
				else
					UnityEngine.Object.DestroyImmediate( s_instance.gameObject );
			}

			s_instance    = null;
			s_instance_of = null;
		}
	}
}
