"""
The Gnashing Coffer: our dungeon chest with teeth and eyes. Shared by the design sheet (enemy_designs.py) and the sprite exporter
(export_sprites.py).
"""
import math

from hollow_warden import add_mesh, ball


def add_mouth(chest, lid, flat_material):
    """Adds the teeth, throat and eyes to the two halves of the chest. Returns (every part, the eyes alone).
    `flat_material(name, colour)` makes a plain unlit material. Positions are in the chest model's own space."""
    ivory = flat_material("flat_teeth", (0.95, 0.90, 0.74))
    dark = flat_material("flat_throat", (0.035, 0.008, 0.02))
    light = flat_material("glow_coffer", (1.0, 0.85, 0.25))
    parts, eyes = [], []

    def tooth(parent, x, y, z, length, radius, inward):
        """A four-sided spike at (x, y, z) in the parent's space; a negative length points down."""
        base = [(x - radius, y, z), (x, y - radius, z), (x + radius, y, z), (x, y + radius, z)]
        tip = (x + inward[0], y + inward[1], z + length)
        polygons = [(i, (i + 1) % 4, 4) for i in range(4)]
        spike = add_mesh("tooth", base + [tip], polygons, ivory)
        spike.parent = parent
        parts.append(spike)

    for x in (-0.56, 0.0, 0.56):
        tooth(chest, x, -0.52, 0.52, 0.46, 0.20, (0, 0.02))
    for x in (-0.28, 0.28):
        tooth(lid, x, -1.08, 0.04, -0.46, 0.20, (0, 0.02))
    for side in (-1, 1):
        for y in (-0.2, 0.12):
            tooth(chest, side * 0.68, y, 0.52, 0.24, 0.10, (-side * 0.02, 0))
    throat = add_mesh("throat", [(-0.68, -0.5, 0.50), (0.68, -0.5, 0.50), (0.68, 0.48, 0.50), (-0.68, 0.48, 0.50)], [(0, 1, 2, 3)], dark)
    throat.parent = chest
    parts.append(throat)
    for side in (-1, 1):
        eye = ball("eye", (side * 0.29, -0.16, 0.74), 0.20, light)
        eye.parent = chest
        parts.append(eye)
        eyes.append(eye)
    return parts, eyes


# The game's animations, one pose a frame: (lid angle in degrees, tilt in degrees, positive = nose up). The hop's height is not in the
# sprites: the game moves it (GameConfig.CofferHopHeight).
ANIMATIONS = {
    "idle": dict(loop=True, frames=((-48, 0), (-44, 0), (-40, 0), (-42, 0), (-46, 0), (-52, 0))),
    # One hop and the rest after it, in step with GameConfig.CofferHopTicks + CofferRestTicks: take-off to landing, then still.
    "walk": dict(loop=True, frames=((-40, 14), (-55, 12), (-68, 4), (-60, -6), (-44, -10), (-34, 0))),
    # GameConfig.CofferWakeTicks, 15 ticks = 6 frames: the lid flies up.
    "wake": dict(loop=False, frames=((-16, 0), (-55, 6), (-85, 12), (-70, 8), (-56, 4), (-48, 0))),
    # GameConfig.CofferGapeTicks, 9 ticks = 3.6 frames of gape; frame 4 snaps shut.
    "attack": dict(loop=False, frames=((-60, 10), (-74, 17), (-80, 20), (-80, 20), (-6, -14), (-2, -8), (-28, 0), (-46, 0))),
    "hit": dict(loop=False, frames=((-52, 24), (-52, 16), (-50, 8), (-48, 0))),
    "die": dict(loop=False, frames=((-52, 20), (-80, 16), (-100, 10), (-115, 4), (-125, 0), (-125, 0))),
}
# The last frames of "die" are an empty open chest: no teeth, throat or eyes.
EMPTY_FROM_FRAME = 4


def place(root, lid, chest, lid_angle, tilt, direction, scale, mesh_bounds, update, hop=0.0):
    """Poses the chest: scale, hop height, lid angle, tilt and facing (direction in steps of 45 degrees)."""
    root.scale = (scale,) * 3
    lid.rotation_euler.x = math.radians(lid_angle)
    root.rotation_euler = (math.radians(-tilt), 0, math.radians(direction * 45))
    root.location.z = hop
    update()
    lo, _ = mesh_bounds([chest])
    root.location.z += max(0.0, -lo.z)          # a tilted chest stands on its lower edge
