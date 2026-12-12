#!/usr/bin/env python3
"""Makes a sprite sheet of every game entity's sprites: docs/images/sprite-sheet.png.

Each sprite is copied from its PNG in src/Robotron2084/Content/Sprites exactly as it is, pixel for pixel, transparency
included. Nothing is recoloured: the marker colours that stand for the colour-cycling palette entries 10 to 15
(GamePalette.CyclingPaletteIndexMarkers) stay as they are, and so do the sprites the game draws in one colour (the
electrodes and the Berzerk robot).

The sheet has a transparent background and one row for each entity, and for each animation of an entity that has more
than one. Each row's caption gives its name and its frames' size in pixels.

Run from the repository root:  python tools/make-sprite-sheet.py [--scale N]
Needs no packages: it reads and writes the PNGs itself.
"""
import argparse
import pathlib
import struct
import sys
import zlib

ROOT = pathlib.Path(__file__).resolve().parents[1]
SPRITES = ROOT / "src/Robotron2084/Content/Sprites"
OUT = ROOT / "docs/images/sprite-sheet.png"

GAP = 3  # between frames
GROUP_GAP = 10  # between groups on a row
ROW_GAP = 6
MARGIN = 6
TEXT_HEIGHT = 5
LABEL_COLOUR = (255, 255, 255, 255)


def read_png(path):
    """Reads an 8-bit RGB or RGBA PNG (no interlace) as rows of RGBA tuples."""
    data = path.read_bytes()
    pos, idat = 8, b""
    width = height = colour_type = 0
    while pos < len(data):
        length, = struct.unpack(">I", data[pos:pos + 4])
        kind, body = data[pos + 4:pos + 8], data[pos + 8:pos + 8 + length]
        pos += 12 + length
        if kind == b"IHDR":
            width, height, bit_depth, colour_type, _, _, interlace = struct.unpack(">IIBBBBB", body)
            if bit_depth != 8 or colour_type not in (2, 6) or interlace:
                raise ValueError(f"{path.name}: only 8-bit RGB/RGBA without interlace is read")
        elif kind == b"IDAT":
            idat += body
    raw = zlib.decompress(idat)
    bpp = 4 if colour_type == 6 else 3
    stride = width * bpp
    rows, previous, i = [], bytearray(stride), 0
    for _ in range(height):
        kind, line = raw[i], bytearray(raw[i + 1:i + 1 + stride])
        i += 1 + stride
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0
            b = previous[x]
            c = previous[x - bpp] if x >= bpp else 0
            if kind == 1:
                line[x] = (line[x] + a) & 255
            elif kind == 2:
                line[x] = (line[x] + b) & 255
            elif kind == 3:
                line[x] = (line[x] + ((a + b) >> 1)) & 255
            elif kind == 4:
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        previous = line
        rows.append([tuple(line[x * bpp:x * bpp + bpp]) + ((255,) if bpp == 3 else ()) for x in range(width)])
    return rows


def write_png(path, rows):
    width, height = len(rows[0]), len(rows)
    raw = b"".join(b"\0" + bytes(c for pixel in row for c in pixel) for row in rows)

    def chunk(kind, body):
        return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body) & 0xFFFFFFFF)

    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
                     + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def load(name):
    return read_png(SPRITES / f"{name}.png")


def numbered(prefix, count, first=1):
    return [load(f"{prefix}_{n}") for n in range(first, first + count)]


def dimensions(frames):
    """The frames' size in pixels, such as 8X12; when they are not all one size, each frame's size in order."""
    sizes = [f"{len(frame[0])}X{len(frame)}" for frame in frames]
    return sizes[0] if len(set(sizes)) == 1 else " ".join(sizes)


# ---- Labels, in the game's own small font (letters, digits and brackets only) -----------------------------------------

_glyphs = {}


def glyph(ch):
    if ch not in _glyphs:
        _glyphs[ch] = load(f"Font_S_{ch}")
    return _glyphs[ch]


def text_width(text):
    return sum(4 if ch == " " else len(glyph(ch)[0]) + 1 for ch in text)


# ---- Layout ----------------------------------------------------------------------------------------------------------

