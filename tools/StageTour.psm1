# Shared helpers for the Stage Hero tool scripts.
#Requires -Version 7.0
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'   # a module does not inherit this from the script that imports it

$script:AppId = '4452700'

# The BepInEx pack this mod is built and tested against. To move to a new one, change these three values and
# regenerate bepinex-pack-files.txt from the new pack.
$script:Pack = [pscustomobject]@{
    Version = '6.0.788'
    Url     = 'https://thunderstore.io/package/download/BepInEx/BepInExPack_IL2CPP/6.0.788/'
    Sha256  = 'CE25D925F9EABA817214F5D6B2083B8E135ED0592B5A61B9F75EA5D4C02F5300'
}

function Get-BepInExPack { $script:Pack }

function Get-BepInExPackFiles {
    <# The pack's files as a table of relative path -> SHA-256. #>
    $files = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($line in Get-Content -LiteralPath (Join-Path $PSScriptRoot 'bepinex-pack-files.txt')) {
        $hash, $path = $line -split ' ', 2
        $files[$path.Replace('/', '\')] = $hash
    }
    $files
}

function Get-DefaultSaveDir { Join-Path $env:USERPROFILE 'AppData\LocalLow\RedOctane Games\Stage Tour\release' }

function Get-FullPath {
    <# The absolute path, without a trailing backslash. Handles relative paths and ~, and the path need not exist. #>
    param([Parameter(Mandatory)][string]$Path)
    $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path).TrimEnd('\')
}

function Find-StageTour {
    <# Returns the Stage Tour folder: -GameDir, then STAGETOUR_DIR, then Steam's library list. #>
    param([string]$GameDir)

    $dir = @($GameDir, $env:STAGETOUR_DIR) | Where-Object { $_ } | Select-Object -First 1
    if (-not $dir) {
        $steam = Get-ItemProperty 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction Ignore
        $vdf = if ($steam) { Join-Path $steam.SteamPath 'steamapps\libraryfolders.vdf' }
        if ($vdf -and (Test-Path -LiteralPath $vdf)) {
            $dir = Select-String -LiteralPath $vdf -Pattern '"path"\s+"(.+?)"' |
                ForEach-Object { $_.Matches[0].Groups[1].Value -replace '\\\\', '\' } |
                Where-Object { [IO.File]::Exists("$_\steamapps\appmanifest_$script:AppId.acf") } |
                ForEach-Object { "$_\steamapps\common\STAGE TOUR" } |
                Select-Object -First 1
        }
    }

    if (-not $dir) { throw 'Stage Tour was not found. Pass -GameDir or set STAGETOUR_DIR.' }
    foreach ($required in 'StageTour.exe', 'GameAssembly.dll') {
        if (-not [IO.File]::Exists([IO.Path]::Combine($dir, $required))) { throw "'$dir' is not a Stage Tour folder ($required is missing)." }
    }
    (Resolve-Path -LiteralPath $dir).ProviderPath.TrimEnd('\')
}

function Assert-StageTourClosed {
    if (Get-Process -Name 'StageTour' -ErrorAction Ignore) { throw 'Stage Tour is running. Close it first.' }
}

function Get-RelativeFiles {
    <# Paths of all files under Root, relative to it. Links to other folders are listed, not followed. #>
    param([Parameter(Mandatory)][string]$Root)
    $prefix = (Resolve-Path -LiteralPath $Root).ProviderPath.TrimEnd('\').Length + 1
    Get-ChildItem -LiteralPath $Root -Recurse -Force |
        Where-Object { -not $_.PSIsContainer -or $_.LinkType } |
        ForEach-Object { $_.FullName.Substring($prefix) }
}

function Assert-SameFiles {
    <# Throws unless every file under Source exists under Copy with the same contents. Returns the file count. #>
    param([Parameter(Mandatory)][string]$Source, [Parameter(Mandatory)][string]$Copy)

    $files = @(Get-RelativeFiles $Source)
    foreach ($file in $files) {
        $other = Join-Path $Copy $file
        if (-not (Test-Path -LiteralPath $other)) { throw "The copy is missing '$file'." }
        if ((Get-FileHash -LiteralPath (Join-Path $Source $file)).Hash -ne (Get-FileHash -LiteralPath $other).Hash) { throw "The copy of '$file' does not match." }
    }
    $files.Count
}

function Move-Folder {
    <#
    Renames a folder completely or not at all. Move-Item is not safe here: if a file is in use, it moves some files
    and then fails. Tries for a few seconds, because virus scanners and sync programs open new files briefly.
    #>
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)][string]$Destination)
    $limit = [DateTime]::UtcNow.AddSeconds(3)
    while ($true) {
        try { [IO.Directory]::Move($Path, $Destination); return }
        catch {
            if ([DateTime]::UtcNow -gt $limit) { throw "'$Path' could not be moved, because something is using it. Close any program or terminal that has it open and try again." }
            Start-Sleep -Milliseconds 200
        }
    }
}

function Copy-Verified {
    <#
    Copies a folder to a new place and checks every file. The copy only gets its final name once it is complete,
    so a folder with that name can be trusted. Returns the file count.
    #>
    param([Parameter(Mandatory)][string]$Source, [Parameter(Mandatory)][string]$Destination)

    $from = Get-FullPath $Source
    $to = Get-FullPath $Destination
    $inside = "'$to' is inside '$from'. Choose a folder outside it."
    if (-not [IO.Directory]::Exists($from)) { throw "'$from' does not exist." }
    if ("$to\".StartsWith("$from\", [StringComparison]::OrdinalIgnoreCase)) { throw $inside }
    if (Test-Path -LiteralPath $to) { throw "'$to' already exists." }
    $link = Get-ChildItem -LiteralPath $from -Recurse -Force | Where-Object LinkType | Select-Object -First 1
    if ($link) { throw "'$($link.FullName)' is a link to another place, so '$from' cannot be copied safely." }

    $partial = "$to.partial"
    if (Test-Path -LiteralPath $partial) { throw "'$partial' is left over from an interrupted copy. Delete it and try again." }
    $parent = Split-Path $to
    $newParent = -not (Test-Path -LiteralPath $parent)
    $done = $false
    try {
        New-Item -ItemType Directory -Path $partial -Force | Out-Null
        # The paths can look unrelated when a link leads into the source, and then the copy would never end.
        if (Get-ChildItem -LiteralPath $from -Recurse -Directory -Force | Where-Object Name -eq (Split-Path $partial -Leaf)) { throw $inside }
        Get-ChildItem -LiteralPath $from -Force | Copy-Item -Destination $partial -Recurse -Force
        $count = Assert-SameFiles -Source $from -Copy $partial
        if ($count -eq 0) { throw "'$from' has no files in it, so there is nothing to copy." }
        Move-Folder -Path $partial -Destination $to
        $done = $true
        $count
    }
    finally {
        if (-not $done) {
            Remove-Item -LiteralPath $partial -Recurse -Force -ErrorAction Ignore
            if ($newParent -and -not (Get-ChildItem -LiteralPath $parent -Force -ErrorAction Ignore)) { Remove-Item -LiteralPath $parent -Force -ErrorAction Ignore }
        }
    }
}

function Remove-Files {
    <#
    Deletes the given files under Root, then any folders that leaves empty. winhttp.dll goes first, because the
    loader is off as soon as it is gone. Keeps going past files it cannot delete and returns them.
    #>
    param([Parameter(Mandatory)][string]$Root, [Parameter(Mandatory)][AllowEmptyCollection()][string[]]$Files)

    $failed = @(foreach ($file in $Files | Sort-Object { $_ -ne 'winhttp.dll' }, { $_ }) {
        $path = Join-Path $Root $file
        if (-not (Test-Path -LiteralPath $path)) { continue }
        try { Remove-Item -LiteralPath $path -Recurse -Force -Confirm:$false } catch { $file }
    })
    foreach ($top in 'BepInEx', 'dotnet') {
        $path = Join-Path $Root $top
        if (-not (Test-Path -LiteralPath $path)) { continue }
        $folders = @(Get-ChildItem -LiteralPath $path -Recurse -Directory -Force | Sort-Object { $_.FullName.Length } -Descending) + (Get-Item -LiteralPath $path -Force)
        foreach ($folder in $folders) {
            if (-not $folder.LinkType -and -not [IO.Directory]::EnumerateFileSystemEntries($folder.FullName).GetEnumerator().MoveNext()) { [IO.Directory]::Delete($folder.FullName) }
        }
    }
    $failed
}

Export-ModuleMember -Function *-*
