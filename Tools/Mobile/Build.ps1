param([switch] $NoMirror)
# Builds the Android app in Builds/MobileWorkspace. The Windows project is only read.
# -NoMirror builds the copy as it is, for trying a change there first.
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path "$PSScriptRoot/../..").Path
$work = "$project\Builds\MobileWorkspace"
$lock = "$work\Temp\UnityLockfile"
if (Test-Path -LiteralPath $lock) {
  # A failed build leaves this file behind. Unity keeps it open only while it runs.
  try { [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None').Close() } catch { throw 'Another mobile build is running.' }
  Remove-Item -LiteralPath $lock -Force
}
if (!$NoMirror) {
  foreach ($folder in 'Assets', 'ProjectSettings', 'Packages') {
    robocopy "$project\$folder" "$work\$folder" /MIR /MT:8 /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Cannot mirror $folder" }
  }
  # Unity's mobile preset draws at 80% resolution, which would blur the pixel art.
  $path = "$work\Assets\Settings\Mobile_RPAsset.asset"
  $text = [IO.File]::ReadAllText($path)
  if ($text -notmatch 'm_RenderScale: [\d.]+') { throw 'Check the mobile render scale setting' }
  [IO.File]::WriteAllText($path, ($text -replace 'm_RenderScale: [\d.]+', 'm_RenderScale: 1'))
}
New-Item -ItemType Directory -Force "$work\Assets\Hoto\MobileIcons", "$work\Verification" | Out-Null
Copy-Item "$PSScriptRoot\icon-*.png" "$work\Assets\Hoto\MobileIcons" -Force
# Touch wording. Other platforms never load this table.
Copy-Item "$PSScriptRoot\Touch.txt" "$work\Assets\Hoto\Resources\Languages" -Force
[IO.File]::WriteAllText("$work\mobile-workspace.txt", "Separate copy for the Android build. Edit the project two folders up.`n")
Remove-Item -Force -ErrorAction SilentlyContinue "$work\Verification\android-build.txt", "$work\Builds\Android\HOTO.apk"
unity build $work --target Android --execute-method HotoMobileBuild.Build --log-file "$work\Verification\android.log" --no-tail
if ($LASTEXITCODE -ne 0) { throw "Android build failed. See $work\Verification\android.log" }
Get-Content "$work\Verification\android-build.txt"
