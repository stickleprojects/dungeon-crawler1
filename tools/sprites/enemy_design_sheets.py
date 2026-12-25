"""
Lights the cells that enemy_designs.py rendered and lays out the design sheets. Needs Pillow and numpy, not Blender:

    python3 tools/sprites/enemy_design_sheets.py --cells build/enemy-designs --out docs/enemy-designs

The lighting is a copy of the main steps of data/content/Lit.fx (ambient, one torch, brightness steps, character grade, rim,
soft shoulder) with the tuned values of Tune.cs. It has no cast shadows and no inner lines, so it is close to the game and not equal to it.
"""
import argparse, os
from dataclasses import dataclass
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
SIN, COS = 0.5, 0.8660254           # the camera is 30 degrees above the ground
PPU = 14.0                          # the room's pixels per unit (export_sprites.PPU)
TILE_STEP = PPU / 2 ** 0.5          # screen pixels from one tile centre to the next, sideways; half of it down

# Tune.cs, the tuned look
AMBIENT = np.array([0.21, 0.24, 0.39])
TORCH = np.array([1.5, 0.8, 0.35]) * 1.45
STUDIO_LAMP = np.array([1.45, 1.40, 1.25])     # the big pictures are lit nearly white, to judge shape and colour
ATTENUATION, LEVELS, KNEE = 0.08, 8.0, 0.8
WRAP_SCALE, WRAP_OFFSET = 0.65, 0.28
LUMA = np.array([0.30, 0.59, 0.11])
COOL_TINT = np.array([0.82, 0.93, 1.10])

PAPER, INK, FAINT = (44, 45, 56), (236, 232, 222), (170, 168, 176)
SHEET_WIDTH, MARGIN, GAP = 1400, 24, 14
ENLARGE = 4                         # the game-size pictures are shown this many times bigger


@dataclass(frozen=True)
class Look:
    """The character grade of Lit.fx: one per kind of character."""
    gain: float
    gamma: float
    saturation: float
    contrast: float
    min_light: float
    rim: float = 0.0                # rim gain; 0 = no rim
    rim_light: float = 0.0
    tint: float = 0.0


HERO_LOOK = Look(1.25, 2.6, 1.0, 1.45, 0.44)
BANSHEE_LOOK = Look(2.1, 0.8, 0.0, 0.5, 0.8, rim=1.5, rim_light=0.4, tint=0.7)
WARDEN_LOOK = Look(1.35, 2.2, 1.0, 1.35, 0.44)          # proposed
SHADE_LOOK = Look(1.25, 1.2, 1.15, 1.1, 0.85)           # proposed: bright by itself, keeps its colour
PROP_LOOK = Look(1.0, 1.0, 0.6, 1.0, 0.0)               # the chest and the floor today: SceneSaturation, no character grade
COFFER_LOOK = Look(1.25, 1.2, 0.9, 1.1, 0.40)          # proposed, once awake
LOOKS = {"hero": HERO_LOOK, "hero-cast": HERO_LOOK, "banshee": BANSHEE_LOOK, "hollow-warden": WARDEN_LOOK, "cinder-shade": SHADE_LOOK, "gnashing-coffer": COFFER_LOOK}
PLAIN_CHEST_POSES = ("disguised", "tell")


class Cells:
    def __init__(self, folder, subject):
        self.subject = subject
        self._data = np.load(os.path.join(folder, subject + ".npz"))
        self.ppu = float(self._data["ppu"])
        self.anchor = self._data["anchor"]
        self.large = int(self._data["large"])

    def layers(self, size, pose, direction):
        return {part: self._data[f"{size}/{pose}/{direction}/{part}"].astype(np.float32) for part in ("colour", "normal", "height", "glow", "mask")}

    def look(self, pose):
        return PROP_LOOK if self.subject == "gnashing-coffer" and pose in PLAIN_CHEST_POSES else LOOKS[self.subject]


