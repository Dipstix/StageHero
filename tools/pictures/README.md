# The paintings

Behind each scene of the story and behind the pages is a painting of our own. The mod does not show it flat: near things move more than far ones when the camera moves, lamps flicker, haze drifts, and the light of the signal is as strong as it is in the story. For that it needs three pictures of the same place.

## What to paint

For each painting three files of the same size, 2560 x 1440 or larger and always 16:9:

| File | What it is |
|---|---|
| `<name>.color.png` | The painting itself, without dust or a dark border. The mod adds those |
| `<name>.depth.png` | How near everything is: white is nearest, black is farthest. 16 bits if you can. Hard edges where one thing is in front of another, no blur and no antialiasing |
| `<name>.mask.png` | What lives, on black. Red: lamps, screens and fire, which flicker. Green: haze and beams, which drift. Blue: the light of the signal, which gets weaker and stronger with the story. Soft edges are fine |

Two more are welcome, but nothing needs them:

| File | What it is |
|---|---|
| `<name>.behind.color.png` | The same place, camera, size and light, without the near things and without the light of the signal. The mod then shows this behind them, and paints nothing itself |
| `<name>.behind.depth.png` | How near everything is in that one, with the same black and white as in the first depth: the same grey is the same distance |

The names are `last-signal`, `backstage`, `guitar-hero-1`, `guitar-hero-2`, `guitar-hero-3`, and `story-0` to `story-7` for the scenes in the order of `src/StageHero/Careers/LastSignalScenes.cs`.

- **The edge.** The camera never shows more than about 96 percent, and goes as close as 80 percent. Nothing important in the outer 5 percent, except in the middle of a page's side.
- **Near things.** They slide up to 5 percent of the width over what is behind them. The mod paints what comes out from there: it goes on with the lines, the grain and the light around it. That works best where the ground behind is not too busy. A fence, a net or loose hair in front of something bright is hard.
- **The foot of a thing.** Where something stands on the ground, both need the same depth at that place. If a sign is one flat grey that is nearer than the ground at its foot, it slides over the ground when the camera moves.
- **The outline** of a thing may reach over the edge of its depth, up to about 8 pixels at a width of 2560, and loose strokes up to 22.
- **The signal** should be at one distance, or in front of everything it crosses. Where it lies on several, it breaks at each edge when the camera moves. In the depth only its bars should be near, or a band that is not more than 60 pixels wider. Paint it as bright as it ever gets. The mod dims it.
- **Room for words in a scene.** The black bars of a film cover the upper 7 and the lower 10 percent. The captions are at the lower left: from the left edge to 85 percent of the width, and from 60 to 90 percent of the height. After the last line that whole strip is covered over the full width. Keep it dark and without small detail. At the upper left, up to 45 percent of the width and 18 percent of the height, is the title. What the scene is about belongs in the middle and on the right, between 10 and 60 percent of the height.
- **Room for lists on a page.** They cover almost everything between 5 and 95 percent of the width and 10 and 86 percent of the height, and are nearly solid. But when a page opens the painting is there alone for a moment, and after 12 seconds without a button the lists step back. So a page needs big shapes and a mood that work at the edges, and may have something to look at in the middle too. The title is at the upper left, and words at the upper right and along the bottom. They get a dark ground of their own.

## Put it in the mod

```
uv run --with numpy,pillow,scipy,numba python tools/pictures/pack.py <folder with the paintings> <folder for the files> [names]
```

It takes about a minute for each, and makes five small files, together under 1 MB. They are two layers that the mod moves over each other, each slowly bent by a depth of its own, so nothing tears and no edge has a strip around it:

| File | What it is |
|---|---|
| `<name>.color.jpg` | The painting |
| `<name>.cut.png` | The layer in front, cut out at full size with soft edges, outlines and all |
| `<name>.behind.jpg` | The layer behind it: the painting without what is near |
| `<name>.depth.png` | Red: the depth of the front layer. Green: that of the other. Blue: where the painting behind is needed |
| `<name>.mask.jpg` | The mask, smaller |

Look at `.behind.jpg` and `.cut.png` if an edge does not look right. They belong in `src/StageHero/Backdrops/Paintings/Core`, and those of Guitar Hero in `.../GuitarHero`. The core mod leaves the last ones out. A painting that is not there is no problem: that page has the game's own picture.

To try them without that, build the mod with `-p:Paintings=C:\Folder\` (with the last backslash).

## The camera

- On a page it goes slowly from one view to another and back: `From` and `To` in `src/StageHero/Backdrops/Gallery.cs`.
- A scene has a list of shots, one or more for each line, in `src/StageHero/Backdrops/SceneDirections.cs`.
- A view is the middle of what the camera sees, from the left and from the top, and how much of the width: `(0.52, 0.48, 0.88)` is a little to the right, a little up and closer. The tests check that no view goes past the edge.
- `Parallax`, `Flicker`, `Haze`, `Dust`, `Glow` and `Light` of a painting say how much it does of each. `HasSignal` is for one with the signal in it: its page then leaves out the row of bars next to the title.

To see a view without the game, use `tools/effects/Assets/Editor/PicturePreview.cs`.
