// --------------------------------------------------------------------------------------------------------------
// Enemy_Spawner (refactor Phase 5 step 3): the enemies of the level, a service App owns and runs (App.m_spawner).
// It was NME_Handler's enemy slots with Add, Remove, Clear, Setup, Pause and Resume (C++ NME.cpp); NME_Handler
// keeps the type tables, formations and the looped enemy sounds.
//
// The slots are the C++ array (m_nme, MAX_NME entries, an enemy in the first free slot), so everything that
// walks them (the HUD highlights, collisions, smoke, the editor checks) sees the same order. Add also puts the
// enemy at the end of the game's object list (Game_Objects). Setup makes the level's enemies from the spawn
// markers in the level prefab (Level_Spawn.Spawn, in the order of the TMX objects); step 4 changes it to read
// the placed enemy instances.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.AppDefs;

namespace Iridium
{
	public class Enemy_Spawner
	{
		public NME[] m_nme = new NME[ MAX_NME ];

		// ----------------------------------------------------------------------------------------------------------
		public void Add( NME nme )
		{
			for( uint i=0; i<MAX_NME; i++ )
			{
				if( m_nme[ i ] == null )
				{
					m_nme[ i ] = nme;
					break;
				}
			}

			App.app.m_objects.Add( nme );
		}

		// ----------------------------------------------------------------------------------------------------------
		public void Remove( Object nme )
		{
			if( nme != null )
			{
				// Remove local lookup
				for( uint i=0; i<MAX_NME; i++ )
				{
					if( m_nme[ i ] == nme )
					{
						App.app.m_smoke.Remove_Emitter( nme );

						m_nme[ i ] = null;
					}
				}

				nme.Inform_All();

				// flag system removal
				nme.m_remove = true;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		public void Clear()
		{
			// Free memory
			App.app.m_objects.Clear();

			// Clear pointers
			for( uint i=0; i<MAX_NME; i++ )
				m_nme[ i ] = null;
		}

		// ----------------------------------------------------------------------------------------------------------
		// The level's enemies (C++ NME_Handler::Setup)
		public void Setup()
		{
			App app = App.app;

			Clear();

			app.m_nme.Reset_Level();

			// Refactor Phase 3e: the enemies placed in the level prefab, in the order of the TMX objects (each spawn
			// component makes its enemy as the C++ did from the object: Level_Spawn.Spawn)
			v2d   p, sz;
			float s;

			// Refactor Phase 5 step 5: each enemy lives on its own object in the level copy (fresh for this set up, so
			// the two lists are in the same order)
			Level_Spawn[] placed = app.m_level.m_tiles.m_map.GetComponentsInChildren<Level_Spawn>( true );
			Level_Spawn[] copies = Level_Tiles.World_Copy().GetComponentsInChildren<Level_Spawn>( true );

			for( int n=0; n<placed.Length; n++ )
			{
				Level_Spawn spawn = placed[ n ];

				// Tile index
				s = (float)app.m_level.m_tile_pixel_width;
				p = spawn.Pixel_Pos() / s;

				// Tile position
				p *= app.m_level.m_tile_width;

				// Map is shifted instead of the objects as of 15/5/20

				// Tile size
				sz  = new v2d( spawn.m_size.x, spawn.m_size.y ) / s;
				sz *= app.m_level.m_tile_width;

				spawn.Spawn( this, p, sz, copies[ n ].gameObject );
			}

			app.m_level.m_current.Cache();

			for( uint i=0; i<MAX_NME; i++ )
				if( m_nme[ i ] != null )
					m_nme[ i ].Find_Refs();
		}

		// ----------------------------------------------------------------------------------------------------------
		public void Pause()
		{
			uint i;
			NME  n;

			for( i=0; i<MAX_NME; i++ )
			{
				n = m_nme[ i ];

				if( n != null )
					n.Pause();
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		public void Resume()
		{
			uint i;
			NME  n;

			for( i=0; i<MAX_NME; i++ )
			{
				n = m_nme[ i ];

				if( n != null )
					n.Resume();
			}
		}
	}
}
