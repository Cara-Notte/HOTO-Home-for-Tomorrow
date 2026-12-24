System.IO.Directory.CreateDirectory("Verification/BlanketFront");
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/BlanketFront/build-results.txt", true);
return "Built two-pixel blanket shift and foreground layering.";
