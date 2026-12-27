"""
Sprite exporter. Runs in Blender without a window:

    blender -b --python tools/sprites/export_sprites.py -- --job banshee --out build/sprites

Never modifies the source models: it opens or imports them in memory and never saves a .blend.

For each model, animation and direction it exports three matching frames:
  colour : unlit colour (emission of the base colour), no baked shadows
  normal : surface normal in the scene space of the brief, encoded as n * 0.5 + 0.5
           (scene space: x right on screen, y up from the ground, z along the ground towards the viewer)
  height : height above the ground (Blender z) divided by height_scale, in the R, G and B channels
plus a JSON file with the frame layout and the ground anchor point.

Each frame is rendered at SS times the final size and reduced, so that edges are hard (no half-transparent
pixels) and textures are anti-aliased before they become pixels. Characters get a 1 px dark outline.

Camera: orthographic, 30 degrees above the ground, PPU screen pixels per world unit (a tile is 1 unit).
Direction i faces scene angle i * 45 degrees: 0 faces the viewer (scene +z), 90 faces scene +x (screen right).
"""
import argparse, json, math, os, sys, tempfile
import bpy
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import faces
import cinder_shade
import gnashing_coffer
import slag_crawler
import hollow_warden
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
PPU = float(os.environ.get("SPRITE_PPU", "14"))   # screen pixels per world unit, horizontally (14: a 1.8 unit character is about 22 px tall)
ELEV = math.radians(30.0)
OUTLINE = (0.075, 0.045, 0.09)
VIEWER = np.array([0.0, math.sin(ELEV), math.cos(ELEV)])   # scene-space direction towards the camera
FPS = 12
# Blender's glTF importer turns a model's own +y (a weapon's blade) into +z; this turns an attached model back to the
# hand's axes. Without it the sword sits a quarter turn off the hand and the blade never comes down in the attack.
GLTF_AXES_UNDO = (math.radians(-90.0), 0.0, 0.0)     # radians, XYZ euler


# Lid angles of a chest's states, in degrees from shut (negative opens). "closed" is the model as it is.
LID_ANGLES = {"open": -105, "tell": -16}


def A(*p):
    return os.path.join(ROOT, *p)


# ----------------------------------------------------------------------------------------------------------
# Jobs
# ----------------------------------------------------------------------------------------------------------
JOBS = {
    "banshee": dict(kind="character", source=A("assets", "characters", "banshee.blend"), size=(46, 43), anchor=(23, 33), char_zoom=1.27,
                    height_scale=2.2, outline=True, faces=True, lighten_dark=True, procedural="banshee", directions=8,
                    texture_tint=(0.62, 0.80, 0.95, 0.18),
                    grade=dict(sat=1.3, contrast=1.35, grey_tint=(0.80, 0.92, 1.25), gain=0.92, gamma=0.95, post_gain=1.15, post_sat=1.5), lift=0.3,
                    anims={"float": dict(frames=12, loop=True), "cast": dict(frames=8, loop=False),
                           "hit": dict(frames=6, loop=False), "die": dict(frames=8, loop=False)}),
    # hero cell: fits the widest frames, those of the fallen knight and his sword (33 px left of the anchor, 15 below), and 1 px spare
    "hero": dict(kind="character", source=A("assets", "characters", "Knight.glb"), size=(68, 56), anchor=(34, 39), char_zoom=1.27,
                 height_scale=2.2, outline=True, faces=True, lighten_dark=False, target_height=1.8, directions=8,
                 grade=dict(sat=1.4, contrast=1.3, grey_tint=(0.92, 0.96, 1.08), gain=0.55, gamma=0.85, post_gain=1.35),   # charcoal armour, lifted so it reads in the room light
                 attach=[(A("assets", "weapons", "sword_1handed.gltf"), "handslot.r")],
                 anim_files=[A("assets", "animations", "Rig_Medium_General.glb"),
                             A("assets", "animations", "Rig_Medium_MovementBasic.glb"),
                             A("assets", "animations", "Rig_Medium_CombatMelee.glb"),
                             A("assets", "animations", "Rig_Medium_CombatRanged.glb")],
                 anims={"idle": dict(action="Idle_A", loop=True), "walk": dict(action="Walking_A", loop=True),
                        "attack": dict(action="Melee_1H_Attack_Slice_Diagonal", loop=False),
                        "cast": dict(action="Ranged_Magic_Shoot", loop=False, hide_attached=True),     # an open hand casts: no sword
                        "hit": dict(action="Hit_A", loop=False), "die": dict(action="Death_A", loop=False)}),
}
# cell: fits the raised and the fallen blade in every direction with 1 px spare
JOBS["hollow_warden"] = dict(JOBS["hero"], size=(104, 72), anchor=(52, 50), height_scale=3.4, faces=False, target_height=hollow_warden.SOURCE_HEIGHT,
    procedural="hollow_warden", weapon_scale=hollow_warden.WEAPON_SCALE, fit_action="Melee_2H_Idle",
    # Few idle and walk frames: the big cells make a sheet's size (and the game's and the tests' memory) grow with every row of 12.
    anims={"idle": dict(action="Melee_2H_Idle", loop=True, frames=4), "walk": dict(action="Walking_C", loop=True, frames=12),
           # The game plays it from the start of the wind-up and spreads frames 0 to 6 over hollow_warden.wind_up_ticks, so frame 7
           # is the blow (WardenStrikeFrame in CharacterLooks.cs). `times` are places in the source animation, 0 to 1.
           "attack": dict(action="Melee_2H_Attack_Chop", loop=False, times=(0.0, 0.14, 0.24, 0.31, 0.35, 0.37, 0.39, 0.52, 0.60, 0.72, 0.86, 1.0)),
           "hit": dict(action="Hit_A", loop=False), "die": dict(action="Death_A", loop=False, dark_eyes=True)})
# The banshee's model and poses with another colour. "attack" is the gather: the game plays it from the warning (cinder_shade.wind_up_ticks,
# 20 ticks = 8 frames at FPS), and "cast" from the throw, so the two share the banshee's cast. `times` are places in it, 0 to 1.
JOBS["cinder_shade"] = dict(JOBS["banshee"], variant="cinder_shade", faces=False, lighten_dark=False, grade=None,
    anims={"float": dict(frames=12, loop=True),
           "attack": dict(pose="cast", loop=False, times=(0.0, 0.05, 0.10, 0.15, 0.19, 0.22, 0.24, 0.25)),
           "cast": dict(pose="cast", loop=False, times=(0.45, 0.65, 0.70, 0.80, 0.90, 1.0)),
           "hit": dict(frames=6, loop=False), "die": dict(frames=8, loop=False, dark_eyes=True)})
JOBS["chest"] = dict(kind="prop", source=A("assets", "dungeon", "chest.gltf"), size=(24, 24), anchor=(12, 16),
                     width=0.85, lift=0.0, directions=8, height_scale=1.0, states=["closed", "open", "tell"], lid="chest_lid")
