<#
.SYNOPSIS
  Tests the tool scripts against throwaway fake folders. Never touches the real game or saves.
.PARAMETER PackZip
  The real BepInEx pack zip. Downloaded once if not given.
.PARAMETER Only
  Run only tests whose name matches this wildcard.
#>
#Requires -Version 7.0
[CmdletBinding()]
param([string]$PackZip, [string]$Only = '*')
$ErrorActionPreference = 'Stop'
$tools = Split-Path $PSScriptRoot
Import-Module (Join-Path $tools 'StageTour.psm1') -Force
Assert-StageTourClosed   # the scripts under test refuse to run while it is open

$root = Join-Path ([IO.Path]::GetTempPath()) "stagehero-tests-$([guid]::NewGuid())"
$game = Join-Path $root 'STAGE TOUR [test]'   # brackets catch missing -LiteralPath
$packFiles = Get-BepInExPackFiles
$script:failed = 0

function Test-Case([string]$Name, [scriptblock]$Body, [switch]$KeepGame) {
    if ($Name -notlike $Only) { return }
    # -KeepGame reuses the last test's game folder. Opening freshly copied files is slow (virus scanning), so tests
    # that must leave the folder unchanged share one.
    if (-not $KeepGame) { Reset-Game }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    try { & $Body 6>$null 3>$null; Write-Host ("PASS  {0} ({1:n1}s)" -f $Name, $clock.Elapsed.TotalSeconds) }
    catch { $script:failed++; Write-Host "FAIL  $Name`n      $($_.Exception.Message)" }
}
function Assert-True($Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
function Assert-Throws([scriptblock]$Body, [string]$Like) {
    try { & $Body } catch { if ($_.Exception.Message -notlike $Like) { throw "Wrong error: $($_.Exception.Message)" }; return }
    throw "Expected an error like '$Like'."
}
function New-File([string]$Path, [string]$Text = 'x') {
    New-Item -ItemType Directory -Path (Split-Path $Path) -Force | Out-Null
    [IO.File]::WriteAllText($Path, $Text)
}
function Get-Snapshot([string]$Folder = $game) {
    # Folders count too, so an empty one left behind is noticed.
    # Size and time are enough: every write changes the time, and reading contents would be slow.
    @(Get-ChildItem -LiteralPath $Folder -Recurse -Force | ForEach-Object { "$($_.FullName) $(if (-not $_.PSIsContainer) { "$($_.Length) $($_.LastWriteTimeUtc.Ticks)" })" } | Sort-Object)
}
function Assert-Unchanged($Before, [string]$Folder = $game) { Assert-True (-not (Compare-Object $Before (Get-Snapshot $Folder))) "'$Folder' changed." }
function Reset-Game {
    if (Test-Path -LiteralPath $game) { Remove-Item -LiteralPath $game -Recurse -Force }
    New-File "$game\StageTour.exe" 'fake exe'; New-File "$game\GameAssembly.dll" 'fake dll'; New-File "$game\StageTour_Data\level0" 'fake data'
}
function Install { & "$tools\Install-BepInEx.ps1" -GameDir $game -PackZip $PackZip }
function Use-InstalledGame {
    # A real install takes seconds and many tests start from one, so it is done once and copied.
    if (-not (Test-Path -LiteralPath "$root\installed")) { Install; Copy-Tree $game "$root\installed" } else { Copy-Tree "$root\installed" $game }
}
# Runs Body while every Copy-Item, in any script, is followed by AfterCopy. This is how a copy is made to go wrong.
# AfterCopy must report through a hashtable: inside it, $script: means the script under test, not this one.
function Use-CopyHook([scriptblock]$AfterCopy, [scriptblock]$Body) {
    $global:stageHeroAfterCopy = $AfterCopy
    function global:Copy-Item { $input | Microsoft.PowerShell.Management\Copy-Item @args; & $global:stageHeroAfterCopy }
    try { & $Body } finally { Remove-Item Function:\Copy-Item, Variable:\stageHeroAfterCopy }
}
function New-Saves([string]$Name) {
    # Live saves that say 'new' and a backup that says 'old'.
    $saves = "$root\$Name\release"; $backup = "$root\$Name\backups\1"
    foreach ($file in 'save\profiles.json', 'save\campaign\a.bin', 'steam_autocloud.vdf') { New-File "$saves\$file" 'new'; New-File "$backup\release\$file" 'old' }
    $saves, $backup
}
function Assert-NothingLeftBeside([string]$Saves) { foreach ($end in 'restoring', 'restoring.partial', 'replaced') { Assert-True (-not (Test-Path "$Saves.$end")) "$Saves.$end was left behind." } }
function Copy-Tree([string]$From, [string]$To) {
    robocopy $From $To /E /XF StageTour.exe GameAssembly.dll /XD StageTour_Data /MT:16 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed ($LASTEXITCODE)." }
}
function Uninstall { & "$tools\Uninstall-BepInEx.ps1" -GameDir $game @args }
function Add-FilesMadeByPlaying {
    foreach ($file in 'interop\Game.dll', 'interop\assembly-hash.txt', 'unity-libs\6000.3.19.zip', 'cache\chainloader.dat', 'LogOutput.log', 'ErrorLog.log', 'config\com.stagehero.mod.cfg', 'plugins\StageHero\StageHero.dll', 'plugins\StageHero\LICENSE.txt', 'StageHero\songs.html') { New-File "$game\BepInEx\$file" }
    New-File "$game\preloader_20270131_120000_000.log"
}

try {
    New-Item -ItemType Directory -Path $root | Out-Null
    if (-not $PackZip) { $PackZip = Join-Path $root 'pack.zip'; Invoke-WebRequest -Uri (Get-BepInExPack).Url -OutFile $PackZip }
    $PackZip = (Resolve-Path -LiteralPath $PackZip).ProviderPath

    # --- Finding the game
    Test-Case 'a folder without the game is rejected' {
        Assert-Throws { Find-StageTour -GameDir $root } '*not a Stage Tour folder*'
        Assert-Throws { Find-StageTour -GameDir 'Q:\nowhere' } '*not a Stage Tour folder*'
    }
    Test-Case 'every script refuses to run while the game is open' {
        New-File "$root\saves\a.bin"
        Copy-Item "$env:SystemRoot\System32\PING.EXE" "$root\StageTour.exe"
        $fake = Start-Process "$root\StageTour.exe" -ArgumentList '-n', '60', '127.0.0.1' -WindowStyle Hidden -PassThru
        try {
            Assert-Throws { Install } '*is running*'
            Assert-Throws { Uninstall } '*is running*'
            Assert-Throws { & "$tools\Backup-Saves.ps1" -SaveDir "$root\saves" -BackupRoot "$root\b" } '*is running*'
            Assert-Throws { & "$tools\Restore-Saves.ps1" -SaveDir "$root\saves" -Backup "$root\b" } '*is running*'
        }
        finally { Stop-Process -Id $fake.Id -Force; $fake.WaitForExit() }
    }

    # --- Install
    Test-Case 'the file list matches the pack' {
        [IO.Compression.ZipFile]::ExtractToDirectory($PackZip, "$root\pack")
        $actual = Get-RelativeFiles "$root\pack\BepInExPack" | ForEach-Object { "$_ $((Get-FileHash -LiteralPath "$root\pack\BepInExPack\$_").Hash)" }
        Assert-True (-not (Compare-Object $actual @($packFiles.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }))) 'bepinex-pack-files.txt is out of date.'
    }
    Test-Case 'a pack with the wrong hash installs nothing' {
        $before = Get-Snapshot; New-File "$root\bad.zip" 'not the pack'
        Assert-Throws { & "$tools\Install-BepInEx.ps1" -GameDir $game -PackZip "$root\bad.zip" } '*Nothing was installed*'
        Assert-Unchanged $before
    }
    Test-Case 'install adds every pack file, turns off only the console, and leaves game files alone' {
        $before = Get-Snapshot
        Install
        foreach ($file in $packFiles.Keys) { Assert-True (Test-Path -LiteralPath "$game\$file") "$file is missing." }
        Assert-True (-not (Compare-Object $before (Get-Snapshot) | Where-Object SideIndicator -eq '<=')) 'A game file changed.'
        $config = Get-Content -LiteralPath "$game\BepInEx\config\BepInEx.cfg" -Raw
        Assert-True ($config -match '(?s)\[Logging\.Console\][^\[]*?\bEnabled = false') 'The console is still on.'
        Assert-True ($config -match '(?s)\[Logging\.Disk\][^\[]*?\bEnabled = true') 'The log file was turned off.'
    }
    Test-Case 'installing twice changes nothing' {
        $before = Get-Snapshot
        Install
        Assert-Unchanged $before
    } -KeepGame
    foreach ($other in 'BepInEx\plugins\Other.dll', 'BepInEx\plugins\StageHero\Other.dll', 'BepInEx\patchers\Other.dll', 'BepInEx\config\other.cfg', 'BepInEx\scripts\Other.dll', 'BepInEx\Translation\en\text.txt', 'dotnet\other.dll') {
        Test-Case "uninstall deletes nothing when it finds $other" {
            New-File "$game\$other"; $before = Get-Snapshot
            try {
                Assert-Throws { Uninstall } "*$([Management.Automation.WildcardPattern]::Escape($other))*"
                Assert-Unchanged $before
            }
            finally { Remove-Item -LiteralPath "$game\$other" -ErrorAction Ignore }
        } -KeepGame
    }
    Test-Case 'uninstall -WhatIf changes nothing' {
        $before = Get-Snapshot; Uninstall -WhatIf; Assert-Unchanged $before
    } -KeepGame
    Test-Case 'uninstall never deletes a changed file outside BepInEx, even with -IncludeOtherMods' {
        New-File "$game\winhttp.dll" 'another tool'; New-File "$game\changelog.txt" "the game's own"; $before = Get-Snapshot
        Assert-Throws { Uninstall -IncludeOtherMods } '*winhttp.dll (a BepInEx file that was changed*'
        Assert-Unchanged $before
    } -KeepGame
    Test-Case 'uninstall without BepInEx changes nothing' {
        $before = Get-Snapshot; Uninstall; Assert-Unchanged $before
    }
    Test-Case 'install refuses to touch files it does not recognise' {
        New-File "$game\winhttp.dll" 'another tool'; $before = Get-Snapshot
        Assert-Throws { Install } '*nothing was changed*'
        Assert-Unchanged $before
    }
    Test-Case 'an install stopped part-way is undone' {
        $before = Get-Snapshot
        $shell = [powershell]::Create().AddCommand("$tools\Install-BepInEx.ps1").AddParameter('GameDir', $game).AddParameter('PackZip', $PackZip)
        try {
            $run = $shell.BeginInvoke()
            $limit = [DateTime]::UtcNow.AddSeconds(30)
            while (-not [IO.Directory]::Exists("$game\dotnet") -and -not $run.IsCompleted -and [DateTime]::UtcNow -lt $limit) { [Threading.Thread]::Sleep(1) }
            $shell.Stop()   # the same as Ctrl+C
            Assert-True ($shell.InvocationStateInfo.State -eq 'Stopped') "The install ended before it could be stopped ($($shell.InvocationStateInfo.State))."
        }
        finally { $shell.Dispose() }
        Assert-Unchanged $before
    }

    Test-Case 'a file damaged while installing is noticed, and the install is undone' {
        $before = Get-Snapshot
        Use-CopyHook { if (Test-Path -LiteralPath "$game\winhttp.dll") { [IO.File]::AppendAllText("$game\dotnet\coreclr.dll", 'x') } } {
            Assert-Throws { Install } "*coreclr.dll' does not match*"
        }
        Assert-Unchanged $before
    }

    # --- Uninstall
    Test-Case 'uninstall after playing restores the original folder exactly' {
        $before = Get-Snapshot
        Use-InstalledGame; Add-FilesMadeByPlaying
        New-File "$game\doorstop_config.ini" 'enabled = false'   # docs/building.md suggests editing this
        Uninstall
        Assert-Unchanged $before
    }
    Test-Case '-IncludeOtherMods removes other mods inside BepInEx' {
        $before = Get-Snapshot
        Use-InstalledGame; New-File "$game\BepInEx\plugins\Other\Other.dll"
        Uninstall -IncludeOtherMods
        Assert-Unchanged $before
    }
    Test-Case 'a locked file is reported, the loader is off, and a second run finishes' {
        $before = Get-Snapshot
        Use-InstalledGame
        $lock = [IO.File]::Open("$game\BepInEx\core\BepInEx.Core.dll", 'Open', 'Read', 'Read')
        try { Assert-Throws { Uninstall } '*BepInEx.Core.dll*' } finally { $lock.Dispose() }
        Assert-True (-not (Test-Path -LiteralPath "$game\winhttp.dll")) 'The loader is still on.'
        Uninstall
        Assert-Unchanged $before
    }

    # --- Saves
    Test-Case 'a copy with a missing or different file is caught' {
        New-File "$root\v1\a.bin" 'one'; New-File "$root\v2\a.bin" 'two'; New-Item -ItemType Directory "$root\v3" | Out-Null
        Assert-Throws { Assert-SameFiles -Source "$root\v1" -Copy "$root\v2" } '*does not match*'
        Assert-Throws { Assert-SameFiles -Source "$root\v1" -Copy "$root\v3" } '*missing*'
    }
    Test-Case 'a backup can be restored, and the replaced saves are kept' {
        $saves = "$root\s1\release"; New-File "$saves\save\profiles.json" 'old'; New-File "$saves\save\campaign\a.bin" 'old'; $old = Get-Snapshot $saves
        & "$tools\Backup-Saves.ps1" -SaveDir $saves -BackupRoot "$root\s1-backups"
        $backup = (Get-ChildItem "$root\s1-backups").FullName
        New-File "$saves\save\profiles.json" 'new'; New-File "$saves\save\extra.bin" 'new'
        & "$tools\Restore-Saves.ps1" -SaveDir $saves -Backup $backup
        Assert-Unchanged $old $saves
        $kept = Get-ChildItem "$root\s1-backups" -Filter '*-before-restore'
        Assert-True ((Get-Content "$($kept.FullName)\release\save\profiles.json" -Raw) -eq 'new') 'The replaced saves were not kept.'
        Assert-NothingLeftBeside $saves
    }
    Test-Case 'a backup that cannot be finished never looks finished' {
        $saves, $backup = New-Saves 'b1'; $state = @{ Lock = $null }
        try {
            Use-CopyHook { $state.Lock = [IO.File]::Open((Get-ChildItem "$root\b1\more" -Recurse -Filter profiles.json).FullName, 'Open', 'Read', 'Read') } {
                Assert-Throws { & "$tools\Backup-Saves.ps1" -SaveDir $saves -BackupRoot "$root\b1\more" } '*something is using it*'
            }
            $made = (Get-ChildItem "$root\b1\more").FullName
            Assert-True (-not (Test-Path "$made\release")) 'An incomplete backup has the final name.'
            Assert-Throws { & "$tools\Restore-Saves.ps1" -SaveDir $saves -Backup $made } '*not a backup*'
        }
        finally { if ($state.Lock) { $state.Lock.Dispose() } }
    }
    Test-Case 'a backup waits for a program that opens a new file briefly' {
        $saves, $backup = New-Saves 'b2'
        Use-CopyHook {
            $file = [IO.File]::Open((Get-ChildItem "$root\b2\more" -Recurse -Filter profiles.json).FullName, 'Open', 'Read', 'Read')
            Start-ThreadJob { Start-Sleep 1; ($using:file).Dispose() } | Out-Null
        } { & "$tools\Backup-Saves.ps1" -SaveDir $saves -BackupRoot "$root\b2\more" }
        Assert-SameFiles -Source $saves -Copy "$((Get-ChildItem "$root\b2\more").FullName)\release" | Out-Null
    }
    Test-Case 'saves that contain a link are refused' {
        $saves, $backup = New-Saves 'b3'; New-Item -ItemType Directory "$root\b3\elsewhere" | Out-Null
        New-Item -ItemType Junction "$saves\save\link" -Target "$root\b3\elsewhere" | Out-Null
        Assert-Throws { & "$tools\Backup-Saves.ps1" -SaveDir $saves -BackupRoot "$root\b3\more" } '*is a link*'
        Assert-True (-not (Test-Path "$root\b3\more")) 'Something was copied.'
    }
    Test-Case 'a restore works with a trailing backslash on the save folder' {
        $saves, $backup = New-Saves 'r1'
        & "$tools\Restore-Saves.ps1" -SaveDir "$saves\" -Backup "$backup\"
        Assert-True ((Get-Content "$saves\save\profiles.json" -Raw) -eq 'old') 'The backup was not restored.'
        Assert-NothingLeftBeside $saves
    }
    Test-Case 'a restore changes nothing while a save file is open' {
        $saves, $backup = New-Saves 'r2'; $before = Get-Snapshot $saves
        $lock = [IO.File]::Open("$saves\save\profiles.json", 'Open', 'Read', 'Read')
        try { Assert-Throws { & "$tools\Restore-Saves.ps1" -SaveDir $saves -Backup $backup } '*saves were not changed*' } finally { $lock.Dispose() }
        Assert-Unchanged $before $saves
        Assert-NothingLeftBeside $saves
    }
    Test-Case 'a restore that fails during the swap puts the current saves back' {
        $saves, $backup = New-Saves 'r3'; $before = Get-Snapshot $saves
        $state = @{ Lock = $null }
        # The new saves are ready when the current ones are being backed up. Holding one open makes the swap fail half-way.
        try {
            Use-CopyHook { if (-not $state.Lock -and (Test-Path "$saves.restoring")) { $state.Lock = [IO.File]::Open("$saves.restoring\save\profiles.json", 'Open', 'Read', 'Read') } } {
                Assert-Throws { & "$tools\Restore-Saves.ps1" -SaveDir $saves -Backup $backup } '*'
            }
            Assert-True $state.Lock 'The swap was never made to fail.'
        }
        finally { if ($state.Lock) { $state.Lock.Dispose() } }
        Assert-Unchanged $before $saves
    }
    Test-Case 'a restore killed during the swap is repaired by running it again' {
        $saves, $backup = New-Saves 'r4'; Rename-Item $saves 'release.replaced'; New-File "$saves.restoring.partial\save\half.bin"
        & "$tools\Restore-Saves.ps1" -SaveDir $saves -Backup $backup
        Assert-True ((Get-Content "$saves\save\profiles.json" -Raw) -eq 'old') 'The backup was not restored.'
        $kept = Get-ChildItem "$root\r4\backups" -Filter '*-before-restore'
        Assert-True ((Get-Content "$($kept.FullName)\release\save\profiles.json" -Raw) -eq 'new') 'The saves from before were not kept.'
        Assert-NothingLeftBeside $saves
    }
    Test-Case 'copies damaged on the way are noticed, and the live saves stay in place until the new ones are ready' {
        $saves, $backup = New-Saves 'r5'; $before = Get-Snapshot $saves; $state = @{ Gone = $false }
        $damage = { if (-not (Test-Path "$saves\save")) { $state.Gone = $true }; Get-ChildItem "$root\r5" -Recurse -File -Filter profiles.json | Where-Object FullName -like '*.partial\*' | ForEach-Object { [IO.File]::WriteAllText($_.FullName, 'bad') } }
        Use-CopyHook $damage {
            Assert-Throws { & "$tools\Restore-Saves.ps1" -SaveDir $saves -Backup $backup } '*does not match*'
            Assert-Throws { & "$tools\Backup-Saves.ps1" -SaveDir $saves -BackupRoot "$root\r5\more" } '*does not match*'
        }
        Assert-True (-not $state.Gone) 'The live saves were moved before the new ones were ready.'
        Assert-Unchanged $before $saves
        Assert-NothingLeftBeside $saves
        Assert-True (-not (Get-ChildItem "$root\r5\more")) 'A damaged backup was left behind.'
    }
    Test-Case 'a backup path with ~ goes to the home folder' {
        Import-Module "$tools\StageTour.psm1" -Force
        Assert-True ((Get-FullPath '~\Backups\') -eq "$HOME\Backups") "Got $(Get-FullPath '~\Backups\')."
    }
    Test-Case 'a backup folder inside the saves is refused' {
        $saves = "$root\s2\release"; New-File "$saves\a.bin"; $before = Get-Snapshot $saves
        Assert-Throws { & "$tools\Backup-Saves.ps1" -SaveDir $saves -BackupRoot "$saves\backups" } '*is inside*'
        New-Item -ItemType Junction "$root\s2\link" -Target $saves | Out-Null
        Assert-Throws { & "$tools\Backup-Saves.ps1" -SaveDir $saves -BackupRoot "$root\s2\link" } '*is inside*'
        Assert-Unchanged $before $saves
    }
    Test-Case 'a failed backup leaves nothing that looks like a backup' {
        $saves = "$root\s3\release"; New-File "$saves\a.bin"
        $lock = [IO.File]::Open("$saves\a.bin", 'Open', 'ReadWrite', 'None')
        try { Assert-Throws { & "$tools\Backup-Saves.ps1" -SaveDir $saves -BackupRoot "$root\s3-backups" } '*' } finally { $lock.Dispose() }
        Assert-True (-not (Get-ChildItem "$root\s3-backups")) 'A partial backup was left behind.'
    }
    Test-Case 'an empty save folder and a folder that is not a backup are refused' {
        New-Item -ItemType Directory "$root\s4\release" -Force | Out-Null
        Assert-Throws { & "$tools\Backup-Saves.ps1" -SaveDir "$root\s4\release" -BackupRoot "$root\s4-backups" } '*no files*'
        Assert-Throws { & "$tools\Restore-Saves.ps1" -SaveDir "$root\s4\release" -Backup $game } '*not a backup*'
        New-File "$root\s4\bin\release\app.dll"
        Assert-Throws { & "$tools\Restore-Saves.ps1" -SaveDir "$root\s4\release" -Backup "$root\s4\bin" } '*not a backup*'
        Assert-Throws { & "$tools\Restore-Saves.ps1" -SaveDir "$root\s4\release" -Backup "$root\nowhere" } '*does not exist*'
    }
}
finally { Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction Ignore }

if ($script:failed) { Write-Host "$script:failed test(s) failed."; exit 1 }
Write-Host 'All tool tests passed.'
