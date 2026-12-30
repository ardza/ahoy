"""Things for the captain's hands that came after the ship's own list."""
from models import *
from models import _w
def spade():
    """dark worn iron, bare and bright at the cutting edge, with sand dried on where it digs. f = 0 at the shaft, 1 at the edge"""
    def f(n, e):
        p, z, nz = world(n); a = n.noise(p, (9,) * 3, 3); b = n.noise(p, (22,) * 3, 2, off=(3, 1, 4)); w = n.add(e.f, n.mul(n.m('SUBTRACT', b, .5), 1.15)); sand = n.mul(n.mul(n.step(w, .66, .86), .85), n.step(e.f, .985, .95)); c = n.ramp(n.add(n.mul(a, .7), n.mul(b, .3)), [(.3, lin('#4c4a4d')), (.55, lin('#747276')), (.75, lin('#8d6a4e'))], True)
        c = n.mix(n.step(e.f, .955, .985), c, lin('#c9ccd0')); return dict(col=n.mix(n.mul(e.cav, .3), n.mix(sand, c, n.mix(b, lin('#b98a52'), lin('#d9b47c'))), lin('#2b2422')), rough=n.add(.42, n.mul(sand, .5)), metal=n.mul(n.m('SUBTRACT', 1., sand), .75), h=n.add(n.mul(sand, .8), n.mul(b, .3)), dist=.003)
    return f
paint.MATS['spade'] = [spade()]
def shovel(k):
    """a sailor's shovel for sand and ballast, lying on its back along z, blade towards +z. One corner of the blade is turned up: it met the ballast stones"""
    y = .062; bow = lambda q: V(.006 * math.sin(q * 5), .004 * math.sin(q * 3 + 1), 0)
    k.lathe([(.0215, -.520), (.0205, -.44), (.0215, -.20), (.0225, .02), (.0225, .16)], (0, y, 0), 'honey', Z, 12, bend=bow); g = -.548   # crosspiece, rounder where the palm sits
    k.lathe([(.012, -.084), (.0195, -.076), (.0215, -.04), (.0235, 0), (.0215, .04), (.0195, .076), (.012, .084)], (0, y, g), 'honey', X, 12); k.lathe([(.026, -.034), (.029, -.028), (.0285, .018), (.0235, .030)], (0, y, -.500), 'iron', Z, 12)
    k.lathe([(.0236, 0), (.0242, .004), (.0242, .046), (.0236, .05)], (.004, y + .001, -.17), 'teal', Z, 12)   # the ship's own mark
    def blade(u, v):
        x = 2 * v - 1; w = (.112 + .014 * math.sin(min(1, u / .7) * math.pi / 2)) * (1 - .62 * max(0, (u - .62) / .38) ** 2.2); z = .235 + .340 * u - .030 * x * x * u ** 3; up = .030 * abs(x) ** 2.2 * (1 - .35 * u) + .030 * (1 - u) ** 3 + .010 * u ** 2; turned = max(0, x - .1) ** 2 * max(0, u - .55) ** 1.5; return V(x * w - .04 * turned, .010 + up + .17 * turned, z - .09 * turned)
    k.surf(blade, 14, 14, 'spade', .008, ulen=.34, vlen=.24, f=(.5, .5)); f_ = [i for i in range(len(k.uv)) if k.mat[i] == 'spade']; base = k.nv - len(k.P[-1]); zz = -k.P[-1][:, 1]
    for i in f_: k.uv[i] = [(u[0], u[1], float(np.clip((zz[v - base] - .235) / .340, 0, 1)), u[3]) for u, v in zip(k.uv[i], k.F[i])]
    k.sweep([V(.003, y, .10), V(.002, y - .001, .18), V(0, y - .014, .25), V(0, y - .030, .32), V(0, .021, .40)], ring(1., 12), 'iron', scale=np.array([[.030, .030], [.032, .031], [.031, .022], [.024, .012], [.008, .004]]), end='iron')   # socket running out into a rib
    for s in (-1, 1): k.box(V(s * .068, .049, .236), (.082, .012, .026), 'iron', bev=.004, end='iron')   # where a boot presses
    for z in (.13, .185): k.lathe([(.007, -.0345), (.007, .0345)], (0, y, z), 'brass', X, 7)
ALL['item_shovel'] = (shovel, 512)
