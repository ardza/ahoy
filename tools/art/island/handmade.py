"""What is made ashore for the hands: a coil of vines, a spear, a torch, and the notebook held open."""
from hut import *
import shore
def vines(k):
    """a coil, thrown together, with the leaves still on it"""
    rg = np.random.default_rng(6); p = []
    for i in range(6 * 14 + 1): a = i / 14 * TAU; q = int(i / 14); r = .150 + .020 * math.sin(q * 2.4) + .012 * math.sin(3 * a + q); p.append(V(math.cos(a) * r * 1.04, .030 + .013 * q + .012 * math.sin(2 * a + q * 1.7), math.sin(a) * r))
    tube(k, p, np.linspace(.017, .012, len(p)), 6, 'vine')
    for i in range(3): a = i * 2.1 + .5; k.torus(V(math.cos(a) * .155, .066, math.sin(a) * .150), .047, .009, 'vine', V(-math.sin(a), .1, math.cos(a)), 11, 5)
    for i in range(12): a = i * TAU / 12 + rg.uniform(-.2, .2); r = rg.uniform(.13, .19); d = V(math.cos(a) * (1 if i % 3 else -1), .45, math.sin(a) * (1 if i % 3 else -1)); leaf(k, V(math.cos(a) * r, .085, math.sin(a) * r), d, Y + d * .2, .095, .070, 'vine_leaf2' if i % 3 == 0 else 'vine_leaf', 470 + (i % 3 == 0), droop=.5, thick=.006)
    tube(k, [V(.15, .05, .03), V(.20, .03, .09), V(.185, .012, .16)], [.012, .010, .006], 5, 'vine')
def spear(k):
    """the straightest branch, peeled and cut to a long point, the point hardened in the fire"""
    z = np.linspace(-.90, .66, 14); P = [V(.006 * math.sin(t * 4 + 1), .035 + .005 * math.sin(t * 6), t) for t in z]; r = np.interp(z, [-.9, -.86, 0, .66], [.016, .020, .0205, .0175]) * (1 + .04 * np.sin(z * 31)); tube(k, P, r, 9, 'branch_wood', 'branch_end')
    a = P[-1]; q = [a - Z * .02, a + V(0, 0, .05), a + V(.001, -.001, .13), a + V(0, 0, .20)]; tube(k, q, [.0185, .0165, .0105, .0055], 9, 'pole_wood', 'pole_wood'); tube(k, [q[2] + Z * .02, q[3], a + V(0, 0, .245)], [.0092, .0060, .0012], 8, 'charred', 'charred')
    L = [];
    for i in range(7 * 9 + 1): t = i / 9 * TAU; L.append(V(.006 + math.cos(t) * .0225, .035 + math.sin(t) * .0225, -.08 + i / 63 * .115))
    k.rope(L, .0052, 'rope', 5); k.rope([L[-1], L[-1] + V(.012, -.004, .03), L[-1] + V(.010, -.022, .055)], .0045, 'rope', 5)
def torch(k):
    """a stout end of branch with cloth wound round it, black with what it burns"""
    P = [V(0, 0, 0), V(.006, .15, .004), V(-.003, .33, -.004), V(.002, .50, 0)]; tube(k, curve(P, 1), np.linspace(.019, .023, 7)[:len(curve(P, 1))] if len(curve(P, 1)) <= 7 else np.linspace(.019, .023, len(curve(P, 1))), 8, 'branch_wood', 'branch_end')
    prof = [(.020, .0), (.036, .012), (.047, .05), (.050, .10), (.046, .16), (.034, .205), (.014, .222), (0, .224)]; k.lathe(prof, (.002, .455, 0), 'torch_cloth', n=14)
    for i, y in enumerate((.485, .535, .59, .635)): k.torus(V(.002, y, 0), (.044, .050, .049, .043)[i], .0085, 'torch_wrap', unit(V(.22 * (1 if i % 2 else -1), 1, .15)), 16, 5)
    for i in range(2): k.torus(V(.002, .452 + .016 * i, 0), .026, .006, 'rope', unit(V(.1, 1, .06 * i)), 12, 5)
    k.surf(lambda u, v: V(.040 + .012 * u + .008 * math.sin(3 * v), .47 - .075 * v, -.016 + .032 * u), 2, 4, 'torch_wrap', .004)
