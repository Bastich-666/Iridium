// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Misc/Timer.h/.cpp
//
// Real time (wall clock), independent of tscale. Built on Stopwatch ticks, which on Windows are the
// QueryPerformanceCounter values the original used. As in the original the counter is cached and
// only refreshed by Timer.Update() (called once per frame by JEng_Window.Update_Timer).
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System.Diagnostics;

namespace Iridium
{
	public class Timer
	{
		static readonly long per_second = Stopwatch.Frequency;
		static long          cached_value = 0;

		protected long expire;
		protected long started;
		protected long duration;
		protected long paused;

		static long Get_Performance_Counter()
		{
			if( cached_value == 0 )
				Update();

			return( cached_value );
		}

		// Development aid (not in the original): when above 0, Update() reads this instead of the real clock, so a
		// tool can step the game by exact frame times (Editor/RenderCapture.cs)
		public static long s_manual_clock = 0;

		public static long Ticks_Per_Second()
		{
			return( per_second );
		}

		public static void Update()
		{
			cached_value = (s_manual_clock > 0) ? s_manual_clock : Stopwatch.GetTimestamp();
		}

		public Timer()
		{
			expire   = 0;
			started  = 0;
			duration = 0;
			paused   = 0;
		}

		public void Restart()
		{
			Set_Cycles( duration );
		}

		// Set timer by number of cycles
		protected void Set_Cycles( long cycles )
		{
			started  = Get_Performance_Counter();
			duration = cycles;
			expire   = started + duration;
			paused   = 0;
		}

		// Cycles remaining
		protected long Remaining_Cycles()
		{
			if( duration == 0 )
				return( 0 );

			if( paused != 0 )
				return( duration-paused );

			long now = Get_Performance_Counter();

			if( now > expire )
				return( 0 );

			return( expire - now );
		}

		// Reset timer to current time
		public void Reset()
		{
			long now = Get_Performance_Counter();

			started  = now;
			expire   = now;
			duration = 0;
			paused   = 0;
		}

		// Pause timer
		public void Pause()
		{
			long now = Get_Performance_Counter();

			if( now == 0 )
				now = 1;

			paused = now - started;

			if( paused == 0 )
				paused = 1;
		}

		// Resume timer from paused point
		public void Resume()
		{
			if( paused != 0 )
			{
				long now = Get_Performance_Counter();

				started = now - paused;
				expire  = started + duration;
				paused  = 0;
			}
		}

		// True if timer is paused else False
		public bool Paused()
		{
			return( paused > 0 );
		}

		// Return number of cycles passed since last reset
		protected long Elapsed_Cycles()
		{
			if( paused != 0 )
				return( paused );

			long big;
			long now = Get_Performance_Counter();

			big = now - started;

			return( big );
		}

		// Offset timer by milli second
		public void Offset( int ms )
		{
			long offset = (long)( (per_second * ms) / 1000 );

			expire  = started + offset;
			started = started + offset;
		}

		// Offset timer by a fraction of a second
		public void Offset_Seconds( float s )
		{
			long offset = (long)( (float)per_second * s );

			expire  = started + offset;
			started = started + offset;
		}

		// Set timer base in milli second
		public void Base( uint ms )
		{
			long b = (long)( (per_second * ms) / 1000 );

			started = b;
			expire  = b;
		}

		public uint Base()
		{
			uint ms = (uint)( ( started / per_second ) * 1000 );

			return( ms );
		}

		// Set timer base in seconds
		public void Base_Seconds( float s )
		{
			long b = (long)( (float)per_second * s );

			started = b;
			expire  = b;
		}

		public float Base_Seconds()
		{
			// Integer division as in the original
			float s = (float)( started / per_second );

			return( s );
		}

		// Set timer by milli second
		public void Set( uint ms )
		{
			Set_Cycles( (long)( (per_second * ms) / 1000 ) );
		}

		// Set timer by a fraction of a second
		public void Set_Seconds( float s )
		{
			Set_Cycles( (long)( (float)per_second * s ) );
		}

		// Milli seconds remaining
		public uint Remaining()
		{
			return( (uint)( (Remaining_Cycles() * 1000) / per_second ) );
		}

		// Seconds remaining
		public float Remaining_Seconds()
		{
			return( (float)Remaining_Cycles() / (float)per_second );
		}

		// Return number of milli seconds passed since last reset
		public uint Elapsed()
		{
			return( (uint)( (Elapsed_Cycles() * 1000) / per_second ) );
		}

		// Return number of seconds passed since last reset
		public float Elapsed_Seconds()
		{
			return( (float)Elapsed_Cycles() / (float)per_second );
		}

		// Timers total duration in milli seconds
		public uint Duration()
		{
			return( (uint)( (duration * 1000) / per_second ) );
		}

		// Timers total duration in seconds
		public float Duration_Seconds()
		{
			return( (float)duration / (float)per_second );
		}

		// Timer expired or not ???
		public bool Expired()
		{
			if( Remaining_Cycles() == 0 )
				return( true );

			return( false );
		}

		// Still waiting for timer to expire ???
		public bool Waiting()
		{
			return( !Expired() );
		}

		// Wait for the timer to expire
		// ORIGINAL BUG: the counter is cached and only refreshed by Timer::Update(), so this never returns
		// once called with a running timer. Not used by Iridium.
		public void Wait()
		{
			while( Remaining_Cycles() > 0 )
				System.Threading.Thread.Sleep( 0 );
		}

		public float Percent_Remaining()
		{
			float d = Duration_Seconds();

			if( d > 0.0f )
				return( Remaining_Seconds() / d );

			return( 0.0f );
		}

		public float Percent_Elapsed()
		{
			return( 1.0f - Percent_Remaining() );
		}
	}
}
