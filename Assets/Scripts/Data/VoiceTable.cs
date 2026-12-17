// --------------------------------------------------------------------------------------------------------------
// Voice banks, from voices.txt. Each bank has one clip per VFX_Types slot, in enum order.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	public class VoiceTable : ScriptableObject
	{
		[Serializable]
		public class Bank
		{
			public string      m_name;
			public AudioClip[] m_clips;
		}

		public Bank[] m_banks;
	}
}
