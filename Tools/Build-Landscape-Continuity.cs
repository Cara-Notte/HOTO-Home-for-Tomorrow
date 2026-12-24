System.IO.Directory.CreateDirectory("Verification/LandscapeContinuity");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/LandscapeContinuity/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/LandscapeContinuity/build-results.txt", true);
return "Built rounded trees with current foliage, a visible home ridge and a continuous wooded coast.";
