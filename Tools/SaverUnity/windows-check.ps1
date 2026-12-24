# Confirms that the updated source still builds and runs as the original Windows game.
# Builds in the disposable workspace. The project's own Windows builds are not touched.
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path "$PSScriptRoot/../..").Path
$work = "$project\Builds\WebWorkspace"
$lock = "$work\Temp\UnityLockfile"
if (Test-Path -LiteralPath $lock) {
  # A failed export leaves this file behind. Unity keeps it open only while it runs.
  try { [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None').Close() } catch { throw 'Another export is running.' }
  Remove-Item -LiteralPath $lock -Force
}
foreach ($folder in 'Assets', 'ProjectSettings', 'Packages') {
  robocopy "$project\$folder" "$work\$folder" /MIR /MT:8 /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
  if ($LASTEXITCODE -ge 8) { throw "Cannot mirror $folder" }
}
Copy-Item "$project\README.md" $work -Force
Remove-Item -Force -ErrorAction SilentlyContinue "$work\Verification\build-results.txt"
unity build $work --target StandaloneWindows64 --execute-method HotoBuilder.BuildWindows --log-file "$work\Verification\windows.log" --no-tail
if ($LASTEXITCODE -ne 0) { throw "Windows build failed. See $work\Verification\windows.log" }
Get-Content "$work\Verification\build-results.txt"
