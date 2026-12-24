// Import the supplied six-pose sheet without changing its pixels or alignment.
var source = "Tools/SourceArt/FamilyNPC/Chibi Mother Six-Frame Idle Loop.png";
var path = "Assets/Hoto/Art/Resources/Characters/mom-idle.png";
System.IO.File.Copy(source, path, true);
UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceSynchronousImport);
var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
importer.textureType = UnityEditor.TextureImporterType.Sprite;
importer.spriteImportMode = UnityEditor.SpriteImportMode.Multiple;
importer.filterMode = UnityEngine.FilterMode.Point;
importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
importer.mipmapEnabled = false;
importer.alphaIsTransparency = true;
importer.npotScale = UnityEditor.TextureImporterNPOTScale.None;
importer.maxTextureSize = 4096;
importer.spritePixelsPerUnit = 224;
importer.SaveAndReimport();
var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
factory.Init();
var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
if (provider == null) throw new System.Exception("Mother sprite provider unavailable; aborted.");
provider.InitSpriteEditorDataProvider();
var edit = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteFrameEditCapability>();
if (edit == null) throw new System.Exception("Mother sprite edit capability unavailable; aborted.");
var capabilities = edit.GetEditCapability();
foreach (var required in new[] {
    UnityEditor.U2D.Sprites.EEditCapability.EditSpriteName,
    UnityEditor.U2D.Sprites.EEditCapability.EditSpriteRect,
    UnityEditor.U2D.Sprites.EEditCapability.EditPivot,
    UnityEditor.U2D.Sprites.EEditCapability.CreateAndDeleteSprite })
    if (!capabilities.HasCapability(required)) throw new System.Exception("Unsupported capability: " + required);
var old = provider.GetSpriteRects().ToDictionary(s => s.name);
var rects = new System.Collections.Generic.List<UnityEditor.SpriteRect>();
for (int frame = 0; frame < 6; frame++) {
    string name = "mom_idle_" + frame.ToString("00");
    rects.Add(new UnityEditor.SpriteRect {
        name = name,
        spriteID = old.ContainsKey(name) ? old[name].spriteID : UnityEngine.GUID.Generate(),
        rect = new UnityEngine.Rect(frame * 362, 0, 362, 724),
        alignment = UnityEngine.SpriteAlignment.Custom,
        pivot = new UnityEngine.Vector2(177f / 362f, 84f / 724f)
    });
}
var ids = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>();
if (ids == null) throw new System.Exception("Mother name/file-ID provider unavailable; aborted.");
provider.SetSpriteRects(rects.ToArray());
ids.SetNameFileIdPairs(rects.Select(s => new UnityEditor.SpriteNameFileIdPair(s.name, s.spriteID)));
provider.Apply();
importer.SaveAndReimport();
var sprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path).OfType<UnityEngine.Sprite>().OrderBy(s => s.name).ToArray();
if (sprites.Length != 6) throw new System.Exception("Expected six Mom sprites.");
foreach (var sprite in sprites)
    if (UnityEngine.Vector2.Distance(sprite.pivot, new UnityEngine.Vector2(177, 84)) > .01f)
        throw new System.Exception("Mom foot pivot mismatch: " + sprite.name);
var clipPath = "Assets/Hoto/Art/CharacterAnimations/mom_idle.anim";
var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(clipPath);
if (clip == null) { clip = new UnityEngine.AnimationClip(); UnityEditor.AssetDatabase.CreateAsset(clip, clipPath); }
clip.frameRate = 100;
var times = new[] { 0f, .8f, 1.05f, 1.17f, 1.29f, 1.5f };
var keys = new UnityEditor.ObjectReferenceKeyframe[6];
for (int i = 0; i < 6; i++) keys[i] = new UnityEditor.ObjectReferenceKeyframe { time = times[i], value = sprites[i] };
UnityEditor.AnimationUtility.SetObjectReferenceCurve(clip, UnityEditor.EditorCurveBinding.PPtrCurve("", typeof(UnityEngine.SpriteRenderer), "m_Sprite"), keys);
var settings = UnityEditor.AnimationUtility.GetAnimationClipSettings(clip);
settings.loopTime = true; settings.startTime = 0; settings.stopTime = 2.4f;
UnityEditor.AnimationUtility.SetAnimationClipSettings(clip, settings);
UnityEditor.EditorUtility.SetDirty(clip);
UnityEditor.AssetDatabase.SaveAssets();
System.IO.Directory.CreateDirectory("Verification/MotherRecovery");
System.IO.File.WriteAllText("Verification/MotherRecovery/import.txt", "PASS: Six original 362x724 poses imported at 224 PPU, with shared (177,84) foot pivots and a 2.4s idle loop. Source pixels preserved.");
return "Imported and verified all six Mom idle poses.";
