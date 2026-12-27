"""
The Slag Crawler: a low, wide beast of cooling rock with glowing cracks, modelled and posed here. Used by the sprite exporter
(export_sprites.py). It faces -y; z is up; lengths are units.
"""
import math
import random

import bpy

from hollow_warden import add_mesh, ball

SHELL_HALF_WIDTH, SHELL_HALF_LENGTH, SHELL_HEIGHT = 0.56, 0.60, 0.48
SHELL_BASE = 0.20                       # the underside of the shell
SHELL_RINGS, SHELL_SEGMENTS = 4, 11
SHELL_JITTER = 0.10                     # how uneven the rock is, as a share of the radius
# Colours are linear light, so they look lighter in the sprite than the numbers suggest.
ROCK = ((0.070, 0.055, 0.065), (0.040, 0.030, 0.040), (0.125, 0.100, 0.110))
LEG = (0.050, 0.035, 0.050)
TOOTH = (0.80, 0.72, 0.60)
# The glow at rest and as it is about to bite: cracks, then eyes and throat.
CRACK_DIM, CRACK_BRIGHT, CRACK_OUT = (0.90, 0.17, 0.01), (1.0, 0.80, 0.22), (0.030, 0.015, 0.018)
EYE_DIM, EYE_BRIGHT = (1.0, 0.55, 0.04), (1.0, 0.95, 0.55)
HEAD_AT = (0.0, -0.64, 0.36)
HEAD_RADIUS = 0.25
CRACK_WIDTH = 0.085
CRACK_LIFT = 1.05                       # the cracks sit this far out of the rock, or its unevenness would swallow them
# Each crack is a path over the shell as (turn round it, rise up it) in degrees; turn 0 is the front.
CRACKS = (((0, 12), (8, 42), (-18, 62), (-6, 88)), ((8, 42), (45, 50), (70, 24), (96, 30)), ((-18, 62), (-55, 40), (-88, 46), (-100, 14)),
          ((45, 50), (110, 66), (150, 34), (176, 40)), ((-55, 40), (-130, 55), (-160, 22)))
SPIKES = ((0, 88, 0.30), (120, 60, 0.26), (-125, 58, 0.24), (55, 66, 0.20), (-50, 68, 0.18), (180, 42, 0.20))  # turn, rise, length
LEG_SIDES = (-1, 1)
LEG_ROWS = (-0.34, 0.06, 0.42)          # along y
LEG_HIP_X, LEG_KNEE_X, LEG_FOOT_X = 0.40, 0.68, 0.74

# The game's animations, one pose a frame: (stride phase 0..1 or None, head forward, jaw open 0..1, glow 0..1, body lift).
# "attack" is played from the warning: the client spreads frames 0 to 4 over slag_crawler.wind_up_ticks, so frame 5 is the bite.
ANIMATIONS = {
    "idle": dict(loop=True, frames=tuple((None, 0.0, 0.25, g, lift) for g, lift in
                                         ((0.0, 0.0), (0.05, 0.01), (0.12, 0.02), (0.18, 0.02), (0.10, 0.01), (0.04, 0.0)))),
    "walk": dict(loop=True, frames=tuple((i / 8, 0.0, 0.25, 0.08, 0.02 * (i % 2)) for i in range(8))),
    "attack": dict(loop=False, frames=((None, -0.02, 0.4, 0.25, 0.03), (None, -0.05, 0.55, 0.45, 0.06), (None, -0.08, 0.75, 0.65, 0.09),
                                       (None, -0.10, 0.9, 0.85, 0.11), (None, -0.10, 1.0, 1.0, 0.12), (None, 0.22, 0.05, 1.0, -0.03),
                                       (None, 0.16, 0.2, 0.6, -0.02), (None, 0.06, 0.25, 0.25, 0.0))),
    "hit": dict(loop=False, frames=((None, -0.12, 0.8, 0.6, -0.04), (None, -0.09, 0.6, 0.35, -0.02), (None, -0.04, 0.4, 0.15, 0.0),
                                    (None, 0.0, 0.25, 0.0, 0.0))),
    "die": dict(loop=False, frames=((None, -0.08, 1.0, 0.7, 0.05), (None, 0.0, 0.9, 0.3, -0.05), (None, 0.04, 0.6, -0.3, -0.12),
                                    (None, 0.05, 0.5, -0.7, -0.18), (None, 0.05, 0.45, -1.0, -0.20), (None, 0.05, 0.45, -1.0, -0.20))),
}


