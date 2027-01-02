# The Guitar Hero careers

Back to [Stage Hero](../README.md)

Play the careers of **Guitar Hero**, **Guitar Hero II**, **Guitar Hero III**, **World Tour**, **Metallica**, **Guitar Hero 5** and **Warriors of Rock**, and of the first **Rock Band**, in Stage Tour, with your own copies of the songs. **Stage Hero comes with no songs**, and cannot help you to download any.

## What you need

- **The songs, made from discs you own**, as Clone Hero songs. That is one folder for each song, with these files in it:

  | File | What it is |
  |---|---|
  | `song.ini` | The title, the artist and so on |
  | `notes.mid` or `notes.chart` | The notes, for every difficulty from Easy to Expert |
  | `song.ogg`, `guitar.ogg` and so on | The sound. `.mp3`, `.wav` and `.flac` work too |

- **All songs of at least one career.** Bonus songs and downloads are not needed, and do no harm.

  | Career | Songs |
  |---|---|
  | Guitar Hero | 30 |
  | Guitar Hero II | the 48 of the Xbox 360, or the 40 of the PlayStation 2, each in its own order |
  | Guitar Hero III | 42 |
  | Guitar Hero World Tour | 84, or 86 with the guitar duels of Zakk Wylde and Ted Nugent |
  | Guitar Hero: Metallica | 49, or 52 with the three of its bonus stage: Broken, Beat & Scarred, Cyanide and My Apocalypse |
  | Guitar Hero 5 | 85 |
  | Guitar Hero: Warriors of Rock | 93. The seven parts of 2112 are songs of their own |
  | Rock Band | 45, or 58 with the bonus songs |

