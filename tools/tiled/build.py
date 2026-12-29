"""Rebuilds data/levels/ (two tile atlases and their .tsx) from the models named in tools/tiled/tileset.json.

    python3 tools/tiled/build.py            (on the shared laptop: ~/.local/bin/heavy python3 tools/tiled/build.py)

Blender (the `blender` on PATH, or $BLENDER) renders each tile with tools/sprites/export_sprites.py; Pillow packs the atlases.
Output is deterministic for the same models and Blender version.
"""
import collections
import json
import os
import subprocess
import sys
import tempfile
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(ROOT, "data", "levels")
BLENDER = os.environ.get("BLENDER", "blender")
OBJ_CELL = (24, 34)                       # one cell for every object tile (the torch frame is the tallest)


def load_manifest():
    m = json.load(open(os.path.join(HERE, "tileset.json")))
    for t in m["tiles"]:
        if t.get("model"):
            if not t.get("origin"):
                sys.exit(f"{t['name']}: a tile with a model needs an `origin`")
            if not os.path.exists(os.path.join(ROOT, t["model"])):
                sys.exit(f"{t['name']}: model not found: {t['model']}")
            lic = t.get("license_file")
            if lic and not os.path.exists(os.path.join(ROOT, lic)):
                sys.exit(f"{t['name']}: licence file not found: {lic}")
            if not lic and not t["origin"].lower().startswith("ours"):
                print(f"warning: {t['name']}: third-party origin '{t['origin']}' without a license_file", file=sys.stderr)
    return m


def blender(spec, raw):
    path = os.path.join(raw, spec["name"] + ".spec.json")
    json.dump(spec, open(path, "w"))
    r = subprocess.run([BLENDER, "-b", "--python", os.path.join(ROOT, "tools", "sprites", "export_sprites.py"), "--",
                        "--spec", path, "--out", raw], capture_output=True, text=True)
    if r.returncode:
        sys.exit(r.stdout + r.stderr)


def render_blocks(tiles, raw):
    """Returns {tile name: RGBA image}. Tiles that share a look (model or texture, and height) are one exporter run with several variants."""
    groups = collections.OrderedDict()
    for t in tiles:
        groups.setdefault((t.get("model"), t.get("texture"), t["height"]), []).append(t)
    images = {}
    for n, ((model, texture, h), ts) in enumerate(groups.items()):
        name = f"block{n}"
        spec = {"name": name, "kind": "block", "height": h, "texture": texture or "brick", "variants": max(t.get("variant", 0) for t in ts) + 1}
        if model:
            spec["source"] = os.path.join(ROOT, model)
        blender(spec, raw)
        w = json.load(open(os.path.join(raw, name + ".json")))["frame_size"][0]
        sheet = Image.open(os.path.join(raw, f"{name}_block_colour.png")).convert("RGBA")
        for t in ts:
            v = t.get("variant", 0)
            images[t["name"]] = sheet.crop((v * w, 0, (v + 1) * w, sheet.height))
    return images


def render_prop(t, raw):
    spec = dict(t["render"], name=t["name"], kind="prop", source=os.path.join(ROOT, t["model"]))
    blender(spec, raw)
    frame = json.load(open(os.path.join(raw, t["name"] + ".json")))["frame_size"]
    sheet = Image.open(os.path.join(raw, f"{t['name']}_{t['state']}_colour.png")).convert("RGBA")
    return sheet.crop((0, 0, frame[0], frame[1]))          # direction 0, the first frame


