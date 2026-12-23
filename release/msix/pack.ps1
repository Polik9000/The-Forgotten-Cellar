<#
  Zabalí Windows build do MSIX pro Microsoft Store. Nepodepisuje se, to udělá Store sám.
  Příklad: ./release/msix/pack.ps1 -Version 1.0.0 -IdentityName 12345Neco.Hra -Publisher 'CN=...' -PublisherName 'Jmeno'
#>
param(
  [Parameter(Mandatory)][ValidatePattern('^[1-9]\d*\.\d+\.\d+$')][string]$Version,
  [Parameter(Mandatory)][string]$IdentityName,
  [Parameter(Mandatory)][string]$Publisher,
  [Parameter(Mandatory)][string]$PublisherName,
  [string]$DisplayName = 'The Forgotten Cellar 2',
  [string]$Build = 'Builds/Windows',
  [string]$OutDir = 'Builds/Msix',
  # cesta k makeappx.exe; prázdná = nejnovější z Windows SDK
  [string]$MakeAppx = ''
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path "$Build/TheForgottenCellar2.exe")) { throw "V $Build není hra, nejdřív ji sestav." }
if (-not $MakeAppx) {
  $MakeAppx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1 -ExpandProperty FullName
}
if (-not $MakeAppx) { throw 'Chybí makeappx.exe (je součástí Windows SDK).' }

$stage = Join-Path $OutDir 'obsah'
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null
Get-ChildItem $Build | Where-Object { $_.Name -notmatch 'DoNotShip|DontShip|DirectML\.Debug|UnityCrashHandler' } | Copy-Item -Destination $stage -Recurse
Copy-Item (Join-Path $PSScriptRoot 'Images') $stage -Recurse

$xml = Get-Content (Join-Path $PSScriptRoot 'AppxManifest.xml') -Raw -Encoding UTF8
$values = @{ IDENTITY_NAME = $IdentityName; PUBLISHER = $Publisher; PUBLISHER_NAME = $PublisherName; DISPLAY_NAME = $DisplayName; VERSION = $Version }
foreach ($k in $values.Keys) { $xml = $xml.Replace("{$k}", [Security.SecurityElement]::Escape($values[$k])) }
[IO.File]::WriteAllText((Join-Path (Resolve-Path $stage) 'AppxManifest.xml'), $xml)

$msix = Join-Path $OutDir "TheForgottenCellar2_${Version}.0_x64.msix"
& $MakeAppx pack /o /h SHA256 /d $stage /p $msix
if ($LASTEXITCODE -ne 0) { throw "makeappx skončil s chybou $LASTEXITCODE" }
Remove-Item $stage -Recurse -Force
Write-Output "Hotovo: $msix"
