"""
Renders the poses for the enemy design sheets (and the hero's cast options) in docs/enemy-designs. Runs in Blender without a window:

    blender -b --python tools/sprites/enemy_designs.py -- --out build/enemy-designs
    python3 tools/sprites/enemy_design_sheets.py --cells build/enemy-designs --out docs/enemy-designs

Design pictures only: the game does not read any of this. It uses the sprite exporter's own camera, passes, grade and
outline (export_sprites.py), so the small pictures are the pixels an export would give. Each subject is written as one
.npz file; the second script lights the cells and lays out the sheets.

Every pose is rendered twice: at the game's pixel size, and LARGE times bigger to judge the shapes.
"""
import argparse, math, os, sys, tempfile
import bpy
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import export_sprites as ex
import faces

LARGE = 5               # the big pictures: this many times the game's pixels
GAME_SS, LARGE_SS = 4, 2
CHAR_ZOOM = ex.JOBS["hero"]["char_zoom"]      # characters are drawn this much bigger than the room
THREE_QUARTER = 7       # the direction the key poses are shown in: turned 45 degrees to the screen's left, so the sword arm is in front
FACINGS = range(8)
GLOW_PREFIX = "glow"    # materials with this name prefix also go into the glow pass
GLOW_COVERAGE = 0.35    # a game pixel glows when this share of it does; higher loses the eyes at game size

HERO = ex.JOBS["hero"]
BANSHEE = ex.JOBS["banshee"]


# ---- helpers ----

def flat_material(name, colour):
    """A plain colour; to_emission is not needed, and the glow pass finds glowing ones by GLOW_PREFIX."""
    def build(nt, em):
        em.inputs["Color"].default_value = (*colour, 1.0)
    return ex.data_material(name, build)


def add_mesh(name, verts, polygons, material):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], polygons)
    me.materials.append(material)
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    return ob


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


def bind(ob, arm, bone):
    """Moves an object, modelled in the rest pose, rigidly with one bone."""
    ob.parent = arm
    group = ob.vertex_groups.new(name=bone)
    group.add(range(len(ob.data.vertices)), 1.0, "REPLACE")
    ob.modifiers.new("rig", "ARMATURE").object = arm


def scale_mesh(ob, pivot, factor):
    p = Vector(pivot)
    for v in ob.data.vertices:
        v.co = p + (v.co - p) * factor


def fit_height(arm, body, height):
    """Scales a character so that `body` is `height` units tall and stands on the ground."""
    lo, hi = ex.mesh_bounds(body)
    k = height / (hi.z - lo.z)
    arm.scale = (k, k, k)
    bpy.context.view_layer.update()
    lo, _ = ex.mesh_bounds(body)
    arm.location.z -= lo.z
    bpy.context.view_layer.update()


def unlit():
    for m in bpy.data.materials:
        if m.users and not m.name.startswith(("pass_", GLOW_PREFIX, "flat")):
            ex.to_emission(m)


# ---- subjects: each builds a scene and poses it ----

class Hero:
    """The hero as he is in the game: the ruler for the others."""
    size, anchor, height_scale, zoom = HERO["size"], HERO["anchor"], HERO["height_scale"], CHAR_ZOOM
    poses = {"idle": ("Idle_A", 0.0)}
    turns = {"idle": FACINGS}
    source_height = HERO["target_height"]
    anim_files = HERO["anim_files"]

    def build(self):
        self.arm, meshes = ex.import_model(HERO["source"])
        self.actions = ex.load_actions(self.anim_files)
        body = self.dress(meshes)
        for path, bone in HERO["attach"]:
            for weapon in ex.attach(self.arm, path, bone):
                self.hold(weapon, self.arm.data.bones[bone])
        unlit()
        self.arm.rotation_mode = "XYZ"
        self.arm.animation_data_create()
        self.pose("idle")
        fit_height(self.arm, body, self.source_height)

    def dress(self, meshes):
        return meshes

    def hold(self, weapon, bone):
        """The hero's sword stays as the exporter attaches it, because that is how he looks in the game."""

    def pose(self, name):
        action_name, t = self.poses[name]
        action = self.actions[action_name]
        ex.set_action(self.arm, action)
        first, last = action.frame_range
        bpy.context.scene.frame_set(int(round(first + (last - first) * t)))

    def turn(self, direction):
        self.arm.rotation_euler.z = math.radians(direction * 45)

    def recolour(self, colour, mask, height, name, direction, large):
        colour = ex.grade(colour, mask, HERO["grade"])
        return colour if large else faces.paint_eyes(colour, mask, direction)


