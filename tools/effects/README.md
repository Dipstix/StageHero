# The effects

Everything that the graphics card draws in a way of our own, such as the moving lanes, is an effect (a shader). They are written by us, in `Assets`. A game can only load them after the Unity editor has compiled them, and they go into the mod as one small file: `src/StageHero/Look/Effects.bundle`. You only need this folder if you want to change an effect.

1. Install Unity 6000.3.31f1 with the Unity Hub. Stage Tour uses 6000.3 too, and an editor of another line makes a file that the game cannot read.
2. Run `UNITY='C:/.../Editor/Unity.exe' tools/effects/build.sh`. It says for each effect whether it is fine, and copies the file to the mod.
3. Build the mod.

To see a picture behind a page without the game, `Assets/Editor/PicturePreview.cs` draws it to a file. It says at the top how to use it.

In the mod, `Effects.Make("Lanes/Deep")` gives a material with the effect `StageHero/Lanes/Deep`, or nothing if the graphics card or the game cannot show it.

## What is where

- `Assets/Lanes`: worlds under the lane. Each is a flat shape on the lane, and the effect finds out for every point of the screen what can be seen below it.
- `Assets/Notes`: notes with a shape and light of their own. The game still says where they are. The three kinds must be told apart at a glance, also at the far end, in a grey picture and in Stage Power: full of its colour with a small dark middle to strum, small and high with a white light without one, and a thin black plate with a line and a cross to tap.
- `Assets/Hits`: what happens at a fret when a note is hit.
- `Assets/Power`: Stage Power. One look can have several parts, such as the walls and the sparks.
- `Assets/Guitars`: what is alive on the guitars of the bosses. `Skin` lies on the guitar, `Air` is around it, and `Body` is the guitar itself in the shop, where the game has no lamps.
- `Assets/Pictures`: the paintings behind the pages and in the story, which move in depth.
- `Assets/Shop`: the plain highway, the plain notes and the dark hall in the window of the shop.
- `Assets/Shared`: what they all use. `Stage.hlsl` has what the mod tells the effects about the song (see `StageMood` in the mod). `World.hlsl` has what a world below the lane is built from: a look into it that can be tilted, boxes, lines, and letters made of neon tubes.

The shapes come from `EffectShape` in the mod.

## Test pictures

`tools/effects/preview.sh` draws effects to picture files without the game, from the same place and with the same light. Write one line for each picture in a file:

```
C:/pictures/one.png lane=Deep notes=Storm hits=Storm time=12.5 streak=0.8
C:/pictures/two.png lane=Deep notes=Storm hits=Storm power=BlueFire time=15 streak=1 on=0.4
```

`time` is where the song is and `on` for how long Stage Power has been on, both in seconds. `calm=1` is for the player who does not want pulses, and `simple=1` for a slow computer. `dark=0.68` takes that much of its light from the lane, as for 60% in the options. `shop=1` draws the window of the shop, `notes=Plain` the plain notes in it, and `cost=1` says how long the graphics card needs. `cam=2.8,-4.2,22,40` puts the camera somewhere else (up, ahead, how far it looks down, its angle), `speed=10` lets the notes come slower and closer together, and `kind=HOPO` (or `Tap`, or `Default`) makes them all of one kind. `guitar=fyre turn=30` draws a guitar from the folder in `EFFECT_GUITARS`. Then run `UNITY='C:/.../Editor/Unity.exe' EFFECT_SHOTS=C:/pictures/list.txt tools/effects/preview.sh`.

`put=1.5:Default:02;4:HOPO:1;7:Tap:o` puts these notes on the lane and no others: how far away they are, how they are played, and the frets from 0 to 4, or `o` for an open note. `phrase=1` gives open notes the colour of a phrase that fills Stage Power.

## Rules for every effect

- The player reads the notes. Where they travel the lane is at most 65 of 255 bright on average, and nothing looks like a note or a beat line. Bright things belong to the depth and the edges (`UnderNotes`).
- Never more than three flashes a second. With `_Calm` there are no pulses and no flashes, and everything is slow.
- All of them together have to take less than a millisecond for a frame in 1920 x 1080 on a fast graphics card. `_Simple` is for less work on a slow one.
- Everything is written by us, also the noise.
