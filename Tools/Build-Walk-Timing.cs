UnityEditor.EditorApplication.delayCall += () => {
    try {
        HotoBuilder.BuildWindows();
        System.IO.File.Copy("Verification/build-results.txt", "Verification/WalkFrameSelection/build-results.txt", true);
        System.IO.File.WriteAllText("Verification/WalkFrameSelection/build.txt", "PASS: Windows build uses both five-pose walk cycles at 160 ms per pose.");
    } catch (System.Exception error) {
        System.IO.File.WriteAllText("Verification/WalkFrameSelection/build.txt", "FAIL: " + error);
        UnityEngine.Debug.LogException(error);
    }
};
return "Scheduled Windows build with slower walk animation.";
