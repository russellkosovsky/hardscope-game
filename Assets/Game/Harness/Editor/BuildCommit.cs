using System.IO;
using UnityEditor.Build;

namespace Hardscope.EditorTools
{
    /// <summary>Puts the commit a build is made from into it, as StreamingAssets/commit.txt, for the test report (TestReport). Nothing is added to the project.</summary>
    class BuildCommit : BuildPlayerProcessor
    {
        public override void PrepareForBuild(BuildPlayerContext build) { var file = Path.GetFullPath("Temp/commit.txt"); File.WriteAllText(file, GameBuild.Git("rev-parse --short HEAD")); build.AddAdditionalPathToStreamingAssets(file, "commit.txt"); }
    }
}
