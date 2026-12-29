"""Raft, loose set pieces and the 12 items. Unique UVs unless listed in ATLAS. Origin = centre of the base."""
import math, numpy as np
from kit import *
from parts import *
Y = V(0, 1, 0); Z = V(0, 0, 1); X = V(1, 0, 0); O = V(0, 0, 0)
RAFT = {'plank': (4, 230), 'honey': (2, 230), 'beam': (1, 160), 'end': (1, 170), 'rope': (1, 70), 'ropebig': (1, 110), 'iron': (1, 70)}
def raft(k):
    """round logs lashed with looped rope; top of the logs is y = 0"""
    n = 8; ws = np.array([1.22, 1., .95, 1.06, .98, 1.03, .96, 1.22]); ws *= 3.0 / ws.sum(); z = -1.5; k.vary = .16; crowns = []
    for i, w in enumerate(ws):
        c = z + w / 2; z += w; r = w / 2 * 1.02; big = i in (0, 7); L = 1.80 if big else 1.80 - k.r(.02, .13); L2 = 1.80 if big else 1.80 - k.r(.02, .13); m = 20; e = r * .62
        xs = np.concatenate([-L + e * (1 - np.cos(np.linspace(0, math.pi / 2, 5))), np.linspace(-L + e, L2 - e, 9)[1:-1], L2 - e * (1 - np.cos(np.linspace(math.pi / 2, 0, 5)))])
        rr = [r * (.55 + .45 * math.sin(min(1, min(x + L, L2 - x) / e) * math.pi / 2)) * (1 + .018 * math.sin(x * 3 + i * 2)) for x in xs]; ph = k.r(0, 6); yc = -r
        k.lathe([(a, x) for a, x in zip(rr, xs)], (0, yc, c), 'plank' if i % 3 else 'honey', X, m, bend=lambda q, ph=ph: V(0, .0, .018 * math.sin(q * 1.4 + ph)), end='end'); q = k.P[-1]
        q[:, 2] = np.where(q[:, 2] > -.045, -.045 + (q[:, 2] + .045) * .32 , q[:, 2]); q[:, 2] += .0304 * np.clip((q[:, 2] + .30) / .28, 0, 1)   # wide flat crown to stand on
        crowns.append((c, w))
    for sx in (-1, 1):   # square cross pieces with a loop of rope over every log
        x = sx * 1.36; k.plank((x, .035, -1.50), (x + .015, .035, 1.50), .17, .13, 'beam', seg=6, bev=.04, bs=3, warp=.012)
        for c, w in crowns:
            for off in ((-.028, .028) if w < .4 else (-.045, 0.01, .062)):
                a = np.linspace(-.12, math.pi + .12, 13); lean = k.r(-.03, .03); k.rope([(x + off * .4 - .155 * math.cos(q) * 1.0, -.03 + .165 * math.sin(q) ** .8 if 0 < q < math.pi else -.06, c + off + .035 * math.cos(q) + lean * math.sin(q)) for q in a], .021, 'ropebig', 8)
        k.plank((x, -.47, -1.38), (x, -.47, 1.38), .20, .16, 'beam', seg=4, bev=.045, bs=2, warp=.015)
        for c, w in (crowns[0], crowns[-1]):   # outer logs get full turns of rope
            for j in range(4): xx = sx * (1.06 - .055 * j); k.torus((xx, -w / 2 - .008, c), w / 2 + .014, .020, 'ropebig', X, 20, 7, squash=.99)
    # mast step: a stout socket between the middle logs, low enough to walk past
    k.box((.0, .05, 1.06), (.44, .10, .34), 'beam', bev=.03, bs=2); k.torus((0, .10, 1.06), .115, .03, 'iron', n=16, m=8, wrapv=False)
    for a in (-1, 1): [k.nail((a * .17, .098, 1.06 + b * .11), Y, .022, h=.5) for b in (-1, 1)]
    coil(k, (.98, .0, .92), .20, .024, 3, 2, 'ropebig')
    for s in (-1, 1): k.box((s * .62, .045, -1.31), (.30, .05, .07), 'beam', bev=.015, bs=2); k.lathe([(.03, -.02), (.035, .05), (.05, .06), (.05, .085), (0, .10)], (s * .62, .02, -1.31), 'iron', n=10)
ATLAS = {'raft': (RAFT, 2048, [('raft', raft)])}

def cannon(k):
    """points along +z"""
    ax = unit(V(0, .07, 1)); b = V(0, .60, -.66); pr = [(0, -.17), (.05, -.165), (.075, -.13), (.06, -.095), (.045, -.07), (.10, -.05), (.20, -.02), (.225, .0), (.225, .06), (.205, .075), (.205, .28), (.222, .29), (.222, .35), (.198, .365), (.180, .70), (.194, .71), (.194, .76), (.172, .775), (.148, 1.22), (.158, 1.24), (.158, 1.275), (.150, 1.29), (.185, 1.38), (.198, 1.43), (.190, 1.47), (.165, 1.485), (.105, 1.485), (.10, 1.44), (.10, 1.0), (0, .98)]
    k.lathe(pr, b, 'gun', ax, 28); k.lathe([(.075, -.31), (.075, .31)], b + ax * .60 - Y * .04, 'gun', X, 16); [k.lathe([(.10, 0), (.10, .02)], b + ax * .60 - Y * .04 + X * (s * .20 - .01), 'gun', X, 16) for s in (-1, 1)]
    k.box(b + ax * .16 + Y * .215, (.05, .03, .07), 'brass', bev=.01, end='brass'); [k.torus(b + ax * .52 + Y * .19 + Z * s, .045, .014, 'gun', X, 12, 6) for s in (0,)]
    for s in (-1, 1):   # stepped cheeks
        pts = [(-.74, .16), (-.74, .30), (-.60, .30), (-.60, .39), (-.44, .39), (-.44, .48), (-.26, .48), (-.26, .56), (.06, .575), (.22, .56), (.30, .48), (.38, .16)]
        k.poly([(s * .25, y, z) for z, y in pts], (s, 0, 0), .11, 'honey', bev=.018, grain=Z); k.hoop((s * .25, .565, -.055), .085, .10, .018, 'iron', X, 14); [k.nail((s * .312, y, z), (s, 0, 0), .024, 'iron', 8, .5) for z, y in ((-.62, .22), (-.36, .24), (.0, .30), (.22, .30), (-.05, .46))]
        k.torus((s * .33, .33, -.18), .05, .012, 'iron', X, 14, 6)
    k.box((0, .20, -.20), (.42, .07, 1.04), 'plank', bev=.02, bs=2); k.box((0, .33, .24), (.42, .20, .10), 'plank', bev=.02, bs=2); k.poly([(-.10, .30, -.62), (.10, .30, -.62), (.10, .40, -.62), (-.10, .40, -.62)], Z, .34, 'plank', bev=.01)
    for z in (-.52, .22):
        k.box((0, .165, z), (.72, .10, .11), 'beam', bev=.02, bs=2)
        for s in (-1, 1): k.lathe([(.05, 0), (.155, .005), (.165, .02), (.165, .10), (.155, .115), (.06, .12)], (s * .36 - .06, .165, z), 'honey', X, 20, end='end'); k.hoop((s * .36, .165, z), .166, .045, .012, 'iron', X, 20); k.lathe([(.045, 0), (.04, .03), (0, .04)], (s * .42, .165, z), 'iron', X if s > 0 else -X, 10)
    for s in (-1, 1): k.rope([(s * .31, .33, -.20), (s * .38, .22, -.45), (s * .36, .10, -.72), (s * .16, .05, -.84), (0, .045, -.86)], .024, 'rope', 8)
def barrel(k): cask(k, O, .345, .92, 16, 'honey', 'iron', 'plank', hoops=(.06, .25, .75, .94))
def p_crate(k): crate(k, O, (.82, .76, .82), 'honey', 'plank', 4); [k.rope([(s * .43, .50, .10), (s * .475, .42, .06), (s * .48, .37, 0), (s * .475, .42, -.06), (s * .43, .50, -.10)], .018, 'rope', 7) for s in (-1, 1)]
def p_lantern(k): lantern(k, (0, -.045, 0), 1., body='brass')
def pump_handle(k):
    """lever of the bilge pump: origin at its pivot, level, grip .65 m ahead (+z) and reaching to port of the arm. Turns about X, + is grip down in Unity"""
    k.sweep([(0, 0, -.185), (0, 0, -.08), (0, 0, 0), (0, 0, .20), (0, 0, .45), (0, 0, .665)], rect(.042, .058, .012, 2), 'iron', up=Y, end='iron', scale=[[.85, .75], [1, 1], [1.12, 1.25], [1, 1.05], [.95, .9], [.95, .85]])
    k.lathe([(.040, -.034), (.046, -.028), (.046, .028), (.040, .034), (0, .034)], O, 'brass', X, 16); k.lathe([(0, -.034), (.040, -.034)], O, 'brass', X, 16)
    k.lathe([(0, 0), (.026, .002), (.032, .014), (.030, .05), (.0335, .13), (.0335, .20), (.030, .27), (.031, .305)], V(-.315, 0, .65), 'honey', X, 14); k.lathe([(.037, 0), (.040, .006), (.040, .066), (.037, .072), (0, .074)], V(-.036, 0, .65), 'iron', X, 14, end='iron'); k.lathe([(.0345, 0), (.0365, .004), (.0365, .020), (.0345, .024)], V(-.300, 0, .65), 'iron', X, 14)
    for i in range(4): k.torus((-.170 + .013 * i, 0, .65), .0335, .0062, 'rope', X, 14, 6)      # where the varnish went she served it with line
    k.box((0, -.012, -.170), (.062, .070, .046), 'iron', bev=.010, bs=2, end='iron'); k.nail((.031, -.008, -.170), X, .012, 'brass', 8); k.nail((-.031, -.008, -.170), -X, .012, 'brass', 8); k.lathe([(0, 0), (.015, 0), (.015, .28), (0, .28)], (0, -.32, -.170), 'iron', n=10)
