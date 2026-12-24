System.IO.Directory.CreateDirectory("Verification/BlanketFrontFurtherLeft");
HotoBuilder.BuildWindows();
System.IO.File.Copy("Verification/build-results.txt", "Verification/BlanketFrontFurtherLeft/build-results.txt", true);
return "Built another two-pixel blanket shift, retaining foreground layering.";
