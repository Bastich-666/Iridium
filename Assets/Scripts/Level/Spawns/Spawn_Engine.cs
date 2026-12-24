// --------------------------------------------------------------------------------------------------------------
// An "Engine" map object (refactor Phase 3e). No settings.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Engine : Level_Spawn
	{
#if UNITY_EDITOR
		public override bool Parse( string type, out string error )
		{
			error = null;
			return( true );
		}
#endif

		// Previews (NME_Engine.Setup / Render): NME Engine cell 0, the box's size, its handle the frame's right edge
		// (S_Right) at the end centring offset, turned by rot + 180 degrees, so it fills the box
		public override bool Preview( out Preview_Frame f )
		{
			f          = new Preview_Frame();
			f.m_sprite = Enemy_Preview.Cell( GFX_Types.GFX_NME_Engine, 0 );
			f.m_pixels = true;
			f.m_width  = m_size.x;
			f.m_height = m_size.y;
			f.m_right  = true;

			return( f.m_sprite != null );
		}

		public override v2d Preview_Offset()
		{
			v2d coff = new v2d( 0.0f, m_size.y * 0.5f );

			coff.Rotate( -m_rot );

			return( coff );
		}

		// The frame's handle is its right edge, so its middle is half a width along the engine
		public override v2d Handle_Offset()
		{
			v2d   p = Preview_Offset();
			float w = m_size.x * 0.5f;

			p.x += w * System.MathF.Cos( m_rot );
			p.y -= w * System.MathF.Sin( m_rot );

			return( p );
		}

		public override float Preview_Rot()
		{
			return( m_rot + MiscMath.D180 );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Engine engine = Objects.Make<NME_Engine>( on );

			if( engine.Setup( p, sz, this ) )
				spawner.Add( engine );
		}
	}
}
