"""Sets every floor-tile normal to straight up. The exported tile edges carry sloped (bevel) normals that, at 14 px per
unit, light the 1 px grout line differently from the tile and show as dark dots. Run on the exported floor sheet:
python3 -I tools/sprites/flat_floor.py <dir with floor_block_normal.png>"""
import sys
import numpy as np
from PIL import Image
p = sys.argv[1] + "/floor_block_normal.png"
im = np.asarray(Image.open(p).convert("RGBA")).copy()
m = im[..., 3] > 0
im[m, 0] = 128; im[m, 1] = 255; im[m, 2] = 128
Image.fromarray(im).save(p)