# Awake, the chest is drawn at the characters' size, so it swells. "tell" above is the lid lifting while it still passes for a chest.
JOBS["gnashing_coffer"] = dict(kind="coffer", source=JOBS["chest"]["source"], lid=JOBS["chest"]["lid"], width=JOBS["chest"]["width"],
                               size=(44, 44), anchor=(22, 30), directions=8, height_scale=2.4, char_zoom=JOBS["banshee"]["char_zoom"], outline=True)
# Modelled in slag_crawler.py. cell: fits the legs and the lunging head in every direction with 1 px spare.
JOBS["slag_crawler"] = dict(kind="crawler", size=(48, 42), anchor=(24, 28), directions=8, height_scale=1.4,
                            char_zoom=JOBS["banshee"]["char_zoom"], outline=True)
JOBS["torch"] = dict(kind="prop", source=A("assets", "dungeon", "torch_mounted.gltf"), size=(18, 34), anchor=(9, 27),
                     width=0.0, scale=0.9, lift=1.5, directions=8, height_scale=2.2, states=["lit"], lid=None)
for _h in (0.5, 1.0, 2.0, 3.0):
    JOBS[f"wall_{int(_h * 100):03d}"] = dict(kind="block", height=_h, texture="brick", variants=1)
JOBS["floor"] = dict(kind="block", height=0.0, texture="flagstone", variants=4)


# ----------------------------------------------------------------------------------------------------------
# Scene setup
# ----------------------------------------------------------------------------------------------------------
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def setup_render(size, ss):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    cy = sc.cycles
    cy.device = "CPU"
    cy.samples = 1
    cy.use_adaptive_sampling = False
    cy.use_denoising = False
    cy.max_bounces = 0
    cy.pixel_filter_type = "BOX"
    cy.filter_width = 0.01
    sc.render.threads_mode = "FIXED"
    sc.render.threads = 4          # shared laptop: never take every core
    sc.render.film_transparent = True
    sc.render.resolution_x = size[0] * ss
    sc.render.resolution_y = size[1] * ss
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.image_settings.color_depth = "8"
    sc.render.dither_intensity = 0.0
    sc.display_settings.display_device = "sRGB"
    sc.view_settings.look = "None"
    sc.view_settings.exposure = 0.0
    sc.view_settings.gamma = 1.0
    return sc


def add_camera(size, anchor, ppu=None):
    ppu = ppu or PPU
    sc = bpy.context.scene
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = size[0] / ppu            # the frame is as wide as size[0] pixels
    cam_data.sensor_fit = "HORIZONTAL"
    cam_data.clip_start = 0.1
    cam_data.clip_end = 200.0
    # shift the view so the world origin lands on the anchor pixel (anchor y counted from the top)
    cam_data.shift_x = -(anchor[0] - size[0] / 2.0) / size[0]
    cam_data.shift_y = (anchor[1] - size[1] / 2.0) / size[0]
    cam = bpy.data.objects.new("cam", cam_data)
    bpy.context.collection.objects.link(cam)
    d = 60.0
    cam.rotation_euler = (math.radians(90.0) - ELEV, 0.0, 0.0)
    forward = Vector((0.0, math.sin(math.radians(90.0) - (math.radians(90.0) - ELEV)) * 0.0 + math.cos(ELEV), -math.sin(ELEV)))
    cam.location = -forward * d
    sc.camera = cam
    return cam


# ----------------------------------------------------------------------------------------------------------
# Materials and passes
# ----------------------------------------------------------------------------------------------------------
def to_emission(mat, texture_tint=None):
    """Replace the surface by the plain base colour as emission: unlit colour, no shadows.
    texture_tint = (r, g, b, amount): use the image texture itself, tinted a little (the banshee's material
    otherwise mixes her texture 55% towards pale cyan, which washes out her dark hair and dress)."""
    if not mat.use_nodes:
        mat.use_nodes = True
    nt = mat.node_tree
    out = next((n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"), None)
    if out is None:
        out = nt.nodes.new("ShaderNodeOutputMaterial")
    pr = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Strength"].default_value = 1.0
    tex = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None)
    if texture_tint is not None and tex is not None:
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
        mix.inputs["Factor"].default_value = texture_tint[3]
        mix.inputs["B"].default_value = (texture_tint[0], texture_tint[1], texture_tint[2], 1.0)
        nt.links.new(tex.outputs["Color"], mix.inputs["A"])
        nt.links.new(mix.outputs["Result"], em.inputs["Color"])
    elif pr is not None:
        sock = pr.inputs["Base Color"]
        if sock.links:
            nt.links.new(sock.links[0].from_socket, em.inputs["Color"])
        else:
            em.inputs["Color"].default_value = sock.default_value
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])


def flat_material(name, colour):
    """A plain unlit colour."""
    def build(nt, em):
        em.inputs["Color"].default_value = (*colour, 1.0)
    return data_material(name, build)


def data_material(name, build):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])
    build(nt, em)
    return m


def normal_material():
    def build(nt, em):
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        neg = nt.nodes.new("ShaderNodeMath"); neg.operation = "MULTIPLY"; neg.inputs[1].default_value = -1.0
        com = nt.nodes.new("ShaderNodeCombineXYZ")
        vm = nt.nodes.new("ShaderNodeVectorMath"); vm.operation = "MULTIPLY_ADD"
        vm.inputs[1].default_value = (0.5, 0.5, 0.5); vm.inputs[2].default_value = (0.5, 0.5, 0.5)
        nt.links.new(geo.outputs["Normal"], sep.inputs["Vector"])
        nt.links.new(sep.outputs["Y"], neg.inputs[0])
        # blender (x, y, z) -> scene (x, z, -y)
        nt.links.new(sep.outputs["X"], com.inputs["X"])
        nt.links.new(sep.outputs["Z"], com.inputs["Y"])
        nt.links.new(neg.outputs["Value"], com.inputs["Z"])
        nt.links.new(com.outputs["Vector"], vm.inputs[0])
        nt.links.new(vm.outputs["Vector"], em.inputs["Color"])
    return data_material("pass_normal", build)


def height_material(scale):
    def build(nt, em):
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        div = nt.nodes.new("ShaderNodeMath"); div.operation = "DIVIDE"; div.inputs[1].default_value = scale
        div.use_clamp = True
        com = nt.nodes.new("ShaderNodeCombineXYZ")
        nt.links.new(geo.outputs["Position"], sep.inputs["Vector"])
        nt.links.new(sep.outputs["Z"], div.inputs[0])
        for k in ("X", "Y", "Z"):
            nt.links.new(div.outputs["Value"], com.inputs[k])
        nt.links.new(com.outputs["Vector"], em.inputs["Color"])
    return data_material("pass_height", build)


def render_to_array(sc, path, view_transform):
    sc.view_settings.view_transform = view_transform
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path, check_existing=False)
    img.colorspace_settings.name = "Non-Color"
    w, h = img.size
    buf = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    return buf.reshape(h, w, 4)[::-1]          # top row first