def wheel(k):
    """steering wheel on its stand, faces fore and aft"""
    c = V(0, .80, .07); r = .40; m = 8
    k.box((0, .05, -.08), (.62, .10, .32), 'beam', bev=.03, bs=2); k.poly([(-.15, .08, 0), (.15, .08, 0), (.11, .55, 0), (.13, .92, 0), (.07, 1.0, 0), (-.07, 1.0, 0), (-.13, .92, 0), (-.11, .55, 0)], Z, .15, 'plank', bev=.02, grain=Y); k.P[-1][:, 1] += .11; k.box((0, .30, -.02), (.18, .24, .03), 'honey', bev=.012, bs=2)
    k.group = 1; k.pivot = c   # everything from here on turns: child object 'spokes', origin on the axle
    k.lathe([(.05, -.21), (.05, .07), (.09, .08), (.10, .11), (.075, .135), (.05, .15), (0, .155)], c, 'brass', Z, 18); k.lathe([(.13, -.045), (.14, -.03), (.14, .03), (.13, .045)], c, 'plank', Z, 20, end='plank')
    for i in range(m):   # rim felloes
        a0, a1 = TAU * i / m + .012, TAU * (i + 1) / m - .012; k.sweep([c + V(math.cos(a), math.sin(a), 0) * r for a in np.linspace(a0, a1, 5)], rect(.075, .085, .02, 2), 'honey', up=Z)
        a = TAU * (i + .5) / m; d = V(math.cos(a), math.sin(a), 0); k.lathe([(.022, .10), (.03, .15), (.018, .20), (.026, .26), (.020, .34), (.022, .37)], c, 'honey', d, 10); k.lathe([(.020, .43), (.030, .45), (.018, .475), (.030, .52), (.034, .555), (.026, .59), (0, .60)], c, 'trim' if i == 2 else 'honey', d, 10); [k.nail(c + d * r + Z * s * .042 + V(-d[1], d[0], 0) * q, Z * s, .011, 'brass') for s in (-1, 1) for q in (-.03, .03)]
    for s in (-1, 1): k.torus(c + Z * s * .043, r - .001, .010, 'brass', Z, 32, 6)
    k.torus(c + V(0, .0, 0) + V(math.cos(TAU * 2.5 / 8), math.sin(TAU * 2.5 / 8), 0) * .50, .028, .011, 'rope', V(math.cos(TAU * 2.5 / 8), math.sin(TAU * 2.5 / 8), 0), 10, 6)
def chest(k):
    w, h, d = .92, .36, .56
    k.box((0, .16 + .02, 0), (w - .03, .30, d - .03), 'clothred', bev=.02, axis=0, end='clothred')
    for z in (-1, 1): [k.plank((-w / 2, .055 + i * .115 + .045, z * (d / 2 - .02)), (w / 2, .055 + i * .115 + .045, z * (d / 2 - .02)), .112, .045, 'plank', up=(0, 0, z), seg=3, bev=.012, bs=2) for i in range(3)]
    for s in (-1, 1): [k.plank((s * (w / 2 - .02), .055 + i * .115 + .045, -d / 2 + .02), (s * (w / 2 - .02), .055 + i * .115 + .045, d / 2 - .02), .112, .045, 'plank', up=(s, 0, 0), seg=2, bev=.012, bs=2) for i in range(3)]
    k.box((0, .025, 0), (w + .03, .05, d + .03), 'beam', bev=.018, bs=2)
    R = d / 2; yy = h + .035   # curved lid, staves
    for i in range(6): a = math.pi * (i + .5) / 6; n = V(0, math.sin(a) * .82, math.cos(a)); k.plank(V(-w / 2, yy, 0) + n * R * .96, V(w / 2, yy, 0) + n * R * .96, R * math.pi / 6 * 1.0, .04, 'plank', up=unit(V(0, math.sin(a), math.cos(a) * .82)), seg=3, bev=.012, bs=2)
    for s in (-1, 1): k.poly([(s * (w / 2 - .02), yy - .01 + math.sin(a) * R * .80, math.cos(a) * R * .94) for a in np.linspace(0, math.pi, 13)], (s, 0, 0), .04, 'plank', grain=Z)
    for i in range(4): k.sweep([(-.455 + i * .026 + .006 * math.sin(a * 2), yy - .02 + (max(0, math.sin(a)) * (R * .82 + .018) if math.sin(a) > 0 else math.sin(a) * .36), math.cos(a) * (R + .020) if abs(math.sin(a)) < .97 or math.sin(a) > 0 else 0) for a in np.linspace(0, TAU, 28, endpoint=False)], ring(.014, 7), 'rope', up=X, closed=True, wrapv=True)   # that strap was sold
    for x in (-.33, .33, .455):   # straps
        b = .055; k.sweep([(x, yy - .02 + max(0, math.sin(a)) * (R * .82 + .018), math.cos(a) * (R + .016)) for a in np.linspace(0, math.pi, 15)], rect(b, .016, .005), 'brass', up=[(0, math.sin(a) + .01, math.cos(a)) for a in np.linspace(0, math.pi, 15)], end='brass')
        for z in (-1, 1): k.plank((x, .03, z * (d / 2 + .008)), (x, h - .0, z * (d / 2 + .008)), b, .016, 'brass', up=(0, 0, z), seg=1, bev=.005, end='brass'); [k.nail((x, y, z * (d / 2 + .016)), (0, 0, z), .012, 'brass', 8, .6) for y in (.10, .20, .30)]
        for a in (.5, 1.2, 1.94, 2.64): k.nail((x, yy - .02 + math.sin(a) * (R * .82 + .026), math.cos(a) * (R + .024)), (0, math.sin(a), math.cos(a)), .012, 'brass', 8, .6)
    k.poly([(-.085, h - .13, d / 2), (.085, h - .13, d / 2), (.095, h + .0, d / 2), (.05, h + .05, d / 2), (-.05, h + .05, d / 2), (-.095, h, d / 2)], Z, .05, 'brass', bev=.014); k.lathe([(.022, 0), (.022, .006)], (0, h - .035, d / 2 + .024), 'ink', Z, 10); k.box((0, h - .075, d / 2 + .027), (.014, .055, .005), 'ink', bev=.001, end='ink')
    for s in (-1, 1): k.rope([(s * (w / 2 + .01), .25, .10), (s * (w / 2 + .05), .20, .07), (s * (w / 2 + .06), .175, 0), (s * (w / 2 + .05), .20, -.07), (s * (w / 2 + .01), .25, -.10)], .017, 'rope', 8); [k.ball((s * (w / 2 + .012), .25, q * .10), .028, 'brass', 8, 6) for q in (-1, 1)]
    for i in range(6): a = k.r(-.35, .35); k.lathe([(.024, 0), (.026, .003), (.024, .007)], (a, h + .002, d / 2 - .0 + k.r(-.02, .012)), 'brass', unit(V(k.r(-.6, .6), 1, k.r(.2, .8))), 12)
def door(k):
    """hinge at the origin, closed door runs along +x, 1.5 wide, 2.2 high"""
    w, h = 1.48, 2.18
    for i in range(5): x = .02 + (w - .02) * (i + .5) / 5; k.plank((x, .012, 0), (x, h - .0, 0), (w - .02) / 5 * .975, .075, 'honey', up=Z, seg=4, bev=.016, bs=2, warp=.006)
    for s in (-1, 1):
        for y in (.30, 1.18, 1.92): k.plank((.05, y, s * .055), (w - .05, y, s * .055), .19, .045, 'plank', up=(0, 0, s), seg=3, bev=.018, bs=2)
        k.plank((.12, .40, s * .054), (w - .12, 1.09, s * .054), .15, .04, 'end' if s > 0 else 'plank', up=(0, 0, s), seg=3, bev=.016, bs=2)
        for y in (.30, 1.92):
            k.sweep([(x, y, s * .084) for x in (.0, .35, .75, 1.02)], rect(.085, .018, .006), 'iron', up=(0, 0, s), scale=np.array([[1.15, 1], [1, 1], [.75, 1], [.5, 1]]), end='iron'); k.poly([(1.0, y - .06, s * .084), (1.07, y - .075, s * .084), (1.16, y, s * .084), (1.07, y + .075, s * .084), (1.0, y + .06, s * .084)], (0, 0, s), .018, 'iron', bev=.005); [k.nail((x, y, s * .093), (0, 0, s), .017, 'iron', 8, .6) for x in (.12, .32, .54, .78, 1.07)]
        k.torus((w - .17, 1.02, s * .115), .075, .016, 'brass', V(0, 0, 1), 18, 8, wrapv=False); k.lathe([(.05, 0), (.045, .02), (.02, .035), (0, .04)], (w - .17, 1.10, s * .078), 'brass', (0, 0, s), 14)
    for y in (.30, 1.92): k.lathe([(.034, 0), (.034, .16)], (0, y - .08, 0), 'iron', n=12)
    # small round light with crossed bars
    c = V(w * .5, 1.55, 0); k.lathe([(.16, -.052), (.16, .052)], c, 'glass', Z, 20, tint=1); [k.torus(c + Z * s * .05, .175, .034, 'trim', Z, 24, 8, wrapv=False) for s in (-1, 1)]; [k.plank(c - a * .165 + Z * s * .055, c + a * .165 + Z * s * .055, .025, .022, 'iron', up=(0, 0, s), seg=1, bev=.005, end='iron') for s in (-1, 1) for a in (X, Y)]