def shade(layers, look, origin, ppu, torch, stepped, sun=False):
    """Lit.fx for one picture. origin = the pixel of the world point the torch position is relative to.
    sun = light every pixel as if the torch hung over it in the same way, for a floor that is lit evenly."""
    mask = layers["mask"] > 0.5
    h, w = mask.shape
    height = layers["height"]
    ys, xs = np.mgrid[0:h, 0:w]
    v = (origin[1] - ys) / ppu
    point = np.stack([(xs - origin[0]) / ppu, height, (height * COS - v) / SIN], axis=-1)
    to_light = np.array(torch) - point
    if sun:
        to_light = np.broadcast_to(np.array(torch), point.shape)
    dist2 = (to_light ** 2).sum(-1, keepdims=True)
    normal = layers["normal"] * 2 - 1
    normal /= np.maximum(np.linalg.norm(normal, axis=-1, keepdims=True), 1e-4)
    lambert = (normal * to_light / np.sqrt(np.maximum(dist2, 1e-6))).sum(-1, keepdims=True)
    lambert = np.clip(lambert * WRAP_SCALE + WRAP_OFFSET, 0, 1) if look.min_light else np.maximum(lambert, 0)
    light = np.maximum(AMBIENT + (TORCH if stepped else STUDIO_LAMP) * lambert / (1 + ATTENUATION * dist2), look.min_light)
    if stepped:
        light = np.floor(light * LEVELS + 0.5) / LEVELS
    colour = layers["colour"]
    grey = (colour * LUMA).sum(-1, keepdims=True)
    colour = grey + (colour - grey) * look.saturation
    colour = colour * (1 + (COOL_TINT - 1) * look.tint)
    colour = np.clip((colour - 0.4) * look.contrast + 0.4, 0, 1) * look.gain
    colour = np.clip(colour, 0, 1) ** look.gamma if look.gamma != 1 else colour
    lit = colour * light
    if look.rim and stepped:
        p = np.pad(mask, 1)
        rim = mask & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
        lit = np.where(rim[..., None], colour * look.rim * (light + look.rim_light), lit)
    peak = lit.max(-1, keepdims=True)
    room = 1 - KNEE
    soft = KNEE + room * (1 - np.exp(-(peak - KNEE) / room))
    lit = np.where(peak > KNEE, lit * soft / np.maximum(peak, 1e-6), lit)
    glow = layers["glow"]
    lit = np.where(glow.max(-1, keepdims=True) > 0.05, np.maximum(lit, glow), lit)
    return np.clip(lit, 0, 1), mask


def picture(cells, pose, direction, size):
    """One cell as an RGBA picture and the position of its feet in it, cropped to what is drawn."""
    layers = cells.layers(size, pose, direction)
    factor = cells.large if size == "large" else 1
    origin = cells.anchor * factor
    colour, mask = shade(layers, cells.look(pose), origin, cells.ppu * factor, torch=(-1.6, 2.2, 1.8), stepped=size == "game")
    rgba = (np.dstack([colour, mask]) * 255).astype(np.uint8)
    ys, xs = np.where(mask)
    box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    return Image.fromarray(rgba, "RGBA").crop(box), (origin[0] - box[0], origin[1] - box[1])


def font(size):
    return ImageFont.truetype(FONT, size)


def row(entries, width):
    """Large pictures side by side on one ground line, spread over the width, each with its label underneath."""
    above = max(feet[1] for _, _, feet in entries)
    below = max(p.height - feet[1] for _, p, feet in entries)
    used = sum(p.width for _, p, _ in entries)
    gap = (width - used) / len(entries)
    if gap < 0:
        raise ValueError(f"row is {-gap * len(entries):.0f} px too wide: {[label for label, _, _ in entries]}")
    out = Image.new("RGBA", (width, above + below + 26), (0, 0, 0, 0))
    draw = ImageDraw.Draw(out)
    x = gap / 2
    for label, p, feet in entries:
        out.alpha_composite(p, (int(x), int(above - feet[1])))
        draw.text((x + p.width / 2, above + below + 4), label, font=font(15), fill=INK, anchor="ma")
        x += p.width + gap
    return out


def floor_layers(width, height):
    """The game's own floor tiles, as committed in data/content/sprites."""
    folder = os.path.join(ROOT, "data", "content", "sprites")
    sheets = {p: np.asarray(Image.open(os.path.join(folder, f"floor_block_{p}.png")).convert("RGBA")).astype(np.float32) / 255 for p in ("colour", "normal")}
    layers = {"colour": np.zeros((height, width, 3), np.float32), "normal": np.zeros((height, width, 3), np.float32),
              "height": np.zeros((height, width), np.float32), "glow": np.zeros((height, width, 3), np.float32), "mask": np.ones((height, width), np.float32)}
    reach = int(max(width, height * 2) / TILE_STEP) + 2
    frame_w, frame_h, anchor_x, anchor_y = 22, 14, 11, 7
    for a in range(-reach, reach):
        for b in range(-reach, reach):
            left = int(round(width / 2 + (a - b) * TILE_STEP)) - anchor_x
            top = int(round(height / 2 + (a + b) * TILE_STEP / 2)) - anchor_y
            x0, y0, x1, y1 = max(left, 0), max(top, 0), min(left + frame_w, width), min(top + frame_h, height)
            if x0 >= x1 or y0 >= y1:
                continue
            variant = (a * 7 + b * 13) % 4 * frame_w
            for part, sheet in sheets.items():
                tile = sheet[y0 - top:y1 - top, variant + x0 - left:variant + x1 - left]
                target = layers[part][y0:y1, x0:x1]
                target[tile[..., 3] > 0.5] = tile[tile[..., 3] > 0.5][:, :3]
    return layers


