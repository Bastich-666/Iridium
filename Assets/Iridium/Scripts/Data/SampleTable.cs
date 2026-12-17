// --------------------------------------------------------------------------------------------------------------
// Sound effects, from samples.txt: the sample's base volume and clip for each SFX_Types slot.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	public class SampleTable : ScriptableObject
	{
		[Serializable]
		public class Entry
		{
			public SFX_Types m_type;
			public string    m_name;			// Parameter name in samples.txt
			public float     m_volume;
			public AudioClip m_clip;
		}

		// "Music-Title" / "Music-Name_Entry" / "Music-Completion" (read by the original but never used)
		public string  m_title_music;
		public string  m_name_entry_music;
		public string  m_completion_music;

		public Entry[] m_samples;
	}
}
