$O='%USERPROFILE%\AppData\Local\Temp\claude\s\143428386552\scratchpad'
$s='%USERPROFILE%\AppData\Local\Temp\claude\s\004493973891\scratchpad'
$a='%USERPROFILE%\AppData\Local\Temp\claude\s\143428386552\scratchpad\botproj2'
Copy-Item "$O\ApkLocal.cs" "$a\Assets\Editor\ApkLocal.cs" -Force
$env:TFC_SDK="$O\sdk"; $env:TFC_NDK="$O\ndk\android-ndk-r27c"; $env:TFC_JDK=(Get-ChildItem "$O\jdk")[0].FullName
$env:GRADLE_OPTS='-Xmx1024m -Dorg.gradle.workers.max=1'
(Get-Process -Id $PID).ProcessorAffinity=0x0F; (Get-Process -Id $PID).PriorityClass='BelowNormal'
$p=Start-Process 'C:\Program Files\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe' -PassThru -ArgumentList "-batchmode -nographics -job-worker-count 3 -quit --burst-disable-compilation -projectPath `"$a`" -buildTarget Android -tfcVersion 0.4.1 -executeMethod ApkLocal.Build -logFile `"$s\C-apk.log`""
$min=99; $t=Get-Date
while(-not $p.HasExited){ Start-Sleep 3
  $f=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB; if($f -lt $min){$min=$f}
  if($f -lt 1.2 -or ((Get-Date)-$t).TotalMinutes -gt 75){ "zastavuju svuj build, volno $f GB"; taskkill /T /F /PID $p.Id | Out-Null; break } }
"exit $($p.ExitCode) min volno {0:n1} GB, {1:n1} min" -f $min,((Get-Date)-$t).TotalMinutes
Select-String "$s\C-apk.log" -Pattern '^\[Build\]|error CS|What went wrong|blocked this file|\[Apk\]' -Context 0,2 | Select-Object -First 8 | ForEach-Object { $_.ToString() }
Get-ChildItem "$a\Builds\Android" -ErrorAction SilentlyContinue | Select-Object Name,Length
"DONE"

