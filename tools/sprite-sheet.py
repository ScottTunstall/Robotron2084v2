#!/usr/bin/env python3
"""Puts the game's sprites on big PNGs to edit in a paint program, and puts the edited sprites back in the game.

    python tools/sprite-sheet.py create      makes the two sheets, each a PNG with a JSON map beside it
    python tools/sprite-sheet.py check       says which sprites have been edited, and what is wrong. It changes nothing
    python tools/sprite-sheet.py apply       copies the edited sprites over the game's own PNGs

There are two sheets, in the folder sprite-sheet. Give a name after the command to use one of them only:

    entities    sprite-sheet-entities.png: the players, the family, the robots and everything else on the playfield
    letters     sprite-sheet-letters.png: the letters, the logos and the main menu's picture

Run it from anywhere. Always run check before apply, and build the game after apply. docs/sprite-sheet.md explains it all.

Between them the sheets hold every PNG in src/Robotron2084/Content/Sprites at its real size, one sheet pixel for each sprite
pixel. Each has a border one pixel thick just outside it. The JSON map gives the box of each sprite inside its border. apply
reads the map, so nothing on a sheet may be moved and a sheet may not be resized or cropped.

A sprite is replaced only if it was edited on a sheet. If one sprite has a problem, nothing at all is written.
"""
import argparse
import datetime
import hashlib
import json
import pathlib
import re
import shutil
import sys

from PIL import Image, ImageDraw, ImageFont

ROOT = pathlib.Path(__file__).resolve().parents[1]
SPRITES = ROOT / "src/Robotron2084/Content/Sprites"
PALETTE = ROOT / "docs/images/sprite-palette.gpl"
SHEETS = ROOT / "sprite-sheet"
MAP_VERSION = 1

# The sprites whose names start with these are on the letters sheet. Every other sprite, a new one too, is on the entities sheet.
LETTER_SHEET_NAMES = ("Font_", "MainMenuRobot", "Title_", "WilliamsLogo")
SHEET_TITLES = {"entities": "GAME ENTITIES", "letters": "LETTERS AND LOGOS"}

# None of the colours the sheet itself uses may be in a sprite: create checks it.
BORDER_COLOUR = (0, 255, 255)
TRANSPARENT_COLOUR = (56, 56, 56)
PAGE_COLOUR = (20, 20, 20)
TEXT_COLOUR = (255, 255, 255)
CLEAR = (0, 0, 0, 0)

SHEET_WIDTH = 1200
MARGIN = 10
CELL_GAP = 6
GROUP_GAP = 24
ROW_GAP = 16
SWATCH_SIZE = 32
SWATCHES_PER_ROW = 8
KEY_SWATCH_SIZE = 12
KEY_ROWS = 8

# A picture with more colours than this is artwork, not a sprite, so its colours are left out of the palette.
MOST_SPRITE_COLOURS = 16

# The game draws these sprites in one colour of its own choosing, and finds them by this marker.
ONE_COLOUR_MARKER = (128, 128, 128)

# What the player sees where a sprite is painted in a cycling entry's marker colour (PaletteAnimator).
CYCLING_ENTRIES = {
    10: "CYCLES: laser flash, white then a random colour",
    11: "CYCLES: green, red, blue",
    12: "CYCLES: long fade from blue through bright colours to red and black",
    13: "CYCLES: green, yellow, red, purple, white, slowly",
    14: "CYCLES: blue, purple, red, very fast",
    15: "CYCLES: red, gold",
}

INSTRUCTIONS = [
    "This file maps the sheet named in sheetFile back to the game's sprites. Do not edit it by hand.",
    "To put edited sprites in the game: run 'python tools/sprite-sheet.py check', then 'python tools/sprite-sheet.py apply', then build the game.",
    "x, y, width and height are the box of the sprite itself, in sheet pixels from the top left. The border is just outside the box.",
    "Inside a box, transparentColour and fully transparent pixels both mean a transparent pixel.",
    "paletteBox is the block of plain colours: x, y, width, height. It is only there to copy colours from.",
    "sha256 is of the sprite's pixels when the sheet was made: it shows which sprites have been edited since.",
]


class SheetError(Exception):
    """Something that stops the whole job, with a message for whoever runs it."""


# ---- Sprites and colours ---------------------------------------------------------------------------------------------

def read_sprite(path):
    """Returns the PNG as RGBA, with every fully transparent pixel the same."""
    with Image.open(path) as source:
        return clear_transparent(source.convert("RGBA"))


