param([int] $Runs = 3, [string] $Performance = '0xFFF', [string] $Efficiency = '0xF000')
# Repeats the cold-start test on each kind of processor core. On a hybrid Intel PC, Windows
# otherwise chooses between them, and results jump by about 0.7 s. The defaults fit a Core
# i7-12650H, with 12 performance threads and 4 efficiency cores. The preview must be running.
$node = (Get-Command node).Source
foreach ($kind in @(@('performance', $Performance), @('efficiency', $Efficiency))) {
  $env:HOTO_CORES = $kind[0]
  $log = Join-Path $env:TEMP "hoto-measure-$($kind[0]).txt"
  $run = Start-Process $node -ArgumentList "`"$PSScriptRoot\measure.cjs`"", $Runs -PassThru -WindowStyle Hidden -RedirectStandardOutput $log -RedirectStandardError "$log.err"
  # Chrome inherits this from the script that starts it.
  $run.ProcessorAffinity = [IntPtr][Convert]::ToInt64($kind[1], 16)
  $null = $run.Handle
  $run.WaitForExit()
  Get-Content $log, "$log.err"
  if ($run.ExitCode) { throw "Measurement on $($kind[0]) cores failed" }
}
$env:HOTO_CORES = $null
