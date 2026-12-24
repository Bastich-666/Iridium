// --------------------------------------------------------------------------------------------------------------
// A "Greeble" map object (refactor Phase 3e). Settings: the greeble sprite cell (atoi of the type string).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Greeble : Level_Spawn
	{
		public uint m_cell;				// greeble sprite cell

#if UNITY_EDITOR
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			m_cell = (uint)atoi( type );

			return( true );
		}
#endif

		// Previews (NME_Greeble.Init / Render): NME Greeble, the undamaged cell (m_cell * 2), the box's width, the
		// sheet's aspect, centred in the box ("Tile centring"), drawn at m_rot + m_irot (both the object's rot)
		public override bool Preview( out Preview_Frame f )
		{
			f          = new Preview_Frame();
			f.m_sprite = Enemy_Preview.Cell( GFX_Types.GFX_NME_Greeble, (int)(m_cell * 2) );
			f.m_pixels = true;
			f.m_width  = m_size.x;

			return( f.m_sprite != null );
		}

		public override bool Preview_Centred()
		{
			return( true );
		}

		public override float Preview_Rot()
		{
			return( m_rot + m_rot );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Greeble greeble = Objects.Make<NME_Greeble>( on );

			if( greeble.Setup( p, sz, this ) )
				spawner.Add( greeble );
		}
	}
}
