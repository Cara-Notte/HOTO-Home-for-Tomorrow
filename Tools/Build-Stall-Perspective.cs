System.IO.Directory.CreateDirectory("Verification/StallPerspective");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/StallPerspective/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/StallPerspective/build-results.txt", true);
return "Built finished workshop gable, perspective counter and unobstructed market owner.";
