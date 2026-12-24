// --------------------------------------------------------------------------------------------------------------
// A "Rocket" map object (refactor Phase 3e). Settings: "<rocket type> [h] [n]" (NME_Rocket::Setup).
//
// Refactor Phase 5 step 4b: placed as an instance of its type's variant (Assets/Prefabs/Enemies/Rocket/<type>), with
// this component added for the object's settings; the type is the variant's. m_rocket is kept only for a name no variant
// has (the object stays a red-box marker).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Rocket : Level_Spawn
	{
		public string m_rocket;			// rocket type name, if the object is not a variant instance

#if UNITY_EDITOR
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			Token( type, 0, 64, out m_rocket );
			Parse_Mode_Flags( type, 1, 64 );

			return( true );
		}
#endif

		// The type's name: the variant's, else the settings' (Level_Spawn.Variant_Name)
		public string Type_Name()
		{
			return( Variant_Name( m_rocket ) );
		}

		// Previews: the setup gives the rocket the object's rotation
		public override float Preview_Rot()
		{
			return( m_rot );
		}
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Rocket rocket = Objects.Make<NME_Rocket>( on );

			if( rocket.Setup( p, sz, this ) )
				spawner.Add( rocket );
		}
	}
}
