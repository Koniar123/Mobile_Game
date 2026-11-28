using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Menu "Farma > Build APK": ustawia opcje Androida i buduje Builds/FlowerFarm.apk.
// Development Build = widać przyciski TEST i zakupy idą przez testowy sklep (bez prawdziwych płatności).
public static class BuildApk
{
    const string OutputPath = "Builds/FlowerFarm.apk";

    [MenuItem("Farma/Build APK (test)")]
    public static void BuildDevelopment() => Build(true);

    [MenuItem("Farma/Build APK (release)")]
    public static void BuildRelease() => Build(false);

    static void Build(bool development)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
            !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            Debug.LogError("Nie udało się przełączyć na Androida. Zainstaluj moduł Android Build Support w Unity Hub.");
            return;
        }

        PlayerSettings.companyName = "Koniar";
        PlayerSettings.productName = "Flower Farm";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.koniar.flowerfarm");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false; // .apk, nie .aab

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            options = development ? BuildOptions.Development : BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"APK gotowe: {Path.GetFullPath(OutputPath)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime:mm\\:ss})");
            EditorUtility.RevealInFinder(OutputPath);
        }
        else
        {
            Debug.LogError($"Build nieudany: {summary.result}, błędów: {summary.totalErrors}. Szczegóły w Console.");
        }
    }
}
