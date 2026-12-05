param([string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option')
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$env:DOTNET_CLI_HOME = Join-Path $repo '.dotnet'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
if (!(Test-Path -LiteralPath "$GamePath\BepInEx\core\BepInEx.dll")) { throw 'BepInEx 5 is missing.' }
if (!(Test-Path -LiteralPath "$GamePath\NuclearOption_Data\Managed\Assembly-CSharp.dll")) { throw 'Game assembly is missing.' }
dotnet build "$repo\src\WeaponRangeHud.csproj" -c Release "-p:GamePath=$GamePath" --ignore-failed-sources
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host "Built: $repo\src\bin\Release\net472\WeaponRangeHud.dll"
