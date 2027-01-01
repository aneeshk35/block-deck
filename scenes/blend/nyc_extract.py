"""Reads one NYC CityGML file straight from the zip -> data/nyc/<name>.npz
verts (n,3 float32, metres, origin at the Empire State Building, x east, y north, z up), face_start, face_len, face_bld (building index), face_kind (0 wall 1 roof 2 ground), bld_id, bld_z0, bld_z1"""
import sys, re, zipfile, numpy as np
name = sys.argv[1]; O = np.array([988224., 211900., 0.]); FT = .3048006
z = zipfile.ZipFile('data/nyc/DA_WISE_GML.zip'); f = z.open('DA_WISE_GMLs/%s_3D_Buildings_Merged.gml' % name)
tok = re.compile(rb'<bldg:Building gml:id="([^"]*)"|<bldg:(Wall|Roof|Ground)Surface\b|<gml:posList[^>]*>([^<]*)</gml:posList>|<gen:value>(\d{7})</gen:value>')
vs, fs, fl, fb, fk, ids = [], [], [], [], [], []; b = -1; k = 0; n = 0; buf = b''; bad = 0
while True:
    d = f.read(16 << 20); buf += d; end = len(buf) if not d else buf.rfind(b'>', 0, max(0, buf.rfind(b'<gml:posList'))) + 1
    for m in tok.finditer(buf, 0, end):
        if m.group(1): b += 1; ids.append(m.group(1).decode())
        elif m.group(2): k = {b'Wall': 0, b'Roof': 1, b'Ground': 2}[m.group(2)]
        elif m.group(3):
            a = np.array(m.group(3).split(), np.float64).reshape(-1, 3)
            if len(a) > 1 and np.allclose(a[0], a[-1]): a = a[:-1]
            if len(a) < 3 or not np.isfinite(a).all(): bad += 1; continue
            vs.append(((a - O) * FT).astype(np.float32)); fs.append(n); fl.append(len(a)); fb.append(b); fk.append(k); n += len(a)
    buf = buf[end:]
    if not d: break
v = np.concatenate(vs); fb = np.array(fb, np.int32); vb = np.repeat(fb, fl); z0 = np.full(b + 1, 1e9, np.float32); z1 = np.full(b + 1, -1e9, np.float32); np.minimum.at(z0, vb, v[:, 2]); np.maximum.at(z1, vb, v[:, 2])
np.savez('data/nyc/%s.npz' % name, verts=v, face_start=np.array(fs, np.int32), face_len=np.array(fl, np.int32), face_bld=fb, face_kind=np.array(fk, np.int8), bld_id=np.array(ids), bld_z0=z0, bld_z1=z1)
print(name, 'buildings', b + 1, 'faces', len(fl), 'verts', n, 'skipped', bad, 'kinds', np.bincount(fk)); h = z1 - z0
for i in np.argsort(-h)[:12]: q = v[vb == i]; print('  %.0f m at (%.0f, %.0f), %d points' % (h[i], *q[:, :2].mean(0), len(q)))
