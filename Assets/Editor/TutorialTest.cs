// --------------------------------------------------------------------------------------------------------------
// Headless tutorial 3 check (development aid, not part of the original game)
//
//   Unity.exe -batchmode -nographics -projectPath <project> -executeMethod Iridium.EditorTools.TutorialTest.Run -quit
//
// Starts tutorial 3, lists every task target, then destroys them one at a time (health to 0, player kept alive
// and parked beside the target) and logs the task progress.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Reflection;
using System.Threading;
using UnityEngine;
using static Iridium.IMode;

namespace Iridium.EditorTools
{
	public static class TutorialTest
	{
		public static void Run()
		{
			SceneSetup.Open_Main();

			GameObject go = new GameObject( "TutorialTest App" );

			try
			{
				App app = go.AddComponent<App>();

				Invoke( app, "Awake" );

				app.Start_Tutorial( 2 );

				Step( app, 5 );
				app.m_mode = C_Get_Ready;
				app.m_timer.Set_Seconds( 0.0f );
				Step( app, 20 );

				Level_Tasks t = app.m_level.m_current.m_tasks;

				Debug.Log( "TUT: mode " + app.m_mode + " tasks " + t.m_count + " current " + t.m_current + " exit " + (t.m_exit != null) );

				for( uint i=0; i<t.m_count; i++ )
				{
					Level_Task k = t.m_tasks[ i ];

					for( uint j=0; j<k.m_count; j++ )
					{
						int  id = k.m_ids[ j ];
						NME  n  = Find_NME( app, (uint)Math.Abs( id ) );

						Debug.Log( "TUT: task " + i + " id " + id + " obj " + ((k.m_obs[ j ] != null) ? k.m_obs[ j ].GetType().Name : "null") +
						           " nme " + ((n != null) ? (n.GetType().Name + " health " + n.m_health + " pos " + n.m_pos.x + "," + n.m_pos.y) : "none") );
					}
				}

				// Destroy each target in turn
				for( uint i=0; i<t.m_count; i++ )
				{
					Level_Task k = t.m_tasks[ i ];

					for( uint j=0; j<k.m_count; j++ )
					{
						int id = k.m_ids[ j ];

						if( id < 0 )
							continue;

						NME n = Find_NME( app, (uint)id );

						if( n == null )
						{
							Debug.Log( "TUT: id " + id + " has no live NME" );
							continue;
						}

						for( int f=0; f<((n is NME_Asm) ? 400 : 60); f++ )
						{
							app.m_player.m_pos.x = n.m_pos.x - 0.5f;
							app.m_player.m_health = 1.0f;

							if( f == 2 )
								Kill_Target( n );

							Step( app, 1 );
						}

						Debug.Log( "TUT: killed " + id + " (" + n.GetType().Name + ") now " + k.m_ids[ j ] + " task current " + t.m_current + "/" + t.m_count + " mode " + app.m_mode );
					}
				}

				if( t.m_exit != null )
				{
					AABB b = t.m_exit.m_bounds;

					Debug.Log( "TUT: exit bounds " + b.m_xyz1.x + "," + b.m_xyz1.z + " .. " + b.m_xyz2.x + "," + b.m_xyz2.z + " right edge " + app.m_right_edge );

					// Fly into the exit
					for( int f=0; f<200 && app.m_mode == C_Active; f++ )
					{
						app.m_player.m_pos = new v2d( (b.m_xyz1.x + b.m_xyz2.x) * 0.5f, (b.m_xyz1.z + b.m_xyz2.z) * 0.5f );
						app.m_player.m_health = 1.0f;
						Step( app, 1 );
					}

					Debug.Log( "TUT: after exit, mode " + app.m_mode + " tutorials finished " + app.m_tutorials_finished + " player level " + app.m_player.m_level );
				}
			}
			catch( Exception e )
			{
				Debug.LogError( "TUT: exception " + e );
			}
			finally
			{
				App app = go.GetComponent<App>();

				if( app != null )
					Invoke( app, "OnDestroy" );

				UnityEngine.Object.DestroyImmediate( go );
			}
		}

		static void Kill_Target( NME n )
		{
			NME_Asm a = n as NME_Asm;

			if( a == null )
			{
				if( n.m_health > 0.0f )
					n.Kill();
				return;
			}

			for( uint i=0; i<a.m_size; i++ )
			{
				NME_Asm_Object o = a.m_flat_list[ i ];

				for( uint j=0; j<o.m_num_systems; j++ )
				{
					NME_Structure s = o.m_systems[ j ] as NME_Structure;

					if( (s != null) && s.m_sub_type.m_power_source )
						s.m_health = 0.0f;
				}
			}
		}

		static NME Find_NME( App app, uint id )
		{
			foreach( NME e in app.m_spawner.m_nme )
				if( (e != null) && (e.m_id == id) )
					return( e );

			return( null );
		}

		static void Step( App app, int frames )
		{
			for( int i=0; i<frames; i++ )
			{
				Thread.Sleep( 1 );
				app.Run_Frame();
			}
		}

		static void Invoke( App app, string method )
		{
			typeof( App ).GetMethod( method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null ).Invoke( app, null );
		}
	}
}
