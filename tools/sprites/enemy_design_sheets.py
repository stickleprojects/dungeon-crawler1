"""
Makes the character sheets and the line-up from the cells that enemy_designs.py rendered. Needs Pillow and numpy, not Blender:

    python3 tools/sprites/enemy_design_sheets.py --cells build/enemy-designs --out docs/enemy-designs
"""
import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from character_data import ROOT, THREE_QUARTER, characters, read_game_values
from character_sheet import CharacterSheet
from sheet_layout import BODY, FAINT, INK, INNER, PAD, TITLE, Page, flow_row, panel, pixel_strip, text_block
from sheet_lighting import LOOKS, Cells, picture

SUBJECTS = tuple(LOOKS) + ("blades",)
LINEUP = (("hero", "hero", "idle", THREE_QUARTER), ("banshee", "banshee", "idle", THREE_QUARTER), ("Warden", "hollow-warden", "idle", 1),
          ("Coffer, shut", "gnashing-coffer", "disguised", THREE_QUARTER), ("Coffer, awake", "gnashing-coffer", "awake", THREE_QUARTER),
          ("Cinder Shade", "cinder-shade", "idle", THREE_QUARTER))


def lineup_sheet(cells, folder):
    page = Page()
    page.add(text_block("Line-up", INNER, TITLE, INK, bold=True), 2)
    page.add(text_block("All at one scale, in the game's camera angle. The first two are in the game today.", INNER, BODY, FAINT))
    large = [(label, *picture(cells[subject], pose, direction, "large")) for label, subject, pose, direction in LINEUP]
    page.add(panel(flow_row(large, INNER - 2 * PAD), INNER))
    small = [(cells[subject], pose, direction) for _, subject, pose, direction in LINEUP]
    page.add(panel(pixel_strip(small, [label for label, *_ in LINEUP], INNER - 2 * PAD), INNER), 0)
    path = os.path.join(folder, "line-up.png")
    return path, page.save(path)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--cells", default=os.path.join(ROOT, "build", "enemy-designs"))
    ap.add_argument("--out", default=os.path.join(ROOT, "docs", "enemy-designs"))
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    cells = {name: Cells(a.cells, name) for name in SUBJECTS}
    for character in characters(read_game_values()):
        print(*CharacterSheet(character, cells).save(a.out))
    print(*lineup_sheet(cells, a.out))


if __name__ == "__main__":
    main()
