#if UNITY_EDITOR && UNITY_WEBGL
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// HOTO uses sprite, UI and custom weather shaders. Neither game camera enables
// the URP post-processing stack. Do not pull its large noise libraries into
// every Web player. This scope lives only around the Web BuildPlayer call.
internal sealed class HotoWebRendering : IDisposable
{
    readonly List<Action> restore = new();
    internal void Prepare()
    {
        TrimUnusedShaders();
        const string root="Assets/Settings/";
        var settings=AssetDatabase.LoadMainAssetAtPath(root+"UniversalRenderPipelineGlobalSettings.asset");
        if (!settings) return;
        var small=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("81200413a40918d4d8702e94db29911c"));
        if (!small) return;
        foreach (var name in new[]{"Mobile_Renderer.asset","PC_Renderer.asset"})
        {
            var renderer=AssetDatabase.LoadMainAssetAtPath(root+name);
            if (!renderer) continue;
            using var data=new SerializedObject(renderer);
            var legacy=data.FindProperty("postProcessData");
            if (legacy!=null && legacy.objectReferenceValue) Change(renderer,legacy,null);
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        using var serialized=new SerializedObject(settings);
        var it=serialized.GetIterator();
        bool enter=true;
        while (it.Next(enter))
        {
            enter=it.propertyType!=SerializedPropertyType.String && !it.isArray;
            if (it.isArray && it.name!="filmGrainTex" && it.name!="m_BlueNoise256Textures")
                enter=it.propertyPath.Contains("Settings") && it.arraySize<256;
            if (!it.isArray || (it.name!="filmGrainTex" && it.name!="m_BlueNoise256Textures")) continue;
            for (int i=0;i<it.arraySize;i++)
            {
                var element=it.GetArrayElementAtIndex(i);
                if (element.propertyType==SerializedPropertyType.ObjectReference && element.objectReferenceValue is Texture2D)
                    Change(settings,element,small);
            }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("HOTO Web unused post-process references deferred from build: "+restore.Count);
    }

    // Every HOTO material is a sprite, UI, text or custom weather shader, and the camera
    // clears to a color. These switches only drop programs that no HOTO object can use.
    static void TrimUnusedShaders()
    {
        var pipeline=AssetDatabase.LoadMainAssetAtPath("Assets/Settings/UniversalRenderPipelineGlobalSettings.asset");
        if (pipeline) using (var data=new SerializedObject(pipeline))
        {
            var it=data.GetIterator();
            while (it.Next(true)) if (it.name=="m_IncludeTerrainShaders") it.boolValue=false;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var graphics=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
        using (var data=new SerializedObject(graphics))
        {
            foreach (var name in new[]{"m_Deferred","m_DeferredReflections","m_ScreenSpaceShadows","m_DepthNormals","m_MotionVectors","m_LightHalo","m_LensFlare"})
                data.FindProperty(name+".m_Mode").intValue=0;
            // Keep Sprites/Default, UI/Default and the project's text shaders. The rest are the
            // legacy 3D surface shader and the reflection cube helpers.
            var always=data.FindProperty("m_AlwaysIncludedShaders");
            for (int i=always.arraySize-1;i>=0;i--)
            {
                var shader=always.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (shader && !shader.name.StartsWith("Sprites/") && !shader.name.StartsWith("UI/") && !shader.name.StartsWith("TextMeshPro/"))
                {
                    Debug.Log("HOTO Web leaves out shader "+shader.name);
                    always.DeleteArrayElementAtIndex(i);
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(HotoBuilder.ScenePath);
        RenderSettings.skybox=null;
        // The scene has no lights or reflections, but its default lighting data carries a sky cubemap.
        RenderSettings.defaultReflectionMode=UnityEngine.Rendering.DefaultReflectionMode.Custom;
        Lightmapping.lightingDataAsset=null;
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    void Change(Object owner,SerializedProperty property,Object replacement)
    {
        var original=property.objectReferenceValue;
        var path=property.propertyPath;
        restore.Add(()=>{
            using var obj=new SerializedObject(owner);
            obj.FindProperty(path).objectReferenceValue=original;
            obj.ApplyModifiedPropertiesWithoutUndo();
        });
        property.objectReferenceValue=replacement;
    }

    public void Dispose()
    {
        for (int i=restore.Count-1;i>=0;i--) restore[i]();
        AssetDatabase.SaveAssets();
    }
}
#endif