# ------------------------------------------------------------------ items (sizes from Items.cs)
def water(k): cask(k, O, .285, .80, 14, 'honey', 'iron', 'plank', stripe=((.405, 'paintblue'), (.595, 'paintblue')), bung=False); k.lathe([(.022, 0), (.026, .05), (.018, .06), (.018, .10)], (0, .17, .245), 'brass', Z, 10); k.lathe([(.013, 0), (.013, .06), (.024, .065), (.02, .085)], (0, .17, .275), 'brass', n=8); k.lathe([(.04, 0), (.036, .035), (0, .04)], (.08, .775, .02), 'end', n=10)
def hardtack(k):
    r = .168; k.lathe([(r*.98, 0), (r, .01), (r, .17), (r*.98, .18)], O, 'tin', n=28); [k.hoop((0, y, 0), r + .002, .014, .008, 'tin', n=28) for y in (.012, .165)]; k.hoop((0, .09, 0), r + .003, .075, .004, 'paintblue', n=28)
    for i in range(7): a = TAU * i / 7; rr = .10 if i < 6 else 0; k.lathe([(.056, 0), (.062, .006), (.062, .018), (.055, .025)], (rr * math.cos(a), .176 + k.r(0, .012), rr * math.sin(a)), 'cream', unit(V(k.r(-.35, .35), 1, k.r(-.35, .35))), 14)
    for i, (x, z, t) in enumerate(((-.03, .03, .5), (.07, -.03, -.6))): k.lathe([(.056, 0), (.062, .006), (.062, .018), (.055, .025)], (x, .205, z), 'cream', unit(V(t, .9, .2)), 14)
    for s in (-1, 1): k.torus((s * (r + .004), .125, 0), .03, .006, 'tin', Z, 12, 6, wrapv=False)
def limes(k):
    pts = [(0, .055, 0), (.07, .06, .035), (-.065, .058, .04), (.01, .06, -.075), (.075, .062, -.05), (-.07, .06, -.045), (.035, .135, .02), (-.04, .135, .01), (.0, .13, -.045), (.0, .13, .06)]
    for i, p in enumerate(pts): d = unit(V(k.r(-1, 1), k.r(-1, 1), k.r(-1, 1))); r = .048; k.lathe([(0, -r*1.22), (r*.22, -r*1.12), (r*.7, -r*.75), (r, -r*.1), (r*.92, r*.45), (r*.5, r*.95), (r*.2, r*1.12), (0, r*1.25)], p, 'lime', d, 12)
    prof = [(.045, .003), (.105, .02), (.133, .06), (.130, .11), (.10, .16), (.05, .195), (.022, .212)]; hh = lambda t: (float(np.interp(t, np.linspace(0, 1, 7), [a for a, _ in prof])), float(np.interp(t, np.linspace(0, 1, 7), [b for _, b in prof])))
    for s in (-1, 1):
        for i in range(9): k.rope([(lambda r, y, a: V(r * math.cos(a), y, r * math.sin(a)))(*hh(t), TAU * i / 9 + s * t * 1.5) for t in np.linspace(0, 1, 13)], .0052, 'rope', 5)
    k.torus((0, .213, 0), .024, .011, 'rope', n=12, m=7); k.rope([(-.02, .215, 0), (-.045, .24, .005), (-.03, .268, .01), (.0, .2735, .0), (.03, .262, -.01), (.04, .235, -.005), (.018, .215, 0)], .006, 'rope', 6); k.rope([(.01, .215, .01), (.03, .235, .035), (.055, .22, .06)], .006, 'rope', 6)
def hammer(k):
    # hammer lies across a leather nail roll, long axis x
    k.surf(lambda u, v: V(-.19 + .36 * u, .012 + .006 * math.sin(u * 7) * math.sin(v * 5), -.115 + .23 * v), 10, 6, 'leather', .012, ulen=.36, vlen=.23); k.lathe([(.03, 0), (.036, .01), (.036, .22), (.03, .23)], (.165, .034, -.115), 'leather', Z, 14)
    k.lathe([(.022, 0), (.026, .015), (.024, .08), (.019, .20), (.021, .30), (.020, .33)], (-.215, .052, .06), 'honey', unit(V(1, .13, -.22)), 14, squash=.8, up=(0, 1, 0)); hd = V(-.215, .052, .06) + unit(V(1, .13, -.22)) * .325; z = unit(V(.22, 0, 1)); up = unit(np.cross(z, unit(V(1, .13, -.22)))); up = up if up[1] > 0 else -up
    k.sweep([hd + up * q for q in (-.075, -.066, -.045, -.038, .02, .03, .058, .068)], rect(.066, .066, .012, 2), 'steel', up=unit(V(1, .13, -.22)), end='steel', scale=[.92, 1.06, 1.06, .85, .85, 1., .72, .6])
    k.sweep([hd + up * .055, hd + up * .085 - unit(V(1, .13, -.22)) * .02, hd + up * .108 - unit(V(1, .13, -.22)) * .055], rect(.05, .032, .008, 2), 'steel', up=unit(V(1, .13, -.22)), end='steel', scale=np.array([[1, 1], [1.1, .7], [1.25, .25]]))
    for i in range(9): a = k.r(-.5, .5); p = V(-.15 + .035 * i, .024 + .006 * (i % 2), -.055 + .02 * math.sin(i * 2)); d = unit(V(a, .02, 1)); k.sweep([p - d * .045, p + d * .03, p + d * .042], rect(.011, .011, .002), 'steel', end='steel', scale=[1, .8, .1]); k.lathe([(.011, 0), (.012, .004), (0, .008)], p - d * .052, 'steel', d, 8)
    k.hoop((-.125, .066, .040), .0245, .035, .004, 'paintyellow', unit(V(1, .13, -.22)), 14, bev=.001)
def i_lantern(k): lantern(k, (0, .392, 0), .86, body='brass'); k.rope([(-.118, .285, 0), (-.128, .35, 0), (-.085, .418, 0), (0, .438, 0), (.085, .418, 0), (.128, .35, 0), (.118, .285, 0)], .009, 'iron', 8); k.hoop((0, .012, 0), .128, .024, .02, 'brass', n=24)
def i_rope(k):
    P = []; t = .0275
    for L in range(3):
        for i in range(3 if L < 2 else 2):
            rr = .215 - i * .058 - L * .010
            for j in range(16): a = TAU * j / 16 + L; q = rr + .006 * math.sin(a * 3 + i * 2 + L); f = (j / 16); P.append(V(math.cos(a) * q, t + L * .052 + .006 * math.sin(a * 2 + i), math.sin(a) * q))
    k.rope(P, t, 'ropebig', 9); k.rope([V(.20, .04, .13), V(.235, .10, .02), V(.17, .172, -.06), V(.09, .19, -.10)], t * .95, 'ropebig', 9)
    for a in (.9, 3.2, 5.2): d = V(math.cos(a), 0, math.sin(a)); [k.rope([V(0, .08, 0) + d * (.155 + .083 * math.cos(b)) + Y * (.082 * math.sin(b)) + V(-d[2], 0, d[0]) * q for b in np.linspace(0, TAU, 14)], .009, 'rope', 6) for q in (-.009, .009)]
def sailcloth(k):
    r = .155; n = 26
    def f(u, v): a = v * TAU * 2.6; q = .035 + (r - .035) * (v ** .8); s = (u - .5); q *= 1 - .22 * abs(2 * s) ** 5; w = 1 - .07 * sum(math.exp(-((s - c) / .035) ** 2) for c in (-.25, .25)) * 3 * v; return V(s * 1.08, .165 + math.sin(a) * q * w * 1.03, math.cos(a) * q * 1.18 * w + .012 * math.sin(u * 9 + a))
    k.surf(f, 22, 46, 'sail', .012, ulen=1.08, vlen=1.6); [k.torus((x * 1.08, .165, 0), .158, .013, 'rope', X, 24, 7) for x in (-.262, -.238, .238, .262)]
    k.lathe([(.024, -.53), (.028, -.52), (.024, -.45), (.024, .45), (.028, .52), (.024, .53)], (0, .165, 0), 'honey', X, 12)
    for s in (-.25, .25): k.rope([(s * 1.08, .325, .0), (s * 1.08 + .05, .335, .05), (s * 1.08 + .02, .31, .10), (s * 1.08, .30, .06)], .010, 'rope', 6)
def oar(k):
    sh = [(z, r) for z, r in ((-1.10, .034), (-1.085, .040), (-1.05, .036), (-.92, .030), (-.86, .042), (-.3, .040), (.30, .036), (.62, .034))]; y = .06
    k.lathe([(r, z) for z, r in sh], (0, y, 0), 'honey', Z, 14, bend=lambda q: V(.012 * math.sin(q * 2.2), 0, 0)); bl = [(.45, .036, .036), (.56, .05, .034), (.68, .085, .028), (.80, .112, .022), (.95, .124, .017), (1.04, .118, .014), (1.085, .085, .011), (1.10, .045, .008)]
    k.sweep([(.012 * math.sin(z * 2.2), y + .015 * max(0, z - .6), z) for z, _, _ in bl], ring(1., 16), 'honey', scale=np.array([[a, b] for _, a, b in bl]), end='end')
    for z0, m in ((-.22, 'leather'),): k.lathe([(.044, 0), (.050, .01), (.049, .17), (.044, .18)], (0, y, z0), m, Z, 14)
    k.lathe([(.0415, 0), (.0415, .05)], (.004, y, .06), 'paintyellow', Z, 14); k.lathe([(.0412, 0), (.0412, .05)], (.004, y, .15), 'paintyellow', Z, 14); [k.torus((0.0, y, -.80 + i * .017), .041, .009, 'rope', Z, 14, 6) for i in range(5)]
