"""Tight texture packing by trying every position on a grid (Blender's own packer left two thirds of the sheet empty)."""
import numpy as np
def raster(p, res):
    """p: (n,3,2) triangles in grid units, starting at 0. Returns a boolean picture, one cell fatter than the shape."""
    w, h = np.ceil(p.max((0, 1))).astype(int) + 3; m = np.zeros((h, w), bool)
    for a, b, c in p + 1:
        lo = np.floor(np.minimum(np.minimum(a, b), c)).astype(int); hi = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1; X, Y = np.meshgrid(np.arange(lo[0], hi[0]) + .5, np.arange(lo[1], hi[1]) + .5); ok = np.ones(X.shape, bool); s = np.sign((b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])) or 1
        for u, v in ((a, b), (b, c), (c, a)): e = v - u; l = np.hypot(*e) + 1e-9; ok &= s * (e[0] * (Y - u[1]) - e[1] * (X - u[0])) / l > -.75
        m[lo[1]:hi[1], lo[0]:hi[0]] |= ok[:h - lo[1], :w - lo[0]]
    f = m.copy(); f[1:] |= m[:-1]; f[:-1] |= m[1:]; f[:, 1:] |= m[:, :-1]; f[:, :-1] |= m[:, 1:]; return f
def pack(uv, lab, res=600, start=.86, say=print):
    ids = np.unique(lab); isl = []
    for i in ids:
        t = np.where(lab == i)[0]; p = uv[t]; q = p.reshape(-1, 2); c = q.mean(0); best = None
        for a in np.linspace(0, np.pi / 2, 19)[:-1]:
            R = np.array([[np.cos(a), -np.sin(a)], [np.sin(a), np.cos(a)]]); s = np.ptp((q - c) @ R.T, axis=0).prod(); best = (s, R) if best is None or s < best[0] - 1e-12 else best
        z = (p - c) @ best[1].T; z -= z.min((0, 1)); isl.append((t, z))
    area = sum(np.abs(np.cross(z[:, 1] - z[:, 0], z[:, 2] - z[:, 0])).sum() / 2 for _, z in isl); sc = np.sqrt(start * res * res / area) * .86
    big = sorted(((round(float(np.ptp(z, axis=(0, 1)).max() * sc)), len(t), int(t[0])) for t, z in isl), reverse=True)[:6]; say('largest islands (cells, tris, first)', big)
    while True:
        O = np.zeros((res, res), np.float32); out = np.zeros_like(uv); ms = [(t, z * sc) for t, z in isl]; ms.sort(key=lambda q: -np.ptp(q[1], axis=(0, 1)).max() * 1 - np.ptp(q[1], axis=(0, 1)).min() * .5); ok = True; FO = None
        for t, z in ms:
            cand = None
            if FO is None: FO = np.fft.rfft2(O)
            for r in (0, 1):
                y = z if r == 0 else np.stack([z[..., 1].max() - z[..., 1], z[..., 0]], -1); m = raster(y, res); h, w = m.shape
                if h > res or w > res: continue
                hit = np.fft.irfft2(FO * np.conj(np.fft.rfft2(m, (res, res))), (res, res))[:res - h + 1, :res - w + 1]; fy, fx = np.where(hit < .5)
                if not len(fy): continue
                k = np.argmin(np.maximum(fy + h, fx + w) * 1000 + fy + fx); s = max(fy[k] + h, fx[k] + w)
                if cand is None or s < cand[0]: cand = (s, fy[k], fx[k], y, m)
            if cand is None: ok = False; break
            _, a, b, y, m = cand; O[a:a + m.shape[0], b:b + m.shape[1]] += m; FO = None; out[t] = (y + 1 + np.array([b, a])) / res
        if ok: say('packed at scale', round(sc, 3), 'filled', round(float(np.abs(np.cross(out[:, 1] - out[:, 0], out[:, 2] - out[:, 0])).sum() / 2), 3)); return out
        sc *= .965
