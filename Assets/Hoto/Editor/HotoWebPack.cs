#if UNITY_EDITOR && UNITY_WEBGL
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

// Runs only inside the disposable export workspace that Tools/SaverUnity/Build.ps1 mirrors
// from this project. Pictures leave the Unity player as an index of sizes and slices. The
// page delivers their exact pixels. Recordings and the multilingual font become separate
// bundles that load after the player has control.
internal static class HotoWebPack
{
    const string Art = "Assets/Hoto/Art/Resources/", Sounds = "Assets/Hoto/Resources/";
    const string Index = "Assets/Hoto/Resources/SaverArtwork.bytes";
    internal const string Font = "Assets/Hoto/Resources/NotoSansCJKsc-Regular.otf";
    const string Bundles = "Builds/HotoStream", Shelf = "Assets/HotoStreamed";

    internal static void Prepare()
    {
        WriteIndex();
        AssetDatabase.ImportAsset(Index, ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.CreateFolder("Assets", "HotoStreamed");
        string phrases = SplitLanguages();
        Directory.CreateDirectory(Bundles);
        var builds = new[] {
            Bundle("foley", "HotoFoley"), Bundle("ambience", "HotoWeather", "HotoCalls"),
            new AssetBundleBuild { assetBundleName = "fonts", assetNames = new[] { Font, phrases }, addressableNames = new[] { "unicode", "phrases" } }
        };
        // Brotli compresses the uncompressed container better than a second pass over LZ4.
        if (!BuildPipeline.BuildAssetBundles(Bundles, builds,
            BuildAssetBundleOptions.UncompressedAssetBundle | BuildAssetBundleOptions.StrictMode, BuildTarget.WebGL))
            throw new IOException("Cannot create sound and font bundles.");

        // Nothing under a Resources folder may enter the player twice.
        foreach (string path in new[] { Art + "Coastal", Art + "Characters", Art + "ClockDial.png", Art + "ClockHourHand.png",
            Art + "ClockMinuteHand.png", Sounds + "HotoMusic", Sounds + "HotoFoley", Sounds + "HotoCalls", Sounds + "HotoWeather",
            Font, Sounds + "HotoFont.asset", "Assets/TextMesh Pro/Resources/Fonts & Materials" })
        {
            string error = AssetDatabase.MoveAsset(path, Shelf + "/" + Path.GetFileName(path));
            if (!string.IsNullOrEmpty(error)) throw new IOException(path + ": " + error);
        }
        // The browser UI creates its face from Manrope and assigns it as the default at startup.
        using var text = new SerializedObject(AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset"));
        text.FindProperty("m_defaultFontAsset").objectReferenceValue = null;
        text.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    static AssetBundleBuild Bundle(string name, params string[] folders)
    {
        var files = folders.SelectMany(f => Directory.GetFiles(Sounds + f, "*.wav")).Select(f => f.Replace('\\', '/')).ToArray();
        return new AssetBundleBuild { assetBundleName = name, assetNames = files,
            addressableNames = files.Select(f => f.Substring(Sounds.Length, f.Length - Sounds.Length - 4)).ToArray() };
    }

    // English and Indonesian stay in the player. The complete table travels with the font
    // that the other six languages need anyway.
    static string SplitLanguages()
    {
        var all = new List<string>();
        foreach (string file in Directory.GetFiles(Sounds + "Languages", "*.txt"))
        {
            var rows = File.ReadAllLines(file).Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("//")).ToArray();
            all.AddRange(rows);
            File.WriteAllLines(file, rows.Select(l => string.Join("|", l.Split('|').Take(2))));
            AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceSynchronousImport);
        }
        const string path = Shelf + "/phrases.txt";
        File.WriteAllText(path, string.Join("\n", all));
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return path;
    }

    static void WriteIndex()
    {
        using var output = new BinaryWriter(File.Open(Index, FileMode.CreateNew));
        var files = Directory.GetFiles(Art, "*.png", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).ToArray();
        Array.Sort(files, StringComparer.Ordinal);
        output.Write(files.Length);
        foreach (string file in files)
        {
            string key = file.Substring(Art.Length, file.Length - Art.Length - 4);
            byte[] bytes = File.ReadAllBytes(file);
            int Read(int at) => bytes[at] << 24 | bytes[at + 1] << 16 | bytes[at + 2] << 8 | bytes[at + 3];
            int width = Read(16), height = Read(20);
            string page = "Builds/MobileImages/" + key + ".png.jpg";
            if (File.Exists(page))
            {
                var texture = new Texture2D(2, 2);
                if (!texture.LoadImage(File.ReadAllBytes(page))) throw new IOException(page);
                (width, height) = (texture.width, texture.height);
                UnityEngine.Object.DestroyImmediate(texture);
            }
            output.Write(key); output.Write(width); output.Write(height); output.Write(key.StartsWith("Clock"));
        }
        var sheets = files.Where(f => f.Contains("/Characters/")).ToArray();
        output.Write(sheets.Length);
        foreach (string file in sheets)
        {
            var slices = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            if (slices.Length == 0) throw new InvalidDataException(file);
            output.Write(file.Substring(Art.Length, file.Length - Art.Length - 4));
            output.Write(slices.Length);
            foreach (var sprite in slices)
            {
                var rect = sprite.rect;
                output.Write(sprite.name);
                output.Write(rect.x); output.Write(rect.y); output.Write(rect.width); output.Write(rect.height);
                output.Write(sprite.pivot.x / rect.width); output.Write(sprite.pivot.y / rect.height);
                output.Write(sprite.pixelsPerUnit);
            }
        }
    }
}
#endif