def hold_level(weapon, bone):
    """The importer turns a weapon's blade from +y to +z, so the exporter's plain attach leaves it a quarter turn off the hand
    (and a bone length ahead, at the bone's tail). This turns it back; without it the blade never comes down in the attack."""
    weapon.rotation_euler = (math.radians(-90), 0, 0)
    weapon.location = (0, -bone.length, 0)


# row: (action, how the sword is held)
CAST_OPTIONS = {"Throw": ("Throw", "exported"), "Shoot": ("Ranged_Magic_Shoot", "exported"), "Raise": ("Ranged_Magic_Raise", "exported"),
                "Spellcasting": ("Ranged_Magic_Spellcasting", "exported"), "Shoot, no sword": ("Ranged_Magic_Shoot", "hidden"),
                "Shoot, sword turned": ("Ranged_Magic_Shoot", "turned")}
CAST_MOMENTS = (0.0, 0.2, 0.4, 0.6, 0.8, 1.0)      # share of the action's length; the sheet script lists the same ones


class HeroCast(Hero):
    """The hero's cast: the action in the game today beside the other throwing and magic actions of the same CC0 pack."""
    size, anchor = (96, 88), (48, 60)
    anim_files = HERO["anim_files"] + [ex.A("reference", "KayKit_Character_Animations_1.1", "Animations", "gltf", "Rig_Medium", "Rig_Medium_CombatRanged.glb")]
    poses = {"idle": ("Idle_A", 0.0), **{f"{row} {t:.1f}": (action, t) for row, (action, _) in CAST_OPTIONS.items() for t in CAST_MOMENTS}}
    turns = {}

    def hold(self, weapon, bone):
        self.weapon, self.bone = weapon, bone

    def pose(self, name):
        super().pose(name)
        _, held = CAST_OPTIONS.get(name.rsplit(" ", 1)[0], ("", "exported"))
        self.weapon.hide_render = held == "hidden"
        self.weapon.rotation_euler = self.weapon.location = (0, 0, 0)
        if held == "turned":
            hold_level(self.weapon, self.bone)

    def recolour(self, colour, mask, height, name, direction, large):
        return ex.grade(colour, mask, HERO["grade"])


class HollowWarden(Hero):
    """The Knight without head and cape: a black hollow with two lights in a smaller helmet, on a bigger body."""
    size, anchor, height_scale = (112, 104), (56, 62), 3.4
    source_height = 2.15             # units; the hero is 1.8
    weapon_scale = 1.35              # the hero's sword, as a two-handed blade
    helmet_scale, neck = 0.80, (0.0, 0.0, 1.22)
    poses = {"idle": ("Melee_2H_Idle", 0.0), "walk 1": ("Walking_C", 0.0), "walk 2": ("Walking_C", 0.5),
             "wind-up": ("Melee_2H_Attack_Chop", 0.35), "strike": ("Melee_2H_Attack_Chop", 0.52),
             "hurt": ("Hit_A", 0.35), "falling": ("Death_A", 0.45), "dead": ("Death_A", 1.0)}
    grade = dict(HERO["grade"], sat=1.1, grey_tint=(1.0, 0.95, 0.74), gain=0.62)       # tarnished brass instead of the hero's blue steel
    verdigris = np.array([0.30, 0.62, 0.52])                # the hero's red cloth and straps, gone green
    red_from = 0.05                                         # a pixel is red cloth when red leads green by this much; lower also takes the leather

    def dress(self, meshes):
        removed = [m for m in meshes if m.name in ("Knight_Head", "Knight_Cape")]
        kept = [m for m in meshes if m not in removed]
        for m in removed:
            bpy.data.objects.remove(m)
        for m in kept:
            if m.name.startswith("Knight_Helmet"):
                scale_mesh(m, self.neck, self.helmet_scale)
        hollow = flat_material("flat_hollow", (0.012, 0.010, 0.020))
        light = flat_material("glow_warden", (0.25, 1.0, 0.72))
        bind(ball("hollow", (0, 0.0, 1.60), 0.36, hollow), self.arm, "head")
        self.eyes = [ball("eye", (side * 0.14, -0.33, 1.55), 0.075, light, squash=0.75) for side in (-1, 1)]
        for eye in self.eyes:
            bind(eye, self.arm, "head")
        return kept

    def hold(self, weapon, bone):
        hold_level(weapon, bone)
        weapon.scale = (self.weapon_scale,) * 3

    def pose(self, name):
        super().pose(name)
        for eye in self.eyes:
            eye.hide_render = name == "dead"                # the lights go out

    def recolour(self, colour, mask, height, name, direction, large):
        red = np.clip((colour[..., 0] - colour[..., 1] - self.red_from) / 0.15, 0.0, 1.0)[..., None]
        green = self.verdigris * (ex.luma(colour)[..., None] * 1.6)
        return ex.grade(colour * (1 - red) + green * red, mask, self.grade)


