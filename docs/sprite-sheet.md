# The sprite sheets

`tools/sprite-sheet.py` puts the game's sprites, with the palette, on two PNGs that can be edited in a paint program. It then puts the edited sprites back in the game. It needs Python with Pillow.

| To do this | Run |
|---|---|
| Make the sheets | `python tools/sprite-sheet.py create` |
| See what has been edited, and what is wrong | `python tools/sprite-sheet.py check` |
| Put the edited sprites in the game | `python tools/sprite-sheet.py apply` |

The sheets go in `sprite-sheet/`, which git ignores:

| Sheet | What is on it |
|---|---|
| `sprite-sheet-entities.png` | The players, the family, the robots and everything else on the playfield. A new sprite goes here |
| `sprite-sheet-letters.png` | The letters, the logos and the main menu's picture |

Each has a map beside it with the same name, ending in `.json`, from the sheet back to the game's sprites. Keep them together.

Each command works on both sheets. Add `entities` or `letters` to use one only, such as `python tools/sprite-sheet.py create entities`.

A new sheet never destroys an edited one: the old sheet is renamed and kept.

## The palette

At the top of each sheet is one block of plain colours that touch each other, with nothing else in it. Copy the whole rectangle to a paint program and pick colours from it. Each colour is a square of 32 x 32 pixels, 8 to a row. The key under the block names them in the same order. Spare squares at the end are the transparent colour.

## Editing a sheet

- Every sprite is at its real size, one pixel for one pixel, so zoom in. Its cyan border is just **outside** the sprite, so copy what is inside the border.
- Paint inside the borders only. Do not move anything, and do not resize or crop a sheet.
- Dark grey (56, 56, 56) means transparent. Erasing to real transparency works too. Black is a colour, not transparent.
- Turn off smoothing (anti-aliasing) in the paint program, and save as PNG.
- Use the colours of the palette. **A colour that says CYCLES keeps changing colour in the game**, and its own colour is never seen. To keep a part cycling, keep its colour exactly.
- Grey (128, 128, 128) is only for the Berzerk robot and the EvilOtto, which the game draws in one colour of its own.
- Changing the palette on the sheet does nothing.
- A sprite cannot change size, and a new sprite cannot be added, on the sheet.

## Putting the sprites back, step by step

This is written so that any AI, or a person, can follow it.

1. Make sure each edited sheet is in `sprite-sheet/` under its own name, with its map beside it. For a sheet anywhere else, give its path, and its map if that is not beside it: `python tools/sprite-sheet.py check --file path/to/sheet.png --map sprite-sheet/sprite-sheet-entities.json`
2. Run `check`. It lists each edited sprite as `EDITED` and each thing that is wrong as `PROBLEM`. It changes nothing.
3. If there is a `PROBLEM`, tell the author what it says. Do not use `--allow-new-colours` or `--overwrite-newer` unless the author says so.
4. Check that the `EDITED` sprites are the ones the author meant to change.
5. Run `apply`. Only the edited sprites are written. If anything is wrong, none are. The old ones are copied to `sprite-sheet/backup-...` first.
6. Build the game, and look at the sprites on the SPRITE TEST page ([developer tools](developer-tools.md)).

`--only Grunt_1 Grunt_2` works on those sprites and leaves the rest.

Do not run `create` between the author's edits and `apply`: the edits would be on the old, renamed sheet.

## The map

Each line of `sprites` in the JSON file is one sprite. This is enough to copy a sprite without the tool:

```json
{"name": "Grunt_1", "file": "src/Robotron2084/Content/Sprites/Grunt_1.png", "x": 633, "y": 838, "width": 10, "height": 13, "sha256": "..."}
```

`x` and `y` are the top left pixel of the sprite itself, inside its border. `sha256` is of the sprite's pixels when the sheet was made, or last applied, and is how the tool knows what has been edited.
