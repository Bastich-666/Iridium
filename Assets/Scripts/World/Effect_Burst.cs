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

		ParticleSystem         m_system;
		ParticleSystemRenderer m_renderer;
		float                  m_time;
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
				go.layer = Game_World.World_Layer();

			Effect_Burst b = go.AddComponent<Effect_Burst>();

			b.m_system   = go.GetComponent<ParticleSystem>();
			b.m_renderer = go.GetComponent<ParticleSystemRenderer>();

			return( b );
		}

		// A new explosion: its own particles
		public void Restart()
		{
			m_system.Stop( false, ParticleSystemStopBehavior.StopEmittingAndClear );
			m_system.useAutoRandomSeed = false;
			m_system.randomSeed        = ++s_seed;

			m_time    = 0.0f;
			m_started = false;
		}

		// progress 0..1 of the explosion's animation; at screen position osp and depth k; size in screen widths;
		// angle in radians; order: its place in the world's draw order
		public void Show( float progress, v2d osp, float k, float size, float angle, int order )
		{
			transform.position   = Game_World.From_Screen( osp, k );
			transform.rotation   = Quaternion.Euler( 0.0f, 0.0f, -angle * Mathf.Rad2Deg );
			transform.localScale = Vector3.one * (size * Game_World.Units() / (k * DIAMETER));

			m_renderer.sortingOrder = order;

			float time = Mathf.Max( Mathf.Clamp01( progress ) * LIFE, 0.001f );

			if( !m_started )
			{
				m_system.Simulate( time, false, true, false );
				m_started = true;
			}
			else if( time > m_time )
			{
				m_system.Simulate( time - m_time, false, false, false );
			}

			m_time = time;
		}
	}
}
