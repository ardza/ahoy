"""Relief painter: vector shapes in, chunky lit "animated film" sprites out.

Every shape is turned into a soft height field and lit by the same warm key light (up and to the left), cool sky and
warm bounce, so all the icons look like they were made of the same stuff. Units are 0..100 across the sprite.
"""
import math
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

LIGHT = np.array([-0.50, -0.66, 0.60]); LIGHT /= np.linalg.norm(LIGHT)
HALF = LIGHT + np.array([0, 0, 1.0]); HALF /= np.linalg.norm(HALF)
INK = (24, 20, 28)


def hexc(h):
    if isinstance(h, (tuple, list, np.ndarray)): return np.array(h[:3], float) / 255
    h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float) / 255


def s2l(c): return np.where(c <= .04045, c / 12.92, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4)
def l2s(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)


# ---------- shapes: each returns a list of (points, closed) ----------
def ell(cx, cy, rx, ry=None, rot=0, a0=0, a1=360, n=120):
    ry = rx if ry is None else ry
    t = np.radians(np.linspace(a0, a1, n)); r = math.radians(rot)
    x, y = rx * np.cos(t), ry * np.sin(t)
    return np.stack([cx + x * math.cos(r) - y * math.sin(r), cy + x * math.sin(r) + y * math.cos(r)], 1)


def rrect(x, y, w, h, r=4, rot=0):
    r = min(r, w / 2, h / 2); p = []
    for cx, cy, a in ((x + w - r, y + r, -90), (x + w - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180)):
        t = np.radians(np.linspace(a, a + 90, 12)); p += list(zip(cx + r * np.cos(t), cy + r * np.sin(t)))
    p = np.array(p)
    return turn(p, rot, x + w / 2, y + h / 2)


def turn(p, deg, cx=50, cy=50):
    p = np.asarray(p, float); a = math.radians(deg); q = p - (cx, cy)
    return np.stack([cx + q[:, 0] * math.cos(a) - q[:, 1] * math.sin(a), cy + q[:, 0] * math.sin(a) + q[:, 1] * math.cos(a)], 1)


def smooth(pts, closed=True, n=14, tension=0.5):
    """Catmull-Rom through the points. A point given as (x, y, 1) is a sharp corner."""
    P = [(p[0], p[1]) for p in pts]; C = [len(p) > 2 and p[2] for p in pts]; N = len(P); P = np.array(P, float); out = []
    for i in range(N if closed else N - 1):
        a, b = P[i], P[(i + 1) % N]
        p0 = P[(i - 1) % N] if closed or i > 0 else a
        p3 = P[(i + 2) % N] if closed or i + 2 < N else b
        m0 = np.zeros(2) if C[i] else (b - p0) * tension
        m1 = np.zeros(2) if C[(i + 1) % N] else (p3 - a) * tension
        if C[i]: m0 = (b - a) * tension
        if C[(i + 1) % N]: m1 = (b - a) * tension
        for t in np.linspace(0, 1, n, endpoint=False):
            t2, t3 = t * t, t ** 3
            out.append((2 * t3 - 3 * t2 + 1) * a + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * b + (t3 - t2) * m1)
    if not closed: out.append(P[-1])
    return np.array(out)


def star(cx, cy, r1, r2, n=5, rot=-90):
    a = np.radians(rot + np.arange(2 * n) * 180 / n); r = np.where(np.arange(2 * n) % 2, r2, r1)
    return np.stack([cx + r * np.cos(a), cy + r * np.sin(a)], 1)


_rng = np.random.default_rng(7)


def noise(h, w, scale, seed=0, octaves=4):
    r = np.random.default_rng(seed); out = np.zeros((h, w)); amp = 1; tot = 0
    for _ in range(octaves):
        s = max(scale, 1.0); g = r.standard_normal((int(h / s) + 4, int(w / s) + 4))
        z = ndi.map_coordinates(g, np.mgrid[0:h, 0:w] / s + 1.0, order=3, mode='nearest')
        out += z * amp; tot += amp; amp *= .55; scale /= 2.1
    return out / tot


