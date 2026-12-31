#!/usr/bin/env python3
"""The captain's notebook: the open book, its page corner, and every thing in it as a pencil sketch, taken from the thing's own picture in icons.py.
    PYTHONPATH=tools/ui python3 tools/ui/book.py      writes Assets/Resources/UI/book.png and Assets/Scripts/UI/UiBook.cs
Something new that can be made, or that something is made of: one word in SKETCHED."""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from icons import ICONS, LATER, MENDS
from sprites import pack, write
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SKETCHED = ('branch hooks pole driftwood fire pot fish_silver limes stew vine rope sailcloth barrel rain_catcher tar tarred_patch float oar blanket blanket_sail shark_lure cutlass spear torch hammer pillow').split() + list(MENDS)
INK = np.array((66, 45, 32), float)


def noise(h, w, size, seed):
    n = ndi.gaussian_filter(np.random.default_rng(seed).normal(size=(h, w)), size); return n / (np.abs(n).max() + 1e-9)


def small(a, size):
    """Premultiplied, so that no dark fringe comes along."""
    k = a[..., 3:] / 255; c = np.dstack([a[..., :3] * k, a[..., 3]]); h, w = a.shape[:2]; f = size / max(h, w); wh = (max(1, round(w * f)), max(1, round(h * f)))
    q = np.dstack([np.asarray(Image.fromarray(c[..., i].astype('float32')).resize(wh, Image.LANCZOS)) for i in range(4)]); al = np.clip(q[..., 3:], 0, 255)
    return np.dstack([np.clip(q[..., :3] * 255 / np.maximum(al, 1), 0, 255), al])


