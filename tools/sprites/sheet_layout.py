"""Text, rows and pages for the design sheets: knows nothing about any character. Needs Pillow."""
from PIL import Image, ImageDraw, ImageFont

from sheet_lighting import room_strip

FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
BOLD = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
PAPER, PANEL, INK, FAINT = (44, 45, 56), (55, 56, 69), (236, 232, 222), (178, 176, 186)
SHEET_WIDTH = 1000                  # px; GitHub shows a picture about this wide, so text is not scaled down much
MARGIN, GAP, PAD = 20, 12, 14       # px: page edge, between blocks, inside a panel
INNER = SHEET_WIDTH - 2 * MARGIN
BODY, SMALL, HEADING, TITLE = 17, 15, 22, 36    # font sizes, px; under 15 is hard to read on a phone
LINE = 1.45                         # line height over font size
ENLARGE = 3                         # the game-size pictures are shown this many times bigger
CLEAR = (0, 0, 0, 0)


def font(size, bold=False):
    return ImageFont.truetype(BOLD if bold else FONT, size)


def wrap(text, width, size, bold=False):
    """The text as lines no wider than `width` px. A single word that cannot fit is an error."""
    face, lines, line = font(size, bold), [], ""
    for word in text.split():
        if face.getlength(word) > width:
            raise ValueError(f"word '{word}' is wider than its {width} px column")
        joined = f"{line} {word}".strip()
        if face.getlength(joined) > width:
            lines.append(line)
            line = word
        else:
            line = joined
    return lines + [line]


def text_block(text, width, size=BODY, colour=INK, bold=False):
    lines = wrap(text, width, size, bold)
    step = int(size * LINE)
    out = Image.new("RGBA", (width, step * len(lines)), CLEAR)
    draw = ImageDraw.Draw(out)
    for i, line in enumerate(lines):
        draw.text((0, i * step), line, font=font(size, bold), fill=colour)
    return out


def table(rows, width, label_width, size=BODY):
    """(label, value) pairs, the values wrapping in their own column."""
    cells = [(text_block(label, label_width - GAP, size, FAINT), text_block(value, width - label_width, size)) for label, value in rows]
    out = Image.new("RGBA", (width, sum(max(a.height, b.height) for a, b in cells)), CLEAR)
    y = 0
    for label, value in cells:
        out.alpha_composite(label, (0, y))
        out.alpha_composite(value, (label_width, y))
        y += max(label.height, value.height)
    return out


def stack(pictures, gap=GAP):
    out = Image.new("RGBA", (max(p.width for p in pictures), sum(p.height for p in pictures) + gap * (len(pictures) - 1)), CLEAR)
    y = 0
    for p in pictures:
        out.alpha_composite(p, (0, y))
        y += p.height + gap
    return out


def panel(picture, width, height=0):
    """The picture on a panel of the given width, at least `height` tall."""
    if picture.width > width - 2 * PAD:
        raise ValueError(f"picture is {picture.width} px wide, too wide for a {width} px panel")
    out = Image.new("RGBA", (width, max(height, picture.height + 2 * PAD)), CLEAR)
    ImageDraw.Draw(out).rounded_rectangle((0, 0, width - 1, out.height - 1), radius=10, fill=PANEL)
    out.alpha_composite(picture, (PAD, PAD))
    return out


def captioned(picture, caption):
    """The picture with a small caption centred under it; the caption wraps to the picture's width or MIN_CAPTION."""
    width = max(picture.width, MIN_CAPTION)
    lines = wrap(caption, width, SMALL)
    step = int(SMALL * LINE)
    out = Image.new("RGBA", (width, picture.height + 4 + step * len(lines)), CLEAR)
    out.alpha_composite(picture.convert("RGBA"), ((width - picture.width) // 2, 0))
    draw = ImageDraw.Draw(out)
    for i, line in enumerate(lines):
        draw.text((width / 2, picture.height + 4 + i * step), line, font=font(SMALL), fill=INK, anchor="ma")
    return out


MIN_CAPTION = 110


def flow_row(entries, width):
    """(label, picture, feet) entries side by side on a shared ground line, wrapping onto more lines when too wide."""
    cells = []
    for label, picture, feet in entries:
        cell = max(picture.width, MIN_CAPTION)
        if cell > width:
            raise ValueError(f"'{label}' is {cell} px wide, wider than the {width} px row")
        cells.append((label, picture, feet, cell))
    return stack([_ground_line(items, width) for items in _lines(cells, width)])


def _lines(cells, width):
    """As few lines as fit, with the same number on each, as near as can be."""
    for count in range(1, len(cells) + 1):
        each = -(-len(cells) // count)
        lines = [cells[i:i + each] for i in range(0, len(cells), each)]
        if all(sum(c[-1] for c in line) + GAP * (len(line) - 1) <= width for line in lines):
            break
    return lines      # one cell a line always fits


def _ground_line(items, width):
    above = max(feet[1] for _, _, feet, _ in items)
    below = max(p.height - feet[1] for _, p, feet, _ in items)
    gap = (width - sum(cell for *_, cell in items)) / len(items)
    out = Image.new("RGBA", (width, above + below + int(SMALL * LINE) + 4), CLEAR)
    draw = ImageDraw.Draw(out)
    x = max(gap, 0) / 2
    for label, picture, feet, cell in items:
        out.alpha_composite(picture, (int(x + (cell - picture.width) / 2), int(above - feet[1])))
        draw.text((x + cell / 2, above + below + 4), label, font=font(SMALL), fill=INK, anchor="ma")
        x += cell + max(gap, 0)
    return out


def pixel_strip(entries, labels, width):
    """The game's own pixels enlarged, with a label under each, and the same pixels not enlarged."""
    strip = room_strip(entries, width // ENLARGE)
    big = strip.resize((strip.width * ENLARGE, strip.height * ENLARGE), Image.NEAREST)
    out = Image.new("RGBA", (width, big.height + int(SMALL * LINE) + 4 + GAP + strip.height), CLEAR)
    out.paste(big, (0, 0))
    draw = ImageDraw.Draw(out)
    for i, label in enumerate(labels):
        draw.text((big.width * (i + 0.5) / len(labels), big.height + 4), label, font=font(SMALL), fill=INK, anchor="ma")
    out.paste(strip, (0, out.height - strip.height))
    draw.text((strip.width + GAP, out.height - strip.height // 2), "the same pixels, not enlarged", font=font(SMALL), fill=FAINT, anchor="lm")
    return out


class Page:
    """Stacks headings and blocks from the top down, and saves the page."""

    def __init__(self):
        self._parts = []

    def add(self, picture, gap=GAP):
        self._parts.append((picture.convert("RGBA"), gap))

    def heading(self, text):
        self.add(text_block(text, INNER, HEADING, INK, bold=True), 6)

    def save(self, path):
        out = Image.new("RGBA", (SHEET_WIDTH, 2 * MARGIN + sum(p.height + gap for p, gap in self._parts)), PAPER)
        y = MARGIN
        for p, gap in self._parts:
            out.alpha_composite(p, (MARGIN, y))
            y += p.height + gap
        out.convert("RGB").quantize(256, method=Image.Quantize.MAXCOVERAGE, kmeans=4, dither=Image.Dither.NONE).save(path, optimize=True)
        return out.size
