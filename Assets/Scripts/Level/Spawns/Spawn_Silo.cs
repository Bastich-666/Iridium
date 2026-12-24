// --------------------------------------------------------------------------------------------------------------
// A "Silo_Launcher", "Silo_Turret", "Silo_Mine" or "Silo_Rocket" map object (refactor Phase 3e).
//
// Settings (NME_Silo::Setup): "<sub type> [mine settings] [h|n] [max regeneration]". A mine silo has five values
// after the sub type: max children, radius, speed, shells, gap. The difficulty letter is only looked for at that
// one place, and the regeneration count is the token after it (atoi, so a word gives 0); 5 if there is none.
//
// Refactor Phase 5 step 4b: placed as an instance of Silo.prefab, with this component added for the object's settings.
// The child is m_child, its type's variant (a launcher, turret, mine or rocket variant, for the silo's kind): drag
// another variant in to change it. m_sub_type is kept only for a name no variant has (the object stays a marker).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;
using static Iridium.Silo_Type;

namespace Iridium
{
	public class Spawn_Silo : Level_Spawn
	{
		public Silo_Type m_silo_type;		// set by the prefab (the object's name)
		public string    m_sub_type;		// launcher / turret / mine / rocket type name, if there is no m_child
		public Enemy_Type_Base m_child;	// the child's type variant (refactor Phase 5 step 4b)
		public uint      m_max_regen = 5;

		// Mine silos
		public uint      m_max_child;
		public float     m_radius;
		public float     m_speed;
		public uint      m_shells;
		public float     m_gap;

#if UNITY_EDITOR
		// ----------------------------------------------------------------------------------------------------------
		public override bool Parse( string type, out string error )
		{
			string buf;
			int    c;

			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			c = 0;

			if( Token( type, c++, 64, out m_sub_type ) == 0 )
			{
				error = "Silo requires knowing what type it is";
				return( false );
			}

			m_max_regen = 5;

			if( m_silo_type == ST_Mine )
			{
				Token( type, c++, 64, out buf );
				m_max_child = (uint)atoi( buf );

				Token( type, c++, 64, out buf );
				m_radius = (float)atof( buf );

				Token( type, c++, 64, out buf );
				m_speed = (float)atof( buf );

				Token( type, c++, 64, out buf );
				m_shells = (uint)atoi( buf );

				Token( type, c++, 64, out buf );
				m_gap = (float)atof( buf );
			}

			// Correct_Mode
			if( Token( type, c, 64, out buf ) != 0 )
			{
				if( char.ToUpperInvariant( buf[0] ) == 'H' )
				{
					c++;
					m_hard_only = true;
				}
				if( char.ToUpperInvariant( buf[0] ) == 'N' )
				{
					c++;
					m_not_hard = true;
				}
			}

			// Regeneration
			if( Token( type, c, 64, out buf ) != 0 )
			{
				c++;
				m_max_regen = (uint)atoi( buf );
			}

			return( true );
		}
#endif

		// ----------------------------------------------------------------------------------------------------------
		// The child's type name: its variant's, else the settings'. The game looks it up in its copy of the type
		// table, so the stats are the variant asset's.
		public string Child_Name()
		{
			return( (m_child != null) ? m_child.Row_Name() : m_sub_type );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Previews (NME_Silo.Init_* / Launch / Render): the closed lid (NME Silo_b cell 0, centred in the box, the
		// "Tile centring"), sized as the silo sizes itself from its child (the child's type size, x1.5 for turrets
		// and mines, x2.5 for launchers and rockets); with no child, twice the box as Init_* sets it. The child's
		// frame is drawn over it.
		public override bool Preview( out Preview_Frame f )
		{
			Preview_Frame child;

			f          = new Preview_Frame();
			f.m_sprite = Enemy_Preview.Cell( GFX_Types.GFX_NME_Silo_b, 0 );

			if( Preview_Child( out child ) && !child.m_pixels )
			{
				f.m_width = child.m_width * (((m_silo_type == ST_Turret) || (m_silo_type == ST_Mine)) ? 1.5f : 2.5f);
			}
			else
			{
				f.m_pixels = true;
				f.m_width  = m_size.x * 2.0f;
			}

			return( f.m_sprite != null );
		}

		public override bool Preview_Child( out Preview_Frame f )
		{
			if( m_child != null )
				return( m_child.Preview( this, out f ) );

			f = new Preview_Frame();

			return( false );
		}

		public override bool Preview_Centred()
		{
			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Silo silo = Objects.Make<NME_Silo>( on );

			if( silo.Setup( p, sz, this ) )
				spawner.Add( silo );
		}
	}
}
