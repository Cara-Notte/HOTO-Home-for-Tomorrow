System.IO.Directory.CreateDirectory("Verification/MarketDetail");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/MarketDetail/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/MarketDetail/build-results.txt", true);
return "Built market material, merchandise support and sign refinements.";
