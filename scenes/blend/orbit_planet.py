"""Orbital Station: planet maps (height, moisture, city lights, clouds) that tile in longitude.  bash tools/blender.sh blend/orbit_planet.py [scale]"""
import sys, os, numpy as np, time
from concurrent.futures import ThreadPoolExecutor
from bdl import *
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = os.path.join(ROOT, 'looks', 'orbit')
SC = float(sys.argv[1]) if len(sys.argv) > 1 else 1.0
W, H = int(4608 * SC), int(3072 * SC); LON, LAT = 6.0, 5.2      # units: 10 degrees; x tiles every 6 units
rs = np.random.RandomState(11); PERM = rs.permutation(4096).astype(np.int32); GA = rs.rand(4096) * 2 * np.pi; GX, GY = np.cos(GA).astype(np.float32), np.sin(GA).astype(np.float32)
def perlin(x, y, per, sd):
    xi = np.floor(x); yi = np.floor(y); fx = (x - xi).astype(np.float32); fy = (y - yi).astype(np.float32); xi = xi.astype(np.int32) % per; yi = yi.astype(np.int32); x1 = (xi + 1) % per
    g = lambda a, b: PERM[(PERM[(a + sd * 131) & 4095] + b * 57 + sd * 17) & 4095]
    u = fx * fx * fx * (fx * (fx * 6 - 15) + 10); v = fy * fy * fy * (fy * (fy * 6 - 15) + 10)
    def d(a, b, ox, oy): h = g(a, b); return GX[h] * (fx - ox) + GY[h] * (fy - oy)
    a = d(xi, yi, 0, 0); b = d(x1, yi, 1, 0); c = d(xi, yi + 1, 0, 1); e = d(x1, yi + 1, 1, 1)
    p = a + u * (b - a); q = c + u * (e - c); return (p + v * (q - p)) * 1.5
def fbm(x, y, f, o, sd, gain=.5, ridge=False, lac=2):
    s = 0; a = 1.; w = 0
    for i in range(o):
        n = perlin(x * f, y * f, int(6 * f), sd + i * 7)
        if ridge: n = 1 - 2 * np.abs(n)
        s = s + a * n; w += a; a *= gain; f *= lac
    return s / w
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def rows(fn):
    n = 32; ys = np.array_split(np.arange(H), n)
    def job(r):
        X, Y = np.meshgrid((np.arange(W) + .5) / W * LON, (r + .5) / H * LAT); return fn(X, Y)
    with ThreadPoolExecutor(16) as ex: res = list(ex.map(job, ys))
    return [np.concatenate(z) for z in zip(*res)] if isinstance(res[0], tuple) else np.concatenate(res)
t0 = time.time()
# ---- land
def land(X, Y):
    wx = X + .45 * fbm(X, Y, 1, 5, 1); wy = Y + .45 * fbm(X + 3, Y, 1, 5, 2)
    c = fbm(wx, wy, .5, 11, 3, .54) * 1.25 - .015
    r = fbm(wx + .05 * fbm(X, Y, 8, 3, 9), wy, 3, 8, 5, .56, True); m = sm(-.05, .35, fbm(X, Y, 1, 3, 6) + .4 * c)
    h = c * 1.1 + sm(.02, .3, c) * m * np.clip(r, 0, 1) ** 1.6 * .75
    isl = sm(.32, .6, fbm(X, Y, 2, 7, 14, .6)) * sm(.0, -.2, c) * .3          # island chains
    h = np.maximum(h, isl + c * .25 + .0)
    mo = .5 + .9 * fbm(wx, wy, 1, 7, 8, .55) + .25 * np.cos((Y - 2.4) * 1.5) * .5
    return h.astype(np.float32), mo.astype(np.float32)
h, mo = rows(land); print('land', time.time() - t0, h.min(), h.max(), (h > 0).mean())
# ---- clouds: noise carried along a swirling wind, so it curls and streaks like weather
cy = [(1.3, 1.25, .80, 1), (4.35, 3.3, .60, 1), (2.8, 4.2, .42, -1), (5.5, 1.2, .40, 1)]
def psi(X, Y): return .42 * fbm(X, Y, 1, 3, 21, .42) + .010 * fbm(X, Y, 5, 2, 25)
def vel(X, Y):
    e = .01; a = psi(X, Y); vx = (psi(X, Y + e) - a) / e; vy = -(psi(X + e, Y) - a) / e; vx = vx + .30 * np.sin(Y * 1.9)
    for cx, cc, r, s in cy:
        dx = (X - cx + 3) % 6 - 3; dy = Y - cc; d2 = (dx * dx + dy * dy) / (r * r); k = 1.9 * s * np.exp(-d2 * 2.2) / (d2 * 1.2 + .10); vx = vx - dy * k + dx * abs(k) * .16; vy = vy + dx * k + dy * abs(k) * .16
    return vx, vy
