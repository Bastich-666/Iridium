// --------------------------------------------------------------------------------------------------------------
// An "Assembly" map object (refactor Phase 3e): a ship built from a .ass assembly, flying along the spline.
//
// Settings (NME_Asm::Setup): "<assembly> [params]" with params d<seconds> (delay), re (reverse) or r<range>
// (delay range), o<id> (delayed by), l (loop), g (ground based), c (gravity crash), s<speed>, p<id> (parent),
// z<scale>, h (hard only), n (normal only: for assemblies 'n' is GM_Normal, not "not hard").
//
// Refactor Phase 5 step 4b: placed as an instance of Assembly.prefab, with this component (and the spline) added for
// the object's settings, and the assembly prefab (Assets/Prefabs/Assemblies, Asm_Def) nested as a child: swap the
// child for another assembly prefab to change it. The game builds the ship from the assembly prefab asset of that
// name, not from the nested copy. m_assembly keeps the name as the level spelt it (one level has "K5" for k5),
// which the game keeps, and is the name when nothing is nested.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;
using static Iridium.GMode;

namespace Iridium
{
	public class Spawn_Assembly : Level_Path_Spawn
	{
		public string m_assembly;			// data/assemblies/<name>.ass, as the level spelt it
		public float  m_delay_seconds;
		public float  m_delay_range;
		public bool   m_reverse;
		public bool   m_has_delayed_by;
		public uint   m_delayed_by_id;
		public bool   m_loop;
		public bool   m_ground_based;
		public bool   m_gravity_crash;
		public bool   m_has_speed;
		public float  m_speed;
		public bool   m_has_parent;
		public uint   m_parent_id;
		public float  m_zoom = 1.0f;		// 'z' scale
		public bool   m_normal_only;		// 'n'

#if UNITY_EDITOR
		// ----------------------------------------------------------------------------------------------------------
		public override bool Parse( string type, out string error )
		{
			string buf;
			int    i;

			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			m_zoom = 1.0f;

			i = 1;
			while( Token( type, i, 256, out buf ) != 0 )
			{
				switch( NSM.Ch( buf, 0 ) )
				{
					case 'd':
					case 'D':
						m_delay_seconds = (float)atof( NSM.Tail( buf ) );
						break;

					case 'r':
					case 'R':
						if( (NSM.Ch( buf, 1 ) == 'e') || (NSM.Ch( buf, 1 ) == 'E') )
							m_reverse = true;
						else
							m_delay_range = (float)atof( NSM.Tail( buf ) );
						break;

					case 'o':
					case 'O':
						m_has_delayed_by = true;
						m_delayed_by_id  = (uint)atoi( NSM.Tail( buf ) );
						break;

					case 'l':
					case 'L':
						m_loop = true;
						break;

					case 'g':
					case 'G':
						m_ground_based = true;
						break;

					case 'c':
					case 'C':
						m_gravity_crash = true;
						break;

					case 's':
					case 'S':
						m_has_speed = true;
						m_speed     = (float)atof( NSM.Tail( buf ) );
						break;

					case 'p':
					case 'P':
						m_has_parent = true;
						m_parent_id  = (uint)atoi( NSM.Tail( buf ) );
						break;

					case 'z':
					case 'Z':
						m_zoom = (float)atof( NSM.Tail( buf ) );
						break;

					case 'h':
					case 'H':
						m_hard_only = true;
						break;

					case 'n':
					case 'N':
						m_normal_only = true;
						break;
				}

				// Next parameter if any
				i++;
			}

			Token( type, 0, 256, out m_assembly );

			return( true );
		}
#endif

		// ----------------------------------------------------------------------------------------------------------
		// The assembly's own 'h' / 'n' checks
		public bool Assembly_Mode_Ok()
		{
			GMode mode = App.app.m_gmode;

			if( m_hard_only && (mode != GM_Hard) )
				return( false );

			if( m_normal_only && (mode != GM_Normal) )
				return( false );

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The assembly's name: the nested assembly prefab's file, spelt as the level spelt it if that names the same
		// file (the game matches ignoring case); m_assembly if nothing is nested
		public string Asm_Name()
		{
			Asm_Def d = GetComponentInChildren<Asm_Def>( true );

			if( d == null )
				return( m_assembly );

			return( ((m_assembly != null) && (_strcmpi( m_assembly, d.m_file ) == 0)) ? m_assembly : d.m_file );
		}

		// ----------------------------------------------------------------------------------------------------------
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Asm assembly = Objects.Make<NME_Asm>( on );

			if( assembly.Setup( this ) )
				spawner.Add( assembly );
		}
	}
}
