System.IO.Directory.CreateDirectory("Verification/BuildingIdentity");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/BuildingIdentity/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/BuildingIdentity/build-results.txt", true);
return "Built distinct businesses and structural house upgrades.";
