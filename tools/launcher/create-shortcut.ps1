# Vytvori na plose zastupce "The Forgotten Cellar" na sestavenou hru (Builds/Windows).
# Hru nejdriv sestav v Unity: menu TFC/Build/Windows playtest (Development). Zastupce staci vytvorit jednou, dalsi buildy pouzije sam.
# Spusteni z korene repa:  powershell -ExecutionPolicy Bypass -File tools/launcher/create-shortcut.ps1
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$exe = Join-Path $root "Builds\Windows\TheForgottenCellar.exe"
if (-not (Test-Path $exe)) { throw "Hra jeste neni sestavena: $exe" }

$path = Join-Path ([Environment]::GetFolderPath("Desktop")) "The Forgotten Cellar.lnk"
$link = (New-Object -ComObject WScript.Shell).CreateShortcut($path)
$link.TargetPath = $exe
$link.Arguments = ""
$link.WorkingDirectory = Split-Path $exe
$link.IconLocation = (Join-Path $PSScriptRoot "forgotten-cellar.ico") + ",0"
$link.Description = "The Forgotten Cellar"
$link.Save()
Write-Output $path
