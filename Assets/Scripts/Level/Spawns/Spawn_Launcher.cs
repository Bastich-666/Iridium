// --------------------------------------------------------------------------------------------------------------
// A "Launcher" map object (refactor Phase 3e). Settings: "<launcher type> [h] [n]" (NME_Launcher::Init).
//
// Refactor Phase 5 step 4b: placed as an instance of its type's variant (Assets/Prefabs/Enemies/Launcher/<type>), with
// this component added for the object's settings; the type is the variant's. m_launcher is kept only for a name no variant
// has (the object stays a red-box marker).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Launcher : Level_Spawn
	{
		public string m_launcher;		// launcher type name, if the object is not a variant instance

#if UNITY_EDITOR
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			Token( type, 0, 64, out m_launcher );
			Parse_Mode_Flags( type, 1, 64 );

			return( true );
		}
#endif

		// The type's name: the variant's, else the settings' (Level_Spawn.Variant_Name)
		public string Type_Name()
		{
			return( Variant_Name( m_launcher ) );
		}

		// Previews: the setup centres it in the object's box
		public override bool Preview_Centred()
		{
			return( true );
		}
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Launcher launcher = Objects.Make<NME_Launcher>( on );

			if( launcher.Setup( p, sz, this ) )
				spawner.Add( launcher );
		}
	}
}
