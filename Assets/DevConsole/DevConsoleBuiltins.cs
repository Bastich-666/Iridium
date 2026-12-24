// --------------------------------------------------------------------------------------------------------------
// The commands and menus every console has
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

namespace DevTools
{
	// ==============================================================================================================
	public sealed partial class DevConsole
	{
		public sealed class Menu
		{
			public string     name;
			public List<Item> items = new List<Item>();
		}

		public sealed class Item
		{
			public string name;
			public string command;		// run as if typed
			public Action action;		// or done directly
		}

		readonly List<Menu> m_menus = new List<Menu>();

		public IReadOnlyList<Menu> Menus => m_menus;

		public void AddMenuItem( string menu, string item, string command )
		{
			Add_Item( menu, new Item { name = item, command = command } );
		}

		public void AddMenuItem( string menu, string item, Action action )
		{
			Add_Item( menu, new Item { name = item, action = action } );
		}

		void Add_Item( string menu, Item item )
		{
			Menu m = m_menus.Find( o => o.name == menu );

			if( m == null )
				m_menus.Add( m = new Menu { name = menu } );

			m.items.Add( item );
		}

		public void Pick( Item item )
		{
			if( item.command != null )
				Run( item.command );
			else
				item.action?.Invoke();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Add_Builtins()
		{
			Register( "help",    (c, line) => Print_Help() );
			Register( "clear",   (c, line) => Clear() );
			Register( "sysinfo", (c, line) => Print_System_Info() );
			Register( "vars",    (c, line) => Do_Variables( line ) );
			Register( "exit",    (c, line) => Application.Quit() );

			AddMenuItem( "Project",  "System info",    "sysinfo" );
			AddMenuItem( "Project",  "Clear",          "clear" );
			AddMenuItem( "Project",  "Close",          () => IsOpen = false );
			AddMenuItem( "Commands", "Help",           "help" );
			AddMenuItem( "Commands", "Variables",      "vars" );
			AddMenuItem( "Window",   "Reset position", () => m_view?.Reset_Position() );
		}

		const string YELLOW = "<color=#FFFF00>";
		const string CYAN   = "<color=#00FFFF>";
		const string RULE   = "<color=#FFFFFF>------------------------------------------------------------";

		void Print_Help()
		{
			foreach( string line in Banner )
				Print( YELLOW + line );

			Print( RULE );
			Print( YELLOW + "Command list:" );

			foreach( Command c in m_commands )
				if( !c.hidden )
					Print( "\t" + CYAN + Plain( c.name ) );
		}

		public void Print_System_Info()
		{
			Resolution r = Screen.currentResolution;

			void Line( string name, string value ) => Print( YELLOW + name + "\t" + CYAN + Plain( value ) );

			Print( RULE );
			Line( "OS",      SystemInfo.operatingSystem );
			Line( "CPU",     SystemInfo.processorType.Trim() + " (" + SystemInfo.processorCount + " threads)" );
			Line( "RAM",     (SystemInfo.systemMemorySize / 1024.0f).ToString( "0.0" ) + " GB" );
			Line( "GPU",     SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsMemorySize + " MB" );
			Line( "API",     SystemInfo.graphicsDeviceVersion );
			Line( "Display", Screen.width + " x " + Screen.height + " on " + r.width + " x " + r.height + " at " +
			                 r.refreshRateRatio.value.ToString( "0" ) + " Hz" );
			Line( "Unity",   Application.unityVersion );
			Line( "App",     Application_Name ?? (Application.productName + " " + Application.version) );
			Print( RULE );
		}

		// vars: list them; vars <number>: show one; vars <number> <value>: set it
		void Do_Variables( string line )
		{
			string[] w = line.Split( new[] { ' ', '\t' }, 3, StringSplitOptions.RemoveEmptyEntries );

			if( w.Length < 2 )
			{
				if( m_variables.Count == 0 )
					Print( "No variables" );

				for( int i=0; i<m_variables.Count; i++ )
					Print( i + "\t" + Plain( m_variables[ i ].name ) + "\t\t" + Plain( m_variables[ i ].get() ) );

				return;
			}

			if( !int.TryParse( w[ 1 ], out int n ) || (n < 0) || (n >= m_variables.Count) )
			{
				Print( "<color=#FF0000>Invalid index" );
				return;
			}

			Variable v = m_variables[ n ];

			if( (w.Length > 2) && (v.set != null) )
				v.set( w[ 2 ] );

			Print( n + "\t" + Plain( v.name ) + "\t\t" + Plain( v.get() ) );
		}
	}
}
