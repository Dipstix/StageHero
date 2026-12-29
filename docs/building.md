# Build Stage Hero yourself

Back to [Stage Hero](../README.md). You only need this to change the mod.

## Set up

You need Windows, Stage Tour on Steam, [PowerShell 7](https://aka.ms/powershell) and the .NET 8 SDK or newer. Close the game, open PowerShell 7 in this folder, and run each step on its own. If one fails, stop there.

**1. Back up your saves.** Choose any folder outside the save folder.

```powershell
.\tools\Backup-Saves.ps1 -BackupRoot "$HOME\StageTour backups"
```

**2. Install the BepInEx mod loader.** The script downloads one exact version, checks it, and undoes itself if anything goes wrong.

```powershell
.\tools\Install-BepInEx.ps1
```

**3. Start Stage Tour, wait for the title screen, then close it.** This first start needs an internet connection and takes a minute or two with nothing on screen, while BepInEx generates the libraries the mod is built against.

**4. Build the mod and copy it into the game.** Use your own Stage Tour folder.

```powershell
$env:STAGETOUR_DIR = 'C:\Program Files (x86)\Steam\steamapps\common\STAGE TOUR'
dotnet build src\StageHero -c Release -t:Deploy
```

The scripts find the game through Steam, or use `STAGETOUR_DIR` or `-GameDir` if you give one.

## Two builds

| | Command | What is in it |
|---|---|---|
| Core | `dotnet build src\StageHero -c Release -p:GuitarHero=false` | The Last Signal. This is the one for mod sites |
| Full | `dotnet build src\StageHero -c Release` | Also the [Guitar Hero careers](guitar-hero.md), for a player's own songs |

```powershell
.\tools\Make-Package.ps1
```

This makes four zips in `bin`, and publishes nothing. `Stage-Hero-<version>.zip` is for players, to extract into the game folder. The one with `-own-songs` has the full build. Those that end with `-thunderstore` are the same two for that site, where each is a package of its own. The texts are in [`package`](../package).

## Restore your saves

Each backup is a folder named after the date and time it was made. Close the game, then put the name of yours in place of the one here.

```powershell
.\tools\Restore-Saves.ps1 -Backup "$HOME\StageTour backups\2027-01-31_120000"
```

This backs up your current saves first, then replaces them. If anything goes wrong, your current saves stay as they were. Stage Tour keeps its saves in `%USERPROFILE%\AppData\LocalLow\RedOctane Games\Stage Tour\release`, and Steam Cloud syncs them. If Steam reports a cloud conflict the next time you play, keep the files on this PC. (The Steam Cloud part has not been tested.)

## Remove

```powershell
.\tools\Uninstall-BepInEx.ps1
```

This deletes BepInEx, the files it generated and Stage Hero, and leaves the original game files and your career. If it finds anything it does not recognise, such as another mod, it changes nothing and lists what it found. Add `-IncludeOtherMods` to remove other mods too. To switch mods off without removing them, set `enabled = false` in `doorstop_config.ini` in the game folder.

## The song list

Each time the game starts, the mod writes `BepInEx\StageHero\songs.html` in the game folder: every song with a guitar part on Hard, easiest first, with the game's own ratings. It was made to plan the career.

## Test

```powershell
dotnet test tests\StageHero.Tests       # mod logic, no game needed
.\tools\tests\Test-Tools.ps1            # setup scripts, on fake folders, about a minute
```

## Rules for this repo

- No game files, extracted game code or copyrighted songs. `.gitignore` only lets listed file types in.
- Stage Hero keeps its own progress. It never writes to Stage Tour's saves.
- Career play stays offline and off the leaderboards.
