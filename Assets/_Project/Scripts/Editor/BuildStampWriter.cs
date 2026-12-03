using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Writes Assets/_Project/Resources/build_stamp.txt ("build|sha") before every player build, so
// Settings can show "Build 23 · 1a2b3c4". The file is git-ignored; without it the game shows "Build dev · local".
// Build number: CM_BUILD_NUMBER, else the iOS build number Player Settings already carries.
public sealed class BuildStampWriter : IPreprocessBuildWithReport
{
    public const string PathInProject = "Assets/_Project/Resources/build_stamp.txt";

    public int callbackOrder { get { return 0; } }

    public void OnPreprocessBuild(BuildReport report)
    {
        string build = Environment.GetEnvironmentVariable("CM_BUILD_NUMBER");
        if (string.IsNullOrEmpty(build)) build = PlayerSettings.iOS.buildNumber;
        string sha = Git("rev-parse --short=7 HEAD");
        File.WriteAllText(PathInProject, (build ?? "dev") + "|" + (sha ?? "local"));
        AssetDatabase.ImportAsset(PathInProject, ImportAssetOptions.ForceUpdate);
    }

    static string Git(string args)
    {
        try
        {
            var psi = new ProcessStartInfo("git", args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return p.ExitCode == 0 && output.Length > 0 ? output : null;
            }
        }
        catch (Exception)
        {
            return null;
        }
    }
}
