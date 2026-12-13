using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Menu "Farma > Build ...": ustawia opcje Androida i buduje grę.
//  - Build APK (test): Development Build - widać przyciski TEST, zakupy idą przez testowy sklep.
//  - Build APK (release): wersja jak w sklepie, do zainstalowania na własnym telefonie.
//  - Build AAB (Google Play): plik do wysłania w Google Play Console. Sam podbija numer wersji
//    i wymaga własnego klucza (keystore) ustawionego w Player Settings > Publishing Settings.
public static class BuildApk
{
    const string ApkPath = "Builds/FlowerFarm.apk";
    const string AabPath = "Builds/FlowerFarm.aab";
    const string Version = "1.0.0";

    [MenuItem("Farma/Build APK (test)")]
    public static void BuildDevelopment() => Build(true, false);

    [MenuItem("Farma/Build APK (release)")]
    public static void BuildRelease() => Build(false, false);

    [MenuItem("Farma/Build AAB (Google Play)")]
    public static void BuildGooglePlay() => Build(false, true);

    static void Build(bool development, bool appBundle)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
            !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            Debug.LogError("Nie udało się przełączyć na Androida. Zainstaluj moduł Android Build Support w Unity Hub.");
            return;
        }

        PlayerSettings.companyName = "Koniar";
        PlayerSettings.productName = "Flower Farm";
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.koniar.flowerfarm");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        // Google Play wymaga 64 bitów; ARMv7 dokładamy dla starszych telefonów w wersji sklepowej.
        PlayerSettings.Android.targetArchitectures = appBundle
            ? AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7
            : AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = appBundle;

        if (appBundle)
        {
            if (!PlayerSettings.Android.useCustomKeystore)
            {
                Debug.LogError("Google Play needs your own keystore. Open Player Settings > Publishing Settings, " +
                               "create a keystore (Keystore Manager), keep the file and passwords safe, then build again.");
                return;
            }
            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            {
                Debug.LogError("Enter the keystore and key passwords in Player Settings > Publishing Settings " +
                               "(Unity forgets them after a restart), then build again.");
                return;
            }
            // Każdy plik wysłany do Google Play musi mieć wyższy numer wersji niż poprzedni.
            PlayerSettings.Android.bundleVersionCode++;
            AssetDatabase.SaveAssets();
            Debug.Log($"Version {Version}, version code {PlayerSettings.Android.bundleVersionCode}");
        }

        string outputPath = appBundle ? AabPath : ApkPath;

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = development ? BuildOptions.Development : BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"{(appBundle ? "AAB" : "APK")} gotowe: {Path.GetFullPath(outputPath)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime:mm\\:ss})");
            EditorUtility.RevealInFinder(outputPath);
        }
        else
        {
            Debug.LogError($"Build nieudany: {summary.result}, błędów: {summary.totalErrors}. Szczegóły w Console.");
        }
    }
}
