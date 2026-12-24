System.IO.Directory.CreateDirectory("Verification/StorefrontCleanup");
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);
Hoto.HotoVerification.RunOrThrow();
System.IO.File.Copy("Verification/core-results.txt", "Verification/StorefrontCleanup/core-results.txt", true);
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/StorefrontCleanup/build-results.txt", true);
return "Built architectural storefronts, symmetric symbols, grounded clinic props and attached ropes.";