def _mix(a, b, t):
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def _on_shell(turn, rise, scale=1.0):
    t, r = math.radians(turn), math.radians(rise)
    return (math.sin(t) * math.cos(r) * SHELL_HALF_WIDTH * scale, -math.cos(t) * math.cos(r) * SHELL_HALF_LENGTH * scale,
            SHELL_BASE + math.sin(r) * SHELL_HEIGHT * scale)


def _beam(name, start, end, start_width, end_width, material):
    """A four-sided beam between two points; an end of width 0 makes a spike."""
    direction = [b - a for a, b in zip(start, end)]
    length = math.sqrt(sum(d * d for d in direction))
    d = [c / length for c in direction]
    side = (-d[1], d[0], 0.0) if abs(d[2]) < 0.9 else (1.0, 0.0, 0.0)
    norm = math.sqrt(sum(c * c for c in side))
    side = [c / norm for c in side]
    other = (d[1] * side[2] - d[2] * side[1], d[2] * side[0] - d[0] * side[2], d[0] * side[1] - d[1] * side[0])
    verts = []
    for point, width in ((start, start_width), (end, end_width)):
        for u, v in ((1, 0), (0, 1), (-1, 0), (0, -1)):
            verts.append(tuple(p + (u * s + v * o) * width / 2 for p, s, o in zip(point, side, other)))
    faces = [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)] + [(3, 2, 1, 0), (4, 5, 6, 7)]
    return add_mesh(name, verts, faces, material)


def _shell(materials):
    """A dome of uneven facets in three shades of rock. Seeded, so every export is the same."""
    rng = random.Random(7)
    verts = []
    for ring in range(SHELL_RINGS):
        for s in range(SHELL_SEGMENTS):
            jitter = 1.0 + rng.uniform(-SHELL_JITTER, SHELL_JITTER)
            verts.append(_on_shell(360 * (s + 0.5 * (ring % 2)) / SHELL_SEGMENTS, 90 * ring / SHELL_RINGS, jitter))
    top = len(verts)
    verts.append(_on_shell(0, 90))
    bottom = len(verts)
    verts.append((0.0, 0.0, SHELL_BASE - 0.06))
    faces = []
    for ring in range(SHELL_RINGS - 1):
        for s in range(SHELL_SEGMENTS):
            a, b = ring * SHELL_SEGMENTS + s, ring * SHELL_SEGMENTS + (s + 1) % SHELL_SEGMENTS
            faces.append((a, b, b + SHELL_SEGMENTS, a + SHELL_SEGMENTS))
    for s in range(SHELL_SEGMENTS):
        a, b = (SHELL_RINGS - 1) * SHELL_SEGMENTS + s, (SHELL_RINGS - 1) * SHELL_SEGMENTS + (s + 1) % SHELL_SEGMENTS
        faces.append((a, b, top))
        faces.append(((s + 1) % SHELL_SEGMENTS, s, bottom))
    shell = add_mesh("shell", verts, faces, materials[0])
    for m in materials[1:]:
        shell.data.materials.append(m)
    for polygon in shell.data.polygons:
        polygon.material_index = rng.randrange(len(materials))
    return shell


