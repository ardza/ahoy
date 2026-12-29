"""The review pictures, drawn from the exported FBX with its baked textures. preview.py <captain|pip> [poses] [run]"""
import subprocess; from poses import *
who = sys.argv[1]; what = sys.argv[2:] or ['card']; sc = reset(); arm, ob = bring(who); studio(sc); big = who == 'captain'; mid = .95 if big else .82; dist = 6.4 if big else 5.7
def shotat(c, f, yaw, tgt, d, res, spp, i, fov=20, pitch=3):
    a = use(arm, c); sc.frame_set(int(a.frame_range[0] + f)); P = OUT + '/v%02d.png' % i; shot(sc, P, yaw, tgt, d, fov, pitch, res, spp); return P
if 'card' in what:
    c, f = ('idle', 20) if big else ('wave', 44); P = [shotat(c, f, y, (0, 0, mid), dist, (560, 700), 64, i) for i, y in enumerate((0, 90, 180))]; b = arm.matrix_world @ arm.pose.bones['head'].head; P.append(shotat(c, f, 18, (b.x, b.y, b.z + .17), 2.5, (560, 700), 96, 3)); grid(P, 4, PREV + '/%s.jpg' % who)
if 'poses' in what:
    K = dict(captain='idle:98 run:4 sprint:4 carry_idle:41 carry_run:4 aim:0 throw:6 brace:10 stumble:11 fall:4 swim:10 grab:6 cheer:15 slide:0', pip='cling:0 wave:20 leap:15 run:3 sit:60 cheer:11')[who].split()
    P = [shotat(*[(c, float(f)) for c, f in [q.split(':')]][0], 32, (0, 0, mid), 6.9 if big else 6., (360, 440), 32, 10 + i) for i, q in enumerate(K)]; grid(P, 7 if big else 6, PREV + '/%s_poses.jpg' % who)
if 'run' in what:
    n = 14 if big else 12; P = []
    for i in range(n):
        A_ = [shotat('run', i, y, (0, 0, mid), 6.4, (300, 380), 24, 40 + k) for k, y in enumerate((180, 90))]; grid(A_, 2, OUT + '/run_%02d.png' % i)
    print('frames in', OUT)