def clear_transparent(image, also=None):
    """Returns a copy with every fully transparent pixel, and every pixel of the colour 'also', made (0, 0, 0, 0)."""
    pixels = bytearray(image.tobytes())
    for i in range(0, len(pixels), 4):
        if pixels[i + 3] == 0 or (pixels[i + 3] == 255 and tuple(pixels[i:i + 3]) == also):
            pixels[i:i + 4] = bytes(CLEAR)
    return Image.frombytes("RGBA", image.size, bytes(pixels))


def hash_pixels(image):
    return hashlib.sha256(f"{image.width}x{image.height}:".encode() + image.tobytes()).hexdigest()


def get_colours(image):
    """Returns the colours of the pixels that can be seen."""
    data = image.tobytes()
    return {tuple(data[i:i + 3]) for i in range(0, len(data), 4) if data[i + 3]}


def natural_key(name):
    """Sorts Grunt_2 before Grunt_10."""
    return [(0, int(part), "") if part.isdigit() else (1, 0, part.lower()) for part in re.split(r"(\d+)", name) if part]


def read_palette():
    """Returns (colour, name) for each entry of the game's palette, in order."""
    entries = []
    for line in PALETTE.read_text(encoding="utf-8").splitlines():
        match = re.match(r"\s*(\d+)\s+(\d+)\s+(\d+)\s", line)
        if match:
            index = len(entries)
            name = f"Entry {index}  {CYCLING_ENTRIES[index]}" if index in CYCLING_ENTRIES else f"Entry {index}"
            entries.append((tuple(int(match[i]) for i in (1, 2, 3)), name))
    return entries


def find_other_colours(sprites, palette):
    """Returns (colour, which sprites use it) for each sprite colour that is not in the game's palette."""
    known = {colour for colour, _ in palette}
    users = {}
    for name, image in sprites.items():
        colours = get_colours(image)
        if len(colours) > MOST_SPRITE_COLOURS:
            continue
        for colour in colours - known:
            users.setdefault(colour, set()).add(name.split("_")[0])
    return [(colour, ", ".join(sorted(names))) for colour, names in sorted(users.items())]


# ---- Making the sheet ------------------------------------------------------------------------------------------------

def group_sprites(names):
    """Returns {group: names}. Sprites whose names differ only after the last underscore are a group, such as Grunt."""
    groups = {}
    for name in sorted(names, key=natural_key):
        groups.setdefault(name.rpartition("_")[0] or name, []).append(name)
    return groups