- **The Own Songs version of Stage Hero.** That is the zip that ends with `-own-songs.zip` in the [downloads](https://github.com/Dipstix/StageHero/releases), the optional file on [Nexus Mods](https://www.nexusmods.com/stagetour/mods/33), or the package [Stage Hero Own Songs](https://thunderstore.io/c/stage-tour/p/Stix/Stage_Hero_Own_Songs/) on Thunderstore. It also has everything in the normal one. You need no other mod to add the songs.

## Already have your own Clone Hero charts?

Then they work here too, and you can skip the discs and go straight to [Set up](#set-up). It does not matter which program made them, as long as:

- they are the songs of one of these eight games, and **all songs of at least one career** are there. Other songs do no harm, but do not get a career. More copies of a song do no harm either: Stage Hero takes one that has every difficulty and, for a boss, the boss's part too;
- each song is a folder with `song.ini`, `notes.mid` or `notes.chart`, and the sound. A `.sng` file, a zip or Opus sound cannot be read yet;
- each song has notes for every difficulty. Many charts by fans only have Expert;
- the titles and artists are the original ones.

Not sure? Just try it. The note in your songs folder says what is missing, see [A career is not there?](#a-career-is-not-there)

## Make the songs from your own discs

Use only discs that you own, and keep the songs to yourself. Whether you may copy your own discs depends on the country you live in.

The **PlayStation 2** discs are the easiest, because a normal DVD drive in a PC can read them. You need two free programs, which are not part of Stage Hero: [ImgBurn](https://www.imgburn.com), and the [Onyx Music Game Toolkit](https://github.com/mtolly/onyx/releases).

1. **Copy the disc to your PC.** Put it in the drive, open ImgBurn and choose **Create image file from disc**. That makes an `.iso` file.
2. **Open the `.iso` in Onyx.** It lists the songs on the disc.
3. **Choose Ogg Vorbis** for the sound, under **Edit > Preferences**. Stage Hero cannot read Opus.
4. **Convert the songs to Clone Hero, as folders** and not as `.sng` or zip files. Try one song first: put it in `Guitar Hero Songs` as in [Set up](#set-up), start the game, and look in the note there. It should no longer be in the list of missing songs. The career itself needs all of its songs.
5. **Leave the titles and artists as they are.** Stage Hero knows the songs by them.

- **Xbox 360:** Onyx can read Guitar Hero II and III for the Xbox 360 too, but a normal PC drive cannot read those discs.
- **PlayStation 3, Wii and PC:** the [manual of Onyx](https://onyxite.org/toolkit/readme.html) does not list discs of Guitar Hero I, II or III for these.
- **The bosses of Guitar Hero III** play the second guitar part of their song, so their notes need that part too, on every difficulty. The songs of the career have it. The longer versions that were sold as extras usually do not. If there is a bass part too, the boss still plays the rhythm guitar. Your own part needs Stage Power phrases, because those give you your attacks.

These steps follow the manual of Onyx. We have not tried them with a disc ourselves yet. Does something not work? [Tell us](https://github.com/Dipstix/StageHero/issues), but never add songs or files from a disc.

## Set up

1. Install the zip as in [the four steps](../README.md#install). Is the normal Stage Hero there already? Choose **Replace**. With a mod manager, install Stage Hero Own Songs and remove the normal one. Your progress is kept.
2. Start the game once and close it. There is now a folder `Guitar Hero Songs` next to `StageTour.exe`.
3. Copy your songs into it. You can copy the whole folder of a game, with folders such as `Quickplay` and `Bonus` in it. For example:

   ```
   STAGE TOUR
   ├─ StageTour.exe
   └─ Guitar Hero Songs
      ├─ Guitar Hero II
      └─ Guitar Hero III
         ├─ Bonus
         └─ Quickplay
            └─ (a folder for each song)
               ├─ song.ini
               ├─ notes.mid (or notes.chart)
               └─ song.ogg
   ```

   The folder of a song can be up to four folders deep.
4. Start the game and open **Stage Hero**. Your careers are on its first page.

**Are your songs somewhere else already?** Leave them there, and let the game find them:

1. Open **Stage Hero**, strum to **Options**, and choose **Your songs**.
2. Choose **Find my songs**. It looks through the drives of your PC and lists every folder with songs for the careers. That can take a few minutes on a big or slow drive. Green stops it, and keeps what it has found.
3. Press **green** on a folder to add it. On the right you see how many songs of each career you have now.
4. Start the game again. Careers that are complete are on the first page.

You can also copy a folder in File Explorer (right-click it, **Copy as path**), and choose **Add a folder that I copied**. You can have several folders. **Yellow** takes one out of the list, and never deletes anything.

## A career is not there?

Open `READ ME - your songs.txt` in `Guitar Hero Songs`. Each time the game starts, Stage Hero writes in it what it found, and which songs are missing or cannot be read. If you use only folders of your own, look for the same in `BepInEx\LogOutput.log`. How many songs of each career are there is also on the page **Your songs** in the options.

- **The songs are missing, but you do have them.** Stage Hero knows a song by its title and artist in `song.ini`, or by the `unlock_id` that some copies have. It should not matter which tool made them, but the title and artist have to be the original ones. For the bosses of Guitar Hero III the title is enough.
- **A song cannot be read, or has no guitar part for every difficulty.** Then its chart is damaged or not a whole one. Add a copy with Easy, Medium, Hard and Expert. The other one can stay. For a boss, the copy also needs the boss's part, which is the rhythm guitar, and Stage Power phrases for you.
- **Nothing is found at all.** Check that each song is a folder and not a zip.

## Play

The tiers and songs are in the order of the originals. To go on, pass this many songs of a tier:

| Career | Easy | Medium | Hard and Expert | Then |
|---|---|---|---|---|
| Guitar Hero, 6 tiers | 3 | 4 | 5 | the next tier |
| Guitar Hero II, 8 tiers | 3 | 4 | all | the next tier, and an encore as an extra |
| Guitar Hero III, 8 tiers | 3 | 3 | 4 | the next tier, and an encore as an extra. In tiers 2 and 5 a boss comes first, and the last tier ends with one |
| World Tour, 18 or 19 tiers | about three quarters | the same | the same | the next tier, and an encore as an extra |
| Metallica, 8 or 9 tiers | about three quarters | the same | the same | the same |
| Guitar Hero 5, 14 tiers | about three quarters | the same | the same | the same |
| Warriors of Rock, 11 tiers | about three quarters | the same | the same | the same |
| Rock Band, 9 or 10 tiers | about three quarters | the same | the same | the same |

You never have to play an encore to go on. Only the very last one ends a career, if that has no boss at the end. It pays more, and the crowd would love it.

The first two games left out their last tier or the encores on Easy. Here you can play everything on every difficulty.

Rock Band has the order of its solo tour for guitar. Its shorter versions for singers do not count as songs of the career.

The guitar duels of World Tour are normal songs here, in a tier of their own at the end. The characters of Warriors of Rock and their powers are not in it.

### The bosses of Guitar Hero III

![Jon Protello, Count Chopula and Hal Fyre on stage](images/gh-bosses.jpg)

- **There are three:** Jon Protello, the half amplifier, half television prototype. Count Chopula, who has practised for eight hundred years. And Hal Fyre, your manager, who hopes that you never read the contract. These characters are our own, so your song files may still have the names of the original guitarists. You see them on stage unless venues are off in the game's settings.
- **Bosses are guitar battles.** They play their half of the song on a second highway. Finish a battle phrase to get an attack, and tilt your guitar or press the Stage Power button to send off the newest one. Attacks do the most while the boss has many notes to play. Empty their rock meter before the time at the top runs out.

![A guitar battle against Hal Fyre: your highway is on the left and theirs on the right, each with its own rock meter and attacks, and the time you have left is between them](images/gh-battle.jpg)

- The fuller your own rock meter at the end, the more stars you get. The percentage in the results is of the notes you came to, not of the whole song.
- Beat Hal Fyre in the last tier, and the song jumps to its last part. You play that alone, and you cannot fail any more. The win already counts.
- After four lost battles against Jon Protello or Count Chopula you can skip them: hold orange and press green on the career page. The losses are counted for each difficulty, and forgotten when you close the game. You can come back and beat them later.

## Achievements

Each career brings its own: 5 for Guitar Hero, 27 for Guitar Hero II and 24 for Guitar Hero III. The other careers have none of their own yet. They are on the **Achievements** page of Stage Hero, below the others.

- **You may remember most of them.** Guitar Hero II and III had achievements on the Xbox 360, and those for one player are back with the same names and goals: the 100K Club, Guitarmaggedon, Gold Streaker, Who Needs the Power. A few have a new name, and those of the first game are new, because it had none.
- Passed songs, stars, tiers and bosses from before count. Points, streaks and failed songs count from version 0.13.0 on.
- A streak or a score counts when you pass the song, in the career of that game.
- Finish a career on Expert, and you have those for the easier ones too. Only **Solo Career** wants all four.

## Good to know

- **Everybody is heard.** From World Tour on, the games have their drums in up to four files, such as `drums_1.ogg`. Stage Hero plays them together. That takes a moment while the song loads.
- **The band plays along.** Your song files say when there is singing, drums and bass, so the singer sings, and the drummer and the bassist play when their part does. Without a drum part in the files the drummer keeps the beat. It is close, not exact, and only for venues that are on.
- Your songs are only read. Nothing is copied or changed.
- Your progress is in `%APPDATA%\StageHero`, in a file for each career, such as `guitar-hero-3.json`. It belongs to the place of a song in the career, so you can move or rename your folders. To start again, close the game and delete that file and the one with `.bak` after its name.
- Stay on a song in a list to hear part of it. If its folder has a file called `preview`, such as `preview.mp3`, you hear that. Otherwise the song plays from the `preview_start_time` in `song.ini`, or from a third of the way in.
- The songs of the careers are also in the game's own song list. There, too, they do not count for scores, achievements or the game's statistics.
- Another mod that adds songs can stay, also if it reads the same folder. The game's own song list then shows the copy of that mod, and the careers play the one of Stage Hero. A song that is in two of your folders, such as one from two games, is still there twice, because the other mod adds both.

*Guitar Hero is a trademark of its owner, who has nothing to do with this mod.*
