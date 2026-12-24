#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Hoto;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HotoBuilder
{
    public const string ScenePath = "Assets/Hoto/Scenes/Hoto.unity";
    public static void BatchPrepareAndBuild()
    {
        try
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                AssetDatabase.importPackageCompleted += ResumeBatchAfterTMP;
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                return; // Package imports finish on a later Editor tick.
            }
            Prepare();
            HotoVerification.RunOrThrow();
            BuildWindows();
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Directory.CreateDirectory("Verification");
            File.WriteAllText("Verification/batch-error.txt", error.ToString());
            EditorApplication.Exit(1);
        }
    }
    static void ResumeBatchAfterTMP(string packageName)
    {
        AssetDatabase.importPackageCompleted -= ResumeBatchAfterTMP;
        EditorApplication.delayCall += BatchPrepareAndBuild;
    }
    [MenuItem("HOTO/Prepare Game Scene")]
    public static void Prepare()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before preparing the scene.");
        Directory.CreateDirectory("Assets/Hoto/Scenes");
        Directory.CreateDirectory("Assets/Hoto/Resources");
        Directory.CreateDirectory("Assets/StreamingAssets");
        string configPath = "Assets/StreamingAssets/hoto-config.json";
        if (!File.Exists(configPath)) File.WriteAllText(configPath, JsonUtility.ToJson(new GameConfig(), true));
        AssetDatabase.Refresh();
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            AssetDatabase.importPackageCompleted += ResumePrepareAfterTMP;
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            return;
        }
        EnsureFont();
        EnsureShaders();
        if (!File.Exists(ScenePath))
        {
            // Additively create our scene, preserving the original open scene and its unsaved work.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            new GameObject("HOTO • Campaign", typeof(GameController));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        else if (!SceneManager.GetSceneByPath(ScenePath).isLoaded) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        var hoto = SceneManager.GetSceneByPath(ScenePath);
        SceneManager.SetActiveScene(hoto);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        var previous = EditorBuildSettings.scenes.Where(s => s.path != ScenePath && File.Exists(s.path))
            .Select(s => new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(previous).ToArray();
        PlayerSettings.companyName = "Hoto Student Project";
        PlayerSettings.productName = "HOTO Home for Tomorrow";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        AssetDatabase.SaveAssets();
        Debug.Log("HOTO scene, font, editable configuration and Windows settings prepared.");
    }
    static void ResumePrepareAfterTMP(string packageName)
    {
        AssetDatabase.importPackageCompleted -= ResumePrepareAfterTMP;
        EditorApplication.delayCall += Prepare;
    }
    static void EnsureFont()
    {
        const string path = "Assets/Hoto/Resources/HotoFont.asset";
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;
        var fontGuid = AssetDatabase.FindAssets("LiberationSans t:Font").FirstOrDefault();
        var source = string.IsNullOrEmpty(fontGuid) ? null : AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(fontGuid));
        if (source == null) throw new InvalidOperationException("TMP essential font source is missing. Import TMP Essential Resources, then prepare again.");
        var font = TMP_FontAsset.CreateFontAsset(source, 48, 5, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
            1024, 1024, AtlasPopulationMode.Dynamic);
        if (font == null) throw new InvalidOperationException("Could not create HOTO font from TMP essentials.");
        font.name = "HotoFont";
        font.isMultiAtlasTexturesEnabled = true;
        AssetDatabase.CreateAsset(font, path);
        foreach (var texture in font.atlasTextures) if (texture != null) AssetDatabase.AddObjectToAsset(texture, font);
        if (font.material != null) AssetDatabase.AddObjectToAsset(font.material, font);
        // Populate all current English copy in the editor; dynamic atlases support later text too.
        font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;'-+/()[]<>%=|_&\n\"•→", out string missing);
        EditorUtility.SetDirty(font);
    }
    static void EnsureShaders()
    {
        var graphics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
        if (graphics == null) return;
        var serialized = new SerializedObject(graphics);
        var shaders = serialized.FindProperty("m_AlwaysIncludedShaders");
        foreach (string shaderName in new[] { "Sprites/Default", "TextMeshPro/Distance Field", "TextMeshPro/Mobile/Distance Field" })
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) continue;
            bool exists = false;
            for (int i = 0; i < shaders.arraySize; i++) if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader) exists = true;
            if (!exists) { shaders.InsertArrayElementAtIndex(shaders.arraySize); shaders.GetArrayElementAtIndex(shaders.arraySize - 1).objectReferenceValue = shader; }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
    [MenuItem("HOTO/Build Windows")]
    public static void BuildWindows()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before building.");
        if (!File.Exists(ScenePath)) Prepare();
        Directory.CreateDirectory("Builds/Windows");
        Directory.CreateDirectory("Verification");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath }, locationPathName = "Builds/Windows/HOTO.exe",
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        string result = $"Result: {report.summary.result}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\nSize: {report.summary.totalSize}\nTime: {report.summary.totalTime}\nOutput: {report.summary.outputPath}\n";
        File.WriteAllText("Verification/build-results.txt", result);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Windows build failed. " + result);
        File.Copy("README.md", "Builds/Windows/README.md", true);
        Debug.Log("HOTO WINDOWS BUILD SUCCEEDED\n" + result);
    }
}
#endif
