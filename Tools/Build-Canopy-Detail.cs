System.IO.Directory.CreateDirectory("Verification/CanopyDetail");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/CanopyDetail/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/CanopyDetail/build-results.txt", true);
return "Built irregular leafy oak crowns and solid textured trunks throughout the world and menu illustrations.";
