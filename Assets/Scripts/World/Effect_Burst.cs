// --------------------------------------------------------------------------------------------------------------
// Effects upgrade: the particle burst one explosion shows in the game world, from Thrusters 2
// (Assets/Prefabs/Effects/Explosion.prefab). The explosion is still the game's (Explosion: where, when, how big,
// how long and how it drifts); the burst only draws it. It does not run by itself: Show simulates it to the
// explosion's own progress, so it freezes with the game's pause.
//
// Made and pooled by Effect_Looks, under "Iridium Effects" (World layer).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Effect_Burst : MonoBehaviour
	{
		const float LIFE     = 1.0f;		// the prefab's longest particle life (seconds): an explosion's whole animation
		const float DIAMETER = 1.6f;		// the cloud's width at the prefab's scale 1, that the explosion's size fills

		static uint s_seed;

		ParticleSystem           m_system;		// the fireball, with the sparks as its child
		ParticleSystem[]         m_systems;
		ParticleSystemRenderer[] m_renderers;
		float                    m_time;
		bool                   m_started;

		// ----------------------------------------------------------------------------------------------------------
		public static Effect_Burst Make( GameObject prefab, Transform parent )
		{
			if( prefab == null )
				return( null );

			GameObject go = Instantiate( prefab, parent );

			go.name      = "Explosion Burst";
			go.hideFlags = HideFlags.DontSave;

			if( Game_World.World_Layer() >= 0 )
			{
				foreach( Transform t in go.GetComponentsInChildren<Transform>( true ) )
					t.gameObject.layer = Game_World.World_Layer();
			}

			Effect_Burst b = go.AddComponent<Effect_Burst>();

			b.m_system    = go.GetComponent<ParticleSystem>();
			b.m_systems   = go.GetComponentsInChildren<ParticleSystem>( true );
			b.m_renderers = go.GetComponentsInChildren<ParticleSystemRenderer>( true );

			return( b );
		}

		// A new explosion: its own particles
		public void Restart()
		{
			m_system.Stop( true, ParticleSystemStopBehavior.StopEmittingAndClear );

			foreach( ParticleSystem p in m_systems )
			{
				p.useAutoRandomSeed = false;
				p.randomSeed        = ++s_seed;
			}

			m_time    = 0.0f;
			m_started = false;
		}

		// progress 0..1 of the explosion's animation; at screen position osp and depth k; size in screen widths;
		// angle in radians; fire, sparks: their places in the world's draw order
		public void Show( float progress, v2d osp, float k, float size, float angle, Draw_Order.Place fire, Draw_Order.Place sparks )
		{
			k *= Game_World.OVER;		// never lost to an assembly's depth

			transform.position   = Game_World.From_Screen( osp, k );
			transform.rotation   = Quaternion.Euler( 0.0f, 0.0f, -angle * Mathf.Rad2Deg );
			transform.localScale = Vector3.one * (size * Game_World.Units() / (k * DIAMETER));

			foreach( ParticleSystemRenderer r in m_renderers )
			{
				Draw_Order.Place place = (r.gameObject == gameObject) ? fire : sparks;		// the fireball, then its sparks

				r.sortingLayerID = place.Layer_ID;
				r.sortingOrder   = place.order;
			}

			float time = Mathf.Max( Mathf.Clamp01( progress ) * LIFE, 0.001f );

			if( !m_started )
			{
				m_system.Simulate( time, true, true, false );
				m_started = true;
			}
			else if( time > m_time )
			{
				m_system.Simulate( time - m_time, true, false, false );
			}

			m_time = time;
		}
	}
}
