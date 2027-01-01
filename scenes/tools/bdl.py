"""Layer files for the live engine. Works inside Blender's Python (numpy).  from bdl import *
Arrays are float32, top row first, shape (h, w, 3|4) or (h, w)."""
import numpy as np, zlib, struct
def _put(path, w, h, fmt, raw):
    z = zlib.compressobj(6, zlib.DEFLATED, -15); open(path, 'wb').write(b'BDL1' + struct.pack('<III', w, h, fmt) + z.compress(raw) + z.flush())
def save_hdr(path, a):   # linear light colour, any brightness (RGB9E5)
    a = np.nan_to_num(np.clip(a[..., :3], 0, 60000)).astype(np.float64); m = np.maximum(a.max(-1), 1e-9); e = np.maximum(-16, np.floor(np.log2(m))).astype(int) + 1
    e = np.where(np.round(m * 2.0 ** (9 - e)) >= 512, e + 1, e); q = np.clip(np.round(a * (2.0 ** (9 - e))[..., None]), 0, 511).astype(np.uint32)
    _put(path, a.shape[1], a.shape[0], 67, (q[..., 0] | q[..., 1] << 9 | q[..., 2] << 18 | (e + 15).astype(np.uint32) << 27).astype('<u4').tobytes())
def save_mask(path, a):  # four 0-1 channels (RGBA8)
    _put(path, a.shape[1], a.shape[0], 28, np.clip(np.round(a * 255), 0, 255).astype(np.uint8).tobytes())
def save_one(path, a):   # one 0-1 channel (R8)
    _put(path, a.shape[1], a.shape[0], 61, np.clip(np.round(a * 255), 0, 255).astype(np.uint8).tobytes())
def save_half(path, a):  # one half-float channel, e.g. depth in metres (R16F)
    _put(path, a.shape[1], a.shape[0], 54, np.clip(a, 0, 65000).astype('<f2').tobytes())
def load_image(path):    # any picture or EXR through Blender -> float array, top row first
    import bpy
    im = bpy.data.images.load(path); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(h, w, 4)[::-1].copy()
def save_png(path, a):   # quick look at an array (0-1, already display colour)
    import bpy
    h, w = a.shape[:2]; o = np.ones((h, w, 4), np.float32); o[..., :3] = a[..., :3] if a.ndim == 3 else a[..., None]; im = bpy.data.images.new('o', w, h); im.pixels.foreach_set(np.clip(o, 0, 1)[::-1].ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