def reduce_pass(arr, ss, kind):
    """Average SS x SS sub-pixels weighted by coverage; returns (rgb, coverage)."""
    h, w = arr.shape[0] // ss, arr.shape[1] // ss
    a = arr[:, :, 3].reshape(h, ss, w, ss)
    cov = a.mean(axis=(1, 3))
    rgb = arr[:, :, :3].reshape(h, ss, w, ss, 3)
    wsum = a.sum(axis=(1, 3))[..., None]
    avg = (rgb * a[..., None]).sum(axis=(1, 3)) / np.maximum(wsum, 1e-6)
    if kind == "normal":
        v = avg * 2.0 - 1.0
        n = np.linalg.norm(v, axis=2, keepdims=True)
        avg = (v / np.maximum(n, 1e-6)) * 0.5 + 0.5
    return avg, cov


# ----------------------------------------------------------------------------------------------------------
# Clean-up
# ----------------------------------------------------------------------------------------------------------
def luma(c):
    return 0.2126 * c[..., 0] + 0.7152 * c[..., 1] + 0.0722 * c[..., 2]


def lighten_dark(colour, mask, strength=0.6):
    """Very dark pixels (the banshee's black hair) are lifted towards a dim blue-grey, so they stay visible in dim light."""
    l = luma(colour)
    t = np.clip((0.20 - l) / 0.16, 0.0, 1.0) * strength
    target = np.array([0.17, 0.16, 0.25])
    out = colour + (target - colour) * t[..., None]
    return np.where(mask[..., None], out, colour)


def grade(colour, mask, spec):
    """Colour grade for small characters: the 4x4 averaging turns detail into grey, so push saturation and contrast back,
    and tint the nearly grey pixels (steel, stone, shroud) so they read as a material and not as grey."""
    c = colour.copy()
    luma_ = (c * np.array([0.299, 0.587, 0.114], np.float32)).sum(-1, keepdims=True)
    c = luma_ + (c - luma_) * spec.get("sat", 1.0)
    c = (c - 0.42) * spec.get("contrast", 1.0) + 0.42
    mx, mn = c.max(-1, keepdims=True), c.min(-1, keepdims=True)
    greyness = np.clip(1.0 - (mx - mn) / 0.22, 0.0, 1.0)            # 1 = no colour, 0 = clearly coloured
    tint = np.array(spec.get("grey_tint", (1, 1, 1)), np.float32)
    c = c * (1.0 + (tint - 1.0) * greyness)
    c = np.clip(c * spec.get("gain", 1.0), 0.0, 1.0)
    c = np.clip(np.power(c, spec.get("gamma", 1.0)) * spec.get("post_gain", 1.0), 0.0, 1.0)   # the final lift, tuned in the room light
    if "post_sat" in spec:
        l2 = (c * np.array([0.299, 0.587, 0.114], np.float32)).sum(-1, keepdims=True)
        c = np.clip(l2 + (c - l2) * spec["post_sat"], 0.0, 1.0)
    out = colour.copy()
    out[mask] = c[mask]
    return out


def add_outline(colour, normal, height, mask):
    h, w = mask.shape
    p = np.pad(mask, 1)
    ring = (p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]) & ~mask
    hp = np.pad(np.where(mask, height[..., 0], 0.0), 1)
    nb_h = np.maximum.reduce([hp[:-2, 1:-1], hp[2:, 1:-1], hp[1:-1, :-2], hp[1:-1, 2:]])
    colour = colour.copy(); normal = normal.copy(); height = height.copy()
    colour[ring] = OUTLINE
    normal[ring] = VIEWER * 0.5 + 0.5
    height[ring] = nb_h[ring][:, None]
    return colour, normal, height, mask | ring


def kmeans_palette(frames, k):
    """Optional colour reduction: one shared palette for the whole job (simple deterministic k-means)."""
    pix = np.concatenate([f["colour"][f["mask"]] for f in frames])
    if len(pix) == 0:
        return
    rng = np.random.default_rng(1)
    sample = pix[rng.choice(len(pix), size=min(len(pix), 20000), replace=False)]
    cent = sample[np.linspace(0, len(sample) - 1, k).astype(int)].copy()
    for _ in range(12):
        d = ((sample[:, None, :] - cent[None]) ** 2).sum(axis=2)
        lab = d.argmin(axis=1)
        for i in range(k):
            sel = sample[lab == i]
            if len(sel):
                cent[i] = sel.mean(axis=0)
    for f in frames:
        c = f["colour"]
        d = ((c[:, :, None, :] - cent[None, None]) ** 2).sum(axis=3)
        q = cent[d.argmin(axis=2)]
        f["colour"] = np.where(f["mask"][..., None], q, c)


