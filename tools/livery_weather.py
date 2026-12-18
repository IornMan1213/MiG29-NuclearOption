"""Worn versions of the MiG's liveries, as frontline 9.12s look: exhaust soot round the rear fuselage and nozzles, gun gas staining aft of
the GSh-30-1 port on the left LERX, grime streaks running aft with the airflow, a dirty belly and sun-faded panels on top.

python tools/livery_weather.py <dmg_pos.npz> <in.png> <out.png> [<in.png> <out.png> ...] [--strength 1.0] [--preview <dir>]

Every effect works from each texel's position on the airframe (MiG frame, metres: x right, y up, z forward), which damage_textures.py
already rasterises into mig29_dmg_pos.npz, so the dirt lands where the real dirt does whatever the UV layout. Texels outside the skin are
left alone. Deterministic: the noise is seeded, so a rebuild gives the same picture.
"""
import os, sys
import numpy as np
from PIL import Image

args = [a for a in sys.argv[1:]]
strength = 1.0
preview = None
if "--strength" in args:
    i = args.index("--strength"); strength = float(args[i + 1]); del args[i:i + 2]
if "--preview" in args:
    i = args.index("--preview"); preview = args[i + 1]; del args[i:i + 2]
POS = args[0]
pairs = list(zip(args[1::2], args[2::2]))
if not pairs:
    sys.exit(__doc__)

GUN = np.array([-0.597, 0.051, 7.24])        # MiG29Weapons.GunMuzzle
NOZ_X, NOZ_Y, NOZ_Z0, NOZ_Z1 = 0.885, -0.28, -2.8, -3.72   # nozzles.json layout: axis root and end

d = np.load(POS)
P, cov = d["pos"], d["cov"]
N = cov.shape[0]
x, y, z = P[..., 0], P[..., 1], P[..., 2]


def value_noise(px, py, pz, scale, seed):
    """Smooth 3D value noise in [0, 1] at the given points (cell size `scale` metres per axis: a tuple stretches it)."""
    rng = np.random.default_rng(seed)
    table = rng.random(4096).astype(np.float32)
    sx, sy, sz = scale if isinstance(scale, tuple) else (scale, scale, scale)
    gx, gy, gz = px / sx, py / sy, pz / sz
    ix, iy, iz = np.floor(gx).astype(np.int64), np.floor(gy).astype(np.int64), np.floor(gz).astype(np.int64)
    fx, fy, fz = gx - ix, gy - iy, gz - iz
    fx, fy, fz = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy), fz * fz * (3 - 2 * fz)

    def h(a, b, c):
        return table[((a * 73856093) ^ (b * 19349663) ^ (c * 83492791)) & 4095]

    out = 0.0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (fx if dx else 1 - fx) * (fy if dy else 1 - fy) * (fz if dz else 1 - fz)
                out = out + w * h(ix + dx, iy + dy, iz + dz)
    return out


def fbm(px, py, pz, scale, seed, octaves=3):
    total, amp, norm = 0.0, 1.0, 0.0
    for o in range(octaves):
        s = tuple(v / (2 ** o) for v in scale) if isinstance(scale, tuple) else scale / (2 ** o)
        total = total + amp * value_noise(px, py, pz, s, seed + o)
        norm += amp; amp *= 0.5
    return total / norm


X, Y, Z = x[cov], y[cov], z[cov]
ax = np.abs(X)

# exhaust soot: strongest on the rear fuselage round the nozzle roots, the tail boom ends and the 'beaver tail' between the nozzles,
# fading forward over ~2.5 m, streaky along the flow
r = np.sqrt((ax - NOZ_X) ** 2 + (Y - NOZ_Y) ** 2)
along = np.clip((-0.3 - Z) / 2.5, 0, 1)
soot = np.clip(1 - r / 1.7, 0, 1) ** 1.2 * along
soot *= 0.5 + 0.5 * fbm(X, Y, Z, (0.2, 0.2, 1.0), 11)
soot = np.clip(soot * 1.1, 0, 1)

# gun gas: a dark fan running aft from the port, widening and fading over 3 m
dz = GUN[2] - Z
lat = np.sqrt((X - GUN[0]) ** 2 + (Y - GUN[1]) ** 2)
width = 0.22 + 0.12 * np.clip(dz, 0, None)
gun = np.where((dz > -0.08) & (dz < 4.0) & (X < 0.1), np.clip(1 - lat / width, 0, 1) ** 0.7 * np.clip(1 - dz / 4.0, 0, 1) ** 0.8, 0)
gun = np.clip(gun * (0.55 + 0.45 * fbm(X, Y, Z, (0.08, 0.08, 0.5), 23)) * 1.2, 0, 1)

# grime streaks: thin dark streaks running aft (long noise cells along z), more on the sides and under
streak_n = fbm(X, Y, Z, (0.05, 0.05, 1.6), 37)
streak = np.clip((streak_n - 0.58) * 4.0, 0, 1) * np.clip(0.9 - Y / 2.0, 0.2, 1)

# belly dirt
belly = np.clip((-0.25 - Y) / 0.5, 0, 1) * (0.5 + 0.5 * fbm(X, Y, Z, 0.6, 41))

# sun-faded patches on top: lighter, greyer
fade = np.clip((Y - 0.35) / 0.6, 0, 1) * np.clip((fbm(X, Y, Z, 0.9, 53) - 0.45) * 2.5, 0, 1)

SOOT_COL = np.array([0.10, 0.095, 0.09], np.float32)
GRIME_COL = np.array([0.28, 0.25, 0.21], np.float32)

for src, dst in pairs:
    im = np.asarray(Image.open(src).convert("RGB").resize((N, N))).astype(np.float32) / 255
    c = im[cov]
    k = strength
    c = c + (SOOT_COL - c) * (0.9 * k * soot)[:, None]
    c = c + (SOOT_COL - c) * (0.65 * k * gun)[:, None]
    c = c + (GRIME_COL - c) * (0.22 * k * streak)[:, None]
    c = c + (GRIME_COL - c) * (0.18 * k * belly)[:, None]
    grey = c.mean(-1, keepdims=True)
    c = c + ((grey * 1.08 + 0.03) - c) * (0.35 * k * fade)[:, None]
    out = im.copy(); out[cov] = np.clip(c, 0, 1)
    Image.fromarray((out * 255 + 0.5).astype(np.uint8)).save(dst)
    print(f"[weather] {os.path.basename(src)} -> {os.path.basename(dst)}: soot {float((soot > 0.1).mean()) * 100:.1f}% of the skin, "
          f"gun gas {float((gun > 0.1).mean()) * 100:.2f}%, streaks {float((streak > 0.1).mean()) * 100:.1f}%")
    if preview:
        os.makedirs(preview, exist_ok=True)
        Image.fromarray((out * 255 + 0.5).astype(np.uint8)).resize((1024, 1024)).save(os.path.join(preview, os.path.basename(dst)))
