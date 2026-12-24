System.IO.Directory.CreateDirectory("Verification/ClinicSymmetry");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/ClinicSymmetry/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/ClinicSymmetry/build-results.txt", true);
return "Built frontal clinic symmetry, continuous corner trim, text-only plaque and masonry base.";