def to_png(path, rgb, mask):
    h, w = mask.shape
    out = np.zeros((h, w, 4), dtype=np.float32)
    out[..., :3] = np.where(mask[..., None], np.clip(rgb, 0, 1), 0)
    out[..., 3] = mask.astype(np.float32)
    img = bpy.data.images.new("out", w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(out[::-1].ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


# ----------------------------------------------------------------------------------------------------------
# Characters
# ----------------------------------------------------------------------------------------------------------
def import_model(path):
    before = set(bpy.data.objects)
    if path.endswith(".blend"):
        with bpy.data.libraries.load(path, link=False) as (src, dst):
            dst.objects = list(src.objects)
        for o in dst.objects:
            if o is not None:
                bpy.context.collection.objects.link(o)
    else:
        bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == "ARMATURE")
    junk = [o for o in new if o.type == "MESH" and o.parent is None]     # the importer's bone-shape icosphere
    keep = [o for o in new if o not in junk and o.type == "MESH"]
    for o in junk:
        bpy.data.objects.remove(o)
    return arm, keep


def import_static(path):
    """Imports a .glb/.gltf or .blend with no armature; returns the new objects."""
    before = set(bpy.data.objects)
    if path.endswith(".blend"):
        with bpy.data.libraries.load(path, link=False) as (src, dst):
            dst.objects = list(src.objects)
        for o in dst.objects:
            if o is not None:
                bpy.context.collection.objects.link(o)
    else:
        bpy.ops.import_scene.gltf(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


def load_actions(files):
    actions = {}
    for f in files:
        before_o, before_a = set(bpy.data.objects), set(bpy.data.actions)
        bpy.ops.import_scene.gltf(filepath=f)
        for a in bpy.data.actions:
            if a not in before_a:
                a.use_fake_user = True
                actions[a.name] = a
        for o in [o for o in bpy.data.objects if o not in before_o]:
            bpy.data.objects.remove(o)
    return actions


def set_action(arm, act):
    """Blender 4.4+ actions have slots; the imported action's slot is named for the animation file's own armature,
    so it has to be assigned by hand."""
    arm.animation_data.action = act
    slots = getattr(act, "slots", None)
    if slots:
        arm.animation_data.action_slot = slots[0]


def attach(arm, path, bone):
    """Parent a model (a weapon) to a handslot bone: at the bone's head, with the identity local transform of the glTF files
    (the KayKit notes), which in Blender means undoing the importer's axis turn."""
    from mathutils import Matrix
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    roots = [o for o in new if o.parent is None]
    pb = arm.pose.bones[bone]
    for o in roots:
        o.parent = arm
        o.parent_type = "BONE"
        o.parent_bone = bone
        o.matrix_parent_inverse = Matrix.Identity(4)
        o.location = (0, -pb.bone.length, 0)          # a bone parent's origin is the bone's tail; the slot is its head
        o.rotation_mode = "XYZ"
        o.rotation_euler = GLTF_AXES_UNDO
    return [o for o in new if o.type == "MESH"]


def mesh_bounds(meshes):
    dg = bpy.context.evaluated_depsgraph_get()
    lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
    for m in meshes:
        e = m.evaluated_get(dg)
        me = e.to_mesh()
        for v in me.vertices:
            p = e.matrix_world @ v.co
            lo = Vector((min(lo.x, p.x), min(lo.y, p.y), min(lo.z, p.z)))
            hi = Vector((max(hi.x, p.x), max(hi.y, p.y), max(hi.z, p.z)))
        e.to_mesh_clear()
    return lo, hi


def _m3(pb):
    return pb.bone.matrix_local.to_3x3()


def _set_world_rot(pb, rot3):
    """Set a pose bone's rotation from a rotation given in armature space."""
    m = _m3(pb)
    pb.rotation_quaternion = (m.inverted() @ rot3 @ m).to_quaternion()


def _aim(pb, direction):
    """Point the bone along a direction in armature space (the bone's own axis is its local y)."""
    d_loc = _m3(pb).inverted() @ Vector(direction).normalized()
    pb.rotation_quaternion = Vector((0, 1, 0)).rotation_difference(d_loc)


def banshee_pose(arm, anim, t):
    """
    Procedural poses (t in 0..1) on the rest T-pose, with directions in armature space (the model faces -y, z is up):
    float = arms down, gentle bob and sway; cast = both arms raised forward; hit = lean back; die = fall back.
    """
    from mathutils import Matrix
    pb = arm.pose.bones
    for b in pb:
        b.rotation_mode = "QUATERNION"
        b.rotation_quaternion = (1, 0, 0, 0)
        b.location = (0, 0, 0)
    rots = {}                                              # bone -> list of (axis, angle) in armature space

    def lean(bone, angle, axis=(1, 0, 0)):
        rots.setdefault(bone, []).append((axis, angle))

    def arms(forward):
        for side in ("l", "r"):
            out = 1.0 if pb[f"upperarm.{side}"].bone.head_local.x > 0 else -1.0
            if forward:
                _aim(pb[f"upperarm.{side}"], (out * 0.10, -1.0, 0.12))
            else:
                _aim(pb[f"upperarm.{side}"], (out * 0.20, -0.05, -1.0))

    s = math.sin(2 * math.pi * t)
    bob = 0.0
    if anim == "float":
        arms(False)
        bob = 0.06 * s
        lean("hips", 0.05 * math.sin(2 * math.pi * t + 1.0), (0, 1, 0))
        lean("hips", 0.04 * s, (0, 0, 1))
        lean("head", 0.04 * math.sin(2 * math.pi * t + 0.5))
    elif anim == "cast":
        k = math.sin(min(1.0, t * 1.6) * math.pi / 2) if t < 0.7 else 1.0 - (t - 0.7) / 0.3 * 0.35
        arms(False)
        for side in ("l", "r"):
            fwd = Vector((0.10 * (1 if pb[f"upperarm.{side}"].bone.head_local.x > 0 else -1), -1.0, 0.12))
            down = Vector((0.20 * (1 if pb[f"upperarm.{side}"].bone.head_local.x > 0 else -1), -0.05, -1.0))
            _aim(pb[f"upperarm.{side}"], down.lerp(fwd, k))
        lean("chest", 0.10 * k)
        bob = 0.03 * s
    elif anim == "hit":
        k = math.sin(math.pi * min(1.0, t * 1.15))
        arms(False)
        lean("spine", -0.30 * k); lean("chest", -0.22 * k); lean("head", -0.22 * k)
        bob = 0.03 * k
    elif anim == "die":
        k = min(1.0, t * 1.2)
        arms(False)
        lean("hips", -1.3 * k)
        bob = -0.12 * k
    for bone, lst in rots.items():
        r = Matrix.Identity(3)
        for axis, ang in lst:
            r = Matrix.Rotation(ang, 3, axis) @ r
        _set_world_rot(pb[bone], r)
    if bob:
        pb["root"].location = _m3(pb["root"]).inverted() @ Vector((0, 0, bob))
    bpy.context.view_layer.update()


def fill_banshee_gap(arm):
    """The skirt (shroud) is an open shell; from above there is a gap between her body and the rim of the skirt.
    Add a sloping ring from her waist out to the rim, with the skirt's own material, attached to the hips like the skirt."""
    import bmesh
    shroud = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("Shroud"))
    body = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("Body"))
    dg = bpy.context.evaluated_depsgraph_get()
    sv = [shroud.matrix_world @ v.co for v in shroud.data.vertices]
    ztop = max(v.z for v in sv)
    rim = [v for v in sv if v.z > ztop - 0.02]
    cx = sum(v.x for v in rim) / len(rim); cy = sum(v.y for v in rim) / len(rim)
    rrim = sum(math.hypot(v.x - cx, v.y - cy) for v in rim) / len(rim)
    bv = [body.matrix_world @ v.co for v in body.data.vertices]
    zw = ztop + 0.10
    waist = [v for v in bv if abs(v.z - zw) < 0.03]
    rin = max(math.hypot(v.x - cx, v.y - cy) for v in waist) * 0.95 if waist else rrim * 0.4
    n = 40
    me = bpy.data.meshes.new("banshee_gapfill")
    verts, faces = [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        verts.append((cx + rrim * 1.03 * math.cos(a), cy + rrim * 1.03 * math.sin(a), ztop - 0.07))
        verts.append((cx + rin * math.cos(a), cy + rin * math.sin(a), zw))
    for i in range(n):
        j = (i + 1) % n
        faces.append((2 * i, 2 * j, 2 * j + 1, 2 * i + 1))
    me.from_pydata(verts, [], faces)
    uv = me.uv_layers.new(name="UVMap")
    suv = shroud.data.uv_layers.active.data
    pick = suv[len(suv) // 2].uv.copy()
    for d in uv.data:
        d.uv = pick
    me.materials.append(shroud.data.materials[0])
    ob = bpy.data.objects.new("banshee_gapfill", me)
    bpy.context.collection.objects.link(ob)
    ob.parent = arm
    ob.parent_type = "BONE"
    ob.parent_bone = "hips"
    # keep it where it is: undo the parent's current transform (a bone parent's origin is the bone's tail)
    from mathutils import Matrix
    pbn = arm.pose.bones["hips"]
    ob.matrix_parent_inverse = (arm.matrix_world @ pbn.matrix @ Matrix.Translation((0, pbn.bone.length, 0))).inverted()
    return ob


def run_character(job, sc, ss, out_dir, name, only=None):
    arm, meshes = import_model(job["source"])
    actions = load_actions(job["anim_files"]) if "anim_files" in job else {}
    arm.rotation_mode = "XYZ"
    extras, eyes = [], []
    if job.get("procedural") == "hollow_warden":
        meshes, extras, eyes = hollow_warden.dress(arm, meshes, flat_material)
    body = list(meshes)                      # the character alone: used for its height
    meshes += extras
    attached = []
    for path, bone in job.get("attach", []):
        attached += attach(arm, path, bone)
    for o in (o for o in bpy.data.objects if "weapon_scale" in job and o.parent == arm and o.parent_type == "BONE"):
        o.scale = (job["weapon_scale"],) * 3
    meshes += attached
    for m in bpy.data.materials:
        if m.users and not m.name.startswith(("pass_", "flat", "glow")):
            to_emission(m, job.get("texture_tint"))
    if job.get("procedural") == "banshee":
        arm.animation_data_create()
        banshee_pose(arm, "float", 0.0)
        fill_banshee_gap(arm)
        meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        if job.get("variant") == "cinder_shade":
            bpy.context.view_layer.update()
            eyes = cinder_shade.add_eyes(arm, meshes, flat_material, mesh_bounds, cinder_shade.EYE_MARK)
            meshes += eyes
    arm.animation_data_create()
    # scale to a target height if asked (the hero: about 1.8 tiles); ground = the model's z = 0
    if "target_height" in job:
        first = next(iter(actions.values()), None)
        set_action(arm, actions.get(job.get("fit_action", "Idle_A"), first))
        sc.frame_set(0)
        lo, hi = mesh_bounds(body)
        k = job["target_height"] / (hi.z - lo.z)
        arm.scale = (k, k, k)
        bpy.context.view_layer.update()
        lo, hi = mesh_bounds(body)
        arm.location.z -= lo.z
        bpy.context.view_layer.update()

    size = job["size"]
    zoom = job.get("char_zoom", 1.0)       # characters are drawn "tall": a closer camera than the room, the world scale stays PPU
    add_camera(size, job["anchor"], PPU * zoom)
    nmat, hmat = normal_material(), height_material(job["height_scale"])
    tmp = tempfile.mkdtemp()
    meta = {"name": name, "frame_size": list(size), "anchor": list(job["anchor"]), "ppu": PPU, "render_ppu": PPU * zoom,
            "elevation_deg": 30.0, "height_scale": job["height_scale"] * zoom, "directions": job["directions"],
            "direction_angle_deg": [i * 360 / job["directions"] for i in range(job["directions"])],
            "direction_note": "direction i faces scene angle i*45 deg: 0 faces the viewer (scene +z), 90 faces scene +x (screen right)",
            "normal_encoding": "n * 0.5 + 0.5 in scene space (x right, y up, z towards the viewer)",
            "height_encoding": "height above the ground in world units = value * height_scale",
            "animations": {}}
    base_rot = arm.rotation_euler.z
    for anim, spec in job["anims"].items():
        if only and anim != only:
            continue
        for m in attached:
            m.hide_render = spec.get("hide_attached", False)
        if "action" in spec:
            act = actions[spec["action"]]
            set_action(arm, act)
            f0, f1 = act.frame_range
            dur = (f1 - f0) / sc.render.fps
            n = max(1, round(dur * FPS)) if spec["loop"] else max(2, round(dur * FPS) + 1)
            n = spec.get("frames", len(spec["times"]) if "times" in spec else n)
        else:
            n = len(spec["times"]) if "times" in spec else spec["frames"]
        frames_passes = []
        for d in range(job["directions"]):
            arm.rotation_euler.z = base_rot + math.radians(d * 360 / job["directions"])
            for fi in range(n):
                t = fi / n if spec["loop"] else fi / max(1, n - 1)
                t = spec["times"][fi] if "times" in spec else t
                for eye in eyes:
                    eye.hide_render = spec.get("dark_eyes", False)     # the lights go out
                if "action" in spec:
                    sc.frame_set(int(round(f0 + (f1 - f0) * t)))
                else:
                    banshee_pose(arm, spec.get("pose", anim), t)
                bpy.context.view_layer.update()
                f = {}
                bpy.context.view_layer.material_override = None
                col, cov = reduce_pass(render_to_array(sc, os.path.join(tmp, "c.png"), "Standard"), ss, "colour")
                bpy.context.view_layer.material_override = nmat
                nor, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "n.png"), "Raw"), ss, "normal")
                bpy.context.view_layer.material_override = hmat
                hei, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "h.png"), "Raw"), ss, "height")
                bpy.context.view_layer.material_override = None
                mask = cov >= 0.5
                if job.get("lighten_dark"):
                    col = lighten_dark(col, mask, job.get("lift", 0.6))
                if job.get("procedural") == "hollow_warden":
                    col = hollow_warden.recolour(col, mask, job["grade"], grade, luma)
                elif job.get("grade"):
                    col = grade(col, mask, job["grade"])
                if job.get("variant") == "cinder_shade":
                    col = cinder_shade.recolour(col, mask, hei[..., 0] * job["height_scale"], anim == "die", luma)
                if job.get("faces") and anim != "die":
                    col = faces.paint_eyes(col, mask, d)
                if job.get("outline"):
                    col, nor, hei, mask = add_outline(col, nor, hei, mask)
                frames_passes.append(dict(colour=col, normal=nor, height=hei, mask=mask, d=d, fi=fi))
        arm.rotation_euler.z = base_rot
        write_sheets(out_dir, name, anim, frames_passes, job["directions"], n, size)
        meta["animations"][anim] = {"file_prefix": f"{name}_{anim}", "frames": n, "fps": FPS, "loop": spec["loop"],
                                    "layout": "frame fi of direction d: column fi % cols, row d * rows + fi // cols, cols = min(frames, 12), rows = ceil(frames / cols)"}
        print(f"exported {name}/{anim}: {n} frames x {job['directions']} directions", flush=True)
    with open(os.path.join(out_dir, f"{name}.json"), "w") as fh:
        json.dump(meta, fh, indent=2)


