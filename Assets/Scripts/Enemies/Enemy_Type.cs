// --------------------------------------------------------------------------------------------------------------
// Enemy_Type (refactor Phase 5 step 4a): one row of an enemy type table, on a prefab variant of its family's
// prefab (Assets/Prefabs/Enemies/<Family>/<row name>.prefab). The variants are the master copy of the type tables:
// edit the stats in the inspector. GameData lists each family's variants in the original table order, and
// NME_Handler.Init copies their rows (the game never changes the assets), so names and indices resolve as before.
//
// One concrete class per family (Unity needs a component's file named after its class): Mine_Type, ...
// Iridium > Import Data Tables writes the variants again from the original text files (overwriting edits).
// Enemy_Type_Base finds any of them (GetComponent), and gives the row's type name.
//
// Preview (refactor Phase 5 step 4, previews): the frame the Scene view shows for the type (Enemy_Preview), with s
// the placed object's spawn component (null: the variant opened on its own).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public abstract class Enemy_Type_Base : MonoBehaviour
	{
		public abstract string Row_Name();

		public virtual bool Preview( Level_Spawn s, out Preview_Frame f )
		{
			f = new Preview_Frame();

			return( false );
		}

		// A frame of one of the game's sheets, its width in screen widths
		protected static bool Frame( UnityEngine.Sprite sprite, float width, out Preview_Frame f )
		{
			f          = new Preview_Frame();
			f.m_sprite = sprite;
			f.m_width  = width;

			return( sprite != null );
		}
	}

	public abstract class Enemy_Type<T> : Enemy_Type_Base where T : class
	{
		public T m_type;		// the row
	}
}