class Sheet:
    def __init__(self):
        self.items = []  # ("frame", x, y, rows) and ("text", x, y, text)
        self.y = MARGIN
        self.width = 0

    def row(self, groups):
        """One row of groups, each (label, frames), laid left to right with their labels above them."""
        x, height = MARGIN, 0
        frames_y = self.y + TEXT_HEIGHT + 3
        for label, frames in groups:
            self.items.append(("text", x, self.y, label))
            group_x = x
            for frame in frames:
                self.items.append(("frame", group_x, frames_y, frame))
                group_x += len(frame[0]) + GAP
                height = max(height, len(frame))
            x = max(group_x - GAP, x + text_width(label)) + GROUP_GAP
        self.width = max(self.width, x - GROUP_GAP + MARGIN)
        self.y = frames_y + height + ROW_GAP

    def render(self, scale):
        width, height = self.width, self.y + MARGIN - ROW_GAP
        canvas = [[(0, 0, 0, 0)] * width for _ in range(height)]

        def copy(x, y, frame, colour=None):
            for dy, row in enumerate(frame):
                for dx, pixel in enumerate(row):
                    if pixel[3]:
                        canvas[y + dy][x + dx] = colour or pixel

        for kind, x, y, content in self.items:
            if kind == "frame":
                copy(x, y, content)
                continue
            for ch in content:
                if ch != " ":
                    copy(x, y, glyph(ch), LABEL_COLOUR)
                x += 4 if ch == " " else len(glyph(ch)[0]) + 1

        return [[pixel for pixel in row for _ in range(scale)] for row in canvas for _ in range(scale)]


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--scale", type=int, default=1, help="sheet pixels per sprite pixel (default 1)")
    args = parser.parse_args()

    berzerk = "BerzerkRobot"
    sheet = Sheet()
    # Each entity, and each animation of it, on a row of its own.
    entities = [
        ("PLAYER", numbered("Player_1", 12)),
        ("MOMMY", numbered("Mommy", 12)),
        ("DADDY", numbered("Daddy", 12)),
        ("MIKEY", numbered("Mikey", 12)),
        ("GRUNT", numbered("Grunt", 3)),
        ("HULK", numbered("Hulk", 9)),
        ("BRAIN", numbered("Brain", 12)),
        ("PROG BURST", [load("ProgBurst")]),
        ("SPHEROID", numbered("Spheroid", 8)),
        ("ENFORCER", numbered("Enforcer", 6)),
        ("ENFORCER SPARK", numbered("Spark", 4)),
        ("QUARK", numbered("Quark", 9)),
        ("TANK", numbered("Tank", 4)),
        ("TANK GROWING", numbered("TankGrow", 4)),
        ("TANK SHELL", [load("TankShell")]),
        *((f"ELECTRODE {v + 1}", numbered("Electrode", 3, v * 3 + 1)) for v in range(9)),
        ("SKULL", [load("Skull")]),
        ("RESCUE BONUS", [load(f"Score_{n}000") for n in range(1, 6)]),
        ("SPARE LIFE", [load("SpareLife")]),
        ("CRUISE MISSILE (STORY)", [load("AttractCruise")]),
        ("ELECTRODE (STORY)", numbered("AttractElectrode", 4)),
        ("BERZERK ROBOT IDLE", numbered(f"{berzerk}_Idle", 6)),
        ("BERZERK ROBOT WALK RIGHT", numbered(f"{berzerk}_WalkRight", 2)),
        ("BERZERK ROBOT WALK LEFT", numbered(f"{berzerk}_WalkLeft", 2)),
        ("BERZERK ROBOT WALK UP", numbered(f"{berzerk}_WalkUp", 3)),
        ("BERZERK ROBOT WALK DOWN", numbered(f"{berzerk}_WalkDown", 3)),
        ("BERZERK ROBOT STAND", [load(f"{berzerk}_Stand")]),
        ("BERZERK ROBOT EXPLODE", numbered(f"{berzerk}_Explode", 3)),
        ("GORF", numbered("Gorf", 2)),
    ]
    for label, frames in entities:
        sheet.row([(f"{label}   {dimensions(frames)}", frames)])

    rows = sheet.render(args.scale)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    write_png(OUT, rows)
    print(f"{OUT.relative_to(ROOT)}: {len(rows[0])} x {len(rows)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