def render_frame(sc, ss, tmp, nmat, hmat):
    """The three passes of one frame and its coverage mask."""
    bpy.context.view_layer.material_override = None
    col, cov = reduce_pass(render_to_array(sc, os.path.join(tmp, "c.png"), "Standard"), ss, "colour")
    bpy.context.view_layer.material_override = nmat
    nor, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "n.png"), "Raw"), ss, "normal")
    bpy.context.view_layer.material_override = hmat
    hei, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "h.png"), "Raw"), ss, "height")
    bpy.context.view_layer.material_override = None
    return col, nor, hei, cov >= 0.5


def run_coffer(job, sc, ss, out_dir, name):
    new = import_static(job["source"])
    meshes = [o for o in new if o.type == "MESH"]
    root = bpy.data.objects.new("coffer_root", None)
    bpy.context.collection.objects.link(root)
    root.rotation_mode = "ZXY"
    for o in new:
        if o.parent is None:
            o.parent = root
    lid = next(o for o in meshes if o.name.startswith(job["lid"]))
    chest = next(o for o in meshes if o != lid)
    lid.rotation_mode = "XYZ"
    for m in bpy.data.materials:
        if m.users and m.name not in ("pass_normal", "pass_height"):
            to_emission(m)
    bpy.context.view_layer.update()
    lo, hi = mesh_bounds(meshes)
    scale = job["width"] / (hi.x - lo.x)
    parts, eyes = gnashing_coffer.add_mouth(chest, lid, flat_material)
    size = job["size"]
    zoom = job["char_zoom"]
    add_camera(size, job["anchor"], PPU * zoom)
    nmat, hmat = normal_material(), height_material(job["height_scale"])
    tmp = tempfile.mkdtemp()
    meta = {"name": name, "frame_size": list(size), "anchor": list(job["anchor"]), "ppu": PPU, "render_ppu": PPU * zoom,
            "elevation_deg": 30.0, "height_scale": job["height_scale"] * zoom, "directions": job["directions"], "animations": {}}
    for anim, spec in gnashing_coffer.ANIMATIONS.items():
        frames = []
        n = len(spec["frames"])
        for d in range(job["directions"]):
            for fi, (lid_angle, tilt) in enumerate(spec["frames"]):
                empty = anim == "die" and fi >= gnashing_coffer.EMPTY_FROM_FRAME
                for part in parts:
                    part.hide_render = empty
                if anim == "die" and fi > 1:
                    for eye in eyes:
                        eye.hide_render = True           # the lights go out
                gnashing_coffer.place(root, lid, chest, lid_angle, tilt, d * 8 / job["directions"], scale, mesh_bounds,
                                      bpy.context.view_layer.update)
                bpy.context.view_layer.update()
                col, nor, hei, mask = render_frame(sc, ss, tmp, nmat, hmat)
                col, nor, hei, mask = add_outline(col, nor, hei, mask)
                if mask[0].any() or mask[-1].any() or mask[:, 0].any() or mask[:, -1].any():
                    raise SystemExit(f"{name}/{anim} frame {fi} direction {d} touches the edge of its cell")
                frames.append(dict(colour=col, normal=nor, height=hei, mask=mask, d=d, fi=fi))
        write_sheets(out_dir, name, anim, frames, job["directions"], n, size)
        meta["animations"][anim] = {"file_prefix": f"{name}_{anim}", "frames": n, "fps": FPS, "loop": spec["loop"],
                                    "layout": "frame fi of direction d: column fi % cols, row d * rows + fi // cols, cols = min(frames, 12), rows = ceil(frames / cols)"}
        print(f"exported {name}/{anim}: {n} frames x {job['directions']} directions", flush=True)
    with open(os.path.join(out_dir, f"{name}.json"), "w") as fh:
        json.dump(meta, fh, indent=2)