def sketch(n, size=128):
    a = np.asarray({**ICONS, **LATER, **MENDS, 'stew': ICONS['pot']}[n]().outline(1.6).image().convert('RGBA'), float); seed = sum(map(ord, n)); h, w = a.shape[:2]
    # A hand that isn't quite steady.
    y, x = np.mgrid[:h, :w].astype(float); y += noise(h, w, 18, seed) * 3.2; x += noise(h, w, 18, seed + 1) * 3.2; a = np.dstack([ndi.map_coordinates(a[..., i], (y, x), order=1) for i in range(4)])
    al = a[..., 3] / 255; lum = (a[..., :3] @ (.3, .59, .11)) / 255 * al + (1 - al); soft = ndi.gaussian_filter(lum, 1.6); edge = np.hypot(ndi.sobel(soft, 0), ndi.sobel(soft, 1))
    grain = .72 + .28 * noise(h, w, .8, seed + 2) * 2; line = np.clip(np.clip((.34 - lum) / .16, 0, 1) * (ndi.uniform_filter(lum, 21) > .3) + np.clip(edge * 1.5 - .22, 0, 1), 0, 1) * np.clip(grain, 0, 1)
    # Shaded with the side of the pencil, slanting, darker where it is dark.
    hatch = np.clip(np.sin((x * .8 + y) * .55) * .5 + .5, 0, 1) ** 2 * np.clip((.62 - soft) * 1.5, 0, .55) * (al > .5)
    wash = a[..., :3] * .55 + np.array((226, 206, 166)) * .45; wa = al * .42 * (.85 + .3 * noise(h, w, 14, seed + 3)); la = np.clip(line + hatch, 0, 1) * .95; out = la + wa * (1 - la)
    c = (INK * la[..., None] + wash * (wa * (1 - la))[..., None]) / np.maximum(out, 1e-3)[..., None]; im = small(np.dstack([c, out * 255]), size); s = Image.new('RGBA', (size, size)); g = Image.fromarray(im.clip(0, 255).astype('uint8'), 'RGBA'); s.paste(g, ((size - g.width) // 2, (size - g.height) // 2)); return s


def book(w=1000, h=640):
    """Open, from above: a leather cover, a few pages' edges, and two pages with the fold between."""
    y, x = np.mgrid[:h, :w].astype(float); o = np.zeros((h, w, 4)); wob = noise(h, w, 30, 4) * 2.2
    def slab(m, r): dx = np.maximum(np.abs(x - w / 2 + wob) - (w / 2 - m - r), 0); dy = np.maximum(np.abs(y - h / 2 + wob) - (h / 2 - m - r), 0); return np.clip(r - np.hypot(dx, dy) + .5, 0, 1), r - np.hypot(dx, dy)
    a, d = slab(6, 26); leather = np.array((112, 68, 42)) * (1 + .10 * noise(h, w, 2.2, 5) + .10 * noise(h, w, 40, 6))[..., None] * np.clip(.62 + d / 26, .62, 1)[..., None]; o[..., :3] = leather; o[..., 3] = a
    for k in range(4):
        a, d = slab(20 + k * 4, 14); page = np.array((214, 192, 150)) * (.86 + .05 * k); o[..., :3] = o[..., :3] * (1 - a[..., None]) + page * a[..., None] * np.clip(.8 + d / 12, .8, 1)[..., None]
    a, d = slab(38, 10); paper = np.array((235, 217, 178)) * (1 + .035 * noise(h, w, 1.2, 7) + .07 * noise(h, w, 60, 8))[..., None]; paper *= (1 - .16 * np.clip(1 - d / 46, 0, 1) ** 2)[..., None]
    f = np.abs(x - w / 2); paper *= (1 - .42 * np.exp(-f / 12) - .13 * np.exp(-f / 60))[..., None]; paper *= (1 + .04 * np.exp(-((f - 90) / 60) ** 2))[..., None]
    for sx, sy, r in ((.18, .82, 34), (.86, .16, 46)): q = np.abs(np.hypot(x - w * sx + wob * 2, y - h * sy) - r); paper *= (1 - .06 * np.exp(-(q / 2.4) ** 2))[..., None]   # where a mug stood
    o[..., :3] = o[..., :3] * (1 - a[..., None]) + paper * a[..., None]; o[..., 3] *= 255; return Image.fromarray(o.clip(0, 255).astype('uint8'), 'RGBA')


def corner(size=300):
    """The corner of a page, lifted: what shows for a moment when something new goes in."""
    y, x = np.mgrid[:size, :size].astype(float); wob = noise(size, size, 16, 9) * 2; e = np.minimum(x, y) + wob - 8; a = np.clip(e, 0, 1) * np.clip(24 - np.hypot(np.maximum(32 - x, 0), np.maximum(32 - y, 0)) + .5, 0, 1)
    p = np.array((238, 221, 183)) * (1 + .035 * noise(size, size, 1.2, 10) + .06 * noise(size, size, 40, 11))[..., None] * (1 - .22 * np.clip(1 - e / 22, 0, 1) ** 2)[..., None]; return Image.fromarray(np.dstack([p, a * 255]).clip(0, 255).astype('uint8'), 'RGBA')


def marks():
    """Plus, arrow, and the ring round what can be made right now, all in pencil."""
    s = 4; r = {}
    def stroke(w, h, pts, wide, seed):
        im = np.zeros((h * s, w * s)); y, x = np.mgrid[:h * s, :w * s].astype(float)
        for p in pts:
            p = np.asarray(p, float) * s
            for a, b in zip(p[:-1], p[1:]): t = np.clip(((x - a[0]) * (b - a)[0] + (y - a[1]) * (b - a)[1]) / max(1e-6, ((b - a) ** 2).sum()), 0, 1); im = np.maximum(im, np.clip(wide * s / 2 - np.hypot(x - a[0] - t * (b - a)[0], y - a[1] - t * (b - a)[1]) + 1, 0, 1))
        im *= np.clip(.8 + noise(h * s, w * s, 2, seed) * .7, 0, 1); return Image.fromarray(np.dstack([np.full(im.shape + (3,), INK), im * 235]).astype('uint8'), 'RGBA').resize((w, h), Image.LANCZOS)
    r['book_plus'] = stroke(44, 44, [[(22, 6), (21, 38)], [(6, 23), (38, 21)]], 5, 1); r['book_to'] = stroke(76, 44, [[(5, 23), (30, 20), (69, 22)], [(53, 8), (70, 22), (52, 37)]], 5, 2)
    t = np.linspace(-.4, 2 * np.pi + .5, 70); k = np.linspace(.93, 1.0, 70); r['book_ring'] = stroke(168, 156, [np.c_[84 + 78 * k * np.cos(t), 78 + 71 * k * np.sin(t + .06)]], 5, 3); return r


SHEET = {'book': book, 'book_corner': corner, **{'sketch_' + n: (lambda n=n: sketch(n)) for n in SKETCHED}}
if __name__ == '__main__':
    ims = {n: f() for n, f in SHEET.items()}; ims.update(marks()); pos, h = pack(ims, 2048); high = 1024 if h <= 1024 else 2048; write(ims, pos, 2048, high, 'book.png', 'UiBook', ims); print('used', h)
