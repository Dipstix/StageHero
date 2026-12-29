# The bosses

Each boss is a Python script that builds the character in [Blender](https://www.blender.org) 5.2, out of simple shapes and clay. Nothing is taken from a game, and none of them is a real person.

```
blender --background --factory-startup --python tools/characters/build.py -- <character> <skeleton.json> <output folder> [--final] [--no-pictures]
```

- `<character>-set` makes what the character brings on stage, such as `keith-set`.
- Without `--final` it only makes five pictures.
- With it you also get what goes into `src/StageHero/Figures/Models`: a `.figure` file with the shape, and five pictures for the game's own material.
- `skeleton.json` says where the bones of the game's performers are at rest. It is measured in the running game and is not in this repository, because it comes from Stage Tour.

| File | What is in it |
|---|---|
| `keith.py`, `kickflip.py`, `lorraine.py`, `foreman.py`, `choirmaster.py`, `goldie.py`, `headliner.py` | The bosses of The Last Signal, in `Models/Core` |
| `protello.py`, `chopula.py`, `fyre.py` | The bosses of the Guitar Hero III career, in `Models/GuitarHero`. The core mod leaves these out |
| `guitars.py` | Their guitars, and where those are on the instrument that the game's performer holds |
| `sets.py` | What they bring on stage |
| `kit.py` | Shapes, and which bones move them |
| `surface.py` | Materials |
| `clothes.py`, `people.py` | Sleeves, boots, hands, faces and hair |
| `sculpt.py` | Soft clay: shapes that melt together, folds, and color that is painted on |
| `hairs.py` | Hair in locks and ringlets |
| `export.py` | Turns the materials into pictures, and writes the shape by how each point lies from its bones. So one figure fits every body that the game has |