def run_crawler(job, sc, ss, out_dir, name):
    model = slag_crawler.build(flat_material)
    size = job["size"]
    zoom = job["char_zoom"]
    add_camera(size, job["anchor"], PPU * zoom)
    nmat, hmat = normal_material(), height_material(job["height_scale"])
    tmp = tempfile.mkdtemp()
    meta = {"name": name, "frame_size": list(size), "anchor": list(job["anchor"]), "ppu": PPU, "render_ppu": PPU * zoom,
            "elevation_deg": 30.0, "height_scale": job["height_scale"] * zoom, "directions": job["directions"], "animations": {}}
    for anim, spec in slag_crawler.ANIMATIONS.items():
        frames = []
        n = len(spec["frames"])
        for d in range(job["directions"]):
            for fi, frame in enumerate(spec["frames"]):
                slag_crawler.pose(model, *frame, d * 8 / job["directions"])
                bpy.context.view_layer.update()
                col, nor, hei, mask = render_frame(sc, ss, tmp, nmat, hmat)
                col, nor, hei, mask = add_outline(col, nor, hei, mask)
                if mask[0].any() or mask[-1].any() or mask[:, 0].any() or mask[:, -1].any():
                    raise SystemExit(f"{name}/{anim} frame {fi} direction {d} touches the edge of its cell")
                frames.append(dict(colour=col, normal=nor, height=hei, mask=mask, d=d, fi=fi))
        write_sheets(out_dir, name, anim, frames, job["directions"], n, size)
        meta["animations"][anim] = {"file_prefix": f"{name}_{anim}", "frames": n, "fps": FPS, "loop": spec["loop"],
                                    "layout": "frame fi of direction d: column fi % cols, row d * rows + fi // cols, cols = min(frames, 12), rows = ceil(frames / cols)"}
        print(f"exported {name}/{anim}: {n} frames x {job['directions']} directions", flush=True)
    with open(os.path.join(out_dir, f"{name}.json"), "w") as fh:
        json.dump(meta, fh, indent=2)


def run_prop(job, sc, ss, out_dir, name):
    new = import_static(job["source"])
    meshes = [o for o in new if o.type == "MESH"]
    root = bpy.data.objects.new("prop_root", None)
    bpy.context.collection.objects.link(root)
    for o in new:
        if o.parent is None:
            o.parent = root
    for m in bpy.data.materials:
        if m.users and m.name not in ("pass_normal", "pass_height"):
            to_emission(m)
    bpy.context.view_layer.update()
    lo, hi = mesh_bounds(meshes)
    k = job["scale"] if "scale" in job else job["width"] / max(hi.x - lo.x, hi.y - lo.y)
    root.scale = (k, k, k)
    bpy.context.view_layer.update()
    lo, hi = mesh_bounds(meshes)
    if job["lift"] == 0.0:                      # stands on the ground: centre it and sit it on z = 0
        root.location = (-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)
    else:                                       # hangs on a wall: the model's origin is the wall contact point
        root.location = (0, 0, job["lift"])
    bpy.context.view_layer.update()
    lid = next((o for o in meshes if job["lid"] and o.name.startswith(job["lid"])), None)
    lid_rest = lid.rotation_euler.copy() if lid else None
    size = job["size"]
    add_camera(size, job["anchor"])
    nmat, hmat = normal_material(), height_material(job["height_scale"])
    tmp = tempfile.mkdtemp()
    meta = {"name": name, "frame_size": list(size), "anchor": list(job["anchor"]), "ppu": PPU, "elevation_deg": 30.0,
            "height_scale": job["height_scale"], "directions": job["directions"],
            "direction_note": "direction i faces scene angle i*45 deg, as for characters",
            "layout": "one sheet per state: columns = 1, rows = directions", "states": job["states"]}
    root_pos = root.location.copy()
    for state in job["states"]:
        if lid:
            lid.rotation_euler = lid_rest.copy()
            if state in LID_ANGLES:
                lid.rotation_mode = "XYZ"
                lid.rotation_euler.x = lid_rest.x + math.radians(LID_ANGLES[state])
        frames = []
        for d in range(job["directions"]):
            root.rotation_euler.z = math.radians(d * 360 / job["directions"])
            bpy.context.view_layer.update()
            bpy.context.view_layer.material_override = None
            col, cov = reduce_pass(render_to_array(sc, os.path.join(tmp, "c.png"), "Standard"), ss, "colour")
            bpy.context.view_layer.material_override = nmat
            nor, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "n.png"), "Raw"), ss, "normal")
            bpy.context.view_layer.material_override = hmat
            hei, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "h.png"), "Raw"), ss, "height")
            bpy.context.view_layer.material_override = None
            mask = cov >= 0.5
            col, nor, hei, mask = add_outline(col, nor, hei, mask)
            frames.append(dict(colour=col, normal=nor, height=hei, mask=mask, d=d, fi=0))
        write_sheets(out_dir, name, state, frames, job["directions"], 1, size)
        print(f"exported {name}/{state}", flush=True)
    with open(os.path.join(out_dir, f"{name}.json"), "w") as fh:
        json.dump(meta, fh, indent=2)


