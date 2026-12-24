// --------------------------------------------------------------------------------------------------------------
// A "Formation" map object (refactor Phase 3e): batches of a formation (formations.txt) along the spline.
//
// Settings (NME_Path::Setup_Formation): "<duration> <batch count> <formation> [params]" with params l (loop),
// t<seconds> (delay), o<id> (delayed by), d<id> (disabled by), r (reverse), h (hard only), n (not hard).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Formation : Level_Path_Spawn
	{
		public float  m_duration;
		public uint   m_batch_count;
		public string m_formation;			// formation name
		public bool   m_loop;
		public bool   m_reverse;
		public float  m_delay_seconds;
		public bool   m_has_delayed_by;
		public uint   m_delayed_by_id;
		public bool   m_has_disabled_by;
		public uint   m_disabled_by_id;

#if UNITY_EDITOR
		// ----------------------------------------------------------------------------------------------------------
		public override bool Parse( string type, out string error )
		{
			string buf;
			int    i = 0;

			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			if( Token( type, i++, 256, out buf ) == 0 )
				error = "Paths require a total duration in seconds";
			m_duration = (float)atof( buf );

			if( Token( type, i++, 256, out buf ) == 0 )
				error = "Paths require a batch count setting";
			m_batch_count = (uint)atoi( buf );

			if( Token( type, i++, 256, out m_formation ) == 0 )
				error = "Missing formation link name setting";

			while( Token( type, i++, 256, out buf ) != 0 )
			{
				switch( buf[0] )
				{
					case 'l':
					case 'L':
						m_loop = true;
						break;

					case 't':
					case 'T':
						m_delay_seconds = (float)atof( buf.Substring(1) );
						break;

					case 'o':
					case 'O':
						m_has_delayed_by = true;
						m_delayed_by_id  = (uint)atoi( buf.Substring(1) );
						break;

					case 'd':
					case 'D':
						m_has_disabled_by = true;
						m_disabled_by_id  = (uint)atoi( buf.Substring(1) );
						break;

					case 'r':
					case 'R':
						m_reverse = true;
						break;

					case 'h':
					case 'H':
						m_hard_only = true;
						break;

					case 'n':
					case 'N':
						m_not_hard = true;
						break;
				}
			}

			return( true );
		}
#endif

		// ----------------------------------------------------------------------------------------------------------
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Path path = Objects.Make<NME_Path>( on );

			if( path.Setup_Formation( this ) )
				spawner.Add( path );
		}
	}
}
