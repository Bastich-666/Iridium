// --------------------------------------------------------------------------------------------------------------
// A "Structure", "Radar" or "Reactor" map object (refactor Phase 3e). Settings: the structure type name
// (the whole type string for a Structure; "Radar" and "Reactor" are their own type).
//
// Refactor Phase 5 step 4b: placed as an instance of its type's variant (Assets/Prefabs/Enemies/Structure/<type>), with
// this component added for the object's settings; the type is the variant's. m_structure is kept only for a name no variant
// has (the object stays a red-box marker).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Structure : Level_Spawn
	{
		public string m_structure;		// structure type name, if the object is not a variant instance

#if UNITY_EDITOR
		// The importer passes "Radar" / "Reactor" for those objects (NME_Handler::Setup ignored their type string)
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			m_structure = type;

			return( true );
		}
#endif

		// The type's name: the variant's, else the settings' (Level_Spawn.Variant_Name)
		public string Type_Name()
		{
			return( Variant_Name( m_structure ) );
		}

		// Previews: the setup centres it in the object's box
		public override bool Preview_Centred()
		{
			return( true );
		}
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Structure structure = Objects.Make<NME_Structure>( on );

			if( structure.Setup( p, sz, this ) )
				spawner.Add( structure );
		}
	}
}
