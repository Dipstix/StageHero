# Stage Hero

**The career mode Stage Tour does not have.** Tour deals you a new run every time. Stage Hero is a career you keep, with fixed stages, unlocks and saved progress. Got your own Guitar Hero songs? Then [play the careers of Guitar Hero I, II and III](#also-the-careers-of-guitar-hero-i-ii-and-iii) too.

Start in a garage. Pass 9 songs to face the boss, and beat the boss to open the next stage. Then find out who is sending that strange signal in your amp.

![The career page](https://raw.githubusercontent.com/Dipstix/StageHero/main/docs/images/career.jpg)

- **The Last Signal**: a career of 95 songs, all from the game itself, from easy to hard over seven venues
- **Seven boss battles**: each boss steps up on stage and plays the song against you on a highway of their own, for the same crowd. Stage Power phrases load attacks, and each tilt sends one. They attack you too, with a warning. And each has a rule of their own that changes how you play it. Noise-Complaint Keith cuts the lights, Last Call Lorraine comes for your attacks, and Goldie Platinum paid the crowd to boo
- **Four secret songs**, for passing all 12 songs in their stage
- **Easy, Medium, Hard and Expert**, each with its own song order and progress
- **Part of the game**: in the main menu, and played with your guitar from start to finish
- **A guitar test** (F8) for your frets, strum bar, whammy and tilt
- **Safe**: career songs leave your scores, XP, achievements and the leaderboards alone

![Six of the bosses on stage](https://raw.githubusercontent.com/Dipstix/StageHero/main/docs/images/bosses.jpg)

*Six of the seven bosses. You meet the last one yourself.*

![The Choirmaster stands between the two highways, and the sign above the boss's highway says dead frets](https://raw.githubusercontent.com/Dipstix/StageHero/main/docs/images/attack.jpg)

*Finish Stage Power phrases to load attacks, then tilt to send them one by one.*

## Also: the careers of Guitar Hero I, II and III

Do you have those songs from your own discs, or as your own Clone Hero charts? Then play the original careers in Stage Tour, with their tiers, encores and stars. Guitar Hero III has its three guitar battles too, against Jon Protello, Count Chopula and Hal Fyre: win attacks, send them with a tilt, and empty their rock meter.

![The three bosses of the Guitar Hero III career on stage](https://raw.githubusercontent.com/Dipstix/StageHero/main/docs/images/gh-bosses.jpg)

**These careers are in another version of Stage Hero**, not in the one on this page, and you need only one of the two. It is a free download on GitHub, and it has The Last Signal too. It comes with no Guitar Hero songs. The [Guitar Hero guide](https://github.com/Dipstix/StageHero/blob/main/docs/guitar-hero.md) says how to set it up. Do you have the version from this page already? Remove it in your mod manager first.

*Guitar Hero is a trademark of its owner, who has nothing to do with this mod.*

> **This is a beta** for one player on lead guitar, outside online parties. It was made and tested on Windows with a five-fret guitar controller.
>
> **Flashing lights:** in some boss battles notes flicker, lightning strikes and the stage goes dark. Be careful if you are sensitive to flashing light.

## Install

**With a mod manager:** choose Stage Tour in r2modman or the Thunderstore app, install Stage Hero, and press **Start modded**.

**By hand:** follow the [four steps on GitHub](https://github.com/Dipstix/StageHero#install), with the zip from there and not the one from this page.

A black text window opens every time. **Leave it open**: closing it closes the game. The first start, and the first one after a game update, needs the internet and can take a few minutes.

## Play

On the title screen press **green**, strum down to **Stage Hero** just below Play, and press **green** again. The career page in the game shows the buttons at the bottom.

## Tweaks

Two small changes work in every song. You can turn them off in the mod's settings: in your mod manager, or in `BepInEx\config\com.stagehero.mod.cfg`.

- `SkipIntroVideos` goes straight to the title screen.
- `SteadyFrets` keeps a fret down and lit for as long as you hold it.

## Coming next

These are plans, not promises.

- **A shop**: earn money at your gigs, and spend it on gear and upgrades
- **Old-school stages**, in the style of the plastic guitar games of the 2000s
- **More song formats** for the Guitar Hero careers

## If something is wrong

- **No Stage Hero in the main menu?** Using a mod manager? Start the game with **Start modded**, not from Steam. Still nothing? Press **F9**. If that does nothing either, look for a new version here.
- **Another mod uses F8 or F9?** Change `OpenKey` or `ToggleKey` in the settings.
- **Stuck on the loading screen?** The first start, and the first one after a game update, takes a few minutes. At any other time, restart the game if nothing happens for a minute. Stage Tour's sound sometimes fails to start, also without mods.
- **Found a bug?** [Report it on GitHub](https://github.com/Dipstix/StageHero/issues), with the file `BepInEx\LogOutput.log`. It is in your mod manager's profile folder, or in the game folder if you installed by hand. It lists your mods and input devices, and other mods can write folder names in it, which may have your Windows user name in them. So have a look at it before you share it, and take out what you want to keep to yourself.

Your progress is in `%APPDATA%\StageHero`. It stays there when you remove the mod.

## About

Stage Hero is a fan-made mod. It is not made, approved or supported by RedOctane Games. It comes with no songs and no files from the game.

**Made with AI:** most of the code and the texts were written by an AI (Claude), directed and playtested by the author. The sounds and the pictures on the screen are made by the mod's own code, and the bosses are 3D models that the AI built with scripts in Blender.

The code is on [GitHub](https://github.com/Dipstix/StageHero) under the MIT licence.
