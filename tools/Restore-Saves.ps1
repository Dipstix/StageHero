<#
.SYNOPSIS
  Puts a backup made by Backup-Saves.ps1 back. The saves it replaces are backed up first.
.DESCRIPTION
  Your saves are only ever swapped as a whole folder. If anything goes wrong, the current ones stay or are put back.
.PARAMETER Backup
  The timestamped backup folder (the one that contains 'release').
#>
#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Backup, [string]$SaveDir)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'StageTour.psm1') -Force
if (-not $SaveDir) { $SaveDir = Get-DefaultSaveDir }
$SaveDir = Get-FullPath $SaveDir
$Backup = Get-FullPath $Backup

Assert-StageTourClosed
$source = Join-Path $Backup 'release'
if (-not (Test-Path -LiteralPath $Backup)) { throw "'$Backup' does not exist." }
if (-not (Test-Path -LiteralPath (Join-Path $source 'save'))) { throw "'$Backup' is not a backup of Stage Tour's saves: it has no 'release\save' folder." }

# These sit next to the save folder, so swapping them is a rename: it happens completely or not at all.
$incoming = "$SaveDir.restoring"
$replaced = "$SaveDir.replaced"
if (Test-Path -LiteralPath $replaced) {
    # An earlier restore was killed during the swap. Whatever is in here was backed up before the swap began.
    if (Test-Path -LiteralPath $SaveDir) { Remove-Item -LiteralPath $replaced -Recurse -Force } else { Move-Folder $replaced $SaveDir }
}
foreach ($unfinished in $incoming, "$incoming.partial") {
    if (Test-Path -LiteralPath $unfinished) { Remove-Item -LiteralPath $unfinished -Recurse -Force }
}

$restored = $false
try {
    $count = Copy-Verified -Source $source -Destination $incoming
    if (Test-Path -LiteralPath $SaveDir) {
        $previous = Join-Path (Split-Path $Backup) "$(Get-Date -Format 'yyyy-MM-dd_HHmmss')-before-restore"
        Copy-Verified -Source $SaveDir -Destination (Join-Path $previous 'release') | Out-Null
        Write-Host "Your current saves were backed up to $previous"

        try { Move-Folder $SaveDir $replaced } catch { throw "Your saves were not changed. $($_.Exception.Message)" }
    }
    Move-Folder $incoming $SaveDir
    $restored = $true
}
finally {
    # Also runs on Ctrl+C.
    if (-not $restored) {
        if ((Test-Path -LiteralPath $replaced) -and -not (Test-Path -LiteralPath $SaveDir)) {
            Move-Folder $replaced $SaveDir
            Write-Warning 'The restore failed, so your current saves were put back.'
        }
        Remove-Item -LiteralPath $incoming -Recurse -Force -ErrorAction Ignore
    }
}
Write-Host "Restored and checked $count files from $Backup"
try { if (Test-Path -LiteralPath $replaced) { Remove-Item -LiteralPath $replaced -Recurse -Force } }
catch { Write-Warning "The restore worked, but '$replaced' could not be deleted. It holds the saves that were replaced, so you can delete it." }
