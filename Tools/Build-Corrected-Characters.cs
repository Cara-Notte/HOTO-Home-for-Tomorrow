UnityEditor.EditorApplication.delayCall += () => {
    try {
        HotoBuilder.BuildWindows();
        System.IO.File.WriteAllText("Verification/corrected-characters-build.txt", "PASS: Windows build completed using corrected character atlas.");
    } catch (System.Exception error) {
        System.IO.File.WriteAllText("Verification/corrected-characters-build.txt", "FAIL: " + error);
        UnityEngine.Debug.LogException(error);
    }
};
return "Scheduled Windows build; see Verification/corrected-characters-build.txt";
