using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the game from the menu (Carnage Seeker/...) or headless via -executeMethod.</summary>
public static class GameBuilder
{
    static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

    [MenuItem("Carnage Seeker/Build Windows")]
    public static void BuildWindows() =>
        Build(BuildTarget.StandaloneWindows64, "Build/Windows/CarnageSeeker.exe");

    [MenuItem("Carnage Seeker/Build Android APK")]
    public static void BuildAndroid()
    {
        EditorUserBuildSettings.buildAppBundle = false;
        Build(BuildTarget.Android, "Build/CarnageSeeker.apk");
    }

    static void Build(BuildTarget target, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(Scenes, path, target, BuildOptions.None);
        var summary = report.summary;
        Debug.Log($"[GameBuilder] {target}: {summary.result}, {summary.totalErrors} errors, {summary.totalSize / 1048576f:F1} MB -> {path}");
        if (summary.result != BuildResult.Succeeded)
            throw new Exception($"{target} build failed");
    }
}
