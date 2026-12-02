<#
Smoke test for Builds/Steam/Windows: launches the build in a small window with its own log file (so the normal
Player.log is left alone), waits, checks it is still running, closes it and scans the log for exceptions.

  powershell -ExecutionPolicy Bypass -File Tools/Steam/smoke.ps1

Prints "SMOKE OK" (exit 0) or "SMOKE FAILED" (exit 1), then any exception / error lines from the log.
#>
param([int]$Seconds = 25)

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$exe = Join-Path $repo 'Builds\Steam\Windows\Hecatomb.exe'
$log = Join-Path $repo 'Builds\Steam\smoke.log'
if (-not (Test-Path $exe)) { Write-Output "SMOKE FAILED"; Write-Output "No build at $exe"; exit 1 }
if (Test-Path $log) { Remove-Item $log }

$proc = Start-Process -FilePath $exe -PassThru -ArgumentList @(
    '-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '540', '-logFile', "`"$log`"")
Start-Sleep -Seconds $Seconds
$alive = -not $proc.HasExited
if ($alive) {
    $null = $proc.CloseMainWindow()
    if (-not $proc.WaitForExit(15000)) { $proc.Kill() }
}

$lines = if (Test-Path $log) { Get-Content $log } else { @() }
$exceptions = $lines | Where-Object { $_ -match 'Exception' }
$errors = $lines | Where-Object { $_ -match '(?i)\berror\b' -and $_ -notmatch 'Exception' }

$failed = (-not $alive) -or ($lines.Count -eq 0) -or ($exceptions.Count -gt 0)
Write-Output $(if ($failed) { "SMOKE FAILED" } else { "SMOKE OK" })
if (-not $alive) { Write-Output "The game exited on its own within $Seconds s (crash or quit)." }
if ($lines.Count -eq 0) { Write-Output "No log was written." }
Write-Output ("Log: $log (" + $lines.Count + " lines)")
if ($exceptions) { Write-Output "Exceptions:"; $exceptions | Select-Object -First 20 | ForEach-Object { "  $_" } }
if ($errors) { Write-Output "Lines mentioning 'error' (check, may be harmless):"; $errors | Select-Object -First 20 | ForEach-Object { "  $_" } }
exit $(if ($failed) { 1 } else { 0 })
