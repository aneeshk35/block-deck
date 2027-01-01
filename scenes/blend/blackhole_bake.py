"""Event Horizon: bakes everything about the black hole that never changes (the camera is locked).
bash tools/blender.sh blend/blackhole_bake.py [maps] [disc] [planet]     units: M = 1 (horizon r = 2, photon sphere r = 3, disc from r = 6)
Light paths: u'' = -u + 3u^2 (u = 1/r) in the plane through camera and hole, so one table over (view angle, orbit angle) serves every pixel.
 t0 disc hit x,y of the first crossing (R16G16, /192+.5)   t1 same for the second crossing, box around the hole at 2x   t2 disc gas (4 detail bands, polar, tiles)
 t3 glow, half size   t4 row 0: sky bending against angle from the hole   t5 photon ring box   t6 planet (slopes, albedo, height)"""
import sys, os, struct, numpy as np
from bdl import *
from bdl import _put
from math import *
A = sys.argv[1:]; OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'looks', 'blackhole') + os.sep
if not A: A = ['maps', 'disc', 'planet']
W, H = 3000, 1920; CX, CY = 2510., 1128.; D = 110.; INC = radians(6.2); ROLL = radians(9.5); SH = 190.
THC = asin(3 * sqrt(3) * sqrt(1 - 2 / D) / D); F = SH / tan(THC); BOX = 460.   # box half size, px
C = np.array([D * cos(INC), 0, D * sin(INC)]); fw = -C / D; rt = np.cross(fw, [0, 0, 1.]); rt /= np.linalg.norm(rt); up = np.cross(rt, fw)
Rv = rt * cos(ROLL) - up * sin(ROLL); Uv = up * cos(ROLL) + rt * sin(ROLL)   # left end of the disc rises
def sm(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
def emit(r): return 3.3 * sm(5.7, 7.6, r) * (8 / np.maximum(r, 1)) ** 2.2 * (1 - sm(55, 88, r))
def dop(r, bz): g = np.sqrt(np.maximum(1 - 3 / np.maximum(r, 3.05), .02)) / (1 - bz * np.maximum(r, 3.) ** -1.5); return g ** 1.7
def heat(r):
    k = np.clip(np.log(np.maximum(r, 5) / 6.) / log(8.), 0, 1)[..., None]; a, b, c = np.array([1., .86, .68]), np.array([1., .60, .27]), np.array([1., .36, .115])
    return np.where(k < .4, a + (b - a) * k / .4, b + (c - b) * (k - .4) / .6)
if 'maps' in A:
    # table u(theta, phi)
    NT, NP, PM = 7000, 3600, 4.6 * pi; s = np.linspace(-1, 1, NT); TM = radians(48)
    th = np.where(s < 0, THC * (1 - np.abs(s) ** 3), THC + (TM - THC) * np.abs(s) ** 3); th = np.maximum(th, 1e-5)
    h = PM / (NP - 1); u = np.full(NT, 1 / D); v = u * sqrt(1 - 2 / D) / np.tan(th); T = np.empty((NT, NP), np.float32); T[:, 0] = u; esc = np.full(NT, np.nan)
    f = lambda a: -a + 3 * a * a
    for i in range(1, NP):
        o = u.copy(); live = (u > -.5) & (u < .7)
        k1, l1 = v, f(u); k2, l2 = v + h / 2 * l1, f(u + h / 2 * k1); k3, l3 = v + h / 2 * l2, f(u + h / 2 * k2); k4, l4 = v + h * l3, f(u + h * k3)
        u = np.where(live, u + h / 6 * (k1 + 2 * k2 + 2 * k3 + k4), u); v = np.where(live, v + h / 6 * (l1 + 2 * l2 + 2 * l3 + l4), v)
        e = (o > 0) & (u <= 0) & np.isnan(esc); esc[e] = (i - 1 + (o / (o - u + 1e-12))[e]) * h; T[:, i] = u
    # sky: bending = theta - psi, psi = pi - phi_escape, stored against cbrt((th-thc)/(TM-THC))
    n = 4096; x = np.linspace(0, 1, n); ok = ~np.isnan(esc) & (th > THC); d = np.interp(THC + (TM - THC) * x ** 3, th[ok], (th - (pi - esc))[ok]); L = np.zeros((2, n, 4), '<f4'); L[..., 0] = d; _put(OUT + 't4.bdl', n, 2, 2, L.tobytes()); print('bend at 2,5,20 thc', [float(np.interp(k * THC, th[ok], (th - pi + esc)[ok])) for k in (1.2, 2, 5)])
    def rays(X, Y):
        d = fw + ((X - CX) / F)[..., None] * Rv + ((CY - Y) / F)[..., None] * Uv; return d / np.linalg.norm(d, axis=-1, keepdims=True)
    def hits(X, Y, ks):
        d = rays(X, Y); c = d @ fw; t = np.arccos(np.clip(c, -1, 1)); e1 = -fw; e2 = d - c[..., None] * fw; e2 /= np.maximum(np.linalg.norm(e2, axis=-1, keepdims=True), 1e-9)
        # orbit point = r (cos phi e1 + sin phi e2); plane z = 0
        ph = np.mod(np.arctan2(-e1[2], e2[..., 2]), pi); a = np.where(t < THC, -np.cbrt(np.maximum(1 - t / THC, 0)), np.cbrt(np.maximum((t - THC) / (TM - THC), 0))); fi = np.clip((a + 1) / 2 * (NT - 1), 0, NT - 1.001); i = fi.astype(int); fi -= i; out = []
        for k in ks:
            p = ph + k * pi; fj = p / h; j = np.minimum(fj.astype(int), NP - 2); fj = fj - j
            uu = (T[i, j] * (1 - fj) + T[i, j + 1] * fj) * (1 - fi) + (T[i + 1, j] * (1 - fj) + T[i + 1, j + 1] * fj) * fi
            r = np.where(uu > .5, 2., 1 / np.maximum(uu, 1 / 95.)); q = np.cos(p)[..., None] * e1 + np.sin(p)[..., None] * e2; out.append((r, q[..., :2] * r[..., None]))
        bz = np.cross(np.broadcast_to(C, d.shape), d)[..., 2] / sqrt(1 - 2 / D); return out, bz
    enc = lambda q: np.clip(np.round((q / 192 + .5) * 65535), 0, 65535).astype('<u2').tobytes()
    X, Y = np.meshgrid(np.arange(W) + .5, np.arange(H) + .5); full = np.zeros((H, W, 2), np.float32); em = np.zeros((H, W, 3), np.float32)
    for y in range(0, H, 240):
        ((r, q),), bz = hits(X[y:y + 240], Y[y:y + 240], [0]); full[y:y + 240] = q; em[y:y + 240] = heat(r) * (emit(r) * dop(r, -bz))[..., None]
    _put(OUT + 't0.bdl', W, H, 35, enc(full))
    n = int(BOX * 4); g = np.arange(n) / 2 + .25 - BOX; X, Y = np.meshgrid(g + CX, g + CY); (_, (r, q)), bz = hits(X, Y, [0, 1]); _put(OUT + 't1.bdl', n, n, 35, enc(q))
    e2 = heat(r) * (emit(r) * dop(r, -bz))[..., None]; e2 = e2.reshape(n // 2, 2, n // 2, 2, 3).mean((1, 3)); y0, x0 = int(CY - BOX), int(CX - BOX); hh = min(H - y0, n // 2); ww = min(W - x0, n // 2)
    # the disc hides what is behind it
    a1 = np.clip(em[y0:y0 + hh, x0:x0 + ww].max(-1, keepdims=True) * 2, 0, .92); em[y0:y0 + hh, x0:x0 + ww] += e2[:hh, :ww] * (1 - a1)
    # third and fourth crossings: the photon ring, 8 x 8 samples per pixel
    m = int(BOX); ring = np.zeros((m * 2, m * 2, 3), np.float32); K = 8; ss = (np.arange(K) + .5) / K
    for y in range(0, m * 2, 40):
        Y, X = np.meshgrid((np.arange(y, y + 40)[:, None] + ss).ravel() + CY - BOX, (np.arange(m * 2)[:, None] + ss).ravel() + CX - BOX, indexing='ij')
        t = np.hypot(X - CX, Y - CY); s_ = np.abs(t - SH) < 14
        if not s_.any(): continue
        (_, _, (r3, _), (r4, _)), bz = hits(X[s_], Y[s_], [0, 1, 2, 3]); v3 = np.zeros(X.shape + (3,), np.float32); v3[s_] = np.minimum(1.6, heat(r3) * (emit(r3) * dop(r3, -bz))[..., None] + heat(r4) * (emit(r4) * dop(r4, -bz))[..., None]); ring[y:y + 40] = v3.reshape(40, K, m * 2, K, 3).mean((1, 3))
    save_hdr(OUT + 't5.bdl', ring); print('ring max', ring.max())
    # glow: wide soft light around everything bright, half size
    e = np.minimum(em, 9).reshape(H // 2, 2, W // 2, 2, 3).mean((1, 3)); P = 512; e = np.pad(e, ((P, P), (P, P), (0, 0)), mode='edge') ; fy, fx = np.fft.fftfreq(e.shape[0])[:, None], np.fft.rfftfreq(e.shape[1])[None]; k = (fx * fx + fy * fy) * 2 * pi * pi
    K = .06 * np.exp(-k * 4 ** 2) + .035 * np.exp(-k * 16 ** 2) + .022 * np.exp(-k * 60 ** 2) + .026 * np.exp(-k * 170 ** 2); gl = np.stack([np.fft.irfft2(np.fft.rfft2(e[..., c]) * K, e.shape[:2]) for c in range(3)], -1)[P:-P, P:-P]; save_hdr(OUT + 't3.bdl', np.maximum(gl, 0))
    open(OUT + 'cam.hlsl', 'w').write('static const float2 HC=float2(%g,%g);static const float SHR=%g,FL=%.3f,THC=%.7f,TMX=%.7f,BOXR=%g;\nstatic const float3 BX=float3(%.7f,%.7f,%.7f);// orbital momentum of the light: dot(BX,float3(1,(p-HC)/FL)), then normalise\n' % ((CX, CY, SH, F, THC, TM, BOX) + tuple(-np.cross(C, w)[2] / sqrt(1 - 2 / D) for w in (fw, Rv, -Uv))))
    print(F, THC, open(OUT + 'cam.hlsl').read())
if 'disc' in A:
    # gas: filtered noise that tiles in angle and radius, bent by itself into filaments
    w, hh = 4096, 2048; rng = np.random.default_rng(5); fy = np.fft.fftfreq(hh)[:, None] * hh; fx = np.fft.rfftfreq(w)[None] * w
    def band(ax, ay, p):   # ax, ay = typical number of waves around / across
        k = np.sqrt((fx / ax) ** 2 + (fy / ay) ** 2); s = k ** 1.0 / (1 + k ** (p + 1.0)); n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((hh, w))) * s, (hh, w)); return (n / n.std()).astype(np.float32)
    def warp(a, dx, dy):
        y, x = np.mgrid[0:hh, 0:w].astype(np.float32); x += dx; y += dy; i, j = np.floor(y).astype(int), np.floor(x).astype(int); fi, fj = y - i, x - j; i0, i1, j0, j1 = i % hh, (i + 1) % hh, j % w, (j + 1) % w
        return (a[i0, j0] * (1 - fj) + a[i0, j1] * fj) * (1 - fi) + (a[i1, j0] * (1 - fj) + a[i1, j1] * fj) * fi
    wx, wy = band(4, 9, 3.2), band(5, 14, 3.); o = []
    for ax, ay, p, am, rid in ((3, 11, 2.6, 26, 0), (7, 55, 2.6, 18, .5), (15, 170, 2.6, 12, .6), (34, 430, 2.8, 7, .45)):
        n = band(ax, ay, p); r_ = 1 - np.abs(band(ax, ay * .8, p + .3)) * 1.25; r_ = (r_ - r_.mean()) / r_.std(); n = n * (1 - rid) + r_ * rid; n /= n.std(); o.append(np.clip(warp(n, wx * 60, wy * am) / 6 + .5, 0, 1))
    save_mask(OUT + 't2.bdl', np.stack(o, -1)); save_png(OUT + '../../renders/shots/blackhole_gas.png', np.concatenate([a[:500, :1600] for a in o[:3]]))
if 'planet' in A:
    w, hh = 4096, 2048; rng = np.random.default_rng(11); la = (np.arange(hh) + .5) / hh * pi; lo = (np.arange(w) + .5) / w * 2 * pi
    P = np.stack([np.sin(la)[:, None] * np.cos(lo)[None], np.broadcast_to(np.cos(la)[:, None], (hh, w)), np.sin(la)[:, None] * np.sin(lo)[None]], -1).astype(np.float32)
    G = rng.random((64, 64, 64)).astype(np.float32)
    def n3(p):
        i = np.floor(p).astype(np.int32); f = p - i; f = f * f * (3 - 2 * f); i &= 63; j = (i + 1) & 63; r = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): r = r + G[(j if a else i)[..., 0], (j if b else i)[..., 1], (j if c else i)[..., 2]] * (f[..., 0] if a else 1 - f[..., 0]) * (f[..., 1] if b else 1 - f[..., 1]) * (f[..., 2] if c else 1 - f[..., 2])
        return r
    def fb(p, o, g=.5, ridge=False):
        s = 0; a = 1; t = 0
        for i in range(o): n = n3(p + i * 7.3); n = 1 - np.abs(2 * n - 1) if ridge else n; s = s + a * n; t += a; a *= g; p = p * 2.03
        return s / t
    wa = fb(P * 2.2 + 9, 4); q = P + .35 * (wa[..., None] - .5); hgt = .42 * fb(q * 2.2, 9, .44) + .10 * fb(q * 4 + 3, 8, .45, True) ** 2; alb = .5 + .9 * (fb(q * 3.1 + 20, 9, .55) - .5) + .5 * (wa - .5)
    # craters: large old ones first, worn and slightly uneven; younger ones cut into them
    wob = (fb(P * 5 + 40, 4) - .5) * .55 + (fb(P * 19 + 11, 4) - .5) * .30
    for R in np.sort(np.minimum(.0046 * rng.random(9000) ** -.58, .13))[::-1]:
        z = rng.uniform(-1, 1); a = rng.uniform(0, 2 * pi); v = np.array([sqrt(1 - z * z) * cos(a), z, sqrt(1 - z * z) * sin(a)]); y = acos(z) / pi * hh; ry = int(R * 2.2 / pi * hh) + 2; y0, y1 = max(0, int(y) - ry), min(hh, int(y) + ry); sn = max(sin(acos(z)), .02); rx = min(int(R * 2.4 / sn / (2 * pi) * w) + 2, w // 2 - 1); xi = np.arange(int(a / 2 / pi * w) - rx, int(a / 2 / pi * w) + rx) % w
        d = np.linalg.norm(P[y0:y1][:, xi] - v, axis=-1) / R; d = d * (1 + wob[y0:y1][:, xi] * min(1, R / .02)); age = rng.random(); big = sm(.02, .07, R); dep = min(R, .045) * (1.15 - .75 * age ** 1.5) * (1 - .35 * big)
        fl = .25 + .45 * big; bowl = -1 + (1 + .30) * sm(fl, 1.04, d); rim = .30 * np.exp(-np.maximum(d - 1.04, 0) * 4.2); e = np.where(d < 1.04, bowl, rim) + .28 * big * np.exp(-(d / .11) ** 2); e = e * dep * (1 - sm(1.6, 2.2, d))
        s = hgt[y0:y1]; o = s[:, xi]; k = (1 - age * .5) * .8 * (1 - sm(.55, 1.05, d)); m = o[d < 1.1].mean() if (d < 1.1).any() else 0; s[:, xi] = o * (1 - k) + m * k + e * .9
        s = alb[y0:y1]; ray = np.exp(-np.maximum(d - .8, 0) * 2.2) * (1 - sm(1.5, 2.2, d)); s[:, xi] = s[:, xi] + (.16 * ray * (1 - age) ** 3 - .04 * (1 - sm(.7, 1, d))) * (1 - .6 * big)
    sl = np.maximum(np.sin(la), .05)[:, None]; gx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) / (2 * 2 * pi / w) / sl; gy = np.gradient(hgt, axis=0) / (pi / hh); print('slope', gx.std(), gy.std(), alb.mean(), alb.std(), hgt.min(), hgt.max())
    save_mask(OUT + 't6.bdl', np.stack([gx * .28 / 1.2 + .5, gy * .28 / 1.2 + .5, alb, (hgt - hgt.min()) / np.ptp(hgt)], -1))
