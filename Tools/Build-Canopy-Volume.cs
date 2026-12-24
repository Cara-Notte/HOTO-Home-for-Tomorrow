System.IO.Directory.CreateDirectory("Verification/CanopyVolume");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/CanopyVolume/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/CanopyVolume/build-results.txt", true);
return "Built volumetric foliage lighting, overlap shadows and leaf detail while preserving tree outlines and solid trunks.";
