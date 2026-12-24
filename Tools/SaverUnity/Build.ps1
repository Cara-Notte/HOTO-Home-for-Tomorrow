param([string] $Kit, [switch] $Measure)
# Complete web export. Reads this project, builds in Builds/WebWorkspace, then packages
# Deliverables/SaverUnity/Preview. The first run also imports the workspace, so allow longer.
$ErrorActionPreference = 'Stop'
$oldProcessorCount = $env:DOTNET_PROCESSOR_COUNT
$oldModules = $env:NODE_PATH
$project = (Resolve-Path "$PSScriptRoot/../..").Path
Push-Location $project
try {
  # Avoid excess parallel IL2CPP workers on the development PC.
  $env:DOTNET_PROCESSOR_COUNT = '4'
  if (!$env:NODE_PATH -and (Test-Path 'output/playwright/node_modules')) { $env:NODE_PATH = "$project\output\playwright\node_modules" }
  node Tools/SaverUnity/mobile-art.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Mobile art preparation failed. Check Node and FFmpeg.' }
  $work = & "$PSScriptRoot/workspace.ps1" | Select-Object -Last 1
  New-Item -ItemType Directory -Force "$work/Verification/SaverUnity" | Out-Null
  unity build $work --target WebGL --execute-method HotoSaverBuild.Build --log-file "$work/Verification/SaverUnity/rebuild.log" --no-tail
  if ($LASTEXITCODE -ne 0) { throw "Unity failed. See $work\Verification\SaverUnity\rebuild.log" }
  # Splits the engine by a recorded play session, packs pictures, compresses and assembles.
  node Tools/SaverUnity/package.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Preview packaging failed' }
  node Tools/SaverUnity/verify.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Preview verification failed' }
  if ($Kit) {
    node Tools/SaverUnity/package.mjs (Resolve-Path -LiteralPath $Kit)
    if ($LASTEXITCODE -ne 0) { throw 'Host staging failed' }
  }
  if ($Measure) {
    $server = Start-Process node -ArgumentList 'Deliverables/SaverUnity/serve.cjs' -PassThru -WindowStyle Hidden
    try {
      node Tools/SaverUnity/measure.cjs 3
      if ($LASTEXITCODE -ne 0) { throw 'Cold-start measurement failed' }
    } finally { Stop-Process -Id $server.Id -ErrorAction SilentlyContinue }
  }
} finally {
  $env:DOTNET_PROCESSOR_COUNT = $oldProcessorCount
  $env:NODE_PATH = $oldModules
  Pop-Location
}
