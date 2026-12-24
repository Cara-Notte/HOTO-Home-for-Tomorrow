#if UNITY_EDITOR && UNITY_ANDROID
using System;
using System.IO;

using Hoto;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the Android app. Tools/Mobile/Build.ps1 calls it in a mirrored copy of the project,
// so the Windows game's settings and files are never changed.
public static class HotoMobileBuild
{
    const string Icons = "Assets/Hoto/MobileIcons";

    public static void Build()
    {
        if (!File.Exists("mobile-workspace.txt"))
            throw new InvalidOperationException("Run Tools/Mobile/Build.ps1. Android builds use a separate copy of this project.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Select Android as the active build target.");
        Directory.CreateDirectory("Verification");
        HotoVerification.RunOrThrow();

        const string settings = "Assets/Hoto/Resources/hoto-config.json";
        File.Copy("Assets/StreamingAssets/hoto-config.json", settings, true);
        AssetDatabase.ImportAsset(settings, ImportAssetOptions.ForceSynchronousImport);
        var config = new GameConfig();
        JsonUtility.FromJsonOverwrite(File.ReadAllText(settings), config);
        if (!config.Valid()) throw new InvalidDataException("HOTO campaign settings");

        var target = NamedBuildTarget.Android;
        PlayerSettings.companyName = "Caranotte";
        PlayerSettings.productName = "HOTO";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.SetApplicationIdentifier(target, "com.caranotte.hoto");
        PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSpeed);
        // Scripts read a few types by name, so strip unused code carefully.
        PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Low);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        // Draws beside a camera cutout, never under it.
        PlayerSettings.Android.renderOutsideSafeArea = false;
        PlayerSettings.SplashScreen.backgroundColor = new Color(.09f, .16f, .14f);
        SetIcons(target);

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.development = false;
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Builds/Android");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { HotoBuilder.ScenePath }, locationPathName = "Builds/Android/HOTO.apk",
            target = BuildTarget.Android, options = BuildOptions.None
        });
        var summary = report.summary;
        File.WriteAllText("Verification/android-build.txt",
            $"{summary.result}, errors {summary.totalErrors}, warnings {summary.totalWarnings}, {summary.totalSize} bytes, {summary.totalTime}\n");
        if (summary.result != BuildResult.Succeeded) throw new BuildFailedException("HOTO Android build failed.");
    }

    static void SetIcons(NamedBuildTarget target)
    {
        foreach (string file in Directory.GetFiles(Icons, "*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Icons}/icon-{name}.png")
            ?? throw new FileNotFoundException("App icon " + name);
        void Fill(PlatformIconKind kind, params Texture2D[] layers)
        {
            var icons = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var icon in icons) icon.SetTextures(layers);
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }
        Fill(AndroidPlatformIconKind.Adaptive, Load("background"), Load("foreground"));
        Fill(AndroidPlatformIconKind.Round, Load("legacy"));
        Fill(AndroidPlatformIconKind.Legacy, Load("legacy"));
    }
}
#endif
