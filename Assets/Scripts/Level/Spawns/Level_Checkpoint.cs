// --------------------------------------------------------------------------------------------------------------
// A "Check" map object (refactor Phase 3e): a checkpoint area (Level_CP). Its type string may say
// "dynamic <id>": the checkpoint then follows that object (an assembly) once the level is set up.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	public class Level_Checkpoint : Level_Placed
	{
		public uint m_dynamic_id = 0xffffffff;		// none

#if UNITY_EDITOR
		// Level_CP::Setup's reading of the type string
		public void Parse( string type )
		{
			string param;
			uint   l, r;

			m_dynamic_id = 0xffffffff;

			if( type != null )
			{
				l = (uint)type.Length;

				param = LevelUtil.Get_String( type, l, 0, out r );

				if( r > 0 )
				{
					if( string.Equals( param, "dynamic", StringComparison.OrdinalIgnoreCase ) )
					{
						param = LevelUtil.Get_String( type, l, 1, out _ );
						m_dynamic_id = (uint)CRT.atoi( param );
					}
				}
			}
		}
#endif

		protected override Color Gizmo_Colour()
		{
			return( new Color( 0.3f, 0.6f, 1.0f, 0.8f ) );
		}
	}
}
