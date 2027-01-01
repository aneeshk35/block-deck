"""Hard-surface kit and the models for the Orbital Station look. Pure numpy; orbit_station.py turns it into Blender meshes."""
import numpy as np
HULL, DARK, METAL, SOLAR, RAD, GOLD, WIN, LAMP, PAINT, GLASS, BLACK = range(11)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
def frame(n, up=(0, 0, 1)):
    n = unit(n); u = np.cross(up, n); u = unit(u) if np.linalg.norm(u) > 1e-6 else np.array([1., 0, 0]); return np.stack([u, np.cross(n, u), n], 1)   # columns: across, up, out
def rotz(a): c, s = np.cos(a), np.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1.]])
def rotx(a): c, s = np.cos(a), np.sin(a); return np.array([[1., 0, 0], [0, c, -s], [0, s, c]])
def roty(a): c, s = np.cos(a), np.sin(a); return np.array([[c, 0, s], [0, 1., 0], [-s, 0, c]])
class Geo:
    def __init__(s, seed=1): s.r = np.random.RandomState(seed); s.b = []; s.c = []; s.beacons = []; s.lights = []; s.M = np.eye(3); s.T = np.zeros(3); s.k = 1.
    def at(s, T=(0, 0, 0), M=np.eye(3), k=1.): s.M = np.asarray(M, float); s.T = np.asarray(T, float); s.k = k; return s
    # box: centre, size, axes (columns), material, tint (rgb, meaning depends on material)
    def box(s, c, size, F=np.eye(3), mat=HULL, tint=None, idv=None):
        if tint is None: g = s.r.uniform(.78, 1.08); tint = (g, g, g)
        s.b.append((*(s.M @ (np.asarray(c, float) * s.k) + s.T), *(np.asarray(size, float) * s.k), *(s.M @ F).ravel(), mat, *tint, s.r.uniform(.08, 1) if idv is None else idv, 0))
    def cyl(s, a, b, r, mat=METAL, tint=None, r2=None, n=12):
        if tint is None: g = s.r.uniform(.78, 1.08); tint = (g, g, g)
        a = s.M @ (np.asarray(a, float) * s.k) + s.T; b = s.M @ (np.asarray(b, float) * s.k) + s.T; s.c.append((*a, *b, r * s.k, (r if r2 is None else r2) * s.k, n, mat, *tint, s.r.rand()))
    def beam(s, a, b, w, mat=METAL, tint=None):
        a = np.asarray(a, float); b = np.asarray(b, float); d = b - a; s.box((a + b) / 2, (w, w, np.linalg.norm(d)), frame(d, (.123, .98, .1)), mat, tint)
    def beacon(s, p, col, period, phase, size=1.): s.beacons.append((*(s.M @ (np.asarray(p, float) * s.k) + s.T), *col, period, phase, size))
    def light(s, p, d, col, power, spot=1.2): s.lights.append((*(s.M @ (np.asarray(p, float) * s.k) + s.T), *(s.M @ unit(d)), *col, power * s.k ** 2, spot))
    # flat patch covered by random panels, pipes and small machinery. o = centre, F = axes, w x h
    def clad(s, o, F, w, h, th=.25, big=3., small=.9, mat=HULL, greeb=.35, win=0., dark=.05, paint=.0, gap=.05, base=True, rows=1, lit=.42):
        r = s.r; o = np.asarray(o, float); P = lambda x, y, z: o + F @ np.array([x, y, z])
        if base: s.box(P(0, 0, -.15), (w, h, .3), F, DARK, (.55, .55, .58))
        st = [(-w / 2, -h / 2, w / 2, h / 2, 0)]
        while st:
            x0, y0, x1, y1, d = st.pop(); a, b = x1 - x0, y1 - y0
            if (max(a, b) > big or (max(a, b) > small * 2 and r.rand() < .55)) and max(a, b) > small * 1.2:
                q = r.choice([.5, .5, .33, .67, .4, .25])
                if a > b: m = x0 + a * q; st += [(x0, y0, m, y1, d + 1), (m, y0, x1, y1, d + 1)]
                else: m = y0 + b * q; st += [(x0, y0, x1, m, d + 1), (x0, m, x1, y1, d + 1)]
                continue
            t = th * r.choice([.5, .7, 1., 1., 1.25]); u = r.rand(); cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; g = r.choice([.66, .84, .90, .94, .97, 1., 1.03], p=[.06, .12, .16, .2, .2, .16, .1]) * r.uniform(.98, 1.02)
            if u < dark: s.box(P(cx, cy, t * .3), (a - gap, b - gap, t * .6), F, DARK)
            elif u < dark + paint: s.box(P(cx, cy, t / 2), (a - gap, b - gap, t), F, PAINT, (1, 1, 1))
            else: s.box(P(cx, cy, t / 2), (a - gap, b - gap, t), F, mat, (g, g * r.uniform(.985, 1.0), g * r.uniform(.96, 1.01)))
            if r.rand() < greeb and min(a, b) > small * .5:
                k = r.randint(5)
                if k == 0:
                    for _ in range(r.randint(2, 6)): e = r.uniform(.12, .45, 3) * min(a, b, 2); s.box(P(cx + r.uniform(-.35, .35) * a, cy + r.uniform(-.35, .35) * b, t + e[2] / 2), e, F, r.choice([HULL, DARK, METAL]))
                elif k == 1:
                    n = r.randint(3, 7)
                    for i in range(n): z = (i + .5) / n - .5; s.box(P(cx + z * a * .7, cy, t + .06), (a * .45 / n, b * .7, .12), F, METAL)
                elif k == 2:
                    L = .8 * (a if a > b else b) / 2
                    for i in range(r.randint(1, 4)):
                        z = r.uniform(-.35, .35) * min(a, b); A, B = (P(cx - L, cy + z, t + .1), P(cx + L, cy + z, t + .1)) if a > b else (P(cx + z, cy - L, t + .1), P(cx + z, cy + L, t + .1)); s.cyl(A, B, r.uniform(.04, .1), METAL, n=6)
                elif k == 3: s.cyl(P(cx, cy, t), P(cx, cy, t + .15 + .3 * r.rand()), min(a, b) * .28, r.choice([HULL, DARK, GOLD], p=[.5, .4, .1]), n=14)
                else: s.box(P(cx, cy, t + .08), (a * .6, b * .6, .16), F, HULL); s.box(P(cx, cy, t + .2), (a * .3, b * .3, .16), F, DARK)
        if win:
            for k in range(rows):
                y = ((k + .5) / rows - .5) * h * .8; s.box(P(0, y, th * .9), (w * .97, .5, th * .9), F, BLACK, (.6, .6, .6)); x = -w * .46
                while x < w * .46:
                    n = r.randint(3, 11); on = r.rand() < lit; tc = r.choice(3, p=[.62, .28, .10]); col = [(1., .74, .42), (.95, .95, 1.), (.55, .82, 1.)][tc]; lv = r.uniform(.35, 1.2); room = r.uniform(.08, 1)
                    for i in range(n):
                        if x > w * .46: break
                        if r.rand() < win: v = lv * r.uniform(.6, 1.15) * (on or r.rand() < .08); s.box(P(x, y, th * 1.4), (.24, .32, .06), F, WIN, (col[0] * v, col[1] * v, col[2] * v), room)
                        x += .42
                    x += r.uniform(.3, 1.2)
    def drum(s, z0, z1, r, n=16, r2=None, **k):   # panelled cylinder or cone around z
        r2 = r if r2 is None else r2; 
        for i in range(n):
            a = (i + .5) / n * 2 * np.pi; m = np.array([np.cos(a), np.sin(a), 0]); c = np.cos(np.pi / n); p0 = m * r * c + [0, 0, z0]; p1 = m * r2 * c + [0, 0, z1]; d = p1 - p0; L = np.linalg.norm(d); v = d / L; u = np.array([-np.sin(a), np.cos(a), 0]); F = np.stack([u, v, np.cross(u, v)], 1); s.clad((p0 + p1) / 2, F, 2 * max(r, r2) * np.sin(np.pi / n) * (1 if r == r2 else .96), L, **k)
        s.cyl((0, 0, z0), (0, 0, z1), r * .985, DARK, r2=r2 * .985, n=n); 
    def collar(s, z, r, h, n=48, mat=METAL):
        s.cyl((0, 0, z - h / 2), (0, 0, z + h / 2), r, mat, n=n)
        for i in range(n // 2): a = i / (n // 2) * 2 * np.pi; s.box((np.cos(a) * r, np.sin(a) * r, z), (.5, .35, h * 1.25), rotz(a), DARK)
    def truss(s, a, b, w, bay=None, n=4, bar=.28, up=(.13, .97, .2), fill=.35, tint=(.95, .95, .95)):
        a = np.asarray(a, float); b = np.asarray(b, float); d = b - a; L = np.linalg.norm(d); F = frame(d, up); bay = bay or w * .9; m = max(1, int(round(L / bay))); ang = (np.arange(n) + .5) / n * 2 * np.pi; C = [F[:, 0] * np.cos(q) * w * .7 + F[:, 1] * np.sin(q) * w * .7 for q in ang]
        for c in C: s.beam(a + c, b + c, bar * 1.3, METAL, tint)
        for i in range(m + 1):
            p = a + d * i / m
            for j in range(n):
                s.beam(p + C[j], p + C[(j + 1) % n], bar, METAL, tint)
                if i < m: q = a + d * (i + 1) / m; k = (j + 1) % n; s.beam(p + C[j if i % 2 else k], q + C[k if i % 2 else j], bar * .7, METAL, tint)
            if i < m and s.r.rand() < fill: e = s.r.uniform(.35, .8, 3) * np.array([w, w, L / m]); s.box(a + d * (i + .5) / m, e, F, s.r.choice([DARK, HULL, GOLD], p=[.45, .4, .15]))
        for j in range(2): o = F[:, 0] * (j - .5) * w * .3; s.cyl(a + o, b + o, w * .06, METAL, n=8)
    def dish(s, p, d, r):
        F = frame(d); p = np.asarray(p, float); n = 20
        for k in range(4): ra, rb = r * k / 4, r * (k + 1) / 4; s.cyl(p + F[:, 2] * (ra * ra / r * .45), p + F[:, 2] * (rb * rb / r * .45), ra + .01, HULL, (1, 1, 1), r2=rb, n=28)
        for i in range(3): a = i * 2.094; s.beam(p + F @ np.array([np.cos(a) * r * .8, np.sin(a) * r * .8, r * .3]), p + F[:, 2] * r * .95, r * .025)
        s.cyl(p + F[:, 2] * r * .85, p + F[:, 2] * r * 1.05, r * .08, DARK); s.cyl(p - F[:, 2] * r * .35, p, r * .16, METAL)
    def arrays(s):
        b = np.array(s.b, float); c = np.array(s.c, float) if s.c else np.zeros((0, 14)); V = []; Q = []; M = []; T = []; ID = []; off = 0
        k = np.array([[-1, -1, -1], [1, -1, -1], [1, 1, -1], [-1, 1, -1], [-1, -1, 1], [1, -1, 1], [1, 1, 1], [-1, 1, 1]]) * .5; f = np.array([[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]])
        R = b[:, 6:15].reshape(-1, 3, 3); v = np.einsum('nij,nkj->nki', R, k[None] * b[:, None, 3:6]) + b[:, None, :3]; V.append(v.reshape(-1, 3)); Q.append((f[None] + np.arange(len(b))[:, None, None] * 8).reshape(-1, 4)); M.append(np.repeat(b[:, 15], 6)); T.append(np.repeat(b[:, 16:19], 6, 0)); ID.append(np.repeat(b[:, 19], 6)); off = len(b) * 8
        SM = [np.zeros(len(b) * 6, bool)]
        for q in c:
            a, e, r1, r2, n = q[:3], q[3:6], q[6], q[7], int(q[8]); F = frame(e - a, (.123, .98, .1)); th = np.arange(n) / n * 2 * np.pi; o = np.outer(np.cos(th), F[:, 0]) + np.outer(np.sin(th), F[:, 1]); i = np.arange(n); j = (i + 1) % n
            V.append(np.concatenate([a + o * r1, e + o * r2, a[None], e[None], a + o * r1, e + o * r2])); Q.append(off + np.concatenate([np.stack([i, j, n + j, n + i], 1), np.stack([3 * n + 2 + i, 3 * n + 2 + j, np.full(n, 2 * n + 1), np.full(n, 2 * n + 1)], 1)[:, [0, 1, 2]].repeat([1, 1, 1], 1) if 0 else np.stack([3 * n + 2 + i, 3 * n + 2 + j, np.full(n, 2 * n + 1), np.full(n, -1)], 1), np.stack([2 * n + 2 + j, 2 * n + 2 + i, np.full(n, 2 * n), np.full(n, -1)], 1)]) * 1)
            Q[-1] = np.where(np.concatenate([np.ones((n, 4), bool), np.repeat([[True, True, True, False]], 2 * n, 0)]), Q[-1], -1)
            m = 3 * n; M.append(np.full(m, q[9])); T.append(np.repeat(q[None, 10:13], m, 0)); ID.append(np.full(m, q[13])); SM.append(np.arange(m) < n); off += 4 * n + 2
        return np.concatenate(V), np.concatenate(Q).astype(np.int64), np.concatenate(M).astype(int), np.concatenate(T), np.concatenate(ID), np.concatenate(SM)

WARM, COOL, RED, GREEN = (1., .72, .42), (.75, .88, 1.), (1., .10, .05), (.15, 1., .45)
def ship(g, L=60., W=9., seed=3, kind='freighter'):
    """nose towards +x, up +z, centred"""
    r = g.r; X = np.array([1., 0, 0]); Y = np.array([0, 1., 0]); Z = np.array([0, 0, 1.])
    def hullbox(x0, x1, w, h, zc=0, **k):
        c = np.array([(x0 + x1) / 2, 0, zc]); l = x1 - x0
        g.clad(c + Z * h / 2, np.stack([X, Y, Z], 1), l, w, **k); g.clad(c - Z * h / 2, np.stack([X, -Y, -Z], 1), l, w, **k)
        kw = {**k, 'win': k.get('win', 0) or 0}
        g.clad(c + Y * w / 2, np.stack([-X, Z, Y], 1), l, h, **kw); g.clad(c - Y * w / 2, np.stack([X, Z, -Y], 1), l, h, **kw)
        k2 = {**k, 'win': 0}; g.clad(c + X * l / 2, np.stack([Y, Z, X], 1), w, h, **k2); g.clad(c - X * l / 2, np.stack([-Y, Z, -X], 1), w, h, **k2)
    if kind == 'freighter':
        hullbox(-L * .5, -L * .28, W * 1.25, W * .95, greeb=.6, dark=.25, big=2.6)                                   # engine block
        for y in (-1, 1):
            for z in (-1, 1): p = np.array([-L * .5, y * W * .36, z * W * .25]); g.cyl(p, p - X * L * .05, W * .13, DARK, r2=W * .19, n=24); g.cyl(p - X * L * .035, p - X * L * .0505, W * .145, LAMP, (1.2, 2.6, 5.), r2=W * .165, n=24)
        g.truss((-L * .28, 0, 0), (L * .26, 0, 0), W * .42, bar=.22)                                                  # keel with cargo
        n = 7; cl = L * .54 / n
        for i in range(n):
            for y in (-1, 1):
                for z in (-1, 1):
                    if r.rand() < .12: continue
                    m = r.choice([HULL, PAINT, DARK, GOLD], p=[.62, .14, .18, .06]); x = -L * .28 + (i + .5) * cl; c = np.array([x, y * W * .38, z * W * .30])
                    g.box(c, (cl * .9, W * .5, W * .46), mat=m, tint=(.9, .9, .9))
                    for q in range(9): g.box(c + X * (q / 8 - .5) * cl * .86, (.10, W * .53, W * .49), mat=METAL)
                    g.clad(c + Y * y * W * .25, np.stack([-X * y, Z, Y * y], 1), cl * .8, W * .38, th=.08, big=2.5, greeb=.2, mat=m if m != GOLD else HULL, base=False); g.clad(c + Z * z * W * .23, np.stack([X, Y * z, Z * z], 1), cl * .8, W * .4, th=.08, big=2.5, greeb=.3, mat=HULL, base=False)
        hullbox(L * .26, L * .40, W * 1.05, W * .8, greeb=.4, win=.9, rows=4, big=2.4)                                # crew block
        hullbox(L * .28, L * .36, W * .6, W * .5, zc=W * .62, greeb=.5, win=.95, rows=3, big=2., lit=.8); hullbox(L * .40, L * .5, W * .62, W * .5, zc=-W * .08, greeb=.3, win=.7, rows=2, big=2.)
        g.dish((L * .30, W * .1, W * .95), (.3, .5, 1), W * .24); g.beam((L * .5, 0, 0), (L * .60, 0, 0), .12); g.beam((L * .33, 0, W * .8), (L * .33, 0, W * 1.35), .12)
        for y in (-1, 1): g.box((-L * .39, y * W * 1.15, 0), (L * .16, W * 1.0, .18), mat=RAD); [g.box((-L * .39 + q * L * .019, y * W * 1.15, 0), (.08, W * 1.0, .3), mat=METAL) for q in range(-4, 5)]
        g.beacon((L * .60, 0, 0), RED, 5.3, .2); g.beacon((L * .33, 0, W * 1.36), COOL, 3.7, .6); g.beacon((-L * .39, -W * 1.66, 0), GREEN, 4.4, .1); g.beacon((-L * .39, W * 1.66, 0), RED, 4.4, .1)
        g.light((L * .46, 0, W * 1.1), (-1, 0, -.35), COOL, 500, 1.1)
    else:
        hullbox(-L * .42, L * .15, W, W * .55, greeb=.6, big=1.6, small=.5, dark=.2, win=.8, rows=1); g.drum  # shuttle
        F = np.stack([X, Y, Z], 1)
        for i in range(5): k = 1 - i * .17; g.box((L * (.15 + .07 * i), 0, -W * .02 * i), (L * .072, W * k, W * .55 * (1 - i * .13)), mat=HULL)
        g.box((L * .22, 0, W * .22), (L * .08, W * .55, W * .12), mat=WIN, tint=(.7, .85, 1.))
        for y in (-1, 1):
            g.box((-L * .22, y * W * .85, -W * .05), (L * .30, W * .8, W * .07), mat=HULL); g.box((-L * .20, y * W * 1.25, W * .0), (L * .42, W * .16, W * .22), mat=PAINT, tint=(1, 1, 1)); p = np.array([-L * .42, y * W * .3, 0]); g.cyl(p, p - X * L * .07, W * .15, DARK, r2=W * .2, n=20); g.cyl(p - X * L * .05, p - X * L * .071, W * .16, LAMP, (1.2, 2.6, 5.), r2=W * .18, n=20)

def station(g):
    r = g.r; Z = np.array([0, 0, 1.]); tau = 2 * np.pi
    # ---- the great ring: 96 facets, sunken glass promenade on top
    N = 96; R0, R1, H = 92., 106., 9.5
    for i in range(N):
        a = (i + .5) / N * tau; A = rotz(a); w1 = 2 * R1 * np.tan(np.pi / N); w0 = 2 * R0 * np.tan(np.pi / N); wm = (w0 + w1) / 2; o = A[:, 0]; tn = A[:, 1]; sec = i % 16 in (0, 15); pn = .5 if sec else .0
        Fo = np.stack([tn, Z, o], 1); Fi = np.stack([-tn, Z, -o], 1); Ft = np.stack([tn, -o, Z], 1); Fb = np.stack([tn, o, -Z], 1)
        g.box(o * 99, (R1 - R0 - .6, wm, H - .6), A, DARK, (.5, .5, .5))
        g.clad(o * R1 + Z * 1.2, Fo, w1, H - 2.6, win=.9, rows=4 if i % 16 not in (3, 4, 9, 10) else 0, greeb=.22, big=4.2, small=1.0, paint=pn * .4); g.clad(o * (R1 + .7) - Z * 3.9, Fo, w1, 1.7, greeb=.8, dark=.4, big=2.2, small=.5)
        g.box(o * (R1 + .35) + Z * 4.55, (1.3, w1, .5), A, HULL if not sec else PAINT, (1, 1, 1))
        g.clad(o * R0 + Z * .5, Fi, w0, H - 2, win=.9, rows=3, greeb=.35, big=3.4, small=.8)
        for ro, wd in ((103.4, 5.0), (94.4, 4.6)): g.clad(o * ro + Z * H / 2, Ft, wm, wd, th=.3, greeb=.38, big=4.4, small=.9, paint=pn)
        g.clad(o * 99 - Z * H / 2, Fb, wm, 13.6, greeb=.7, dark=.3, big=3)
        # promenade: warm lit gardens under glass ribs
        g.box(o * 98.9 + Z * 4.5, (4.2, wm, .3), A, BLACK, (.5, .5, .5))
        for q in range(9):
            y = ((q + .5) / 9 - .5) * wm; lv = (.30 + .55 * r.rand()) * (r.rand() < .85); k = r.choice(3, p=[.5, .3, .2]); col = np.array([(1., .76, .45), (.55, 1., .62), (.6, .85, 1.)][k])
            for e in (-1.4, 0, 1.4): g.box(o * (98.9 + e) + tn * y + Z * 4.72, (1.15, wm / 9 * .74, .2), A, WIN, tuple(col * lv * r.uniform(.5, 1.)))
        for q in range(3): y = (q / 3 - .5) * wm; g.box(o * 98.9 + tn * y + Z * 5.1, (4.7, .16, .3), A, HULL)
        g.box(o * 98.9 + Z * 5.1, (.2, wm, .3), A, HULL)
        if i % 8 == 4: g.box(o * 99 + Z * 6.0, (3.2, 3.6, 2.6), A, HULL); g.clad(o * 100.6 + Z * 6., Fo, 3.4, 2.4, win=.95, rows=2, greeb=.2, lit=.9); g.beam(o * 99 + Z * 7.2, o * 99 + Z * 12.5, .16); g.beacon(o * 99 + Z * 12.6, RED, 6., (i / 96.) * 1.2, .9); g.dish(o * 97.5 + tn * 1.8 + Z * 7.8, (o[0] * .5, o[1] * .5, 1), 1.1)
        if i % 8 == 0:                                                                                                    # docking bays in the outer wall
            c = o * (R1 + 1.1) + Z * .6; g.box(c, (2.2, 5.6, 6.2), A, HULL, (1, 1, 1)); g.box(c + o * 1.0, (.4, 4.6, 5.0), A, BLACK, (.3, .3, .3)); g.box(c + o * 1.22, (.1, 4.2, 4.6), A, LAMP, (.006, .012, .019)); [g.box(c + o * 1.25 + Z * (2.1 - q * .32), (.1, 4.2, .3), A, LAMP, tuple(np.array([.055, .085, .115]) * .62 ** q)) for q in range(6)]; [g.box(c + o * 1.28 + tn * q * 1.05 - Z * 1.2, (.1, .12, 2.2), A, DARK) for q in (-1.5, -.5, .5, 1.5)]; g.box(c + o * 1.32 - Z * .7 + tn * .25, (.3, 1.9, .55), A, HULL); g.box(c + o * 1.34 - Z * .45 + tn * .25, (.3, 1.0, .5), A, HULL); g.box(c + o * 1.34 - Z * .8 - tn * .2, (.3, 3.0, .14), A, PAINT, (1, 1, 1)); g.box(c + o * 1.5 - Z * .42 + tn * .25, (.04, .6, .14), A, WIN, (1., .8, .5)); g.box(c + o * 1.3 - Z * 1.95, (.12, 4.0, .10), A, LAMP, (.9, .55, .2)); g.box(c + o * 1.3 + Z * 2.2, (.12, 4.0, .16), A, LAMP, (.9, 1.1, 1.3))
            for y in (-1, 1): g.box(c + tn * y * 2.9, (3.4, .5, 6.6), A, PAINT, (1, 1, 1))
            g.box(c + o * 1.6 + Z * 3.2, (1.6, 5.4, .3), A, HULL); g.light(c + o * 4 + Z * 5.5, -o * .7 - Z, COOL, 60, 1.5)
        if i % 4 == 2: g.light(o * (R1 + 3.2) - Z * 6.4, -o * .45 + Z, WARM, 26, 1.9)
    # ---- six spokes
    for i in range(6):
        a = i / 6 * tau + .26; A = rotz(a); o = A[:, 0]; tn = A[:, 1]
        g.truss(o * 16, o * 92, 3.4, bay=3.6, bar=.24, up=(0, 0, 1), fill=.25)
        for y in (-1, 1): g.cyl(o * 14 + tn * y * 3.4, o * 92 + tn * y * 3.4, .85, HULL, n=16); [g.cyl(o * q + tn * y * 3.4, o * (q + .6) + tn * y * 3.4, 1.05, METAL, n=16) for q in np.arange(18, 92, 6.2)]
        for q in np.arange(20, 91, 6.2): g.box(o * q, (.5, 8, .5), A, METAL)
        for q in (34, 56, 76):
            for F, y in ((np.stack([o, Z, -tn], 1), -4.4), (np.stack([-o, Z, tn], 1), 4.4)): g.clad(o * q + tn * y, F, 7, 4.6, win=.9, rows=3, greeb=.4, lit=.7)
            g.clad(o * q + Z * 2.5, np.stack([o, tn, Z], 1), 7, 8.8, greeb=.6); g.box(o * q, (7, 8.6, 4.6), A, HULL); g.clad(o * q - Z * 2.5, np.stack([o, -tn, -Z], 1), 7, 8.8, greeb=.6)
        g.box(o * 90.5, (4, 11, 7), A, HULL); g.clad(o * 90.5 + Z * 3.6, np.stack([o, tn, Z], 1), 4, 11, greeb=.6, paint=.2); g.light(o * 60 + Z * 9, -Z, WARM, 45, 1.6)
    # ---- hub
    hb = dict(greeb=.35, big=4.4, small=1.1)
    g.drum(-6, 6, 17, 24, win=.92, rows=4, lit=.55, **hb); g.drum(6, 11, 17, 24, r2=12.5, **hb); g.drum(-11, -6, 12.5, 24, r2=17, **hb); g.collar(6, 17.5, .9, 96); g.collar(-6, 17.5, .9, 96)
    g.drum(11, 19, 11.5, 20, win=.92, rows=3, **hb); g.collar(19, 12.4, 1.1, 64); g.drum(19, 27, 12, 20, r2=8, **hb); g.drum(-20, -11, 11.5, 20, win=.85, rows=3, **hb); g.collar(-20, 12.3, 1.2, 64)
    for i in range(12): a = i / 12 * tau; A = rotz(a); g.box(A[:, 0] * 12.6 + Z * 15, (1.4, .9, 9), A, METAL); g.box(A[:, 0] * 12.4 - Z * 15.5, (1.3, .9, 9), A, METAL)
    # upper dock ring with small arms
    zd = 40; g.drum(27, 60, 6.2, 14, win=.6, rows=3, greeb=.6, big=2.6); g.collar(zd, 7.6, 2.4, 48)
    n = 60; RD = 34
    for i in range(n):
        a = (i + .5) / n * tau; A = rotz(a); o = A[:, 0]; w = 2 * (RD + 1.6) * np.tan(np.pi / n); g.box(o * RD + Z * zd, (3.0, w, 2.6), A, DARK)
        g.clad(o * (RD + 1.6) + Z * zd, np.stack([A[:, 1], Z, o], 1), w, 2.8, win=.8, rows=1, greeb=.4, big=1.8, small=.6); g.clad(o * RD + Z * (zd + 1.4), np.stack([A[:, 1], -o, Z], 1), w, 3.2, greeb=.6, big=1.8, small=.6, paint=.05); g.clad(o * (RD - 1.6) + Z * zd, np.stack([-A[:, 1], Z, -o], 1), w, 2.8, win=.8, rows=1, greeb=.4, big=1.8)
        if i % 10 == 3: g.cyl(o * (RD + 1.5) + Z * zd, o * (RD + 5) + Z * zd, 1.1, METAL, n=18); g.cyl(o * (RD + 5) + Z * zd, o * (RD + 5.8) + Z * zd, 1.7, HULL, n=24); g.beacon(o * (RD + 6.4) + Z * (zd + 1.5), GREEN if i % 20 == 3 else RED, 4.1, i * .13, .7)
    for i in range(4): a = i / 4 * tau + .6; o = rotz(a)[:, 0]; g.truss(o * 7 + Z * zd, o * (RD - 1.5) + Z * zd, 1.7, bar=.16, up=(0, 0, 1), fill=.2); g.beam(o * 7 + Z * (zd + 11), o * (RD - 2) + Z * (zd + 1.5), .22)
    # tanks
    for i in range(8):
        a = i / 8 * tau; o = rotz(a)[:, 0]; c = o * 9.4 + Z * 53
        for k in range(8): z0, z1 = np.sin((k / 8 - .5) * np.pi), np.sin(((k + 1) / 8 - .5) * np.pi); g.cyl(c + Z * z0 * 3.0, c + Z * z1 * 3.0, 3.0 * np.sqrt(max(0, 1 - z0 * z0)) + .001, GOLD if i % 3 == 0 else HULL, (1, 1, 1), r2=3.0 * np.sqrt(max(0, 1 - z1 * z1)) + .001, n=28)
        g.beam(o * 6 + Z * 53, c, .5); g.beam(c - Z * 3.4, c + Z * 3.4, .3)
    # solar wings
    g.collar(64, 6.6, 3.2, 48); g.drum(60, 72, 5.6, 14, greeb=.7, big=2.2, dark=.25)
    for sx in (-1, 1):
        g.truss((sx * 6, 0, 66), (sx * 84, 0, 66), 2.2, bar=.18, up=(0, 0, 1), fill=.1); T = rotx(-.62)
        for k in range(5):
            x = sx * (18 + k * 14.4)
            for z in (-1, 1):
                c = np.array([x, 0, 66]) + T @ np.array([0, 0, z * 9.6]); g.box(c, (12.9, .1, 15.9), T, METAL)
                for q in range(6):
                    for j in range(9): v = r.choice([.55, .8, 1., 1.3, 1.9], p=[.1, .2, .4, .2, .1]); g.box(c + T @ np.array([(q / 5 - .5) * 10.7, 0, (j / 8 - .5) * 14.0]), (1.98, .30, 1.62), T @ rotx(r.normal() * .012) @ rotz(r.normal() * .012), SOLAR, (v, v, v))
                for q in range(7): g.box(c + T @ np.array([(q / 6 - .5) * 12.8, 0, 0]), (.13, .5, 15.9), T, METAL, (1.1, 1.1, 1.1))
                for q in (-1, 0, 1): g.box(c + T @ np.array([0, 0, q * 7.9]), (12.9, .5, .2), T, METAL, (1.1, 1.1, 1.1))
            g.box((x, 0, 66), (1.6, 3.4, 3.4), mat=GOLD)
        g.beacon((sx * 85, 0, 66), RED if sx < 0 else GREEN, 3.4, .3, 1.)
    # command tower
    g.drum(72, 80, 5.6, 14, r2=10.5, greeb=.4); g.drum(80, 92, 10.5, 18, win=.92, rows=5, greeb=.2, big=3.8, lit=.6); g.collar(80, 11, .8, 72); g.collar(92, 11, .8, 72); g.drum(92, 98, 10.5, 18, r2=6.5, greeb=.5); g.drum(98, 108, 6.5, 14, win=.95, rows=4, greeb=.3, big=3, lit=.65); g.collar(108, 7.2, .7, 48)
    for i in range(5): a = i * 1.2566 + .4; o = rotz(a)[:, 0]; g.box(o * 13 + Z * 86, (5, 3.4, 5), rotz(a), HULL); g.clad(o * 15.6 + Z * 86, np.stack([rotz(a)[:, 1], Z, o], 1), 3.4, 5, win=.95, rows=3, greeb=.2, lit=.8); g.light(o * 17 + Z * 95, -o - Z, WARM, 40, 1.6)
    g.truss((0, 0, 108), (0, 0, 175), 3.2, bar=.22, fill=.3)
    for z, a, q in ((114, 3.6, 4.2), (122, 5.6, 3.2), (129, 2.4, 2.6), (118, 1.0, 3.0), (136, 4.4, 3.4)): o = rotz(a)[:, 0]; g.beam((0, 0, z), o * 6 + Z * z, .3); g.dish(o * 6 + Z * z, o + Z * .45, q)
    # ---- below the hub: radiators, reactor, dry dock, mast
    g.truss((0, 0, -20), (0, 0, -52), 5.4, bay=4, bar=.34, fill=.6)
    for i in range(4):
        a = i / 4 * tau + .5; A = rotz(a); o = A[:, 0]
        for k in range(3):
            z = -26 - k * 9.6; c = o * 21 + Z * z; g.box(c, (24, .22, 8.6), A, RAD, (1, 1, 1)); [g.box(c + o * (q / 12 - .5) * 24, (.16, .5, 8.8), A, METAL) for q in range(13)]; [g.box(c + Z * e, (24.3, .6, .3), A, METAL) for e in (-4.4, 4.4)]
        g.beam(o * 4 - Z * 24, o * 34 - Z * 36, .3); g.beacon(o * 33.6 - Z * 40.4, RED, 6., .5 + i * .3, .8)
    g.drum(-56, -52, 5, 16, r2=9.5, greeb=.5); g.drum(-74, -56, 9.5, 18, greeb=.7, dark=.25, big=3, win=.7, rows=4, lit=.4); g.collar(-56, 10.3, 1.2, 64); g.collar(-65, 10.6, 1.8, 64); g.collar(-74, 10.3, 1.2, 64)
    for i in range(6): a = i / 6 * tau; o = rotz(a)[:, 0]; g.cyl(o * 11.5 - Z * 73, o * 11.5 - Z * 57, 1.5, HULL, n=20); g.cyl(o * 11.5 - Z * 57, o * 11.5 - Z * 55, 1.5, METAL, r2=.6, n=20); g.cyl(o * 11.5 - Z * 66.2, o * 11.5 - Z * 63.8, 1.62, LAMP, (.35, .95, 1.5), n=20)
    g.drum(-80, -74, 9.5, 18, r2=5, greeb=.5); g.drum(-112, -80, 5, 12, win=.8, rows=6, greeb=.6, big=2.4, lit=.6); g.collar(-96, 6.2, 2.4, 48); g.collar(-112, 5.8, 1.6, 48)
    DA = g.dock; dv = rotz(DA)[:, 0]; dn = rotz(DA)[:, 1]
    for z in (-86, -104): g.truss(dv * 4 + Z * z, dv * 15 + Z * z, 1.6, bar=.16, up=(0, 0, 1), fill=.3); g.box(dv * 15.6 + Z * z, (2, 3.4, 3), rotz(DA), PAINT, (1, 1, 1)); g.light(dv * 12 + dn * 14 * g.face + Z * (z + 4), dv * .5 - dn * g.face - Z * .3, COOL, 50, 1.5)
    g.truss((0, 0, -112), (0, 0, -170), 2.4, bar=.2, fill=.35); g.dish((-3, -3, -122), (-.7, -.7, .2), 3.8); g.dish((3, -2, -133), (.8, -.6, -.1), 2.6)
    for z in (-128, -146): g.beacon((0, -2.2, z), RED, 6., -z / 60., 1.)
    g.beacon((0, -11.4, 91.6), COOL, 2.9, .4, .8); g.beacon((0, -2.4, 112), RED, 6., 1.6, 1.)
    # docked ship on the lower dock, nose up
    Y2 = rotz(DA)[:, 1]; M = np.stack([Z, Y2, np.cross(Z, Y2)], 1); dv = rotz(DA)[:, 0]; g.at(dv * 21.5 - Z * 92, M, .92); ship(g, 58, 9.5); g.at()
    return g
