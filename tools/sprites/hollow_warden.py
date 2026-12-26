"""
How the Hollow Warden is made from the KayKit Knight: no head or cape, a black hollow with two pale lights under a smaller
helmet, a longer blade and tarnished armour. Used by the game's sprites (export_sprites.py) and the design sheets
(enemy_designs.py), so both show the same figure.
"""
import math
import bpy
import numpy as np

SOURCE_HEIGHT = 2.15                                    # units; the hero is 1.8
WEAPON_SCALE = 1.35                                     # the hero's sword, as a two-handed blade
HELMET_SCALE, NECK = 0.80, (0.0, 0.0, 1.22)
REMOVED = ("Knight_Head", "Knight_Cape")
VERDIGRIS = np.array([0.30, 0.62, 0.52])                # the hero's red cloth and straps, gone green
RED_FROM = 0.05                                         # a pixel is red cloth when red leads green by this much; lower also takes the leather
# tarnished brass instead of the hero's blue steel; over the hero's grade
GRADE_CHANGES = dict(sat=1.1, grey_tint=(1.0, 0.95, 0.74), gain=0.62)


def ball(name, centre, radius, material, squash=1.0, segments=14, rings=8):
    """A sphere with its vertices at `centre`, so its object stays at the origin."""
    verts, polygons = [], []
    for r in range(rings + 1):
        polar = math.pi * r / rings
        for s in range(segments):
            turn = 2 * math.pi * s / segments
            verts.append((centre[0] + radius * math.sin(polar) * math.cos(turn), centre[1] + radius * math.sin(polar) * math.sin(turn),
                          centre[2] + radius * squash * math.cos(polar)))
    for r in range(rings):
        for s in range(segments):
            n = (s + 1) % segments
            polygons.append((r * segments + s, (r + 1) * segments + s, (r + 1) * segments + n, r * segments + n))
    return add_mesh(name, verts, polygons, material)


def add_mesh(name, verts, polygons, material):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], polygons)
    me.materials.append(material)
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    return ob


def bind(ob, arm, bone):
    """Moves an object, modelled in the rest pose, rigidly with one bone."""
    ob.parent = arm
    group = ob.vertex_groups.new(name=bone)
    group.add(range(len(ob.data.vertices)), 1.0, "REPLACE")
    ob.modifiers.new("rig", "ARMATURE").object = arm


def _shrink(ob, pivot, factor):
    for v in ob.data.vertices:
        v.co = [p + (c - p) * factor for p, c in zip(pivot, v.co)]


def dress(arm, meshes, flat_material):
    """Changes the imported knight into the warden. `flat_material(name, colour)` makes a plain unlit material.
    Returns (the body meshes kept, the hollow and the eyes, the eyes alone)."""
    for m in [m for m in meshes if m.name in REMOVED]:
        meshes.remove(m)
        bpy.data.objects.remove(m)
    for m in meshes:
        if m.name.startswith("Knight_Helmet"):
            _shrink(m, NECK, HELMET_SCALE)
    hollow = ball("hollow", (0, 0.0, 1.60), 0.36, flat_material("flat_hollow", (0.012, 0.010, 0.020)))
    light = flat_material("glow_warden", (0.25, 1.0, 0.72))
    eyes = [ball("eye", (side * 0.14, -0.33, 1.55), 0.075, light, squash=0.75) for side in (-1, 1)]
    for part in [hollow] + eyes:
        bind(part, arm, "head")
    return meshes, [hollow] + eyes, eyes


def recolour(colour, mask, grade_spec, grade, luma):
    """Turns the red cloth green, then applies the warden's grade (the hero's with GRADE_CHANGES)."""
    red = np.clip((colour[..., 0] - colour[..., 1] - RED_FROM) / 0.15, 0.0, 1.0)[..., None]
    green = VERDIGRIS * (luma(colour)[..., None] * 1.6)
    return grade(colour * (1 - red) + green * red, mask, dict(grade_spec, **GRADE_CHANGES))