# ----------------------------------------------------------------------------------------------------------
# Environment blocks: a 1 x 1 tile column of brick wall, or a flagstone floor tile, seen at 45 degrees
# ----------------------------------------------------------------------------------------------------------
def make_texture(kind, seed, px=256):
    """Returns (colour rgb, bump grey) arrays of px x px covering one world unit, tileable."""
    rng = np.random.default_rng(seed)
    col = np.zeros((px, px, 3), np.float32)
    bump = np.zeros((px, px), np.float32)
    if kind == "brick":
        nx, ny, mortar = 2, 3, 0.05           # bricks across and rows per unit
        base = np.array([0.40, 0.22, 0.21]); mortar_col = np.array([0.08, 0.06, 0.09])
    else:
        nx, ny, mortar = 2, 2, 0.05
        base = np.array([0.30, 0.32, 0.44]); mortar_col = np.array([0.06, 0.06, 0.10])
    yy, xx = np.mgrid[0:px, 0:px] / px
    row = np.floor(yy * ny).astype(int)
    xs = (xx * nx + 0.5 * (row % 2)) % nx if kind == "brick" else (xx * nx + 0.37 * row) % nx
    cell = np.floor(xs).astype(int)
    fx = xs - cell
    fy = (yy * ny) % 1.0
    mx = mortar * nx; my = mortar * ny
    inside = (fx > mx) & (fx < 1 - mx) & (fy > my) & (fy < 1 - my)
    spread = 0.12 if kind == "flagstone" else 0.19; hs = 0.015 if kind == "flagstone" else 0.05
    jitter = rng.uniform(1 - spread, 1 + spread, (ny, nx + 1)); hue = rng.uniform(-hs, hs, (ny, nx + 1, 3))
    cj = jitter[row, cell % nx][..., None]
    ch = hue[row, cell % nx]
    noise = rng.normal(0, 0.035, (px // 4, px // 4))
    noise = np.kron(noise, np.ones((4, 4)))[:px, :px][..., None]
    brick = np.clip(base * cj + ch + noise, 0, 1)
    col = np.where(inside[..., None], brick, mortar_col)
    bump = np.where(inside, 0.75 + 0.25 * noise[..., 0] * 4, 0.0)
    # the bevel: a brighter top edge and darker lower edge on each brick, one or two texels
    edge_t = inside & (fy < my + 0.07); edge_b = inside & (fy > 1 - my - 0.07)
    col = np.where(edge_t[..., None], np.clip(col * 1.18, 0, 1), col)
    col = np.where(edge_b[..., None], col * 0.82, col)
    return col.astype(np.float32), np.clip(bump, 0, 1).astype(np.float32)


def image_from_array(name, arr, srgb):
    h, w = arr.shape[:2]
    rgba = np.ones((h, w, 4), np.float32)
    rgba[..., :3] = arr if arr.ndim == 3 else arr[..., None]
    img = bpy.data.images.new(name, w, h, alpha=False)
    img.colorspace_settings.name = "sRGB" if srgb else "Non-Color"
    img.pixels.foreach_set(rgba[::-1].ravel())
    img.pack()
    return img


def box_tex(nt, img, interp="Closest"):
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Location"].default_value = (0.5, 0.5, 0.0)
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.projection = "BOX"
    tex.projection_blend = 0.0
    tex.interpolation = interp
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], tex.inputs["Vector"])
    return tex, tc


def block_materials(kind, seed):
    """(colour material, normal material) for a block: brick on the sides, stone slabs on top, with a bump from the mortar."""
    side_c, side_b = make_texture(kind, seed)
    top_c, top_b = make_texture("flagstone", seed + 100)
    imgs = [image_from_array(f"{kind}{seed}_{n}", a, srgb) for n, a, srgb in
            (("sc", side_c, True), ("sb", side_b, False), ("tc", top_c, True), ("tb", top_b, False))]

    def top_mask(nt, tc):
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        gt = nt.nodes.new("ShaderNodeMath"); gt.operation = "GREATER_THAN"; gt.inputs[1].default_value = 0.5
        nt.links.new(tc.outputs["Normal"], sep.inputs["Vector"])
        nt.links.new(sep.outputs["Z"], gt.inputs[0])
        return gt.outputs["Value"]

    cm = bpy.data.materials.new(f"block_colour_{kind}{seed}"); cm.use_nodes = True
    nt = cm.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial"); em = nt.nodes.new("ShaderNodeEmission")
    t1, tc = box_tex(nt, imgs[0]); t2, _ = box_tex(nt, imgs[2])
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
    nt.links.new(top_mask(nt, tc), mix.inputs["Factor"])
    nt.links.new(t1.outputs["Color"], mix.inputs["A"]); nt.links.new(t2.outputs["Color"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], em.inputs["Color"]); nt.links.new(em.outputs["Emission"], out.inputs["Surface"])

    nm = bpy.data.materials.new(f"block_normal_{kind}{seed}"); nm.use_nodes = True
    nt = nm.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial"); em = nt.nodes.new("ShaderNodeEmission")
    t1, tc = box_tex(nt, imgs[1]); t2, _ = box_tex(nt, imgs[3])
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
    nt.links.new(top_mask(nt, tc), mix.inputs["Factor"])
    nt.links.new(t1.outputs["Color"], mix.inputs["A"]); nt.links.new(t2.outputs["Color"], mix.inputs["B"])
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 1.0; bump.inputs["Distance"].default_value = 0.025
    nt.links.new(mix.outputs["Result"], bump.inputs["Height"])
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    neg = nt.nodes.new("ShaderNodeMath"); neg.operation = "MULTIPLY"; neg.inputs[1].default_value = -1.0
    com = nt.nodes.new("ShaderNodeCombineXYZ")
    vm = nt.nodes.new("ShaderNodeVectorMath"); vm.operation = "MULTIPLY_ADD"
    vm.inputs[1].default_value = (0.5, 0.5, 0.5); vm.inputs[2].default_value = (0.5, 0.5, 0.5)
    nt.links.new(bump.outputs["Normal"], sep.inputs["Vector"])
    nt.links.new(sep.outputs["Y"], neg.inputs[0])
    nt.links.new(sep.outputs["X"], com.inputs["X"]); nt.links.new(sep.outputs["Z"], com.inputs["Y"]); nt.links.new(neg.outputs["Value"], com.inputs["Z"])
    nt.links.new(com.outputs["Vector"], vm.inputs[0]); nt.links.new(vm.outputs["Vector"], em.inputs["Color"])
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])
    return cm, nm


