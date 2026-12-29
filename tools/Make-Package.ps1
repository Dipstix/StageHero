<#
.SYNOPSIS
  Makes the zips for a release. It publishes nothing.
.DESCRIPTION
  Stage-Hero-<version>.zip               for Nexus Mods and GitHub: a player extracts it into the game folder
  Stage-Hero-<version>-thunderstore.zip  for Thunderstore
  Stage-Hero-<version>-own-songs.zip     like the first one, with the campaigns for a player's own songs
  Stage-Hero-<version>-own-songs-thunderstore.zip   the same for Thunderstore, where it is a package of its own
.PARAMETER OutDir
  Where the zips go. Those of the same version are replaced.
#>
#Requires -Version 7.0
[CmdletBinding()]
param([string]$OutDir = (Join-Path $PSScriptRoot '..\bin'))
$ErrorActionPreference = 'Stop'

$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$source = Join-Path $root 'src\StageHero'
$project = Join-Path $source 'StageHero.csproj'
$version = ([xml](Get-Content -Raw $project)).SelectSingleNode('//Version').InnerText
foreach ($file in 'package\manifest.json', 'package\own-songs\manifest.json') {
    $manifest = Get-Content -Raw (Join-Path $root $file) | ConvertFrom-Json
    if ($manifest.version_number -ne $version) { throw "$file says $($manifest.version_number), but the project is version $version." }
    if ($manifest.description.Length -gt 250) { throw "The description in $file is longer than the 250 letters that Thunderstore takes." }
}
if (-not (Select-String -LiteralPath (Join-Path $root 'package\CHANGELOG.md') -Pattern "## $version" -SimpleMatch -Quiet)) { throw "package\CHANGELOG.md has nothing about $version." }

function Build-Mod([string]$HasCampaigns, [string]$Output) {
    dotnet build $project -c Release "-p:GuitarHero=$HasCampaigns" --no-incremental --nologo -v quiet | Out-Host
    if ($LASTEXITCODE) { throw 'The build failed, so no package was made.' }
    Join-Path $source "$Output\Release\net6.0\StageHero.dll"
}

# With the folders of the game folder in it.
function New-ManualZip([string[]]$Files, [string]$Path) {
    $work = Join-Path ([IO.Path]::GetTempPath()) "stagehero-package-$([guid]::NewGuid())"
    try {
        $plugin = Join-Path $work 'BepInEx\plugins\StageHero'
        New-Item -ItemType Directory -Path $plugin | Out-Null
        Copy-Item -LiteralPath $Files -Destination $plugin
        Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $plugin 'LICENSE.txt')
        Compress-Archive -LiteralPath (Join-Path $work 'BepInEx') -DestinationPath $Path -Force
    }
    finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction Ignore }
}

# With everything at the top of the zip, and the texts of that package.
function New-SiteZip([string[]]$Files, [string]$Texts, [string]$Path) {
    $all = $Files + ('manifest.json', 'README.md' | ForEach-Object { Join-Path $root "$Texts\$_" }) + ('CHANGELOG.md', 'icon.png' | ForEach-Object { Join-Path $root "package\$_" }) + (Join-Path $root 'LICENSE')
    Compress-Archive -LiteralPath $all -DestinationPath $Path -Force
}

$core = Build-Mod 'false' 'bin\Core'

# The core mod must not carry anything from the campaigns that are for a player's own songs. These are long, because three or four
# letters can also be in a packed picture by chance.
$bytes = [IO.File]::ReadAllBytes($core)
$text = [Text.Encoding]::Unicode.GetString($bytes) + [Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1) + [Text.Encoding]::Latin1.GetString($bytes)
$found = 'Guitar Hero', 'GhSetlist', 'GhCareer', 'Gh3Story', 'Tom Morello', 'Jon Protello', 'Count Chopula', 'Hal Fyre', 'protello.', 'chopula.', 'fyre.' | Where-Object { $text.Contains($_, [StringComparison]::Ordinal) }
if ($found) { throw "The core mod still contains: $($found -join ', ')." }

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$zip = Join-Path (Resolve-Path $OutDir) "Stage-Hero-$version"
New-ManualZip $core "$zip.zip"
New-SiteZip $core 'package' "$zip-thunderstore.zip"

$own = (Build-Mod 'true' 'bin'), (Join-Path $source 'Loader\LICENSE-song-loader.txt')
New-ManualZip $own "$zip-own-songs.zip"
New-SiteZip $own 'package\own-songs' "$zip-own-songs-thunderstore.zip"

Get-Item "$zip.zip", "$zip-thunderstore.zip", "$zip-own-songs.zip", "$zip-own-songs-thunderstore.zip"