class Banshee:
    """The banshee as exported for the game."""
    size, anchor, height_scale, zoom = BANSHEE["size"], BANSHEE["anchor"], BANSHEE["height_scale"], CHAR_ZOOM
    poses = {"idle": ("float", 0.0)}
    turns = {"idle": [THREE_QUARTER]}

    def build(self):
        self.arm, self.meshes = ex.import_model(BANSHEE["source"])
        self.arm.rotation_mode = "XYZ"
        for m in bpy.data.materials:
            if m.users:
                ex.to_emission(m, BANSHEE["texture_tint"])
        self.arm.animation_data_create()
        ex.banshee_pose(self.arm, "float", 0.0)
        ex.fill_banshee_gap(self.arm)
        self.rest_turn = self.arm.rotation_euler.z

    def pose(self, name):
        ex.banshee_pose(self.arm, *self.poses[name])

    def turn(self, direction):
        self.arm.rotation_euler.z = self.rest_turn + math.radians(direction * 45)

    def recolour(self, colour, mask, height, name, direction, large):
        return ex.grade(ex.lighten_dark(colour, mask, BANSHEE["lift"]), mask, BANSHEE["grade"])


class CinderShade(Banshee):
    """The banshee's shape as charcoal above and embers below, with a ball of fire in the hands for the throw."""
    size, anchor = (64, 58), (32, 44)
    poses = {"idle": ("float", 0.0), "drift": ("float", 0.3), "gather": ("cast", 0.25), "throw": ("cast", 0.65),
             "hurt": ("hit", 0.45), "falling": ("die", 0.45), "dead": ("die", 1.0)}
    turns = {"idle": FACINGS}
    ball_radius = {"gather": 0.13, "throw": 0.21}       # units: the ball grows while it is held, which is the warning
    ramp_at = (0.0, 0.30, 0.55, 0.80, 1.0)
    ramp = np.array([(0.09, 0.05, 0.07), (0.36, 0.08, 0.05), (0.80, 0.24, 0.05), (1.0, 0.56, 0.14), (1.0, 0.76, 0.34)])

    def build(self):
        super().build()
        lo, hi = ex.mesh_bounds([m for m in self.meshes if m.name.endswith("Head")])
        self.eyes = []
        eye_light = flat_material("glow_eye", (1.0, 0.80, 0.30))
        head = next(m for m in self.meshes if m.name.endswith("Head"))
        points = [head.matrix_world @ v.co for v in head.data.vertices]
        for side in (-1, 1):
            x, z = (lo.x + hi.x) / 2 + side * 0.16 * (hi.x - lo.x), lo.z + 0.60 * (hi.z - lo.z)
            front = min(p.y for p in points if abs(p.x - x) < 0.08 and abs(p.z - z) < 0.08)
            eye = ball("eye", (x, front - 0.04, z), 0.085, eye_light)
            bind(eye, self.arm, "head")
            self.eyes.append(eye)
        self.fire = ball("fire", (0, 0, 0), 1.0, flat_material("glow_fire", (1.0, 0.62, 0.18)))

    def pose(self, name):
        super().pose(name)
        radius = self.ball_radius.get(name, 0.0)
        self.fire.hide_render = radius == 0.0
        self.fire_radius = radius
        for eye in self.eyes:
            eye.hide_render = name == "dead"

    def turn(self, direction):
        super().turn(direction)
        bpy.context.view_layer.update()
        hands = [self.arm.matrix_world @ self.arm.pose.bones[f"handslot.{s}"].head for s in ("l", "r")]
        self.fire.location = (hands[0] + hands[1]) / 2 + Vector((0, 0, 0.10))
        self.fire.scale = (max(self.fire_radius, 1e-3),) * 3

    def recolour(self, colour, mask, height, name, direction, large):
        brightness = ex.luma(colour)
        low = 1.0 - np.clip(height[..., 0] * self.height_scale / 1.7, 0.0, 1.0)      # 1 at the ground, 0 at her head
        heat = np.clip((0.35 + 0.35 * low) * brightness + 0.80 * low ** 1.6, 0.0, 1.0)
        if name == "dead":
            heat *= 0.45                                                             # burnt out
        embers = np.stack([np.interp(heat, self.ramp_at, self.ramp[:, c]) for c in range(3)], axis=-1)
        return np.where(mask[..., None], embers, colour)


