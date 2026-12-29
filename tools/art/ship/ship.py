"""The ship pieces, all in ship space. Numbers mirror Assets/Scripts/Core/ShipLayout.cs."""
import math, numpy as np
from kit import *
from parts import *
Y = V(0, 1, 0); Z = V(0, 0, 1); X = V(1, 0, 0)
ip = lambda x, t: float(np.interp(x, [a for a, _ in t], [b for _, b in t]))
ol = lambda z: z if z > -1 else -1. if z > -5 else z + 4   # v2 is the first hull with 4 m of straight midship let in
sheer = lambda z: .85 * ((ol(z) - .5) / 13) ** 2
ZST = [(-4.9, 9.0), (-4.4, 10.6), (-3.6, 11.9), (-2.6, 12.7), (-1.4, 13.3), (0, 13.75), (2.5, 14.25), (4.5, 14.6)]
ZSN = [(-4.9, -14.1), (-3, -14.8), (-1.9, -15.3), (-1.2, -16.0), (-.5, -16.9), (0, -17.2), (5, -17.6)]
FY = [(-4.9, .10), (-4.6, 1.0), (-4.2, 2.1), (-3.6, 3.2), (-2.9, 3.92), (-2.2, 4.22), (-1.4, 4.36), (-.7, 4.32), (0, 4.2), (6, 4.2)]
def sm(t, x, w=.25): return sum(ip(x + d * w, t) for d in (-1, -.5, 0, .5, 1)) / 5
zst = lambda y: sm(ZST, y); zsn = lambda y: sm(ZSN, y)
def hw(z, y):
    z = ol(z)
    b = sm(FY, y, .18); lo = min(1, max(0, -y / 4.5))
    if z > 5: s = min(1, (z - 5) / (zst(y) - 5)); b *= (1 - s * s) ** (.65 + .35 * lo)
    if z < -5: b *= (1 - .04 * ((-5 - z) / 8) ** 2) * (1 - .78 * min(1, max(0, (-.6 - y) / 4)) * smooth((-3.5 - z) / 9))
    return b
def hp(z, y, sd, o=0.):
    p = V(hw(z, y), y, z); n = hn(z, y); p = p + n * o; return V(p[0] * sd, p[1], p[2])
def hn(z, y):
    e = .06; dy = (hw(z, y + e) - hw(z, y - e)) / (2 * e); dz = (hw(min(z + e, zst(y) - .02), y) - hw(min(z, zst(y) - .08) - e, y)) / (2 * e); return unit(V(1, -dy, -max(-6, min(2, dz))))
RAIL = 1.0; QD, FD = 2.8, 2.5

STERNX = (-2.35, 0, 2.35)
HULL = {'plank': (3, 150), 'tar': (2, 140), 'weed': (2, 130), 'teal': (2, 150), 'trim': (2, 110), 'beam': (1, 110), 'honey': (1, 130), 'red': (1, 100), 'navy': (1, 90), 'trimworn': (1, 110), 'skin': (1, 40), 'cream': (1, 24), 'ink': (1, 16), 'iron': (1, 70), 'brass': (1, 60), 'end': (1, 70), 'rope': (1, 44), 'ropebig': (1, 60), 'glass': (1, 100)}
def strip(k, fn, ts, w, t, mat, bev=.02, bs=1, end='end', tint=None):
    """sweep fn(t)->(point, normal, width scale)"""
    q = [fn(x) for x in ts]; k.sweep([a[0] for a in q], rect(w, t, bev, bs), mat, up=np.array([a[1] for a in q]), end=end, scale=np.array([[a[2], 1] for a in q]), tint=tint)
def peg(k, p, n, r=.026, mat='end'):
    """Oda's mark: fat hand-carved wooden pegs instead of nails"""
    k.lathe([(r, -.01), (r * .95, .012), (r * .7, .022)], p, mat, n, 7, up=unit(np.cross(n, (.3, .9, .2))))
def patch(k, p, n, along, L, w, mat='honey', t=.045, pegs=True):
    n = unit(n); a = unit(np.asarray(along, float) - n * np.dot(along, n)); b = np.cross(n, a); p = np.asarray(p, float); k.plank(p - a * L / 2, p + a * L / 2, w, t, mat, up=n, seg=3, bev=.014, bs=2, warp=.01)
    if pegs: [peg(k, p + a * (s * (L / 2 - .07) + k.r(-.01, .01)) + b * q * w * .27 + n * t / 2, n) for s in (-1, 1) for q in (-1, 1)]
GLYPH = {'M': (1.15, [((0, 0), (0.05, 1)), ((.05, 1), (.55, .35)), ((.55, .35), (1.05, 1)), ((1.05, 1), (1.1, 0))]), 'E': (.8, [((0, 0), (0, 1)), ((0, 1), (.7, 1)), ((0, .52), (.55, .52)), ((0, 0), (.72, 0))]), 'R': (.85, [((0, 0), (0, 1)), ((0, 1), (.62, .93)), ((.62, .93), (.66, .58)), ((.66, .58), (0, .46)), ((.25, .48), (.78, 0))]), 'Y': (.9, [((0, 1), (.42, .48)), ((.86, 1), (.42, .48)), ((.42, .48), (.42, 0))]), 'I': (.3, [((.1, 0), (.1, 1))]), 'D': (.85, [((0, 0), (0, 1)), ((0, 1), (.5, .86)), ((.5, .86), (.74, .5)), ((.74, .5), (.5, .12)), ((.5, .12), (0, 0))]), 'O': (.95, [((.4, 0), (0, .45)), ((0, .45), (.38, 1)), ((.38, 1), (.8, .55)), ((.8, .55), (.4, 0))]), 'W': (1.2, [((0, 1), (.25, 0)), ((.25, 0), (.55, .62)), ((.55, .62), (.86, 0)), ((.86, 0), (1.1, 1))]), ' ': (.55, [])}
def nameboard(k, o):
    """MERRY WIDOW in nailed battens. The maker ran out of room; the last letter fell off and is an M put back upside down."""
    n = V(0, 0, -1); k.plank(o + V(-.16, .29, .03), o + V(5.05, .31, .03), .74, .07, 'plank', up=n, seg=7, bev=.025, bs=2, warp=.012); x = 0.
    for i, ch in enumerate('MERRY WIDOW'):
        last = i == 10; w, st = GLYPH['M' if last else ch]; h = .46 * (1 - .012 * i) ; sq = .40 if i < 7 else .345; tilt = k.r(-.05, .05) + (.10 if last else 0); m = 'honey' if last else 'trim'; b = o + V(x, .06 + k.r(-.02, .02), -.02)
        for (x0, y0), (x1, y1) in st:
            if last: x0, y0, x1, y1 = w - x0, 1 - y0, w - x1, 1 - y1
            p, q = V(x0 * sq + y0 * tilt * .4, y0 * h, 0), V(x1 * sq + y1 * tilt * .4, y1 * h, 0); d = unit(q - p) * .025; k.plank(b + p - d, b + q + d, .066, .05, m, up=n, seg=1, bev=.013, bs=2, warp=.004, taper=.08)
        if last: peg(k, b + V(.22, .25, -.02), n, .022); peg(k, b + V(.05, .08, -.02), n, .022)
        x += w * sq + (.035 if i > 6 else .055)
def widow(k):
    """the Merry Widow herself: carved by a carpenter who liked her, repainted by people who were not painters"""
    f = zst(1.) ; b = V(0, .55, f - .08); ax = unit(V(0, 1, .40)); fw = unit(V(0, -.40, 1)); T = lambda x, h, z: b + X * x + ax * h + fw * z
    up = (0, 0, 1); k.lathe([(.10, -.35), (.24, -.1), (.36, .15), (.46, .42), (.50, .70), (.44, .95), (.31, 1.18), (.27, 1.30)], b, 'navy', ax, 18, squash=.92, up=X, end='navy')
    for i in range(9): a = -1.9 + 3.8 * i / 8; k.sweep([T(math.sin(a) * r_, h, math.cos(a) * r_ * .92) for r_, h in ((.345, .13), (.455, .40), (.50, .68), (.45, .92))], ring(.03, 6), 'navy', up=X, scale=[.5, 1.1, 1, .4])   # skirt folds
    k.lathe([(.29, 1.24), (.37, 1.36), (.40, 1.52), (.33, 1.68), (.17, 1.80), (.13, 1.90)], b, 'red', ax, 16, squash=.86, up=X)          # bodice
    k.lathe([(.44, 1.38), (.47, 1.44), (.42, 1.62), (.26, 1.80), (.17, 1.86)], b - fw * .05, 'navy', ax, 16, squash=.80, up=X); k.poly([T(-.12, 1.62, .33), T(.12, 1.62, .33), T(.05, 1.32, .40), T(-.04, 1.28, .41)], fw, .05, 'navy', bev=.015)   # shawl and its knot
    h = T(0, 2.08, .10); k.ball(h, .245, 'skin', 18, 12, axis=ax, flat=1.05); k.ball(h + fw * .13 - ax * .10, .155, 'skin', 14, 9, axis=ax, flat=.8)
    for s in (-1, 1): k.ball(h + X * s * .125 + fw * .185 - ax * .035, .062, 'red', 10, 7, axis=fw, flat=.6)
    k.sweep([h + X * x + fw * (.262 - .9 * x * x) + ax * (-.135 + 1.9 * x * x) for x in np.linspace(-.11, .11, 7)], rect(.050, .03, .01), 'ink', up=fw, end='ink', scale=[.4, .8, 1, 1.1, 1, .8, .4]); k.sweep([h + X * x + fw * (.274 - .9 * x * x) + ax * (-.122 + 1.9 * x * x) for x in np.linspace(-.075, .075, 5)], rect(.020, .02, .005), 'cream', up=fw, end='cream')
    k.ball(h + X * .095 + fw * .215 + ax * .055, .036, 'cream', 10, 7); k.ball(h + X * .098 + fw * .246 + ax * .055, .017, 'ink', 8, 6); k.sweep([h + X * (-.095 + x) + fw * .232 + ax * (.05 + 4 * x * x) for x in (-.04, 0, .04)], rect(.016, .02, .004), 'ink', up=fw, end='ink')   # one eye shut
    for s in (-1, 1): k.sweep([h + X * s * x + fw * (.235 - .5 * x) + ax * y for x, y in ((.045, .105), (.09, .125 + .012 * s), (.15, .105))], rect(.026, .025, .006), 'ink', up=fw, end='ink')
    peg(k, h + fw * .245 - ax * .025, fw + ax * .1, .036); k.lathe([(.036, 0), (.034, .075), (.022, .09)], h + fw * .235 - ax * .025, 'end', fw + X * .12, 8)                                      # her nose is one of Oda's pegs
    k.lathe([(.30, -.10), (.315, .02), (.29, .16), (.20, .28), (.08, .335), (0, .345)], h - fw * .06 + ax * .01, 'navy', ax, 18, up=X); k.sweep([h + X * math.sin(a) * .285 + ax * (math.cos(a) * .285 + .02) + fw * (.085 + .02 * math.cos(9 * a)) for a in np.linspace(-2.05, 2.05, 19)], rect(.035, .09, .012), 'cream', up=fw, end='cream')      # bonnet and frill
    # right hand on her hip, left hand with the mug, held out in front
    k.sweep([T(-.34, 1.58, 0), T(-.60, 1.38, -.02), T(-.66, 1.24, .06), T(-.50, 1.10, .20), T(-.40, 1.06, .26)], ring(.095, 10), 'red', up=ax, scale=[1.15, 1.05, 1, .85, .6]); k.ball(T(-.38, 1.05, .29), .085, 'skin', 10, 7)
    k.sweep([T(.34, 1.58, 0), T(.50, 1.44, .16), T(.50, 1.42, .34), T(.40, 1.56, .54)], ring(.095, 10), 'red', up=ax, scale=[1.15, 1.05, .95, .75]); k.ball(T(.38, 1.60, .60), .09, 'skin', 10, 7)
    c = T(.36, 1.56, .72); k.lathe([(.105, -.13), (.115, -.10), (.105, .10), (.115, .13), (.09, .13), (.085, .05), (0, .04)], c, 'plank', ax + X * .12, 14); k.hoop(c + ax * .07, .112, .03, .01, 'iron', ax, 14); k.hoop(c - ax * .08, .114, .03, .01, 'iron', ax, 14)
    [k.ball(c + X * x + ax * y + fw * z, q, 'cream', 8, 6) for x, y, z, q in ((0, .13, 0, .07), (.06, .14, .03, .05), (-.05, .15, .03, .055), (.02, .15, -.05, .05), (.05, .11, .10, .035))]
