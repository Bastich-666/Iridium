// --------------------------------------------------------------------------------------------------------------
// A "Turret" map object (refactor Phase 3e). Settings: "<turret type> [h] [n]" (NME_Turret::Setup / Init).
//
// Refactor Phase 5 step 4b: placed as an instance of its type's variant (Assets/Prefabs/Enemies/Turret/<type>), with
// this component added for the object's settings; the type is the variant's. m_turret is kept only for a name no variant
// has (the object stays a red-box marker).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Turret : Level_Spawn
	{
		public string m_turret;			// turret type name, if the object is not a variant instance

#if UNITY_EDITOR
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			Token( type, 0, 256, out m_turret );		// Init reads the type name with a 256 character buffer
			Parse_Mode_Flags( type, 1, 64 );

			return( true );
		}
#endif

		// The type's name: the variant's, else the settings' (Level_Spawn.Variant_Name)
		public string Type_Name()
		{
			return( Variant_Name( m_turret ) );
		}

		// Previews: the setup centres it in the object's box
		public override bool Preview_Centred()
		{
			return( true );
		}
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Turret turret = Objects.Make<NME_Turret>( on );

			if( turret.Setup( p, sz, this ) )
				spawner.Add( turret );
		}
	}
}
