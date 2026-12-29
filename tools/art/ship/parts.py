"""Shared small things: barrels, lanterns, bottles, books, sacks... used by the set pieces and the props."""
import math, numpy as np
from kit import *

def bulge(r, h, b=.14, n=9):
    return [(r * (1 - b * (2 * t - 1) ** 2), h * t) for t in np.linspace(0, 1, n)]
def cask(k, c, r, h, staves=14, mat='plank', hoop='iron', lid='honey', b=.16, hoops=(.07, .27, .73, .93), stripe=None, bung=True, fine=True, tint=None, lids=(.045, .955)):
    """stave-built barrel standing on c"""
    c = np.asarray(c, float); R = lambda t: r * (1 - b * (2 * t - 1) ** 2); n = 9 if fine else 5; t_ = max(.02, r * .09)
    ws = np.array([k.r(.84, 1.16) for _ in range(staves)]); ws *= TAU / ws.sum(); a = 0; cor = r * (1 / math.cos(ws.max() / 2) - 1)   # how far stave corners stand proud: hoops clear them
    for w in ws:
        m = a + w / 2; a += w; d = V(math.cos(m), 0, math.sin(m)); t = np.linspace(0, 1, n); o = k.r(-.004, .004); e0, e1 = k.r(0, .012), k.r(0, .012)
        p = np.array([c + d * (R(x) - t_ / 2 + o) + V(0, h * x + (e0 if x == 0 else -e1 if x == 1 else 0), 0) for x in t])
        k.sweep(p, rect(2 * r * math.tan(w / 2) * .985, t_, t_ * .3, 2 if fine else 1), mat, up=d, scale=np.array([[R(x) / r, 1] for x in t]), end='end', tint=tint)
        for t0, m_ in stripe or ():   # paint goes on stave by stave, so it follows them
            tt = np.linspace(t0 - .05 + k.r(-.004, .004), t0 + .05 + k.r(-.004, .004), 3); k.sweep(np.array([c + d * (R(x) + o - .002) + V(0, h * x, 0) for x in tt]), rect(2 * r * math.tan(w / 2) * .95, .010, .003), m_, up=d, scale=np.array([[R(x) / r, 1] for x in tt]), end=m_)
    for t in lids:
        y = c[1] + h * t; q = R(t) - t_ * .8; nb = 5 if fine else 4; sgn = 1 if t > .5 else -1
        for i in range(nb):
            x0, x1 = -q + 2 * q * i / nb, -q + 2 * q * (i + 1) / nb; xm = (x0 + x1) / 2; L = math.sqrt(max(.0001, q * q - max(abs(x0), abs(x1)) ** 2)) + q * .08; L = min(L, math.sqrt(max(1e-4, q * q - xm * xm)))
            k.plank(c + V(xm, h * t, -L), c + V(xm, h * t, L), (x1 - x0) * .97, .03, lid, bev=.006, warp=.001, seg=1, tint=tint)
        k.lathe([(q * 1.0, -.012), (q * 1.0, .012)], c + V(0, h * t - sgn * .012, 0), lid, n=20)
    for t in hoops:
        w = h * .055 if fine else h * .06; s0 = R(t) + max(.004, cor); path = k._circ(c + V(0, h * t, 0), s0 + .004, (0, 1, 0), 28 if fine else 16, 1.); k.sweep(path, rect(.012, w, .004), hoop, up=(0, 1, 0), closed=True)
        if fine: d = V(math.cos(t * 9), 0, math.sin(t * 9)); s = V(-d[2], 0, d[0]); [k.nail(c + d * (s0 + .009) + V(0, h * t, 0) + s * q, d, .011, hoop, h=.6) for q in (-.018, .018)]
    if bung: k.lathe([(.035, 0), (.03, .03), (.024, .034)], c + V(0, h * .5, R(.5) - .012), 'end', (0, 0, 1), 8)
def lantern(k, hook, s=1., glass='glass', body='iron', ring_=True, tint=None, sides=6):
    """hanging lantern, hook at the top; total height .46*s"""
    x, y, z = hook; Y = lambda q: V(x, y - q * s, z)
    if ring_: k.torus(Y(.035), .032 * s, .008 * s, body, (0, 0, 1), 12, 6, tint=tint)
    k.lathe([(.012*s, .10*s), (.03*s, .085*s), (.045*s, .06*s), (.05*s, .045*s), (.13*s, -.005*s), (.135*s, -.02*s), (.10*s, -.025*s)], Y(.165), body, n=sides * 2, tint=tint)
    k.lathe([(.082*s, 0), (.088*s, .105*s), (.082*s, .21*s)], Y(.405), glass, n=sides * 2, tint=1)
    k.lathe([(.115*s, 0), (.125*s, .01*s), (.125*s, .03*s), (.10*s, .045*s)], Y(.45), body, n=sides * 2, tint=tint)
    for i in range(sides):
        a = TAU * (i + .5) / sides; d = V(math.cos(a), 0, math.sin(a)) * .10 * s; k.plank(Y(.41) + d, Y(.19) + d, .014*s, .014*s, body, up=d, seg=1, bev=.003, end=body, warp=0, tint=tint)
    for q in (.255, .34): k.hoop(Y(q), .102*s, .010*s, .008*s, body, n=sides * 2, bev=.002)
