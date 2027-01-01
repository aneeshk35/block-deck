"""Soft glow of windows, lanterns and crystals for the nether look: looks/nether/t1,t2,t3 -> t5.bdl (quarter size).
bash tools/blender.sh blend/nether_glow.py   (or any Python with numpy)"""
import sys, os, zlib, struct
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); sys.path.insert(0, os.path.join(R, 'tools'))
import numpy as np
from bdl import save_hdr
L = os.path.join(R, 'looks', 'nether')
def load(n):
    b = open(os.path.join(L, n), 'rb').read(); w, h, f = struct.unpack('<III', b[4:16]); return w, h, zlib.decompress(b[16:], -15)
def hdr(n):
    w, h, r = load(n); v = np.frombuffer(r, '<u4').reshape(h, w); e = 2.0 ** ((v >> 27).astype(np.float32) - 24)
    return np.stack([(v & 511) * e, (v >> 9 & 511) * e, (v >> 18 & 511) * e], -1).astype(np.float32)
c = hdr('t1.bdl') + hdr('t2.bdl'); w, h, r = load('t3.bdl'); m = np.frombuffer(r, np.uint8).reshape(h, w, 4) / 255.
c = np.minimum(c, 3) * (m[..., 2] * (m[..., 3] < .02))[..., None]
k = w // 750; c = c[:h // k * k].reshape(h // k, k, 750, k, 3).mean((1, 3))
def blur(a, s):
    n = int(s * 3.2); g = np.exp(-np.arange(-n, n + 1) ** 2 / (2 * s * s)); g /= g.sum()
    for ax in (0, 1):
        a = np.pad(a, [(n, n) if i == ax else (0, 0) for i in range(3)]); a = sum(g[i] * np.take(a, range(i, a.shape[ax] - 2 * n + i), ax) for i in range(2 * n + 1))
    return a
save_hdr(os.path.join(L, 't5.bdl'), blur(c, 2.2) * .22 + blur(c, 7) * .55 + blur(c, 22) * .9); print('glow ok')
