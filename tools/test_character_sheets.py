"""
Run: python3 -m unittest discover -s tools -p 'test_character_sheets.py'
Needs Pillow, numpy and the DejaVu fonts, so CI does not run it. Uses made-up cells, not Blender.
"""
import pathlib
import sys
import tempfile
import unittest

import numpy as np
from PIL import Image

sys.path.insert(0, str(pathlib.Path(__file__).with_name("sprites")))
import character_data as data
import range_scene
import sheet_layout
from character_sheet import CharacterSheet
from sheet_lighting import LOOKS, Cells

GAME, LARGE, PORTRAIT = 1, 5, 14


def made_up_cells(folder, subject, characters):
    """A solid block for every cell the sheets ask of this subject."""
    wanted = set()
    for c in characters:
        for shot in (*c.views, *c.poses, *c.strip):
            wanted |= {(size, shot.pose, shot.direction) for size in ("game", "large") if (shot.subject or c.subject) == subject}
        for art in (c.portrait, *(a for p in c.powers for a in p.art)):
            for shot in ((art.actor, art.target) if isinstance(art, data.RangeScene) else (art,)):
                if shot and (shot.subject or c.subject) == subject:
                    wanted.add(("game" if isinstance(art, data.RangeScene) else "portrait", shot.pose, shot.direction))
    cells = {}
    for size, pose, direction in wanted:
        k = {"game": GAME, "large": LARGE, "portrait": PORTRAIT}[size]
        mask = np.zeros((40 * k, 40 * k), np.float16)
        mask[12 * k:36 * k, 14 * k:26 * k] = 1
        rgb = np.full((40 * k, 40 * k, 3), 0.5, np.float16)
        parts = {"colour": rgb, "normal": rgb, "height": mask, "glow": rgb * 0, "mask": mask}
        cells.update({f"{size}/{pose}/{direction}/{part}": value for part, value in parts.items()})
    np.savez(pathlib.Path(folder, subject + ".npz"), anchor=np.array((20, 36)), large=LARGE, portrait=PORTRAIT, ppu=18.0, **cells)
    return Cells(folder, subject)


class CharacterSheetTest(unittest.TestCase):
    def test_every_character_lays_out_at_the_sheet_width(self):
        # breaks if a label, value or picture no longer fits its column, or a sheet asks for a pose its data does not name
        characters = data.characters(data.read_game_values())
        with tempfile.TemporaryDirectory() as folder:
            cells = {name: made_up_cells(folder, name, characters) for name in (*LOOKS, "blades")}
            for character in characters:
                path, size = CharacterSheet(character, cells).save(folder)

                with Image.open(path) as sheet:
                    self.assertEqual(sheet_layout.SHEET_WIDTH, sheet.width, character.key)


class LayoutTest(unittest.TestCase):
    def test_a_word_wider_than_its_column_is_an_error_that_names_it(self):
        # breaks if text is silently drawn over the next column
        with self.assertRaisesRegex(ValueError, "Uncuttable"):
            sheet_layout.wrap("an Uncuttableuncuttableword", 60, sheet_layout.BODY)

    def test_a_picture_too_wide_for_its_panel_is_an_error(self):
        # breaks if it is silently clipped
        with self.assertRaisesRegex(ValueError, "too wide"):
            sheet_layout.panel(Image.new("RGBA", (200, 10)), 100)

    def test_a_row_wraps_instead_of_clipping(self):
        # breaks if the third picture runs off the right edge instead of starting a new line
        picture = Image.new("RGBA", (200, 50))
        entries = [(str(i), picture, (100, 50)) for i in range(3)]

        self.assertGreater(sheet_layout.flow_row(entries, 450).height, sheet_layout.flow_row(entries[:2], 450).height)


class RangeSceneTest(unittest.TestCase):
    def test_a_distance_wider_than_the_scene_is_an_error_that_names_it(self):
        # breaks if a fighter is silently drawn outside the picture
        with self.assertRaisesRegex(ValueError, "distance 20"):
            range_scene.scene(None, None, 20, 100)

    def test_a_distance_of_nothing_is_an_error(self):
        # breaks if two fighters are drawn on top of each other
        with self.assertRaisesRegex(ValueError, "not 0"):
            range_scene.scene(None, None, 0, 100)


if __name__ == "__main__":
    unittest.main()
