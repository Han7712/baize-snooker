# Club room model

Run from this folder. Blender 5.3, metres, Z up in Blender and Y up in the game.

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-exit-code 1 -P club.py
python3 match.py
```

`club.py` collects solids from `cabinet.py`, `architecture.py`, `room.py` and `finishing.py`, then hands over to `bake.py`. Add `-- --fast` for a quick, noisier pass. Copy the resulting `Club.glb` to `../../Game/Art/` and re-import.

| Vertex data | Meaning |
|---|---|
| COLOR_0 rgb | Path-traced light from wall lamps, table lamps and cove strips, stored as sqrt(value / 4) |
| COLOR_0 a | Path-traced light from the canopy over the table, stored as sqrt(value / 3) |
| TEXCOORD_0 | Direction most of that light comes from, octahedral |
| TEXCOORD_1 | Grain axis plus a random offset per piece of timber, and edge wear. For prints: 4 + u, v |

- Pocket and cushion sizes are read from `Game/Core/Table.cs`. Sizes of the scoreboard, pictures and sofas are in `parts.json`; check them with the parts-first-3d script.
- Meshes are split by wall, floor, ceiling, canopy and table so that the camera only draws what it can see.
- Points buried inside another solid receive no light. They are filled from their neighbours, and triangles that are wholly buried are dropped.
