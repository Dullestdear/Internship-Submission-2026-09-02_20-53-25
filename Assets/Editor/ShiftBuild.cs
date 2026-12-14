using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ShiftBuild
{
    [MenuItem("Tools/Build Shift of the Dead (Windows)")]
    public static void Windows()
    {
        var options = new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/ShiftOfTheDead.unity" },
            locationPathName = "Builds/Shift/Shift of the Dead.exe",
            target = BuildTarget.StandaloneWindows64
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Shift build failed: " + report.summary.result);
        Debug.Log("Shift build succeeded");
    }
}