class Sheet:
    """Lays the sprites and the palette out, then draws them."""

    def __init__(self):
        self.font = ImageFont.load_default_imagefont()
        self.text_height = self.font.getbbox("Ay")[3]
        self.texts = []  # (x, y, text)
        self.boxes = []  # (x, y, width, height, image or colour)
        self.y = MARGIN

    def text_width(self, text):
        return self.font.getbbox(text)[2]

    def add_text(self, x, y, text):
        self.texts.append((x, y, text))
        return self.text_width(text)

    def add_line(self, text):
        self.add_text(MARGIN, self.y, text)
        self.y += self.text_height + 3

    def add_palette(self, entries):
        """Adds the palette, and returns the box of its block of colours.

        The block is one rectangle of plain colours that touch each other, with nothing else in it, so that it can be copied to a
        paint program in one piece. The key under it names the colours, in the same order.
        """
        self.add_line(f"PALETTE.  Copy this block of plain colours to your paint program. Each colour is a square of {SWATCH_SIZE} x {SWATCH_SIZE} pixels.")
        colours = [colour for colour, _ in entries]
        colours += [TRANSPARENT_COLOUR] * (-len(colours) % SWATCHES_PER_ROW)
        rows = len(colours) // SWATCHES_PER_ROW
        block = Image.new("RGBA", (SWATCHES_PER_ROW * SWATCH_SIZE, rows * SWATCH_SIZE))
        for i, colour in enumerate(colours):
            x, y = i % SWATCHES_PER_ROW * SWATCH_SIZE, i // SWATCHES_PER_ROW * SWATCH_SIZE
            block.paste((*colour, 255), (x, y, x + SWATCH_SIZE, y + SWATCH_SIZE))
        box = [MARGIN + 1, self.y + 1, *block.size]
        self.boxes.append((*box, block))
        self.y += block.height + 2 + ROW_GAP

        self.add_line(f"KEY to the block, {SWATCHES_PER_ROW} colours to a row, left to right. A colour that CYCLES is never seen in the game: "
                      "whatever is painted in it keeps changing colour.")
        self.add_key(entries)
        return box

    def add_key(self, entries):
        """Adds a small swatch and a name for each (colour, name), in columns."""
        x, top = MARGIN, self.y
        for start in range(0, len(entries), KEY_ROWS):
            y, widest = top, 0
            for i, (colour, name) in enumerate(entries[start:start + KEY_ROWS], start):
                self.boxes.append((x + 1, y + 1, KEY_SWATCH_SIZE, KEY_SWATCH_SIZE, colour))
                text = f"row {i // SWATCHES_PER_ROW + 1}, {i % SWATCHES_PER_ROW + 1}:  {name}  ({colour[0]}, {colour[1]}, {colour[2]})"
                widest = max(widest, self.add_text(x + KEY_SWATCH_SIZE + 6, y + 2, text))
                y += KEY_SWATCH_SIZE + 5
            self.y = max(self.y, y)
            x += KEY_SWATCH_SIZE + 6 + widest + GROUP_GAP
        self.y += ROW_GAP

    def add_sprites(self, sprites):
        """Adds every sprite, in its group, and returns {name: (x, y)}, the place of each inside its border."""
        places = {}
        x, row_height = MARGIN, 0
        for group, names in group_sprites(sprites).items():
            title = f"{group}.png" if names == [group] else f"{group}_..."
            cells, width, height = self.lay_out_group(group, names, sprites)
            width = max(width, self.text_width(title))
            if x > MARGIN and x + width > SHEET_WIDTH - MARGIN:
                self.y += row_height + ROW_GAP
                x, row_height = MARGIN, 0
            self.add_text(x, self.y, title)
            top = self.y + self.text_height + 3
            for name, label, cell_x, cell_y in cells:
                image = sprites[name]
                places[name] = (x + cell_x + 1, top + cell_y + 1)
                self.boxes.append((*places[name], *image.size, image))
                self.add_text(x + cell_x, top + cell_y + image.height + 4, label)
            x += width + GROUP_GAP
            row_height = max(row_height, height + self.text_height + 3)
        self.y += row_height + MARGIN
        return places

    def lay_out_group(self, group, names, sprites):
        """Returns (name, label, x, y) for each sprite of a group, and the group's width and height."""
        cells, x, y, row_height, widest = [], 0, 0, 0, 0
        for name in names:
            label = "" if name == group and len(names) == 1 else name[len(group) + 1:] or "(no number)"
            width = max(sprites[name].width + 2, self.text_width(label) if label else 0)
            if x and x + width > SHEET_WIDTH - 2 * MARGIN:
                x, y, row_height = 0, y + row_height + CELL_GAP, 0
            cells.append((name, label, x, y))
            widest = max(widest, x + width)
            x += width + CELL_GAP
            row_height = max(row_height, sprites[name].height + 4 + (self.text_height if label else 0))
        return cells, widest, y + row_height

    def draw(self):
        width = max([SHEET_WIDTH] + [x + self.text_width(text) + MARGIN for x, _, text in self.texts])
        sheet = Image.new("RGBA", (width, self.y), (*PAGE_COLOUR, 255))
        draw = ImageDraw.Draw(sheet)
        for x, y, text in self.texts:
            mask = Image.new("1", (self.text_width(text) + 1, self.text_height + 1))
            ImageDraw.Draw(mask).text((0, 0), text, font=self.font, fill=1)
            sheet.paste((*TEXT_COLOUR, 255), (x, y), mask)
        for x, y, box_width, box_height, content in self.boxes:
            draw.rectangle((x - 1, y - 1, x + box_width, y + box_height), outline=(*BORDER_COLOUR, 255), fill=(*TRANSPARENT_COLOUR, 255))
            if isinstance(content, Image.Image):
                sheet.paste(content, (x, y), content)
            else:
                sheet.paste((*content, 255), (x, y, x + box_width, y + box_height))
        return sheet


def keep_if_edited(sheet_path, map_path, stamp):
    """Renames an old sheet that has edits on it, with its map, so that a new sheet never destroys them."""
    if not sheet_path.exists():
        return
    try:
        sheet_map = read_map(map_path)
        with Image.open(sheet_path) as source:
            if hash_pixels(source.convert("RGBA")) == sheet_map["sheetSha256"]:
                return
    except (SheetError, OSError):
        pass  # It cannot be shown to be unedited, so it is kept.
    for path in (sheet_path, map_path):
        if path.exists():
            kept = path.with_name(f"{path.stem}-kept-{stamp}{path.suffix}")
            path.rename(kept)
            print(f"The old sheet may have edits on it, so it is kept: {kept}")


