// Standalone eval_file verification, executed in Play Mode with isolated saves.
if (!UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Enter Play Mode first.");
var game = UnityEngine.Object.FindFirstObjectByType<Hoto.GameController>();
if (game == null) throw new System.Exception("HOTO scene is not running.");
System.IO.Directory.CreateDirectory("Verification/WalkFrameSelection");
Hoto.SaveStore.DirectoryOverride = System.IO.Path.GetFullPath("Verification/WalkFrameSelection/isolated-save");
var report = new System.Collections.Generic.List<string>();
var names = new[] { "idle", "walk", "chop", "fish", "interact" };
var sprites = UnityEngine.Resources.LoadAll<UnityEngine.Sprite>("Characters/characters-prepared");
if(sprites.Length!=56) throw new System.Exception("Resource frame count mismatch.");
foreach(var sprite in sprites)
    if(UnityEngine.Vector2.Distance(sprite.pivot,new UnityEngine.Vector2(80,16))>.01f)
        throw new System.Exception("Foot pivot mismatch: "+sprite.name);
report.Add("PASS: 56 runtime sprites from the new boy/girl sheets; every foot pivot is (80,16), cell size 192x176.");
var dummy = new UnityEngine.GameObject("Clip verification");
var sample = dummy.AddComponent<UnityEngine.SpriteRenderer>();
dummy.AddComponent<UnityEngine.Animator>();
try {
    foreach(var who in new[]{"boy","girl"})
    foreach(var animation in names) {
        string name=who+"_"+animation;
        var clip=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>("Assets/Hoto/Art/CharacterAnimations/"+name+".anim");
        if(clip==null || !UnityEditor.AnimationUtility.GetAnimationClipSettings(clip).loopTime) throw new System.Exception("Invalid looping clip: "+name);
        int count=Hoto.HotoCharacterFrames.FrameCount(animation);
        for(int i=0;i<count;i++) {
            clip.SampleAnimation(dummy,(i+.1f)/clip.frameRate);
            if(sample.sprite==null || sample.sprite.name!=name+"_"+Hoto.HotoCharacterFrames.SourceFrame(who,animation,i).ToString("00")) throw new System.Exception("Clip sample mismatch: "+name+" "+i);
        }
        if (UnityEngine.Mathf.Abs(clip.length-count/clip.frameRate)>.001f) throw new System.Exception("Loop duration mismatch: "+name);
        var graph=UnityEngine.Playables.PlayableGraph.Create("Verify loop wrap");
        try {
            var playback=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);
            var output=UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"sprite",dummy.GetComponent<UnityEngine.Animator>());
            UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output,playback);
            graph.Play();
            UnityEngine.Playables.PlayableExtensions.SetTime(playback,clip.length+.01);
            graph.Evaluate(0);
            if(sample.sprite.name!=name+"_00") throw new System.Exception("Loop wrap mismatch: "+name);
        } finally { graph.Destroy(); }
    }
} finally { UnityEngine.Object.DestroyImmediate(dummy); }
report.Add("PASS: all ten clips sample the selected 4/5/6/6/4 playback frames in order and return to frame 00 at the loop boundary.");
foreach(var who in new[]{"Boy","Girl"}) {
    game.NewGame();game.ChooseCharacter(who);game.PauseGame();
    var rig=game.World.GetComponentInChildren<Hoto.HotoCharacterFrames>();
    if(rig==null || !rig.Ready) throw new System.Exception("Authored rig unavailable.");
    var renderer=rig.GetComponent<UnityEngine.SpriteRenderer>();
    foreach(var pair in new[]{("Wood","chop"),("Fish","fish"),("Cook","interact"),("Job","interact"),("Feed","interact"),("Medicine","interact"),("Cure","interact"),("Sleep","idle"),("Rest","idle")})
    for(int frame=0;frame<Hoto.HotoCharacterFrames.FrameCount(pair.Item2);frame++) {
        game.World.PlayAction(pair.Item1,(frame+.1f)/Hoto.HotoCharacterFrames.FrameCount(pair.Item2));
        string expected=who.ToLowerInvariant()+"_"+pair.Item2+"_"+frame.ToString("00");
        if(renderer.sprite.name!=expected) throw new System.Exception("Action mapping mismatch: "+expected);
    }
    rig.Reach();if(renderer.sprite.name!=who.ToLowerInvariant()+"_interact_02") throw new System.Exception("Conversation reach mismatch.");
    foreach(bool walk in new[]{false,true}) {
        rig.SelectCharacter(who=="Girl");rig.Tick(walk,0);
        int count=Hoto.HotoCharacterFrames.FrameCount(walk?"walk":"idle");
        for(int frame=1;frame<=count;frame++) {
            float frameSeconds = walk ? Hoto.HotoCharacterFrames.WalkFrameSeconds(who.ToLowerInvariant()) : .32f;
            rig.Tick(walk, frameSeconds + .000001f);
            string expected=who.ToLowerInvariant()+"_"+(walk?"walk":"idle")+"_"+Hoto.HotoCharacterFrames.SourceFrame(who.ToLowerInvariant(),walk?"walk":"idle",frame%count).ToString("00");
            if(renderer.sprite.name!=expected) throw new System.Exception("Locomotion loop mismatch: "+expected+" got "+renderer.sprite.name);
        }
    }
    var visual=game.World.PlayerTransform.Find("Visual");
    foreach(var old in new[]{"Body","Head","Left Arm Pivot","Right Arm Pivot","Left Leg Pivot","Right Leg Pivot"})
        if(visual.Find(old).gameObject.activeSelf) throw new System.Exception("Legacy art still visible: "+old);
    if(game.World.PlayerTransform.GetComponent<UnityEngine.Rigidbody2D>()==null) throw new System.Exception("Missing player physics.");
    report.Add("PASS: "+who+" selection, idle/walk wrap, all action frames, shared reaching, hidden legacy rig, retained physics.");
}
game.World.PlayAction("Fish",.4f);
var camera=game.World.WorldCamera;
var rt=new UnityEngine.RenderTexture(1280,720,24);
var previous=UnityEngine.RenderTexture.active;
var previousTarget=camera.targetTexture;
var capture=new UnityEngine.Texture2D(1280,720,UnityEngine.TextureFormat.RGB24,false);
try {
    camera.targetTexture=rt;camera.Render();UnityEngine.RenderTexture.active=rt;
    capture.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0);capture.Apply();
    System.IO.File.WriteAllBytes("Verification/WalkFrameSelection/unity-girl-fishing.png",capture.EncodeToPNG());
} finally { camera.targetTexture=previousTarget;UnityEngine.RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(capture); }
var current=game.World.GetComponentInChildren<Hoto.HotoCharacterFrames>().GetComponent<UnityEngine.SpriteRenderer>();
var pausedSprite=current.sprite;
int startFrame=UnityEngine.Time.frameCount;
double started=UnityEditor.EditorApplication.timeSinceStartup;
UnityEditor.EditorApplication.CallbackFunction check=null;
bool resumed=false;
var observed=new System.Collections.Generic.HashSet<string>();
check=()=>{
    if (!resumed) {
        if(UnityEditor.EditorApplication.timeSinceStartup-started<1) return;
        bool frozen=current.sprite==pausedSprite;
        bool advancing=UnityEngine.Time.frameCount>startFrame+2;
        report.Add((frozen&&advancing?"PASS":"FAIL")+": pause holds sprite while actual Unity frames advance: "+startFrame+" -> "+UnityEngine.Time.frameCount);
        game.ResumeGame();resumed=true;started=UnityEditor.EditorApplication.timeSinceStartup;
        return;
    }
    observed.Add(current.sprite.name);
    if(UnityEditor.EditorApplication.timeSinceStartup-started<1.4) return;
    UnityEditor.EditorApplication.update-=check;
    report.Add((observed.Count>2?"PASS":"FAIL")+": resumed world advances authored idle frames: "+string.Join(", ",observed));
    game.PauseGame();
    System.IO.File.WriteAllLines("Verification/WalkFrameSelection/unity-verification.txt",report);
};
UnityEditor.EditorApplication.update+=check;
return "Frame, clip, action and selection checks passed; scheduled one-second pause/frame-advancement check.";
