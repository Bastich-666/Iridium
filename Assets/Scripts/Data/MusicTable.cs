// --------------------------------------------------------------------------------------------------------------
// Built in music tracks, from music.txt (MId_User entries, in order). User music still comes from
// user_music.txt in the user data folder.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	public class MusicTable : ScriptableObject
	{
		[Serializable]
		public class Track
		{
			public string    m_title;
			public AudioClip m_clip;
		}

		public Track[] m_tracks;
	}
}
