"""
A small picture of an attack at true distances: the attacker and the target side on, on the game's floor at the game's
pixel size, with rings of the given radii in units and, for a thrown ball, the ball on its arc. Needs Pillow and numpy.
"""
import numpy as np
from PIL import Image

from sheet_lighting import COS, PPU, PROP_LOOK, SIN, floor_layers, shade

SCENE_HEIGHT, FEET_Y = 80, 56           # game px
BALL_PX, TRAIL_PX = 10, 7               # FramePainter's glow sizes at the game's 14 px a unit
BALL_AT = 0.62                          # share of the flight where the ball is drawn
TRAIL_PUFFS, TRAIL_STEP = 6, 0.055      # FramePainter's EmberTrailTicks, and the share of the flight between two puffs
APEX_MIN, APEX_MAX, APEX_PER_UNIT = 1.0, 3.0, 0.3       # GameConfig.FireballApex
FIRE_RAMP = ((255, 250, 210), (255, 205, 80), (255, 125, 25), (190, 45, 10))    # FramePainter._fireballRamp
EMBER_RAMP = ((255, 232, 150), (255, 143, 36), (204, 61, 13), (92, 20, 13))     # the Cinder Shade's colours (proposed)
RANGE_COLOUR, SPLASH_COLOUR, WAKE_COLOUR = (1.0, 0.85, 0.35), (1.0, 0.45, 0.15), (0.55, 0.85, 1.0)


def blob(picture, centre, size, ramp):
    """Glow.Blob: concentric rings from the centre colour to the edge colour."""
    h, w = picture.shape[:2]
    ys, xs = np.mgrid[0:h, 0:w]
    distance = np.hypot(xs + 0.5 - centre[0], ys + 0.5 - centre[1]) / (size / 2)
    ring = np.minimum((distance * len(ramp)).astype(int), len(ramp) - 1)
    inside = distance < 1
    picture[inside] = np.array(ramp, np.float32)[ring[inside]] / 255


def floor_ring(picture, x, radius, colour):
    """A ring on the floor around (x, FEET_Y): an ellipse, because the camera looks down."""
    h, w = picture.shape[:2]
    ys, xs = np.mgrid[0:h, 0:w]
    across, down = (xs + 0.5 - x) / (radius * PPU), (ys + 0.5 - FEET_Y) / (radius * PPU * SIN)
    distance = np.hypot(across, down)
    tint = np.array(colour, np.float32)
    picture[distance < 1] = picture[distance < 1] * 0.78 + tint * 0.22
    edge = (distance < 1) & (distance >= 1 - 1.6 / (radius * PPU * SIN * 2))
    picture[edge] = tint


def arc_height(start, end, apex, s):
    """FireballTrace.HeightAt."""
    return start + (end - start) * s + 4 * apex * s * (1 - s)


def scene(actor, target, distance, width, rings=(), ball=None):
    """actor and target: (cells, pose, direction); with no target (None) the actor stands in the middle. distance: units from the actor to the target.
    rings: (on_target, radius in units, colour). ball: (ramp, start height, end height) or None."""
    if distance <= 0:
        raise ValueError(f"distance must be above 0, not {distance}")
    span = distance * PPU
    if span >= width:
        raise ValueError(f"distance {distance} is {span:.0f} px and does not fit a {width} px scene")
    left, right = int((width - span) / 2), int((width + span) / 2)
    if target is None:
        left = width // 2
    torch = (-2.2, 2.2, -1.6)
    lit, _ = shade(floor_layers(width, SCENE_HEIGHT), PROP_LOOK, (width / 2, FEET_Y), PPU, torch, stepped=True, sun=True)
    for on_target, radius, colour in rings:
        floor_ring(lit, right if on_target else left, radius, colour)
    for who, x in ((actor, left), (target, right)):
        if who is not None:
            _stand(lit, who, x, torch)
    if ball is not None:
        ramp, start, end = ball
        apex = min(APEX_MAX, max(APEX_MIN, APEX_PER_UNIT * distance))
        for puff in range(TRAIL_PUFFS, -1, -1):
            s = BALL_AT - puff * TRAIL_STEP
            centre = (left + span * s, FEET_Y - arc_height(start, end, apex, s) * PPU * COS)
            size = BALL_PX if puff == 0 else max(3, round(TRAIL_PX * (1.15 - puff * 0.13)))
            blob(lit, centre, size, ramp)
    return Image.fromarray((np.clip(lit, 0, 1) * 255).astype(np.uint8), "RGB")


def _stand(picture, who, x, torch):
    cells, pose, direction = who
    layers = cells.layers("game", pose, direction)
    colour, mask = shade(layers, cells.look(pose), cells.anchor, cells.ppu, torch, stepped=True)
    ax, ay = (int(a) for a in cells.anchor)
    h, w = picture.shape[:2]
    ys, xs = np.mgrid[0:mask.shape[0], 0:mask.shape[1]]
    shadow = ((xs - ax) / 8.0) ** 2 + ((ys - ay) / 3.5) ** 2 < 1
    for y, xx in zip(*np.where(mask | shadow)):
        ty, tx = FEET_Y + y - ay, x + xx - ax
        if 0 <= ty < h and 0 <= tx < w:
            picture[ty, tx] = colour[y, xx] if mask[y, xx] else picture[ty, tx] * 0.5