class Sheet:
    def __init__(self, w=240, h=None, ss=3, units=100.0, pad=3.0):
        h = h or w
        self.w, self.h, self.ss = w, h, ss
        self.W, self.H = w * ss, h * ss
        self.pad = pad; self.u = self.W / (units + 2 * pad)   # pixels per unit
        self.rgb = np.zeros((self.H, self.W, 3)); self.a = np.zeros((self.H, self.W))
        self.seed = 1

    # -- masks
    def mask(self, shape=None, stroke=None, width=3, hole=None, taper=None):
        im = Image.new('L', (self.W * 2, self.H * 2), 0); d = ImageDraw.Draw(im); k = self.u * 2
        shapes = shape if isinstance(shape, list) and np.ndim(shape[0]) == 2 else [shape] if shape is not None else []
        for s in shapes: d.polygon([tuple(p) for p in (np.asarray(s, float) + self.pad) * k], fill=255)
        if stroke is not None:
            for s in (stroke if isinstance(stroke, list) and np.ndim(stroke[0]) == 2 else [stroke]):
                s = np.asarray(s, float); L = np.r_[0, np.cumsum(np.hypot(*np.diff(s, axis=0).T))]
                q = np.linspace(0, L[-1], max(3, int(L[-1] * k / 2))); x = np.interp(q, L, s[:, 0]); y = np.interp(q, L, s[:, 1])
                t = q / L[-1]; r = np.full_like(t, width / 2) if taper is None else width / 2 * np.interp(t, np.linspace(0, 1, len(taper)), taper)
                for a, b, c in zip((x + self.pad) * k, (y + self.pad) * k, r * k): d.ellipse((a - c, b - c, a + c, b + c), fill=255)
        if hole is not None:
            for s in (hole if isinstance(hole, list) else [hole]): d.polygon([tuple(p) for p in (np.asarray(s, float) + self.pad) * k], fill=0)
        return np.asarray(im.resize((self.W, self.H), Image.BOX), float) / 255

    # -- painting
    def add(self, shape=None, color='#888888', bevel=6, stroke=None, width=3, hole=None, taper=None, gloss=.25, metal=False,
            tex=0.05, grain=None, shade=1.0, cast=.45, clip=None, edge=.35, flat=False, inset=False, alpha=1.0, paint=None, soft=1.0, m=None):
        """bevel: how far the rounding reaches in, in units. metal: brass-like reflections. grain: angle of wood grain.
        clip: another mask to stay inside. inset: carved in instead of raised. paint: f(X, Y) -> rgb multiplier field."""
        if m is None: m = self.mask(shape, stroke, width, hole, taper)
        if clip is not None: m = m * clip
        if m.max() <= 0: return m
        ys, xs = np.where(m > .002); pad = int(6 * self.u)
        y0, y1 = max(0, ys.min() - pad), min(self.H, ys.max() + pad); x0, x1 = max(0, xs.min() - pad), min(self.W, xs.max() + pad)
        S = (slice(y0, y1), slice(x0, x1)); mm = m[S]; hh, ww = mm.shape
        self.seed += 1
        Y, X = np.mgrid[y0:y1, x0:x1] / self.u - self.pad
        # shadow this shape throws on what is already there
        if cast > 0:
            o = 1.3 * self.u; sh = ndi.gaussian_filter(ndi.shift(mm, (o * 1.25, o * .8), order=1), 1.6 * self.u)
            ao = ndi.gaussian_filter(mm, .9 * self.u)
            dark = 1 - np.clip(sh * cast + ao * cast * .5, 0, .8)
            self.rgb[S] *= dark[..., None]
        base = s2l(hexc(color)); col = np.broadcast_to(base, (hh, ww, 3)).copy()
        if paint is not None: col = paint(X, Y, col)
        if tex: col *= (1 + tex * 2.2 * noise(hh, ww, 9 * self.u, self.seed) + tex * .8 * noise(hh, ww, 2.2 * self.u, self.seed + 50))[..., None]
        if grain is not None:
            a = math.radians(grain); U = X * math.cos(a) + Y * math.sin(a); V = -X * math.sin(a) + Y * math.cos(a)
            r = np.random.default_rng(self.seed); g1 = r.standard_normal((64, 512))
            q = ndi.map_coordinates(g1, [(U * .10 + 9) % 63, (V * 1.9 + 40 + 1.2 * np.sin(U * .11 + self.seed)) % 511], order=1)
            q2 = ndi.map_coordinates(g1, [(U * .05 + 30) % 63, (V * .55 + 200) % 511], order=1)
            col *= np.clip(1 + .13 * q + .12 * q2, .45, 1.6)[..., None]
        if flat:
            lit = col
        else:
            d = ndi.distance_transform_edt(mm > .5) / self.u
            b = max(bevel, .1); t = np.clip(d / b, 0, 1); hgt = b * np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1)) * .85
            hgt = ndi.gaussian_filter(hgt, soft * (.12 * b + .15) * self.u)
            if tex: hgt = hgt + .05 * tex / .05 * noise(hh, ww, 1.6 * self.u, self.seed + 9, 2) * .35
            if inset: hgt = -hgt
            gy, gx = np.gradient(hgt * self.u)
            n = np.stack([-gx, -gy, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
            nl = n @ LIGHT; nh = np.clip(n @ HALF, 0, 1)
            if metal:
                # painted brass: bright sky band, dark horizon, warm floor
                e = -n[..., 1] * .8 - n[..., 0] * .5 + .12 * noise(hh, ww, 7 * self.u, self.seed + 3)
                ramp_x = np.array([-1.1, -.75, -.42, -.15, .05, .28, .5, .72, 1.1]); ramp_y = np.array([.62, .42, .16, .30, .62, .88, 1.25, 2.3, 1.7])
                k = np.interp(e, ramp_x, ramp_y) * shade
                tint = np.array([1.0, .93, .80])
                lit = col * k[..., None] * 1.12 + np.clip(k - 1.0, 0, 9)[..., None] * tint * .25
                lit += (np.clip(nh, 0, 1) ** 70)[..., None] * np.array([1, .96, .86]) * 1.0
            else:
                w = np.clip(nl * .78 + .22, 0, 1) ** 1.15
                sky = np.clip(-n[..., 1] * .5 + .5, 0, 1); floor = 1 - sky
                k = (w[..., None] * np.array([1.32, 1.20, 1.02]) + sky[..., None] * np.array([.10, .15, .22]) + floor[..., None] * np.array([.20, .12, .08]))
                k = 1 + (k - 1) * shade
                # skin-like glow in the shadow edge
                lit = col * k * .98
                rim = np.clip(1 - n[..., 2], 0, 1) ** 2.2 * np.clip(n[..., 0] * .6 + n[..., 1] * .3 + .25, 0, 1)
                lit += rim[..., None] * np.array([.35, .5, .55]) * .22 * shade
                lit += (nh ** (12 + 130 * gloss))[..., None] * np.array([1, .97, .9]) * gloss * .9
            if edge:
                e = np.clip(1 - d / 1.1, 0, 1); lit = lit * (1 - edge * e[..., None] * .8)
        A = (mm * alpha)[..., None]; old = self.a[S][..., None]
        na = A + old * (1 - A)
        self.rgb[S] = np.where(na > 1e-5, (np.clip(lit, 0, 1.6) * A + self.rgb[S] * old * (1 - A)) / np.maximum(na, 1e-5), 0)
        self.a[S] = na[..., 0]
        return m

    def shadow_inside(self, m, amount=.5, dx=1.5, dy=2.0, blur=2.0):
        """Darken inside a mask near its top-left lip, so it reads as a hollow."""
        inv = 1 - m; sh = ndi.gaussian_filter(ndi.shift(inv, (dy * self.u, dx * self.u), order=1, cval=1), blur * self.u)
        self.rgb *= (1 - np.clip(sh * amount, 0, .9) * m)[..., None]

    def glow(self, cx, cy, r, color, power=1.0, clip=None):
        Y, X = np.mgrid[0:self.H, 0:self.W] / self.u - self.pad; g = np.exp(-((X - cx) ** 2 + (Y - cy) ** 2) / (r * r)) * power
        if clip is not None: g = g * clip
        self.rgb += g[..., None] * s2l(hexc(color))

    def outline(self, w=2.2, color=INK, alpha=1.0):
        d = ndi.distance_transform_edt(self.a < .5) / self.u
        o = np.clip((w - d) * self.u + .5, 0, 1) * alpha
        c = s2l(hexc(color)); na = self.a + o * (1 - self.a)
        self.rgb = np.where(na[..., None] > 1e-5, (self.rgb * self.a[..., None] + c * (o * (1 - self.a))[..., None]) / np.maximum(na[..., None], 1e-5), 0)
        self.a = na; return self

    def drop(self, dx=.8, dy=1.8, blur=1.8, alpha=.45, color=(10, 10, 20)):
        s = ndi.gaussian_filter(ndi.shift(self.a, (dy * self.u, dx * self.u), order=1), blur * self.u) * alpha
        c = s2l(hexc(color)); na = self.a + s * (1 - self.a)
        self.rgb = np.where(na[..., None] > 1e-5, (self.rgb * self.a[..., None] + c * (s * (1 - self.a))[..., None]) / np.maximum(na[..., None], 1e-5), 0)
        self.a = na; return self

    def image(self):
        """Down-sample in linear light with premultiplied alpha, then bleed colour under the transparent edge."""
        k = self.ss; pm = self.rgb * self.a[..., None]
        pm = pm.reshape(self.h, k, self.w, k, 3).mean((1, 3)); a = self.a.reshape(self.h, k, self.w, k).mean((1, 3))
        rgb = np.where(a[..., None] > 1e-4, pm / np.maximum(a[..., None], 1e-4), 0)
        idx = ndi.distance_transform_edt(a < .02, return_distances=False, return_indices=True)
        rgb = rgb[idx[0], idx[1]]
        # gentle filmic shoulder so highlights keep their colour
        rgb = np.where(rgb > .75, .75 + .25 * np.tanh((rgb - .75) / .35), rgb)
        return Image.fromarray((np.dstack([l2s(rgb), np.clip(a, 0, 1)]) * 255 + .5).astype('uint8'), 'RGBA')