def hull(k):
    # ---- body strakes, keel to main wale
    ylev = [-4.72]; arc = lambda a, b: math.hypot(b - a, hw(0, b) - hw(0, a))
    while ylev[-1] < -.32:
        y = ylev[-1]
        while arc(ylev[-1], y) < .42 and y < 0: y += .01
        ylev.append(y)
    ylev[-1] = -.30; q = [(y + 4.72) / 4.72 for y in ylev]; lev = lambda f, z: -4.72 + f * (4.72 + sheer(z))
    for sd in (-1, 1):
        def back(u, v): y = -4.72 + v * 4.75; y = lev(v, 0); a, b = zsn(y) + .05, zst(y) - .12; z = a + (b - a) * u; return hp(z, y, sd, -.13)
        k.surf(back, 26, 12, 'tar', .05, ulen=30, vlen=6, folds=12)
        for i in range(len(q) - 1):
            f = (q[i] + q[i+1]) / 2; ym = ylev[i]; mat = 'weed' if ym < -3.3 else 'tar' if ym < -2.3 else 'plank'; a, b = zsn(lev(f, -16)) - .02, zst(lev(f, 13)) - .03
            def fn(t, f=f, i=i):
                z = a + (b - a) * t; y = lev(f, z); w = np.linalg.norm(hp(z, lev(q[i+1], z), sd) - hp(z, lev(q[i], z), sd)); n = hn(z, y) * V(sd, 1, 1); return hp(z, y, sd, -.045), n, max(.02, w * .975)
            cs = k.cuts(0, b - a, 5.); cs = [c / (b - a) for c in cs]
            for c0, c1 in zip(cs[:-1], cs[1:]):
                o = k.r(-.012, .012); nn = max(3, int((c1 - c0) * 24)); ts = np.linspace(c0 + .0004, c1 - .0004, nn); ts = np.concatenate([ts[:-1], 1 - (1 - ts[-2]) * np.array([.72, .48, .28, .13, .04, 0])]) if c1 > .999 else ts
                strip(k, lambda t, o=o: (lambda r: (r[0] + r[1] * o, r[1], r[2]))(fn(t)), ts, 1., .09, mat, .022)
                for t in (c0 + .003, c1 - .003) if ym > -2.6 else ():
                    p, n, w = fn(t); [k.nail(p + n * (.045 + o) + Y * s * w * .25, n, .022, h=.3) for s in (-1, 1)]
        # wales
        def wale(y0, h, t, mat, o=.03, z0=None, z1=None, dz=0.):
            a, b = (z0 if z0 is not None else zsn(y0) - .1), (z1 if z1 is not None else zst(y0 + .7) - .05); z = np.concatenate([np.linspace(a, 7, 14)[:-1], b - (b - 7) * (1 - np.linspace(0, 1, 14)) ** 1.7]) if b > 8 else np.linspace(a, b, 12)
            strip(k, lambda s: (hp(s, y0 + sheer(s), sd, o), hn(s, y0 + sheer(s)) * V(sd, 1, 1), 1), z, h, t, mat, .035, 2)
        wale(-.17, .30, .20, 'trim'); wale(-.62, .16, .15, 'beam'); wale(-1.75, .22, .16, 'beam')
        # ---- upper works: (z0, z1, top, rows, inner skin)
        inn = -.17
        def rows(z0, z1, top, n, holes=(), inner=True, mats=('teal',), y0=.0, win=()):
            for i in range(n):
                yc = lambda c: sheer(c) + (top(c) - sheer(c)) * (i + .5) / n; hh = (top(z0) - sheer(z0)) / n
                for a, b in k.spans(z0, z1, list(holes) + [(c - w / 2, c + w / 2) for c, y_, w, h_ in win if abs(yc(c) - y_) < h_ / 2 + hh * .22]):
                    def fn(z, o, i=i): bt = sheer(z) + y0; h = (top(z) - bt) / n; y = bt + h * (i + .5); return hp(z, y, sd, o), hn(z, max(y, .1)) * V(sd, 1, 1), h * .97
                    cs = k.cuts(a, b, 3.4)
                    for c0, c1 in zip(cs[:-1], cs[1:]):
                        z = np.linspace(c0 + .004, c1 - .004, max(3, int((c1 - c0) * (1.4 if c1 < 6 else 3)))); e = zst(sheer(13) + (top(13) - sheer(13)) * (i + .5) / n) - .03; z = np.concatenate([z[:-1], e - (e - z[-2]) * np.array([.72, .48, .28, .13, .04, 0])]) if c1 > 13 else z; o = k.r(-.008, .008); strip(k, lambda s: fn(s, -.05 + o), z, 1., .07, mats[i % len(mats)], .018)
                    if inner:
                        cs = k.cuts(a, b, 2.6)
                        for c0, c1 in zip(cs[:-1], cs[1:]): z = np.linspace(c0 + .004, c1 - .004, max(3, int((c1 - c0) * 2))); o = k.r(-.006, .006); strip(k, lambda s: fn(s, -.145 + o), z, 1., .06, 'plank', .018)
        gate = [(-.6, 1.6)] if sd < 0 else []
        rows(-9, 7, lambda z: .93, 3, gate); rows(-17.25, -9, lambda z: QD + .22, 8, inner=False, win=[(z, 1.55, 1.0, 1.0) for z in (-15., -11.6)]); rows(7, zst(1.2) - .15, lambda z: FD + .16, 7, inner=False)
        for y in (.62, 2.42):   # gold mouldings on the stern flank
            strip(k, lambda s: (hp(s, y + sheer(s) * .6, sd, .02), hn(s, y) * V(sd, 1, 1), 1), np.linspace(-17.4, -9, 8), .10, .09, 'trim', .03, 2)
        strip(k, lambda s: (hp(s, 1.75 + sheer(s), sd, .02), hn(s, 1.75) * V(sd, 1, 1), 1), zst(2.4) - .05 - (zst(2.4) - 7.05) * (1 - np.linspace(0, 1, 16)) ** 1.7, .10, .09, 'trim', .03, 2)
        # stanchions inside the main bulwark, gate posts
        zs = [-8.9, -7.75, -6.6, -5.45, -4.3, -3.1, -1.9, -.68, 1.68, 2.75, 3.85, 4.95, 6.0, 6.92]
        for z in zs:
            big = z in (-.68, 1.68, -8.9, 6.92); x = hw(z, .5) + inn - .07; s = .20 if big else .15
            k.plank((sd * (x + (.03 if big else 0)), -.05, z), (sd * (x + (.03 if big else 0)), (1.0 if not (big and abs(z - .5) < 2) else 1.16) - .04, z), s, s, 'beam', up=(sd, 0, 0), seg=2, bev=.028, bs=2, warp=.006)
            if big and abs(z - .5) < 2: k.lathe([(.12, 0), (.13, .02), (.06, .05), (.09, .09), (.10, .13), (.07, .18), (0, .20)], (sd * (x + .03), 1.11, z), 'trim', n=12)
        # cap rail
        def cap(z0, z1, yf, w=.30, h=.115, n=10, off=-.09, mat='trim'): strip(k, lambda s: (hp(s, yf(s), sd, 0) + V(sd * off, 0, 0) - Y * h / 2, V(0, 1, 0), 1), np.linspace(z0, z1, n), w, h, mat, .035, 3)
        for a, b, m in ((-8.2, -1.9, 'trim'), (-1.9, -.58, 'trimworn'), (1.58, 2.9, 'trimworn'), (2.9, 7.02, 'trim')) if sd < 0 else ((-8.2, 1.3, 'trim'), (1.3, 4.3, 'trimworn'), (4.3, 7.02, 'trim')): cap(a + .004, b - .004, lambda s: 1.0, n=max(4, int((b - a) * 1.6)), mat=m)   # paint is gone where people grab
        z = 4.3 if sd > 0 else -1.9   # a sprung joint, fished with battens and lashed
        for e in (-1, 1): k.plank((sd * (4.11 + e * .165), .94, z - .42), (sd * (4.11 + e * .165), .945, z + .40), .085, .035, 'honey', up=(sd, 0, 0), seg=2, bev=.012, bs=2)
        for q_ in (-.28, -.235, -.19, .17, .215, .26): k.sweep([(sd * 4.11 + x, y, z + q_ + .008 * x) for x, y in ((-.20, .885), (-.20, .99), (-.16, 1.012), (.16, 1.012), (.20, .99), (.20, .885), (.16, .868), (-.16, .868))], ring(.02, 7), 'rope', up=Z, closed=True, wrapv=True)
        for z, y, a, m in (((3.1, -.95, .06, 'honey'), (3.35, -1.32, -.05, 'plank'), (-10.3, -.42, .03, 'honey'), (-13.6, .62, -.04, 'honey')) if sd < 0 else ((-2.9, -1.35, .05, 'honey'), (8.6, .85, .04, 'honey'), (8.9, .52, -.06, 'plank'))): n_ = hn(z, y) * V(sd, 1, 1); patch(k, hp(z, y + sheer(z), sd, .035), n_, V(0, a, 1), k.r(.8, 1.25), .30, m, .05)
        # sweeping drift rail up to the quarterdeck, ending in a scroll
        t = np.linspace(0, 1, 14); rise = [(hp(-8.2 - .95 * u, 1, sd, 0) + V(sd * -.09, -.0575 + (QD + .28 - .94) * smooth(u) ** 1.2, 0)) for u in t]
        k.sweep(rise, rect(.115, .28, .035, 3), 'trim', up=(sd, 0, 0), end='end'); k.plank((sd * 4.10, .9, -8.12), (sd * 4.10, 1.17, -8.12), .24, .24, 'trimworn', up=(sd, 0, 0), seg=1, bev=.06, bs=3)
        for i in range(5): zz = -8.45 - i * .13; yt = .95 + (QD + .28 - .94) * smooth((-8.2 - zz) / .95) ** 1.2; k.plank((sd * 4.12, .9, zz), (sd * 4.12, yt, zz), .125, .16, 'teal', up=(sd, 0, 0), seg=1)
        # quarterdeck and foredeck open rails
        for z0, z1, y0, n in ((-17.3, -9.15, QD + .22, 17), (7.1, 13.55, FD + .16, 15)):
            top = y0 + (.66 if y0 > 2.9 else .56); cap(z0, z1, lambda s: y0 + .06, .26, .08, 14, -.10, 'beam'); cap(z0 - .08, z1 + .05, lambda s: top + .115, .30, .115, 16, -.10)
            for i in range(n):
                z = z0 + (z1 - z0) * (i + .5) / n; p = hp(z, y0, sd) + V(sd * -.10, .05, 0)
                if i % 5 == 0: k.plank(p, p + Y * (top - y0 - .04), .17, .17, 'beam', up=(sd, 0, 0), seg=1, bev=.03, bs=2)
                elif (i, sd) in ((7, -1), (12, 1)): k.lathe([(.028, 0), (.034, .1), (.030, .5), (.034, top - y0 - .03)], p, 'honey', n=10); [k.torus(p + Y * q, .038, .011, 'rope', n=10, m=6) for q in (.05, .072, .094, .5, .522)]   # a broom handle will do
                else: k.baluster(p, top - y0 - .04, r=.062)
        # gun ports on the hull, closed lids
        for z in (-12.2, -8.4, -5.6, -1.7, 2.6, 5.6):
            y = -1.15 + sheer(z); p = hp(z, y, sd, .03); n = hn(z, y) * V(sd, 1, 1); u = unit(Y - n * n[1]); s = np.cross(u, n)
            for a, b, w in ((-1, -1, 0), (1, 1, 0)): k.plank(p + s * a * .37 - u * .42, p + s * a * .37 + u * .42, .10, .12, 'beam', up=n, seg=1, bev=.025, bs=2)
            for a in (-1, 1): k.plank(p + u * a * .37 - s * .42, p + u * a * .37 + s * .42, .10, .13, 'beam', up=n, seg=1, bev=.025, bs=2)
            for i in (-1, 0, 1): k.plank(p + s * i * .21 - u * .32 + n * .02, p + s * i * .21 + u * .32 + n * .02, .205, .08, 'red', up=n, seg=1, bev=.02, bs=2)
            for a in (-1, 1): k.plank(p + s * a * .16 - u * .22 + n * .07, p + s * a * .16 + u * .36 + n * .07, .07, .022, 'iron', up=n, seg=1, bev=.006, end='iron'); [k.nail(p + s * a * .16 + u * q + n * .08, n, .02) for q in (-.16, .02, .2)]
            k.torus(p - u * .2 + n * .09, .06, .014, 'iron', n, 12, 6)
        # flank windows of the great cabin
        for z in (-15., -11.6): p = hp(z, 1.55, sd, .0); k.window(p, .95, 1.05, V(sd, 0, 0), 3, 3, fw=.14, d=.24, glass=None); k.plank(p + V(sd * .06, .72, -.72), p + V(sd * .06, .69, .72), .15, .20, 'beam', up=Y, seg=2, bev=.04, bs=2)
        # channel + chain plates for the shrouds
        k.box((sd * 4.36, .02, -3.9), (.34, .09, 1.9), 'beam', bev=.025, bs=2)
        for z in (-4.5, -3.9, -3.3): k.plank((sd * 4.46, .05, z), (sd * 4.36, -.95, z), .05, .02, 'iron', up=(sd, 0, 0), seg=1, bev=.005, end='iron'); k.ball((sd * 4.45, .16, z), .085, 'beam', 10, 6, axis=(1, 0, 0), flat=.6); k.rope([(sd * 4.45, .2, z), (sd * 4.3, .7, z), (sd * 4.12, 1.02, z)], .016)
        # cathead and anchor
        a = V(sd * 2.2, FD + .32, 11.6); b = V(sd * 3.75, FD + .62, 12.3); k.plank(a, b, .24, .26, 'beam', seg=2, bev=.04, bs=2); k.box(b, (.10, .30, .30), 'trim', bev=.03, bs=2, rot=-sd * .42)
        c = V(sd * 3.66, FD - .1, 12.35); k.rope([b - Y * .1, c + Y * .15], .03, 'ropebig'); k.torus(c + Y * .02, .13, .032, 'iron', (1, 0, .4), 14, 8); k.lathe([(.055, 0), (.07, .5), (.06, 1.5), (.075, 1.62)], c - Y * 1.72, 'iron', n=10); k.plank(c + V(-.52, -.26, -.2), c + V(.52, -.26, .2), .13, .13, 'beam', seg=2, bev=.03, bs=2)
        d = unit(V(-.36, 0, 1)); arc_ = [c - Y * 1.72 + d * (.62 * math.sin(x)) + Y * (.62 - .62 * math.cos(x)) for x in np.linspace(-1.15, 1.15, 11)]; k.sweep(arc_, rect(.10, .13, .03), 'iron', up=np.cross(d, Y), end='iron', scale=[.5, .8, .95, 1, 1.1, 1.2, 1.1, 1, .95, .8, .5])
        for x in (-1, 1): e = c - Y * 1.72 + d * (.60 * x) + Y * .40; k.poly([e + Y * .2, e + V(.13, -.06, .05), e - Y * .16 - d * x * .05, e - V(.13, .06, .05)], d * x + Y * .5, .035, 'iron')
    # ---- stern: rows of planks across, raked with the profile
    ys = list(np.linspace(-4.7, -.25, 13)) + [.12, .49, .87, 1.24, 1.60, 1.96, 2.33, 2.68, 3.0, QD + .5]
    for y0, y1 in zip(ys[:-1], ys[1:]):
        y = (y0 + y1) / 2; z = zsn(y); w = hw(z + .05, y) + .03; x = np.linspace(-w, w, 9 if w > 1 else 3); up = unit(V(0, (zsn(y + .1) - zsn(y - .1)) / .2, -1)); mat = 'weed' if y < -3.3 else 'tar' if y < -2.3 else 'plank' if y < 0 else 'teal'; L = math.hypot(y1 - y0, zsn(y1) - zsn(y0))
        f = lambda q: (q, y, z - .16 * (1 - (q / w) ** 2) - .02)
        for a, b in (k.spans(-w, w, [(c - .98, c + .98) for c in STERNX]) if .87 <= y0 and y1 <= 2.34 else [(-w, w)]): k.sweep([V(*f(q)) + Z * k.r(-.006, .006) for q in np.linspace(a, b, max(2, int((b - a) * 1.1)))], rect(L * .975, .09, .02), mat, up=up, end='end')
    zz = -17.55
    for y, h, m in ((.50, .17, 'trim'), (2.62, .17, 'trim'), (-.1, .24, 'trim'), (2.95, .10, 'beam')): w = 4.12; k.sweep([(q, y + .10 * (1 - (q / w) ** 2) * (1 if y > 2 else -.6 if y < 0 else 0), zz - .10 * (1 - (q / w) ** 2)) for q in np.linspace(-w, w, 13)], rect(h, .17, .04, 2), m, up=(0, 0, -1), end='end')
    for x in (-2.35, 0, 2.35):
        p = V(x, 1.56, zz - .12 + .02 * abs(x)); k.window(p, 1.90, 1.42, V(0, 0, -1), 5, 4, fw=.13, d=.20, glass=None, bar=.042); k.plank(p + V(-1.10, .93, -.05), p + V(1.10, .89, -.05), .16, .22, 'beam', up=Y, seg=3, bev=.04, bs=2, warp=.012)
    for x in STERNX:
        for s_ in (-1, 1): k.box((x + s_ * 1.0, 1.60, -17.26), (.05, 1.50, .62), 'honey', bev=.012, axis=1); k.box((x, 1.60 + s_ * .755, -17.26), (2.04, .05, .62), 'honey', bev=.012, axis=0)
    p = V(2.35, 1.56, zz - .20)   # Oda boarded this one up from the outside and has not found glass since
    for y, a, m in ((-.42, .05, 'honey'), (-.02, -.04, 'plank'), (.40, .09, 'honey')): k.plank(p + V(-1.06, y - a, 0), p + V(1.08, y + a, 0), .25, .045, m, up=(0, 0, -1), seg=3, bev=.016, bs=2, warp=.015); [peg(k, p + V(q * 1.0, y + a * q + e, -.02), (0, 0, -1)) for q in (-1, 1) for e in (-.06, .07)]
    for x in (-3.72, -1.19, 1.19, 3.72): k.plank((x, .56, zz - .12 + .015 * abs(x)), (x + k.r(-.02, .02), 2.56, zz - .12 + .015 * abs(x)), .20, .17, 'beam', up=(0, 0, -1), seg=3, bev=.045, bs=2, warp=.012)
    # crowned taffrail
    top = lambda x: QD + .62 + .78 * math.cos(x / 4.2 * math.pi / 2) ** 1.3
    n = 20
    for i in range(n):
        a, b = -4.15 + 8.3 * i / n, -4.15 + 8.3 * (i + 1) / n; x = (a + b) / 2; k.plank((x, QD + .2, zz + .02), (x, top(x), zz + .02), (b - a) * .97, .12, 'teal', up=(0, 0, -1), seg=2, bev=.02)
    k.sweep([(x, top(x) + .02, zz + .02) for x in np.linspace(-4.2, 4.2, 21)], rect(.30, .13, .04, 3), 'trim', up=(0, 1, 0))
    nameboard(k, V(-2.42, QD + .30, zz - .12))
    for sd in (-1, 1):
        k.lathe([(.06, 0), (.05, .55)], (sd * 2.9, top(2.9), zz + .02), 'iron', n=8); lantern(k, (sd * 2.9, top(2.9) + 1.17, zz + .02), 1.6, body='iron')
    k.lathe([(.08, 0), (.06, .5)], (0, top(0), zz + .02), 'iron', n=8); lantern(k, (0, top(0) + 1.5, zz + .02), 2.3, body='brass')
    # sternpost, rudder, keel, stem
    sp = [(0, y, zsn(y) - .22) for y in np.linspace(-4.95, -.6, 9)]; k.sweep(sp, rect(.34, .34, .05, 2), 'tar', up=(1, 0, 0))
    for i in range(3): k.sweep([(0, y, zsn(y) - .52 - .33 * i - .12 * (i > 0) * max(0, (-1.5 - y) / 3)) for y in np.linspace(-4.75 + i * .12, .1 - i * .75, 8)], rect(.325, .22 - .03 * i, .035, 2), 'tar' if i else 'plank', up=(1, 0, 0))
    for y in (-4.1, -2.9, -1.6): k.box((0, y, zsn(y) - .72), (.30, .11, .95), 'iron', bev=.02, end='iron', axis=2)
    k.plank((0, -4.95, -14.3), (0, -4.95, 9.3), .36, .42, 'tar', seg=8, bev=.05, bs=2); st = [(0, y, zst(y) + .06) for y in np.linspace(-4.95, 3.3, 16)]; k.sweep(st, rect(.40, .36, .06, 2), 'beam', up=(1, 0, 0))
    for y in (-3.9, -1.9, -.6, 1.1): k.box((0, y, zst(y) + .02), (.46, .13, .52), 'iron', bev=.02, axis=2, end='iron')
    widow(k)
    # bowsprit
    a, b = V(0, 2.55, 11.7), V(0, 5.3, 19.2); d = unit(b - a); L = np.linalg.norm(b - a); k.lathe([(.19, 0), (.24, .1), (.24, 1), (.23, 3.), (.18, 5.5), (.13, L - .3), (.14, L - .1), (.08, L)], a, 'honey', d, 16, end='end')
    for t in (2.2, 4.4, 6.6): k.hoop(a + d * t, .245 - .016 * t, .10, .03, 'iron', d, 16)
    for i in range(6): k.torus(a + d * (3.0 + i * .062), .255, .034, 'ropebig', d + V(0, .1, 0), 14, 6)
    k.rope(k.hang(a + d * (L - .5), V(0, -1.3, zst(-1.3) + .2), .5, 12), .035, 'ropebig'); k.rope(k.hang(a + d * (L - 1.9), V(0, .6, zst(.6) + .2), .3, 10), .028, 'ropebig')
    for sd in (-1, 1): k.rope(k.hang(a + d * (L - .7), hp(12.6, 2.4, sd, .02), .45, 10), .024)
    # quarterdeck front balustrade (gap for the stairs)
    y0 = QD; k.box((-.75, y0 + .05, -9.02), (6.5, .10, .24), 'beam', bev=.02, bs=2, seg=6); k.box((-.72, y0 + .94, -9.02), (6.62, .12, .30), 'trim', bev=.04, bs=3, seg=6)
    for i in range(18): x = -3.8 + 6.24 * i / 17; (k.baluster((x, y0 + .09, -9.02), .80, r=.066) if i not in (0, 6, 12, 17) else k.plank((x, y0 + .06, -9.02), (x, y0 + .92, -9.02), .18, .18, 'beam', up=(0, 0, 1), seg=1, bev=.03, bs=2))
    for x in (2.45, 3.95): k.plank((x, y0 - .02, -9.02), (x, y0 + 1.05, -9.02), .20, .20, 'beam', up=(0, 0, 1), seg=1, bev=.035, bs=2); k.lathe([(.12, 0), (.13, .02), (.06, .05), (.095, .10), (.10, .14), (.07, .19), (0, .21)], (x, y0 + 1.03, -9.02), 'trim', n=12)
    y0 = FD; k.box((0, y0 + .78, 7.05), (7.75, .12, .28), 'trim', bev=.04, bs=3, seg=6)
    for i in range(20): x = -3.72 + 7.44 * i / 19; (k.baluster((x, y0, 7.05), .74, r=.062) if i % 5 not in (0, 4) or i in (5, 14) else k.plank((x, y0 - .02, 7.05), (x, y0 + .74, 7.05), .17, .17, 'beam', up=(0, 0, 1), seg=1, bev=.03, bs=2))