def keg(k):
    cask(k, O, .305, .74, 14, 'plank', 'iron', 'beam', stripe=((.5, 'paintred'),), bung=False, hoops=(.06, .22, .34, .66, .78, .94))
    for a in np.arange(4) * TAU / 4: d = V(math.cos(a), 0, math.sin(a)); s = V(-d[2], 0, d[0]); c = d * .326 + Y * .37; [k.sweep([c + s * q * .07 + Y * (.028 - .05 * abs(q) + o) for q in (-1, 0, 1)], rect(.024, .008, .002), 'cream', up=d, end='cream') for o in (-.045, 0.0, .035)]
    c = V(0, .705, 0); k.lathe([(.05, 0), (.045, .02), (.018, .028)], c, 'end', n=12); k.rope([c, c + V(0, .025, 0), c + V(.04, .034, .02), c + V(.10, .03, .06), c + V(.15, .032, .02), c + V(.12, .035, -.03)], .009, 'rope', 7)
def pillow(k):
    def f(u, v, s): x, z = 2 * u - 1, 2 * v - 1; e = (1 - x ** 6) * (1 - z ** 6); h = .085 * max(0, e) ** .5 * (1 - .22 * math.exp(-((x - .1) ** 2 + (z + .1) ** 2) * 5)) + .004 * math.sin(x * 9 + z * 5) * e; c = 1 - .07 * (1 - x * x) ; d = 1 - .08 * (1 - z * z); return V(x * .245 * d, .10 + s * h + .012 * math.sin(x * 2 + 1), z * .17 * c)
    n, m = 20, 14; P = []; F = []; UV = []; isl = []
    for s in (1, -1):
        for i in range(n + 1):
            for j in range(m + 1): P.append(f(i / n, j / m, s))
    w = m + 1; H = (n + 1) * w; o = [k.r(0, 1)] * 2
    for s in (0, 1):
        for i in range(n):
            for j in range(m): q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; q = q[::-1] if s else q; F.append(tuple(a * w + b + s * H for a, b in q)); UV.append([(a / n * .5, b / m * .36 + .4 * s, b / m) for a, b in q]); isl.append(s)
    k.add(P, F, UV, 'stripe', 1, isl); e = [f(a, b, 0) for a, b in [(i / 16, 0) for i in range(16)] + [(1, i / 12) for i in range(12)] + [(1 - i / 16, 1) for i in range(16)] + [(0, 1 - i / 12) for i in range(12)]]; k.rope(e, .0085, 'clothteal', 6, closed=True)
    c = f(.70, .42, 1); k.surf(lambda u, v: (lambda p: p + V(0, .005, 0))(f(.60 + .22 * u, .26 + .30 * v, 1)), 5, 5, 'clothred', .006, ulen=.11, vlen=.1)
    for i in range(5):
        for a, b in (((.60 + .22 * (i + .5) / 5), .255), ((.60 + .22 * (i + .5) / 5), .565)): p = f(a, b, 1) + V(0, .007, 0); k.plank(p - Z * .009, p + Z * .009, .004, .004, 'linen', seg=1, bev=.001, end='linen')
    for sx, sz in ((0, 0), (1, 0), (0, 1), (1, 1)): p = f(sx, sz, 0); d = unit(V(sx * 2 - 1, -.9, sz * 2 - 1)); k.lathe([(.006, 0), (.013, .006), (.006, .012), (.011, .02), (.014, .045), (0, .043)], p - d * .012, 'clothteal', d, 8)
def portrait(k):
    """Wren as Wren sees Wren. Picture faces +z."""
    w, h = .90, 1.15; f = .115; z = .0
    k.box((0, h / 2, -.012), (w - .1, h - .1, .03), 'canvas', bev=.004, axis=1, end='canvas', tint=1)
    for s in (-1, 1): k.plank((s * (w / 2 - f / 2), 0, 0), (s * (w / 2 - f / 2), h, 0), f, .075, 'trim', up=Z, seg=3, bev=.022, bs=3, warp=.002); k.plank((s * (w / 2 - f - .012), f, .012), (s * (w / 2 - f - .012), h - f, .012), .028, .05, 'brass', up=Z, seg=1, bev=.01, bs=2, end='brass')
    for y in (f / 2, h - f / 2): k.plank((-w / 2, y, .004), (w / 2, y, .004), f, .078, 'trim', up=Z, seg=3, bev=.022, bs=3, warp=.002)
    for y in (f + .012, h - f - .012): k.plank((-w / 2 + f, y, .012), (w / 2 - f, y, .012), .028, .05, 'brass', up=Z, seg=1, bev=.01, bs=2, end='brass')
    k.plank((w / 2 - .20, h - .02, .044), (w / 2 - .02, h - .20, .044), .055, .014, 'iron', up=Z, seg=1, bev=.004, end='iron'); [k.nail((w / 2 - a, h - b, .05), Z, .011, 'iron', 8, .6) for a, b in ((.18, .04), (.13, .09), (.09, .13), (.04, .18))]   # one corner has been dropped
    lay = [.006]
    def shape(pts, m, up=.0022, tint=1): lay[0] += up; k.poly([(x, y, lay[0]) for x, y in pts], Z, .004, m, tint=tint, grain=Y)
    def band(lo, hi, m, tint=1, n=4):   # curved strip, cut into pieces that each stay convex
        a, b = curve([(x, y, 0) for x, y in lo], n), curve([(x, y, 0) for x, y in hi], n); lay[0] += .0022; z = lay[0]
        for i in range(len(a) - 1): q = [a[i], a[i+1], b[i+1], b[i]]; q = [p for j, p in enumerate(q) if np.hypot(*(p - q[j-1])[:2]) > 1e-4]; k.poly([(p[0], p[1], z) for p in q], Z, .004, m, tint=tint, grain=Y)
    el = lambda cx, cy, rx, ry, a0=0, a1=TAU, n=36, rot=0: [(cx + rx * math.cos(a) * math.cos(rot) - ry * math.sin(a) * math.sin(rot), cy + rx * math.cos(a) * math.sin(rot) + ry * math.sin(a) * math.cos(rot)) for a in np.linspace(a0, a1, n, endpoint=(a1 - a0) < 6)]
    shape(el(0, .66, .30, .38), 'cream', tint=1.0); shape(el(.0, .66, .275, .35), 'paintblue', tint=.75)
    shape([(-.30, .13), (.30, .13), (.29, .30), (.22, .40), (.09, .45), (-.09, .45), (-.22, .40), (-.29, .30)], 'clothgold')   # coat
    shape([(-.085, .13), (.085, .13), (.075, .45), (-.075, .45)], 'ink'); 
    for s in (-1, 1): shape([(s * .02, .13), (s * .11, .13), (s * .16, .36), (s * .10, .46), (s * .055, .44)], 'leather'); [shape(el(s * .125, y, .013, .013, n=10), 'brass') for y in (.18, .235, .29)]; shape([(s * .20, .39), (s * .30, .33), (s * .305, .30), (s * .19, .355)], 'brass')
    shape(el(-.215, .26, .032, .032, n=12), 'brass'); shape(el(-.165, .235, .026, .026, n=12), 'brass'); shape([(-.235, .30), (-.195, .30), (-.20, .275), (-.23, .275)], 'clothred')
    shape([(-.17, .73), (-.19, .55), (-.21, .43), (-.12, .47), (-.07, .44), (.07, .44), (.12, .47), (.21, .43), (.19, .55), (.17, .73), (0, .80)], 'hair')
    shape([(-.045, .42), (.045, .42), (.05, .52), (-.05, .52)], 'skin', tint=.8); shape(el(0, .60, .125, .135, n=24), 'skin'); shape([(-.05, .49), (0, .458), (.05, .49), (.06, .53), (-.06, .53)], 'skin'); shape([(-.07, .43), (.07, .43), (.05, .475), (0, .455), (-.05, .475)], 'clothred')
    for s in (-1, 1): shape(el(s * .052, .625, .034, .036, n=14), 'white'); shape(el(s * .048, .622, .020, .022, n=12), 'eye'); shape(el(s * .047, .622, .010, .011, n=10), 'ink'); shape(el(s * .040, .630, .005, .005, n=8), 'white'); shape([(s * .012, .668), (s * .055, .690), (s * .094, .675), (s * .092, .664), (s * .055, .675), (s * .014, .656)], 'hair')
    shape(el(0, .588, .026, .034, n=14), 'skin', tint=1.12); shape([(-.055, .535), (0, .527), (.062, .552), (.045, .520), (0, .503), (-.035, .515)], 'ink'); shape([(-.045, .533), (0, .526), (.052, .546), (.035, .526), (0, .515)], 'white')
    shape([(.10, .72), (.145, .73), (.165, .60), (.175, .50), (.135, .55), (.115, .63)], 'blond'); shape([(-.10, .73), (-.145, .73), (-.165, .60), (-.18, .49), (-.13, .55), (-.115, .63)], 'hair', tint=1.2)
    lo = [(-.29, .85), (-.225, .735), (-.10, .700), (0, .720), (.10, .700), (.225, .735), (.29, .85)]; band(lo, [(-.285, .855), (-.21, .80), (-.12, .87), (0, .905), (.12, .87), (.21, .80), (.285, .855)], 'navy', tint=.6); band(lo, [(-.283, .855), (-.212, .757), (-.10, .722), (0, .742), (.10, .722), (.212, .757), (.283, .855)], 'brass')
    shape([(.12, .84), (.17, .93), (.25, .985), (.30, .97), (.26, .93), (.21, .87), (.16, .80)], 'clothteal'); shape(el(.135, .815, .022, .022, n=12), 'brass')
    shape(el(.20, .175, .030, .036, n=12), 'skin'); shape([(.19, .20), (.20, .205), (.275, .44), (.262, .44)], 'white', tint=.9); k.box((0, .073, .046), (.30, .055, .012), 'brass', bev=.008, bs=2, end='brass')
    k.rope([(-.25, h - .10, -.034), (0, h - .035, -.034), (.25, h - .10, -.034)], .008, 'rope', 6)
