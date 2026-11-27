using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// One-time project setup and test build for xcricket.
// Run from the menu: xcricket > Apply Project Setup / Build Android APK
public static class XcricketSetup
{
    [MenuItem("xcricket/Apply Project Setup")]
    public static void Apply()
    {
        // Folders for game content (Blender .blend/.fbx files go in Art/Models)
        string[] folders = {
            "Assets/Art/Models", "Assets/Art/Textures", "Assets/Art/Materials", "Assets/Art/Animations",
            "Assets/Audio", "Assets/Prefabs", "Assets/Scenes", "Assets/Scripts/Gameplay",
            "Assets/Scripts/Cards", "Assets/Scripts/UI", "Assets/Scripts/AI", "Assets/UI"
        };
        foreach (var f in folders) Directory.CreateDirectory(f);

        PlayerSettings.companyName = "Datix AI";
        PlayerSettings.productName = "xcricket";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.datixai.xcricket");
        // Version comes from the repo's VERSION file (MAJOR.MINOR.PATCH)
        string version = File.ReadAllText("../VERSION").Trim();
        var parts = System.Array.ConvertAll(version.Split('.'), int.Parse);
        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = parts[0] * 10000 + parts[1] * 100 + parts[2];

        // Cricket plays best in landscape
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        // IL2CPP, ARM64 (the Android 15 emulator runs ARM64 apps through translation)
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("xcricket: project setup applied");
    }

    [MenuItem("xcricket/Build Android APK")]
    public static void BuildApk()
    {
        Apply();
        Directory.CreateDirectory("../Builds");
        var scenes = System.Array.ConvertAll(
            System.Array.FindAll(EditorBuildSettings.scenes, s => s.enabled), s => s.path);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = scenes,
            locationPathName = "../Builds/xcricket.apk",
            target = BuildTarget.Android,
            options = BuildOptions.Development
        });
        Debug.Log("xcricket: build " + report.summary.result + ", size " + report.summary.totalSize);
        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
