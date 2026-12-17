// --------------------------------------------------------------------------------------------------------------
// Level check (refactor Phase 3): for every level in the LevelTable, builds the game's TMX_Map from the level
// prefab (Level_Map.Build_TMX, from the Tilemaps and the map objects) and parses the original .tmx file into a second
// one (the original parser), then compares every field of the two. Floats bit for bit, textures by reference,
// sprites by sheet name; the parent links are not followed. Also compares the LevelTable with a fresh read of the
// original levels.txt.
//
// Returns the number of differences; the smoke test logs it.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class LevelCheck
	{
		static int s_compared;
		static int s_differences;

		public static int Check()
		{
			s_compared    = 0;
			s_differences = 0;

			LevelTable table    = GameData.Get().m_levels;
			LevelTable original = ImportLevels.Parse_Table();
			int        levels   = 0;

			if( (table == null) || (original == null) )
			{
				Report( "levels.txt", (table == null) ? "no LevelTable in GameData" : "original not readable" );
			}
			else
			{
				// The table, except the prefab references
				Compare( "levels.txt", ".m_count",     original.m_count,     table.m_count,     typeof( uint ) );
				Compare( "levels.txt", ".m_tutorials", original.m_tutorials, table.m_tutorials, typeof( uint ) );
				Compare( "levels.txt", ".m_levels",    original.m_levels,    table.m_levels,    typeof( LevelTable.Entry[] ) );

				UnityEngine.Object.DestroyImmediate( original );

				// The maps
				foreach( LevelTable.Entry e in table.m_levels )
				{
					if( e.m_map == null )
					{
						Report( e.m_name, "no level prefab" );
						continue;
					}

					TMX_Map parsed = ImportLevels.Parse_Map( e.m_name );

					if( parsed == null )
					{
						Report( e.m_name, "original not readable" );
						continue;
					}

					Level_Map instance = UnityEngine.Object.Instantiate( e.m_map );

					try
					{
						TMX_Map built = instance.Build_TMX( null );

						Compare( e.m_name, "", parsed, built, typeof( TMX_Map ) );
					}
					finally
					{
						UnityEngine.Object.DestroyImmediate( instance.gameObject );
					}

					levels++;
				}
			}

			Debug.Log( "CHECK: levels vs original levels.txt and .tmx files: " + s_differences + " differences in " + s_compared + " values (" + levels + " maps)" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The game's levels (Level.Init: the table and prefabs) against the original Init's reading of levels.txt and
		// the .tmx files. Run before any level is played (tasks and checkpoints change during play).
		public static int Check_Game( App app )
		{
			s_compared    = 0;
			s_differences = 0;

			Level original = new Level();

			original.m_tos_h       = app.m_level.m_tos_h;
			original.m_pos_h       = app.m_level.m_pos_h;
			original.m_tile_width  = app.m_level.m_tile_width;
			original.m_tile_height = app.m_level.m_tile_height;

			ImportLevels.With_Originals( () => { original.Init_From_File(); return( true ); } );

			Compare( "levels", "", original, app.m_level, typeof( Level ) );

			Debug.Log( "CHECK: game levels vs original levels.txt and .tmx files: " + s_differences + " differences in " + s_compared + " values" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Compare( string level, string path, object a, object b, Type type )
		{
			// Back links, and what is not map data
			if( path.EndsWith( ".m_parent", StringComparison.Ordinal ) || path.EndsWith( ".m_map", StringComparison.Ordinal ) ||
			    path.EndsWith( ".m_source", StringComparison.Ordinal ) )
				return;

			if( (a == null) || (b == null) )
			{
				s_compared++;

				if( (a == null) != (b == null) )
					Report( level, path + " null vs not null" );

				return;
			}

			if( type == typeof( Sprite ) )
			{
				s_compared++;

				if( ((Sprite)a).Get_Name() != ((Sprite)b).Get_Name() )
					Report( level, path + " sprite " + ((Sprite)a).Get_Name() + " vs " + ((Sprite)b).Get_Name() );

				return;
			}

			if( typeof( UnityEngine.Object ).IsAssignableFrom( type ) || (type == typeof( Texture )) )
			{
				s_compared++;

				if( !ReferenceEquals( a, b ) )
					Report( level, path + " different object" );

				return;
			}

			if( type == typeof( float ) )
			{
				s_compared++;

				float fa = (float)a, fb = (float)b;

				if( float.IsNaN( fa ) && float.IsNaN( fb ) )
					return;

				if( BitConverter.SingleToInt32Bits( fa ) != BitConverter.SingleToInt32Bits( fb ) )
					Report( level, path + " " + fa.ToString( "R" ) + " vs " + fb.ToString( "R" ) );

				return;
			}

			if( type.IsPrimitive || type.IsEnum || (type == typeof( string )) )
			{
				s_compared++;

				if( !a.Equals( b ) )
					Report( level, path + " " + a + " vs " + b );

				return;
			}

			if( type.IsArray )
			{
				Array aa = (Array)a, ba = (Array)b;

				s_compared++;

				if( aa.Length != ba.Length )
				{
					Report( level, path + " length " + aa.Length + " vs " + ba.Length );
					return;
				}

				for( int i=0; i<aa.Length; i++ )
					Compare( level, path + "[" + i + "]", aa.GetValue( i ), ba.GetValue( i ), type.GetElementType() );

				return;
			}

			// Classes by their actual type (TMX_TLayer_Ex in a TMX_TLayer slot)
			if( !type.IsValueType )
			{
				if( a.GetType() != b.GetType() )
				{
					s_compared++;
					Report( level, path + " type " + a.GetType().Name + " vs " + b.GetType().Name );
					return;
				}

				type = a.GetType();
			}

			for( Type t = type; (t != null) && (t != typeof( object )); t = t.BaseType )
			{
				foreach( FieldInfo f in t.GetFields( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly ) )
					Compare( level, path + "." + f.Name, f.GetValue( a ), f.GetValue( b ), f.FieldType );
			}
		}

		static void Report( string level, string what )
		{
			if( s_differences++ < 20 )
				Debug.LogWarning( "CHECK: level " + level + ": " + what );
		}
	}
}
