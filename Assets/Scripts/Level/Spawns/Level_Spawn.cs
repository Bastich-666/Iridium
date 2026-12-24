// --------------------------------------------------------------------------------------------------------------
// An enemy placed in a level prefab (refactor Phase 3e). One component per kind (Spawn_Turret, Spawn_Path, ...)
// holds the settings the TMX object packed into its type string ("12 1 4 1 Scorpion loop"), parsed once by the
// importer (Parse, the setup code's own parsing) instead of every time the level is set up.
//
// Enemy_Spawner.Setup walks the level's spawns in order and calls Spawn, which creates the enemy as the old setup
// from the TMX object did. The enemies themselves are still the game's NME classes, driven by App.
//
// Difficulty: 'h' / 'n' in the settings. The setup code read them as it went and gave up on the object in the
// wrong mode; here they are flags, checked where the setup checked them. 'h' is hard only everywhere; 'n' is "not
// hard" except for assemblies, where it is "normal only" (Spawn_Assembly).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.GMode;

namespace Iridium
{
	public abstract class Level_Spawn : Level_Placed
	{
		public bool m_hard_only;		// 'h'
		public bool m_not_hard;			// 'n'

#if UNITY_EDITOR
		// ----------------------------------------------------------------------------------------------------------
		// The settings from a TMX object's type string; false (with the reason) if the setup would have refused it
		// whatever the mode. Called by the importer.
		public abstract bool Parse( string type, out string error );
#endif

		// Create and add the enemy (p, sz: the object's position and size in screen units, as Enemy_Spawner.Setup
		// worked them out). on: this object's GameObject in the level copy, which the enemy lives on (Phase 5 step 5);
		// the settings are read from this component, in the prefab asset.
		public abstract void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on );

		// ----------------------------------------------------------------------------------------------------------
		// Refactor Phase 5 step 4b: a typed enemy is placed as an instance of its type's variant (Enemy_Type), and
		// its type name is the variant's; marker: the name from the settings (an object whose name no variant has).
		// The game looks the name up in its copy of the type table, so the stats are the variant asset's, not
		// overrides on the placed instance.
		protected string Variant_Name( string marker )
		{
			Enemy_Type_Base t = GetComponent<Enemy_Type_Base>();

			return( (t != null) ? t.Row_Name() : marker );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Refactor Phase 5 step 4 (previews): the frame the Scene view shows for the object (Enemy_Preview); by
		// default its type's (a typed enemy, the variant it is an instance of)
		public virtual bool Preview( out Preview_Frame f )
		{
			Enemy_Type_Base t = GetComponent<Enemy_Type_Base>();

			if( t != null )
				return( t.Preview( this, out f ) );

			f = new Preview_Frame();

			return( false );
		}

		// The frame's rotation (radians, anticlockwise), as the setup gives it to the enemy
		public virtual float Preview_Rot()
		{
			return( 0.0f );
		}

		// The setup centres the enemy in the object's box ("Tile centring"); otherwise it stands at the object's
		// top left
		public virtual bool Preview_Centred()
		{
			return( false );
		}

		// Where the frame's handle stands, from the object's top left (pixels, y down, as the setup works it out):
		// the box centre if Preview_Centred, else the top left
		public virtual v2d Preview_Offset()
		{
			return( Preview_Centred() ? new v2d( m_size.x * 0.5f, m_size.y * 0.5f ) : new v2d( 0.0f, 0.0f ) );
		}

		// The object's handle stands in the middle of that frame
		public override v2d Handle_Offset()
		{
			return( Preview_Offset() );
		}

		// A second frame drawn over the first at the same handle, unrotated (a silo's child)
		public virtual bool Preview_Child( out Preview_Frame f )
		{
			f = new Preview_Frame();

			return( false );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The 'h' / 'n' checks of the setup code
		public bool Mode_Ok()
		{
			GMode mode = App.app.m_gmode;

			if( m_hard_only && (mode != GM_Hard) )
				return( false );

			if( m_not_hard && (mode == GM_Hard) )
				return( false );

			return( true );
		}

#if UNITY_EDITOR
		// The parameter loop of most setups: 'h' / 'n' tokens from index first on (other tokens are ignored)
		protected void Parse_Mode_Flags( string type, int first, uint size )
		{
			string buf;
			int    idx = first;

			while( Token( type, idx++, size, out buf ) != 0 )
			{
				switch( buf[0] )
				{
					case 'h':
					case 'H':
						m_hard_only = true;
						break;

					case 'n':
					case 'N':
						m_not_hard = true;
						break;
				}
			}
		}
#endif

		protected override UnityEngine.Color Gizmo_Colour()
		{
			return( new UnityEngine.Color( 1.0f, 0.25f, 0.25f, 0.8f ) );
		}
	}
}
