"""Eyes for the small character sprites. At 14 px per unit a face is 3-5 px wide, so the rendered eyes fall under
one pixel and blur away. After the reduction we find the skin patch of the head and paint 1 px dark eyes with a
1 px skin margin (pixel-art style). Pure numpy, so it can be tried on finished sheets without Blender."""
import numpy as np

EYE = np.array([0.07, 0.05, 0.10])
FACE_DIRS = (0, 1, 7)          # direction 0 faces the viewer; 1 and 7 are the 3/4 views


def skin_mask(col, mask):
    r, g, b = col[..., 0], col[..., 1], col[..., 2]
    return mask & (r > 0.55) & (r > g) & (g > b) & (r - b > 0.12) & (g > 0.6 * r)


def _components(m):
    seen = np.zeros_like(m)
    out = []
    h, w = m.shape
    for y in range(h):
        for x in range(w):
            if m[y, x] and not seen[y, x]:
                st = [(y, x)]; seen[y, x] = True; pts = []
                while st:
                    cy, cx = st.pop(); pts.append((cy, cx))
                    for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                        if 0 <= ny < h and 0 <= nx < w and m[ny, nx] and not seen[ny, nx]:
                            seen[ny, nx] = True; st.append((ny, nx))
                out.append(pts)
    return out


def paint_eyes(col, mask, d):
    """col: (h, w, 3) float, mask: (h, w) bool, d: direction index. Returns a new colour array."""
    if d not in FACE_DIRS or not mask.any():
        return col
    ys = np.where(mask.any(axis=1))[0]
    top, bot = ys[0], ys[-1]
    sk = skin_mask(col, mask)
    sk[top + int((bot - top) * 0.5):] = False        # the head is in the upper half of the figure
    comps = [c for c in _components(sk) if len(c) >= 4]
    if not comps:
        return col
    pts = np.array(min(comps, key=lambda c: min(p[0] for p in c)))
    y0, y1, x0, x1 = pts[:, 0].min(), pts[:, 0].max(), pts[:, 1].min(), pts[:, 1].max()
    wd, ht = x1 - x0 + 1, y1 - y0 + 1
    out = col.copy()
    ey = y0 + (1 if ht >= 3 else 0)
    if wd >= 5:
        xs = [x0 + 1, x1 - 1]
    elif wd == 4:
        xs = [x0, x1] if d == 0 else ([x0 + 1] if d == 1 else [x1 - 1])
        xs = [x0, x1] if d == 0 else xs
    elif wd == 3:
        xs = [x0, x1] if d == 0 else ([x0 + 1] if d == 1 else [x0 + 1])
    else:
        xs = [x0]
    if d != 0 and wd >= 5:
        xs = xs   # 3/4 view with a wide patch: both eyes, slightly closer together is not possible at this size
    for x in xs:
        out[ey, x] = EYE
    return out
