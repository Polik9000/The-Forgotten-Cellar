# Spustí Unity s hlídačem: vždycky skončí (hotovo, limit, nebo zaseknutí) a vypíše krátký výsledek.
# Ukončuje jen proces, který sám spustil, a jeho potomky.
param(
  [Parameter(Mandatory=$true)][string]$Name,
  [string]$Project = '%USERPROFILE%\Documents\GitHub\The-Forgotten-Cellar',
  [string]$Platform = '',          # EditMode | PlayMode | '' (metoda)
  [string]$Filter = '',
  [string]$Method = '',
  [int]$MaxMinutes = 30,
  [int]$StallMinutes = 6,
  [switch]$NoGraphics
)
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe'
$out = Join-Path $PSScriptRoot 'runs'
New-Item -ItemType Directory -Force $out | Out-Null
$log = Join-Path $out "$Name.log"; $xml = Join-Path $out "$Name.xml"
foreach ($f in $log, $xml) { if (Test-Path $f) { Remove-Item $f -Force } }
for($w=0;$w -lt 12;$w++){ $running = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'"; if(-not $running){break}; Start-Sleep 5 }
if ($running) { Write-Output "RESULT busy: Unity uz bezi (pid $($running.ProcessId -join ','))"; exit 3 }
$a = @('-batchmode','--burst-disable-compilation','-projectPath',"`"$Project`"",'-logFile',"`"$log`"")
if ($NoGraphics) { $a += '-nographics' }
if ($Platform) { $a += @('-runTests','-testPlatform',$Platform,'-testResults',"`"$xml`""); if ($Filter) { $a += @('-testFilter',"`"$Filter`"") } }
else { $a += @('-quit','-executeMethod',$Method) }
$p = Start-Process $unity -ArgumentList $a -PassThru
$null = $p.Handle
$start = Get-Date; $lastSize = -1; $lastCpu = -1; $lastMove = Get-Date; $why = 'done'
while (-not $p.HasExited) {
  Start-Sleep -Seconds 5
  $size = if (Test-Path $log) { (Get-Item $log).Length } else { 0 }
  $p.Refresh()
  $cpu = 0; try { $cpu = [math]::Floor($p.TotalProcessorTime.TotalSeconds / 20) } catch {}
  if ($size -ne $lastSize -or $cpu -ne $lastCpu) { $lastSize = $size; $lastCpu = $cpu; $lastMove = Get-Date }
  # vysledky uz jsou zapsane, ale Unity se nezavrelo
  if ($Platform -and (Test-Path $xml) -and ((Get-Date) - (Get-Item $xml).LastWriteTime).TotalSeconds -gt 60) { $why = 'closed-after-results'; break }
  if (((Get-Date) - $lastMove).TotalMinutes -gt $StallMinutes) { $why = 'STALLED'; break }
  if (((Get-Date) - $start).TotalMinutes -gt $MaxMinutes) { $why = 'TIMEOUT'; break }
}
if (-not $p.HasExited) { taskkill /PID $p.Id /T /F | Out-Null; Start-Sleep 3 }
$min = [math]::Round(((Get-Date) - $start).TotalMinutes, 1)
$code = try { $p.ExitCode } catch { '?' }
Write-Output "RESULT $why exit=$code minutes=$min log=$log"
$errs = Select-String -Path $log -Pattern 'error CS\d+' -ErrorAction SilentlyContinue | ForEach-Object { $_.Line } | Sort-Object -Unique
if ($errs) { Write-Output "COMPILE ERRORS:"; $errs | Select-Object -First 25 }
if (Test-Path $xml) {
  [xml]$r = Get-Content $xml -Raw -Encoding UTF8
  $t = $r.'test-run'
  Write-Output "TESTS total=$($t.total) passed=$($t.passed) failed=$($t.failed) skipped=$($t.skipped)"
  $r.SelectNodes("//test-case[@result='Failed']") | Select-Object -First 30 | ForEach-Object {
    $m = ($_.failure.message.InnerText -replace '\s+',' '); if ($m.Length -gt 400) { $m = $m.Substring(0,400) }
    Write-Output "FAIL $($_.fullname): $m" }
} elseif ($Platform) { Write-Output 'TESTS none: vysledky nevznikly'; Get-Content $log -Tail 15 }