def room_strip(entries, width, height=76, feet_y=52):
    """Characters at the game's pixel size on the game's floor under evenly spread torchlight: (cells, pose, direction) each."""
    torch = (-2.2, 2.2, -1.6)            # behind and to the left, where the back walls carry the torches
    origin = (width / 2, feet_y)
    lit, _ = shade(floor_layers(width, height), PROP_LOOK, origin, PPU, torch, stepped=True, sun=True)
    for i, (cells, pose, direction) in enumerate(entries):
        layers = cells.layers("game", pose, direction)
        x = int(width * (i + 0.5) / len(entries))
        ax, ay = (int(a) for a in cells.anchor)
        drawn = np.where(layers["mask"].any(axis=0))[0]
        x += ax - int(drawn[0] + drawn[-1]) // 2         # centre what is drawn, not the feet: a long blade sticks out on one side
        colour, mask = shade(layers, cells.look(pose), cells.anchor, cells.ppu, torch, stepped=True)
        h, w = mask.shape
        ys, xs = np.mgrid[0:h, 0:w]
        shadow = ((xs - ax) / 8.0) ** 2 + ((ys - ay) / 3.5) ** 2 < 1
        for y, xx in zip(*np.where(mask | shadow)):
            ty, tx = feet_y + y - ay, x + xx - ax
            if 0 <= ty < height and 0 <= tx < width:
                lit[ty, tx] = colour[y, xx] if mask[y, xx] else lit[ty, tx] * 0.5
    return Image.fromarray((lit * 255).astype(np.uint8), "RGB")