def get_sheet_name(sprite_name):
    """Returns which sheet a sprite is on."""
    return "letters" if sprite_name.startswith(LETTER_SHEET_NAMES) else "entities"


def get_sheet_path(sheet_name):
    return SHEETS / f"sprite-sheet-{sheet_name}.png"


def create(arguments):
    sprites = {path.stem: read_sprite(path) for path in SPRITES.glob("*.png")}
    for name, image in sprites.items():
        clash = get_colours(image) & {BORDER_COLOUR, TRANSPARENT_COLOUR}
        if clash:
            raise SheetError(f"{name}.png uses {clash}, which the sheet needs for itself. Change that colour at the top of this tool.")

    stamp = f"{datetime.datetime.now():%Y%m%d-%H%M%S}"
    for sheet_name in get_sheet_names(arguments):
        on_sheet = {name: image for name, image in sprites.items() if get_sheet_name(name) == sheet_name}
        if not on_sheet:
            raise SheetError(f"There are no sprites for the {sheet_name} sheet in {SPRITES}.")
        create_sheet(sheet_name, on_sheet, stamp)
    return 0


def create_sheet(sheet_name, sprites, stamp):
    sheet_path = get_sheet_path(sheet_name)
    map_path = sheet_path.with_suffix(".json")
    sheet_id = f"{sheet_name}-{stamp}"

    palette = read_palette()
    others = find_other_colours(sprites, palette)

    sheet = Sheet()
    id_top = sheet.y
    id_text = f"ROBOTRON 2084 SPRITES: {SHEET_TITLES[sheet_name]}   sheet {sheet_id}"
    sheet.add_line(id_text)
    id_box = [MARGIN, id_top, sheet.text_width(id_text), sheet.text_height]
    sheet.add_line("Each sprite is inside its border, at its real size. Paint inside the borders only. Do not move anything, and do not resize or crop the sheet.")
    sheet.add_line("The words over each group and under each sprite make its file name: under Grunt_... the sprite 2 is Grunt_2.png.")
    sheet.add_line("To put the edited sprites in the game:  python tools/sprite-sheet.py check   then   python tools/sprite-sheet.py apply")
    sheet.y += ROW_GAP
    palette_box = sheet.add_palette([*palette, (TRANSPARENT_COLOUR, "TRANSPARENT: nothing there"),
                                     *((colour, f"used by {names}") for colour, names in others)])
    places = sheet.add_sprites(sprites)
    image = sheet.draw()

    sheet_map = {
        "instructions": INSTRUCTIONS,
        "version": MAP_VERSION,
        "sheetId": sheet_id,
        "sheetFile": sheet_path.name,
        "sheetWidth": image.width,
        "sheetHeight": image.height,
        "sheetSha256": hash_pixels(image),
        "spritesFolder": SPRITES.relative_to(ROOT).as_posix(),
        "borderColour": BORDER_COLOUR,
        "transparentColour": TRANSPARENT_COLOUR,
        "paletteBox": palette_box,
        "idBox": id_box,
        "idSha256": hash_pixels(crop(image, id_box)),
        "palette": [{"colour": colour, "name": name} for colour, name in palette]
                   + [{"colour": colour, "name": f"not in the palette; used by {names}"} for colour, names in others],
        "sprites": [{"name": name, "file": f"{SPRITES.relative_to(ROOT).as_posix()}/{name}.png",
                     "x": places[name][0], "y": places[name][1], "width": sprite.width, "height": sprite.height,
                     "sha256": hash_pixels(sprite)}
                    for name, sprite in sorted(sprites.items(), key=lambda item: natural_key(item[0]))],
    }
    sheet_path.parent.mkdir(parents=True, exist_ok=True)
    keep_if_edited(sheet_path, map_path, stamp)
    image.save(sheet_path)
    write_map(map_path, sheet_map)
    print(f"{sheet_path}: {len(sprites)} sprites, {image.width} x {image.height} pixels")
    print(f"{map_path}: the map back to the game's sprites. Keep it beside the sheet.")


# ---- Putting sprites back --------------------------------------------------------------------------------------------

def crop(image, box):
    x, y, width, height = box
    return image.crop((x, y, x + width, y + height))