def notebook(k):
    """open in the middle, pages up: leather with a worn edge, two thick halves of paper that fall away from the spine, a strap with its end hanging out"""
    for s in (-1, 1):
        k.sweep([V(s * .079, .005, -.108), V(s * .079, .004, 0), V(s * .079, .005, .108)], rect(.150, .006, .002), 'book_leather', up=Y, end='book_leather')
        page = lambda u, v, s=s: V(s * (.002 + .137 * u), .010 + .020 * math.sin(math.pi * min(1., .16 + u * .84)) ** .7 + .001 * math.sin(7 * v), -.099 + .198 * v)
        P = []; n = 9
        for v in (0., 1.):
            for i in range(n): P.append(page(i / (n - 1), v))
            for i in range(n): p = page(i / (n - 1), v); P.append(V(p[0], .008, p[2]))
        m = 2 * n; F = [(i, i + 1, m + i + 1, m + i) for i in range(n - 1)] + [(n + i, n + i + 1, m + n + i + 1, m + n + i) for i in range(n - 1)] + [(n - 1, m + n - 1, m + 2 * n - 1, 2 * n - 1), (0, m, m + n, n)] + [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)] + [(m + i, m + i + 1, m + n + i + 1, m + n + i) for i in range(n - 1)]
        I = 2 * (n - 1); U = [[(P[i][0], P[i][2], .5) if q < I else (P[i][2], P[i][1], 0.) if q < I + 2 else (P[i][0], P[i][1], 0.) for i in f] for q, f in enumerate(F)]; k.add(P, F, U, 'book_paper', tint=1.)
    k.sweep([V(0, .004, -.110), V(0, .001, 0), V(0, .004, .110)], rect(.022, .007, .002), 'book_leather', up=Y, end='book_leather'); k.sweep([V(-.03, .030, .02), V(-.028, .031, .10), V(-.022, .016, .128), V(-.014, -.02, .134)], rect(.009, .0015, .0004), 'book_ribbon', up=Y, end='book_ribbon')
    # what somebody has drawn: a few lines of pencil that need not be read
    rg = np.random.default_rng(7)
    for s in (-1, 1):
        for i in range(5):
            z = -.072 + .034 * i; x0 = .022 + rg.uniform(0, .008); x1 = .085 + rg.uniform(0, .035); q = [V(s * x, .0118 + .020 * math.sin(math.pi * min(1., .16 + (x - .002) / .137 * .84)) ** .7, z + rg.uniform(-.0015, .0015)) for x in np.linspace(x0, x1, 5)]; k.sweep(q, rect(.0022, .0012, .0002), 'pencil', up=Y, end='pencil')
paint.MATS.update({'charred': [paint.plain('#241c18', .8, .3, .6, 30)], 'torch_cloth': [paint.plain('#2b211b', .72, .4, .8, 24, spots='#120d0b')], 'torch_wrap': [paint.plain('#5a4632', .85, .4, .7, 30, spots='#2a1f17')], 'book_leather': [paint.plain('#6b3d25', .55, .3, .5, 40, spots='#452616')], 'book_paper': [paint.plain('#ead9b0', .9, .10, .3, 60, spots='#d3bb87')], 'book_ribbon': [paint.plain('#8e2f2a', .7, .2, .4, 60)], 'pencil': [paint.plain('#5b5048', .8, .1, .2, 30)]})
ALL.update({'item_vine': (vines, 512), 'item_spear': (spear, 512), 'item_torch': (torch, 512), 'loose_notebook': (notebook, 512)})