class Sheet:
    """Stacks headings and pictures from the top down."""

    def __init__(self, title, subtitle):
        self._parts = [(self._text(title, 30, INK), 2), (self._text(subtitle, 16, FAINT), GAP)]

    @staticmethod
    def _text(text, size, colour):
        out = Image.new("RGBA", (SHEET_WIDTH - 2 * MARGIN, int(size * 1.4)), (0, 0, 0, 0))
        ImageDraw.Draw(out).text((0, 0), text, font=font(size), fill=colour)
        return out

    def add(self, heading, pic):
        self._parts += [(self._text(heading, 17, FAINT), 4), (pic.convert("RGBA"), GAP)]

    def save(self, path):
        out = Image.new("RGBA", (SHEET_WIDTH, 2 * MARGIN + sum(p.height + gap for p, gap in self._parts)), PAPER)
        y = MARGIN
        for p, gap in self._parts:
            out.alpha_composite(p, (MARGIN, y))
            y += p.height + gap
        out.convert("RGB").quantize(256, method=Image.Quantize.MAXCOVERAGE, kmeans=4, dither=Image.Dither.NONE).save(path, optimize=True)
        print(path, out.size, os.path.getsize(path) // 1024, "KB")


INNER = SHEET_WIDTH - 2 * MARGIN
FACING_NAMES = ("front", "front right", "right", "back right", "back", "back left", "left", "front left")
SIDE_ON = 7             # the key poses' direction in enemy_designs.py (THREE_QUARTER)
BLADE_SIDE_ON = 1       # the Warden's idle: from SIDE_ON his blade points at the viewer and cannot be judged


def key_direction(subject, pose):
    return BLADE_SIDE_ON if (subject, pose) == ("hollow-warden", "idle") else SIDE_ON


def enlarged_strip(entries, labels, **strip_size):
    strip = room_strip(entries, INNER // ENLARGE, **strip_size)
    big = strip.resize((strip.width * ENLARGE, strip.height * ENLARGE), Image.NEAREST)
    out = Image.new("RGBA", (INNER, big.height + 26), (0, 0, 0, 0))
    out.paste(big, (0, 0))
    draw = ImageDraw.Draw(out)
    for i, label in enumerate(labels):
        draw.text((big.width * (i + 0.5) / len(labels), big.height + 5), label, font=font(15), fill=INK, anchor="ma")
    return out, strip


def large_row(items):
    return row([(label, *picture(cells, pose, direction, "large")) for label, cells, pose, direction in items], INNER)


def enemy_sheet(cells, name, title, subtitle, rest, pose_rows, strip_poses, out):
    enemy, hero = cells[name], cells["hero"]
    sheet = Sheet(title, subtitle)
    sheet.add("Facings", large_row([(FACING_NAMES[d], enemy, rest, d) for d in range(8)]))
    for i, poses in enumerate(pose_rows):
        ruler = [("hero, same scale", hero, "idle", SIDE_ON)] if i == 0 else []
        sheet.add("Key poses" if i == 0 else "Key poses, continued", large_row(ruler + [(p, enemy, p, key_direction(name, p)) for p in poses]))
    big, strip = enlarged_strip([(hero, "idle", SIDE_ON)] + [(enemy, p, key_direction(name, p)) for p in strip_poses], ["hero"] + strip_poses)
    sheet.add(f"The game's own pixels, on the game's floor, enlarged {ENLARGE} times", big)
    sheet.add("The same pixels, not enlarged", strip)
    sheet.save(os.path.join(out, name + ".png"))


def lineup_sheet(cells, out):
    order = [("hero", "idle"), ("banshee", "idle"), ("hollow-warden", "idle"), ("gnashing-coffer", "disguised"), ("gnashing-coffer", "awake"), ("cinder-shade", "idle")]
    labels = ["hero (in the game)", "banshee (in the game)", "Hollow Warden", "Gnashing Coffer, shut", "Gnashing Coffer, awake", "Cinder Shade"]
    sheet = Sheet("Line-up", "All at one scale, in the game's camera angle. The first two are in the game today.")
    sheet.add("Shapes", large_row([(label, cells[s], p, key_direction(s, p)) for label, (s, p) in zip(labels, order)]))
    big, _ = enlarged_strip([(cells[s], p, key_direction(s, p)) for s, p in order], labels)
    sheet.add(f"The game's own pixels, on the game's floor, enlarged {ENLARGE} times", big)
    sheet.save(os.path.join(out, "line-up.png"))


def hero_cast_sheet(cells, out):
    moments = ("0.0", "0.2", "0.4", "0.6", "0.8", "1.0")
    rows = (("Throw", "Throw: in the game today"), ("Shoot", "Ranged_Magic_Shoot"), ("Raise", "Ranged_Magic_Raise"), ("Spellcasting", "Ranged_Magic_Spellcasting"),
            ("Shoot, no sword", "Ranged_Magic_Shoot, sword hidden during the cast"), ("Shoot, sword turned", "Ranged_Magic_Shoot, sword kept but turned to sit in the hand"))
    sheet = Sheet("Hero: cast options", f"The game's own pixels, enlarged {ENLARGE} times. Left to right: start to end of each action.")
    for key, heading in rows:
        big, _ = enlarged_strip([(cells["hero-cast"], f"{key} {m}", SIDE_ON) for m in moments], [f"{int(float(m) * 100)}%" for m in moments], height=48, feet_y=40)
        sheet.add(heading, big)
    sheet.save(os.path.join(out, "hero-cast-options.png"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--cells", default=os.path.join(ROOT, "build", "enemy-designs"))
    ap.add_argument("--out", default=os.path.join(ROOT, "docs", "enemy-designs"))
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    cells = {name: Cells(a.cells, name) for name in LOOKS}
    enemy_sheet(cells, "hollow-warden", "Hollow Warden", "Empty walking armour. Slow, tough, hits hard, never overlaps anyone.", "idle",
                [["idle", "walk 1", "walk 2", "wind-up"], ["strike", "hurt", "falling", "dead"]],
                ["idle", "walk 1", "wind-up", "strike", "hurt", "dead"], a.out)
    enemy_sheet(cells, "gnashing-coffer", "Gnashing Coffer", "A chest until the hero comes near or opens it. Then it hops and bites.", "awake",
                [["disguised", "tell", "awake", "hop", "gape", "bite", "hurt", "dead"]],
                ["disguised", "tell", "awake", "hop", "gape", "bite", "hurt", "dead"], a.out)
    enemy_sheet(cells, "cinder-shade", "Cinder Shade", "A ghost of embers. Keeps its distance and lobs fire.", "idle",
                [["idle", "drift", "gather", "throw", "hurt", "falling", "dead"]],
                ["idle", "drift", "gather", "throw", "hurt", "falling", "dead"], a.out)
    lineup_sheet(cells, a.out)
    hero_cast_sheet(cells, a.out)


if __name__ == "__main__":
    main()