DECK = {'paintblue': (1, 70), 'paintred': (1, 40), 'paintyellow': (1, 40), 'white': (1, 40), 'deck': (7, 180), 'honeyd': (1, 120), 'trimworn': (1, 60), 'plank': (2, 130), 'beam': (2, 110), 'trim': (1, 100), 'iron': (1, 64), 'brass': (1, 50), 'end': (1, 60), 'rope': (1, 44), 'glass': (1, 60)}
HATCHES = [(-1.1, 1.1, 0., 3.6), (-2.9, -1.3, -7.6, -4.6)]
def deck(k):
    edge = lambda z, y=0.: hw(z, max(y, 0)) - .13
    fo = lambda x, y=0.: 5 + (zst(y) - 5) * math.sqrt(max(0, 1 - min(1, (abs(x) + .16) / 4.2) ** (1 / .65)))
    k.floor(-3.80, 3.80, -9.02, 7.02, 0, 'deck', .29, .06, [(a - .15, b + .15, c - .15, d_ + .15) for a, b, c, d_ in HATCHES], bs=2, seg=4)
    for sd in (-1, 1):  # waterways
        zs = np.linspace(-9.02, 7.02, 14); k.sweep([(sd * (edge(z) - .07), -.032, z) for z in zs], rect(.27, .06, .02, 2), 'beam', scale=np.array([[1 if z < 5.5 else 1.0, 1] for z in zs]))
    for x, z, L, w, a in ((-2.35, 4.55, .62, .34, 0), (-1.95, -1.15, .95, .24, 0), (2.55, 2.1, .50, .40, 1), (.75, -6.6, .70, .30, 0), (2.05, -7.9, .55, .26, 1)): patch(k, (x, .001, z), Y, (a, 0, 1 - a + .04), L, w, 'plank' if x > 0 else 'honeyd', .022)
    # flush hatch frame with a real edge you can read, and its depth
    for x0, x1, z0, z1 in HATCHES:
        cx, cz, w, l = (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0
        for sd in (-1, 1): k.box((cx + sd * (w / 2 + .075), -.10, cz), (.15, .205, l + .3), 'beam', bev=.02, bs=2, seg=4); k.box((cx + sd * (w / 2 + .02), -.26, cz), (.14, .26, l + .1), 'plank', seg=3); k.box((cx, -.10, cz + sd * (l / 2 + .075)), (w, .205, .15), 'beam', bev=.02, bs=2, seg=3)
        for sx in (-1, 1):
            for sz in (-1, 1): p = V(cx + sx * (w / 2 + .075), .001, cz + sz * (l / 2 + .075)); k.box(p, (.19, .012, .19), 'brass', bev=.004, end='brass'); [k.nail(p + V(a, .005, b), Y, .012, 'brass') for a in (-.06, .06) for b in (-.06, .06)]
    # underside seen from the hold
    k.floor(-3.95, 3.95, -8.75, 6.75, -.062, 'plank', .42, .035, [(a - .1, b + .1, c - .1, d_ + .1) for a, b, c, d_ in HATCHES], nails=False, seg=1, gap=.004, bev=.006)
    for z in list(np.arange(-8.2, -3.7, 1.1)) + list(np.arange(-2.9, 6.6, 1.2)):
        for a, b in k.spans(-3.9, 3.9, [(x0 - .1, x1 + .1) for x0, x1, z0, z1 in HATCHES if z0 - .1 < z < z1 + .1]): k.plank((a, -.21, z), (b, -.21, z), .22, .22, 'beam', seg=4, bev=.035, bs=2, warp=.012, sag=0)
    # mast partners: collar the mast stands in
    k.lathe([(.60, -.05), (.60, .012), (.56, .02), (.40, .02)], (0, 0, -3), 'beam', n=8)
    for i in range(8): a = TAU * (i + .5) / 8; k.nail((.53 * math.cos(a), .018, -3 + .53 * math.sin(a)), Y, .022)
    # quarterdeck
    q = lambda z: hw(z, QD) - .12
    k.floor(-3.9, 3.9, -17.4, -9.0, QD, 'deck', .29, .06, bs=2, seg=4)
    for sd in (-1, 1): k.sweep([(sd * (q(z) - .06), QD - .03, z) for z in np.linspace(-17.4, -9, 8)], rect(.25, .062, .02, 2), 'beam')
    k.box((0, QD - .20, -8.98), (8.1, .32, .22), 'trim', bev=.05, bs=3, seg=8); k.box((0, QD - .40, -8.94), (7.9, .10, .16), 'beam', bev=.03, bs=2, seg=8)
    for x in (-3.4, -2.55, -1.35, 1.35, 2.3): k.plank((x, QD - .46, -8.98), (x, QD - .46, -8.62), .13, .14, 'beam', seg=1, bev=.035, bs=2)   # beam ends
    # skylight on the quarterdeck
    c = V(0, QD, -14.7)
    for sd in (-1, 1): k.box(c + V(sd * .7, .17, 0), (.10, .34, 1.3), 'beam', bev=.025, bs=2); k.box(c + V(0, .17, sd * .65), (1.4, .34, .10), 'beam', bev=.025, bs=2)
    for sd in (-1, 1):
        n = unit(V(sd * .5, 1, 0)); s = unit(V(1, -sd * .5, 0)); m = c + V(sd * .36, .50, 0); k.plank(m - s * .4, m + s * .4, 1.32, .03, 'glass', up=n, seg=1, end='glass', tint=.8, bev=.005)
        for zz in (-.66, -.33, 0, .33, .66): k.plank(m - s * .42 + Z * zz + n * .02, m + s * .42 + Z * zz + n * .02, .06, .06, 'trim', up=n, seg=1, bev=.015)
        k.plank(m + s * .40 * sd - Z * .7 + n * .02, m + s * .40 * sd + Z * .7 + n * .02, .08, .07, 'trim', up=n, seg=1, bev=.02)
    k.box(c + V(0, .70, 0), (.12, .09, 1.45), 'beam', bev=.03, bs=2)
    for sd in (-1, 1): k.poly([c + V(-.64, .33, sd * .62), c + V(.64, .33, sd * .62), c + V(0, .66, sd * .62)], (0, 0, sd), .05, 'beam')
    # foredeck
    k.floor(-3.95, 3.95, 7.0, 14, FD, 'deck', .29, .06, clip=lambda x: (7.0, fo(x, FD) - .02), bs=2, seg=4)
    for sd in (-1, 1): k.sweep([(sd * max(0.02, hw(z, FD) - .16), FD - .03, z) for z in np.linspace(7, 13.75, 16)], rect(.25, .062, .02, 2), 'beam')
    k.box((0, FD - .16, 6.98), (7.95, .32, .20), 'trim', bev=.05, bs=3, seg=8)
    # capstan
    c = V(0, FD, 9.8); k.lathe([(.52, -.02), (.50, .05), (.30, .08), (.26, .14), (.20, .35), (.24, .62), (.38, .68), (.40, .74), (.40, .90), (.34, .97), (0, 1.0)], c, 'plank', n=18)
    for i in range(6): a = TAU * i / 6; d = V(math.cos(a), 0, math.sin(a)); k.plank(c + d * .24 + Y * .12, c + d * .27 + Y * .62, .07, .10, 'beam', up=d, seg=2, bev=.02); k.box(c + d * .40 + Y * .82, (.05, .08, .08), 'iron', bev=.01, rot=-a, end='iron')
    k.hoop(c + Y * .90, .405, .05, .015, 'brass', n=18); k.rope([c + V(math.cos(a) * .27, .2 + a * .012, math.sin(a) * .27) for a in np.linspace(0, 18, 60)], .035)
    # galley chimney
    c = V(-2.45, FD, 9.25); k.lathe([(.26, -.02), (.26, .06), (.20, .08)], c, 'iron', n=14); k.lathe([(.14, 0), (.14, .75), (.16, .76), (.16, .82), (.13, .83), (.13, .95)], c, 'iron', n=12); k.lathe([(.28, 0), (.27, .03), (0, .20)], c + Y * 1.02, 'iron', n=12); [k.plank(c + V(math.cos(a) * .12, .93, math.sin(a) * .12), c + V(math.cos(a) * .15, 1.05, math.sin(a) * .15), .025, .015, 'iron', up=(math.cos(a), 0, math.sin(a)), seg=1, bev=.002, end='iron') for a in (0, 2.1, 4.2)]
    # pin rails with coiled lines against the bulwark
    for sd, z in ((-1, 3.3), (-1, -1.75), (1, 5.75)):
        x = sd * 3.80; k.box((x + sd * .03, .74, z), (.13, .08, 1.5), 'trim', bev=.025, bs=2, seg=2)
        for i in range(5):
            zz = z - .6 + i * .3; k.lathe([(.018, 0), (.02, .2), (.028, .22), (.028, .25), (.017, .27), (.024, .34), (.02, .40), (0, .42)], (x, .54, zz), 'plank', n=8)
            if i % 2 == 0: k.rope([(x - sd * (.05 + .02 * math.sin(a * 3)), .58 - .16 + .16 * math.cos(a), zz + (.05 + .012 * (a // TAU)) * math.sin(a)) for a in np.linspace(0, TAU * 3, 30)], .016, n=6)
    # hatch grating leaning on the starboard side
    o = V(3.52, .02, -2.15); u = unit(V(.20, 1, 0)); n = unit(V(-1, .20, 0))
    for i in range(6): k.plank(o + u * (.08 + i * .15), o + u * (.08 + i * .15) + Z * 1.1, .055, .05, 'plank', up=n, seg=1, bev=.012)
    for i in range(8): k.plank(o + Z * (.05 + i * .143) + n * .02, o + u * .92 + Z * (.05 + i * .143) + n * .02, .055, .04, 'plank', up=n, seg=1, bev=.012)
    for a in (0, 1.1): k.plank(o + Z * a, o + u * .94 + Z * a, .09, .08, 'beam', up=n, seg=1, bev=.02, bs=2)
    for a in (0, .92): k.plank(o + u * a - Z * .04, o + u * a + Z * 1.14, .09, .08, 'beam', up=n, seg=1, bev=.02, bs=2)
    # ---- foredeck: ground tackle and the ship's bell over the galley door
    for sd in (-1, 1):   # chain cable from each hawse, round the capstan's feet
        P = [V(sd * 2.15, FD + .045, 11.9), V(sd * 1.75, FD + .045, 11.3), V(sd * 1.05, FD + .045, 10.75), V(sd * .62, FD + .045, 10.25)]; Q = []; seg = [np.linalg.norm(b - a) for a, b in zip(P[:-1], P[1:])]
        for a, b, l in zip(P[:-1], P[1:], seg): Q += [(a + (b - a) * i / int(l / .115), unit(b - a)) for i in range(int(l / .115))]
        for i, (p, u) in enumerate(Q): n = Y if i % 2 else unit(np.cross(u, Y)); s = np.cross(u, n); k.sweep([p + u * math.cos(a) * .085 + s * math.sin(a) * .048 + Y * (.0 if i % 2 else .012) for a in np.linspace(0, TAU, 10, endpoint=False)], ring(.018, 6), 'iron', up=n, closed=True)
        k.lathe([(.15, 0), (.16, .02), (.10, .05), (.09, .03), (0, .03)], (sd * 2.2, FD, 12.0), 'iron', n=14)
    c = V(1.15, FD, 7.34)
    for s in (-1, 1): k.plank(c + X * s * .30, c + X * s * .27 + Y * 1.22, .13, .13, 'beam', up=Z, seg=2, bev=.03, bs=2, warp=.01)
    k.plank(c + V(-.42, 1.26, 0), c + V(.42, 1.28, 0), .15, .17, 'trim', up=Z, seg=2, bev=.04, bs=2); k.lathe([(.015, .30), (.05, .295), (.085, .27), (.10, .21), (.115, .12), (.15, .03), (.165, 0), (.145, .0), (.12, .06), (0, .2)], c + Y * .86, 'brass', n=18); k.torus(c + Y * 1.17, .03, .010, 'iron', Z, 10, 5); k.ball(c + V(.01, .875, 0), .035, 'iron', 8, 6); k.rope([c + V(.01, .85, 0), c + V(.03, .70, .01), c + V(.01, .52, 0)], .013); k.ball(c + V(.01, .52, 0), .024, 'rope', 8, 6)
    # ---- where the ship's boat used to live: two knees, a cut gripe, and her shape in unfaded paint on the bulwark
    for z in (-4.4, -2.85): k.sweep([(3.80, .78, z), (3.72, .45, z), (3.60, .20, z), (3.44, .10, z), (3.40, .05, z)], rect(.13, .15, .03, 2), 'beam', up=Z, end='end'); k.sweep([(3.715, .74, z), (3.64, .46, z), (3.53, .24, z), (3.40, .17, z)], rect(.11, .03, .008), 'rope', up=Z, end='rope')
    k.poly([(3.775, y, z) for z, y in ((-5.05, .74), (-4.9, .42), (-4.4, .24), (-3.6, .18), (-2.9, .24), (-2.45, .46), (-2.35, .76), (-3.6, .69))], (-1, 0, 0), .012, 'paintblue', grain=Z)
    k.rope([(3.80, .86, -3.25), (3.70, .62, -3.24), (3.72, .34, -3.20), (3.60, .05, -3.12), (3.42, .025, -3.0)], .018); [k.rope([(3.42, .025, -3.0), (3.42 - .09 * math.cos(a), .018, -3.0 + .09 * math.sin(a) + .05)], .007, n=5) for a in (-.6, .1, .8)]; k.torus((3.81, .88, -4.05), .045, .013, 'iron', X, 12, 6)
    # deck pump abaft the mast
    c = V(0, 0, -3.72); k.box(c + Y * .04, (.42, .08, .42), 'beam', bev=.025, bs=2); k.lathe([(.15, 0), (.135, .06), (.125, .75), (.155, .78), (.155, .86), (.12, .88), (.09, .84), (0, .82)], c + Y * .06, 'plank', n=14); [k.hoop(c + Y * y, .135, .05, .012, 'iron', n=14) for y in (.22, .55)]; k.lathe([(.05, 0), (.05, .16), (.062, .17)], c + V(.10, .66, 0), 'iron', unit(V(1, -.2, 0)), 10); k.plank(c + V(-.10, .86, 0), c + V(-.12, 1.12, 0), .06, .06, 'iron', up=Z, seg=1, bev=.012, end='iron'); k.plank(c + V(.10, 1.03, 0), c + V(-.62, 1.16, 0), .055, .05, 'trimworn', up=Z, seg=3, bev=.016, bs=2); k.lathe([(.013, 0), (.013, .3)], c + Y * .80, 'iron', n=8)
    # flag locker on the quarterdeck: pigeonholes, most of them put back wrong
    c = V(-3.22, QD, -16.72); cols = ('paintred', 'paintyellow', 'paintblue', 'white', 'paintred', 'paintblue', 'white', 'paintyellow')
    for y in (.03, .36, .69): k.box(c + Y * y, (1.02, .05, .40), 'plank', bev=.015, bs=2)
    for x in (-.5, -.17, .17, .5): k.box(c + V(x, .36, 0), (.05, .70, .38), 'plank', bev=.012, axis=1)
    k.box(c + V(0, .74, 0), (1.12, .07, .48), 'trim', bev=.025, bs=2); k.box(c + V(0, .36, -.18), (1.0, .68, .03), 'plank', bev=.008)
    n = 0
    for y in (.10, .43):
        for x in (-.335, 0, .335):
            if n != 4: k.lathe([(.05, 0), (.085, .02), (.09, .16), (.08, .30), (.04, .33)], c + V(x + k.r(-.02, .02), y + .055, -.12), cols[n], unit(V(k.r(-.1, .1), k.r(0, .1), 1)), 10, squash=.8)
            n += 1
    k.surf(lambda u, v: c + V(.33 + (v - .5) * .26 + .02 * math.sin(u * 5), .47 - .40 * u - .02 * math.sin(v * 9), .20 + .035 * math.sin(v * 8 + u * 3)), 8, 8, 'paintyellow', .010, ulen=.4, vlen=.26)

def door_frame(k, z, h, d=1, w=1.5):
    for s in (-1, 1): k.plank((s * (w / 2 + .09), 0, z), (s * (w / 2 + .09), h + .06, z), .18, .20, 'trim', up=(0, 0, 1), seg=3, bev=.035, bs=2, warp=.008)
    k.plank((-w / 2 - .26, h + .12, z), (w / 2 + .26, h + .12, z), .20, .24, 'trim', up=(0, 0, 1), seg=3, bev=.045, bs=2, warp=.008)
CABIN = {'paintyellow': (1, 20), 'honey': (4, 150), 'deck': (2, 130), 'plank': (2, 110), 'teal': (1, 130), 'trim': (1, 96), 'beam': (1, 96), 'clothred': (1, 90), 'linen': (1, 70), 'stripe': (1, 90), 'rug': (1, 200), 'leather': (1, 50), 'leatherdark': (1, 50), 'paper': (1, 70), 'canvas': (1, 60), 'bookr': (1, 30), 'bookg': (1, 30), 'bookb': (1, 30), 'iron': (1, 44), 'brass': (1, 50), 'end': (1, 44), 'glass': (1, 90), 'bottle': (1, 30), 'bottleb': (1, 30), 'china': (1, 30), 'wax': (1, 20), 'bone': (1, 30), 'paintred': (1, 30), 'paintblue': (1, 30), 'rope': (1, 40), 'clothteal': (1, 60), 'navy': (1, 50), 'ink': (1, 16)}
def cabin(k):
    W = 3.82; A, F = -12.98, -5.1
    k.floor(-3.95, 3.95, A - .1, F, 0, 'deck', .32, .06, bs=2, seg=3)
    k.box((0, -.085, (A + F) / 2), (7.8, .02, F - A), 'beam', bev=.002, warp=0)   # nothing shows through the seams
    # front wall, warm boards, seen from the deck and from inside
    k.wall((-3.98, 0, F), X, Y, 7.96, 2.42, 'honey', .27, .10, holes=[(3.98 - .75, 3.98 + .75, 0, 2.2), (3.98 - 2.65, 3.98 - 1.35, .75, 1.95), (3.98 + 1.35, 3.98 + 2.65, .75, 1.95)], bs=2, seg=4)
    door_frame(k, F, 2.2)
    for x in (-2.0, 2.0): k.window((x, 1.35, F), 1.30, 1.20, Z, 4, 4, fw=.12, d=.22); k.box((x, 2.13, F), (1.75, .10, .26), 'trim', bev=.03, bs=2)
    for x in (-3.9, -1.08, 1.08, 3.9): k.plank((x, 0, F + .05), (x, 2.42, F + .05), .16, .14, 'beam', up=Z, seg=3, bev=.035, bs=2) if abs(x) > 2 else None
    k.box((-2.42, .10, F + .06), (3.0, .20, .10), 'beam', bev=.025, bs=2, seg=3); k.box((2.42, .10, F + .06), (3.0, .20, .10), 'beam', bev=.025, bs=2, seg=3)
    for s in (-1, 1): k.plank((s * 1.12, 2.02, F + .05), (s * 1.12, 2.02, F + .30), .04, .05, 'iron', seg=1, bev=.01, end='iron'); k.torus((s * 1.12, 1.98, F + .28), .025, .008, 'iron', (1, 0, 0), 10, 5)
    # side walls: panelled wainscot, teal boards above, gold rails
    for sd in (-1, 1):
        k.wall((sd * W, .86, A), Z, Y, F - A, 1.86, 'teal', .33, .05, nails=0, seg=2, holes=[(z - .5 - A, z + .5 - A, .16, 1.24) for z in (-11., -7.6)]); k.wall((sd * W, .0, A), Z, Y, F - A, .84, 'honey', .30, .05, nails=0, seg=1)
        k.box((sd * (W - .05), .86, (A + F) / 2), (.13, .10, F - A), 'trim', bev=.03, bs=2, seg=5); k.box((sd * (W - .04), .09, (A + F) / 2), (.10, .18, F - A), 'beam', bev=.025, bs=2, seg=5)
        for z in np.arange(-12.4, -5.2, 1.3): k.plank((sd * (W - .05), 0, z), (sd * (W - .05), 2.6, z), .16, .12, 'beam', up=(sd, 0, 0), seg=2, bev=.03, bs=2); k.plank((sd * (W - .06), 2.2, z), (sd * (W - .55), 2.60, z), .12, .13, 'beam', up=Z, seg=1, bev=.03, bs=2)
        for z0, z1, y0, y1 in ((A, -11.5, 0, 2.7), (-10.5, -8.1, 0, 2.7), (-7.1, F, 0, 2.7), (-11.5, -10.5, 0, 1.02), (-11.5, -10.5, 2.1, 2.7), (-8.1, -7.1, 0, 1.02), (-8.1, -7.1, 2.1, 2.7)): k.box((sd * (W + .034), (y0 + y1) / 2, (z0 + z1) / 2), (.008, y1 - y0, z1 - z0), 'beam', bev=.001, warp=0)   # no daylight through the seams
        for z in (-11.0, -7.6): k.window((sd * (W - .03), 1.55, z), .97, 1.02, V(-sd, 0, 0), 1, 1, fw=.11, d=.16, glass=None)
    k.wall((-W, .86, A), X, Y, 2 * W, 1.86, 'teal', .33, .05, nails=0, holes=[(x - .96 + W, x + .96 + W, .02, 1.48) for x in STERNX]); k.wall((-W, 0, A), X, Y, 2 * W, .84, 'honey', .30, .05, nails=0, seg=1); k.box((0, .72, A + .16), (7.4, .10, .36), 'trim', bev=.035, bs=2, seg=5); k.box((0, .36, A + .12), (7.3, .68, .24), 'honey', bev=.02, seg=3, axis=0)
    for x in (-2.35, 0, 2.35): k.window((x, 1.60, A + .04), 1.92, 1.46, Z, 1, 1, fw=.12, d=.16, glass=None); k.box((x, .80, A + .18), (1.95, .10, .34), 'clothred', bev=.04, bs=3, seg=3, end='clothred')
    for x in (-3.45, -1.17, 1.17, 3.45):   # curtains, tied
        k.surf(lambda u, v, x=x: V(x + (v - .5) * (.36 - .20 * math.exp(-((u - .62) / .13) ** 2)) * 1.0, 2.45 - 1.5 * u, A + .17 + .028 * math.sin(v * 20)), 10, 16, 'clothred', .012, ulen=1.5, vlen=.5); k.torus((x, 1.52, A + .17), .085, .018, 'rope', Y, 12, 6, squash=.6)
    k.plank((-3.6, 2.47, A + .17), (3.6, 2.47, A + .17), .04, .04, 'brass', seg=2, bev=.015, bs=2, end='brass')
    # ceiling
    k.floor(-3.95, 3.95, A, F - .05, QD - .075, 'honey', .36, .035, nails=False, seg=1, gap=.004, bev=.008)
    for z in np.arange(-12.4, -5.2, 1.3): k.plank((-3.85, QD - .19, z), (3.85, QD - .19, z), .20, .18, 'beam', seg=5, bev=.035, bs=2, warp=.01)
    # rug, flat enough to walk on
    k.surf(lambda u, v: V(-1.0 + 2.0 * v + .015 * math.sin(u * 9), .006 + .004 * math.sin(u * 14 + v * 3), -9.0 + 2.7 * u), 10, 6, 'rug', .012, ulen=2.7, vlen=2.0)
    for z in (-9.03, -6.27): [k.plank((x, .006, z), (x + k.r(-.01, .01), .006, z + (.08 if z > -7 else -.08)), .02, .01, 'linen', seg=1, bev=.003, end='linen') for x in np.linspace(-.97, .97, 26)]
    # captain's desk, faces the door
    c = V(0, 0, -10.75); k.box(c + V(0, .80, 0), (1.75, .07, .85), 'plank', bev=.025, bs=2, seg=2); k.box(c + V(0, .74, 0), (1.62, .07, .74), 'trim', bev=.02, bs=2)
    for s in (-1, 1):
        k.box(c + V(s * .58, .38, 0), (.42, .68, .66), 'honey', bev=.025, bs=2, axis=1)
        for i in range(3): k.box(c + V(s * .58, .19 + i * .21, -.34), (.35, .18, .03), 'plank', bev=.015, bs=2); k.ball(c + V(s * .58, .19 + i * .21, -.37), .02, 'brass', 8, 6)
        for a in (-1, 1): k.ball(c + V(s * .58 + a * .17, .03, .0 + .27), .04, 'beam', 8, 6); k.ball(c + V(s * .58 + a * .17, .03, -.27), .04, 'beam', 8, 6)
    k.box(c + V(0, .50, .33), (.76, .42, .03), 'plank', bev=.01, axis=0)
    k.lathe([(.022, 0), (.022, .62)], c + V(-.30, .87, .33), 'paper', X, 10); candle(k, c + V(.66, .835, .2), .13); k.lathe([(.035, 0), (.04, .02), (.03, .05), (.015, .06)], c + V(.55, .835, -.12), 'bottleb', n=10); k.sweep([c + V(.55, .87, -.12), c + V(.60, 1.03, -.16), c + V(.68, 1.16, -.2)], rect(.05, .004, .001), 'linen', up=(0, 0, 1), scale=[.1, 1, .3]); mug(k, c + V(-.62, .835, .25), 'brass', .05, .13)
    k.lathe([(.05, 0), (.055, .01), (.05, .012), (.05, .16), (.06, .17)], c + V(.05, .87, .30), 'brass', X, 10)
    for (x, w, L, a, m) in ((-.12, .62, 1.05, .10, 'paper'), (.34, .44, .80, -.16, 'linen')):   # two charts on their way to the floor, front edge of the desk
        def f(u, v, x=x, w=w, L=L, a=a): d_ = L * u; o = .30 * L; q_ = max(0, d_ - o); return c + V(x + (v - .5) * w + a * d_, .848 + .004 * (m == 'linen') - (q_ * .93 if q_ > .05 else q_ * q_ * 9) + .02 * u * math.sin(v * 5), .425 - o + min(d_, o) + .03 * min(1, q_ * 9) + .05 * math.sin(q_ * 5) + .03 * math.sin(v * 6) * u)
        k.surf(f, 14, 6, m, .004, ulen=L, vlen=w); [k.plank(V(*f(u, .15 + .1 * i)) + V(0, .006, .006), V(*f(u + .10, .25 + .1 * i)) + V(0, .006, .006), .008, .003, 'paintred' if i % 3 == 0 else 'ink', up=(0, .6, 1), seg=1, bev=.001, warp=0) for i, u in enumerate((.32, .43, .55, .66, .5, .38))]
    # his chair, high backed and vain
    c = V(.05, 0, -11.62); k.box(c + V(0, .46, 0), (.58, .09, .54), 'clothred', bev=.04, bs=3, end='clothred', axis=0); k.box(c + V(0, .39, 0), (.62, .07, .58), 'trim', bev=.02, bs=2)
    for x in (-1, 1): k.plank(c + V(x * .27, 0, .24), c + V(x * .27, .66, .24), .07, .07, 'trim', up=Z, seg=2, bev=.02, bs=2); k.plank(c + V(x * .27, 0, -.25), c + V(x * .29, 1.42, -.33), .08, .08, 'trim', up=Z, seg=3, bev=.02, bs=2); k.plank(c + V(x * .28, .68, -.26), c + V(x * .29, .68, .30), .09, .06, 'trim', seg=2, bev=.02, bs=2); k.ball(c + V(x * .29, 1.46, -.335), .055, 'brass', 10, 8)
    k.box(c + V(0, .98, -.295), (.48, .72, .07), 'clothred', bev=.03, bs=3, axis=1, end='clothred'); k.plank(c + V(-.34, 1.40, -.33), c + V(.34, 1.42, -.33), .16, .08, 'trim', up=Z, seg=2, bev=.03, bs=2); k.plank(c + V(.20, .0, .25), c + V(.36, .45, .27), .05, .045, 'end', up=Z, seg=1, bev=.012); [k.torus(c + V(.27, .30 + i * .02, .24), .05, .010, 'rope', n=10, m=5) for i in range(3)]
    # hat on the chair, coat over its back, both put down by someone in a hurry
    h_ = c + V(.29, 1.50, -.335); ax = unit(V(.22, 1, .10)); k.lathe([(.10, 0), (.20, .012), (.205, .02), (.10, .022), (.105, .10), (.085, .135), (0, .145)], h_, 'navy', ax, 22); q = k.P[-1]; b_ = to_bl(h_); a_ = np.arctan2(q[:, 1] - b_[1], q[:, 0] - b_[0]); r_ = np.hypot(q[:, 0] - b_[0], q[:, 1] - b_[1]); q[:, 2] += np.clip((r_ - .11) / .09, 0, 1) * (.055 + .055 * np.cos(3 * a_)); k.hoop(h_ + ax * .035, .108, .028, .005, 'brass', ax, 22)
    k.surf(lambda u, v: c + V(-.36 + .58 * v, 1.20 - .92 * max(0, abs(2 * u - 1) - .06) - .06 * v + .02 * math.sin(v * 9), -.30 + (.075 if u < .5 else -.075) * min(1, 6 * abs(u - .5)) + .025 * math.sin(v * 13 + u * 4) * abs(2 * u - 1)), 18, 12, 'clothteal', .022, ulen=1.6, vlen=.6)
    # model of a much better ship, on the window seat
    p = V(-1.17, .775, A + .20); [k.box(p + V(s_ * .17, .035, 0), (.03, .07, .12), 'plank', bev=.006) for s_ in (-1, 1)]
    k.surf(lambda u, v: p + V(-.34 + .68 * u + .03 * (u - .5) * abs(2 * v - 1), .07 + .115 * abs(2 * v - 1) ** 1.5 + .03 * (2 * u - 1) ** 2 * abs(2 * v - 1), .075 * math.sin((v - .5) * math.pi) * max(.02, 1 - abs(2 * u - 1) ** 2.6)), 14, 10, 'plank', .008, ulen=.7, vlen=.3); k.box(p + V(0, .165, 0), (.56, .012, .10), 'honey', bev=.003); k.box(p + V(-.24, .19, 0), (.14, .05, .10), 'teal', bev=.006)
    for x, L in ((-.17, .34), (.02, .42), (.19, .32)):
        k.lathe([(.007, 0), (.004, L)], p + V(x, .165, 0), 'honey', n=6)
        for y, w_ in ((.12, .15), (.24, .11)): k.surf(lambda u, v, x=x, y=y, w_=w_: p + V(x + .012 + .022 * math.sin(math.pi * u), .165 + y + .10 * u, (v - .5) * w_ * (1.1 - .25 * u)), 4, 4, 'linen', .003, ulen=.1, vlen=.15)
    k.rope([p + V(.30, .17, 0), p + V(.45, .23, 0), p + V(.19, .47, 0), p + V(.02, .57, 0), p + V(-.17, .49, 0), p + V(-.31, .20, 0)], .002, 'rope', 4)
    # bunk built into the port quarter
    x0, x1, z0, z1 = -3.76, -2.86, -11.60, -9.62; k.box(((x0 + x1) / 2, .22, (z0 + z1) / 2), (x1 - x0, .44, z1 - z0), 'honey', bev=.03, bs=2, seg=2); k.box((x1 + .01, .50, (z0 + z1) / 2), (.07, .22, z1 - z0 + .06), 'trim', bev=.03, bs=2, seg=2)
    for i in range(3): k.box((x1 + .02, .24, z0 + .4 + i * .65), (.03, .26, .56), 'plank', bev=.015, bs=2); k.torus((x1 + .05, .26, z0 + .4 + i * .65), .035, .008, 'brass', X, 10, 5)
    k.surf(lambda u, v: V(x0 + .06 + (x1 - x0 - .1) * v, .60 + .045 * math.sin(u * 11 + v * 2) * u * math.sin(v * 3.1) + .06 * math.sin(v * math.pi), z0 + .75 + (z1 - z0 - .8) * u), 14, 8, 'stripe', .05, ulen=1.4, vlen=.8); k.box(((x0 + x1) / 2, .54, (z0 + z1) / 2), (x1 - x0 - .06, .12, z1 - z0 - .06), 'linen', bev=.05, bs=3, end='linen'); k.lathe([(.05, 0), (.13, .04), (.15, .15), (.15, .5), (.13, .62), (.05, .66)], (x0 + .10, .68, z0 + .33), 'linen', X, 12, squash=.6)
    for z in (z0 - .02, z1 + .04): k.plank((x1, 0, z), (x1, 1.95, z), .11, .11, 'trim', up=Z, seg=3, bev=.03, bs=2)
    k.box((x1, 1.98, (z0 + z1) / 2), (.14, .13, z1 - z0 + .2), 'trim', bev=.035, bs=2, seg=2); k.surf(lambda u, v: V(x1 + .035 * math.sin(v * 22), 1.93 - 1.30 * u, z0 + .06 + (.34 + .12 * u) * v), 8, 18, 'clothred', .012, ulen=1.3, vlen=.7)
    # bookcase, starboard quarter
    x, z0, z1 = 3.60, -12.5, -10.3
    for z in (z0, (z0 + z1) / 2, z1): k.box((x, 1.05, z), (.36, 2.1, .06), 'plank', bev=.015, axis=1)
    for y in (.12, .56, .98, 1.40, 1.80): k.box((x, y, (z0 + z1) / 2), (.36, .05, z1 - z0), 'plank', bev=.012, seg=2)
    k.box((x, 2.13, (z0 + z1) / 2), (.44, .11, z1 - z0 + .16), 'trim', bev=.035, bs=2, seg=2)
    for i, y in enumerate((.145, .585, 1.005, 1.425)):
        for j in (0, 1):
            zz = z0 + .06 + j * (z1 - z0) / 2; L = books(k, (x, y, zz), Z, k.rng.choice([10, 13, 16]), h=.30, depth=.2, out=(-1, 0, 0)); k.box((x - .17, y + .07, zz + .5), (.02, .03, 1.02), 'brass', bev=.004, end='brass')
            if L < .72: k.rng.choice([lambda p: k.ball(p + V(-.03, .10, 0), .09, 'brass', 12, 8), lambda p: bottle(k, p, .26, .05, 'bottleb'), lambda p: jar(k, p, .2, .07)])(V(x, y, zz + L + .14))
    k.lathe([(.10, 0), (.11, .02), (.03, .05), (.025, .10)], (x, 2.19, -11.0), 'beam', n=10); k.ball((x, 2.36, -11.0), .11, 'paintblue', 14, 10)
    # Doc's corner: examination table, shelves of remedies, folding screen, bone
    c = V(3.28, 0, -6.55); k.box(c + V(0, .78, 0), (.88, .07, 1.75), 'plank', bev=.025, bs=2, seg=2); k.box(c + V(0, .85, 0), (.80, .08, 1.62), 'linen', bev=.035, bs=3, end='linen'); k.lathe([(.05, 0), (.10, .03), (.10, .5), (.05, .54)], c + V(-.27, .95, -.62), 'linen', X, 10, squash=.7); k.surf(lambda u, v: c + V(-.445 - .012 * math.sin(v * 25), .86 - .42 * u * (1 + .1 * math.sin(v * 9)), -.55 + 1.1 * v), 5, 16, 'stripe', .01, ulen=.4, vlen=1.1)
    for a in (-1, 1): [k.plank(c + V(b * .34, 0, a * .76), c + V(b * .34, .76, a * .76), .09, .09, 'beam', up=Z, seg=1, bev=.025, bs=2) for b in (-1, 1)]
    k.box(c + V(0, .22, 0), (.72, .04, 1.55), 'plank', bev=.012); k.box(c + V(-.05, .36, .35), (.32, .24, .46), 'leatherdark', bev=.05, bs=3, end='leatherdark'); k.torus(c + V(-.05, .50, .35), .08, .013, 'leather', X, 12, 6); k.lathe([(.14, 0), (.17, .22), (.15, .22), (.13, .04), (0, .03)], c + V(-.05, .24, -.35), 'brass', n=14)
    for y in (1.30, 1.68):
        k.box((3.66, y, -6.1), (.26, .04, 1.35), 'plank', bev=.012, seg=2); z = -6.7
        while z < -5.5: bottle(k, (3.66, y + .02, z), k.r(.16, .27), k.r(.032, .05), k.rng.choice(['bottle', 'bottleb', 'china', 'brass']), 8); z += k.r(.10, .16)
        k.plank((3.55, y + .09, -6.76), (3.55, y + .09, -5.44), .02, .02, 'brass', seg=1, bev=.005, end='brass')
    # port side: map, wardrobe with too many hats, globe
    k.surf(lambda u, v: V(-W + .10 + .012 * math.sin(u * 8), 2.05 - 1.0 * v, -9.55 + 1.15 * u), 10, 8, 'paper', .01, ulen=1.15, vlen=1.0)
    for y in (2.07, 1.03): k.lathe([(.022, 0), (.022, 1.3)], (-W + .10, y, -9.62), 'trim', Z, 8)
    def coast(cu, cv, r, sd, n=26): return [(-W + .117, 2.05 - cv + math.sin(a) * r * (1 + .22 * math.sin(a * 3 + sd) + .10 * math.sin(a * 7 + sd * 2)), -9.55 + 1.15 * cu + math.cos(a) * r * (1.25 + .2 * math.sin(a * 5 + sd))) for a in np.linspace(0, TAU, n, endpoint=False)]
    for cu, cv, r, sd in ((.26, .34, .15, 0), (.68, .66, .12, 2), (.80, .26, .07, 4), (.30, .78, .05, 1)): p = coast(cu, cv, r, sd); k.poly(p, X, .003, 'linen', grain=Z); k.rope(p, .0045, 'ink', 4, closed=True)
    r_ = [V(-W + .118, 2.05 - v, -9.55 + 1.15 * u) for u, v in ((.08, .88), (.20, .64), (.42, .56), (.50, .40), (.62, .46), (.66, .54))]; [k.plank(a + (b - a) * q, a + (b - a) * (q + .16), .010, .004, 'paintred', up=X, seg=1, bev=.001, warp=0) for a, b in zip(r_[:-1], r_[1:]) for q in (.05, .38, .71)]; [k.plank(r_[-1] + V(.002, -.03, -s_ * .03), r_[-1] + V(.002, .03, s_ * .03), .013, .004, 'paintred', up=X, seg=1, bev=.001, warp=0) for s_ in (-1, 1)]
    c = V(-3.52, 0, -6.05); k.box(c + V(0, .95, 0), (.52, 1.9, 1.05), 'plank', bev=.03, bs=2, axis=1, seg=2)
    k.box(c + V(.27, .98, .255), (.05, 1.66, .48), 'honey', bev=.02, bs=2); k.box(c + V(.30, .98, .255), (.03, 1.40, .30), 'teal', bev=.012, bs=2); k.ball(c + V(.33, .95, .05), .025, 'brass', 8, 6)
    k.box(c + V(.262, .98, -.24), (.03, 1.62, .46), 'ink', bev=.004, axis=1); a = 1.05; p = c + V(.29, .98, -.49); dz = V(math.sin(a), 0, math.cos(a)); k.plank(p + dz * .24 - Y * .82, p + dz * .24 + Y * .82, .48, .05, 'honey', up=V(math.cos(a), 0, -math.sin(a)), seg=2, bev=.018, bs=2); k.plank(p + dz * .24 - Y * .68 + V(math.cos(a), 0, -math.sin(a)) * .03, p + dz * .24 + Y * .68 + V(math.cos(a), 0, -math.sin(a)) * .03, .30, .03, 'teal', up=V(math.cos(a), 0, -math.sin(a)), seg=2, bev=.012)
    for i, (m, L) in enumerate((('clothred', 1.25), ('navy', 1.38), ('clothteal', 1.12), ('stripe', 1.30), ('leatherdark', 1.2))):   # coats, coats, coats
        z = -.43 + i * .088; k.surf(lambda u, v, z=z, L=L, i=i: c + V(.26 + .055 * math.sin(v * math.pi) * (1 + u) + .015 * math.sin(v * 11 + i) * u, 1.68 - L * u, z + (v - .5) * (.10 + .05 * u)), 8, 7, m, .02, ulen=L, vlen=.2); k.ball(c + V(.31 + .02 * (i % 2), 1.30, z), .013, 'brass', 7, 5); k.ball(c + V(.325 + .02 * (i % 2), 1.10, z), .013, 'brass', 7, 5)
    k.box(c + V(.02, 1.95, 0), (.64, .12, 1.18), 'trim', bev=.04, bs=2); k.box(c + V(.02, .06, 0), (.60, .12, 1.12), 'beam', bev=.03, bs=2)
    for i, m in enumerate(('clothred', 'leatherdark')): p = c + V(0, 2.02, -.25 + .5 * i); k.lathe([(.19, 0), (.20, .012), (.115, .02), (.115, .15), (.09, .17), (0, .175)], p, m, n=14); k.hoop(p + Y * .04, .118, .035, .008, 'brass', n=14)
    c = V(-3.40, 0, -7.75); k.lathe([(.20, 0), (.21, .03), (.05, .07), (.035, .2), (.06, .30), (.03, .42), (.03, .60)], c, 'trim', n=12); k.ball(c + Y * .88, .24, 'canvas', 18, 12); k.torus(c + Y * .88, .265, .012, 'brass', (0, .92, .38), 24, 6); k.torus(c + Y * .88, .275, .014, 'brass', X, 24, 6)
    for i in range(7): d = unit(V(k.r(-1, 1), k.r(-.7, .9), k.r(-1, 1))); u = unit(np.cross(d, Y)); v = np.cross(d, u); r = k.r(.06, .12); k.poly([c + Y * .88 + unit(d * .24 + (u * math.cos(a) + v * math.sin(a)) * r * (1 + .3 * math.sin(3 * a + i))) * .243 for a in np.linspace(0, TAU, 9, endpoint=False)], d, .006, 'bone', grain=u)
    # the big portrait has been taken down: hook, two nails and unfaded paint
    [k.box((W - .028, 1.50 + .004 * i, -9.485 + .19 * i), (.008, 1.15, .186), 'teal', bev=.002, axis=1, warp=0, tint=.72) for i in range(4)]; k.nail((W - .05, 2.12, -9.2), -X, .02, 'brass'); k.rope([(W - .06, 2.12, -9.2), (W - .055, 1.96, -9.23), (W - .05, 1.86, -9.19)], .005, 'rope', 5)
    # Doc's old cap on its own peg
    p = V(W - .09, 1.72, -5.32); k.lathe([(.016, 0), (.014, .13)], p + X * .06, 'end', unit(V(-1, .25, 0)), 8); k.lathe([(.12, 0), (.135, .02), (.135, .06), (.15, .10), (.12, .135), (0, .14)], p + V(-.06, -.03, 0), 'navy', unit(V(-.75, .65, .1)), 16); k.hoop(p + V(-.075, .0, .005), .138, .032, .006, 'linen', unit(V(-.75, .65, .1)), 16)
    # shaving mirror by the bunk, tilted to where a tall hat would be
    p = V(-W + .16, 1.62, -9.72); k.lathe([(.15, 0), (.16, .015), (.15, .03)], p, 'brass', unit(V(1, .25, -.2)), 20); k.lathe([(.13, .031), (.13, .033)], p, 'china', unit(V(1, .25, -.2)), 20)
    # bill of sale for the ship's spare timber, tucked where he hopes nobody reads
    p = V(-W + .10, 1.42, -7.02); k.poly([p + V(0, y, z) for y, z in ((-.15, -.10), (-.145, .11), (.15, .105), (.155, -.105))], X, .005, 'paper', grain=Z); k.nail(p + V(.004, .13, 0), X, .012, 'iron'); [k.plank(p + V(.005, .09 - i * .03, -.075), p + V(.005, .09 - i * .03, .075 - .03 * (i % 3)), .007, .002, 'ink', up=X, seg=1, bev=.0005, warp=0) for i in range(6)]; k.lathe([(.030, 0), (.027, .005)], p + V(.003, -.10, .05), 'paintred', X, 12)
    # three more, starboard: same face, same angle, a different hat each time. One hangs where the big one was, and looks it
    for i, (y, z, m) in enumerate(((1.90, -10.15, 'clothred'), (1.60, -9.17, 'paintblue'), (1.42, -10.15, 'navy'))):
        X_ = W - .08; t_ = .07 if i == 1 else 0; up_ = V(0, math.cos(t_), math.sin(t_)); q_ = V(X_, y, z)
        k.plank(q_ - up_ * .20, q_ + up_ * .20, .32, .035, 'trim', up=X, seg=1, bev=.018, bs=2, warp=0, taper=0); k.plank(q_ - up_ * .155 - X * .018, q_ + up_ * .155 - X * .018, .235, .010, 'clothteal', up=X, seg=1, bev=.002, warp=0, taper=0, end='clothteal')
        F_ = q_ - X * .025; k.ball(F_ + up_ * .01, .052, 'bone', 12, 6, axis=X, flat=.12); k.poly([F_ - up_ * .15 + Z * .085, F_ - up_ * .15 - Z * .085, F_ - up_ * .065 - Z * .04, F_ - up_ * .065 + Z * .04], X, .008, m); k.poly([F_ + up_ * .075 + Z * .085, F_ + up_ * .045 + Z * .05, F_ + up_ * .045 - Z * .05, F_ + up_ * .075 - Z * .085, F_ + up_ * (.10 + .02 * i)], X, .012, 'leatherdark' if i != 1 else 'paintred'); k.sweep([F_ - X * .006 - up_ * (.018 - .012 * abs(a)) + Z * .022 * a for a in (-1, 0, 1)], rect(.008, .004, .001), 'leatherdark', up=X, end='leatherdark')
    # boots, one standing
    for x, z, ax, fw in ((-2.66, -9.42, Y, unit(V(1, 0, .2))), (-2.50, -9.22, unit(V(.2, .12, 1)), unit(V(.95, 0, -.25)))): o_ = V(x, .0 if ax[1] > .5 else .07, z); k.lathe([(.055, 0), (.058, .10), (.066, .28), (.075, .36), (.060, .36), (.045, .2), (0, .18)], o_, 'leatherdark', ax, 12); k.lathe([(.05, -.04), (.058, .06), (.052, .14), (.02, .19)], o_ + ax * .05, 'leatherdark', fw, 10, squash=.85, up=ax)
    # small framed pictures of the captain
    for z, s in ((-10.0, .20),):
        k.box((-W + .08, 1.62, z), (.04, .52, .40), 'trim', bev=.02, bs=2, axis=1); k.box((-W + .105, 1.62, z), (.012, .40, .29), 'canvas', bev=.003, axis=1); k.ball((-W + .11, 1.66, z), .075, 'bone', 10, 6, axis=X, flat=.15); k.poly([(-W + .118, 1.72, z - .13), (-W + .118, 1.72, z + .13), (-W + .118, 1.80, z)], X, .008, 'leatherdark'); k.poly([(-W + .115, 1.44, z - .12), (-W + .115, 1.44, z + .12), (-W + .115, 1.58, z)], X, .008, 'clothred')
    k.shift(0, -4.)
def lamp(k):
    """second object in the cabin file: swings about (0, 2.70, -12.05)"""
    c = V(0, QD - .10, -12.05); k.rope([c, c - Y * .20], .013); k.torus(c - Y * .30, .36, .024, 'brass', Y, 28, 8); k.ball(c - Y * .20, .035, 'brass', 10, 7)
    for i in range(6): a = TAU * i / 6; d = V(math.cos(a), 0, math.sin(a)); k.rope([c - Y * .20, c + d * .36 - Y * .30], .008, 'brass', 5); candle(k, c + d * .36 - Y * .29, .07 - .012 * (i % 3))

GALLEY = {'plank': (3, 150), 'deck': (2, 140), 'honey': (3, 140), 'trim': (1, 96), 'beam': (1, 110), 'brick': (1, 200), 'iron': (1, 80), 'copper': (1, 70), 'tin': (1, 50), 'brass': (1, 36), 'end': (1, 44), 'glass': (1, 90), 'ember': (1, 60), 'coal': (1, 30), 'china': (1, 60), 'paintblue': (1, 40), 'clothred': (1, 40), 'sack': (1, 80), 'rope': (1, 40), 'bottle': (1, 30), 'bottleb': (1, 30), 'onion': (1, 30), 'meat': (1, 40), 'lime': (1, 30), 'wax': (1, 20), 'cream': (1, 36), 'canvas': (1, 40), 'linen': (1, 40)}
def galley(k):
    A, F = 7.1, 11.5; hi = lambda z: 3.8 + (2.2 - 3.8) * (z - A) / (F - A)
    k.floor(-3.9, 3.9, A, F + .1, 0, 'deck', .32, .06, clip=lambda x: (A, F + .1 if abs(x) < 2.35 else A + (3.95 - abs(x)) / 1.6 * 4.5), bs=2)
    k.wall((-4.0, 0, A), X, Y, 8.0, 2.2, 'honey', .27, .10, holes=[(4 - .75, 4 + .75, 0, 2.12), (4 - 2.75, 4 - 1.75, .85, 1.75), (4 + 1.75, 4 + 2.75, .85, 1.75)], bs=2, seg=4); door_frame(k, A, 2.05 + .05)
    for x in (-2.25, 2.25): k.window((x, 1.30, A), 1.0, .90, -Z, 3, 3, fw=.12, d=.22)
    for x in (-3.86, 3.86): k.plank((x, 0, A - .05), (x, 2.2, A - .05), .16, .14, 'beam', up=Z, seg=3, bev=.035, bs=2)
    for s in (-1, 1): k.box((s * 2.42, .10, A - .06), (2.95, .20, .10), 'beam', bev=.025, bs=2, seg=3)
    k.box((0, -.085, (A + F) / 2), (4.4, .02, F - A), 'beam', bev=.002, warp=0)
    # tapering side walls with ribs
    for sd in (-1, 1):
        a, b = V(sd * hi(A), 0, A), V(sd * hi(F), 0, F); L = np.linalg.norm(b - a); d = unit(b - a); n = V(-sd * d[2], 0, sd * d[0]) * 1.; n = unit(V(-sd, 0, -.355))
        k.wall(a, d, Y, L, 2.4, 'plank', .30, .05, vert=False, nails=0, seg=2, butt=2.2)
        c_ = (a + b) / 2 - n * .036 + Y * 1.2; k.plank(c_ - Y * 1.2, c_ + Y * 1.2, L, .012, 'beam', up=n, seg=1, bev=.002, warp=0, taper=0)   # dark behind the seams, no daylight
        for i in range(5): p = a + d * (.35 + i * (L - .7) / 4) + n * .06; k.plank(p, p + Y * 2.35, .16, .14, 'beam', up=n, seg=2, bev=.03, bs=2); k.plank(p + Y * 1.95, p + Y * 2.30 + n * .42, .11, .12, 'beam', up=d, seg=1, bev=.03, bs=2)
    k.wall((-2.3, 0, F + .03), X, Y, 4.6, 2.4, 'plank', .28, .05, nails=0)
    k.box((0, 1.2, F + .07), (4.6, 2.4, .012), 'beam', bev=.002, warp=0)
    for y0, y1, x0, x1 in ((0, .85, .77, 3.9), (1.75, 2.2, .77, 3.9), (.85, 1.75, .77, 1.75), (.85, 1.75, 2.75, 3.9)): [k.box((s * (x0 + x1) / 2, (y0 + y1) / 2, A), (x1 - x0, y1 - y0, .012), 'beam', bev=.002, warp=0) for s in (-1, 1)]
    k.floor(-3.95, 3.95, A + .05, F + .1, FD - .075, 'plank', .36, .035, nails=False, seg=1, gap=.004, bev=.008, clip=lambda x: (A + .05, F + .1 if abs(x) < 2.4 else A + (4.05 - abs(x)) / 1.6 * 4.5))
    for z in (7.75, 8.9, 10.05, 11.15): w = hi(z) - .03; k.plank((-w, FD - .18, z), (w, FD - .18, z), .19, .16, 'beam', seg=4, bev=.035, bs=2, warp=.01)
    # ---- stove, port side: brick hearth, iron range, glowing mouth
    c = V(-2.63, 0, 9.25); k.box(c + V(0, .06, 0), (.95, .12, .98), 'brick', bev=.02, axis=2); 
    k.box(c + V(-.05, .49, 0), (.72, .72, .84), 'iron', bev=.05, bs=3, end='iron', axis=1); k.box(c + V(-.03, .88, 0), (.86, .08, .95), 'iron', bev=.03, bs=2, end='iron', axis=2)
    for i in range(3): k.box(c + V(.325, .44, -.17 + i * .17), (.02, .30, .13), 'ember', bev=.004, axis=1, end='ember', tint=1)
    for i in range(6): k.plank(c + V(.345, .26, -.27 + i * .108), c + V(.345, .62, -.27 + i * .108), .035, .03, 'iron', up=X, seg=1, bev=.008, end='iron')
    for y in (.26, .62): k.box(c + V(.35, y, 0), (.05, .06, .66), 'iron', bev=.015, bs=2, end='iron')
    for z in (-.32, .32): k.box(c + V(.35, .44, z), (.05, .42, .06), 'iron', bev=.015, bs=2, end='iron')
    k.plank(c + V(.44, .80, -.38), c + V(.44, .80, .38), .03, .03, 'brass', seg=1, bev=.01, bs=2, end='brass'); [k.plank(c + V(.36, .80, z), c + V(.45, .80, z), .03, .03, 'brass', seg=1, bev=.008, end='brass') for z in (-.34, .34)]
    for x in (-1, 1): [k.ball(c + V(x * .28 - .05, .13, z * .33), .06, 'iron', 8, 6) for z in (-1, 1)]
    k.lathe([(.18, 0), (.17, .06), (.13, .10), (.13, 1.55)], c + V(-.18, .90, -.05), 'iron', n=14); [k.hoop(c + V(-.18, y, -.05), .137, .05, .012, 'iron', n=14) for y in (1.25, 1.75, 2.2)]
    pot(k, c + V(.12, .92, .24), .17, .20, 'copper'); pot(k, c + V(.14, .92, -.24), .13, .13, 'iron', lid=False); k.torus(c + V(.12, 1.14, .24), .15, .009, 'iron', X, 16, 5)
    for i in range(9): k.ball(c + V(.62 + k.r(-.10, .10), .05 + .045 * (i % 3), .30 + k.r(-.12, .12)), k.r(.04, .06), 'coal', 6, 5)
    k.wall(c + V(-.52, .12, -.55), Z, Y, 1.1, 1.0, 'brick', .28, .05, vert=False, nails=0, seg=1, gap=.0, bev=.004)
    # hanging pans over the port wall, clear of the walkway
    k.plank((-3.28, 1.98, 8.02), (-2.35, 1.98, 10.60), .05, .05, 'iron', seg=2, bev=.01, end='iron')
    k.lathe([(.022, 0), (.022, 1.35)], (-2.56, 1.80, 8.55), 'iron', unit(V(.36, 0, 1.)), 10); [k.rope([V(-2.56, 1.80, 8.55) + unit(V(.36, 0, 1)) * t, V(-2.56, 2.30, 8.55) + unit(V(.36, 0, 1)) * t], .012) for t in (.08, 1.27)]; [k.torus((-2.45 + .12 * i, 1.765, 8.75 + .28 * i), .030, .007, 'iron', X, 10, 5) for i in range(4)]
    for i, t in enumerate(np.linspace(.62, .95, 4)): p = V(-3.28, 1.95, 8.02) + (V(-2.35, 1.95, 10.60) - V(-3.28, 1.95, 8.02)) * t; pan(k, p, k.r(.10, .14), k.rng.choice(['iron', 'copper']), 1.2)
    # ---- worktable, starboard side
    c = V(2.62, 0, 9.35); yaw = -.34; ca, sa = math.cos(yaw), math.sin(yaw); T = lambda x, y, z: c + V(ca * x + sa * z, y, -sa * x + ca * z)
    k.box(T(0, .84, 0), (.70, .09, 1.55), 'honey', bev=.03, bs=2, rot=yaw, seg=2)
    for x in (-1, 1): [k.plank(T(x * .26, 0, z * .66), T(x * .26, .82, z * .66), .10, .10, 'beam', up=Z, seg=1, bev=.025, bs=2) for z in (-1, 1)]
    k.box(T(0, .26, 0), (.60, .05, 1.42), 'plank', bev=.015, rot=yaw); sack(k, T(0, .28, .38), .19, .40); sack(k, T(.03, .28, -.02), .18, .36, 'linen'); pot(k, T(0, .29, -.45), .17, .20, 'tin')
    k.box(T(-.05, .91, .30), (.34, .035, .52), 'plank', bev=.012, bs=2, rot=yaw); k.lathe([(.04, 0), (.075, .03), (.08, .12), (.06, .24), (.03, .27)], T(-.12, .96, .20), 'cream', V(sa, 0, ca), 12, squash=.75); [k.lathe([(.034, 0), (.034, .012)], T(0, .93, .52 + i * .05), 'onion', n=10) for i in range(2)]
    k.plank(T(.12, .935, .12), T(.12, .935, .32), .05, .008, 'tin', seg=1, bev=.003, end='tin'); k.plank(T(.12, .94, .0), T(.12, .94, .12), .035, .03, 'beam', seg=1, bev=.01)
    k.lathe([(.05, 0), (.16, .10), (.17, .12), (.15, .12), (.05, .03), (0, .025)], T(.05, .885, -.28), 'paintblue', n=16); [k.ball(T(.05 + .06 * math.cos(a), .97, -.28 + .06 * math.sin(a)), .045, 'lime', 8, 6) for a in (0, 2.1, 4.2)]; bottle(k, T(.2, .885, -.55), .30, .05, 'bottleb'); mug(k, T(-.15, .885, -.55), 'tin')
    # shelves with crockery behind the table
    d = unit(V(-1.6, 0, 4.5)); o = V(3.30, 0, 8.35)
    for y in (1.28, 1.66):
        k.plank(o + d * .1 + Y * y - X * .10, o + d * 2.2 + Y * y - X * .10, .24, .04, 'plank', seg=2, bev=.012); s = .22; k.plank(o + d * .1 + Y * (y + .07) - X * .22, o + d * 2.2 + Y * (y + .07) - X * .22, .02, .02, 'trim', seg=1, bev=.006)
        while s < 2.05:
            p = o + d * s + Y * (y + .02) - X * .10; r = k.r()
            if r < .3: plate(k, p + Y * .13 + X * .04, .115, k.rng.choice(['china', 'paintblue']), unit(V(-1, .25, 0))); s += .23
            elif r < .5: jar(k, p, .19, .07, k.rng.choice(['china', 'bottleb'])); s += .18
            elif r < .75: bottle(k, p, k.r(.2, .28), .042, k.rng.choice(['bottle', 'bottleb'])); s += .13
            else: mug(k, p, k.rng.choice(['tin', 'china', 'copper'])); s += .15
    # end wall: long shelf, hams and onion strings, casks underneath in the corners
    for y in (1.12, 1.52): k.box((0, y, F - .13), (3.7, .045, .28), 'plank', bev=.014, seg=3); [k.poly([(x, y - .02, F - .01), (x, y - .02, F - .24), (x, y - .20, F - .01)], X, .04, 'beam', grain=(0, 1, 0)) for x in (-1.5, 0, 1.5)]
    P_ = lambda x, y: V(x, y + .025, F - .14)
    for y in (1.12, 1.52): k.plank((-1.82, y + .085, F - .27), (1.82, y + .085, F - .27), .022, .022, 'trim', seg=2, bev=.006)
    for i, (m, h) in enumerate((('china', .27), ('china', .23), ('china', .19))): jar(k, P_(-1.62 + .19 * i, 1.12), h, .088 - .010 * i, m, 'linen')
    sack(k, P_(-.92, 1.12), .11, .22); sack(k, P_(-.72, 1.12), .09, .17); bottle(k, P_(-.50, 1.12), .27, .05, 'bottleb'); bottle(k, P_(-.385, 1.12) + V(0, 0, .03), .25, .048, 'bottleb')
    p = P_(.02, 1.12) + Y * .05; k.lathe([(.05, 0), (.05, .15), (.045, .16), (.017, .20), (.016, .25), (.02, .26)], p + V(-.1, 0, 0), 'bottle', unit(V(1, 0, .25)), 10)   # one on its side
    [k.lathe([(0, 0), (.085 - .006 * i, .004), (.09 - .006 * i, .03), (.07 - .006 * i, .05), (0, .052)], P_(.62, 1.12) + Y * .050 * i + X * k.r(-.012, .012), 'cream', n=12) for i in range(4)]; pot(k, P_(1.0, 1.12), .11, .13, 'tin'); jar(k, P_(1.45, 1.12), .24, .09, 'bottleb', 'clothred')
    crate(k, P_(-1.45, 1.52), (.40, .20, .22), n=2, nails=False); [k.ball(P_(-1.58 + .085 * i, 1.72) + V(0, .02 * (i % 2), 0), .045, 'onion', 8, 6) for i in range(4)]; [bottle(k, P_(-.95 + .105 * i, 1.52) + Z * k.r(-.03, .03), .30 - .02 * (i % 2), .045, 'bottle') for i in range(3)]
    cask(k, P_(-.28, 1.52), .105, .22, 9, fine=False, bung=False); jar(k, P_(.10, 1.52), .20, .075, 'paintblue'); jar(k, P_(.27, 1.52), .16, .065, 'china', 'linen')
    p = P_(.95, 1.52); k.lathe([(.05, 0), (.15, .10), (.16, .12), (.14, .12), (.05, .03), (0, .025)], p, 'copper', n=16); [k.ball(p + V(.07 * math.cos(a), .10, .06 * math.sin(a)), .042, 'lime', 8, 6) for a in (0, 1.6, 3.2, 4.8)]; bottle(k, P_(1.42, 1.52), .24, .05, 'bottleb')
    for x, L in ((-1.9, .34), (-1.72, .26), (1.75, .30)):   # herbs, tied upside down from the beam
        p = V(x * .93, FD - .27, 10.05); k.rope([p + Y * .02, p - Y * .10], .006, n=5); [k.sweep([p - Y * .08, p + V(q * .5, -.08 - L * .5, w * .5), p + V(q, -.08 - L * k.r(.85, 1.05), w)], rect(.045, .012, .004), 'lime', up=(q, .2, w + .01), end='lime', scale=[[.3, 1], [1, 1], [.4, .6]], tint=(.42, .50, .55)) for q, w in ((.05, 0), (-.05, .01), (.02, .05), (-.02, -.05), (0, .0), (.045, -.035), (-.045, .04))]
    for x, m in ((-1.35, 0), (-.95, 1), (1.0, 1), (1.4, 0)):
        p = V(x, FD - .28, F - .42); k.rope([p, p - Y * .12], .008)
        if m == 0: k.lathe([(.02, 0), (.075, .05), (.10, .13), (.085, .21), (.04, .29), (.026, .36), (.036, .39)], p - Y * .50, 'meat', n=12, squash=.8); k.rope([p + V(.08 * math.cos(a), -.38 + .02 * math.sin(3 * a), 0.066 * math.sin(a)) for a in np.linspace(0, TAU, 12)], .008)
        else: [k.lathe([(.012, 0), (.05, .02), (.055, .05), (.03, .085), (.008, .12)], p - Y * (.22 + .07 * (i // 2)) + V(.05 * (1 if i % 2 else -1), 0, .03 * math.sin(i * 2)), 'onion', n=9) for i in range(8)]
    for s in (-1, 1): cask(k, (s * 1.78, .0, F - .36), .24, .56, 12, fine=False, bung=False)
    cask(k, (-3.30, 0, 7.50), .26, .62, 12, fine=False, bung=False); p = V(-3.30, .62, 7.50); k.lathe([(.10, 0), (.09, .03), (.018, .05), (.016, .46)], p, 'end', n=10); k.plank(p + V(-.15, .47, 0), p + V(.16, .46, 0), .035, .035, 'end', seg=2, bev=.012, bs=2, taper=.25); k.lathe([(.03, 0), (.055, .035), (.05, .035), (.028, .01), (0, .01)], p + V(.12, .485, 0), 'tin', n=10); [k.lathe([(.0, 0), (.028, .004), (.026, .012), (0, .014)], p + V(k.r(-.2, .2), .004, k.r(-.16, .16)), 'cream', n=7) for _ in range(5)]   # Biscuit's perch and what he leaves
    for i, (m, q) in enumerate((('copper', 1.25), ('tin', .95), ('china', .80), ('paintblue', 1.05))): p = V(-3.62 + .02 * i, 1.62 - .015 * i, 7.62 + .19 * i); k.lathe([(.012, 0), (.011, .10)], p + V(0, .06, 0), 'end', unit(V(1, .3, .3)), 6); mug(k, p + V(.10, -.06, 0), m, .042 * q, .10 * q)   # one mug each, none of them match
    crate(k, (3.28, 0, 7.48), (.50, .44, .50), yaw=.1); sack(k, (3.28, .45, 7.48), .18, .30)

HOLD = {'plank': (4, 170), 'tar': (3, 160), 'beam': (2, 130), 'honey': (1, 130), 'iron': (1, 80), 'brass': (1, 40), 'end': (1, 50), 'rope': (1, 44), 'ropebig': (1, 60), 'sack': (1, 90), 'canvas': (1, 60), 'linen': (1, 60), 'paper': (1, 40), 'red': (1, 50), 'coal': (1, 60), 'glass': (1, 70), 'end': (1, 50)}
def below(k, A, F, half=lambda z: 3.4, step=1.2, fit=False):
    """floor, ceiled sides, bent ribs and knees of one room under the deck"""
    B = -2.8; kk = (0, .19, .46, .71, 1.); oo = (.10, .42, .55, .56, .52); yy = (-.05, .55, 1.3, 2.0, 2.72)
    k.box((0, B - .10, (A + F) / 2), (2 * half(F) - (.7 if fit else 0), .02, F - A), 'tar', bev=.002, warp=0)
    def sp(t, z, sd): x = half(z) + ip(t, list(zip(kk, oo))); y = B + ip(t, list(zip(kk, yy))); x = min(x, hw(z, y) - .20) if fit else x; return V(sd * x, y, z)
    W = half(A) + .05; fl = (lambda x: (A - .05, min([F + .05] + [z for z in np.linspace(A, F, 60) if abs(sp(0, z, 1)[0]) + .10 < abs(x)]))) if fit else None
    k.floor(-W, W, A - .05, F + .05, B, 'plank', .34, .07, bs=2, seg=4, dy=.005, bev=.02, clip=fl); zz = np.linspace(A - .05, F + .05, 9 if fit else 2)
    for sd in (-1, 1):
        n_ = 8
        for i in range(n_):
            for c0, c1 in ((lambda c: zip(c[:-1], c[1:]))(k.cuts(A - .05, F + .05, 3.6))):
                o = k.r(-.008, .008); q = np.linspace(c0 + .004, c1 - .004, 6)
                def g(z): a, b = sp(i / n_, z, sd), sp((i + 1) / n_, z, sd); n = np.cross(b - a, Z); n = unit(n if n[0] * sd < 0 else -n); return (a + b) / 2 + n * o, n, np.linalg.norm(b - a) * .975
                strip(k, g, q, 1., .06, 'tar', .02)
        for z in np.arange(A + .3, F, step):
            k.sweep([sp(t, z, sd) + V(-sd * .11, 0, 0) for t in np.linspace(0, 1, 9)], rect(.24, .24, .045, 2), 'beam', up=(sd, 0, 0)); k.sweep([sp(.62, z, sd) + V(-sd * .2, 0, 0), sp(.80, z, sd) + V(-sd * .30, 0, 0), sp(.92, z, sd) + V(-sd * .55, .02, 0), sp(1, z, sd) + V(-sd * .95, -.22, 0)], rect(.18, .16, .04, 2), 'beam', up=Z)
            for t in (.15, .5, .85): k.nail(sp(t, z, sd) + V(-sd * .235, 0, 0), (-sd, 0, 0), .028, h=.5)
        q = np.linspace(A, F, 8); k.sweep([sp(.42, z, sd) + V(-sd * .20, 0, 0) for z in q], rect(.20, .12, .03, 2), 'beam', up=(sd, 0, 0), end='end')
    return sp
def bulkhead(k, z, W, op=0., n=Z, posts=(2.7,), frame=True):
    """boards across at z, op = width of the opening at x 0 (2.1 high)"""
    B = -2.8; k.wall((-W, B, z), X, Y, 2 * W, 2.75, 'plank', .36, .07, vert=False, nails=0, seg=4, butt=3.4, bs=2, holes=[(W - op / 2, W + op / 2, -.1, 2.12)] if op else ())
    for x in posts: [k.plank((s * x, B, z + n[2] * .10), (s * x, -.1, z + n[2] * .10), .22, .16, 'beam', up=n, seg=3, bev=.04, bs=2) for s in (-1, 1)]
    if op:
        for s in (-1, 1): k.plank((s * (op / 2 + .06), B, z), (s * (op / 2 + .06), B + 2.2, z), .16, .22, 'beam', up=Z, seg=3, bev=.04, bs=3, warp=.01)
        k.plank((-op / 2 - .22, B + 2.21, z), (op / 2 + .22, B + 2.21, z), .18, .24, 'beam', up=Z, seg=4, bev=.045, bs=2, warp=.012)
def hold(k):
    A, F, B, W = -3.6, 6.5, -2.8, 3.4; below(k, A, F); bulkhead(k, A - .08, W + .58, 3.0, n=Z, posts=(2.7,))
    k.wall((-W - .58, B, F + .06), X, Y, 2 * W + 1.16, 2.75, 'plank', .36, .07, vert=False, nails=0, seg=4, butt=3.4, bs=2, holes=[(W + .58 - .75, W + .58 + .75, -.1, 2.12)]); [k.plank((s * 2.7, B, F - .04), (s * 2.7, -.1, F - .04), .22, .16, 'beam', up=Z, seg=3, bev=.04, bs=2) for s in (-1, 1)]
    # mast heel through the hold
    k.lathe([(.36, 0), (.35, 1.4), (.34, 2.72)], (0, B, -3), 'plank', n=16); k.lathe([(.62, 0), (.60, .16), (.42, .24)], (0, B, -3), 'beam', n=8); [k.hoop((0, B + y, -3), .362, .10, .02, 'iron', n=16) for y in (.45, 1.5, 2.3)]
    [k.torus((0, B + 1.0 + i * .055, -3), .375, .03, 'ropebig', n=16, m=6) for i in range(4)]
    # props under the hatch corners
    for x in (-1.35, 1.35):
        for z in (-.25, 3.9): k.plank((x, B, z), (x, -.12, z), .20, .20, 'beam', up=Z, seg=3, bev=.045, bs=2, warp=.012); k.plank((x, -.65, z), (x, -.16, z + (.45 if z > 1 else -.45)), .13, .13, 'beam', up=X, seg=1, bev=.03, bs=2)
    # empty timber rack with the sold tag, port side
    z0, z1 = -1.9, .3
    for z in (z0, z1): k.plank((-3.42, B, z), (-3.42, B + 1.75, z), .13, .13, 'honey', up=Z, seg=2, bev=.03, bs=2); [k.plank((-3.45, B + y, z), (-2.92, B + y + .06, z), .11, .11, 'honey', seg=1, bev=.03, bs=2) for y in (.35, .85, 1.35)]
    k.plank((-3.42, B + 1.7, z0), (-3.42, B + 1.7, z1), .11, .11, 'honey', seg=2, bev=.03, bs=2); k.plank((-3.10, B + .46, z0 - .25), (-3.12, B + .46, z1 + .1), .20, .05, 'plank', seg=3, bev=.015, warp=.015)
    p = V(-2.95, B + 1.40, z1 + .02); k.rope([p, p + V(.03, -.12, .01), p + V(.03, -.20, .0)], .006); k.poly([p + V(.03, -.18, .0), p + V(.03, -.23, .09), p + V(.03, -.46, .09), p + V(.03, -.46, -.09), p + V(.03, -.23, -.09)], X, .012, 'paper', grain=(0, 1, 0)); k.poly([p + V(.04, -.30, .065), p + V(.04, -.35, .07), p + V(.04, -.40, -.065), p + V(.04, -.35, -.07)], X, .008, 'red', grain=(0, 0, 1))
    # stowed cargo against the sides
    cask(k, (-3.02, B, 3.55), .33, .82, 12, fine=False, bung=False); cask(k, (-2.98, B, 2.75 + .15), .29, .72, 12, fine=False, bung=False); cask(k, (3.05, B, 3.7), .33, .82, 12, fine=False, bung=False); crate(k, (3.02, B, 2.85), (.68, .60, .68), yaw=.08); crate(k, (3.06, B + .61, 2.88), (.5, .42, .5), yaw=-.2)
    crate(k, (2.86, B, F - .45), (.80, .66, .66), yaw=.05); crate(k, (-2.92, B, F - .42), (.66, .56, .6), yaw=-.06); sack(k, (2.95, B + .67, F - .45), .26, .42); sack(k, (-2.30, B, F - .36), .27, .50); sack(k, (-2.55, B, A + .42), .27, .48); sack(k, (2.75, B, A + .40), .28, .5); sack(k, (2.32, B, A + .50), .2, .34)
    coil(k, (3.02, B, .55), .30, .035, 3, 3, 'ropebig'); coil(k, (-3.18, B + 1.2, 4.75), .20, .02, 3, 1, axis=(1, 0, 0), tail=False); coil(k, (3.05, B, -.75), .26, .03, 3, 2, 'ropebig')
PUMP_PIVOT = V(2.98, -1.96, -4.65)      # ship space; the lever turns about the ship's side-to-side axis
def store(k):
    """Oda's domain: tools and powder. The Bell was dragged in here under a tackle nobody has taken down."""
    A, F, B, W = -8.5, -3.76, -2.8, 3.4; below(k, A, F, step=1.05); bulkhead(k, A - .06, W + .58, n=Z)
    # Oda's tool board on the aft bulkhead: everything has a place, and the hammer is not in it
    o = V(2.35, B + 1.42, A + .02); k.plank(o + V(-.75, 0, 0), o + V(.75, 0, 0), .74, .04, 'honey', up=Z, seg=3, bev=.015); k.plank(o + V(-.72, .30, .04), o + V(.72, .30, .04), .06, .05, 'beam', up=Z, seg=1, bev=.012)
    k.poly([o + V(x, y, .035) for x, y in ((-.62, .20), (-.52, .22), (-.45, -.26), (-.60, -.26))], Z, .008, 'iron', grain=Y); k.box(o + V(-.57, .24, .045), (.17, .11, .035), 'beam', bev=.015, bs=2)
    k.plank(o + V(-.28, -.22, .05), o + V(-.28, .18, .05), .035, .035, 'plank', up=Z, seg=1, bev=.012); k.box(o + V(-.28, .20, .06), (.20, .10, .09), 'beam', bev=.018, bs=2)
    for i in range(3): x = -.09 + i * .075; k.plank(o + V(x, .02, .04), o + V(x, .24 - .02 * i, .04), .03, .03, 'plank', up=Z, seg=1, bev=.01); k.plank(o + V(x, -.16 + .03 * i, .035), o + V(x, .03, .035), .022 + .008 * i, .009, 'iron', up=Z, seg=1, bev=.002, end='iron')
    [k.plank(o + V(*a, .024), o + V(*b, .024), .016, .006, 'paper', up=Z, seg=1, bev=.002, end='paper', warp=0) for a, b in (((.36, -.24), (.36, .12)), ((.42, -.24), (.42, .12)), ((.36, -.24), (.42, -.24)), ((.27, .12), (.53, .12)), ((.27, .12), (.27, .22)), ((.27, .22), (.53, .22)), ((.53, .12), (.53, .22)))]
    # bilge pump, starboard side amidships
    # worked at chest to hip height. The lever is its own model, prop_pump_handle, and turns on PUMP_PIVOT between the two iron cheeks
    c = V(2.98, B, -4.82); k.box(c + Y * .05, (.60, .10, .54), 'beam', bev=.03, bs=2); k.lathe([(.185, 0), (.165, .07), (.148, .13), (.143, .40), (.168, .45), (.168, .52), (.150, .54), (.112, .54), (.105, .42), (0, .42)], c + Y * .08, 'honey', n=18); [k.hoop(c + Y * y, .156, .055, .013, 'iron', n=18) for y in (.25, .43)]
    k.lathe([(.050, 0), (.048, .15), (.064, .17), (.060, .20), (.045, .20), (.040, .14)], c + V(-.12, .37, 0), 'iron', unit(V(-1, -.28, 0)), 12)
    p = PUMP_PIVOT
    for x in (-1, 1): k.box(p + V(x * .048, -.135, 0), (.022, .37, .062), 'iron', bev=.008, bs=2, end='iron', axis=1); k.nail(p + V(x * .058, 0, 0), X * x, .026, 'brass', 10, .5); [k.nail(p + V(x * .058, y, 0), X * x, .010, 'iron', 6) for y in (-.12, -.24)]
    # her stool by the pump, reseated with sailcloth
    c = V(2.52, B, -5.45); [k.plank(c + V(math.cos(a) * .17, 0, math.sin(a) * .17), c + V(math.cos(a) * .09, .40, math.sin(a) * .09), .05, .05, 'plank', up=Z, seg=1, bev=.014) for a in (.4, 2.5, 4.6)]; k.lathe([(.17, 0), (.18, .02), (.18, .05), (.16, .07)], c + Y * .38, 'honey', n=14); k.lathe([(.155, 0), (.165, .025), (.12, .055), (0, .06)], c + Y * .445, 'sack', n=14); patch(k, c + V(.03, .505, .02), Y, X, .10, .10, 'linen', .008, False)
    # tackle rigged over the Bell, its strap cut in a hurry, and the scars it left being dragged in
    k.torus((1.6, -.36, -7.4), .05, .016, 'iron', X, 12, 6); c = V(1.6, -.62, -7.4); k.box(c, (.13, .30, .20), 'plank', bev=.05, bs=3, axis=1); k.lathe([(.075, -.035), (.075, .035)], c, 'brass', X, 12); k.rope([(1.6, -.40, -7.4), (1.6, -.47, -7.4)], .02); k.rope([(1.6, -.76, -7.4), (1.61, -.95, -7.38), (1.63, -1.12, -7.37)], .026, 'ropebig'); [k.rope([(1.63, -1.10, -7.37), (1.63 + .05 * math.cos(a), -1.20, -7.37 + .05 * math.sin(a))], .007, n=5) for a in (0, 1.6, 3.1, 4.6)]
    k.rope(k.hang((1.62, -.60, -7.32), (3.2, -.75, -7.95), .16, 14), .018); k.torus((3.22, -.80, -7.95), .07, .018, 'iron', X, 12, 6)
    for q, w in ((-.33, .016), (-.29, .009), (.30, .014), (.35, .008), (.02, .007)): k.plank((1.5 + q, B + .0025, -6.7 + q), (.95 + q + k.r(-.03, .03), B + .0025, -4.1 + k.r(-.4, .2)), w, .003, 'honey', seg=5, bev=.001, warp=.035, taper=.4)
    # powder shelf, aft bulkhead: lead-lined tray, damp sacking over it, a very clear sign
    c = V(-.35, B, A + .28)
    for x in (-1.0, 1.0): k.plank(c + V(x, 0, .12), c + V(x, 1.42, .12), .12, .12, 'beam', up=Z, seg=2, bev=.03, bs=2)
    for y in (.32, .98): k.box(c + V(0, y, -.02), (2.15, .07, .52), 'honey', bev=.02, bs=2, seg=3); k.plank(c + V(-1.05, y + .11, .22), c + V(1.05, y + .11, .22), .13, .04, 'beam', up=Z, seg=2, bev=.015, bs=2)
    for x, y, q in ((-.74, .355, 1.), (-.30, .355, .96), (.20, .355, 1.02), (.70, .355, .94), (-.68, 1.015, .8), (-.30, 1.015, .84)): cask(k, c + V(x, y, -.05), .185 * q, .44 * q, 10, mat='red', hoop='brass', lid='honey', fine=False, bung=False)
    k.surf(lambda u, v: c + V(.12 + .85 * u, 1.06 + .16 * math.sin(math.pi * min(1, v * 1.5)) * (1 - .3 * math.sin(u * 9)) - max(0, v - .62) * .9, -.20 + .42 * min(1, v * 1.6) + .02 * math.sin(u * 14) * v), 12, 9, 'sack', .02, ulen=.85, vlen=.7)
    p = c + V(.0, 1.66, -.20); k.plank(p + V(-.62, .0, 0), p + V(.62, .03, 0), .26, .035, 'paper', up=Z, seg=3, bev=.012); k.lathe([(.03, 0), (.035, .02), (.012, .03)], p + V(-.44, -.02, .02), 'red', Z, 10); [k.plank(p + V(a, b, .022), p + V(a2, b2, .022), .028, .008, 'red', up=Z, seg=1, bev=.003, end='red') for a, b, a2, b2 in ((-.44, .0, -.44, .09), (-.52, -.085, -.36, .085), (-.20, .03, .10, .035), (.16, .035, .46, .045), (-.20, -.05, .22, -.04))]
    # planks, spars and iron on brackets, starboard side: what is left of the spare timber
    for z in (-7.9, -6.55): k.plank((3.62, B + 1.02, z), (3.05, B + 1.06, z), .11, .11, 'honey', seg=1, bev=.03, bs=2); k.plank((3.08, B + 1.05, z), (3.08, B + 1.28, z), .08, .08, 'honey', up=Z, seg=1, bev=.02, bs=2)
    k.plank((3.32, B + 1.14, -8.3), (3.34, B + 1.14, -6.1), .20, .055, 'plank', seg=4, bev=.016, warp=.012); k.lathe([(.05, 0), (.055, 1.1), (.045, 2.0)], (3.20, B + 1.22, -8.25), 'honey', Z, 10)
    # long tools and coils on the forward bulkhead, either side of the opening, biggest to smallest
    for i, (x, L) in enumerate(((1.98, 1.30), (2.22, 1.12), (2.44, .98), (2.64, .86))):
        p = V(x, B + 1.98, F - .06); k.lathe([(.013, 0), (.012, .10)], p + Z * .03, 'end', -Z, 6); k.lathe([(.020, 0), (.022, L * .5), (.019, L)], p + V(0, .04 - L, -.045), 'honey', n=9)
        q = p + V(0, .0 - L, -.045)
        if i == 0: k.box(q + Y * .03, (.13, .15, .14), 'iron', bev=.025, bs=2, end='iron', axis=1)
        elif i == 1: k.sweep([q + V(-.03, .06, 0), q + V(.07, .05, 0), q + V(.16, .0, 0), q + V(.20, -.05, 0)], rect(.09, .020, .004), 'iron', up=Z, end='iron', scale=[[.6, 1.4], [.8, 1.2], [1.1, .8], [1.4, .3]])
        elif i == 2: k.lathe([(.055, -.09), (.062, -.07), (.062, .07), (.055, .09)], q + Y * .05, 'plank', X, 12)
        else: k.poly([q + V(-.012, .10, 0), q + V(.012, .10, 0), q + V(.045, -.08, 0), q + V(-.045, -.08, 0)], Z, .016, 'iron', grain=Y, bev=.003)
    for x, y, r_, t in ((-2.05, 1.55, .20, .022), (-2.52, 1.40, .17, .018)): k.lathe([(.016, 0), (.014, .13)], (x, B + y + .16, F - .03), 'end', -Z, 7); coil(k, (x, B + y, F - .055), r_, t, 3, 2, axis=(0, 0, -1), tail=False)
    # tar corner, port side behind the stairs: buckets, brushes, everything within a metre is black
    for x, z, q in ((-3.05, -8.05, 1.), (-2.68, -8.22, .85)): p = V(x, B, z); k.lathe([(.15 * q, 0), (.19 * q, .30 * q), (.17 * q, .30 * q), (.15 * q, .22 * q), (0, .215 * q)], p, ('plank', 'tar')[q < 1], n=14); k.hoop(p + Y * .07, .163 * q, .035, .01, 'iron', n=14); k.hoop(p + Y * .23 * q, .183 * q, .035, .01, 'iron', n=14); k.sweep([p + V(math.cos(a) * .18 * q, .28 * q + math.sin(a) * .16, .02) for a in np.linspace(0, math.pi, 9)], ring(.009, 6), 'rope', up=Z)
    p = V(-3.05, B + .20, -8.05); k.plank(p + V(.03, 0, .02), p + V(.10, .52, .10), .035, .025, 'honey', up=Z, seg=2, bev=.008); k.lathe([(.012, 0), (.26, .003), (.30, .004), (.20, .008), (0, .008)], (-2.95, B, -7.75), 'coal', n=14)
    cask(k, (-3.05, B, -4.35), .33, .82, 12, mat='tar', fine=False, bung=False); coil(k, (-3.05, B + .83, -4.35), .20, .028, 3, 2, 'ropebig'); sack(k, (2.9, B, -4.05), .24, .44)
BERTH = dict(HOLD, **{'stripe': (1, 90), 'clothred': (1, 90), 'clothteal': (1, 70), 'navy': (1, 60), 'leather': (1, 40), 'leatherdark': (1, 40), 'white': (1, 40), 'paintblue': (1, 40), 'paintyellow': (1, 30), 'tin': (1, 36), 'copper': (1, 30), 'china': (1, 30), 'wax': (1, 20), 'glass': (1, 80), 'bookr': (1, 26), 'bookg': (1, 26), 'bookb': (1, 26), 'bottle': (1, 26), 'bottleb': (1, 26), 'ink': (1, 20), 'steel': (1, 30), 'rug': (1, 100), 'plank': (3, 170), 'tar': (2, 160), 'coal': (1, 30), 'honey': (2, 130)})
def hammock(k, a, b, mat, w=.72, drop=.46, tuck=None, blanket=None, seed=0.):
    """canvas slung between two hooks, with a body-shaped hollow"""
    a, b = V(*a), V(*b); d = unit(b - a); s = unit(np.cross(Y, d)); ph = seed
    f = lambda u, v: a + (b - a) * (.15 + .70 * u) + s * ((v - .5) * w * (.45 + .55 * math.sin(math.pi * u) ** .5)) - Y * (drop * math.sin(math.pi * (.15 + .70 * u)) ** .8 - .21 * abs(2 * v - 1) ** 2.2 * (.5 + .5 * math.sin(math.pi * u))) + Y * (.012 * math.sin(u * 17 + v * 5 + ph) + .022 * math.sin(v * 26 + ph) * abs(2 * u - 1) ** 1.6)
    k.surf(f, 18, 10, mat, .022, ulen=1.7, vlen=.9)
    for e, u in ((a, 0.), (b, 1.)):
        [k.rope([e, f(u, v)], .008, n=5) for v in (0, .17, .33, .5, .67, .83, 1)]; k.torus(e, .035, .011, 'iron', d, 10, 5)
    if blanket: k.surf(lambda u, v: f(.38 + .55 * u, .06 + .88 * v) + Y * (.045 + .02 * math.sin(u * 13 + ph) * math.sin(v * 7)) , 12, 9, blanket, .03, ulen=1., vlen=.8)
    return f
def seachest(k, c, size, mat='honey', yaw=0., lid=0., band='iron'):
    """hand-made chest with rope beckets; lid = how far open"""
    c = V(*c); w, h, d = size; R = lambda x, y, z: c + V(x * math.cos(yaw) + z * math.sin(yaw), y, -x * math.sin(yaw) + z * math.cos(yaw)); up = unit(R(0, 0, 1) - R(0, 0, 0)); t = .035
    for i in range(2):
        y = h * .82 * (i + .5) / 2 + .02; [k.plank(R(-w / 2, y, q * (d / 2 - t / 2)), R(w / 2, y, q * (d / 2 - t / 2)), h * .80 / 2, t, mat, up=up, seg=2, bev=.012, bs=2) for q in (-1, 1)]; [k.plank(R(q * (w / 2 - t / 2), y, -d / 2 + t), R(q * (w / 2 - t / 2), y, d / 2 - t), h * .80 / 2, t, mat, up=unit(R(1, 0, 0) - R(0, 0, 0)), seg=1, bev=.012, bs=2) for q in (-1, 1)]
    k.plank(R(-w / 2 + t, .03, 0), R(w / 2 - t, .03, 0), d - 2 * t, .04, mat, seg=1); o = V(0, h * .84, -d / 2 + .01); ca, sa = math.cos(lid), math.sin(lid); L = lambda x, y, z: R(x, o[1] + y * ca + z * sa, o[2] - y * sa + z * ca)
    k.plank(L(-w / 2 - .02, .025, d / 2), L(w / 2 + .02, .025, d / 2), d + .04, .05, mat, up=unit(L(0, 1, 0) - L(0, 0, 0)), seg=2, bev=.02, bs=2)
    for x in (-w * .32, w * .32): k.plank(R(x, .03, d / 2 + .004), R(x, h * .80, d / 2 + .004), .045, .012, band, up=up, seg=1, bev=.003, end=band); k.plank(L(x, .055, .0), L(x, .055, d + .02), .045, .012, band, up=unit(L(0, 1, 0) - L(0, 0, 0)), seg=1, bev=.003, end=band)
    for q in (-1, 1): k.torus(R(q * (w / 2 + .02), h * .52, 0), .055, .013, 'rope', up, 12, 6)
    return R
def berth(k):
    """where Oda, Pip and Doc sleep. Each corner is one person: Doc aft to port, Pip forward of him, Oda all of starboard."""
    A, F, B = 6.62, 11.0, -2.8; half = lambda z: ip(z, [(6.7, 3.0), (11., 1.8)]); sp = below(k, A, F, half, 1.05, True); bulkhead(k, A, 3.98, 1.5, posts=(2.45,))
    k.wall((-2.6, B, F + .10), X, Y, 5.2, 2.75, 'tar', .36, .07, vert=False, nails=0, seg=3)
    k.floor(-3.9, 3.9, A, F + .2, -.062, 'plank', .42, .035, nails=False, seg=1, gap=.004, bev=.006, clip=lambda x: (A, max([A + .2] + [z for z in np.linspace(A, F + .2, 40) if hw(z, -.1) - .15 > abs(x)])))
    for z in np.arange(7.25, 11, 1.05): w = hw(z, -.2) - .2; k.plank((-w, -.21, z), (w, -.21, z), .22, .22, 'beam', seg=4, bev=.035, bs=2, warp=.012)
    # locker across the bow: the common table, a card game stopped mid hand
    c = V(0, B, 10.68); k.box(c + V(0, .225, .03), (3.5, .45, .55), 'honey', bev=.02, bs=2, seg=4, axis=0); k.box(c + Y * .475, (3.6, .06, .68), 'plank', bev=.022, bs=2, seg=4); [k.box(c + V(x, .24, -.26), (.80, .32, .03), 'plank', bev=.015, bs=2) for x in (-1.15, 0, 1.15)]; [k.torus(c + V(x, .34, -.29), .035, .009, 'rope', Z, 10, 5) for x in (-1.15, 0, 1.15)]
    for i, (x, z, a) in enumerate(((-.30, -.10, .3), (-.22, -.09, .5), (-.14, -.10, .8), (.22, .06, -.2), (.30, .05, .1), (.38, .07, .35), (0, .02, 1.1), (.03, .03, .7), (.55, -.16, 2.))): u = V(math.cos(a), 0, math.sin(a)); k.plank(c + V(x, .509 + .0025 * i, z) - u * .045, c + V(x, .509 + .0025 * i, z) + u * .045, .062, .002, 'white' if i % 3 else 'clothred', seg=1, bev=.0005, end='white', warp=0)
    mug(k, c + V(-.62, .505, .05), 'tin', .045, .10); mug(k, c + V(.75, .505, .10), 'china', .042, .085); mug(k, c + V(-.05, .505, .20), 'paintblue', .045, .10); [k.lathe([(0, 0), (.018, .001), (.017, .005), (0, .006)], c + V(x, .505, z), 'copper', n=9) for x, z in ((.10, -.12), (.13, -.10), (.12, -.16), (-.48, -.02))]
    # ---- Doc, aft port: everything square. Bed made. Bag of remedies. Nineteen strokes on the post, in fives, and then no more
    f = hammock(k, (-2.62, -1.02, 6.86), (-2.50, -1.02, 8.72), 'linen', .66, .42); k.surf(lambda u, v: f(.70 + .20 * u, .14 + .72 * v) + Y * .05, 6, 6, 'navy', .05, ulen=.3, vlen=.5); k.box(f(.13, .5) + Y * .07, (.40, .09, .22), 'white', bev=.04, bs=3, end='white')
    R = seachest(k, (-2.62, B, 7.42), (.50, .46, .78), 'plank', math.pi / 2, band='brass'); q = V(-2.62, B + .435, 7.30); [k.box(q + V(0, .02 + i * .045, 0), (.17 - .01 * i, .042, .24 - .012 * i), m, bev=.006, end='paper', axis=2) for i, m in enumerate(('bookb', 'bookg', 'leather'))]; candle(k, q + V(.02, .135, 0), .05, lit=False); k.box(q + V(.02, .008, .34), (.16, .014, .22), 'paper', bev=.002, axis=2); k.rope([q + V(-.07, .018, .34), q + V(.11, .018, .34)], .004, 'red', 5)
    p = V(-1.03, B + 1.42, A + .145)
    for g in range(4):
        o = p + V(-.0, -.17 * g, 0); m = 4 if g < 3 else 4; [k.plank(o + V(-.045 + i * .026, -.05 + .004 * (i % 2), 0), o + V(-.042 + i * .026, .055, 0), .008, .006, 'paper', up=Z, seg=1, bev=.002, end='paper', warp=0) for i in range(m)]
        if g < 3: k.plank(o + V(-.06, -.04, .003), o + V(.05, .045, .003), .008, .006, 'paper', up=Z, seg=1, bev=.002, end='paper', warp=0)
    # ---- Pip, forward port: hung too high, blanket on the floor, a shelf of gulls that improve from left to right
    f = hammock(k, (-2.38, -.86, 8.95), (-1.92, -.86, 10.42), 'sack', .66, .38, seed=2.); k.surf(lambda u, v: V(-2.05 + .42 * u + .08 * math.sin(v * 6), B + .02 + .07 * abs(math.sin(u * 5 + v * 3)) * math.sin(math.pi * v), 8.95 + .55 * v + .05 * math.sin(u * 8)), 10, 10, 'stripe', .03, ulen=.5, vlen=.6)
    f2 = f; [k.surf(lambda u, v, a=a: f2(.62 + .1 * u, .5) + V(.22 + .10 * v + .02 * math.sin(u * 4), .10 - .42 * u, -.1 + .08 * v), 7, 5, 'clothred', .02, ulen=.4, vlen=.14) for a in (0,)]
    seachest(k, (-2.16, B, 9.75), (.46, .40, .62), 'honey', math.pi / 2 - .22, lid=.9); [k.lathe([(.05, 0), (.075, .03), (.075, .12), (.05, .15)], (-2.12 + .03 * i, B + .28, 9.58 + .11 * i), m, unit(V(.3, .1, 1)), 10, squash=.7) for i, m in enumerate(('stripe', 'clothteal', 'white'))]
    z0, z1 = 8.98, 10.05; o = lambda z: V(-half(z) - .06, B + 1.48, z); k.plank(o(z0) + V(.02, 0, 0), o(z1) + V(.02, 0, 0), .20, .035, 'honey', seg=2, bev=.012, bs=2)
    for i in range(5):
        q = o(z0 + .12 + i * .20) + V(.03, .02, 0); g = .55 + .11 * i; k.lathe([(.02 * g, 0), (.012 * g, .05 * g)], q, 'end', n=6); k.lathe([(.004, -.11), (.022, -.09), (.045, -.03), (.047, .02), (.030, .075), (.027, .10), (.020, .125), (.004, .165)], q + Y * .09 * g, 'end' if i < 4 else 'white', unit(V(.15 + .1 * i, .28, 1)), [5, 6, 8, 10, 12][i], squash=.85)
        for s in (-1, 1): k.poly([q + Y * .10 * g + V(s * a * g, b * g, d * g) for a, b, d in ((.03, .01, .04), (.13, .05 + .01 * i, .01), (.15, .05 + .01 * i, -.05), (.03, 0, -.05))], (0, 1, .1), .010, 'end' if i < 4 else 'white', bev=.003)
    q = V(-half(8.86) + .02, B + 1.12, 8.86); [k.box(q + V(.02 + .02 * i, -.05 * i, .05 * (i % 2)), (.05, .14, .10), 'end', bev=.02, bs=2) for i in range(5)]; k.rope([q + V(0, .16, 0), q + V(.03, .05, .02), q + V(.09, -.24, .03)], .010)   # cork float belt, hung where he hopes nobody asks
    # ---- Oda, all of starboard: bench, vice, tools in size order, pegs by the jar, and a model of a raft with four places
    c = V(2.42, B, 8.0); k.box(c + V(0, .80, 0), (.74, .09, 1.95), 'honey', bev=.025, bs=2, seg=3); k.box(c + V(-.33, .70, 0), (.05, .14, 1.85), 'plank', bev=.015, bs=2, seg=2)
    for z in (-.85, .85): [k.plank(c + V(x, 0, z), c + V(x, .77, z), .11, .11, 'beam', up=Z, seg=2, bev=.03, bs=2) for x in (-.28, .28)]; k.plank(c + V(-.26, .22, z), c + V(.26, .22, z), .10, .06, 'beam', seg=1, bev=.02)
    k.box(c + V(0, .28, 0), (.56, .04, 1.72), 'plank', bev=.012, seg=2); [k.plank(c + V(-.15 + .10 * i, .325 + .0 * i, -.75), c + V(-.15 + .10 * i, .33, .10 + .12 * i), .09, .045, 'honey', seg=2, bev=.01) for i in range(4)]
    v_ = c + V(-.40, .74, -.62); k.box(v_, (.10, .20, .26), 'beam', bev=.025, bs=2, axis=1); k.lathe([(.022, 0), (.022, .16), (.035, .165), (.035, .19)], v_ + V(-.04, -.01, 0), 'iron', -X, 10); k.lathe([(.010, 0), (.010, .24)], v_ + V(-.215, .10, 0), 'iron', unit(V(0, -1, .12)), 8)
    for i in range(6): z = c[2] - .55 + i * .17; L = .34 - .04 * i; x = half(z) + .02; k.plank((x, B + 1.50, z), (x, B + 1.50 - .13, z), .032, .032, 'end', up=X, seg=1, bev=.01, bs=2); k.plank((x, B + 1.37, z), (x, B + 1.37 - L * .75, z), .030 - .003 * i, .010, 'steel', up=X, seg=1, bev=.002, end='steel')
    k.sweep([(half(z) + .06, B + 1.40, z) for z in (7.36, 7.9, 8.42)], rect(.07, .03, .008), 'leather', up=X, end='leather')
    j_ = c + V(.12, .845, .72); k.lathe([(.065, 0), (.07, .02), (.07, .14), (.062, .15), (.058, .14), (.058, .06), (0, .05)], j_, 'china', n=14); [k.lathe([(.011, 0), (.010, .10), (.006, .11)], j_ + V(k.r(-.03, .03), .05, k.r(-.03, .03)), 'end', unit(V(k.r(-.3, .3), 1, k.r(-.3, .3))), 7) for _ in range(8)]
    r_ = c + V(-.05, .845, .22); [k.lathe([(.020, 0), (.022, .16), (.019, .33)], r_ + V(-.165, .022, -.13 + i * .044), 'plank', X, 9) for i in range(7)]; [k.lathe([(.012, -.15), (.012, .15)], r_ + V(x, .052, 0), 'honey', Z, 8) for x in (-.10, .10)]; [k.rope([r_ + V(x + .014 * math.cos(a), .038 + .02 * math.sin(a), -.13 + i * .044) for a in np.linspace(0, TAU, 7)], .003, n=4) for x in (-.10, .10) for i in range(7)]
    for x, z, m in ((-.05, -.05, 'clothred'), (.05, -.04, 'end'), (-.04, .06, 'end'), (.24, .13, 'end')): k.lathe([(.011, 0), (.012, .045), (.008, .05), (.014, .06), (.013, .078), (0, .085)], r_ + V(x, .045 if x < .2 else 0, z), m, n=9)   # three pegs aboard, one set down beside it
    k.lathe([(.0, 0), (.03, .004), (.05, .002), (.0, .006)], c + V(-.12, .845, -.15), 'end', n=9); [k.lathe([(.013, 0), (.016, .004), (.012, .007)], c + V(k.r(-.3, .1), .845, k.r(-.45, .0)), 'end', unit(V(k.r(-.4, .4), 1, k.r(-.4, .4))), 6) for _ in range(9)]
    p = c + V(.08, .845, -.62); k.box(p + V(0, .03, 0), (.075, .055, .26), 'plank', bev=.015, bs=2); k.box(p + V(0, .075, -.03), (.03, .06, .05), 'end', bev=.01, bs=2); k.plank(p + V(0, .05, .03), p + V(0, .11, -.01), .05, .008, 'steel', seg=1, bev=.001, end='steel')   # smoothing plane
    # her own hammock is lashed up tight in its nettings, because the day started hours ago
    a, b = V(2.42, -.86, 9.06), V(1.96, -.86, 10.42); d = unit(b - a); sg = lambda q: -Y * .15 * math.sin(math.pi * min(1, max(0, q / 1.43))); k.lathe([(.025, 0), (.055, .09), (.085, .20), (.10, .34), (.098, .42), (.112, .58), (.110, .74), (.118, .84), (.104, .97), (.106, 1.06), (.080, 1.20), (.05, 1.34), (.022, 1.43)], a, 'sack', d, 16, squash=.86, bend=sg)
    for x, r_ in ((.24, .092), (.41, .100), (.60, .113), (.79, .113), (.98, .106), (1.17, .088)): k.torus(a + d * x + sg(x), r_ + .004, .010, 'rope', unit(d + Y * k.r(-.12, .12)), 14, 5, squash=.9)
    [k.rope([e + V(0, 0, 0), e + V(0, .34, .02)], .012) for e in (a, b)]
    R = seachest(k, (2.26, B, 9.72), (.66, .46, .46), 'beam', math.pi / 2 + .30); q = V(2.24, B + .43, 9.72); k.box(q + V(0, .05, 0), (.26, .10, .34), 'clothteal', bev=.035, bs=3, end='clothteal'); k.lathe([(.055, 0), (.06, .02), (.05, .11), (.045, .11), (.04, .03), (0, .03)], q + V(.02, .10, .02), 'tin', n=12)
    # rag rug between them, and boots: two pairs lined up, one pair not
    k.surf(lambda u, v: V(-.55 + 1.1 * v + .02 * math.sin(u * 8), B + .005 + .004 * math.sin(u * 13 + v * 5), 7.9 + 1.45 * u), 8, 6, 'rug', .012, ulen=1.45, vlen=1.1)
    for x, z, a in ((-2.12, 7.20, 0), (-2.12, 7.34, 0), (-1.62, 9.62, .9), (-1.45, 9.95, 2.3), (1.83, 9.42, -.2), (1.86, 9.58, -.2)): u = V(math.cos(a), 0, math.sin(a)) * (1 if x < 0 else -1); o = V(x, B, z); k.lathe([(.045, 0), (.05, .10), (.055, .24), (.045, .24), (.038, .12), (0, .1)], o, 'leatherdark', n=10); k.lathe([(.045, -.03), (.052, .06), (.048, .13), (.02, .17)], o + Y * .042, 'leatherdark', u, 10, squash=.85, up=Y); k.box(o + u * .05 + Y * .010, (.24, .02, .09), 'ink', rot=-math.atan2(u[2], u[0]), bev=.006)

STAIR = {'deck': (3, 200), 'plank': (2, 170), 'beam': (2, 150), 'trim': (2, 130), 'iron': (1, 70), 'end': (1, 80), 'rope': (1, 60)}
def stairs_stern(k):
    a, b, w = V(3.2, 0, -5.2), V(3.2, 2.8, -9.0), 1.3; n = 11; ry, rz = 2.8 / n, 3.8 / n; d = unit(b - a); nr = unit(V(0, 3.8, 2.8))
    for i in range(n): c = V(3.2, (i + .5) * ry, -5.2 - (i + .5) * rz); k.plank(c + V(-w / 2 + .04, -.035, 0), c + V(w / 2 - .04, -.035, 0), rz * 1.12, .07, 'deck', seg=3, bev=.022, bs=2, warp=.007, taper=.02); k.plank(c + V(-w / 2 + .06, -.05 - ry / 2, -rz * .46), c + V(w / 2 - .06, -.05 - ry / 2, -rz * .46), ry * .92, .035, 'plank', up=Z, seg=2, bev=.01); [k.nail(c + V(x, .001, z), Y, .015, h=.25) for x in (-.55, .55) for z in (-.08, .08)]
    for s in (-1, 1): k.plank(a + V(s * w / 2, .02, .20) - d * .0 + Y * .0, b + V(s * w / 2, -.10, .04), .40, .085, 'beam', up=X, seg=4, bev=.03, bs=2, warp=.01)
    x = 3.2 - w / 2; post = [(V(x, 0, -5.02), 1.12), (V(x, 2.55, -8.86), 1.15)]
    k.plank(post[0][0], post[0][0] + Y * 1.12, .19, .19, 'beam', up=Z, seg=2, bev=.04, bs=2); k.lathe([(.12, 0), (.13, .02), (.06, .05), (.095, .10), (.10, .14), (.07, .19), (0, .21)], post[0][0] + Y * 1.10, 'trim', n=14)
    r0, r1 = V(x, .96, -5.06), V(x, 2.8 + .86, -8.95); t = np.linspace(0, 1, 10); k.sweep([r0 + (r1 - r0) * q - Y * .07 * math.sin(math.pi * q) for q in t], rect(.17, .11, .035, 3), 'trim')
    for i in range(1, n): p = V(x, i * ry + .10, -5.2 - i * rz); q = i / n * .97 + .02; top = r0[1] + (r1[1] - r0[1]) * ((p[2] - r0[2]) / (r1[2] - r0[2])) - .07 * math.sin(math.pi * q); k.baluster(p, top - p[1] - .03, r=.055)
def stairs_hold(k, a=V(0, 0, 3.6), b=V(0, -2.8, .2), w=2.04):
    n = 10; g = 1 if a[2] > b[2] else -1; ry, rz = 2.8 / n, abs(a[2] - b[2]) / n; d = unit(b - a)
    for i in range(n): c = a + V(0, -(i + .5) * ry, -g * (i + .5) * rz); k.plank(c + V(-w / 2 + .03, -.04, 0), c + V(w / 2 - .03, -.04, 0), rz * .98, .08, 'deck', seg=3, bev=.024, bs=2, warp=.01, taper=.03); [k.nail(c + V(x, .001, z), Y, .016, h=.25) for x in (-w * .44, w * .44) for z in (-.07, .07)]
    for s in (-1, 1):
        k.plank(a + V(s * w / 2, -.16, g * .02), b + V(s * w / 2, .06, g * .02), .30, .09, 'beam', up=X, seg=4, bev=.03, bs=2, warp=.014)
        for q in (.18, .55, .9): p = a + (b - a) * q + V(s * w / 2, -.05, 0); k.plank(p, p + Y * .78, .07, .07, 'plank', up=Z, seg=1, bev=.02, bs=2); k.torus(p + Y * .74, .045, .014, 'rope', Y, 10, 6)
        pts = [a + (b - a) * q + V(s * w / 2, .70, 0) for q in (.18, .55, .9)]; P = np.concatenate([k.hang(pts[0], pts[1], .09, 9)[:-1], k.hang(pts[1], pts[2], .09, 9)]); k.rope(P, .022, 'rope', 8); k.rope([a + V(s * (w / 2 + .04), .01, g * .10), a + V(s * (w / 2 + .02), .22, -g * .25), pts[0]], .022, 'rope', 8)
def stairs_aft(k): stairs_hold(k, V(-2.1, 0, -7.6), V(-2.1, -2.8, -4.9), 1.46)

def net(k):
    a, b = V(0, -.02, 3.58), V(0, -2.78, .22); w = 2.0; nu, nv = 11, 8; nr = unit(np.cross(X, b - a)); nr = nr if nr[1] > 0 else -nr
    f = lambda u, v: a + (b - a) * u + X * ((v - .5) * w * (1 - .10 * math.sin(math.pi * u)) + .02 * math.sin(u * 13 + v * 4)) - nr * (.10 * math.sin(math.pi * u) - .02 * math.sin(v * 9 + u * 17))
    for j in range(nv): v = j / (nv - 1); k.rope([f(u, v) for u in np.linspace(0, 1, 34)], .026 if j in (0, nv - 1) else .02, n=7)
    for i in range(1, nu + 1):
        u = i / (nu + .4); k.rope([f(u + .008 * math.sin(v * 14), v) + nr * .012 for v in np.linspace(0, 1, 19)], .02, n=7)
        for j in range(nv): p = f(u, j / (nv - 1)); k.torus(p + nr * .008, .026, .014, 'rope', unit(X + nr * .3 + (b - a) * .15), 8, 5)
    k.plank(a + V(-w / 2 - .12, .0 - .10, .05), a + V(w / 2 + .12, -.10, .05), .16, .16, 'beam', seg=2, bev=.04, bs=2)
    for j in range(nv): x = (j / (nv - 1) - .5) * w; [k.torus(a + V(x + q, -.10, .05), .105, .016, 'rope', X, 10, 5) for q in (-.03, .0, .03)]
    for s in (-1, 1): k.rope([f(1, (s + 1) / 2), f(1, (s + 1) / 2) + V(s * .06, .0, -.14), f(1, (s + 1) / 2) + V(s * .2, -.0, -.22)], .024, n=7)

MAST = {'sail': (3, 300), 'honey': (3, 170), 'plank': (2, 130), 'beam': (1, 100), 'trim': (1, 80), 'iron': (1, 70), 'end': (1, 60), 'rope': (1, 50), 'ropebig': (1, 70), 'sailred': (1, 90), 'brass': (1, 30)}
def mast(k):
    R = lambda y: .32 * (1 - .035 * max(0, y)) if y > .3 else .32 + .03 * (1 - y / .3); bend = lambda y: V(.05 * math.sin(y * .35), 0, -.06 * (y / 11) ** 2)
    k.lathe([(R(y), y) for y in (0, .15, .3, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 10.8)] + [(.13, 10.95), (0, 11.0)], (0, 0, 0), 'honey', n=20, bend=bend, end='end')
    for y in (.55, 1.25, 3.1, 6.2, 8.4): k.hoop(V(0, y, 0) + bend(y), R(y) + .012, .11, .022, 'iron', n=20)
    for y0, m in ((1.55, 5), (3.35, 6), (7.0, 5)): [k.torus(V(0, y0 + i * .062, 0) + bend(y0), R(y0) + .018, .034, 'ropebig', n=18, m=6) for i in range(m)]
    # yard, tilted a little, and the torn sail
    yb = V(0, 9.55, .34); tilt = .07; yd = unit(V(1, tilt, 0)); L = 3.75; k.lathe([(.06, 0), (.09, .1), (.13, 1.6), (.17, L), (.13, 2 * L - 1.6), (.09, 2 * L - .1), (.06, 2 * L)], yb - yd * L, 'plank', yd, 12); [k.torus(yb + yd * x, .20, .03, 'ropebig', yd, 12, 6) for x in (-.18, -.12, .12, .18)]; [k.rope([yb + yd * (s * .1), V(0, 9.55, 0) + V(-s * .28, .05, -.12)], .03, 'ropebig') for s in (-1, 1)]
    np_ = 9; w = 6.3 / np_; tear = [2.3, 3.25, 2.7, 3.5, 1.35, 2.9, 3.55, 2.55, 1.9]
    prof = lambda x: 1 - .10 * (x / 3.15) ** 2
    for i in range(np_):
        x0 = -3.15 + i * w; L0 = tear[i]; ph = k.r(0, 6)
        def f(u, v, x0=x0, L0=L0, ph=ph, i=i):
            x = x0 + w * (.004 + .992 * v); l = L0 * (1 + .16 * math.sin(v * 7 + ph) + .10 * math.sin(v * 17 + ph)); s = u * l; belly = .75 * math.sin(min(1, s / 3.9) * 2.5) * (1 - .5 * (x / 3.3) ** 2); q = max(0, s - 1.1) / 2.5; return V(x * (1 - .05 * s / 3) + .12 * q * math.sin(ph + s * 1.3) * (v - .5 + math.sin(ph)), 9.55 + tilt * x - .16 - s, .40 + belly + .22 * q * math.sin(ph * 2 + s * 1.7 + v * 1.5) + .012 * math.sin(v * math.pi * 2))
        k.surf(f, 14, 5, 'sail', .02, ulen=L0, vlen=w)
        k.torus(V(x0 + w / 2, 9.55 + tilt * (x0 + w / 2) - .05, .36), .17, .016, 'rope', X, 12, 5)
    p = V(1.75, 8.35, 0); 
    k.surf(lambda u, v: V(1.45 + .62 * v + .04 * u, 9.05 - .62 * u, .425 + .75 * math.sin(min(1, (.5 + .62 * u) / 3.9) * 2.5) * (1 - .5 * ((1.45 + .6 * v) / 3.3) ** 2) + .03), 5, 5, 'sailred', .016, ulen=.6, vlen=.6)
    for i in range(12): x = -2.9 + i * .53; s = .95; z = .40 + .75 * math.sin(s / 3.9 * 2.5) * (1 - .5 * (x / 3.3) ** 2); q = V(x, 9.39 + tilt * x - s, z); k.rope([q + V(0, .0, .015), q + V(.02, -.08, .07), q + V(-.01, -.30, .05)], .011, n=5)
    for s in (-1, 1): e = yb + yd * s * (L - .15); k.rope(k.hang(e, V(0, 10.75, -.06), .08), .02); k.rope(k.hang(e, V(s * .3, 5.35, .1) + V(s * .7, 0, 0), .25, 12), .018)
    k.lathe([(.05, 0), (.10, .04), (.10, .10), (.05, .15), (0, .16)], V(0, 10.96, 0) + bend(11), 'brass', n=12)
    k.surf(lambda u, v: V(.05 + 1.5 * u, 10.9 + .05 * u - (.5 - .5 * u) * v + .10 * math.sin(u * 6), -.06 + .16 * math.sin(u * 7 + v)), 14, 4, 'sailred', .014, ulen=1.5, vlen=.5)
NEST = V(0, 4.6, .12)
def nest(k):
    """third object: the game hides it when the mast lands"""
    # crow's nest, floor at Pip's perch (4.6), open to the front
    N = V(0, 4.6, .12); r = .98
    for i in range(7): x = -r + 2 * r * (i + .5) / 7; L = math.sqrt(max(.05, r * r - x * x)); k.plank(N + V(x, -.035, -L), N + V(x, -.035, L), 2 * r / 7 * .96, .07, 'plank', seg=2, bev=.018, bs=2) if abs(x) > .33 else [k.plank(N + V(x, -.035, s * .22 - (.12 if s < 0 else .12)), N + V(x, -.035, s * L), 2 * r / 7 * .96, .07, 'plank', seg=1, bev=.018, bs=2) for s in (-1, 1)]
    ga = .42; ang = np.linspace(math.pi / 2 + ga, math.pi * 2.5 - ga, 19)
    for a0, a1 in zip(ang[:-1], ang[1:]): a = (a0 + a1) / 2; d = V(math.cos(a), 0, math.sin(a)); k.plank(N + d * (r - .06) - Y * .05, N + d * (r + .06) + Y * (.66 + k.r(-.015, .015)), .285, .05, 'honey', up=d, seg=2, bev=.016, bs=2)
    arc = np.linspace(math.pi / 2 + ga - .06, math.pi * 2.5 - ga + .06, 26)
    for y, m, w, t, q in ((.02, 'iron', .07, .02, r + .0), (.44, 'iron', .06, .02, r + .072), (.70, 'trim', .10, .13, r + .055)): k.sweep([N + V(math.cos(a) * q, y, math.sin(a) * q) for a in arc], rect(t, w, .03 if m == 'trim' else .005, 2 if m == 'trim' else 1), m, end='end' if m == 'trim' else m)
    for i in range(6): a = TAU * (i + .5) / 6; d = V(math.cos(a), 0, math.sin(a)); k.plank(V(0, 3.85, 0) + d * .28, N + d * .82 - Y * .08, .11, .12, 'beam', up=np.cross(d, Y), seg=1, bev=.03, bs=2)
    p = N + V(-.98, .62, -.42); k.rope([p, p + V(.0, .03, .45)], .008); k.surf(lambda u, v: N + V(-.55 + .55 * v + .03 * math.sin(u * 7), .03 + .035 * math.sin(v * math.pi) * (1 + .5 * math.sin(u * 9)), -.80 + .62 * u), 8, 6, 'sailred', .035, ulen=.6, vlen=.5); [k.lathe([(.0, -.30), (.045, -.28), (.055, -.22), (.04, -.12), (.045, 0)], p + V(-.04, .0, z), m, unit(V(.05, 1, .1)), 10, squash=.45) for z, m in ((.12, 'sailred'), (.30, 'sail'))]
def shrouds(k):
    """second object in the mast file: standing rigging to the rails and nest. Hidden when the mast falls."""
    N = NEST
    # topmast shrouds down to the nest rim: these travel with the mast when it falls
    for s in (-1, 1):
        ends = [N + V(s * math.cos(a) * 1.02, .68, math.sin(a) * 1.02 - .0) for a in (-.75, -.25, .25)]; top = V(s * .14, 8.55, 0); [k.rope([top, e], .02) for e in ends]
        for q in np.linspace(.22, .95, 8): P = [top + (e - top) * q for e in ends]; k.rope([P[0], P[1] - Y * .02, P[2]], .013, n=5)
    for s in (-1, 1):
        top = V(s * .24, 7.6, -.02); ends = [V(s * 4.10, 1.02, z) for z in (-1.5, -.9, -.3)]
        for e in ends: P = k.hang(top, e, .10, 9); k.rope(P, .034, 'ropebig', 7); k.lathe([(.04, -.05), (.085, -.02), (.085, .03), (.04, .06)], e + V(-s * .03, .08, 0), 'beam', unit(top - e), 10)
        for q in np.linspace(.30, .965, 13):
            P = []
            for e in ends: h = k.hang(top, e, .10, 40); P.append(h[int(q * 39)])
            A = [P[0] + (P[0] - P[1]) * .08] + [P[0], (P[0] + P[1]) / 2 - Y * .025, P[1], (P[1] + P[2]) / 2 - Y * .025, P[2]] + [P[2] + (P[2] - P[1]) * .08]; k.rope(A, .017, n=6); [k.torus(p, .036, .012, 'rope', unit(top - ends[1]), 8, 5) for p in P]
def stump(k):
    k.lathe([(.35, 0), (.335, .15), (.32, .30), (.32, .74), (.27, .78)], (0, 0, 0), 'honey', n=20, end='end'); k.hoop((0, .5, 0), .334, .11, .022, 'iron', n=20); [k.torus((0, .20 + i * .062, 0), .345, .034, 'ropebig', n=18, m=6) for i in range(3)]
    for ring_, (r, n, h0, h1) in enumerate(((.265, 15, .45, 1.05), (.17, 9, .3, .85), (.06, 4, .35, .7))):
        for i in range(n):
            a = TAU * (i + k.r(-.3, .3)) / n + ring_; d = V(math.cos(a), 0, math.sin(a)); h = .6 + (h1 - h0) * k.r(.15, 1) * (.55 + .45 * math.sin(a + 1)) + .05; p = d * r + Y * .64; tip = p + V(d[0] * k.r(-.03, .10), h * k.r(.6, 1.), d[2] * k.r(-.03, .10) + k.r(-.05, .05))
            x = np.linspace(0, 1, 5); k.sweep([p + (tip - p) * q + d * .02 * math.sin(q * 5 + i) for q in x], rect(TAU * r / n * 1.25, .075, .014), 'honey', up=d, end='end', scale=np.array([[1, 1], [1, .95], [k.r(.7, .95), .8], [k.r(.4, .6), .5], [.06, .12]]))
    for i in range(3): a = k.r(0, 6); d = V(math.cos(a), 0, math.sin(a)); k.plank(d * .30 + Y * .74, d * .52 + Y * (.40 + .2 * k.r()), .06, .025, 'honey', up=Y, seg=2, bev=.006, taper=.3)