def bottle(k, c, h=.26, r=.045, mat='bottle', n=10):
    k.lathe([(r*.85, 0), (r, .015), (r, h*.52), (r*.9, h*.6), (r*.36, h*.74), (r*.32, h*.93), (r*.42, h*.94), (r*.42, h)], c, mat, n=n); k.lathe([(r*.27, 0), (r*.3, h*.09)], np.asarray(c) + V(0, h*.98, 0), 'end', n=6)
def jar(k, c, h=.2, r=.07, mat='china', lid='clothred'):
    k.lathe([(r*.7, 0), (r, h*.25), (r*.98, h*.6), (r*.7, h*.8), (r*.75, h*.86)], c, mat, n=12); k.lathe([(r*.86, 0), (r*.9, .015), (r*.6, .04), (0, .045)], np.asarray(c) + V(0, h*.83, 0), lid, n=12)
def mug(k, c, mat='tin', r=.045, h=.1):
    k.lathe([(r, 0), (r*1.02, h*.1), (r*.95, h), (r*.8, h), (r*.8, h*.4), (0, h*.38)], c, mat, n=12); k.torus(np.asarray(c) + V(r*1.15, h*.5, 0), h*.3, .008, mat, (0, 0, 1), 8, 5)
def plate(k, c, r=.12, mat='china', axis=(0, 1, 0)):
    k.lathe([(r*.5, 0), (r*.62, .006), (r, .022), (r, .03), (r*.6, .014), (0, .012)], c, mat, axis, 16)
def pot(k, c, r=.16, h=.2, mat='iron', lid=True, handle=True):
    c = np.asarray(c, float); k.lathe([(r*.7, 0), (r*.95, h*.12), (r, h*.35), (r*.94, h*.85), (r*1.08, h*.92), (r*1.08, h)] + ([] if lid else [(r*.9, h), (r*.86, h*.5), (0, h*.45)]), c, mat, n=16)
    if lid: k.lathe([(r*1.02, 0), (r*.9, .025), (r*.3, .05), (r*.12, .055), (r*.12, .075), (r*.2, .09), (0, .1)], c + V(0, h, 0), mat, n=16)
    if handle:
        for s in (-1, 1): k.torus(c + V(s * r * 1.12, h*.72, 0), .035, .01, mat, (0, 1, 0), 10, 5)
def pan(k, hook, r=.13, mat='iron', ang=0.):
    h = np.asarray(hook, float); d = V(math.sin(ang), 0, math.cos(ang)); k.plank(h + V(0, -.02, 0), h + V(0, -.26, 0), .03, .014, mat, up=d, seg=2, bev=.004, end=mat); k.lathe([(0, 0), (r*.8, 0), (r, .05), (r*.94, .05), (r*.76, .014), (0, .012)], h + V(0, -.26 - r * .9, 0) - d * .02, mat, d, 16)
def books(k, a, along, n, up=(0, 1, 0), h=.24, depth=.17, out=(0, 0, 1)):
    a = np.asarray(a, float); al = unit(along); o = unit(out); x = 0.
    for i in range(n):
        w = k.r(.028, .06); hh = h * k.r(.75, 1.05); m = k.rng.choice(['bookr', 'bookg', 'bookb', 'leather']); c = a + al * (x + w / 2); x += w + .003; lean = al * k.r(-.01, .02)
        k.plank(c, c + V(0, hh, 0) + lean, depth, w, m, up=al, seg=1, bev=.008, end='paper', warp=.001)
        for q in (.2, .8): k.plank(c + V(0, hh*q - .006, 0) + o * depth * .5, c + V(0, hh*q + .006, 0) + o * depth * .5, w * .9, .006, 'brass', up=o, seg=1, bev=.001, warp=0, end='brass')
    return x
