System.IO.Directory.CreateDirectory("Verification/NeckAndSideSigns");
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/NeckAndSideSigns/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/NeckAndSideSigns/build-results.txt", true);
return "Built neck overlap and themed side signs.";
