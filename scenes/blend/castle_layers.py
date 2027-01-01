# joins the two lamp layers of the castle render and moves the sun-off picture into t2
import sys, os, struct, zlib, shutil
R = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); sys.path.insert(0, os.path.join(R, 'tools'))
from bdl import *
A, B = os.path.join(R, 'looks', 'castle'), os.path.join(R, 'looks', 'castle_ns')
def load(p):
    b = open(p, 'rb').read(); w, h, f = struct.unpack('<III', b[4:16]); v = np.frombuffer(zlib.decompress(b[16:], -15), '<u4').reshape(h, w); s = 2.0 ** ((v >> 27).astype(np.float32) - 24)
    return np.stack([(v & 511) * s, (v >> 9 & 511) * s, (v >> 18 & 511) * s], -1)
save_hdr(os.path.join(A, 't1.bdl'), load(os.path.join(A, 't1.bdl')) + load(os.path.join(A, 't2.bdl')))
shutil.move(os.path.join(B, 't0.bdl'), os.path.join(A, 't2.bdl')); shutil.rmtree(B); print('merged')
