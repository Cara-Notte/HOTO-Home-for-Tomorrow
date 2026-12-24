System.IO.Directory.CreateDirectory("Verification/GardenGrounding");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/GardenGrounding/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/GardenGrounding/build-results.txt", true);
return "Built joined cedar fences, the detailed rest bench and source-aligned timber ground contact.";
