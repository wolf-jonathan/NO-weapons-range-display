param([string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option')
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
& "$PSScriptRoot\build.ps1" -GamePath $GamePath
& "$PSScriptRoot\verify-hud-hook.ps1" -GamePath $GamePath
dotnet run --project "$repo\tests\LayoutChecks" --configuration Release
if ($LASTEXITCODE -ne 0) { throw 'Layout checks failed.' }
[xml]$project = Get-Content -LiteralPath "$repo\src\WeaponRangeHud.csproj" -Raw
$version = [string]$project.Project.PropertyGroup.Version
$dll = "$repo\src\bin\Release\net472\WeaponRangeHud.dll"
if ([Reflection.AssemblyName]::GetAssemblyName($dll).Version -ne [version]"$version.0") { throw 'Assembly version mismatch.' }
$output = Join-Path $repo "artifacts\$version"
New-Item -ItemType Directory -Force -Path "$output\manual\BepInEx\plugins\WeaponRangeHud" | Out-Null
Copy-Item -LiteralPath $dll -Destination "$output\WeaponRangeHud.dll" -Force
Copy-Item -LiteralPath $dll -Destination "$output\manual\BepInEx\plugins\WeaponRangeHud\WeaponRangeHud.dll" -Force
foreach ($doc in 'README.md','CHANGELOG.md','LICENSE') {
    if (Test-Path -LiteralPath "$repo\$doc") { Copy-Item -LiteralPath "$repo\$doc" -Destination "$output\manual\$doc" -Force }
}
Compress-Archive -Path "$output\manual\*" -DestinationPath "$output\WeaponRangeHud-$version.zip" -Force
$assets = @("$output\WeaponRangeHud.dll", "$output\WeaponRangeHud-$version.zip")
$checksums = foreach ($asset in $assets) { "$( (Get-FileHash -LiteralPath $asset -Algorithm SHA256).Hash.ToLowerInvariant() )  $(Split-Path $asset -Leaf)" }
$checksums | Set-Content -LiteralPath "$output\SHA256SUMS.txt" -Encoding ascii
if (!(Test-Path -LiteralPath "$repo\LICENSE")) { Write-Warning 'No LICENSE selected. Resolve licensing before publishing.' }
Write-Host "Release assets: $output"
