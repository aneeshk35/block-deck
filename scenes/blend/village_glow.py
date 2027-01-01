# Soft glow around the lights of looks/village, one channel per light group: reads t1,t2 -> writes t5,t6 at quarter size.
import os, struct, zlib, numpy as np
from bdl import *
D = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'looks', 'village')
def load(n):
    b = open(os.path.join(D, n), 'rb').read(); w, h, f = struct.unpack('<III', b[4:16]); q = np.frombuffer(zlib.decompress(b[16:], -15), '<u4').reshape(h, w)
    s = 2.0 ** ((q >> 27).astype(np.float32) - 24); return np.stack([(q & 511) * s, (q >> 9 & 511) * s, (q >> 18 & 511) * s], -1).astype(np.float32)
def small(a, W=750, H=480):
    h, w = a.shape[:2]; k = w // W; return a[:H * k, :W * k].reshape(H, k, W, k, 3).mean((1, 3))
def blur(a, s):
    r = int(s * 3); x = np.arange(-r, r + 1); g = np.exp(-x * x / (2 * s * s)); g /= g.sum(); p = np.pad(a, ((r, r), (r, r), (0, 0)), 'edge')
    p = sum(p[i:i + a.shape[0]] * g[i] for i in range(2 * r + 1)); return sum(p[:, i:i + a.shape[1]] * g[i] for i in range(2 * r + 1))
for i, o in (('t1.bdl', 't5.bdl'), ('t2.bdl', 't6.bdl')):
    a = small(load(i)); l = a * np.clip((a - .5) / 1.0, 0, 1); save_hdr(os.path.join(D, o), blur(l, 2.2) * .40 + blur(l, 7) * .34 + blur(l, 22) * .26)
    print(i, a.max((0, 1)), a.mean((0, 1)))
