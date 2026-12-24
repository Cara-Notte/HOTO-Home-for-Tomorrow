System.IO.Directory.CreateDirectory("Verification/WorkshopDetail");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/WorkshopDetail/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/WorkshopDetail/build-results.txt", true);
return "Built detailed workshop materials, tool racks, lumber supports and signs.";
