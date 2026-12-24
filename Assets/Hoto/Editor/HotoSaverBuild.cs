#if UNITY_EDITOR && UNITY_WEBGL
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Hoto;

public static class HotoSaverBuild
{
    const string Evidence = "Verification/SaverUnity";
    const string Destination = "Builds/SaverUnity";
    const string SmallFont = "Tools/SaverUnity/web-fonts/NotoSansCJKsc-Regular.otf";
    static string Settings()
    {
        var target = NamedBuildTarget.WebGL;
        return $"Target {EditorUserBuildSettings.activeBuildTarget}, compression {PlayerSettings.WebGL.compressionFormat}, " +
            $"fallback {PlayerSettings.WebGL.decompressionFallback}, engine stripping {PlayerSettings.stripEngineCode}, " +
            $"managed stripping {PlayerSettings.GetManagedStrippingLevel(target)}, IL2CPP {PlayerSettings.GetIl2CppCodeGeneration(target)}, " +
            $"API {PlayerSettings.GetApiCompatibilityLevel(target)}, exceptions {PlayerSettings.WebGL.exceptionSupport}, " +
            $"symbols {PlayerSettings.WebGL.debugSymbolMode}, caching {PlayerSettings.WebGL.dataCaching}, " +
            $"memory {PlayerSettings.WebGL.initialMemorySize} to {PlayerSettings.WebGL.maximumMemorySize}, " +
            $"growth {PlayerSettings.WebGL.memoryGrowthMode}, code {UnityEditor.WebGL.UserBuildSettings.codeOptimization}";
    }

    // Called by Tools/SaverUnity/Build.ps1 in its mirrored workspace. The desktop project
    // never enters this path, so its assets, packages and settings cannot be left half exported.
    public static void Build()
    {
        if (!File.Exists("web-workspace.txt"))
            throw new InvalidOperationException("Run Tools/SaverUnity/Build.ps1. Web exports use an isolated copy of this project.");
        if (EditorApplication.isPlaying || EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new InvalidOperationException("Select Web as the active build target and exit play mode.");
        Directory.CreateDirectory(Evidence);
        Directory.CreateDirectory(Destination);
        HotoVerification.RunOrThrow();
        File.Copy("Verification/core-results.txt", Evidence + "/core-results.txt", true);
        var config = new GameConfig();
        JsonUtility.FromJsonOverwrite(File.ReadAllText("Assets/StreamingAssets/hoto-config.json"), config);
        if (!config.Valid()) throw new InvalidDataException("HOTO campaign settings");
        File.WriteAllText(Evidence + "/settings.json", JsonUtility.ToJson(config, true));
        var target = NamedBuildTarget.WebGL;
        var before = Settings();
        // Same font asset GUID, with the glyphs that the eight languages use.
        File.Copy(SmallFont, HotoWebPack.Font, true);
        AssetDatabase.ImportAsset(HotoWebPack.Font, ImportAssetOptions.ForceSynchronousImport);
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);
        // package.mjs splits and compresses the raw engine once its real use is profiled.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        // HOTO_SYMBOLS=1 writes a separate function-name file for processor profiling.
        PlayerSettings.WebGL.debugSymbolMode = Environment.GetEnvironmentVariable("HOTO_SYMBOLS") == "1"
            ? WebGLDebugSymbolMode.External : WebGLDebugSymbolMode.Off;
        PlayerSettings.WebGL.initialMemorySize = 128;
        UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSize;
        AssetDatabase.SaveAssets();
        File.WriteAllText(Evidence + "/settings.txt", before + "\n" + Settings() + "\n");
        HotoWebPack.Prepare();
        using var rendering = new HotoWebRendering();
        rendering.Prepare();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[]{ HotoBuilder.ScenePath }, locationPathName = Destination,
            target = BuildTarget.WebGL, options = BuildOptions.None
        });
        var summary = report.summary;
        File.WriteAllText(Evidence + "/build.txt",
            $"{summary.result}, errors {summary.totalErrors}, warnings {summary.totalWarnings}, {summary.totalSize} bytes, {summary.totalTime}\n");
        if (summary.result != BuildResult.Succeeded) throw new BuildFailedException("HOTO Web build failed.");
    }
}
#endif
