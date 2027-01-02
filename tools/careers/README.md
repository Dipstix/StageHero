# Careers of other games

A career for the player's own songs is one file in `src/StageHero/Careers/GuitarHero`, such as `guitar-hero-metallica.json`. It has the tiers, their songs in the order of the original, and our own lines about them. No other code is needed. `GhCareerFile` reads it, and `GhCareer.All` is the list of them.

- `code` is what the places of its songs begin with. Progress is saved by place, so the code, the order of the songs and the name of the file never change after a release.
- `game` is what `icon` says in the `song.ini` of songs from that game. Of two copies of a song, that one comes first.
- A song is `Title | Artist`. Small differences in the spelling do not matter. If people name different artists, write them all: `Title | One / Another`.
- `partToGoOn` is how much of the songs of a tier opens the next one. The encore does not count, and nobody has to play it.
- `venue` is the number of a venue in Stage Tour, from 1 to 7.
- `isBonus` is for tiers that only some versions of the game had. They come last. Without their songs, the career ends before them.

There are no songs in this repo, and no names or faces of real people on stage.

## Check the songs

```
dotnet run --project tools/careers -- "C:\My songs" Metallica
```

It reads the songs in the same way as the mod, and says which are missing or cannot be played, which are there more than once, and which have no recording of the guitar alone. Nothing is changed. Without the second part it looks at all careers.
