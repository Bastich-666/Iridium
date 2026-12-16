// --------------------------------------------------------------------------------------------------------------
// Index of the imported original data, keyed by the original relative path (lower case, forward
// slashes), for example "data/levels.txt" or "data/textures/player x360.dds".
// Stands in for the JEng 7z resource file. Built by the editor import tool, loaded from Resources.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public class DataIndex : ScriptableObject
	{
		[Serializable]
		public struct Entry
		{
			public string             m_path;
			public UnityEngine.Object m_asset;
		}

		public List<Entry> m_entries = new List<Entry>();

		Dictionary<string, UnityEngine.Object> m_lookup;

		public void Build()
		{
			m_lookup = new Dictionary<string, UnityEngine.Object>();

			foreach( Entry e in m_entries )
			{
				if( (e.m_asset != null) && !string.IsNullOrEmpty( e.m_path ) )
					m_lookup[ e.m_path ] = e.m_asset;
			}
		}

		public UnityEngine.Object Find( string normalised_path )
		{
			if( m_lookup == null )
				Build();

			m_lookup.TryGetValue( normalised_path, out UnityEngine.Object o );

			return( o );
		}
	}
}
