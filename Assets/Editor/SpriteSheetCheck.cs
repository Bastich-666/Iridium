// --------------------------------------------------------------------------------------------------------------
// Sprite sheet check (refactor Phase 2): for every original .spr file, loads the sprite as the game does
// (Sprite.Load, from its SpriteSet or SpriteSheet asset and the Unity sprites) and parses the original file into a
// second sprite (the editor copy of the original parser), then compares every field of the two. Textures are
// compared by reference. Floats may differ by a float step or so (cell UVs come from the sprite rectangles, and no
// float pixel rectangle gives back every .spr number exactly): within one part in a million they are counted and the
// largest is logged, beyond that they are differences. Any NaN matches any NaN. Also checks the parse's messages.
//
// Returns the number of differences; the smoke test logs it.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class SpriteSheetCheck
	{
		static int s_compared;
		static int s_differences;
		static int    s_float_steps;
		static double s_max_step;

		public static int Check()
		{
			s_compared    = 0;
			s_differences = 0;
			s_float_steps = 0;
			s_max_step    = 0.0;

			List<string> names   = ImportSpriteSheets.Original_Names();
			int          sheets  = 0;
			int          missing = 0;

			GameData.Get().Reset_Lookup();

			foreach( string name in names )
			{
				List<string> errors = new List<string>();
				Sprite       parsed = ImportSpriteSheets.Parse( name, errors );
				string       path   = Game_Files.Get_Texture_Path() + name + ".spr";
				SpriteSheet  sheet  = GameData.Get().Find_Sprite_Sheet( path );
				SpriteSet    set    = GameData.Get().Find_Sprite_Set( path );

				if( (sheet != null) && (set != null) )
					Report( name, "both a SpriteSet and a SpriteSheet asset" );

				if( (parsed == null) || ((sheet == null) && (set == null)) )
				{
					Report( name, "missing " + ((parsed == null) ? "original" : "asset") );
					missing++;
					continue;
				}

				Sprite loaded = new Sprite( null );

				if( !loaded.Load( name ) )
				{
					Report( name, "Sprite.Load failed" );
					continue;
				}

				Compare( name, "", parsed, loaded, typeof( Sprite ) );

				string a = string.Join( "|", errors );
				string b = string.Join( "|", ((sheet != null) ? sheet.m_errors : null) ?? new string[ 0 ] );

				s_compared++;

				if( a != b )
					Report( name, "parse messages differ: '" + a + "' vs '" + b + "'" );

				sheets++;
			}

			// Every asset should come from an original file
			int assets     = (GameData.Get().m_sprite_sheets != null) ? GameData.Get().m_sprite_sheets.Length : 0;
			int plain      = (GameData.Get().m_sprite_sets   != null) ? GameData.Get().m_sprite_sets.Length   : 0;
			int registered = assets + plain;

			if( registered != names.Count )
				Report( "GameData", registered + " sprite sheets registered, " + names.Count + " original files" );

			Debug.Log( "CHECK: sprite sheets vs original .spr files: " + s_differences + " differences in " + s_compared + " values (" +
			           sheets + " sheets: " + plain + " plain, " + assets + " assets; " + missing + " missing); " + s_float_steps + " floats within a float step or so, largest " +
			           s_max_step.ToString( "G3" ) + " of the value" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Compare( string sheet, string path, object a, object b, Type type )
		{
			// Not state from the file
			if( (path == ".m_window") || (path == ".m_version") )
				return;

			if( (a == null) || (b == null) )
			{
				s_compared++;

				if( (a == null) != (b == null) )
					Report( sheet, path + " null vs not null" );

				return;
			}

			if( typeof( UnityEngine.Object ).IsAssignableFrom( type ) || (type == typeof( Texture )) )
			{
				s_compared++;

				if( !ReferenceEquals( a, b ) )
					Report( sheet, path + " different object" );

				return;
			}

			if( type == typeof( float ) )
			{
				s_compared++;

				// Any NaN matches any NaN (serialisation does not keep the NaN payload; cells set before their texture
				// loaded have a 0 / 0 pixel aspect)
				float fa = (float)a, fb = (float)b;

				if( float.IsNaN( fa ) && float.IsNaN( fb ) )
					return;

				if( BitConverter.SingleToInt32Bits( fa ) == BitConverter.SingleToInt32Bits( fb ) )
					return;

				double scale = Math.Max( Math.Abs( (double)fa ), Math.Abs( (double)fb ) );
				double step  = (scale > 0.0) ? Math.Abs( (double)fa - (double)fb ) / scale : 0.0;

				if( (step <= 1e-6) || (Math.Abs( (double)fa - (double)fb ) <= 1e-9) )
				{
					s_float_steps++;
					s_max_step = Math.Max( s_max_step, step );
					return;
				}

				Report( sheet, path + " " + fa.ToString( "R" ) + " vs " + fb.ToString( "R" ) );

				return;
			}

			if( type.IsPrimitive || type.IsEnum || (type == typeof( string )) )
			{
				s_compared++;

				if( !a.Equals( b ) )
					Report( sheet, path + " " + a + " vs " + b );

				return;
			}

			if( type.IsArray )
			{
				Array aa = (Array)a, ba = (Array)b;

				s_compared++;

				if( aa.Length != ba.Length )
				{
					Report( sheet, path + " length " + aa.Length + " vs " + ba.Length );
					return;
				}

				for( int i=0; i<aa.Length; i++ )
					Compare( sheet, path + "[" + i + "]", aa.GetValue( i ), ba.GetValue( i ), type.GetElementType() );

				return;
			}

			foreach( FieldInfo f in type.GetFields( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic ) )
			{
				// Only the game's load keeps the Unity sprites; the parse has none
				if( f.Name != "m_unity_sprites" )
					Compare( sheet, path + "." + f.Name, f.GetValue( a ), f.GetValue( b ), f.FieldType );
			}
		}

		static void Report( string sheet, string what )
		{
			if( s_differences++ < 20 )
				Debug.LogWarning( "CHECK: sprite sheet " + sheet + ": " + what );
		}
	}
}
