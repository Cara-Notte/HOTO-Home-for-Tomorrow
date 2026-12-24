// Run in Edit mode after character playback verification.
UnityEditor.EditorApplication.delayCall += () => {
    try {
        Hoto.HotoVerification.RunOrThrow();
        HotoBuilder.BuildWindows();
        System.IO.File.WriteAllText("Verification/NewCharacterSheets/build.txt", "PASS: Windows build completed with the two new animation sheets and image-3 presentation artwork.");
    } catch (System.Exception error) {
        System.IO.File.WriteAllText("Verification/NewCharacterSheets/build.txt", "FAIL: " + error);
        UnityEngine.Debug.LogException(error);
    }
};
return "Scheduled verified Windows build; see Verification/NewCharacterSheets/build.txt";