def read_map(path):
    try:
        sheet_map = json.loads(path.read_text(encoding="utf-8"))
    except FileNotFoundError:
        raise SheetError(f"There is no map at {path}. It is made with the sheet; if the sheet was moved or renamed, give both with --file and --map.") from None
    except json.JSONDecodeError as error:
        raise SheetError(f"{path} is damaged: {error}") from None
    if sheet_map.get("version") != MAP_VERSION:
        raise SheetError(f"{path} is not a map this tool can read.")
    return sheet_map


def write_map(path, sheet_map):
    # One sprite to a line, so that a sprite is easy to find and a change is easy to see.
    lines = json.dumps({**sheet_map, "sprites": []}, indent=2)
    sprites = ",\n".join("    " + json.dumps(sprite) for sprite in sheet_map["sprites"])
    path.write_text(lines.replace('"sprites": []', f'"sprites": [\n{sprites}\n  ]') + "\n", encoding="utf-8")


def is_border_whole(sheet, sprite, border_colour):
    left, top = sprite["x"] - 1, sprite["y"] - 1
    right, bottom = sprite["x"] + sprite["width"], sprite["y"] + sprite["height"]
    points = [(x, y) for x in range(left, right + 1) for y in (top, bottom)] + [(x, y) for y in range(top, bottom + 1) for x in (left, right)]
    return all(sheet.getpixel(point) == (*border_colour, 255) for point in points)


def find_edits(sheet, sheet_map, only, allow_new_colours, overwrite_newer):
    """Returns the edited sprites as (map entry, new image, game image), and a line for each thing that is wrong."""
    palette = {tuple(entry["colour"]) for entry in sheet_map["palette"]} - {ONE_COLOUR_MARKER}
    border, transparent = tuple(sheet_map["borderColour"]), tuple(sheet_map["transparentColour"])
    edits, problems = [], []
    for sprite in sheet_map["sprites"]:
        name = sprite["name"]
        if only and name not in only:
            continue
        if not is_border_whole(sheet, sprite, border):
            problems.append(f"{name}: its border is damaged, so something was painted or pasted over the edge. The sprite must be "
                            f"{sprite['width']} x {sprite['height']} pixels at ({sprite['x']}, {sprite['y']}). Repair the border in {border}.")
            continue
        new = clear_transparent(crop(sheet, (sprite["x"], sprite["y"], sprite["width"], sprite["height"])), transparent)
        if hash_pixels(new) == sprite["sha256"]:
            continue

        path = ROOT / sprite["file"]
        if not path.exists():
            problems.append(f"{name}: it was edited, but the game no longer has {sprite['file']}.")
            continue
        game = read_sprite(path)
        if hash_pixels(new) == hash_pixels(game):
            continue
        if any(0 < alpha < 255 for alpha in new.getchannel("A").tobytes()):
            problems.append(f"{name}: some pixels are partly transparent. Turn off smoothing (anti-aliasing) in the paint program.")
        strange = get_colours(new) - palette - get_colours(game)
        if strange and not allow_new_colours:
            problems.append(f"{name}: colours that are not in the palette: {sorted(strange)[:6]}. Smoothing in the paint program does this. "
                            "If they are meant, use --allow-new-colours.")
        if hash_pixels(game) != sprite["sha256"] and not overwrite_newer:
            problems.append(f"{name}: the game's own sprite has changed since the sheet was made. Applying would lose that change. "
                            "If that is meant, use --overwrite-newer.")
        edits.append((sprite, new, game))
    return edits, problems


def open_sheet(sheet_path, map_path):
    """Returns the sheet and its map, once it is sure that they belong together."""
    if not sheet_path.exists():
        raise SheetError(f"There is no sheet at {sheet_path}. Make one with: python tools/sprite-sheet.py create")
    sheet_map = read_map(map_path)
    with Image.open(sheet_path) as source:
        sheet = source.convert("RGBA")

    size = (sheet_map["sheetWidth"], sheet_map["sheetHeight"])
    if sheet.size != size:
        raise SheetError(f"{sheet_path.name} is {sheet.width} x {sheet.height} pixels but was made {size[0]} x {size[1]}. It must not be resized or cropped.")
    if hash_pixels(crop(sheet, sheet_map["idBox"])) != sheet_map["idSha256"]:
        raise SheetError(f"{sheet_path.name} is not the sheet its map was made with, or its top line was painted over. The map is for sheet {sheet_map['sheetId']}.")
    return sheet, sheet_map