def run_block_model(job, fh, top, sc, tmp, hmat, frames, v, ss):
    """A block made from a model file (.blend, .glb, .gltf): fitted to a 1 x 1 footprint and the given height, then turned 45 degrees like the procedural block."""
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        bpy.data.objects.remove(o)
    new = import_static(job["source"])
    meshes = [o for o in new if o.type == "MESH"]
    root = bpy.data.objects.new("block_root", None)
    bpy.context.collection.objects.link(root)
    for o in new:
        if o.parent is None:
            o.parent = root
    for m in bpy.data.materials:
        if m.users and m.name not in ("pass_normal", "pass_height"):
            to_emission(m)
    bpy.context.view_layer.update()
    lo, hi = mesh_bounds(meshes)
    root.scale = (1.0 / (hi.x - lo.x), 1.0 / (hi.y - lo.y), fh / (hi.z - lo.z))
    bpy.context.view_layer.update()
    lo, hi = mesh_bounds(meshes)
    root.location = (-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, top - fh - lo.z)
    bpy.context.view_layer.update()
    root.rotation_euler.z = math.radians(45.0)
    bpy.context.view_layer.update()
    bpy.context.view_layer.material_override = None
    col, cov = reduce_pass(render_to_array(sc, os.path.join(tmp, "c.png"), "Standard"), ss, "colour")
    bpy.context.view_layer.material_override = normal_material()
    nor, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "n.png"), "Raw"), ss, "normal")
    bpy.context.view_layer.material_override = hmat
    hei, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "h.png"), "Raw"), ss, "height")
    bpy.context.view_layer.material_override = None
    frames.append(dict(colour=col, normal=nor, height=hei, mask=cov >= 0.5, d=0, fi=v))


def run_block(job, sc, ss, out_dir, name):
    h = job["height"]
    top = max(h, 0.0)
    depth = 0.12 if h == 0.0 else 0.0
    fh = max(h, 0.12)
    diamond_h = math.sqrt(2) * PPU * math.sin(ELEV)          # the tile's 2:1 diamond: about 28 px tall
    W = int(math.ceil(math.sqrt(2) * PPU)) + 2
    W += W % 2
    H = int(math.ceil(top * PPU * math.cos(ELEV) + diamond_h)) + 4
    anchor = (W // 2, H - 2 - int(round(diamond_h / 2)))
    size = (W, H)
    sc.render.resolution_x, sc.render.resolution_y = W * ss, H * ss
    add_camera(size, anchor)
    meta = {"name": name, "frame_size": list(size), "anchor": list(anchor), "ppu": PPU, "elevation_deg": 30.0,
            "height_scale": 4.0, "variants": job["variants"], "wall_height": h,
            "layout": "columns = variants", "directions": 1,
            "note": "the block is rotated 45 degrees about the vertical axis so a tile appears as a 2:1 diamond; the anchor is the tile centre on the ground",
            "normal_encoding": "n * 0.5 + 0.5 in scene space", "height_encoding": "height above the ground in world units = value * height_scale"}
    tmp = tempfile.mkdtemp()
    hmat = height_material(4.0)
    frames = []
    for v in range(job["variants"]):
        for o in [o for o in bpy.data.objects if o.type == "MESH"]:
            bpy.data.objects.remove(o)
        if job.get("source"):
            run_block_model(job, fh, top, sc, tmp, hmat, frames, v, ss)
            continue
        bpy.ops.mesh.primitive_cube_add(size=1.0)
        ob = bpy.context.active_object
        ob.scale = (1.0, 1.0, fh)
        ob.location = (0.0, 0.0, top - fh / 2.0)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        ob.rotation_euler = (0, 0, math.radians(45.0))
        # texture coordinates are taken in object space, with the origin at the tile centre on the ground
        ob.location = (0, 0, 0)
        for vtx in ob.data.vertices:
            vtx.co.z += top - fh / 2.0
        ob.location = (0, 0, 0)
        cm, nm = block_materials(job["texture"], 7 + v)
        ob.data.materials.append(cm)
        bpy.context.view_layer.update()
        bpy.context.view_layer.material_override = None
        col, cov = reduce_pass(render_to_array(sc, os.path.join(tmp, "c.png"), "Standard"), ss, "colour")
        bpy.context.view_layer.material_override = nm
        nor, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "n.png"), "Raw"), ss, "normal")
        bpy.context.view_layer.material_override = hmat
        hei, _ = reduce_pass(render_to_array(sc, os.path.join(tmp, "h.png"), "Raw"), ss, "height")
        bpy.context.view_layer.material_override = None
        frames.append(dict(colour=col, normal=nor, height=hei, mask=cov >= 0.5, d=0, fi=v))
    write_sheets(out_dir, name, "block", frames, 1, job["variants"], size)
    meta["file_prefix"] = f"{name}_block"
    with open(os.path.join(out_dir, f"{name}.json"), "w") as fh_:
        json.dump(meta, fh_, indent=2)
    print(f"exported {name}: {job['variants']} variant(s), {W}x{H}", flush=True)


MAX_COLUMNS = 12        # a sheet wraps after this many frames, so no texture is wider than 2048 px (Reach profile)


COLORS = 0              # set from --colors: reduce every character sheet to this many colours


def write_sheets(out_dir, name, anim, frames, ndirs, n, size, colors=None):
    if colors is None:
        colors = COLORS
    """One PNG per pass. Frame fi of direction d sits at column fi % cols, row d * rows_per_dir + fi // cols."""
    if colors:
        kmeans_palette(frames, colors)
    W, H = size
    cols = min(n, MAX_COLUMNS)
    rows = (n + cols - 1) // cols
    for pas in ("colour", "normal", "height"):
        sheet = np.zeros((ndirs * rows * H, cols * W, 3), dtype=np.float32)
        smask = np.zeros((ndirs * rows * H, cols * W), dtype=bool)
        for f in frames:
            y, x = (f["d"] * rows + f["fi"] // cols) * H, (f["fi"] % cols) * W
            sheet[y:y + H, x:x + W] = f[pas]
            smask[y:y + H, x:x + W] = f["mask"]
        to_png(os.path.join(out_dir, f"{name}_{anim}_{pas}.png"), sheet, smask)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--job", default=None, choices=sorted(JOBS))
    ap.add_argument("--spec", default=None, help="a JSON job description (one JOBS entry plus a name) instead of a built-in --job; used by tools/tiled/build.py")
    ap.add_argument("--out", default=os.path.join(ROOT, "build", "sprites"))
    ap.add_argument("--ss", type=int, default=4, help="supersampling factor")
    ap.add_argument("--only", default=None, help="export only this animation")
    ap.add_argument("--colors", type=int, default=0, help="reduce to this many colours (0 = off)")
    a = ap.parse_args(argv)
    global COLORS
    COLORS = a.colors
    if a.spec:
        job = json.load(open(a.spec))
        a.job = job.pop("name")
    elif a.job:
        job = JOBS[a.job]
    else:
        ap.error("give --job or --spec")
    os.makedirs(a.out, exist_ok=True)
    reset()
    sc = setup_render(job.get("size", (64, 64)), a.ss)
    if job["kind"] == "character":
        run_character(job, sc, a.ss, a.out, a.job, a.only)
    elif job["kind"] == "prop":
        run_prop(job, sc, a.ss, a.out, a.job)
    elif job["kind"] == "coffer":
        run_coffer(job, sc, a.ss, a.out, a.job)
    elif job["kind"] == "crawler":
        run_crawler(job, sc, a.ss, a.out, a.job)
    elif job["kind"] == "block":
        run_block(job, sc, a.ss, a.out, a.job)


if __name__ == "__main__":
    main()
