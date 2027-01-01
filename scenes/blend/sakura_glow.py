# Soft lamp glow layers for the sakura look: t5 (lamp group A) and t6 (lamp group B), 750 x 480, blurred from t1/t2 where t3.b marks a glowing face.
#   bash tools/blender.sh blend/sakura_glow.py
import zlib, struct, os, numpy as np
from bdl import *
D = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'looks', 'sakura') if '__file__' in globals() else 'looks/sakura'
if not os.path.exists(D): D = 'looks/sakura'
def raw(n):
    b = open(f'{D}/{n}.bdl', 'rb').read(); w, h, f = struct.unpack('<III', b[4:16]); return w, h, zlib.decompress(b[16:], -15)
def hdr(n):
    w, h, r = raw(n); v = np.frombuffer(r, '<u4').reshape(h, w); e = 2.0 ** ((v >> 27).astype(np.float32) - 24); return np.stack([(v & 511) * e, (v >> 9 & 511) * e, (v >> 18 & 511) * e], -1).astype(np.float32)
w, h, r = raw('t3'); g = np.frombuffer(r, np.uint8).reshape(h, w, 4)[..., 2] / 255.
def down(a): return a.reshape(h // 4, 4, w // 4, 4, 3).mean((1, 3))
def blur(a, s):
    n = int(s * 3); k = np.exp(-np.arange(-n, n + 1) ** 2 / (2 * s * s)); k /= k.sum()
    for ax in (0, 1): a = np.apply_along_axis(lambda v: np.convolve(v, k, 'same'), ax, a)
    return a
for s, d in (('t1', 't5'), ('t2', 't6')):
    a = down(np.minimum(hdr(s), 6) * (g[..., None] > .05)); save_hdr(f'{D}/{d}.bdl', blur(a, 2.2) * .35 + blur(a, 6) * .8 + blur(a, 17) * 1.3)
print('glow done')
