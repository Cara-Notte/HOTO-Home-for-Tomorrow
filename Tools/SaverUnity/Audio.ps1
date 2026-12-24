param([string] $Encoder = "$PSScriptRoot/../../output/playwright/node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe")
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force "$PSScriptRoot/music" | Out-Null
foreach ($track in 'Diary','Shore','Woodland','Garden','Market','Cottage','Bank') {
  $source = "$PSScriptRoot/../../Assets/Hoto/Resources/HotoMusic/$track.wav"
  & $Encoder -loglevel error -y -i $source -ar 24000 -ac 1 -c:a libopus -b:a 36k "$PSScriptRoot/music/$track.ogg"
  if ($LASTEXITCODE -ne 0) { throw $track }
  & $Encoder -loglevel error -y -i $source -ar 24000 -ac 1 -c:a aac -b:a 48k -movflags +faststart "$PSScriptRoot/music/$track.m4a"
  if ($LASTEXITCODE -ne 0) { throw $track }
}
