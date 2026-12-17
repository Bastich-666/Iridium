// --------------------------------------------------------------------------------------------------------------
// Copies of the table rows for the running game, so nothing at runtime can change the assets.
// References between rows (rocket split types, formation craft) are resolved by the loaders.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public partial class NME_Craft_Types     { public NME_Craft_Types     Clone() { return( (NME_Craft_Types)    MemberwiseClone() ); } }
	public partial class NME_Turret_Types    { public NME_Turret_Types    Clone() { return( (NME_Turret_Types)   MemberwiseClone() ); } }
	public partial class NME_Launcher_Types  { public NME_Launcher_Types  Clone() { return( (NME_Launcher_Types) MemberwiseClone() ); } }
	public partial class NME_Mine_Types      { public NME_Mine_Types      Clone() { return( (NME_Mine_Types)     MemberwiseClone() ); } }

	public partial class NME_Rocket_Types
	{
		public NME_Rocket_Types Clone()
		{
			NME_Rocket_Types c = (NME_Rocket_Types)MemberwiseClone();

			c.m_split_type = null;

			return( c );
		}
	}

	public partial class NME_Structure_Types
	{
		public NME_Structure_Types Clone()
		{
			NME_Structure_Types c = (NME_Structure_Types)MemberwiseClone();

			c.m_gfx = new Sprite[ 2 ];

			return( c );
		}
	}

	public partial class NME_Form
	{
		public NME_Form Clone()
		{
			NME_Form c = (NME_Form)MemberwiseClone();

			c.m_type = null;

			return( c );
		}
	}

	public partial class NME_Formation
	{
		public NME_Formation Clone()
		{
			NME_Formation c = (NME_Formation)MemberwiseClone();

			if( m_data != null )
			{
				c.m_data = new NME_Form[ m_data.Length ];

				for( int i=0; i<m_data.Length; i++ )
					c.m_data[ i ] = m_data[ i ].Clone();
			}

			return( c );
		}
	}

	public partial class Upgrade
	{
		// Fills this slot from a table entry, as Upgrade::Load did (the recharge timer is left alone)
		public void Copy_From( Upgrade s )
		{
			m_type          = s.m_type;
			m_name          = s.m_name;
			m_desc_count    = s.m_desc_count;
			m_desc          = (s.m_desc  != null) ? (string[])s.m_desc.Clone()  : null;
			m_cost          = s.m_cost;
			m_max           = s.m_max;
			m_price         = (s.m_price != null) ? (uint[])  s.m_price.Clone() : null;
			m_level         = (s.m_level != null) ? (uint[])  s.m_level.Clone() : null;
			m_max_ammo      = s.m_max_ammo;
			m_recharge_rate = s.m_recharge_rate;
		}
	}
}
