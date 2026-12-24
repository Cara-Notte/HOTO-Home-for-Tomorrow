System.IO.Directory.CreateDirectory("Verification/TreeDetail");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/TreeDetail/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/TreeDetail/build-results.txt", true);
return "Built textured oak bark, knots, roots and crowns throughout the world and menu illustrations.";