def find_sheets(arguments):
    """Returns (sheet path, map path) for each sheet to look at."""
    if arguments.file:
        sheet_path = arguments.file.resolve()
        return [(sheet_path, (arguments.map or sheet_path.with_suffix(".json")).resolve())]
    if arguments.map:
        raise SheetError("--map needs --file, to say which sheet it is the map of.")
    paths = [get_sheet_path(sheet_name) for sheet_name in get_sheet_names(arguments)]
    # With no sheet named, one of the two may be missing; open_sheet complains when there is none at all.
    existing = [path for path in paths if path.exists()] or paths[:1]
    return [(path, path.with_suffix(".json")) for path in existing]


def check_or_apply(arguments):
    sheets = [(map_path, *open_sheet(sheet_path, map_path)) for sheet_path, map_path in find_sheets(arguments)]
    only = set(arguments.only or [])
    unknown = only - {sprite["name"] for _, _, sheet_map in sheets for sprite in sheet_map["sprites"]}
    if unknown:
        raise SheetError(f"There is no sprite called {', '.join(sorted(unknown))} on the sheet. Names are like Grunt_2, with no .png.")

    edits, problems = [], []
    for _, sheet, sheet_map in sheets:
        found = find_edits(sheet, sheet_map, only, arguments.allow_new_colours, arguments.overwrite_newer)
        edits += found[0]
        problems += found[1]
    for sprite, new, game in edits:
        old_pixels, new_pixels = game.tobytes(), new.tobytes()
        changed = sum(old_pixels[i:i + 4] != new_pixels[i:i + 4] for i in range(0, len(new_pixels), 4))
        print(f"EDITED   {sprite['name']}: {changed} pixels differ from the game's")
    for problem in problems:
        print(f"PROBLEM  {problem}")
    if problems:
        print(f"Problems: {len(problems)}. So nothing {'was' if arguments.command == 'apply' else 'would be'} written. "
              "Fix them, or name the good sprites with --only.")
        return 1
    if not edits:
        print("No sprite has been edited.")
        return 0
    if arguments.command == "check":
        print(f"Sprites that would be replaced: {len(edits)}. Nothing has been changed yet.")
        return 0

    backup = SHEETS / f"backup-{datetime.datetime.now():%Y%m%d-%H%M%S-%f}"
    replace_sprites(edits, backup)
    for map_path, _, sheet_map in sheets:
        write_map(map_path, sheet_map)
    print(f"Sprites replaced: {len(edits)}. The old ones are in {backup}")
    print("Build the game to see them.")
    return 0


def replace_sprites(edits, backup):
    """Copies the game's sprites to the backup folder, then writes the edited ones over them."""
    backup.mkdir(parents=True)
    for sprite, _, _ in edits:
        shutil.copy2(ROOT / sprite["file"], backup)
    for sprite, new, _ in edits:
        path = ROOT / sprite["file"]
        with Image.open(path) as source:
            has_transparency = source.mode != "RGB"
        # A picture that never had transparency stays without it, unless the edit gave it some.
        (new if has_transparency or new.getchannel("A").getextrema()[0] < 255 else new.convert("RGB")).save(path)
        sprite["sha256"] = hash_pixels(new)  # So that the same sheet can be edited and applied again.


def get_sheet_names(arguments):
    return [arguments.sheet] if arguments.sheet else list(SHEET_TITLES)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)

    command = commands.add_parser("create", help="make the sheets and their maps from the game's sprites")
    command.add_argument("sheet", nargs="?", choices=SHEET_TITLES, help="make this sheet only (default: both)")
    command.set_defaults(run=create)

    for name, help_text in (("check", "say what apply would do, and change nothing"), ("apply", "replace the game's sprites with the edited ones")):
        command = commands.add_parser(name, help=help_text)
        command.add_argument("sheet", nargs="?", choices=SHEET_TITLES, help="look at this sheet only (default: both)")
        command.add_argument("--file", type=pathlib.Path, help="an edited sheet that is somewhere else, or has another name")
        command.add_argument("--map", type=pathlib.Path, help="the map of the sheet given with --file, if it is not beside it under the same name")
        command.add_argument("--only", nargs="+", metavar="NAME", help="look at these sprites only, such as --only Grunt_1 Grunt_2")
        command.add_argument("--allow-new-colours", action="store_true", help="accept colours that no sprite uses yet")
        command.add_argument("--overwrite-newer", action="store_true", help="replace sprites that have changed in the game since the sheet was made")
        command.set_defaults(run=check_or_apply)

    arguments = parser.parse_args()
    try:
        return arguments.run(arguments)
    except (SheetError, OSError) as error:
        print(error, file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
