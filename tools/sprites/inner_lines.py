"""Draw internal outlines on finished colour sheets, from the height and normal sheets of the same animation:
a pixel darkens where an opaque 4-neighbour differs a lot in height (depth edge) or in surface direction (crease).
usage: python3 -I inner_lines.py <src_dir> <dst_dir> <prefix> [height_thr=0.045] [normal_dot=0.35] [darken=0.5] [rim_gain=1.0]
rim_gain > 1 also brightens the ring of pixels just inside the dark outer outline (a rim that the room light then tints)."""
import sys
import glob
import os
import numpy as np
from PIL import Image
src, dst, prefix = sys.argv[1:4]
ht = float(sys.argv[4]) if len(sys.argv) > 4 else 0.045
nd = float(sys.argv[5]) if len(sys.argv) > 5 else 0.35
dk = float(sys.argv[6]) if len(sys.argv) > 6 else 0.5
rim = float(sys.argv[7]) if len(sys.argv) > 7 else 1.0
os.makedirs(dst, exist_ok=True)
for f in glob.glob(os.path.join(src, f"{prefix}_*_colour.png")):
    base = f[:-len("_colour.png")]
    col = np.array(Image.open(f).convert("RGBA"), np.float32) / 255
    hei = np.array(Image.open(base + "_height.png").convert("RGBA"), np.float32)[..., 0] / 255
    nor = np.array(Image.open(base + "_normal.png").convert("RGBA"), np.float32)[..., :3] / 255 * 2 - 1
    opaque = col[..., 3] > 0.5
    edge = np.zeros(opaque.shape, bool)
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        sh = np.roll(np.roll(hei, dy, 0), dx, 1); sn = np.roll(np.roll(nor, dy, 0), dx, 1); so = np.roll(np.roll(opaque, dy, 0), dx, 1)
        # only the pixel on the far side of a depth step (the one that is lower/behind) gets the line
        edge |= so & ((sh - hei > ht) | ((nor * sn).sum(-1) < nd))
    edge &= opaque
    outline = opaque & (np.abs(col[..., :3] - np.array([0.075, 0.045, 0.09], np.float32)).max(-1) < 0.02)
    ring = np.zeros(opaque.shape, bool)
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        ring |= np.roll(np.roll(outline, dy, 0), dx, 1)
    ring &= opaque & ~outline
    edge &= ~outline
    ring &= ~edge
    col[..., :3] = np.where(edge[..., None], col[..., :3] * dk, col[..., :3])
    if rim > 1.0:
        col[..., :3] = np.where(ring[..., None], np.clip(col[..., :3] * rim + 0.05, 0, 1), col[..., :3])
    Image.fromarray((col * 255 + 0.5).astype(np.uint8)).save(os.path.join(dst, os.path.basename(f)))
