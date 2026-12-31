"""The water between the first and the second island from above, with the way pretend captains took: python3 tools/sea/crossing.py <SeaTests crossing file> <out.png>"""
import json, math, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

d = json.load(open(sys.argv[1])); K = 3.2; PAD = 34
isles = [d["first"], d["second"]]
# Turned so that the first beach is at the bottom and the second island beside it.
ang = math.radians(d["first"]["facing"]); c, s = math.cos(ang), math.sin(ang)
def turn(x, z): return x * c - z * s, x * s + z * c
def back(x, z): return x * c + z * s, -x * s + z * c
pts = [turn(*p[:2]) for k in ("way1", "way2") for p in d[k]] + [turn(i["x"] + a * i["half"] * .92, i["z"] + b * i["half"] * .92) for i in isles for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
x0, x1 = min(p[0] for p in pts) - PAD, max(p[0] for p in pts) + PAD; z0, z1 = min(p[1] for p in pts) - PAD, max(p[1] for p in pts) + PAD
W, H = int((x1 - x0) * K), int((z1 - z0) * K)
def at(x, z): u, v = turn(x, z); return (u - x0) * K, (z1 - v) * K

gx, gz = np.meshgrid(x0 + (np.arange(W) + .5) / K, z1 - (np.arange(H) + .5) / K); wx, wz = gx * c + gz * s, -gx * s + gz * c
high = np.full((H, W), -14.0)
for i in isles:
    n = 2 * i["half"] + 1; h = np.array(i["h"], float).reshape(n, n); f = math.radians(i["facing"]); dx, dz = wx - i["x"], wz - i["z"]
    lx = dx * math.cos(f) - dz * math.sin(f) + i["half"]; lz = dx * math.sin(f) + dz * math.cos(f) + i["half"]; ok = (lx >= 0) & (lz >= 0) & (lx < n - 1) & (lz < n - 1)
    a, b = np.clip(lx, 0, n - 1.001), np.clip(lz, 0, n - 1.001); ia, ib = a.astype(int), b.astype(int); fa, fb = a - ia, b - ib
    v = (h[ib, ia] * (1 - fa) + h[ib, ia + 1] * fa) * (1 - fb) + (h[ib + 1, ia] * (1 - fa) + h[ib + 1, ia + 1] * fa) * fb; high = np.where(ok, np.maximum(high, v), high)
def ramp(v, stops):
    xs = [q[0] for q in stops]; return np.stack([np.interp(v, xs, [q[1][k] for q in stops]) for k in range(3)], -1)
rgb = ramp(high, [(-14, (22, 84, 104)), (-4, (30, 104, 122)), (-1.5, (62, 150, 158)), (-.05, (150, 205, 196)), (0, (226, 200, 148)), (1.4, (232, 208, 158)), (2.1, (112, 150, 84)), (8, (92, 134, 74)), (13, (140, 132, 104)), (19, (190, 176, 152))])
gy, gx2 = np.gradient(high * K); shade = np.clip(1 + (gx2 * -.5 + gy * .5) * .16, .72, 1.25)[..., None]; rgb = np.where((high > -1)[..., None], rgb * shade, rgb)
im = Image.fromarray(np.clip(rgb, 0, 255).astype("uint8")); g = ImageDraw.Draw(im, "RGBA")
def font(z):
    for n in ("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",):
        try: return ImageFont.truetype(n, z)
        except OSError: pass
    return ImageFont.load_default()
F, B = font(19), font(24)
for i in isles:
    for t in i["trees"]: x, y = at(*t); g.ellipse((x - 6, y - 6, x + 6, y + 6), fill=(48, 92, 52, 170))
for k, col in (("way1", (255, 255, 255, 255)), ("way2", (255, 196, 84, 255))):
    w = d[k]; off = d["off" + k[-1]]
    for a, b in zip(w, w[1:]):
        g.line([at(*a[:2]), at(*b[:2])], fill=col if a[2] >= off - 1 else col[:3] + (105,), width=4 if a[2] >= off - 1 else 3)
    for m in range(1, 9):
        p = next((p for p in w if p[2] >= off + 60 * m), None)
        if p: x, y = at(*p[:2]); g.ellipse((x - 7, y - 7, x + 7, y + 7), fill=col, outline=(20, 50, 60, 255), width=2); g.text((x + 11, y - (26 if k == "way1" else -6)), f"{m} min", font=F, fill=col, stroke_width=2, stroke_fill=(20, 50, 60, 255))
def tag(x, y, t, f=F, col=(255, 255, 255, 255)): g.text((x, y), t, font=f, fill=col, stroke_width=3, stroke_fill=(20, 50, 60, 255))
for n, (x, z, kind) in enumerate(d["afloat"]):
    u, v = at(x, z)
    if 0 < u < W and 0 < v < H: g.rectangle((u - 7, v - 7, u + 7, v + 7), fill=(150, 92, 48, 255), outline=(255, 235, 200, 255), width=2); tag(u + 13, v - 12, "Cask" if kind == 0 else "Crate" if kind == 1 else "Plank")
turnat = next((p for p in d["way1"] if p[3] == 1), None)
if turnat: u, v = at(*turnat[:2]); g.line((u - 9, v - 9, u + 9, v + 9), fill=(255, 90, 70, 255), width=4); g.line((u - 9, v + 9, u + 9, v - 9), fill=(255, 90, 70, 255), width=4); tag(u - 60, v - 44, "second takes over")
for i, t in zip(isles, ("First island", "Second island")): u, v = at(i["x"], i["z"]); l = g.textlength(t, font=B); tag(u - l / 2, v + (20 if t[0] == "F" else 128), t, B)
m = lambda k: f'{int(d["there" + k] - d["off" + k]) // 60}:{int(d["there" + k] - d["off" + k]) % 60:02d} min'
tag(18, H - 96, f"One captain, bare hands: {m('1')}"); tag(18, H - 68, f"Two captains, oar aboard: {m('2')}", F, (255, 196, 84, 255)); g.line((20, H - 26, 20 + 50 * K, H - 26), fill=(255, 255, 255, 255), width=4); tag(28 + 50 * K, H - 38, "50 m")
im.save(sys.argv[2], optimize=True); print(im.size)