def build(flat_material):
    """Makes the model. Returns a handle for `pose`."""
    rock = [flat_material(f"flat_rock{i}", colour) for i, colour in enumerate(ROCK)]
    leg = flat_material("flat_leg", LEG)
    tooth = flat_material("flat_tooth", TOOTH)
    crack = flat_material("glow_crack", CRACK_DIM)
    eye = flat_material("glow_eye", EYE_DIM)

    root = bpy.data.objects.new("crawler_root", None)
    bpy.context.collection.objects.link(root)
    body = bpy.data.objects.new("crawler_body", None)
    bpy.context.collection.objects.link(body)
    body.parent = root
    head = bpy.data.objects.new("crawler_head", None)
    bpy.context.collection.objects.link(head)
    head.parent = body

    def under(parent, ob):
        ob.parent = parent
        return ob

    under(body, _shell(rock))
    for n, path in enumerate(CRACKS):
        for (t0, r0), (t1, r1) in zip(path, path[1:]):
            under(body, _beam(f"crack{n}", _on_shell(t0, r0, CRACK_LIFT), _on_shell(t1, r1, CRACK_LIFT), CRACK_WIDTH, CRACK_WIDTH, crack))
    for turn, rise, length in SPIKES:
        base = _on_shell(turn, rise, 0.9)
        out = _on_shell(turn, rise, 0.9 + length / SHELL_HEIGHT)
        under(body, _beam("spike", base, (out[0], out[1], out[2] + length / 2), 0.20, 0.0, rock[2]))

    x, y, z = HEAD_AT
    under(head, ball("skull", (x, y, z + 0.05), HEAD_RADIUS, rock[2], squash=0.8))
    for side in (-1, 1):
        under(head, ball("eye", (side * 0.11, y - 0.19, z + 0.14), 0.065, eye))
        under(head, _beam("fang", (side * 0.12, y - 0.21, z), (side * 0.11, y - 0.23, z - 0.13), 0.09, 0.0, tooth))
    under(head, ball("throat", (x, y - 0.02, z - 0.06), HEAD_RADIUS * 0.66, crack, squash=0.6))
    jaw = bpy.data.objects.new("crawler_jaw", None)
    bpy.context.collection.objects.link(jaw)
    jaw.parent = head
    jaw.location = (x, y + 0.12, z - 0.08)          # the hinge; the jaw's parts are placed from it
    under(jaw, ball("chin", (0.0, -0.16, -0.07), HEAD_RADIUS * 0.75, rock[1], squash=0.45))
    for tx in (-0.09, 0.0, 0.09):
        under(jaw, _beam("tooth", (tx, -0.32, -0.05), (tx, -0.33, 0.06), 0.07, 0.0, tooth))

    legs = []
    for side in LEG_SIDES:
        for row, along in enumerate(LEG_ROWS):
            hip = bpy.data.objects.new("crawler_leg", None)
            bpy.context.collection.objects.link(hip)
            hip.parent = root
            hip.location = (side * LEG_HIP_X, along, SHELL_BASE + 0.08)
            knee = (side * (LEG_KNEE_X - LEG_HIP_X), 0.0, 0.06)
            foot = (side * (LEG_FOOT_X - LEG_HIP_X), 0.0, -(SHELL_BASE + 0.08))
            under(hip, _beam("thigh", (0, 0, 0), knee, 0.17, 0.13, leg))
            under(hip, _beam("shin", knee, foot, 0.13, 0.07, leg))
            legs.append((hip, side, row))
    return dict(root=root, body=body, head=head, jaw=jaw, legs=legs, crack=crack, eye=eye)


def _set_colour(material, colour):
    emission = next(n for n in material.node_tree.nodes if n.type == "EMISSION")
    emission.inputs["Color"].default_value = (*colour, 1.0)


def pose(model, stride, head_forward, jaw_open, glow, lift, direction):
    """One frame. `glow` runs from -1 (gone out) through 0 (at rest) to 1 (about to bite); `direction` is in steps of 45 degrees."""
    model["root"].rotation_euler.z = math.radians(direction * 45)
    model["body"].location.z = lift
    model["head"].location.y = -head_forward
    model["jaw"].rotation_euler.x = math.radians(jaw_open * 50)
    for hip, side, row in model["legs"]:
        # Legs that are neighbours, along a side or across the body, are half a stride apart.
        phase = 0.0 if stride is None else stride + 0.5 * ((row + (side > 0)) % 2)
        swing = 0.0 if stride is None else math.sin(2 * math.pi * phase)
        raise_ = 0.0 if stride is None else max(0.0, math.cos(2 * math.pi * phase))
        hip.rotation_euler = (0.0, -side * math.radians(14 * raise_ + min(0.0, lift) * 60), side * math.radians(20 * swing))
    _set_colour(model["crack"], _mix(CRACK_DIM, CRACK_BRIGHT, glow) if glow >= 0 else _mix(CRACK_DIM, CRACK_OUT, -glow))
    _set_colour(model["eye"], _mix(EYE_DIM, EYE_BRIGHT, glow) if glow >= 0 else _mix(EYE_DIM, CRACK_OUT, -glow))
