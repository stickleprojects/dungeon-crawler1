"""Contact sheet of an exported animation: colour, normal and height for each direction, frame 0 (or --frame N), enlarged. Needs Pillow."""
import argparse
import json
import os
from PIL import Image

ap = argparse.ArgumentParser()
ap.add_argument("prefix")                      # e.g. build/sprites/banshee_float
ap.add_argument("--frame", type=int, default=0)
ap.add_argument("--scale", type=int, default=2)
ap.add_argument("--out", default=None)
a = ap.parse_args()
d, base = os.path.split(a.prefix)
name = base.split("_")[0]
meta = json.load(open(os.path.join(d, name + ".json")))
W, H = meta["frame_size"]
sheets = {p: Image.open(f"{a.prefix}_{p}.png").convert("RGBA") for p in ("colour", "normal", "height")}
nd = sheets["colour"].height // H
out = Image.new("RGBA", (nd * W * a.scale, 3 * H * a.scale), (60, 60, 70, 255))
for r, p in enumerate(("colour", "normal", "height")):
    for dd in range(nd):
        f = sheets[p].crop((a.frame * W, dd * H, (a.frame + 1) * W, (dd + 1) * H)).resize((W * a.scale, H * a.scale), Image.NEAREST)
        out.alpha_composite(f, (dd * W * a.scale, r * H * a.scale))
out.convert("RGB").save(a.out or a.prefix + "_preview.png")
print(a.out or a.prefix + "_preview.png", out.size)
