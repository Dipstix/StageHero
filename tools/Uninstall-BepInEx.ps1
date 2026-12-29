<#
.SYNOPSIS
  Removes BepInEx and Stage Hero from Stage Tour, leaving only the original game files.
.DESCRIPTION
  Only deletes files it recognises: the pinned BepInEx pack, what BepInEx generates, and Stage Hero.
  If it finds anything else it changes nothing and lists what it found.
.PARAMETER IncludeOtherMods
  Also delete everything else inside the BepInEx folder. Files outside it are still never deleted unless recognised.
#>
#Requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param([string]$GameDir, [switch]$IncludeOtherMods)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'StageTour.psm1') -Force

$game = Find-StageTour -GameDir $GameDir
Assert-StageTourClosed
$packFiles = Get-BepInExPackFiles

# Settings files that people edit, so their contents are not checked.
$editable = 'doorstop_config.ini', 'BepInEx\config\BepInEx.cfg'
# Made by BepInEx or Stage Hero after the install.
$generated = @(
    'BepInEx\interop\*', 'BepInEx\unity-libs\*', 'BepInEx\cache\*', 'BepInEx\LogOutput*.log', 'BepInEx\ErrorLog*.log', 'preloader_*.log'
    'BepInEx\config\com.stagehero.mod.cfg', 'BepInEx\plugins\StageHero\StageHero.dll', 'BepInEx\plugins\StageHero\LICENSE.txt', 'BepInEx\plugins\StageHero\LICENSE-song-loader.txt', 'BepInEx\StageHero\songs.html'
)

$present = @(
    foreach ($folder in 'BepInEx', 'dotnet') {
        if (Test-Path -LiteralPath (Join-Path $game $folder)) { Get-RelativeFiles (Join-Path $game $folder) | ForEach-Object { "$folder\$_" } }
    }
    $packFiles.Keys | Where-Object { $_ -notlike '*\*' -and (Test-Path -LiteralPath (Join-Path $game $_)) }
    Get-ChildItem -LiteralPath $game -Filter 'preloader_*.log' -File | ForEach-Object Name
)
if (-not $present) { Write-Host "BepInEx is not installed in $game. Nothing was changed."; return }

$unknown = @($present | Where-Object {
    $file = $_
    if ($file -in $editable) { return $false }
    if ($packFiles.ContainsKey($file)) { return (Get-FileHash -LiteralPath (Join-Path $game $file)).Hash -ne $packFiles[$file] }
    -not ($generated | Where-Object { $file -like $_ })
})
$blocking = if ($IncludeOtherMods) { @($unknown | Where-Object { $_ -notlike 'BepInEx\*' }) } else { $unknown }
if ($blocking) {
    $list = ($blocking | Select-Object -First 10 | ForEach-Object { "  $_$($packFiles.ContainsKey($_) ? ' (a BepInEx file that was changed or is damaged)' : '')" }) -join "`n"
    $more = if ($blocking.Count -gt 10) { "`n  ...and $($blocking.Count - 10) more" }
    throw "These files do not match BepInEx $((Get-BepInExPack).Version) or Stage Hero, so nothing was deleted:`n$list$more`nMove them somewhere else and try again. For other mods inside BepInEx, -IncludeOtherMods deletes them too."
}

if (-not $PSCmdlet.ShouldProcess($game, "Delete $($present.Count) BepInEx and Stage Hero files")) { return }
$left = @(Remove-Files -Root $game -Files $present)
if ($left) { throw "The mod loader is $($left -contains 'winhttp.dll' ? 'still on' : 'off'), and $($left.Count) files could not be deleted: $(($left | Select-Object -First 5) -join ', '). Close whatever is using them and run this again." }
Write-Host "Removed $($present.Count) BepInEx and Stage Hero files from $game"