class GnashingCoffer:
    """The dungeon chest. Shut it is the plain chest, drawn at the chest's own size; awake it has teeth and eyes and is drawn
    at the characters' size, so it swells a little as it wakes."""
    size, anchor, height_scale, zoom = (64, 62), (32, 42), 2.4, CHAR_ZOOM
    width = ex.JOBS["chest"]["width"]
    # name: (lid angle in degrees, hop height in units, tilt in degrees (positive = nose up), awake)
    poses = {"disguised": (0, 0.0, 0, False), "tell": (-16, 0.0, 0, False), "awake": (-48, 0.0, 0, True), "hop": (-20, 0.42, 14, True),
             "gape": (-78, 0.16, 20, True), "bite": (-6, 0.05, -14, True), "hurt": (-52, 0.0, 24, True), "dead": (-125, 0.0, 0, True)}
    turns = {"disguised": FACINGS, "awake": FACINGS}

    def build(self):
        new = ex.import_static(ex.JOBS["chest"]["source"])
        self.root = bpy.data.objects.new("root", None)
        bpy.context.collection.objects.link(self.root)
        self.root.rotation_mode = "ZXY"
        meshes = [o for o in new if o.type == "MESH"]
        for o in new:
            if o.parent is None:
                o.parent = self.root
        self.lid = next(o for o in meshes if o.name.startswith(ex.JOBS["chest"]["lid"]))
        self.chest = next(o for o in meshes if o != self.lid)
        self.lid.rotation_mode = "XYZ"
        unlit()
        lo, hi = ex.mesh_bounds(meshes)
        self.scale = self.width / (hi.x - lo.x)
        self.monster_parts = self.add_mouth()

    def add_mouth(self):
        ivory = flat_material("flat_teeth", (0.95, 0.90, 0.74))
        dark = flat_material("flat_throat", (0.035, 0.008, 0.02))
        light = flat_material("glow_coffer", (1.0, 0.85, 0.25))
        parts, self.eyes = [], []

        def tooth(parent, x, y, z, length, radius, inward):
            """A four-sided spike at (x, y, z) in the parent's space; a negative length points down."""
            base = [(x - radius, y, z), (x, y - radius, z), (x + radius, y, z), (x, y + radius, z)]
            tip = (x + inward[0], y + inward[1], z + length)
            polygons = [(i, (i + 1) % 4, 4) for i in range(4)]
            spike = add_mesh("tooth", base + [tip], polygons, ivory)
            spike.parent = parent
            parts.append(spike)

        for x in (-0.56, 0.0, 0.56):
            tooth(self.chest, x, -0.52, 0.52, 0.46, 0.20, (0, 0.02))
        for x in (-0.28, 0.28):
            tooth(self.lid, x, -1.08, 0.04, -0.46, 0.20, (0, 0.02))
        for side in (-1, 1):
            for y in (-0.2, 0.12):
                tooth(self.chest, side * 0.68, y, 0.52, 0.24, 0.10, (-side * 0.02, 0))
        throat = add_mesh("throat", [(-0.68, -0.5, 0.50), (0.68, -0.5, 0.50), (0.68, 0.48, 0.50), (-0.68, 0.48, 0.50)], [(0, 1, 2, 3)], dark)
        throat.parent = self.chest
        parts.append(throat)
        for side in (-1, 1):
            eye = ball("eye", (side * 0.29, -0.16, 0.74), 0.20, light)
            eye.parent = self.chest
            self.eyes.append(eye)
        return parts

    def pose(self, name):
        lid, hop, tilt, awake = self.poses[name]
        k = self.scale if awake else self.scale / self.zoom
        self.root.scale = (k, k, k)
        self.root.location.z = hop
        self.tilt = math.radians(-tilt)
        self.lid.rotation_euler.x = math.radians(lid)
        for part in self.monster_parts:
            part.hide_render = not awake
        for eye in self.eyes:
            eye.hide_render = name in ("disguised", "dead")

    def turn(self, direction):
        self.root.rotation_euler = (self.tilt, 0, math.radians(direction * 45))
        bpy.context.view_layer.update()
        lo, _ = ex.mesh_bounds([self.chest])
        self.root.location.z += max(0.0, -lo.z)          # a tilted chest stands on its lower edge

    def recolour(self, colour, mask, height, name, direction, large):
        return colour


