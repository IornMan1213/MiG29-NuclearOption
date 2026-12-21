"""Take the source model's small yellow stencil digits out of the base colour and every livery made from it.

The model's paint carries a dozen small yellow numerals ("2", "3") on fin and fuselage panels. They are not MiG-29 markings (its
technical stencils are black, red or white), every livery inherits them from the grey base, and on the team schemes some land on or
inside the emblems (a "2" in the BDF badge on the fin). They are found once, in the plain grey base, as small yellow marks with no red
next to them (the red-and-yellow ejection seat triangles and the warning stripe stay); in every texture given, each digit's own
pixels are then filled from the paint round them, inward, so an emblem edge or a stripe under a digit carries on through it. Deterministic and idempotent: a cleaned texture has nothing left to find.

python tools/clean_stencils.py <base.png> <texture.png> [<texture.png> ...]   (the base itself may be among the textures)
"""
import sys
import numpy as np
from PIL import Image

MAX_SIZE = 16          # px: a stencil digit at 2048 is ~4 x 7 px; anything bigger is a marking, a band or a lamp
PAD, RING = 2, 3       # cleared box margin; ring width the fill comes from


def find(base):
    a = np.asarray(Image.open(base).convert("RGB")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    yellow = (r > 110) & (g > 90) & (b < 95) & (r - b > 50) & (g - b > 40) & (abs(r - g) < 70)
    red = (r > 120) & (g < 110) & (b < 110) & (r - g > 50)
    pts = set(zip(*[v.tolist() for v in np.nonzero(yellow)]))
    boxes = []
    while pts:
        p = pts.pop(); todo = [p]; comp = [p]
        while todo:
            y, x = todo.pop()
            for dy in (-2, -1, 0, 1, 2):
                for dx in (-2, -1, 0, 1, 2):
                    n = (y + dy, x + dx)
                    if n in pts: pts.remove(n); todo.append(n); comp.append(n)
        ys = [c[0] for c in comp]; xs = [c[1] for c in comp]
        y0, y1, x0, x1 = min(ys), max(ys), min(xs), max(xs)
        if len(comp) < 6 or y1 - y0 >= MAX_SIZE or x1 - x0 >= MAX_SIZE: continue
        if red[max(0, y0 - 4):y1 + 5, max(0, x0 - 4):x1 + 5].any(): continue   # ejection triangles, warning stripes
        boxes.append((y0, y1, x0, x1))
    return sorted(boxes)


def clean(path, boxes):
    """In each box only the digit's own pixels go (yellowish, and their anti-aliased edge): they are filled from the neighbours
    inward, so a stripe or an emblem edge under a digit carries on through it instead of a flat patch."""
    im = Image.open(path)
    mode = im.mode
    a = np.asarray(im.convert("RGBA")).astype(np.float32)
    H, W = a.shape[:2]
    for y0, y1, x0, x1 in boxes:
        Y0, Y1, X0, X1 = max(0, y0 - PAD - RING), min(H, y1 + PAD + RING + 1), max(0, x0 - PAD - RING), min(W, x1 + PAD + RING + 1)
        win = a[Y0:Y1, X0:X1]
        r, g, b = win[..., 0], win[..., 1], win[..., 2]
        dig = (r > 100) & (g > 80) & (b < 110) & (r - b > 40) & (g - b > 30) & (np.abs(r - g) < 80)
        inside = np.zeros_like(dig); inside[RING:-RING or None, RING:-RING or None] = True
        dig &= inside
        if not dig.any(): continue
        grow = dig.copy()   # two pixels more: the soft edge between the digit and the paint (one left faint dots)
        for _ in range(2):
            g0 = grow.copy()
            grow[1:] |= g0[:-1]; grow[:-1] |= g0[1:]; grow[:, 1:] |= g0[:, :-1]; grow[:, :-1] |= g0[:, 1:]
        todo = grow & inside
        known = ~todo
        while todo.any():
            acc = np.zeros_like(win); cnt = np.zeros(dig.shape, np.float32)
            for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)):
                sh = np.roll(np.roll(known, dy, 0), dx, 1)
                acc += np.roll(np.roll(win, dy, 0), dx, 1) * np.roll(np.roll(known, dy, 0), dx, 1)[..., None]
                cnt += sh
            ready = todo & (cnt > 0)
            if not ready.any(): break
            win[ready] = acc[ready] / cnt[ready][:, None]
            known |= ready; todo &= ~ready
        a[Y0:Y1, X0:X1] = win
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").convert(mode).save(path)


if __name__ == "__main__":
    base, textures = sys.argv[1], sys.argv[2:]
    boxes = find(base)
    print(f"[stencils] {len(boxes)} digits in {base}")
    for t in textures:
        clean(t, boxes)
        print(f"[stencils] cleaned {t}")
