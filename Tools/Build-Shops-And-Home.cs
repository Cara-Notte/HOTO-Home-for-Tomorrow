System.IO.Directory.CreateDirectory("Verification/ShopsAndHome");
try {
    Hoto.HotoVerification.RunOrThrow();
    System.IO.File.Copy("Verification/core-results.txt", "Verification/ShopsAndHome/core-results.txt", true);
    HotoBuilder.BuildWindows();
    System.IO.File.Copy("Verification/build-results.txt", "Verification/ShopsAndHome/build-results.txt", true);
    System.IO.File.WriteAllText("Verification/ShopsAndHome/build.txt", "PASS: Windows build completed with shop hours, clinic medicine and resized/repositioned beds.");
} catch (System.Exception error) {
    System.IO.File.WriteAllText("Verification/ShopsAndHome/build.txt", "FAIL: " + error);
    UnityEngine.Debug.LogException(error);
    throw;
}
return "Windows build complete; see Verification/ShopsAndHome/build.txt";
