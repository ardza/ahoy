"""The spring: a rock basin with a bed of dark sand and pebbles, a wet lip in the cleft behind it and a notch in front where it runs out. The water itself is not in here.
Needs the island's ground lowered under it: at most y -.12 within .72 of the middle."""
from models import *
from models import _w
import sites
from shore import crag, B1, B2, B3
WATER = .17; LIP = V(.02, .455, -.585); LAND = V(.02, WATER, -.47); NOTCH = .30   # height of the water, front edge of the lip, where the water lands, half angle of the outlet
def bed(n, e):
    """dark wet sand with small stones pressed into it, darkest where it is deepest; pale at the edge of the water"""
    p, h, nz = sites.world(n); a = n.noise(p, (4, 4, 4), 3); b = n.noise(p, (23, 23, 23), 2, off=(4, 1, 2)); c = n.ramp(a, [(.32, lin('#4a3a2a')), (.52, lin('#6b553b')), (.70, lin('#8a6f4b'))], True)
    c = n.mix(n.mul(n.step(b, .56, .62), .75), c, lin('#8f8069')); c = n.mix(n.mul(n.step(b, .42, .36), .65), c, lin('#33302c')); c = n.mix(n.mul(n.step(h, .10, -.03), .55), c, lin('#1f2a28')); return dict(col=c, rough=.42, h=n.add(n.mul(a, .4), n.mul(n.step(b, .54, .66), .6)), dist=.010)
def wetstone(low, high):
    low, high = lin(low), lin(high)
    def f(n, e): p, h, nz = sites.world(n); a = n.noise(p, (5, 5, 5), 3); c = n.ramp(a, [(.3, low), (.7, high)], True); c = n.mix(n.mul(n.step(e.f, .5, .95), .35), c, mul(high, 1.5)); g = n.mul(n.step(n.noise(p, (3.4, 3.4, 3.4), 3, off=(2, 7, 1)), .54, .66), n.step(nz, -.1, .5)); return dict(col=n.mix(n.mul(g, .6), c, lin('#3b4a24')), rough=n.add(.22, n.mul(a, .18)), h=n.mul(a, .6), dist=.008)
    return f
paint.MATS.update({'spring_bed': [bed], 'spring_wet': [wetstone('#4c3629', '#7e5c45')], 'spring_dark': [paint.plain('#17110f', .5, .3, .5, 6)], 'pebble_a': [paint.plain('#7f6c58', .4, .3, .4, 14)], 'pebble_b': [paint.plain('#a8977c', .4, .3, .4, 14)], 'pebble_c': [paint.plain('#4b4541', .35, .3, .4, 14)]})
RINGS = [(1.06, -.30), (1.05, .02), (.99, .20), (.89, .262), (.80, .245), (.72, .14), (.56, .045), (.36, -.015), (.17, -.038)]; N_ = 44
def wob(a, r): return 1 + .045 * math.sin(2 * a + .8) + .035 * math.sin(5 * a + 2) + (.03 * math.sin(9 * a + 1) if r > .7 else 0)
def out(a): a = abs((a + math.pi) % TAU - math.pi); return float(np.clip((NOTCH - a) / .16, 0, 1))
def basin(q, a):
    """the surface at ring q (may lie between two) and angle a"""
    i = min(int(q), len(RINGS) - 2); t = q - i; r = RINGS[i][0] * (1 - t) + RINGS[i + 1][0] * t; y = RINGS[i][1] * (1 - t) + RINGS[i + 1][1] * t; o = out(a); y += (.022 * math.sin(3 * a + 1.1) * max(0, 1 - abs(q - 3.) / 2.)); y = y * (1 - o) + min(y, WATER - .028 - .05 * max(0, 3 - q)) * o; m = wob(a, r); return V(math.sin(a) * r * m, y, math.cos(a) * r * m)
def outline(n=60):
    """where the still water ends: at the wall all round, and at the outer edge of the rim in the outlet"""
    P = []
    for j in range(n):
        a = j / n * TAU; best = None
        for q in np.linspace(8, 1.6, 200):
            p = basin(q, a); best = p
            if p[1] >= WATER: break
        P.append((round(float(best[0]), 3), round(float(best[2]), 3)))
    return P
def worn(k, at, size, mat, yaw, seed, n=4, tint=1., p=6):
    """a stone the water has rolled: a few flat faces that melt into each other"""
    rg = np.random.default_rng(seed); a0 = rg.uniform(0, 360); P = [(a0 + 72 * i + rg.uniform(-14, 14), rg.uniform(-6, 14), rg.uniform(.92, 1.)) for i in range(5)] + [(a0 + 40 + 120 * i, rg.uniform(42, 56), rg.uniform(.90, .98)) for i in range(3)] + [(0, 90, 1.), (0, -90, 1.)]; stone(k, at, size, mat, P, n, p, yaw=yaw, floor=-.30, tint=tint)
