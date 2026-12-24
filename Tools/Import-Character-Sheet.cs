// Standalone eval_file statement block; run only against a connected Unity Editor.
var directory = "Assets/Hoto/Art/Resources/Characters";
System.IO.Directory.CreateDirectory(directory);
var path = directory + "/characters-prepared.png";
System.IO.File.Copy("Deliverables/PreparedCharacters/characters-prepared.png", path, true);
UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceSynchronousImport);
var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
importer.textureType = UnityEditor.TextureImporterType.Sprite;
importer.spriteImportMode = UnityEditor.SpriteImportMode.Multiple;
importer.filterMode = UnityEngine.FilterMode.Point;
importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
importer.mipmapEnabled = false;
importer.alphaIsTransparency = true;
importer.npotScale = UnityEditor.TextureImporterNPOTScale.None;
importer.maxTextureSize = 2048;
importer.spritePixelsPerUnit = 80;
importer.SaveAndReimport();
var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
factory.Init();
var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
if (provider == null) throw new System.Exception("Sprite provider unavailable; aborted.");
provider.InitSpriteEditorDataProvider();
var edit = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteFrameEditCapability>();
if (edit == null) throw new System.Exception("Sprite edit capability unavailable; aborted.");
var capabilities = edit.GetEditCapability();
foreach (var required in new[] {
    UnityEditor.U2D.Sprites.EEditCapability.EditSpriteName,
    UnityEditor.U2D.Sprites.EEditCapability.EditSpriteRect,
    UnityEditor.U2D.Sprites.EEditCapability.EditPivot,
    UnityEditor.U2D.Sprites.EEditCapability.CreateAndDeleteSprite })
    if (!capabilities.HasCapability(required)) throw new System.Exception("Unsupported capability: " + required);
var oldRects = provider.GetSpriteRects().ToDictionary(s => s.name);
var rects = new System.Collections.Generic.List<UnityEditor.SpriteRect>();
var names = new[] { "idle", "walk", "chop", "fish", "interact" };
var counts = new[] { 4, 8, 6, 6, 4 };
for (int row=0; row<10; row++)
for (int frame=0; frame<counts[row%5]; frame++) {
    string name = (row<5 ? "boy_" : "girl_") + names[row%5] + "_" + frame.ToString("00");
    rects.Add(new UnityEditor.SpriteRect {
        name = name,
        spriteID = oldRects.ContainsKey(name) ? oldRects[name].spriteID : UnityEngine.GUID.Generate(),
        rect = new UnityEngine.Rect(frame*192, (9-row)*176, 192, 176),
        alignment = UnityEngine.SpriteAlignment.Custom,
        pivot = new UnityEngine.Vector2(80f/192f, 16f/176f)
    });
}
provider.SetSpriteRects(rects.ToArray());
var ids = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>();
if (ids == null) throw new System.Exception("Name/file-ID provider unavailable; aborted.");
ids.SetNameFileIdPairs(rects.Select(s => new UnityEditor.SpriteNameFileIdPair(s.name,s.spriteID)));
provider.Apply();
importer.SaveAndReimport();
var sprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path).OfType<UnityEngine.Sprite>().ToDictionary(s => s.name);
if (sprites.Count!=56) throw new System.Exception("Expected 56 imported sprites, found " + sprites.Count);
System.IO.Directory.CreateDirectory("Assets/Hoto/Art/CharacterAnimations");
var binding = UnityEditor.EditorCurveBinding.PPtrCurve("", typeof(UnityEngine.SpriteRenderer), "m_Sprite");
for (int row=0; row<10; row++) {
    string name=(row<5 ? "boy_" : "girl_")+names[row%5];
    string clipPath="Assets/Hoto/Art/CharacterAnimations/"+name+".anim";
    var clip=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(clipPath);
    if(clip==null) {clip=new UnityEngine.AnimationClip();UnityEditor.AssetDatabase.CreateAsset(clip,clipPath);}
    string who=row<5 ? "boy" : "girl";
    clip.frameRate = row%5==0 ? 3.125f : row%5==1 ? 1f/Hoto.HotoCharacterFrames.WalkFrameSeconds(who) : 9.090909f;
    int count=Hoto.HotoCharacterFrames.FrameCount(names[row%5]);
    var keys=new UnityEditor.ObjectReferenceKeyframe[count];
    for(int i=0;i<count;i++) keys[i]=new UnityEditor.ObjectReferenceKeyframe {time=i/clip.frameRate,value=sprites[name+"_"+Hoto.HotoCharacterFrames.SourceFrame(who,names[row%5],i).ToString("00")]};
    UnityEditor.AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);
    var settings=UnityEditor.AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;settings.startTime=0;settings.stopTime=count/clip.frameRate;
    UnityEditor.AnimationUtility.SetAnimationClipSettings(clip,settings);
    UnityEditor.EditorUtility.SetDirty(clip);
}
UnityEditor.AssetDatabase.SaveAssets();
foreach (var sprite in sprites.Values) {
    if(UnityEngine.Vector2.Distance(sprite.pivot,new UnityEngine.Vector2(80,16))>.01f)
        throw new System.Exception("Pivot mismatch: "+sprite.name);
}
return "Imported 56 supplied sprites with verified (80,16) pixel pivots; updated all 10 clips using the selected running sequences.";

