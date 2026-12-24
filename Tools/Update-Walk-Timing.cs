// Change only the boy/girl walk clips; preserve sprite imports and frame references.
foreach (var who in new[] { "boy", "girl" }) {
    var path = "Assets/Hoto/Art/CharacterAnimations/" + who + "_walk.anim";
    var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(path);
    if (clip == null) throw new System.Exception("Missing clip: " + path);
    var bindings = UnityEditor.AnimationUtility.GetObjectReferenceCurveBindings(clip);
    if (bindings.Length != 1) throw new System.Exception("Unexpected sprite bindings: " + path);
    var sprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/Hoto/Art/Resources/Characters/characters-prepared.png").OfType<UnityEngine.Sprite>().ToDictionary(s => s.name);
    int count = Hoto.HotoCharacterFrames.FrameCount("walk");
    var keys = new UnityEditor.ObjectReferenceKeyframe[count];
    float frameSeconds = Hoto.HotoCharacterFrames.WalkFrameSeconds(who);
    clip.frameRate = 1f / frameSeconds;
    for (int i = 0; i < count; i++) {
        var name = who + "_walk_" + Hoto.HotoCharacterFrames.SourceFrame(who, "walk", i).ToString("00");
        if (!sprites.ContainsKey(name)) throw new System.Exception("Missing walk frame: " + name);
        keys[i] = new UnityEditor.ObjectReferenceKeyframe { time = i * frameSeconds, value = sprites[name] };
    }
    UnityEditor.AnimationUtility.SetObjectReferenceCurve(clip, bindings[0], keys);
    var settings = UnityEditor.AnimationUtility.GetAnimationClipSettings(clip);
    settings.loopTime = true; settings.startTime = 0; settings.stopTime = count * frameSeconds;
    UnityEditor.AnimationUtility.SetAnimationClipSettings(clip, settings);
    UnityEditor.EditorUtility.SetDirty(clip);
}
UnityEditor.AssetDatabase.SaveAssets();
return "Boy running uses source frames 1,2,4,7,8; girl uses 1,3,4,7,8. Both hold each pose for 160 ms.";
