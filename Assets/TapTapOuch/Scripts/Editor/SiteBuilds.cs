using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>
    /// Builds the game for the web sites: a folder to test and a ZIP to upload, both in Builds.
    /// Every site has a build profile of its own. Unity stays on that platform afterwards.
    /// </summary>
    public static class SiteBuilds
    {
        const string Profiles = "Assets/Settings/Build Profiles/";

        [MenuItem("Tap Tap Ouch/Build for itch.io")]
        public static void Itch() => Debug.Log(Build("itch.io", "itch"));

        /// <returns>What came out, in one line.</returns>
        public static string Build(string profileName, string folderName)
        {
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(Profiles + profileName + ".asset");
            if (profile == null) throw new FileNotFoundException("There is no build profile " + profileName);

            string folder = Path.Combine("Builds", folderName), zip = Path.Combine("Builds", "Tap-Tap-Ouch-" + PlayerSettings.bundleVersion + "-" + folderName + ".zip");
            // Files of the last build would end up in the ZIP too.
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            File.Delete(zip);

            BuildProfile.SetActiveBuildProfile(profile);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions { buildProfile = profile, locationPathName = folder, options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("The build for " + profileName + " did not work: " + report.SummarizeErrors());

            ZipFile.CreateFromDirectory(folder, zip);
            return $"{zip}: {new FileInfo(zip).Length / 1048576.0:0.0} MB in {report.summary.totalTime.TotalMinutes:0} minutes, {report.summary.totalWarnings} warnings";
        }
    }
}
