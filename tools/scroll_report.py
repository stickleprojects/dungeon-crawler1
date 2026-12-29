"""Report how the picture scrolled, in physical px per displayed frame.
(a) from CAM lines in log.txt: origin_x origin_y hero_x hero_y (physical px) per frame.
(b) from screencaps cap*.png: best horizontal/vertical shift of a background strip between consecutive caps."""
import glob
import re
import sys
import collections
import numpy as np
from PIL import Image

out = sys.argv[1]

def dist(label, steps):
    c = collections.Counter(steps)
    mv = [s for s in steps if s]
    print(f"{label}: {len(steps)} frames, still {c[0]}, moving steps {sorted(collections.Counter(mv).items())}, max {max(steps) if steps else 0}")

rows = []
for l in open(f"{out}/log.txt", errors="ignore"):
    m = re.search(r"CAM (-?\d+) (-?\d+) (-?\d+) (-?\d+) (?:lag -?[\d.]+ -?[\d.]+ )?t (\d+)", l)
    if m: rows.append(tuple(map(int, m.groups())))
if len(rows) > 2:
    for i, n in enumerate(("camera x", "camera y", "hero x", "hero y")):
        v = [r[i] for r in rows]
        dist(f"(a) log {n}", [abs(b - a) for a, b in zip(v, v[1:])])
    dt = [b[4] - a[4] for a, b in zip(rows, rows[1:])]
    print(f"    frame interval ms: median {sorted(dt)[len(dt)//2]}, max {max(dt)} (software GL: uneven)")
else:
    print("(a) no CAM lines in the log")

caps = sorted(glob.glob(f"{out}/cap*.png"))
if len(caps) > 2:
    g = [np.asarray(Image.open(f).convert("L"), dtype=np.int16) for f in caps]
    h, w = g[0].shape  # portrait 1080x2340 screen showing a landscape app? use whatever size came back
    ys = slice(h // 8, h // 3); xs = slice(w // 8, w * 7 // 8)
    steps_x = []; steps_y = []
    for a, b in zip(g, g[1:]):
        best = (1 << 60, 0, 0)
        for dy in range(-12, 13):
            for dx in range(-24, 25):
                e = np.abs(a[ys, xs] - np.roll(np.roll(b, dy, 0), dx, 1)[ys, xs]).sum()
                if e < best[0]: best = (e, dx, dy)
        steps_x.append(abs(best[1])); steps_y.append(abs(best[2]))
    dist("(b) screencap shift x (px between captures; captures are several frames apart)", steps_x)
    dist("(b) screencap shift y", steps_y)
