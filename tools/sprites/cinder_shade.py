"""
How the Cinder Shade is made from the banshee: her shape in charcoal above and embers below, with two pale amber eyes.
Used by the game's sprites (export_sprites.py) and the design sheets (enemy_designs.py), so both show the same figure.
The ball of fire it gathers is not in the game's sprites: the client draws it, as it does a ball in flight.
"""
import numpy as np
from hollow_warden import ball, bind

EYE_COLOUR = (1.0, 0.80, 0.30)
EYE_RADIUS = 0.085
HEAT_TOP = 1.7                                          # units: above this height there is no glow from below
RAMP_AT = (0.0, 0.30, 0.55, 0.80, 1.0)
RAMP = np.array([(0.09, 0.05, 0.07), (0.36, 0.08, 0.05), (0.80, 0.24, 0.05), (1.0, 0.56, 0.14), (1.0, 0.76, 0.34)])
BURNT_OUT = 0.45                                        # the heat left in a dead one
# The game's export renders the eyes in a colour nothing else has, so that the recolour can find their pixels.
EYE_MARK = (1.0, 0.0, 1.0)
EYE_MARK_LEAD = 0.35                                    # red and blue both lead green by this much in an eye pixel; her skin does not
EYE_PIXEL = np.array([1.0, 0.91, 0.58])                 # EYE_COLOUR as a render shows it


def add_eyes(arm, meshes, flat_material, mesh_bounds, colour=EYE_COLOUR):
    """Puts the eyes on the banshee's head. `flat_material(name, colour)` makes a plain unlit material, `mesh_bounds(objects)`
    gives their world box. Returns the eyes."""
    head = next(m for m in meshes if m.name.endswith("Head"))
    lo, hi = mesh_bounds([head])
    light = flat_material("glow_eye", colour)
    points = [head.matrix_world @ v.co for v in head.data.vertices]
    eyes = []
    for side in (-1, 1):
        x, z = (lo.x + hi.x) / 2 + side * 0.16 * (hi.x - lo.x), lo.z + 0.60 * (hi.z - lo.z)
        front = min(p.y for p in points if abs(p.x - x) < 0.08 and abs(p.z - z) < 0.08)
        eye = ball("eye", (x, front - 0.04, z), EYE_RADIUS, light)
        bind(eye, arm, "head")
        eyes.append(eye)
    return eyes


def recolour(colour, mask, height_units, dead, luma):
    """Charcoal at the head to embers at the hem; `height_units` is each pixel's height above the ground."""
    brightness = luma(colour)
    low = 1.0 - np.clip(height_units / HEAT_TOP, 0.0, 1.0)              # 1 at the ground, 0 at her head
    heat = np.clip((0.35 + 0.35 * low) * brightness + 0.80 * low ** 1.6, 0.0, 1.0)
    if dead:
        heat = heat * BURNT_OUT
    embers = np.stack([np.interp(heat, RAMP_AT, RAMP[:, c]) for c in range(3)], axis=-1)
    eye = (colour[..., 0] - colour[..., 1] > EYE_MARK_LEAD) & (colour[..., 2] - colour[..., 1] > EYE_MARK_LEAD)
    if not dead:
        embers = np.where(eye[..., None], EYE_PIXEL, embers)
    return np.where(mask[..., None], embers, colour)
