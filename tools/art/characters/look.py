"""Look-dev: render the detailed sculpt straight from the shapes. look.py <captain|pip> [low] [face]"""
import sys, os, time; sys.path.insert(0, os.path.dirname(__file__)); import kit, cast, numpy as np; from kit import *
who = sys.argv[1]; low = 'low' in sys.argv; t = time.time(); sc = reset(); J, P, info = getattr(cast, who)(); print('sculpt', round(time.time() - t, 1)); tot = 0
for p in P:
    n = sum(len(f) - 2 for f in p.F); V, F = p.V, p.F; ob = make(p.name, V, F); attr(ob, 'col', p.col); attr(ob, 'prop', p.prop); attr(ob, 'flow', p.flow); ob.data.materials.append(material(p.kind)); tot += len(p.low[1]) * 2 if p.low else p.tris
    print(p.name, len(V), 'low', len(p.low[1]) if p.low else p.tris)
print('approx tris', tot); studio(sc); hc = info['H'][1]; h = 1.0 if who == 'captain' else .85; t = time.time(); O = []
if 'face' not in sys.argv:
    for y in (0, 35, 90, 180): O.append(OUT + '/l%d.png' % y); shot(sc, O[-1], y, (0, 0, h), 5.6, 23, 3, (420, 640), 16)
    grid(O, 4, OUT + '/%s_look.jpg' % who)
O = []
for y in (0, 40): O.append(OUT + '/f%d.png' % y); shot(sc, O[-1], y, (0, -hc[2], hc[1] + .03), 2.4, 20, 0, (700, 700), 24)
grid(O, 2, OUT + '/%s_face.jpg' % who); print('render', time.time() - t)
