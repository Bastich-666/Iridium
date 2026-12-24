// --------------------------------------------------------------------------------------------------------------
// A "Path" map object (refactor Phase 3e): a stream of path walkers along the spline.
//
// Settings (NME_Path::Setup): "<duration> <batch count> <batch size> <child gap> <craft> [params]" with params
// l (loop), t<seconds> (delay), o<id> (delayed by), d<id> (disabled by), r (reverse), h (hard only). The four
// numbers were required (the setup logged an error and went on with 0).
//
// Refactor Phase 5 step 4b: placed as an instance of Path.prefab, with this component (and the spline) added for the
// object's settings. The craft is m_craft_variant, its type's variant: drag another craft variant in to change it.
// m_craft is kept only for a name no variant has (the object stays a marker).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Path : Level_Path_Spawn
	{
		public float  m_duration;
		public uint   m_batch_count;
		public uint   m_batch_size;
		public float  m_child_gap;
		public string m_craft;				// craft type name, if there is no m_craft_variant
		public Craft_Type m_craft_variant;	// the craft's type variant (refactor Phase 5 step 4b)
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

			if( Token( type, i++, 256, out buf ) == 0 )
				error = "Paths require a batch size setting";
			m_batch_size = (uint)atoi( buf );

			if( Token( type, i++, 256, out buf ) == 0 )
				error = "Paths require a batch gap size setting";
			m_child_gap = (float)atof( buf );

			Token( type, i++, 256, out m_craft );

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
				}
			}

			return( true );
		}
#endif

		// ----------------------------------------------------------------------------------------------------------
		// The craft's type name: its variant's, else the settings'. The game looks it up in its copy of the type
		// table, so the stats are the variant asset's.
		public string Craft_Name()
		{
			return( (m_craft_variant != null) ? m_craft_variant.Row_Name() : m_craft );
		}

		// ----------------------------------------------------------------------------------------------------------
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Path path = Objects.Make<NME_Path>( on );

			if( path.Setup( this ) )
				spawner.Add( path );
		}
	}
}
