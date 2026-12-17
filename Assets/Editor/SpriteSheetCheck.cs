// --------------------------------------------------------------------------------------------------------------
// Sprite sheet check (refactor Phase 2): for every original .spr file, loads the sprite from its SpriteSheet
// asset (Sprite.Load, as the game does) and parses the original file into a second sprite (the editor copy of
// the original parser), then compares every field of the two. Floats are compared bit for bit (any NaN matches any
// NaN) and textures by reference. Also checks the asset holds the parse's messages.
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

		public static int Check()
		{
			s_compared    = 0;
			s_differences = 0;

			List<string> names   = ImportSpriteSheets.Original_Names();
			int          sheets  = 0;
			int          missing = 0;

			GameData.Get().Reset_Lookup();

			foreach( string name in names )
			{
				List<string> errors = new List<string>();
				Sprite       parsed = ImportSpriteSheets.Parse( name, errors );
				SpriteSheet  sheet  = GameData.Get().Find_Sprite_Sheet( JEng.Get_Texture_Path() + name + ".spr" );

				if( (parsed == null) || (sheet == null) )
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
				string b = string.Join( "|", sheet.m_errors ?? new string[ 0 ] );

				s_compared++;

				if( a != b )
					Report( name, "parse messages differ: '" + a + "' vs '" + b + "'" );

				sheets++;
			}

			// Every asset should come from an original file
			int registered = (GameData.Get().m_sprite_sheets != null) ? GameData.Get().m_sprite_sheets.Length : 0;

			if( registered != names.Count )
				Report( "GameData", registered + " sprite sheets registered, " + names.Count + " original files" );

			Debug.Log( "CHECK: sprite sheets vs original .spr files: " + s_differences + " differences in " + s_compared + " values (" +
			           sheets + " sheets, " + missing + " missing)" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Compare( string sheet, string path, object a, object b, Type type )
		{
			// Not state from the file
			if( (path == ".m_jwin") || (path == ".m_version") )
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

				// Bit for bit, except that any NaN matches any NaN (serialisation does not keep the NaN payload; cells set
				// before their texture loaded have a 0 / 0 pixel aspect)
				if( float.IsNaN( (float)a ) && float.IsNaN( (float)b ) )
					return;

				if( BitConverter.SingleToInt32Bits( (float)a ) != BitConverter.SingleToInt32Bits( (float)b ) )
					Report( sheet, path + " " + a + " vs " + b );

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
				Compare( sheet, path + "." + f.Name, f.GetValue( a ), f.GetValue( b ), f.FieldType );
		}

		static void Report( string sheet, string what )
		{
			if( s_differences++ < 20 )
				Debug.LogWarning( "CHECK: sprite sheet " + sheet + ": " + what );
		}
	}
}
