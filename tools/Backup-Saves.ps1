<#
.SYNOPSIS
  Copies Stage Tour's saves to a new timestamped folder and checks every file.
.PARAMETER BackupRoot
  Folder to keep backups in. Must be outside the save folder.
#>
#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$BackupRoot, [string]$SaveDir)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'StageTour.psm1') -Force
if (-not $SaveDir) { $SaveDir = Get-DefaultSaveDir }

Assert-StageTourClosed
$target = Join-Path (Get-FullPath $BackupRoot) (Get-Date -Format 'yyyy-MM-dd_HHmmss')
$count = Copy-Verified -Source $SaveDir -Destination (Join-Path $target 'release')
Write-Host "Backed up and checked $count files. Backup: $target"