def trace(steps, T):                                           # where the air at each point came from (on a coarse grid; the displacement is smooth)
    gw, gh = 1152, 768; res = {}
    def job(r):
        X, Y = np.meshgrid(np.arange(gw) / gw * LON, r / (gh - 1) * LAT); x, y = X.copy(), Y.copy(); dt = T / steps; out = []
        for i in range(steps):
            a, b = vel(x, y); a2, b2 = vel(x - a * dt * .5, y - b * dt * .5); x = x - a2 * dt; y = y - b2 * dt
            if i in (steps // 6, steps // 2): out += [x - X, y - Y]
        return out + [x - X, y - Y]
    with ThreadPoolExecutor(16) as ex: z = list(ex.map(job, np.array_split(np.arange(gh), 32)))
    return [np.concatenate(k) for k in zip(*z)]
D = trace(40, .50)
def up(d, X, Y):
    gh, gw = d.shape; u = X / LON * gw; v = np.clip(Y / LAT * (gh - 1), 0, gh - 1.001); i = u.astype(int); j = v.astype(int); a, b = u - i, v - j; i1 = (i + 1) % gw; i %= gw
    return (d[j, i] * (1 - a) + d[j, i1] * a) * (1 - b) + (d[j + 1, i] * (1 - a) + d[j + 1, i1] * a) * b
def clouds(X, Y):
    d = [up(k, X, Y) for k in D]; ax, ay, mx, my, x, y = X + d[0], Y + d[1], X + d[2], Y + d[3], X + d[4], Y + d[5]
    big = fbm(x, y, 1, 3, 31, .5); band = fbm(x * 1., y, 3, 7, 35, .58); mids = fbm(mx, my, 8, 7, 41, .62); fine = fbm(ax, ay, 32, 5, 47, .64); lump = np.abs(fbm(ax, ay, 24, 5, 53, .6))
    cov = big * 1.5 + .10
    for cx, cc, r, s in cy:
        dx = (X - cx + 3) % 6 - 3; dy = Y - cc; q = np.sqrt(dx * dx + dy * dy) / r; an = np.arctan2(dy, dx); lg = np.log(q + .06); arm = .5 + .5 * np.cos(2 * an - s * 7.5 * lg + 2.2 * big + 1.6 * band); fil = fbm(np.cos(an - s * 3.6 * lg) * 1.2 + 9, np.sin(an - s * 3.6 * lg) * 1.2 + q * 2.2, 3, 6, 93, .6)
        cov = cov + np.exp(-(q / .85) ** 2 * 1.4) * (.36 + .16 * arm + .60 * fil + .25 * mids) + .5 * np.exp(-(q / .22) ** 2) - 1.6 * np.exp(-(q / .045) ** 2)
    dens = cov + .85 * band + .50 * mids + .24 * fine - .35 * lump
    thick = sm(.02, .85, dens) ** 1.15
    pm = sm(-.12, .30, fbm(mx, my, 1.5 if 0 else 2, 4, 71) + .02); cu = sm(.10, .42, .75 * fbm(ax, ay, 20, 6, 61, .66) + .35 * mids + .25 * fine) * pm * .75
    wisp = sm(.0, .5, .8 * band + .35 * mids + .35 * big) * .22
    return (1 - (1 - thick) * (1 - cu) * (1 - wisp)).astype(np.float32)
c = rows(clouds); print('clouds', time.time() - t0, c.mean())
# ---- city lights: cities along coasts and plains, sprawl on street grids, roads between them
L = np.zeros((H, W), np.float32); r2 = np.random.RandomState(5); small = h[::8, ::8]
gy, gx = np.gradient(small); landm = small > .012; near = np.zeros_like(small); k = int(26 * SC); 
sea = (~landm).astype(np.float32); acc = sea.copy()
for ax in (0, 1):
    cs = np.cumsum(np.pad(acc, [(k // 2 + 1, k // 2) if i == ax else (0, 0) for i in (0, 1)], mode='wrap'), ax); acc = (np.take(cs, range(k, cs.shape[ax]), ax) - np.take(cs, range(0, cs.shape[ax] - k), ax)) / k
    acc = np.take(acc, range(small.shape[ax]), ax)
pop = landm * np.clip(1 - small * 2.6, 0, 1) ** 2 * (.12 + np.clip(acc * 3, 0, 1)) * np.clip(mo[::8, ::8] * 1.6 - .1, .02, 1) * (1 / (1 + (np.hypot(gx, gy) * 60) ** 2))
region = rows(lambda X, Y: fbm(X, Y, 1, 4, 81).astype(np.float32))[::8, ::8]; pop = pop * np.clip(region * 2.2 + .55, .03, 1.6)
pr = (pop / pop.sum()).ravel(); N = 2600; ids = r2.choice(pr.size, N, p=pr, replace=False); cyy, cxx = np.unravel_index(ids, small.shape); P = np.stack([cxx * 8 + r2.rand(N) * 8, cyy * 8 + r2.rand(N) * 8], 1)
size = (r2.rand(N) ** 7) * 1.0 + .03; ok = lambda x, y: h[np.clip(y, 0, H - 1), x % W] > .006
def put(x, y, v):
    xi = np.floor(x).astype(int); yi = np.floor(y).astype(int); m = (yi >= 0) & (yi < H); xi, yi, v = xi[m], yi[m], v[m]; m = ok(xi, yi); np.add.at(L, (yi[m], xi[m] % W), v[m])
for i in range(N):
    n = int(110 + 6500 * size[i]); R = (5 + 62 * size[i] ** .6) * SC; a = r2.rand() * 3.14; g = 7.3 * SC
    q = r2.normal(size=(n, 2)) * R * (r2.rand(n, 1) ** 1.3) ; q[:, 0] *= 1.35; j = r2.rand(n) < .30; ax_ = r2.rand(n) < .5
    q[:, 0] = np.where(j & ax_, np.round(q[:, 0] / g) * g, q[:, 0]); q[:, 1] = np.where(j & ~ax_, np.round(q[:, 1] / g) * g, q[:, 1])
    ca, sa = np.cos(a), np.sin(a); x = P[i, 0] + q[:, 0] * ca - q[:, 1] * sa; y = P[i, 1] + q[:, 0] * sa + q[:, 1] * ca
    put(x, y, (.05 + .5 * r2.rand(n) ** 3) * (.5 + .8 * np.exp(-(q ** 2).sum(1) / R ** 2 * 3)))
for i in range(N):
    d = np.hypot((P[:, 0] - P[i, 0]), P[:, 1] - P[i, 1]); d[i] = 1e9
    for j in np.argsort(d)[:3]:
        if d[j] > 260 * SC or r2.rand() < .25: continue
        n = int(d[j] / 1.6); s = np.linspace(0, 1, n); b = r2.normal() * .12 * d[j]; dx, dy = (P[j] - P[i]) / d[j]; w = np.sin(s * np.pi) * b + np.sin(s * 9 + i) * d[j] * .015
        put(P[i, 0] + (P[j, 0] - P[i, 0]) * s - dy * w, P[i, 1] + (P[j, 1] - P[i, 1]) * s + dx * w, .05 + .40 * r2.rand(n) ** 4)
B = L.copy(); 
for ax in (0, 1): B = (np.roll(B, 1, ax) + 2 * B + np.roll(B, -1, ax)) / 4
G = B.copy()
for _ in range(3):
    for ax in (0, 1): G = sum(np.roll(G, k * 2, ax) for k in range(-3, 4)) / 7
L = .75 * B + .25 * L + .16 * G; L = np.clip(1 - np.exp(-L * .80), 0, 1) ** .5; print('city', time.time() - t0, L.mean())
M = np.stack([np.clip(h * .62 + .40, 0, 1), np.clip(mo, 0, 1), L, np.sqrt(np.clip(c, 0, 1))], -1).astype(np.float32); save_mask(os.path.join(OUT, 't5.bdl'), M)
s = M[::max(1, int(4 * SC)), ::max(1, int(4 * SC))]; s = np.concatenate([np.concatenate([np.repeat(s[..., i:i + 1], 3, 2) for i in (0, 1)], 1), np.concatenate([np.repeat(s[..., i:i + 1], 3, 2) for i in (2, 3)], 1)], 0); save_png(os.path.join(ROOT, 'renders', 'shots', 'orbit_maps.png'), s); print('done', time.time() - t0)
