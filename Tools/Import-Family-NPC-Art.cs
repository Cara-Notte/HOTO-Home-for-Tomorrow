// Standalone eval_file statement block; artwork is stored as complete textures,
// matching ProceduralArt.Art's existing runtime Sprite.Create path.
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
var directory = "Assets/Hoto/Art/Resources/Coastal";
int count = 0;
foreach (var path in System.IO.Directory.GetFiles(directory, "*.png"))
{
    var name = System.IO.Path.GetFileNameWithoutExtension(path);
    if (!(name.StartsWith("mom") || name.StartsWith("npc_") || name.StartsWith("menu_victory_"))) continue;
    var importer = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
    if (importer == null) throw new System.Exception("Missing texture importer: " + path);
    importer.filterMode = UnityEngine.FilterMode.Point;
    importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
    importer.mipmapEnabled = false;
    importer.alphaIsTransparency = true;
    importer.npotScale = UnityEditor.TextureImporterNPOTScale.None;
    importer.maxTextureSize = 2048;
    importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    importer.SaveAndReimport();
    count++;
}
UnityEditor.AssetDatabase.SaveAssets();
return "Imported " + count + " Mom/NPC/ending textures without compression or mipmaps.";
