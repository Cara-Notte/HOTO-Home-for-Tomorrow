# Mirrors the project into Builds/WebWorkspace. Exports change packages, move assets and swap
# the font there. The desktop project is only read.
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path "$PSScriptRoot/../..").Path
$work = Join-Path $project 'Builds\WebWorkspace'
$lock = "$work\Temp\UnityLockfile"
if (Test-Path -LiteralPath $lock) {
  # A failed export leaves this file behind. Unity keeps it open only while it runs.
  try { [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None').Close() } catch { throw 'Another web export is running.' }
  Remove-Item -LiteralPath $lock -Force
}
foreach ($folder in 'Assets', 'ProjectSettings', 'Tools\SaverUnity\web-fonts', 'Builds\MobileImages') {
  robocopy "$project\$folder" "$work\$folder" /MIR /MT:8 /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
  if ($LASTEXITCODE -ge 8) { throw "Cannot mirror $folder" }
}
if (!(Test-Path -LiteralPath "$work\Library")) {
  # Optional head start. Unity rebuilds anything missing.
  robocopy "$project\Library" "$work\Library" /E /MT:16 /R:1 /W:1 /NFL /NDL /NJH /NJS /NP /XD Bee BurstCache PlayerDataCache Search StateCache TempArtifacts /XF *-lock ilpp.pid | Out-Null
}
# HOTO draws unlit sprites, text and two light effects. The Universal Render Pipeline adds a
# large 3D framework to the download and to every startup, so the browser player draws with
# Unity's built-in renderer. The two light shaders have versions that do not include URP code.
Copy-Item "$project\Tools\SaverUnity\web-shaders\*.shader" "$work\Assets\Hoto\Resources" -Force
Remove-Item -Recurse -Force "$work\Assets\Settings", "$work\Assets\Settings.meta"
foreach ($file in 'GraphicsSettings', 'QualitySettings') {
  $path = "$work\ProjectSettings\$file.asset"
  $text = [IO.File]::ReadAllText($path)
  $text = $text -replace '(?s)(m_CustomRenderPipeline|customRenderPipeline): \{fileID: \d+, guid: [0-9a-f]+,\s*type: 2\}', '$1: {fileID: 0}'
  $text = $text -replace '(?s)m_RenderPipelineGlobalSettingsMap:\s*\r?\n    UnityEngine[^\r\n]*', 'm_RenderPipelineGlobalSettingsMap: {}'
  if ($text -match 'type: 2\}' -and $text -match 'RenderPipeline: \{fileID: 11400000') { throw "Check the render pipeline setting in $file" }
  [IO.File]::WriteAllText($path, $text)
}
# HOTO moves with 2D physics. Selecting no SDK for 3D physics (Project Settings > Physics >
# GameObject SDK > None, id 0xDECAFBAD) lets Unity strip the whole PhysX library.
$path = "$work\ProjectSettings\DynamicsManager.asset"
$text = [IO.File]::ReadAllText($path).TrimEnd()
if ($text -match 'm_CurrentBackendId') { throw 'The project now selects a 3D physics SDK. Check it before removing it.' }
[IO.File]::WriteAllText($path, "$text`n  m_CurrentBackendId: 3737844653`n")
# Only packages that the campaign uses. Editor tools, Visual Scripting, Timeline, navigation
# and the test framework otherwise add types and startup hooks to the player.
$keep = 'com.unity.2d.sprite', 'com.unity.inputsystem', 'com.unity.ugui',
  'com.unity.modules.animation', 'com.unity.modules.assetbundle', 'com.unity.modules.audio', 'com.unity.modules.imageconversion',
  'com.unity.modules.imgui', 'com.unity.modules.jsonserialize', 'com.unity.modules.physics', 'com.unity.modules.physics2d',
  'com.unity.modules.screencapture', 'com.unity.modules.ui', 'com.unity.modules.uielements'
$all = (Get-Content -Raw "$project\Packages\manifest.json" | ConvertFrom-Json).dependencies
$some = [ordered]@{}
foreach ($name in $keep) { $some[$name] = $all.$name; if (!$some[$name]) { throw "Missing package $name" } }
New-Item -ItemType Directory -Force "$work\Packages" | Out-Null
$text = @{ dependencies = $some } | ConvertTo-Json -Depth 4
if (!(Test-Path "$work\Packages\manifest.json") -or (Get-Content -Raw "$work\Packages\manifest.json").Trim() -ne $text.Trim()) {
  [IO.File]::WriteAllText("$work\Packages\manifest.json", $text)
  Remove-Item -Force -ErrorAction SilentlyContinue "$work\Packages\packages-lock.json"
}
[IO.File]::WriteAllText("$work\web-workspace.txt", "Disposable export copy. Edit the project two folders up.`n")
$global:LASTEXITCODE = 0
Write-Output $work