def spring(k):
    n = N_; m = len(RINGS); P = [basin(q, j / n * TAU) for q in range(m) for j in range(n)] + [V(0, -.040, 0), V(0, -.31, 0)]; c = m * n; F = []; M = []; I = []
    for q in range(m - 1):
        for j in range(n): F.append((q*n+j, q*n+(j+1)%n, q*n+n+(j+1)%n, q*n+n+j)); M.append('spring_rock' if q < 3 else 'spring_wet' if q < 5 else 'spring_bed'); I.append(0 if q < 3 else 1 if q < 5 else 2)
    l = (m - 1) * n
    for j in range(n): F += [(l+j, l+(j+1)%n, c), ((j+1)%n, j, c + 1)]; M += ['spring_bed', 'spring_dark']; I += [2, 3]
    rim = lambda i: i // n if i < c else 9
    U = [[((i % n if i < c else 0) / n * TAU * 1.0 + (TAU if c not in f and (i % n) == 0 and max(x % n for x in f if x < c) == n - 1 else 0), sum(np.hypot(RINGS[w + 1][0] - RINGS[w][0], RINGS[w + 1][1] - RINGS[w][1]) for w in range(min(rim(i), m - 1))), .35) if g < 2 else (P[i][0], P[i][2], .1) for i in f] for f, g in zip(F, I)]
    k.add(P, F, U, M, tint=1., isl=I)
    rg = np.random.default_rng(6)
    # worn stones of uneven size sunk into the rim, shoulder to shoulder, none in the outlet
    for i, (d, s, h) in enumerate(((29, .36, .27), (55, .54, .42), (84, .38, .26), (111, .56, .44), (138, .34, .28), (221, .36, .28), (243, .52, .40), (270, .36, .24), (296, .58, .46), (326, .40, .28), (345, .24, .20))):
        a = math.radians(d); r = .965 * wob(a, .95); worn(k, (math.sin(a) * r, .05 + h * .20, math.cos(a) * r), (s, h, s * .72), 'spring_rock', a + (-.2, .15, .05, -.1)[i % 4], i, 4 if s > .5 else 3, (.96, 1.06, .88, 1.)[i % 4])
    # the cleft: a tall stone on either side, a dark one behind, and what carries the slab the water comes over
    worn(k, (-.46, .20, -.86), (.64, .94, .58), 'spring_rock', .35, 21, 5); worn(k, (.51, .16, -.84), (.62, .78, .56), 'spring_rock', 2.7, 22, 5, .95); worn(k, (.03, .26, -1.02), (.46, .74, .32), 'spring_wet', .1, 23, 4); worn(k, (.02, .10, -.75), (.42, .58, .28), 'spring_wet', 0., 24, 4, 1., 14)
    q = [(-.20, 0), (-.19, .052), (-.11, .050), (-.060, .012), (.060, .010), (.11, .046), (.19, .056), (.20, 0)]; Z0, Z1 = -.93, LIP[2]; lift = lambda z: LIP[1] - .012 + (z - Z1) * -.10; A = [V(.02 + x, lift(z) + y - (.045 if y == 0 else 0), z - (.02 if y == 0 and z == Z1 else 0)) for z in (Z0, (Z0 + Z1) / 2, Z1) for x, y in q]; w = len(q); F = [(g*w+i, g*w+(i+1)%w, g*w+w+(i+1)%w, g*w+w+i) for g in (0, 1) for i in range(w)] + [tuple(range(w)), tuple(range(2 * w, 3 * w))]
    k.add(A, F, [[(A[i][0] + 1, A[i][2] + A[i][1], .9 if A[i][1] - lift(A[i][2]) > .04 else .2) for i in f] for f in F], 'spring_wet', tint=1., isl=[0] * (2 * w) + [1, 2])   # a slab with a worn channel
    for i in range(24):   # pebbles on the bed
        a = i * GOLD + .7; r = .64 * math.sqrt((i + .6) / 24); s = rg.uniform(.045, .115) * (1.25 if r > .45 else 1.); y = float(np.interp(r, [.17, .36, .56, .72], [-.038, -.015, .045, .14])); k.ball(V(math.sin(a) * r, y + s * .10, math.cos(a) * r), s * .62, ('pebble_a', 'pebble_b', 'pebble_c', 'pebble_a', 'pebble_c')[i % 5], 7, 4, axis=unit(V(math.sin(i * 5.), 5, math.cos(i * 3.))), flat=.50, squash=rg.uniform(.72, .95))
    for i, (x, z, s) in enumerate(((.03, .98, .26), (-.16, 1.02, .17), (.18, 1.03, .16))): worn(k, (x, WATER - .115 - .02 * i, z), (s * 1.3, .17, s), 'spring_wet', i * 1.3, 30 + i, 3)
    for x, z in ((-1.0, -.42), (1.0, -.46), (.93, .56)):   # green where there is fresh water
        for i in range(5): a = i * TAU / 5 + x * 2 + z; frond(k, V(x, .02, z), a, 74 + k.r(-6, 6), -30 + k.r(-8, 8), .50 * k.r(.85, 1.1), .10, 'fern_leaf', 5, 5, web=.02, sweep=.12, thick=.010, stalk=.12, fold=(.1, .45), shape=(.55, .7), UL=1., UW=.2)
ALL['isle_spring'] = (spring, 1024)
