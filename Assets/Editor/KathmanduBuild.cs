using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class KathmanduBuild
{
    public const string Scene = "Assets/Scenes/NagPokhari.unity";
    const string Folder = "Assets/RacingSettings";
    const string Pipeline = Folder + "/MobileURP.asset";

    [InitializeOnLoadMethod]
    static void OnImport()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Pipeline)) Configure();
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!Application.isBatchMode && string.IsNullOrEmpty(active.path) && !active.isDirty)
                EditorSceneManager.OpenScene(Scene);
        };
    }

    [MenuItem("Kathmandu Racing/Configure project")]
    public static void Configure()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "RacingSettings");
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Pipeline);
        if (!pipeline)
        {
            string rendererPath = Folder + "/MobileRenderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (!renderer)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
                EditorUtility.SetDirty(renderer);
            }
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.msaaSampleCount = 2;
            pipeline.supportsHDR = false;
            AssetDatabase.CreateAsset(pipeline, Pipeline);
        }
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        PlayerSettings.productName = "Kathmandu Racing";
        PlayerSettings.companyName = "Kathmandu Racing";
        PlayerSettings.bundleVersion = "0.7.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kathmanduracing.pilot");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.bundleVersionCode = 7;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Kathmandu Racing/Open pilot scene")]
    static void OpenPilot()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Scene);
    }

    [MenuItem("Kathmandu Racing/Build Android APK")]
    public static void Android()
    {
        Configure();
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new InvalidOperationException("Install Android Build Support, SDK & NDK Tools and OpenJDK for this editor in Unity Hub.");
        Directory.CreateDirectory("Builds/Android");
        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { Scene },
            locationPathName = "Builds/Android/KathmanduRacing.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Android build failed: " + report.summary.result);
        Debug.Log("APK: " + Path.GetFullPath(report.summary.outputPath));
    }
}
