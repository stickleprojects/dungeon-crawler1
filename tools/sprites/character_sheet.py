"""Lays out one character's sheet, the same way for every character. Needs Pillow and numpy."""
import os
from PIL import Image

import range_scene
from sheet_layout import (BODY, FAINT, GAP, INK, INNER, PAD, SMALL, TITLE, Page, captioned, flow_row, panel, pixel_strip, stack, table,
                          text_block)
from sheet_lighting import picture

PORTRAIT_WIDTH, PORTRAIT_HEIGHT = 500, 470      # px, the panel
STATS_WIDTH = INNER - PORTRAIT_WIDTH - GAP
STAT_LABEL_WIDTH, POWER_LABEL_WIDTH = 190, 140
ART_HEIGHT = 250                                # px: the tallest a weapon close-up is drawn
SCENE_ENLARGE = 3
RING_COLOURS = {"range": range_scene.RANGE_COLOUR, "splash": range_scene.SPLASH_COLOUR, "wake": range_scene.WAKE_COLOUR}
BALL_RAMPS = {"fire": range_scene.FIRE_RAMP, "ember": range_scene.EMBER_RAMP}
PROPOSED, IN_GAME = ("PROPOSED NUMBERS: not in the game yet", (255, 196, 92)), ("IN THE GAME: today's numbers", (140, 214, 150))


def fit(image, width, height):
    """Scaled down to fit; never scaled up."""
    k = min(1.0, width / image.width, height / image.height)
    return image if k == 1.0 else image.resize((int(image.width * k), int(image.height * k)), Image.LANCZOS)


class CharacterSheet:
    def __init__(self, character, cells):
        self._character = character
        self._cells = cells

    def save(self, folder):
        page = Page()
        self._header(page)
        self._portrait_and_stats(page)
        page.heading("Views and poses")
        rows = [flow_row(self._large(shots), INNER - 2 * PAD) for shots in (self._character.views, self._character.poses)]
        page.add(panel(stack(rows), INNER))
        page.heading("Weapons and powers")
        for power in self._character.powers:
            page.add(self._power(power))
        page.heading(self._character.advice_title)
        page.add(panel(stack([self._bullet(line) for line in self._character.advice], 4), INNER))
        page.heading("At the game's size, on the game's floor")
        entries = [(self._of(s.subject), s.pose, s.direction) for s in self._character.strip]
        page.add(panel(pixel_strip(entries, [s.label for s in self._character.strip], INNER - 2 * PAD), INNER), 0)
        path = os.path.join(folder, f"sheet-{self._character.key}.png")
        return path, page.save(path)

    def _of(self, subject):
        return self._cells[subject or self._character.subject]

    def _header(self, page):
        page.add(text_block(self._character.name, INNER, TITLE, INK, bold=True), 2)
        page.add(text_block(self._character.line, INNER, BODY, INK), 2)
        label, colour = PROPOSED if self._character.proposed else IN_GAME
        page.add(text_block(label, INNER, SMALL, colour, bold=True))

    def _portrait_and_stats(self, page):
        portrait = self._close_up(self._character.portrait)
        portrait = fit(portrait, PORTRAIT_WIDTH - 2 * PAD, PORTRAIT_HEIGHT - 2 * PAD)
        stats = table(self._character.stats, STATS_WIDTH - 2 * PAD, STAT_LABEL_WIDTH)
        block = stack([text_block("Stats", STATS_WIDTH - 2 * PAD, BODY, FAINT, bold=True), stats])
        height = max(PORTRAIT_HEIGHT, block.height + 2 * PAD)
        centred = Image.new("RGBA", (PORTRAIT_WIDTH - 2 * PAD, height - 2 * PAD), (0, 0, 0, 0))
        centred.alpha_composite(portrait, ((centred.width - portrait.width) // 2, (centred.height - portrait.height) // 2))
        row = Image.new("RGBA", (INNER, height), (0, 0, 0, 0))
        row.alpha_composite(panel(centred, PORTRAIT_WIDTH, height), (0, 0))
        row.alpha_composite(panel(block, STATS_WIDTH, height), (PORTRAIT_WIDTH + GAP, 0))
        page.add(row)

    def _large(self, shots):
        return [(s.label, *picture(self._of(s.subject), s.pose, s.direction, "large")) for s in shots]

    def _close_up(self, art):
        image, _ = picture(self._of(art.subject), art.pose, art.direction, "portrait")
        left, top, right, bottom = art.crop
        return image.crop((int(left * image.width), int(top * image.height), int(right * image.width), int(bottom * image.height)))

    def _scene(self, art):
        def who(shot):
            return shot and (self._of(shot.subject), shot.pose, shot.direction)
        rings = [(on_target, radius, RING_COLOURS[kind]) for on_target, radius, kind in art.rings]
        ball = (BALL_RAMPS[art.ball[0]], *art.ball[1:]) if art.ball else None
        small = range_scene.scene(who(art.actor), who(art.target), art.distance, art.width, rings, ball)
        return small.resize((small.width * SCENE_ENLARGE, small.height * SCENE_ENLARGE), Image.NEAREST)

    def _art_row(self, arts, width):
        """Scenes at their own size; the close-ups share what is left, all scaled by one factor so their sizes compare."""
        scenes = {a: self._scene(a) for a in arts if hasattr(a, "distance")}
        close = {a: self._close_up(a) for a in arts if a not in scenes}
        room = width - sum(s.width for s in scenes.values()) - GAP * (len(arts) - 1)
        if close:
            k = min(1.0, ART_HEIGHT / max(c.height for c in close.values()), room / sum(c.width for c in close.values()))
            # a narrow picture still needs room for its caption
            while k > 0.05 and sum(max(int(c.width * k), 110) for c in close.values()) > room:
                k *= 0.95
            close = {a: c.resize((max(1, int(c.width * k)), max(1, int(c.height * k))), Image.LANCZOS) for a, c in close.items()}
        pictures = [captioned(scenes[a] if a in scenes else close[a], a.caption) for a in arts]
        total = sum(p.width for p in pictures) + GAP * (len(pictures) - 1)
        if total > width:
            raise ValueError(f"pictures {[a.caption for a in arts]} are {total} px wide, over {width}")
        out = Image.new("RGBA", (width, max(p.height for p in pictures)), (0, 0, 0, 0))
        x = (width - total) // 2
        for p in pictures:
            out.alpha_composite(p, (x, out.height - p.height))
            x += p.width + GAP
        return out

    def _power(self, power):
        width = INNER - 2 * PAD
        return panel(stack([text_block(power.name, width, 20, INK, bold=True), self._art_row(power.art, width),
                            table(power.rows, width, POWER_LABEL_WIDTH), text_block(power.note, width, BODY, FAINT)]), INNER)

    def _bullet(self, line):
        indent = 18
        text = text_block(line, INNER - 2 * PAD - indent)
        out = Image.new("RGBA", (INNER - 2 * PAD, text.height), (0, 0, 0, 0))
        out.alpha_composite(text_block("-", indent), (0, 0))
        out.alpha_composite(text, (indent, 0))
        return out