SUBJECTS = {"hero": Hero, "hero-cast": HeroCast, "banshee": Banshee, "hollow-warden": HollowWarden, "gnashing-coffer": GnashingCoffer, "cinder-shade": CinderShade}


# ---- rendering ----

def render_passes(scene, ss, tmp, normal, height):
    """The exporter's three passes, plus the glow pass: only what shines by itself, everything else black."""
    layer = bpy.context.view_layer
    layer.material_override = None
    colour, coverage = ex.reduce_pass(ex.render_to_array(scene, tmp, "Standard"), ss, "colour")
    dark = [n for m in bpy.data.materials if m.use_nodes and not m.name.startswith(GLOW_PREFIX)
            for n in m.node_tree.nodes if n.type == "EMISSION"]
    for n in dark:
        n.inputs["Strength"].default_value = 0.0
    glow, _ = ex.reduce_pass(ex.render_to_array(scene, tmp, "Standard"), ss, "colour")
    for n in dark:
        n.inputs["Strength"].default_value = 1.0
    layer.material_override = normal
    normals, _ = ex.reduce_pass(ex.render_to_array(scene, tmp, "Raw"), ss, "normal")
    layer.material_override = height
    heights, _ = ex.reduce_pass(ex.render_to_array(scene, tmp, "Raw"), ss, "height")
    layer.material_override = None
    return colour, normals, heights, glow, coverage >= 0.5


def render_subject(name, out_dir):
    ex.reset()
    subject = SUBJECTS[name]()
    subject.build()
    tmp = os.path.join(tempfile.mkdtemp(), "pass.png")
    normal, height = ex.normal_material(), ex.height_material(subject.height_scale)
    cells = {}
    for label, factor, ss in (("game", 1, GAME_SS), ("large", LARGE, LARGE_SS)):
        size = tuple(s * factor for s in subject.size)
        scene = ex.setup_render(size, ss)
        ex.add_camera(size, tuple(a * factor for a in subject.anchor), ex.PPU * subject.zoom * factor)
        for pose in subject.poses:
            for direction in subject.turns.get(pose, [THREE_QUARTER]):
                subject.pose(pose)
                subject.turn(direction)
                bpy.context.view_layer.update()
                colour, normals, heights, glow, mask = render_passes(scene, ss, tmp, normal, height)
                large = factor > 1
                colour = subject.recolour(colour, mask, heights, pose, direction, large)
                if not large:
                    colour, normals, heights, mask = ex.add_outline(colour, normals, heights, mask)
                    glow = glow * (glow.max(axis=2, keepdims=True) >= GLOW_COVERAGE)
                for part, data in (("colour", colour), ("normal", normals), ("height", heights[..., 0] * subject.height_scale), ("glow", glow), ("mask", mask)):
                    cells[f"{label}/{pose}/{direction}/{part}"] = data.astype(np.float16)
    np.savez_compressed(os.path.join(out_dir, name + ".npz"), anchor=np.array(subject.anchor), large=LARGE, ppu=ex.PPU * subject.zoom, **cells)
    print(f"rendered {name}: {len(cells) // 5} cells", flush=True)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=os.path.join(ex.ROOT, "build", "enemy-designs"))
    ap.add_argument("--only", choices=sorted(SUBJECTS), help="render this subject only")
    a = ap.parse_args(argv)
    os.makedirs(a.out, exist_ok=True)
    for name in [a.only] if a.only else SUBJECTS:
        render_subject(name, a.out)


if __name__ == "__main__":
    main()
