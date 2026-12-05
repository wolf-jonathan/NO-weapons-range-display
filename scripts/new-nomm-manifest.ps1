param(
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9-]*$')][string]$Owner,
    [ValidatePattern('^[A-Za-z0-9_.-]+$')][string]$Repository,
    [string]$Author,
    [ValidatePattern('^\d+(\.\d+){1,3}$')][string]$GameVersion
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$settings = Get-Content -LiteralPath "$repo\release.json" -Raw | ConvertFrom-Json
if (!$Owner) { $Owner = $settings.owner }
if (!$Repository) { $Repository = $settings.repository }
if (!$Author) { $Author = $settings.author }
if (!$GameVersion) { $GameVersion = $settings.gameVersion }
[xml]$project = Get-Content -LiteralPath "$repo\src\WeaponRangeHud.csproj" -Raw
$version = [string]$project.Project.PropertyGroup.Version
$asset = "$repo\artifacts\$version\WeaponRangeHud.dll"
if (!(Test-Path -LiteralPath $asset)) { throw 'Run scripts/package.ps1 first.' }
$url = "https://github.com/$Owner/$Repository"
$manifest = [ordered]@{
    id = 'WeaponRangeHud'
    displayName = 'Weapon Range HUD'
    description = 'Displays weapon range and arming information in the flight HUD.'
    tags = @('QoL','HUD')
    urls = @(@{ name = 'info'; url = $url })
    authors = @($Author)
    isClientOrServer = 'Client'
    githubOwner = $Owner
    githubRepoName = $Repository
    autoUpdateArtifacts = 'True'
    isAiAssisted = 'True'
    releaseTagPrefix = 'v'
    releaseAssetName = 'WeaponRangeHud.dll'
    artifacts = @([ordered]@{
        fileName = 'WeaponRangeHud.dll'
        version = $version
        category = 'pre-release'
        type = 'plugin'
        gameVersion = $GameVersion
        downloadUrl = "$url/releases/download/v$version/WeaponRangeHud.dll"
        hash = 'sha256:' + (Get-FileHash -LiteralPath $asset -Algorithm SHA256).Hash.ToLowerInvariant()
    })
}
$path = "$repo\artifacts\$version\WeaponRangeHud.json"
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $path -Encoding utf8
Write-Host "Generated $path; validate against NOMNOM's current schema before submitting."