def sack(k, c, r=.24, h=.42, mat='sack', tied=True):
    ph = k.r(0, 6); k.lathe([(r*.8, 0), (r*1.02, h*.1), (r*1.06, h*.35), (r*.9, h*.65), (r*.45, h*.82), (r*.24, h*.86), (r*.38, h*.95), (r*.44, h)], c, mat, n=14, squash=.85, bend=lambda q: V(math.sin(ph), 0, math.cos(ph)) * .05 * (q / h) ** 2)
    if tied: k.torus(np.asarray(c, float) + V(math.sin(ph), 0, math.cos(ph)) * .037 + V(0, h * .86, 0), r*.27, .014, 'rope', n=12, m=6, squash=.85)
def coil(k, c, r=.2, t=.022, turns=4, layers=2, mat='rope', axis=(0, 1, 0), tail=True):
    c = np.asarray(c, float); axis = unit(axis); u = unit(np.cross(axis, (0, 0, 1) if abs(axis[2]) < .8 else (1, 0, 0))); v = np.cross(axis, u); P = []; ph = k.r(0, 6)
    for L in range(layers):
        for i in range(turns):
            rr = r - (i if L % 2 == 0 else turns - 1 - i) * t * 1.9 - L * t * .3
            for j in range(14): a = ph + TAU * j / 14; q = rr + k.r(-.12, .12) * t; P.append(c + (u * math.cos(a) + v * math.sin(a)) * q + axis * (t + L * t * 1.75 + k.r(-.1, .1) * t))
    if tail: a = ph + .5; P += [c + (u * math.cos(a) + v * math.sin(a)) * (r + t) + axis * t * 1.2, c + (u * math.cos(a + .5) + v * math.sin(a + .5)) * (r + t * 2.4) + axis * t]
    k.rope(P, t, mat, 6)
def candle(k, c, h=.1, lit=True, dish=True):
    c = np.asarray(c, float)
    if dish: k.lathe([(.05, 0), (.06, .012), (.03, .014), (.026, .03)], c, 'brass', n=10)
    k.lathe([(.02, 0), (.021, h), (.012, h + .004)], c + V(0, .012, 0), 'wax', n=8)
    if lit: k.lathe([(.002, 0), (.012, .018), (.008, .036), (0, .055)], c + V(0, h + .016, 0), 'glass', n=6, tint=1)
def crate(k, c, size, mat='honey', frame='plank', n=4, yaw=0., nails=True, lid=True):
    """slatted box with a frame, c = centre of the base"""
    x, y, z = size; c = np.asarray(c, float); ca, sa = math.cos(yaw), math.sin(yaw); X, Z = V(ca, 0, -sa), V(sa, 0, ca); Y = V(0, 1, 0); f = min(size) * .13; t = .022
    for ax, nr, w in ((X, Z, x), (X, -Z, x), (Z, X, z), (Z, -X, z)):
        d = (z if ax is X else x) / 2; o = c + nr * (d - f * .5)
        for i in range(n):
            y0 = f * .4 + (y - f * .8) * (i + .5) / n; k.plank(o - ax * w * .47 + Y * y0, o + ax * w * .47 + Y * y0, (y - f * .8) / n * .95, t, mat, up=nr, seg=2, bev=.008, warp=.006)
        o2 = c + nr * (d - f * .25)
        for yy in (f * .5, y - f * .5):
            k.plank(o2 - ax * w * .5 + Y * yy, o2 + ax * w * .5 + Y * yy, f, f * .5, frame, up=nr, seg=2, bev=.014, bs=2, warp=.004)
        k.plank(o2 - ax * w * .40 + Y * f - nr * .008, o2 + ax * w * .40 + Y * (y - f) - nr * .008, f * .9, f * .4, frame, up=nr, seg=2, bev=.012, bs=2, warp=.004)
        for s in (-1, 1):
            k.plank(o2 + ax * s * (w * .5 - f * .5) + Y * f * .2 + nr * .004, o2 + ax * s * (w * .5 - f * .5) + Y * (y - f * .2) + nr * .004, f, f * .5, frame, up=nr, seg=2, bev=.014, bs=2, warp=.004)
            if nails: [k.nail(o2 + ax * s * (w * .5 - f * (.5 + q)) + Y * yy + nr * (f * .25 + .004), nr, .013) for yy in (f * .5, y - f * .5) for q in (-.2, .2)]
    m = max(3, round(z / .16))
    for i in range(m):
        q = (i + .5) / m - .5; 
        if lid: k.plank(c - X * x * .48 + Z * z * .92 * q + Y * (y - .012), c + X * x * .48 + Z * z * .92 * q + Y * (y - .012 + k.r(-.004, .004)), z * .92 / m * .95, .026, mat, seg=2, bev=.009, warp=.004)
        k.plank(c - X * x * .46 + Z * z * .92 * q + Y * .02, c + X * x * .46 + Z * z * .92 * q + Y * .02, z * .92 / m * .96, .02, mat, seg=1, bev=.005)
