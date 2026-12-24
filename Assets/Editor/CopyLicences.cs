// --------------------------------------------------------------------------------------------------------------
// After a desktop build, puts a readable copy of the third party licences beside the game, where a player can
// open them (the copies under Resources are packed into the data files).
// --------------------------------------------------------------------------------------------------------------

using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Iridium.EditorTools
{
	public class CopyLicences : IPostprocessBuildWithReport
	{
		static readonly string[] s_files =
		{
			"Assets/DevConsole/Resources/DevConsole/Audiowide-OFL.txt",
		};

		public int callbackOrder => 0;

		public void OnPostprocessBuild( BuildReport report )
		{
			// An Android package has no folder beside it
			if( report.summary.platformGroup != BuildTargetGroup.Standalone )
				return;

			string folder = Path.GetDirectoryName( report.summary.outputPath );

			foreach( string file in s_files )
				File.Copy( file, Path.Combine( folder, Path.GetFileName( file ) ), true );
		}
	}
}
