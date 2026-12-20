#!/usr/bin/env python3
"""Replaces every pixel of one colour with another colour, in one or more PNGs.

Only pixels that are exactly the old colour change. Each keeps its own transparency, and a fully transparent pixel is left
alone, so the sprite's shape stays the same. The files are changed where they are; a file with no pixel of the old colour is
not written.

A colour is R,G,B (each 0 to 255) or RRGGBB in hexadecimal, with or without a # in front. A file can be a pattern such as
"src/Robotron2084/Content/Sprites/BerzerkRobot_*.png".

Run from the repository root:
    python tools/replace-png-colour.py 255,0,0 128,128,128 "src/Robotron2084/Content/Sprites/BerzerkRobot_*.png"
Add --dry-run to see what would change without changing it. Build the game afterwards to see the new colour in it.
"""
import argparse
import glob
import pathlib
import re
import sys

from PIL import Image


def parse_colour(text):
    """Returns the colour as (red, green, blue)."""
    if re.fullmatch(r"#?[0-9A-Fa-f]{6}", text):
        digits = text.lstrip("#")
        return tuple(int(digits[i:i + 2], 16) for i in (0, 2, 4))

    if re.fullmatch(r"\d{1,3},\d{1,3},\d{1,3}", text):
        colour = tuple(int(part) for part in text.split(","))
        if max(colour) <= 255:
            return colour

    raise argparse.ArgumentTypeError(f"'{text}' is not a colour: use R,G,B (each 0 to 255) or RRGGBB")


def find_files(patterns):
    """Returns every file the patterns name, once each. A pattern that names no file is an error."""
    paths = {}
    for pattern in patterns:
        matches = [pattern] if pathlib.Path(pattern).is_file() else sorted(glob.glob(pattern, recursive=True))
        if not matches:
            raise FileNotFoundError(f"no file matches {pattern}")
        for match in matches:
            path = pathlib.Path(match)
            if path.suffix.lower() != ".png":
                raise ValueError(f"{path} is not a PNG")
            paths[path.resolve()] = path
    return list(paths.values())


def replace_colour(image, old_colour, new_colour):
    """Returns a copy of the RGBA image with the colour replaced, and how many pixels changed."""
    pixels = bytearray(image.tobytes())
    changed = 0
    for i in range(0, len(pixels), 4):
        if pixels[i + 3] != 0 and tuple(pixels[i:i + 3]) == old_colour:
            pixels[i:i + 3] = bytes(new_colour)
            changed += 1
    return Image.frombytes("RGBA", image.size, bytes(pixels)), changed


def main() -> int:
    parser = argparse.ArgumentParser(description="Replaces every pixel of one colour with another colour, in one or more PNGs.")
    parser.add_argument("old_colour", type=parse_colour, help="the colour to replace: R,G,B or RRGGBB")
    parser.add_argument("new_colour", type=parse_colour, help="the colour to put in its place: R,G,B or RRGGBB")
    parser.add_argument("files", nargs="+", help="the PNGs to change; patterns such as Sprites/Grunt_*.png work")
    parser.add_argument("--dry-run", action="store_true", help="say what would change, and change nothing")
    arguments = parser.parse_args()

    if arguments.old_colour == arguments.new_colour:
        parser.error("the two colours are the same")

    try:
        paths = find_files(arguments.files)
    except (FileNotFoundError, ValueError) as error:
        print(error, file=sys.stderr)
        return 1

    files_changed = 0
    for path in paths:
        with Image.open(path) as source:
            image = source.convert("RGBA")
        result, changed = replace_colour(image, arguments.old_colour, arguments.new_colour)
        print(f"{path}: {changed} pixels")
        if changed == 0:
            continue
        files_changed += 1
        if not arguments.dry_run:
            result.save(path)

    print(f"{files_changed} of {len(paths)} files {'would change' if arguments.dry_run else 'changed'}")
    return 0 if files_changed else 1


if __name__ == "__main__":
    raise SystemExit(main())
