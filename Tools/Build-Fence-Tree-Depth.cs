System.IO.Directory.CreateDirectory("Verification/FenceTreeDepth");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/FenceTreeDepth/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/FenceTreeDepth/build-results.txt", true);
return "Built garden trees in front of the fence rails while preserving cottage and bench depth.";