def bell(k):
    """washtub-sized, green, with a sleeping face pushed out of the metal"""
    H = .66; prof = [(0.0, .375), (.03, .385), (.07, .380), (.14, .335), (.26, .292), (.42, .268), (.56, .255), (.70, .240), (.84, .212), (.93, .165), (.98, .10), (1., .0)]
    R = lambda t: float(np.interp(t, [a for a, _ in prof], [b for _, b in prof])); G = lambda x, s: math.exp(-(x / s) ** 2)
    def face(a, t):   # a = angle from +z in radians, t = height 0..1
        x = a / .62; y = (t - .47) / .30; e = 0.
        if abs(x) > 1.35 or abs(y) > 1.35: return 0.
        ov = x * x + y * y * .82; e += .070 * smooth(1.25 - ov) ; e += .050 * G(x, .16) * G(y - .02, .34) * (1 - .3 * y); e += .022 * G(x, .22) * G(y + .22, .13)            # skull, nose, nostrils
        for s in (-1, 1): e -= .044 * G(x - s * .42, .23) * G(y - .22, .17); e += .034 * G(x - s * .42, .17) * G(y - .16, .10); e -= .016 * G(x - s * .42, .20) * G(y - .085 + .05 * (x - s * .42) ** 2 * 10, .028); e += .024 * G(x - s * .45, .30) * G(y - .43 - .06 * s * x, .07); e += .018 * G(x - s * .55, .2) * G(y + .15, .2)
        mo = (x / .30) ** 2 + ((y + .56) / .16) ** 2; e += .022 * G(math.sqrt(mo) - 1.1, .30); e -= .085 * smooth(1.25 - mo * 1.1); e += .02 * G(x, .25) * G(y + .92, .12); return e * .82
    na, nt = 80, 46; ts = np.concatenate([np.linspace(0, .16, 9)[:-1], np.linspace(.16, .82, 26), np.linspace(.82, 1, 11)[1:]]); nt = len(ts) - 1
    def outer(u, v):
        t = float(np.interp(v, np.linspace(0, 1, nt + 1), ts)); a = (u - .5) * TAU; r = R(t); r += face(a, t) * smooth((.93 - t) / .1)
        for c, w, q in ((.115, .010, .012), (.155, .010, .012), (.865, .010, .010)): r += q * G(t - c, w)
        lip = .010 * math.cos(a * 22) * G(t - .045, .03); r += lip; r *= 1 + .012 * math.sin(a * 2 + 1) + .006 * math.sin(a * 5 + t * 4); cr = G((a - 2.35) + .10 * math.sin(t * 22), .018) * smooth((.42 - t) / .1); r -= .020 * cr
        return V(math.sin(a) * r, .0 + t * H, math.cos(a) * r)
    k.surf(outer, na, nt, 'bronze', closeu=True, ulen=2.2, vlen=.95, tint=1)
    k.surf(lambda u, v: (lambda t, a: V(math.sin(a) * max(0, R(t * .93) * .90 - .0), t * H * .93, math.cos(a) * max(0, R(t * .93) * .90)))(v, -(u - .5) * TAU), 32, 12, 'bronze', closeu=True, ulen=1.6, vlen=.7, tint=.6) ; F0 = len(k.F) - 32 * 12
    # inner skin must face inwards; ring joins it to the lip
    for i in range(F0, len(k.F)): k.F[i] = k.F[i][::-1]; k.uv[i] = k.uv[i][::-1]
    k.sweep(k._circ((0, .004, 0), .357, Y, 48, 1.), rect(.045, .016, .006, 2), 'bronze', closed=True, tint=.9)
    k.rope([(0, .60, 0), (0, .30, .01), (.03, .09, .02)], .018, 'bronze', 8, tint=.7); k.ball((.035, .065, .022), .058, 'bronze', 12, 8, tint=.7)
    k.lathe([(.12, 0), (.11, .02), (.07, .035), (.06, .06)], (0, H - .01, 0), 'bronze', n=20)
    for i in range(6):   # crown loops shaped like fingers holding on
        a = TAU * i / 6 + .26; d = V(math.cos(a), 0, math.sin(a)); s = V(-d[2], 0, d[0]); path = [V(0, H + .175, 0) + d * .012, V(0, H + .172, 0) + d * .06, V(0, H + .13, 0) + d * .112 + s * .006, V(0, H + .07, 0) + d * .125 + s * .010, V(0, H + .015, 0) + d * .108 + s * .006, V(0, H - .012, 0) + d * .135]
        sm, sc = curve(path, 4, [1.0, 1.1, .92, 1.05, .82, .5]); k.sweep(sm, ring(.024, 10), 'bronze', up=s, scale=list(sc), tint=.95); k.poly([path[-1] + V(0, .014, 0) + s * .011, path[-1] + V(0, .010, 0) + d * .022, path[-1] + V(0, .014, 0) - s * .011, path[-1] + V(0, .016, 0) - d * .014], Y, .008, 'bone', tint=.55)
    k.torus((0, H + .155, 0), .034, .016, 'iron', X, 14, 8, wrapv=False)
    for i in range(34):   # barnacles gather on one side and along the lip
        a = k.rng.choice([2.6, 3.4, -1.9]) + k.rng.gauss(0, .38); t = min(.85, abs(k.rng.gauss(.02, .20)) + .03); p = outer(a / TAU + .5, float(np.interp(t, ts, np.linspace(0, 1, nt + 1)))); n = unit(V(math.sin(a), .25 if t > .15 else .5, math.cos(a))); r = k.r(.010, .026); k.lathe([(r, -.006), (r * .8, r * .5), (r * .5, r * .85), (r * .30, r * .8), (r * .22, r * .45), (0, r * .4)], p, 'barnacle', n, 8, tint=k.r(.75, 1.1))
