// --------------------------------------------------------------------------------------------------------------
// Enhancement (James, 2026-12-23): gamepad vibration, as in Thrusters 2. Iridium had none.
//
// A blast near the ship kicks the pad, weaker with distance; a hit on the ship is a sharp tap, harder on the
// hull than on the shields; dying is the strongest. Every shot is a small tick, and the main weapon's charge
// builds as a steady vibration under it all. Only the pad chosen in the joypad menu rumbles, only while
// a level is being played (not paused), and Rumble: Off in the options turns it off.
//
// Each kick fades out over its time; kicks that overlap take the strongest of them. App.Update calls Tick.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.InputSystem;

namespace Iridium
{
	public static class Rumble
	{
		const int   MAX_KICKS  = 16;
		const float BLAST_NEAR = 0.15f;		// screen widths: a blast this close is felt in full
		const float BLAST_FAR  = 0.90f;		// and this far not at all

		struct Kick { public float low, high, start, length; }

		static Kick[]  s_kicks = new Kick[ MAX_KICKS ];
		static Gamepad s_pad;				// the pad whose motors are running
		static float   s_low, s_high;

		// A shot leaving the ship
		public static void Shot()
		{
			Pulse( 0.0f, 0.18f, 0.07f );
		}

		// A rocket or missile leaving the ship
		public static void Launch()
		{
			Pulse( 0.15f, 0.3f, 0.12f );
		}

		// low: the heavy motor, high: the light one (0..1)
		public static void Pulse( float low, float high, float seconds )
		{
			int   slot = 0;
			float now  = Time.unscaledTime, least = float.MaxValue;

			// A free slot, or the one with the least left
			for( int i=0; i<MAX_KICKS; i++ )
			{
				float left = s_kicks[ i ].start + s_kicks[ i ].length - now;

				if( left < least )
				{
					least = left;
					slot  = i;
				}
			}

			s_kicks[ slot ].low    = Mathf.Clamp01( low );
			s_kicks[ slot ].high   = Mathf.Clamp01( high );
			s_kicks[ slot ].start  = now;
			s_kicks[ slot ].length = seconds;
		}

		// An explosion: size is its width in screen widths, offset from the ship in screen widths / heights
		public static void Blast( float size, v2d offset )
		{
			float d = new Vector2( offset.x, offset.y * (9.0f / 16.0f) ).magnitude;
			float k = 1.0f - Mathf.Clamp01( (d - BLAST_NEAR) / (BLAST_FAR - BLAST_NEAR) );
			float a = Mathf.Clamp01( 0.25f + (size * 3.0f) ) * k * k;

			if( a > 0.03f )
				Pulse( a, a * 0.45f, 0.15f + (0.35f * a) );
		}

		// pad: the game's pad (null: none). live: a level is being played and Rumble is on.
		// charge: how far the main weapon's overload has charged (0..1, 0 when it is not charging)
		public static void Tick( Gamepad pad, bool live, float charge )
		{
			float low = 0.0f, high = 0.0f, now = Time.unscaledTime;

			live = live && Application.isFocused && (pad != null) && pad.added;

			for( int i=0; i<MAX_KICKS; i++ )
			{
				float t = now - s_kicks[ i ].start;

				if( !live )
					s_kicks[ i ].length = 0.0f;			// don't pick up again after a pause
				else if( t < s_kicks[ i ].length )
				{
					float fade = 1.0f - (t / s_kicks[ i ].length);

					low  = Mathf.Max( low,  s_kicks[ i ].low  * fade );
					high = Mathf.Max( high, s_kicks[ i ].high * fade );
				}
			}

			// The charge rises from barely there, slowly at first, and holds when full
			if( live && (charge > 0.0f) )
			{
				charge = Mathf.Clamp01( charge );

				low  = Mathf.Max( low,  0.05f + (0.4f * charge * charge) );
				high = Mathf.Max( high, 0.12f * charge );
			}

			Drive( live ? pad : null, low, high );
		}

		public static void Stop()
		{
			Tick( null, false, 0.0f );
		}

		static void Drive( Gamepad pad, float low, float high )
		{
			if( (pad == s_pad) && (low == s_low) && (high == s_high) )
				return;

			if( (s_pad != null) && (s_pad != pad) && s_pad.added )
				s_pad.ResetHaptics();

			if( pad != null )
				pad.SetMotorSpeeds( low, high );

			s_pad  = ((low > 0.0f) || (high > 0.0f)) ? pad : null;
			s_low  = low;
			s_high = high;
		}
	}
}
