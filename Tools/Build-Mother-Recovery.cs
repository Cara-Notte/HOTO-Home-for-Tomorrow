System.IO.Directory.CreateDirectory("Verification/MotherRecovery");
try {
    Hoto.HotoVerification.RunOrThrow();
    System.IO.File.Copy("Verification/core-results.txt", "Verification/MotherRecovery/core-results.txt", true);
    HotoBuilder.BuildWindows();
    System.IO.File.Copy("Verification/build-results.txt", "Verification/MotherRecovery/build-results.txt", true);
    System.IO.File.WriteAllText("Verification/MotherRecovery/build.txt", "PASS: Windows build with healthy animated Mom, independent care, neck-connected blanket and physical shop notices.");
} catch (System.Exception error) {
    System.IO.File.WriteAllText("Verification/MotherRecovery/build.txt", "FAIL: " + error);
    throw;
}
return "Mother recovery Windows build completed.";
