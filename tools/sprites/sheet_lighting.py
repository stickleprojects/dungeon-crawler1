"""
Lights the cells that enemy_designs.py rendered. Needs Pillow and numpy, not Blender.

The lighting is a copy of the main steps of data/content/Lit.fx (ambient, one torch, brightness steps, character grade, rim,
soft shoulder) with the tuned values of Tune.cs. It has no cast shadows and no inner lines, so it is close to the game and not equal to it.
"""
import os
from dataclasses import dataclass
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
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
LOOKS = {"hero": HERO_LOOK, "banshee": BANSHEE_LOOK, "hollow-warden": WARDEN_LOOK, "cinder-shade": SHADE_LOOK, "gnashing-coffer": COFFER_LOOK}
# Her game look clips to white under the studio lamp; in the big pictures she keeps the colourlessness but shows her shape.
BANSHEE_STUDIO_LOOK = Look(1.6, 1.0, 0.0, 1.0, 0.0, tint=0.7)
PLAIN_CHEST_POSES = ("disguised", "tell")


class Cells:
    def __init__(self, folder, subject):
        self.subject = subject
        self._data = np.load(os.path.join(folder, subject + ".npz"))
        self.ppu = float(self._data["ppu"])
        self.anchor = self._data["anchor"]
        self.factors = {"game": 1, "large": int(self._data["large"]), "portrait": int(self._data["portrait"])}

    def layers(self, size, pose, direction):
        return {part: self._data[f"{size}/{pose}/{direction}/{part}"].astype(np.float32) for part in ("colour", "normal", "height", "glow", "mask")}

    def look(self, pose):
        if self.subject == "blades":
            return WARDEN_LOOK if pose == "warden" else HERO_LOOK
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
    factor = cells.factors[size]
    origin = cells.anchor * factor
    look = BANSHEE_STUDIO_LOOK if cells.subject == "banshee" and size != "game" else cells.look(pose)
    colour, mask = shade(layers, look, origin, cells.ppu * factor, torch=(-1.6, 2.2, 1.8), stepped=size == "game")
    rgba = (np.dstack([colour, mask]) * 255).astype(np.uint8)
    ys, xs = np.where(mask)
    box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    return Image.fromarray(rgba, "RGBA").crop(box), (origin[0] - box[0], origin[1] - box[1])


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
