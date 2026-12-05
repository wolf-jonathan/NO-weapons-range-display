param([string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option')
$ErrorActionPreference = 'Stop'
if (Get-Process NuclearOption -ErrorAction SilentlyContinue) { throw 'Close Nuclear Option before installing.' }
& "$PSScriptRoot\build.ps1" -GamePath $GamePath
$repo = Split-Path $PSScriptRoot -Parent
$destination = Join-Path $GamePath 'BepInEx\plugins\WeaponRangeHud'
New-Item -ItemType Directory -Force -Path $destination | Out-Null
Copy-Item -LiteralPath "$repo\src\bin\Release\net472\WeaponRangeHud.dll" -Destination $destination -Force
Write-Host "Installed: $destination\WeaponRangeHud.dll"
