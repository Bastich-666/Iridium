// --------------------------------------------------------------------------------------------------------------
// A "Pusher" map object (refactor Phase 3e). No settings.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Pusher : Level_Spawn
	{
#if UNITY_EDITOR
		public override bool Parse( string type, out string error )
		{
			error = null;
			return( true );
		}
#endif

		// Previews (NME_Pusher.Tick / Render): NME Pusher cell 0 (the first of its animation), the box's size,
		// centred at half the box turned by rot (the screen position Tick works out), turned by rot
		public override bool Preview( out Preview_Frame f )
		{
			f          = new Preview_Frame();
			f.m_sprite = Enemy_Preview.Cell( GFX_Types.GFX_NME_Pusher, 0 );
			f.m_pixels = true;
			f.m_width  = m_size.x;
			f.m_height = m_size.y;

			return( f.m_sprite != null );
		}

		public override v2d Preview_Offset()
		{
			v2d p = new v2d( m_size.x * 0.5f, m_size.y * 0.5f );

			p.Rotate( m_rot );

			return( p );
		}

		public override float Preview_Rot()
		{
			return( m_rot );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Pusher pusher = Objects.Make<NME_Pusher>( on );

			if( pusher.Setup( p, sz, this ) )
				spawner.Add( pusher );
		}
	}
}
