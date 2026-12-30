"""For the map one draws oneself: a few burnt sticks, and a sheet of bark off one of the giant trees. The map itself is made in the game (ChartShow)."""
from models import *
from tackle import barkp
def barkside(n, e):
    """the inside of the bark, smooth and pale, with long fibres"""
    a = n.noise(e.P, (60, 8, 6), 3); b = n.noise(e.P, (5, 5, 5), 2); c = n.ramp(a, [(.3, lin('#a9794a')), (.5, lin('#c89a66')), (.7, lin('#dcb584'))], True); return dict(col=n.mix(n.mul(n.step(b, .56, .66), .35), c, lin('#8a5f38')), rough=.8, h=n.mul(a, .25))
paint.MATS.update({'char': [paint.plain('#201d1c', .82, .5, .6, 16, spots='#4a4644')], 'char_end': [paint.plain('#39332f', .95, .6, .5, 20, spots='#8f8880')], 'bark_out': [barkp('#7d6148', '#4a3727', .5)], 'bark_in': [barkside]})
def charcoal(k):
    for a, b, r in (((-.035, .018, -.10), (-.022, .017, .095), .017), ((.030, .016, -.085), (.022, .017, .105), .015), ((-.012, .043, -.075), (.018, .041, .080), .014)):
        a, b = np.asarray(a, float), np.asarray(b, float); tube(k, [a, a * .7 + b * .3 + V(.004, 0, 0), a * .35 + b * .65 + V(-.004, .002, 0), b], [r * .82, r, r * .95, r * .7], 7, 'char', 'char_end')
def bark(k, w=.58, d=.44, n=12, m=6, t=.009):
    """curling up at two sides, torn along the others"""
    rg = np.random.default_rng(4); e0, e1 = rg.uniform(-.018, .018, n + 1), rg.uniform(-.018, .018, n + 1)
    def at(i, j, up):
        u = i / n * 2 - 1; v = j / m * 2 - 1; z = v * d / 2 + (e1[i] if j == m else e0[i] if j == 0 else 0); return V(u * w / 2 * (1 - .05 * u * u), .006 + .058 * abs(u) ** 3 + .004 * math.sin(5 * v + 3 * u) + .004 + (t if up else 0), z)
    P = [at(i, j, up) for up in (0, 1) for j in range(m + 1) for i in range(n + 1)]; N = (n + 1) * (m + 1); I = lambda i, j, s: s * N + j * (n + 1) + i; F = []; UV = []; M = []; S = []
    for s in (0, 1):
        for j in range(m):
            for i in range(n): q = [I(i, j, s), I(i + 1, j, s), I(i + 1, j + 1, s), I(i, j + 1, s)]; q = q[::-1] if s else q; F.append(tuple(q)); UV.append([(P[x][0] + s * 2, P[x][2], .5) for x in q]); M.append('bark_in' if s else 'bark_out'); S.append(s)
    rim = [(i, 0) for i in range(n)] + [(n, j) for j in range(m)] + [(i, m) for i in range(n, 0, -1)] + [(0, j) for j in range(m, 0, -1)]
    for x, (a, b) in enumerate(zip(rim, rim[1:] + rim[:1])): F.append((I(*a, 0), I(*a, 1), I(*b, 1), I(*b, 0))); UV.append([(x * .05 + 5, 0, .5), (x * .05 + 5, t, .5), (x * .05 + 5.05, t, .5), (x * .05 + 5.05, 0, .5)]); M.append('bark_out'); S.append(2)
    k.add(P, F, UV, M, tint=1., isl=S)
ALL.update({'item_charcoal': (charcoal, 256), 'item_bark': (bark, 512)})
