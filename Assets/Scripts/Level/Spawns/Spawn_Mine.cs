// --------------------------------------------------------------------------------------------------------------
// A "Mine" map object (refactor Phase 3e). Settings: "<mine type> [h] [n]" (NME_Mine::Setup).
//
// Refactor Phase 5 step 4b: placed as an instance of its type's variant (Assets/Prefabs/Enemies/Mine/<type>), with
// this component added for the object's settings; the type is the variant's (Mine_Type). Swap the instance for
// another variant to change the type. m_mine is kept only for a name no variant has (the object stays a red-box
// marker, and the game refuses it as before).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Mine : Level_Spawn
	{
		public string m_mine;			// mine type name, if the object is not a variant instance

#if UNITY_EDITOR
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			Token( type, 0, 64, out m_mine );
			Parse_Mode_Flags( type, 1, 64 );

			return( true );
		}
#endif

		// The type's name: the variant's, else the settings' (Level_Spawn.Variant_Name)
		public string Type_Name()
		{
			return( Variant_Name( m_mine ) );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Mine mine = Objects.Make<NME_Mine>( on );

			if( mine.Setup( p, this ) )
				spawner.Add( mine );
		}
	}
}
