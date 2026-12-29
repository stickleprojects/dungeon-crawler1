"""Post-process finished colour sheets: lift = gain and gamma on the RGB of opaque pixels (alpha kept).
usage: python3 -I lift.py <src_dir> <dst_dir> <prefix> <gain> <gamma> [saturation]   (only *_colour.png of that prefix)"""
import sys
import glob
import os
import numpy as np
from PIL import Image
src, dst, prefix, gain, gamma = sys.argv[1], sys.argv[2], sys.argv[3], float(sys.argv[4]), float(sys.argv[5])
sat = float(sys.argv[6]) if len(sys.argv) > 6 else 1.0
os.makedirs(dst, exist_ok=True)
for f in glob.glob(os.path.join(src, f"{prefix}_*_colour.png")):
    a = np.array(Image.open(f).convert("RGBA"), np.float32) / 255
    rgb = np.power(a[..., :3], gamma) * gain
    l = rgb @ np.array([0.299, 0.587, 0.114], np.float32)
    rgb = np.clip(l[..., None] + (rgb - l[..., None]) * sat, 0, 1)
    a[..., :3] = np.where(a[..., 3:4] > 0, rgb, a[..., :3])
    Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(os.path.join(dst, os.path.basename(f)))
