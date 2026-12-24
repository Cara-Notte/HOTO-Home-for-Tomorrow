// Observe the normal world Update loop under held Input System movement input.
if (!UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Enter Play mode first.");
var game = UnityEngine.Object.FindFirstObjectByType<Hoto.GameController>();
if (game == null) throw new System.Exception("HOTO scene is not running.");
System.IO.Directory.CreateDirectory("Verification/WalkFrameSelection");
Hoto.SaveStore.DirectoryOverride = System.IO.Path.GetFullPath("Verification/WalkFrameSelection/isolated-save");
var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("WalkPlaybackVerification");
var report = new System.Collections.Generic.List<string>();
var observed = new System.Collections.Generic.List<string>();
var times = new System.Collections.Generic.List<float>();
UnityEngine.SpriteRenderer renderer = null;
int character = 0;
float started = 0;
UnityEditor.EditorApplication.CallbackFunction update = null;
System.Action begin = () => {
    var who = character == 0 ? "Boy" : "Girl";
    game.NewGame(); game.ChooseCharacter(who);
    game.SetLocation("Exterior", -10, -2.4f);
    renderer = game.World.GetComponentInChildren<Hoto.HotoCharacterFrames>().GetComponent<UnityEngine.SpriteRenderer>();
    observed.Clear(); times.Clear(); started = UnityEngine.Time.realtimeSinceStartup;
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.D));
};
System.Action finish = () => {
    UnityEditor.EditorApplication.update -= update;
    UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
    game.PauseGame();
    System.IO.File.WriteAllLines("Verification/WalkFrameSelection/live-playback.txt", report);
};
begin();
update = () => {
    try {
        if (UnityEngine.Time.realtimeSinceStartup - started > 10) throw new System.Exception("Movement animation observation timed out.");
        string prefix = character == 0 ? "boy_walk_" : "girl_walk_";
        string current = renderer.sprite.name;
        if (!current.StartsWith(prefix)) return;
        if (observed.Count > 0 && observed[observed.Count - 1] == current) return;
        var expectedFrames = character == 0 ? new[] { 0, 1, 3, 6, 7 } : new[] { 0, 2, 3, 6, 7 };
        string expected = prefix + expectedFrames[observed.Count % 5].ToString("00");
        if (current != expected) throw new System.Exception("Skipped/reordered frame: expected " + expected + ", got " + current);
        observed.Add(current); times.Add(UnityEngine.Time.unscaledTime);
        if (observed.Count < 16) return; // Warm up one five-pose cycle, then measure two complete cycles.
        float cycle1 = times[10] - times[5], cycle2 = times[15] - times[10];
        float shortest = float.MaxValue, longest = 0;
        for (int i = 6; i < times.Count; i++) {
            float held = times[i] - times[i - 1];
            shortest = UnityEngine.Mathf.Min(shortest, held); longest = UnityEngine.Mathf.Max(longest, held);
        }
        const float hold = .16f;
        float cycle = hold * 5;
        if (UnityEngine.Mathf.Abs(cycle1 - cycle) > .10f || UnityEngine.Mathf.Abs(cycle2 - cycle) > .10f || shortest < hold - .06f || longest > hold + .08f)
            throw new System.Exception("Unexpected timing: cycles " + cycle1 + "/" + cycle2 + ", holds " + shortest + ".." + longest);
        report.Add("PASS: " + (character == 0 ? "Boy uses only source frames 1,2,4,7,8" : "Girl uses only source frames 1,3,4,7,8") + " during held movement; two cycles " + cycle1.ToString("F3") + "s / " + cycle2.ToString("F3") + "s; pose holds " + shortest.ToString("F3") + "–" + longest.ToString("F3") + "s.");
        report.Add("Observed: " + string.Join(", ", observed));
        if (character++ == 0) begin();
        else finish();
    } catch (System.Exception error) {
        report.Add("FAIL: " + error);
        finish();
    }
};
UnityEditor.EditorApplication.update += update;
return "Checking both selected five-pose running sequences in the normal world movement loop.";
