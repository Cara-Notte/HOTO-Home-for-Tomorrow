System.IO.Directory.CreateDirectory("Verification/ClinicDetail");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/ClinicDetail/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/ClinicDetail/build-results.txt", true);
return "Built detailed clinic materials, supported medicine cabinets and mounted signs.";
