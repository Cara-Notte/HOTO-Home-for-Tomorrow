System.IO.Directory.CreateDirectory("Verification/BeachForestDetail");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/BeachForestDetail/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/BeachForestDetail/build-results.txt", true);
return "Built detailed coastal boat, fishing stores and woodland log pile.";
