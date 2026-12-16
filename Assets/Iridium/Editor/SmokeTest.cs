// --------------------------------------------------------------------------------------------------------------
// Headless boot test (development aid, not part of the original game)
//
//   Unity.exe -batchmode -nographics -projectPath <project> -executeMethod Iridium.EditorTools.SmokeTest.Run -quit
//
// Boots App outside play mode, steps frames (Begin_Frame / Update / Render) and pushes past the level intro
// so the game loop runs in C_Active. Logs mode, player and camera positions, and any exception.
// Input devices are not available headless, so the player only coasts on its starting velocity.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Reflection;
using System.Threading;
using UnityEngine;
using static Iridium.IMode;

namespace Iridium.EditorTools
{
	public static class SmokeTest
	{
		public static void Run()
		{
			GameObject go = new GameObject( "SmokeTest App" );

			try
			{
				App app = go.AddComponent<App>();

				Invoke( app, "Awake" );

				Debug.Log( "SMOKE: boot ok, mode " + app.m_mode + ", levels " + app.m_level.m_count + "+" + app.m_level.m_tutorials );

				int frame;

				for( frame=0; frame<2000; frame++ )
				{
					// Skip the (stubbed, black) level preview and the get ready delay
					if( (app.m_mode == C_Level_Intro) && (frame == 5) )
					{
						app.m_mode = C_Get_Ready;
						app.m_timer.Set_Seconds( 0.0f );
					}

					Thread.Sleep( 1 );

					Invoke( app, "Update" );

					if( (frame % 100) == 0 )
					{
						Debug.Log( "SMOKE: frame " + frame + " mode " + app.m_mode +
						           " player " + app.m_player.m_pos.x + "," + app.m_player.m_pos.y +
						           " vec " + app.m_player.m_vec.x + "," + app.m_player.m_vec.y +
						           " cam " + app.m_pos.x + "," + app.m_pos.y +
						           " osp " + app.m_player.m_osp.x + "," + app.m_player.m_osp.y +
						           " health " + app.m_player.m_health + " shield " + app.m_player.m_shield +
						           " cmds " + SpriteBatch_Count() + " nme " + NME_Count( app ) );
					}
				}

				Debug.Log( "SMOKE: finished " + frame + " frames, right edge " + app.m_right_edge +
				           " top " + app.m_top_edge + " bottom " + app.m_bottom_edge +
				           " bottom_offset " + app.m_level.m_tmx.m_bottom_offset +
				           " tos " + app.m_level.m_tos_h + "x" + app.m_level.m_tos_v +
				           " map " + app.m_level.m_map_width + "x" + app.m_level.m_map_height );
			}
			catch( Exception e )
			{
				Debug.LogError( "SMOKE: exception " + e );
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate( go );
			}
		}

		static void Invoke( App app, string method )
		{
			MethodInfo m = typeof( App ).GetMethod( method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null );

			try
			{
				m.Invoke( app, null );
			}
			catch( TargetInvocationException e )
			{
				System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture( e.InnerException ).Throw();
			}
		}

		static string NME_Count( App app )
		{
			int n = 0;
			System.Collections.Generic.Dictionary<string,int> types = new System.Collections.Generic.Dictionary<string,int>();

			foreach( NME e in app.m_nme.m_nme )
			{
				if( e == null )
					continue;

				n++;
				string t = e.GetType().Name;
				types[ t ] = types.TryGetValue( t, out int c ) ? c + 1 : 1;
			}

			string s = n.ToString() + " [";
			foreach( var kv in types )
				s += " " + kv.Key + "=" + kv.Value;

			return( s + " ]" );
		}

		static string SpriteBatch_Count()
		{
			FieldInfo f = typeof( SpriteBatch ).GetField( "s_commands", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public );

			if( f == null )
				return( "?" );

			object v = f.GetValue( null );
			PropertyInfo c = v?.GetType().GetProperty( "Count" );

			return( (c != null) ? c.GetValue( v ).ToString() : "?" );
		}
	}
}
