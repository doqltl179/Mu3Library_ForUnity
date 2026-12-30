"""Put numbered proposals for a thumbnail on two sheets: large, and the way they appear in their place. Needs Pillow.

    python contact_sheet.py PICTURE ... --out FOLDER [--card 300x225] [--visible 0,0.10,1,0.88] [--cover 0.69,0.10,1,0.32]
                            [--first 1] [--columns 3]

--card is the size at which the whole picture would appear in its place, --visible the part of it that is shown there, and
--cover a part that something is laid over, such as icons; give --cover once for each. Parts are left, top, right, and
bottom as shares of the picture. The defaults are those of an avatar card in VRChat, measured on 2026-12-29.

sheet_large.png shows the whole pictures, darkened outside the visible part, with a frame around each cover. sheet_card.png
shows only the visible part at its real size, with the covers filled. Transparent pictures are put on light gray. The
numbers start at --first, so that a later batch goes on counting; the list of numbers and files is printed. The exit code
is 2 when the sheets could not be made.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

GAP = 12   # pixels between the pictures
LABEL = 34   # pixels above each picture for its number
LARGE = 480   # pixels, the width of a picture on the large sheet
PAPER, INK, MARK, COVERED = (245, 245, 245), (20, 20, 20), (230, 60, 60), (150, 150, 150)

Box = tuple[float, float, float, float]


def part(text: str) -> Box:
    values = tuple(float(v) for v in text.split(","))
    if len(values) != 4 or not (0 <= values[0] < values[2] <= 1 and 0 <= values[1] < values[3] <= 1):
        raise argparse.ArgumentTypeError(f"{text}: expected left,top,right,bottom as shares from 0 to 1")
    return values


def size(text: str) -> tuple[int, int]:
    width, _, height = text.lower().partition("x")
    if not (width.isdigit() and height.isdigit() and int(width) and int(height)):
        raise argparse.ArgumentTypeError(f"{text}: expected WIDTHxHEIGHT")
    return int(width), int(height)


def parse_args(argv: list[str]) -> argparse.Namespace:
    parser = argparse.ArgumentParser(prog="contact_sheet.py")
    parser.add_argument("pictures", nargs="+", type=Path)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--card", type=size, default=(300, 225))
    parser.add_argument("--visible", type=part, default=(0, .10, 1, .88))
    parser.add_argument("--cover", type=part, action="append")
    parser.add_argument("--first", type=int, default=1)
    parser.add_argument("--columns", type=int, default=3)
    args = parser.parse_args(argv)
    if args.columns < 1:
        parser.error("--columns must be at least 1")
    args.cover = args.cover if args.cover is not None else [(.69, .10, 1, .32)]
    return args


def pixels(box: Box, width: int, height: int) -> tuple[int, int, int, int]:
    return round(box[0] * width), round(box[1] * height), round(box[2] * width), round(box[3] * height)


def places(count: int, columns: int, width: int, height: int) -> tuple[tuple[int, int], list[tuple[int, int]]]:
    """The size of a sheet and the upper left corner of each picture on it."""
    columns = min(columns, count)
    rows = -(-count // columns)
    corners = [(GAP + (i % columns) * (width + GAP), LABEL + (i // columns) * (height + LABEL + GAP)) for i in range(count)]
    return (GAP + columns * (width + GAP), rows * (height + LABEL + GAP)), corners


def misshapen(sizes: list[tuple[int, int]], card: tuple[int, int]) -> list[int]:
    """The positions of the pictures that the card would squeeze."""
    return [i for i, (width, height) in enumerate(sizes) if abs(width / height - card[0] / card[1]) > .01 * card[0] / card[1]]


def main(argv: list[str]) -> int:
    args = parse_args(argv)
    try:
        from PIL import Image, ImageDraw, ImageFont
    except ImportError:
        print("contact_sheet.py needs Pillow (python -m pip install pillow)", file=sys.stderr)
        return 2
    try:
        pictures = [Image.open(path).convert("RGBA") for path in args.pictures]
    except OSError as error:
        print(f"cannot read a picture: {error}", file=sys.stderr)
        return 2
    pictures = [Image.alpha_composite(Image.new("RGBA", p.size, (*PAPER, 255)), p).convert("RGB") for p in pictures]
    wrong = misshapen([p.size for p in pictures], args.card)
    if wrong:
        print(f"not in the shape of the card {args.card[0]}x{args.card[1]}: {', '.join(str(args.pictures[i]) for i in wrong)}", file=sys.stderr)
        return 2
    try:
        font = ImageFont.load_default(size=24)
    except TypeError:   # Pillow before 10.1 has only a small font
        font = ImageFont.load_default()

    def sheet(images: list, name: str) -> None:
        extent, corners = places(len(images), args.columns, *images[0].size)
        paper = Image.new("RGB", extent, PAPER)
        draw = ImageDraw.Draw(paper)
        for i, (image, corner) in enumerate(zip(images, corners)):
            paper.paste(image, corner)
            draw.text((corner[0], corner[1] - LABEL + 3), str(args.first + i), INK, font)
        paper.save(args.out / name)
    large, cards = [], []
    for picture in pictures:
        whole = picture.resize((LARGE, round(LARGE * args.card[1] / args.card[0])), Image.LANCZOS)
        shown = pixels(args.visible, *whole.size)
        dark = whole.point(lambda v: v // 3)
        dark.paste(whole.crop(shown), shown[:2])
        for cover in args.cover:
            ImageDraw.Draw(dark).rectangle(pixels(cover, *whole.size), outline=MARK, width=2)
        large.append(dark)
        card = picture.resize(args.card, Image.LANCZOS)
        for cover in args.cover:
            ImageDraw.Draw(card).rectangle(pixels(cover, *card.size), fill=COVERED)
        cards.append(card.crop(pixels(args.visible, *card.size)))
    try:
        args.out.mkdir(parents=True, exist_ok=True)
        sheet(large, "sheet_large.png")
        sheet(cards, "sheet_card.png")
    except OSError as error:
        print(f"cannot write the sheets: {error}", file=sys.stderr)
        return 2
    for i, path in enumerate(args.pictures):
        print(f"{args.first + i} {path}")
    return 0


if __name__ == "__main__":
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8", errors="replace")
    sys.exit(main(sys.argv[1:]))