# ------------------------------------------------------------------ second batch
import os, re
def fit(k, id, size=None):
    """scale to the Bounds in Items.cs, centred, standing on y = 0"""
    s = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Scripts/Core/Items.cs')).read(); m = re.search(r'I\("%s",.*?ItemSize\.\w+, Zone\.\w+, \w+, ([\d.]+)f, ([\d.]+)f, ([\d.]+)f' % id, s); b = [float(x) for x in m.groups()] if m else size
    A = np.concatenate(k.P); lo, hi = A.min(0), A.max(0); c = (lo + hi) / 2; q = np.array([b[0], b[2], b[1]]) * .985 / (hi - lo); q[2] = min(q[2], 1.1 * max(q[0], q[1])); print('  fit', id, 'natural', (hi - lo)[[0, 2, 1]].round(3), 'scale', q[[0, 2, 1]].round(2))
    for i in range(len(k.P)): k.P[i] = (k.P[i] - [c[0], c[1], lo[2]]) * q
def spyglass(k):
    """Pip's: the middle draw is bent, so it never quite closes"""
    d = Z; c = V(0, .038, 0); k.lathe([(.030, 0), (.037, .004), (.037, .03), (.033, .034), (.033, .17), (.036, .175), (.036, .195), (.030, .20)], c - Z * .21, 'leather', d, 20); [k.hoop(c + Z * z, .0355, w, .006, 'brass', Z, 20) for z, w in ((-.195, .034), (-.025, .03))]; k.lathe([(.031, 0), (.026, .002)], c - Z * .2115, 'china', d, 18)
    e = unit(V(.05, .01, 1)); k.lathe([(.0255, 0), (.0255, .10), (.028, .102), (.028, .122), (.0255, .124)], c - Z * .015, 'brass', e, 18); f = c - Z * .015 + e * .12; k.lathe([(.0205, 0), (.0205, .075), (.029, .080), (.031, .09), (.029, .105), (.012, .102), (0, .098)], f, 'brass', e, 18)
    [k.torus(c - Z * (.12 - i * .011), .036, .0055, 'rope', Z, 16, 5) for i in range(4)]; k.rope([c + V(.034, .0, -.10), c + V(.055, -.030, -.07), c + V(.060, -.032, .0), c + V(.045, -.032, .05), c + V(.040, -.032, .0), c + V(.047, -.031, -.06)], .0045, 'rope', 5)
def cookpot(k):
    r = .17; P0 = len(k.P); k.lathe([(0, .002), (r * .62, 0), (r * .86, .022), (r, .075), (r * 1.01, .15), (r * .96, .20), (r * 1.03, .215), (r * 1.05, .228), (r * 1.0, .235), (r * .93, .225), (r * .92, .15), (r * .9, .07), (r * .55, .03), (0, .028)], O, 'copper', n=28)
    q = k.P[P0]   # dents: one big one from being dropped down the hatch
    for a, y, w, dp in ((.7, .11, .07, .028), (2.6, .17, .045, .014), (4.4, .07, .05, .012)): p = np.array([math.cos(a) * r, math.sin(a) * r, y]); g = np.exp(-((q - p) ** 2).sum(1) / w ** 2); q[:, :2] -= np.outer(g * dp, [math.cos(a), math.sin(a)])
    for s in (-1, 1): k.box((s * (r + .012), .175, 0), (.012, .05, .05), 'iron', bev=.004, axis=1, end='iron'); [k.nail((s * (r + .018), .175, z), X * s, .007, 'iron', 6, .7) for z in (-.014, .014)]; k.torus((s * (r + .022), .205, 0), .013, .005, 'iron', X, 10, 5)
    k.sweep([V(math.cos(a) * (r + .024), .205 + math.sin(a) * .06, math.sin(a) * .135) for a in np.linspace(0, math.pi, 17)], ring(.0075, 7), 'iron', up=(0, .4, -1)); k.lathe([(.013, -.045), (.016, -.03), (.016, .03), (.013, .045)], (0, .265, .135), 'honey', X, 10)
def saw(k):
    y = .022; k.poly([(-.30, y, -.030), (.26, y, -.085), (.27, y, .055), (-.30, y, .035)], Y, .005, 'steel', grain=X, bev=.001)
    for i in range(24): x = -.295 + i * .0235; z = .035 + (.055 - .035) * (x + .30) / .57; k.poly([(x, y, z - .003), (x + .0225, y, z - .003), (x + .016, y, z + .015)], Y, .004, 'steel', grain=X)
    # closed handle, one horn broken off and pegged back on
    k.sweep([V(.255, y, -.05), V(.315, y, -.075), V(.375, y, -.058), V(.40, y, -.005), V(.372, y, .045), V(.315, y, .060), V(.262, y, .040), V(.246, y, -.005)], rect(.040, .032, .011, 3), 'honey', up=Y, closed=True); k.lathe([(.018, 0), (.015, .03), (.007, .045)], V(.392, y, .040), 'end', unit(V(.7, 0, .75)), 10, squash=.75); [k.lathe([(.007, -.018), (.007, .018)], (x, y, z), 'brass', Y, 8) for x, z in ((.262, -.03), (.256, .02))]
    k.hoop((.392, y, -.02), .0225, .03, .004, 'paintyellow', unit(V(-.35, 0, 1)), 14, squash=.85, bev=.001)
def harpoon(k):
    y = .045; k.lathe([(.022, -1.0), (.026, -.985), (.023, -.95), (.024, -.3), (.022, .2), (.020, .42)], (0, y, 0), 'honey', Z, 12, bend=lambda q: V(.010 * math.sin(q * 2.4), .004 * math.sin(q * 3), 0)); k.lathe([(.028, .36), (.030, .37), (.026, .46), (.014, .52), (.0115, .54), (.0115, .84), (.010, .86)], (.006, y, 0), 'iron', Z, 12)
    k.poly([(.006, y, 1.0), (.014, y, .95), (.075, y, .81), (.066, y, .795), (.016, y, .845), (-.004, y, .845), (-.054, y, .795), (-.063, y, .81), (-.002, y, .95)], Y, .014, 'steel', grain=Z, bev=.004)
    [k.torus((.007, y, .28 + i * .013), .0245, .0075, 'rope', Z, 12, 5) for i in range(6)]; k.torus((.010, y, -.30), .028, .008, 'rope', Z, 12, 5); k.rope([(.03, y, .35), (.055, y - .025, .22), (.060, y - .036, .02), (.050, y - .036, -.16), (.034, y - .01, -.29)], .008, 'rope', 6); coil(k, (-.052, .0, -.42), .05, .008, 3, 2, tail=False); k.rope([(.02, y, -.31), (.0, .01, -.37), (-.02, .01, -.40)], .008, 'rope', 6)
    for i, z in enumerate((-.62, -.56, -.50)): k.lathe([(.0245, 0), (.0245, .035)], (.004 - .010, y, z), 'paintred', Z, 12)
def cutlass(k):
    y = .055; t = np.linspace(0, 1, 13); c = [V(-.33 + .62 * u, y, .055 * math.sin(u * 2.4) - .02) for u in t][::-1]; wd = [.058, .060, .060, .061, .062, .063, .066, .070, .073, .070, .055, .034, .006]; k.sweep(c, (np.array([(-.5, .06), (.32, .11), (.5, 0), (.32, -.11), (-.5, -.06)]) * [1, .10], ['f', 'b', 'b', 'f', 'b']), 'steel', up=Y, end='steel', scale=np.stack([wd, np.linspace(1, .6, 13)], 1) * [1, 1.])
    g = c[0]; k.lathe([(.017, 0), (.020, .02), (.018, .06), (.021, .10), (.017, .125)], g - X * .015, 'leatherdark', unit(V(1, 0, -.12)), 12, squash=.85); k.lathe([(.016, 0), (.024, .008), (.022, .024), (.008, .032), (0, .033)], g + V(.108, 0, -.015), 'brass', unit(V(1, 0, -.12)), 12); [k.torus(g + V(.012 + i * .020, 0, -.0025 * i), .019, .0035, 'brass', unit(V(1, 0, -.12)), 12, 5) for i in range(5)]
    k.surf(lambda u, v: g + V(-.012 + .115 * u - .02 * (2 * v - 1) ** 2 * (1 - u), .052 * math.cos((v - .5) * 2.6) * (1 - .82 * u) * 1.0 - .012, .015 + .058 * math.sin((v - .5) * 2.6) * (1 - .75 * u) + .042), 8, 12, 'brass', .006, ulen=.12, vlen=.14); k.poly([g + V(-.018, a, b) for a, b in ((-.045, .03), (-.02, -.035), (.02, -.04), (.045, .02), (.035, .075), (-.03, .075))], X, .007, 'brass', bev=.002)
def docbag(k):
    w, h, d = .40, .24, .20
    def body(u, v): a = u * TAU; t = v; b = 1 - .06 * math.sin(math.pi * t); e = .62 if t < .06 else 1.; zz = d / 2 * (1 - .72 * smooth((t - .45) / .55)) * (1 + .10 * math.sin(math.pi * min(1, t * 1.4))); c, s = math.cos(a), math.sin(a); f = lambda q: math.copysign(abs(q) ** .42, q); m = .93 if t < .02 or t > .99 else 1; return V(f(c) * w / 2 * (1 - .05 * t) * m, .018 + h * t, f(s) * zz * m)
    k.surf(body, 40, 14, 'leather', closeu=True, ulen=1.1, vlen=.3); k.box((0, .02, 0), (w * .93, .022, d * .93), 'leatherdark', bev=.008, bs=2, end='leatherdark'); k.box((0, h + .012, 0), (w * .93, .02, .056), 'leatherdark', bev=.006, bs=2, end='leatherdark')
    for s in (-1, 1): k.sweep([(-w * .46, h - .01, s * .020), (-w * .46, h + .030, s * .017), (0, h + .034, s * .017), (w * .46, h + .030, s * .017), (w * .46, h - .01, s * .020)], rect(.016, .018, .005, 2), 'brass', up=(0, 0, s), end='brass'); [k.lathe([(.013, -.012), (.018, 0), (.016, .012)], (x * w * .42, .012, s * d * .40), 'brass', n=10) for x in (-1, 1)]
    k.box((0, h + .015, .032), (.05, .042, .014), 'brass', bev=.005, bs=2, end='brass'); k.lathe([(.011, 0), (.010, .008)], (0, h + .015, .038), 'ink', Z, 10)
    for s in (-1, 1): k.torus((s * .07, h + .035, 0), .012, .0045, 'brass', Z, 10, 5)
    k.sweep([(-.07, h + .042, 0), (-.066, h + .080, 0), (-.035, h + .100, 0), (.035, h + .100, 0), (.066, h + .080, 0), (.07, h + .042, 0)], ring(.012, 9), 'leatherdark', up=Z, scale=[.7, .9, 1.15, 1.15, .9, .7])
    # his label: ruled, straight, written for whoever finds it
    z = d / 2 * 1.075; n = unit(V(0, .05, 1)); k.poly([(-.085, .075, z), (.085, .075, z), (.085, .165, z - .004), (-.085, .165, z - .004)], n, .006, 'paper', bev=.001, tint=1.05)
    for y, L in ((.150, .13), (.131, .14), (.112, .10)):
        x = -L / 2
        while x < L / 2 - .01: q = k.r(.012, .026); k.box((x + q / 2, y, z + .0035), (q, .0065, .002), 'ink', bev=.0005, end='ink'); x += q + .006
    k.box((0, .092, z + .0035), (.15, .0016, .0015), 'red', bev=.0003, end='red'); [k.nail((x, y, z + .003), Z, .005, 'brass', 6, .6) for x in (-.078, .078) for y in (.082, .158)]
def concertina(k):
    c = V(0, .115, 0); R = .115; L = .115; hexa = lambda r, x, ph=0.: [c + V(x, r * math.sin(a), r * math.cos(a)) for a in np.arange(6) * TAU / 6]
    for s in (-1, 1): k.poly(hexa(R, s * L), X * s, .052, 'honey', end='leatherdark', bev=.008, grain=Z); k.poly(hexa(R * .80, s * (L + .029)), X * s, .006, 'end', grain=Z); k.poly(hexa(R * .55, s * (L + .033)), X * s, .004, 'ink', grain=Z)
    for s in (-1, 1): [k.lathe([(.0065, 0), (.0065, .012), (.005, .015)], c + V(s * (L + .034), y, z), 'white', X * s, 8) for y in (-.02, .008, .036) for z in ((-.045, -.015, .015, .045) if s > 0 else (-.045, -.015, .045))]; k.sweep([c + V(s * (L + .03), .0, -.078), c + V(s * (L + .058), 0, -.05), c + V(s * (L + .062), 0, .02), c + V(s * (L + .034), 0, .075)], rect(.026, .007, .002), 'leather', up=X * s, end='leather')
    pr = [(R * (.93 if i % 2 else .78), -.088 + .176 * i / 14) for i in range(15)]; P0 = len(k.P); k.lathe(pr, c, 'clothred', X, 24, up=Y)
    q = k.P[P0]; y, z = q[:, 2] - c[1], q[:, 1].copy(); a = np.arctan2(y, z); hx = math.cos(math.pi / 6) / np.cos((a % (math.pi / 3)) - math.pi / 6); q[:, 2] = c[1] + y * hx; q[:, 1] = z * hx; k.box(c + V(.02, .098, .012), (.055, .006, .05), 'linen', bev=.002, axis=0, end='linen')
def candlestick(k):
    k.lathe([(0, .002), (.075, 0), (.080, .006), (.076, .014), (.050, .022), (.036, .034), (.020, .046), (.017, .062), (.026, .070), (.028, .080), (.018, .092), (.0145, .13), (.017, .18), (.024, .192), (.018, .204), (.022, .216), (.046, .226), (.050, .234), (.046, .240), (.026, .238), (.024, .25), (.027, .285), (.029, .29), (.022, .292), (.020, .262), (0, .26)], O, 'silver', n=24, bend=lambda h: V(.010 * smooth(h / .3), 0, 0)); k.lathe([(.0185, 0), (.0190, .035), (.0165, .050), (.010, .054), (.008, .049), (0, .047)], (.0096, .262, 0), 'wax', n=12); k.lathe([(.002, 0), (.0025, .014)], (.0096, .310, 0), 'ink', unit(V(.3, 1, 0)), 6)
    for a, L in ((.5, .035), (1.3, .02), (4., .045)): d = V(math.cos(a), 0, math.sin(a)); p = V(.0096, .291, 0) + d * .026; k.sweep([p + V(0, .006, 0), p + d * .003 - Y * L * .5, p + d * .003 - Y * L], ring(.005, 6), 'wax', up=d, scale=[.8, .9, 1.2])
def hats(k):
    """four hats, one head: straw at the bottom, tarred sou'wester, Doc's topper, a woollen cap to finish"""
    k.lathe([(0, .004), (.17, .004), (.215, .0), (.222, .006), (.215, .012), (.115, .022), (.112, .075), (.098, .10), (0, .108)], O, 'straw', n=26, bend=lambda h: V(0, 0, 0)); q = k.P[-1]; a = np.arctan2(q[:, 1], q[:, 0]); r_ = np.hypot(q[:, 0], q[:, 1]); q[:, 2] += (.018 * np.sin(a * 2 + 1) + .018) * np.clip((r_ - .12) / .1, 0, 1); k.hoop((0, .045, 0), .1155, .028, .005, 'paintblue', n=26)
    c = V(.012, .080, -.006); ax = unit(V(.10, 1, -.05)); k.lathe([(.10, .0), (.168, -.006), (.174, .0), (.168, .007), (.112, .022), (.106, .055), (.075, .085), (0, .098)], c, 'oilskin', ax, 24); q = k.P[-1]; q[:, 2] += -.02 * np.clip((np.hypot(q[:, 0], q[:, 1]) - .11) / .06, 0, 1) * (np.sin(np.arctan2(q[:, 1], q[:, 0])) > 0)
    c = V(-.006, .145, .004); ax = unit(V(-.09, 1, .07)); k.lathe([(.088, .002), (.140, .004), (.148, .012), (.142, .016), (.094, .016), (.090, .03), (.094, .10), (.106, .165), (.104, .172), (.0, .170)], c, 'felt', ax, 26); q = k.P[-1]; k.hoop(c + ax * .036, .0935, .032, .005, 'clothred', ax, 26)
    q[:, 2] -= .016 * np.exp(-((q[:, 0] - .05) ** 2 + (q[:, 1] + .02) ** 2) / .0025) * (q[:, 2] > .28)
    c = V(-.022, .305, .016); ax = unit(V(.12, 1, .10)); k.lathe([(.090, 0), (.098, .004), (.100, .028), (.092, .034), (.086, .05), (.062, .078), (.025, .092), (0, .094)], c, 'stripe', ax, 22); k.ball(c + ax * .100, .022, 'clothred', 10, 7)
def spoon(k):
    pr = [(-.115, .0145, .005, .010), (-.105, .0165, .0055, .010), (-.08, .0115, .0055, .009), (-.03, .0085, .006, .0095), (.03, .008, .0065, .012), (.052, .012, .006, .012)]
    k.sweep([V(.006 * math.sin(z * 14), h, z) for z, _, _, h in pr], ring(1., 10), 'silver', up=Y, end='silver', scale=np.array([[a, b] for _, a, b, _ in pr]))
    def bowl(u, v): a = u * TAU; r = v; z = .085 + math.cos(a) * .040 * r * (1 + .10 * math.cos(a) * -1); return V(.006 * math.sin(z * 14) + math.sin(a) * .027 * r, .0035 + .0125 * r ** 2.2, z)
    k.surf(bowl, 24, 6, 'silver', .0035, closeu=True, ulen=.2, vlen=.04)
def blanket(k):
    """folded in a hurry: wool, two moth holes darned in the wrong colour"""
    for i, (w, d) in enumerate(((.47, .37), (.46, .36), (.475, .35), (.45, .36))):
        y = .004 + i * .044; k.surf(lambda u, v, i=i, w=w, d=d, y=y: (lambda a, sx, sz: V(sx * w / 2 * (1 - .025 * math.sin(a * 2 + i)) + .006 * i, y + .021 + (.021 + .007 * math.sin(u * 19 + i * 2) * math.sin(math.pi * v)) * (1 - 2 * v) * -1 * min(1, 1.6 * (1 - max(abs(sx), abs(sz)) ** 6) + .35), sz * d / 2))(u * TAU, *(lambda c, s_, q: (math.copysign(abs(c) ** .35, c) * q, math.copysign(abs(s_) ** .35, s_) * q))(math.cos(u * TAU), math.sin(u * TAU), math.sin(math.pi * (.02 + .96 * v)) ** .45)), 36, 10, 'wool' if i != 2 else 'woolstripe', closeu=True, ulen=1.6, vlen=.3)
    [k.plank((.235, y, z), (.25 + k.r(0, .012), y - .004, z + k.r(-.006, .006)), .008, .004, 'linen', up=Y, seg=1, bev=.001, end='linen') for y in (.115, .160) for z in np.linspace(-.15, .15, 15)]
    [k.plank((-.10 + .012 * i, .176, .06), (-.10 + .012 * i, .176, .10), .006, .004, 'clothred', up=Y, seg=1, bev=.001, end='clothred') for i in range(4)]; [k.plank((-.115, .178, .068 + .009 * i), (-.05, .178, .068 + .009 * i), .006, .004, 'clothred', up=Y, seg=1, bev=.001, end='clothred') for i in range(4)]
def rum(k):
    r = .14; k.lathe([(0, .004), (r * .86, 0), (r * .98, .02), (r, .10), (r * .98, .18), (r * .82, .245), (r * .48, .285), (r * .30, .30)], O, 'stonedark', n=24); k.lathe([(r * 1.005, .012), (r * 1.01, .10), (r * .995, .135)], O, 'stone', n=24); k.lathe([(r * .32, .295), (r * .28, .315), (r * .28, .335), (r * .36, .345), (r * .36, .358), (r * .26, .362)], O, 'stonedark', n=16); k.lathe([(.034, 0), (.040, .035), (.036, .042)], (0, .355, 0), 'end', unit(V(.08, 1, 0)), 10)
    k.sweep([(-.035, .325, 0), (-.085, .345, 0), (-.125, .325, 0), (-.132, .285, 0), (-.112, .245, 0)], ring(.015, 8), 'stonedark', up=Z, scale=[1, 1, 1, 1.1, 1.3]); k.torus((0, .306, 0), .043, .006, 'rope', Y, 14, 5); k.rope([(.043, .306, .01), (.075, .27, .06), (.09, .21, .10), (.088, .17, .115)], .004, n=5)
    n = unit(V(.55, .05, .84)); c = n * V(r, 0, r) * 1.02 + Y * .115; t = unit(np.cross(Y, n)); k.poly([c + t * a + Y * b for a, b in ((-.045, -.032), (.045, -.030), (.044, .034), (-.046, .032))], n, .004, 'paper', bev=.001, grain=t); [k.plank(c + t * a + Y * y + n * .004, c + t * b + Y * y + n * .004, .006, .002, 'ink', up=n, seg=1, bev=.0005, warp=0) for a, b, y in ((-.034, .030, .018), (-.034, .034, .003), (-.034, .008, -.012))]   # Doc's label, same hand as on his bag
def tar(k):
    r = .165; ws = 13
    for i in range(ws): a = TAU * i / ws; d = V(math.cos(a), 0, math.sin(a)); h = .27 + k.r(-.006, .006); k.sweep([d * .128 + Y * .004, d * .148 + Y * .14, d * .160 + Y * h], rect(.088, .022, .006, 2), 'plank' if i not in (3, 4, 8) else 'tar', up=d, end='end', scale=[[.80, 1], [.91, 1], [1, 1]])
    k.lathe([(0, .02), (.13, .02), (.13, .035), (0, .035)], O, 'plank', n=16); k.lathe([(.143, .205), (.146, .215), (.08, .222), (0, .216)], O, 'pitch', n=22, bend=lambda h: V(0, 0, 0))
    for y, q in ((.055, .147), (.205, .167)): k.hoop((0, y, 0), q, .030, .007, 'iron', n=24)
    for a, L, w in ((.9, .20, .040), (1.15, .11, .03), (3.6, .16, .036), (5.2, .07, .03)): d = V(math.cos(a), 0, math.sin(a)); k.sweep([d * .150 + Y * .268, d * .170 + Y * .278, d * .178 + Y * .26, d * (.176 - .03 * L) + Y * (.27 - L * .6), d * (.172 - .06 * L) + Y * (.27 - L)], ring(w * .5, 8), 'pitch', up=np.cross(d, Y), scale=[[.7, .4], [1, .5], [1, .5], [.7, .45], [.9, .6]])
    for s in (-1, 1): k.box((s * .165, .272, 0), (.022, .07, .045), 'plank', bev=.007, bs=2, axis=1)
    k.rope([(math.cos(a) * .172, .285 + .058 * math.sin(a), .045 * math.sin(a)) for a in np.linspace(0, math.pi, 15)], .010, n=7); d = unit(V(.35, 1, .30)); p = V(.02, .19, .01); k.lathe([(.013, 0), (.014, .10), (.012, .19), (.015, .205), (0, .21)], p, 'end', d, 9, squash=.8); k.lathe([(.017, -.0), (.020, .03), (.016, .045)], p, 'pitch', d, 9)
def ebarrel(k):
    """head knocked out, one hoop slipped, a rope becket to drag it by"""
    r, h = .335, .87; cask(k, O, r, h, 15, mat='honey', lid='plank', hoops=(.07, .27, .70, .93), lids=(.045,)); k.lathe([(r * .70, 0), (r * .855, .25), (r * .87, .45), (r * .80, .70), (r * .765, .765), (r * .785, .765), (r * .815, .70), (r * .885, .45), (r * .87, .25), (r * .72, 0)], Y * .05, 'plank', n=22, tint=.55)
    for s in (-1, 1): k.torus((s * r * .945, h * .80, 0), .035, .012, 'rope', X, 12, 6); k.rope([(s * r * .95, h * .77, 0), (s * (r + .008), h * .66, .015), (s * (r + .012), h * .60, .0)], .012, n=6)
def l_chart(k):
    """sheet that remembers being rolled; islands inked, one crossed out"""
    f = lambda u, v: V(-.30 + .60 * u, .004 + .030 * max(0, abs(u - .5) * 2 - .72) ** 1.3 * 5 + .004 * math.sin(v * 5 + u * 3), -.21 + .42 * v + .006 * math.sin(u * 6)); k.surf(f, 18, 8, 'paper', .003, ulen=.6, vlen=.42)
    for cu, cv, r, sd in ((.36, .42, .062, 0), (.62, .62, .045, 2), (.57, .28, .026, 4)): k.rope([f(cu + math.cos(a) * r * (1.2 + .3 * math.sin(3 * a + sd)) / .6, cv + math.sin(a) * r * (1 + .2 * math.sin(5 * a + sd)) / .42) + Y * .003 for a in np.linspace(0, TAU, 22, endpoint=False)], .0022, 'ink', 4, closed=True)
    q = [(.24, .80), (.30, .64), (.46, .62), (.53, .50), (.60, .58)]; [k.plank(f(*(np.array(a) + (np.array(b) - a) * t)) + Y * .003, f(*(np.array(a) + (np.array(b) - a) * (t + .2))) + Y * .003, .005, .002, 'clothred', seg=1, bev=.0005, warp=0, end='clothred') for a, b in zip(q[:-1], q[1:]) for t in (.05, .40, .75)]
    k.lathe([(.034, 0), (.037, .001), (.036, .0025), (.031, .003), (.030, .0018), (0, .0015)], f(.70, .24) + Y * .0015, 'stonedark', n=20, squash=.97)   # mug ring
def l_book(k):
    """the ship's log, mostly about him"""
    k.box((0, .034, 0), (.176, .050, .255), 'paper', bev=.004, warp=.001, end='paper', axis=2); [k.box((.0, y, 0), (.195, .009, .275), 'bookr', bev=.003, bs=2, end='bookr', axis=2) for y in (.0055, .0635)]; k.sweep([(-.094, .034, -.1375), (-.094, .034, .1375)], rect(.067, .014, .006, 3), 'bookr', up=(-1, 0, 0), end='bookr'); [k.box((-.1005, .034, z), (.006, .066, .010), 'bookr', bev=.002, axis=1) for z in (-.09, -.03, .03, .09)]
    [k.box((x, .069, z), (.032, .003, .032), 'brass', bev=.001, end='brass') for x in (.078,) for z in (-.118, .118)]; k.box((.0, .0692, .02), (.10, .002, .06), 'paper', bev=.0005, end='paper'); [k.plank((-.036, .0706, .036 - .014 * i), (.036 - .02 * (i == 2), .0706, .036 - .014 * i), .004, .001, 'ink', seg=1, bev=.0003, warp=0) for i in range(3)]; k.surf(lambda u, v: V(.02 + .012 * v, .034 - .004 * u, .127 + .06 * u), 5, 2, 'clothred', .002, ulen=.06, vlen=.012)
def l_bottle(k):
    k.lathe([(0, .012), (.045, .0), (.056, .006), (.058, .02), (.058, .155), (.052, .185), (.026, .215), (.0195, .235), (.0185, .272), (.024, .275), (.024, .285), (.018, .288)], O, 'bottle', n=20); k.lathe([(.0145, 0), (.0165, .022), (.015, .026)], (0, .278, 0), 'end', unit(V(.06, 1, .03)), 9); k.lathe([(.0588, .055), (.0592, .06), (.0592, .125), (.0588, .13)], O, 'paper', n=20); [k.sweep([V(math.sin(a) * .0598, y, math.cos(a) * .0598) for a in np.linspace(-.5, L, 5)], rect(.006, .0012, .0003), 'ink', up=Y) for y, L in ((.108, .45), (.092, .5), (.076, .1))]; k.lathe([(.024, 0), (.027, .006), (.022, .02)], (0, .262, 0), 'clothred', n=12)
def l_pan(k):
    """small stew pan on a bail; hangs from the galley rail until it does not"""
    r = .14; k.lathe([(0, .002), (r * .80, 0), (r * .96, .018), (r, .07), (r * 1.05, .085), (r * 1.05, .092), (r * .97, .092), (r * .93, .07), (r * .88, .024), (r * .7, .010), (0, .009)], O, 'copper', n=24)
    for s in (-1, 1): k.box((s * (r + .004), .068, 0), (.010, .034, .034), 'iron', bev=.003, axis=1, end='iron'); [k.nail((s * (r + .009), .068, z), X * s, .005, 'iron', 6, .7) for z in (-.010, .010)]
    k.sweep([V(math.cos(a) * (r + .012), .075 + .105 * math.sin(a) ** .85, 0) for a in np.linspace(0, math.pi, 17)], ring(.0055, 7), 'iron', up=Z)
def l_plate(k):
    k.lathe([(0, .004), (.055, .003), (.062, .0), (.068, .004), (.100, .020), (.110, .024), (.110, .028), (.100, .026), (.070, .011), (.060, .009), (0, .008)], O, 'china', n=28); q = k.P[-1]; a = np.arctan2(q[:, 1], q[:, 0]) - 1.1; q[:, :2] *= 1 - .10 * np.exp(-(a / .11) ** 2)[:, None]; [k.torus((0, .0245, 0), r, .0022, 'paintblue', Y, 32, 4) for r in (.103, .094)]
B2 = {'blanket': (blanket, (.5, .2, .4)), 'rum': (rum, (.3, .4, .3)), 'tar': (tar, (.36, .36, .36)), 'barrel': (ebarrel, (.7, .9, .7)),
 'spyglass': (spyglass, (.12, .1, .45)), 'pot': (cookpot, (.4, .3, .38)), 'saw': (saw, (.75, .06, .2)), 'harpoon': (harpoon, (.16, .1, 2.)), 'cutlass': (cutlass, (.8, .12, .2)), 'docbag': (docbag, (.42, .36, .24)), 'concertina': (concertina, (.36, .24, .24)), 'candlestick': (candlestick, (.17, .33, .17)), 'hats': (hats, (.45, .42, .45)), 'spoon': (spoon, (.07, .03, .26))}
def along(k):
    for i in range(len(k.P)): q = k.P[i]; k.P[i] = np.stack([-q[:, 1], q[:, 0], q[:, 2]], 1)
def _mk(id): fn, sz = B2[id]; return lambda k: (fn(k), along(k) if id in ('saw', 'cutlass') else None, fit(k, id, sz))
UNIQUE = {'prop_cannon': (cannon, 1024, .9), 'prop_barrel': (barrel, 1024, 1.2), 'prop_crate': (p_crate, 1024, .9), 'prop_lantern': (p_lantern, 512, .5), 'prop_wheel': (wheel, 1024, .7), 'prop_pump_handle': (pump_handle, 512, .5), 'prop_chest': (chest, 1024, 1.), 'ship_door': (door, 1024, 1.2),
          'item_water': (water, 1024, 1.), 'item_hardtack': (hardtack, 512, .6), 'item_limes': (limes, 512, .4), 'item_hammer': (hammer, 512, .5), 'item_lantern': (i_lantern, 512, .5), 'item_rope': (i_rope, 512, .5), 'item_sailcloth': (sailcloth, 1024, 1.1), 'item_oar': (oar, 512, .8), 'item_keg': (keg, 1024, 1.), 'item_pillow': (pillow, 512, .6), 'item_portrait': (portrait, 1024, 1.2), 'item_bell': (bell, 1024, 2.3)}
UNIQUE.update({'item_' + i: (_mk(i), 1024 if i in ('barrel', 'hats', 'docbag') else 512, .8) for i in B2})
LOOSE = {'loose_chart': (l_chart, (.60, .034, .42)), 'loose_book': (l_book, (.2, .07, .28)), 'loose_bottle': (l_bottle, (.12, .30, .12)), 'loose_pan': (l_pan, (.3, .19, .3)), 'loose_plate': (l_plate, (.22, .028, .22))}
def _ml(n): fn, sz = LOOSE[n]; return lambda k: (fn(k), fit(k, n, sz))
UNIQUE.update({n: (_ml(n), 512, .7) for n in LOOSE})
def _sized(fn, id, sz): return lambda k: (fn(k), fit(k, id, sz))
for n, sz in (('item_water', None), ('item_hardtack', None), ('item_pillow', None), ('item_portrait', None), ('prop_chest', (.95, .65, .60)), ('prop_crate', (.90, .78, .84)), ('prop_cannon', (.88, .905, 1.72))):   # keep handles and tassels inside the collider
    fn, px, cut = UNIQUE[n]; UNIQUE[n] = (_sized(fn, n[5:] if n[:4] == 'item' else n, sz), px, cut)
