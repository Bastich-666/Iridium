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

		// The type's name: the variant's, else the settings'. The game looks it up in its copy of the type table
		// (NME_Handler.Find_Mine), so the stats are the variant asset's (not overrides on this instance).
		public string Type_Name()
		{
			Mine_Type t = GetComponent<Mine_Type>();

			return( (t != null) ? t.m_type.m_name : m_mine );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz )
		{
			NME_Mine mine = Objects.Make<NME_Mine>();

			if( mine.Setup( p, this ) )
				spawner.Add( mine );
		}
	}
}