def marker(kind):
    im = Image.new("RGBA", OBJ_CELL, (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    w, h = OBJ_CELL
    if kind == "hero_start":      # green up-pointing arrow on a ground ring
        d.ellipse((2, h - 12, w - 3, h - 2), outline=(80, 220, 110, 255), width=2)
        d.polygon([(w // 2, h - 28), (w // 2 - 7, h - 14), (w // 2 + 7, h - 14)], fill=(80, 220, 110, 255), outline=(10, 40, 20, 255))
    elif kind == "hollow_warden":  # tarnished armour with two pale lights and a long blade
        d.rectangle((6, h - 22, w - 8, h - 3), fill=(125, 140, 110, 255), outline=(25, 30, 20, 255))
        d.ellipse((6, h - 32, w - 8, h - 19), fill=(125, 140, 110, 255), outline=(25, 30, 20, 255))
        d.rectangle((9, h - 27, w - 11, h - 22), fill=(10, 8, 14, 255))
        d.point([(10, h - 25), (w - 12, h - 25)], fill=(80, 255, 190, 255))
        d.line((w - 4, h - 33, w - 4, h - 6), fill=(190, 200, 180, 255), width=2)
    elif kind == "cinder_shade":   # an ember ghost, charcoal above
        d.ellipse((5, h - 30, w - 6, h - 12), fill=(60, 22, 20, 255), outline=(20, 8, 8, 255))
        d.rectangle((5, h - 21, w - 6, h - 6), fill=(230, 100, 30, 255), outline=(20, 8, 8, 255))
        d.point([(9, h - 23), (w - 10, h - 23)], fill=(255, 220, 110, 255))
    elif kind == "ember_wisp":     # a glowing coal under a small flame
        d.polygon([(w // 2, h - 30), (w // 2 - 5, h - 18), (w // 2 + 5, h - 18)], fill=(255, 205, 90, 255), outline=(90, 30, 10, 255))
        d.ellipse((6, h - 22, w - 7, h - 9), fill=(196, 56, 18, 255), outline=(20, 8, 8, 255))
        d.ellipse((9, h - 19, w - 10, h - 12), fill=(255, 150, 40, 255))
    elif kind == "gnashing_coffer":  # a chest with teeth and two yellow eyes in the gap
        d.rectangle((4, h - 14, w - 5, h - 3), fill=(120, 80, 40, 255), outline=(30, 18, 8, 255))
        d.rectangle((4, h - 26, w - 5, h - 19), fill=(120, 80, 40, 255), outline=(30, 18, 8, 255))
        d.rectangle((5, h - 19, w - 6, h - 14), fill=(12, 4, 8, 255))
        for x in range(6, w - 7, 4):
            d.polygon([(x, h - 14), (x + 2, h - 18), (x + 3, h - 14)], fill=(240, 230, 190, 255))
        d.point([(9, h - 18), (w - 10, h - 18)], fill=(255, 215, 60, 255))
    elif kind == "slag_crawler":   # a low grey rock beast with orange cracks
        d.ellipse((3, h - 20, w - 4, h - 4), fill=(80, 72, 82, 255), outline=(20, 14, 20, 255))
        d.line((6, h - 14, 10, h - 17, 14, h - 11, w - 6, h - 14), fill=(255, 130, 20, 255), width=2)
        d.point([(9, h - 7), (w - 10, h - 7)], fill=(255, 220, 90, 255))
        d.line((3, h - 7, 1, h - 2), fill=(80, 72, 82, 255), width=2)
        d.line((w - 4, h - 7, w - 2, h - 2), fill=(80, 72, 82, 255), width=2)
    else:                         # a pale blue ghost
        d.ellipse((5, h - 30, w - 6, h - 12), fill=(150, 200, 245, 255), outline=(20, 40, 80, 255))
        d.rectangle((5, h - 21, w - 6, h - 6), fill=(150, 200, 245, 255), outline=(20, 40, 80, 255))
        d.ellipse((9, h - 24, 12, h - 20), fill=(20, 40, 80, 255)); d.ellipse((w - 13, h - 24, w - 10, h - 20), fill=(20, 40, 80, 255))
    return im


def prop_xml(name, typ, value):
    return f'   <property name="{name}" type="{typ}" value="{value}"/>'


def write_atlas(name, entries, cell, extra, grid, offset):
    """entries: [(tile dict, image)] in id order. Images are bottom aligned and centred in the cell."""
    n = max(t["id"] for t, _ in entries) + 1
    atlas = Image.new("RGBA", (cell[0] * n, cell[1]), (0, 0, 0, 0))
    out = ['<?xml version="1.0" encoding="UTF-8"?>',
           f'<tileset version="1.10" tiledversion="1.12.2" name="{name}" tilewidth="{cell[0]}" tileheight="{cell[1]}" tilecount="{n}" columns="{n}" objectalignment="bottom">']
    if offset:
        out.append(f' <tileoffset x="0" y="{offset}"/>')
    if grid:
        out.append(f' <grid orientation="isometric" width="{grid[0]}" height="{grid[1]}"/>')
    out.append(f' <image source="{name}.png" width="{cell[0] * n}" height="{cell[1]}"/>')
    for t, im in sorted(entries, key=lambda e: e[0]["id"]):
        atlas.paste(im, (t["id"] * cell[0] + (cell[0] - im.width) // 2, cell[1] - im.height))
        if t["kind"] == "object":
            props = [prop_xml(k, "string", v) for k, v in t.get("properties", {}).items()]
        else:
            props = [prop_xml("height", "float", t["height"]), prop_xml("kind", "string", t["kind"])]
        head = f' <tile id="{t["id"]}" type="{t["name"]}"'
        out.append(head + ">\n  <properties>\n" + "\n".join(props) + "\n  </properties>\n </tile>" if props else head + "/>")
    out.append("</tileset>")
    atlas.save(os.path.join(OUT, name + ".png"))
    open(os.path.join(OUT, name + ".tsx"), "w").write("\n".join(out) + "\n")


def main():
    m = load_manifest()
    os.makedirs(OUT, exist_ok=True)
    raw = tempfile.mkdtemp(prefix="tiled-raw-")
    terrain = [t for t in m["tiles"] if t["kind"] in ("floor", "wall")]
    imgs = render_blocks(terrain, raw)
    cw = max(i.width for i in imgs.values()); ch = max(i.height for i in imgs.values())
    mt = m["map"]
    # The exporter leaves 2 px under a tile's ground diamond, so the image is drawn 2 px below the grid cell.
    write_atlas("dungeon-tiles", [(t, imgs[t["name"]]) for t in terrain], (cw, ch), None, (mt["tile_width"], mt["tile_height"]), 2)
    objs = []
    for t in (t for t in m["tiles"] if t["kind"] == "object"):
        objs.append((t, marker(t["marker"]) if t.get("marker") else render_prop(t, raw)))
    write_atlas("dungeon-objects", objs, OBJ_CELL, None, None, 0)
    print("wrote", OUT, "terrain cell", (cw, ch))


if __name__ == "__main__":
    main()
