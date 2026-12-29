"""The review pictures, drawn from the exported FBX with its baked textures. preview.py <captain|pip|oda|doc> [poses] [run]"""
import subprocess; from poses import *
who = sys.argv[1]; what = sys.argv[2:] or ['card']; sc = reset(); arm, ob = bring(who); studio(sc); big = who == 'captain'; mid, dist = dict(captain=(.95, 6.4), pip=(.82, 5.7), oda=(.92, 6.1), doc=(1.02, 6.7))[who]
def shotat(c, f, yaw, tgt, d, res, spp, i, fov=20, pitch=3):
    a = use(arm, c); sc.frame_set(int(a.frame_range[0] + f)); P = OUT + '/v%02d.png' % i; shot(sc, P, yaw, tgt, d, fov, pitch, res, spp); return P
if 'card' in what:
    c, f = dict(captain=('idle', 20), pip=('wave', 44), oda=('cheer', 52), doc=('cheer', 4))[who]; P = [shotat(c, f, y, (0, 0, mid), dist, (560, 700), 64, i) for i, y in enumerate((0, 90, 180))]; b = arm.matrix_world @ arm.pose.bones['head'].head; P.append(shotat(c, f, 18, (b.x, b.y, b.z + (.24 if who == 'doc' else .17)), 3.0 if who == 'doc' else 2.6 if who == 'oda' else 2.5, (560, 700), 96, 3)); grid(P, 4, PREV + '/%s.jpg' % who)
if 'poses' in what:
    K = dict(captain='idle:98 run:4 sprint:4 carry_idle:41 carry_run:4 aim:0 throw:6 brace:10 stumble:11 fall:4 swim:10 grab:6 cheer:15 slide:0', oda='work:0 work:18 turn:9 run:3 leap:13 leap:32 sit:92 cheer:39 down:8 down:23 swim:17 refuse:31', doc='work:34 work:66 turn:12 run:3 leap:13 leap:32 sit:58 cheer:25 down:8 down:24 swim:16 refuse:30', pip='cling:0 wave:20 leap:15 run:3 sit:60 cheer:11')[who].split()
    P = [shotat(*[(c, float(f)) for c, f in [q.split(':')]][0], 32, (0, 0, mid), 6.9 if big or who == 'doc' else 6., (360, 440), 32, 10 + i) for i, q in enumerate(K)]; grid(P, 7 if big else 6, PREV + '/%s_poses.jpg' % who)
if 'run' in what:
    n = 14 if big else 12; P = []
    for i in range(n):
        A_ = [shotat('run', i, y, (0, 0, mid), 6.4, (300, 380), 24, 40 + k) for k, y in enumerate((180, 90))]; grid(A_, 2, OUT + '/run_%02d.png' % i)
    print('frames in', OUT)
