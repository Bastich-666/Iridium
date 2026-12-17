// --------------------------------------------------------------------------------------------------------------
// A plain sprite sheet (refactor Phase 2): one texture whose cells are all Unity sprites, with no mirrored cells
// and no font metrics. All the game needs beyond the sprites is the sheet's name, its texture's file name (the
// Texture_Manager key) and its frame capacity, the most quads it draws at once (the .spr's "frames"; a Unity
// sprite has no place for it). Kept in GameData; made by Iridium > Import Sprite Sheets.
//
// Sheets that need more (mirrored cells, several textures, font metrics, cells no sprite can hold) are
// SpriteSheet assets in Assets/Sprites.
// --------------------------------------------------------------------------------------------------------------

using System;

namespace Iridium
{
	[Serializable]
	public class SpriteSet
	{
		public string               m_path;       // "data/textures/<name>.spr", normalised (the lookup key)
		public string               m_texture;    // texture file name as the .spr gave it
		public int                  m_frames;     // frame (quad) capacity, -1 if the .spr gave none
		public UnityEngine.Sprite[] m_sprites;    // the cells in frame order, "<name> <cell>" on the texture
	}
}
