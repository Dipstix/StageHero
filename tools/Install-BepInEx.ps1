<#
.SYNOPSIS
  Installs the pinned BepInEx pack into Stage Tour. Never overwrites a file, and undoes itself if interrupted.
.PARAMETER PackZip
  Use an already downloaded pack instead of downloading it. Its hash is still checked.
#>
#Requires -Version 7.0
[CmdletBinding()]
param([string]$GameDir, [string]$PackZip)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'StageTour.psm1') -Force

$game = Find-StageTour -GameDir $GameDir
Assert-StageTourClosed
$pack = Get-BepInExPack
$files = Get-BepInExPackFiles

$topItems = $files.Keys | ForEach-Object { ($_ -split '\\')[0] } | Sort-Object -Unique
$existing = @($topItems | Where-Object { Test-Path -LiteralPath (Join-Path $game $_) })
if ($existing) {
    $missing = @($files.Keys | Where-Object { -not (Test-Path -LiteralPath (Join-Path $game $_)) })
    if (-not $missing) { Write-Host "BepInEx is already installed in $game. Nothing was changed."; return }
    throw "'$game' already has $($existing -join ', '), but not a complete BepInEx $($pack.Version). They may belong to another mod or tool, so nothing was changed. If an earlier install was cut off, run Uninstall-BepInEx.ps1 first."
}

$work = Join-Path ([IO.Path]::GetTempPath()) "stagehero-bepinex-$([guid]::NewGuid())"
$copying = $installed = $false
try {
    New-Item -ItemType Directory -Path $work | Out-Null
    if (-not $PackZip) {
        $PackZip = Join-Path $work 'pack.zip'
        Write-Host "Downloading BepInEx $($pack.Version)..."
        Invoke-WebRequest -Uri $pack.Url -OutFile $PackZip
    }
    $hash = (Get-FileHash -LiteralPath $PackZip -Algorithm SHA256).Hash
    if ($hash -ne $pack.Sha256) { throw "The pack's SHA-256 is $hash, expected $($pack.Sha256). Nothing was installed." }
    [IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path -LiteralPath $PackZip).ProviderPath, $work)
    $source = Join-Path $work 'BepInExPack'

    # winhttp.dll switches the loader on, so it goes in last, when everything it needs is there.
    $copying = $true
    Get-ChildItem -LiteralPath $source -Force | Sort-Object { $_.Name -eq 'winhttp.dll' } | Copy-Item -Destination $game -Recurse
    $count = Assert-SameFiles -Source $source -Copy $game

    # The pack opens a console window with the game, and closing that window closes the game. The log file has the same text.
    $config = Join-Path $game 'BepInEx\config\BepInEx.cfg'
    $text = [IO.File]::ReadAllText($config)
    $quiet = $text -replace '(?s)(\[Logging\.Console\].*?\bEnabled = )true', '${1}false'
    if ($quiet -eq $text) { throw "Could not turn off the console window in BepInEx.cfg." }
    [IO.File]::WriteAllText($config, $quiet)
    $installed = $true
    Write-Host "Installed and checked $count BepInEx files in $game"
}
finally {
    # Also runs on Ctrl+C. None of these files existed before this run (checked above), so all of them can go.
    if ($copying -and -not $installed) {
        $left = @(Remove-Files -Root $game -Files @($files.Keys))
        if ($left) { Write-Warning "The install failed and these files could not be removed from ${game}: $($left -join ', '). Run Uninstall-BepInEx.ps1 to finish." }
        else { Write-Warning 'The install did not finish, so it was undone.' }
    }
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction Ignore
}
