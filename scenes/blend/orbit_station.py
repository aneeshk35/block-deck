"""Orbital Station: renders the station and ships in Cycles as light layers.
bash tools/gpu.sh bash tools/blender.sh blend/orbit_station.py <station|ships> <scale 0-1> <samples> [save]"""
import bpy, sys, os, time, numpy as np, mathutils
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from orbit_geo import *; from bdl import *
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = os.path.join(ROOT, 'looks', 'orbit'); SHOT = os.path.join(ROOT, 'renders', 'shots')
what, scale, spp = sys.argv[1], float(sys.argv[2]), int(sys.argv[3]); SAVE = 'save' in sys.argv; t0 = time.time()
F = 3000.; SUN = unit((-.76, .48, .36)); CROP = (0, 0, 1960, 1920)          # same camera as the shader: ray = ((x-1500)/3000, (960-y)/3000, -1)
S = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
S.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
for d in pr.devices: d.use = d.type == 'OPTIX'
S.cycles.device = 'GPU'; S.cycles.samples = spp; S.cycles.use_adaptive_sampling = True; S.cycles.adaptive_threshold = .008; S.cycles.use_denoising = True; S.cycles.denoiser = 'OPENIMAGEDENOISE'; S.cycles.denoising_input_passes = 'RGB_ALBEDO_NORMAL'
try: S.cycles.denoising_prefilter = 'ACCURATE'; S.cycles.denoising_use_gpu = True
except Exception as e: print(e)
S.cycles.max_bounces = 4; S.cycles.sample_clamp_indirect = 6; S.cycles.filter_width = 1.15; S.render.film_transparent = True; S.view_settings.view_transform = 'Raw' if 'Raw' in [i.name for i in bpy.types.ColorManagedViewSettings.bl_rna.properties['view_transform'].enum_items] else 'Standard'
S.render.image_settings.file_format = 'OPEN_EXR'; S.render.image_settings.color_mode = 'RGBA'; S.render.image_settings.color_depth = '32'
# ---- materials: tint attribute carries per-panel colour or lamp colour; 'pid' a random number per part
EM = []
def mat(name, col, rough, metal, tintmix=1., emit=0., noise=.12, wear=.25):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree; N, L = n.nodes, n.links; b = N.get('Principled BSDF') or [x for x in N if x.type == 'BSDF_PRINCIPLED'][0]
    at = N.new('ShaderNodeAttribute'); at.attribute_name = 'tint'; mx = N.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = tintmix; mx.inputs[6].default_value = (*col, 1); L.new(at.outputs['Color'], mx.inputs[7]); out = mx.outputs[2]
    b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if noise:
        tc = N.new('ShaderNodeTexCoord'); a = N.new('ShaderNodeTexNoise'); a.inputs['Scale'].default_value = .9; a.inputs['Detail'].default_value = 8; a.inputs['Roughness'].default_value = .68; L.new(tc.outputs['Object'], a.inputs['Vector'])
        r = N.new('ShaderNodeMapRange'); r.inputs[1].default_value = .35; r.inputs[2].default_value = .68; r.inputs[3].default_value = 1 - wear * 1.6; r.inputs[4].default_value = 1.05; L.new(a.outputs[0], r.inputs[0])
        v = N.new('ShaderNodeVectorMath'); v.operation = 'SCALE'; L.new(out, v.inputs[0]); L.new(r.outputs[0], v.inputs['Scale']); out = v.outputs[0]
        rr = N.new('ShaderNodeMapRange'); rr.inputs[1].default_value = .3; rr.inputs[2].default_value = .7; rr.inputs[3].default_value = rough + .15; rr.inputs[4].default_value = max(.08, rough - .12); L.new(a.outputs[0], rr.inputs[0]); L.new(rr.outputs[0], b.inputs['Roughness'])
    L.new(out, b.inputs['Base Color'])
    if emit: L.new(at.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 0; EM.append((b.inputs['Emission Strength'], emit)); b.inputs['Base Color'].default_value = (.02, .025, .03, 1); L.remove(b.inputs['Base Color'].links[0])
    return m
MATS = [mat('hull', (.54, .545, .55), .48, .15), mat('dark', (.085, .09, .10), .5, .4), mat('metal', (.36, .37, .39), .38, .75), mat('solar', (.018, .035, .115), .16, .55, noise=0), mat('rad', (.80, .80, .78), .4, 0., wear=.12), mat('gold', (.85, .52, .16), .28, 1.), mat('win', (1, 1, 1), .12, 0, emit=4.5, noise=0), mat('lamp', (1, 1, 1), .3, 0, emit=7., noise=0), mat('paint', (.72, .16, .035), .45, .1), mat('glass', (.1, .1, .1), .05, 0, noise=0), mat('black', (.012, .013, .015), .3, .2, noise=0)]
def add(g, name):
    V, Q, M, T, ID, SM = g.arrays(); me = bpy.data.meshes.new(name); tri = Q[:, 3] < 0; cnt = np.where(tri, 3, 4); loops = Q.ravel(); loops = loops[loops >= 0]; st = np.concatenate([[0], np.cumsum(cnt)[:-1]])
    me.vertices.add(len(V)); me.vertices.foreach_set('co', V.astype(np.float32).ravel()); me.loops.add(len(loops)); me.loops.foreach_set('vertex_index', loops.astype(np.int32)); me.polygons.add(len(cnt)); me.polygons.foreach_set('loop_start', st.astype(np.int32)); me.polygons.foreach_set('material_index', M.astype(np.int32)); me.polygons.foreach_set('use_smooth', SM)
    for nm, dat in (('tint', T), ('idc', np.repeat(ID[:, None], 3, 1))): a = me.attributes.new(nm, 'FLOAT_COLOR', 'FACE'); a.data.foreach_set('color', np.concatenate([dat, np.ones((len(dat), 1))], 1).astype(np.float32).ravel())
    for m in MATS: me.materials.append(m)
    me.update(calc_edges=True); me.validate(); ob = bpy.data.objects.new(name, me); S.collection.objects.link(ob); print(name, len(V), 'verts', time.time() - t0); return ob
cam = bpy.data.cameras.new('c'); cam.sensor_width = 36; cam.lens = 36; cam.clip_end = 5000; cam.clip_start = .1; co = bpy.data.objects.new('c', cam); S.collection.objects.link(co); S.camera = co
sun = bpy.data.lights.new('sun', 'SUN'); sun.energy = 7.5; sun.angle = .009; sun.color = (1., .955, .89); so = bpy.data.objects.new('sun', sun); S.collection.objects.link(so); so.rotation_mode = 'QUATERNION'; so.rotation_quaternion = mathutils.Vector(SUN).to_track_quat('Z', 'Y')
# planetshine: a soft world that is blue below, black above
w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; N, L = w.node_tree.nodes, w.node_tree.links; bg = [x for x in N if x.type == 'BACKGROUND'][0]; tc = N.new('ShaderNodeTexCoord'); sp = N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['Generated'], sp.inputs[0]); cr = N.new('ShaderNodeValToRGB'); mr = N.new('ShaderNodeMapRange'); mr.inputs[1].default_value = -1; mr.inputs[2].default_value = 1; L.new(sp.outputs['Y'], mr.inputs[0]); L.new(mr.outputs[0], cr.inputs[0])
e = cr.color_ramp.elements; e[0].position = 0; e[0].color = (.20, .36, .62, 1); e[1].position = 1; e[1].color = (.010, .013, .022, 1)
for p, c in ((.40, (.17, .33, .62, 1)), (.50, (.10, .20, .40, 1)), (.56, (.014, .02, .035, 1))): q = e.new(p); q.color = c
L.new(cr.outputs[0], bg.inputs[0]); WS = .42
lamps = []
def lights(g, R, T, k):
    for q in g.lights:
        l = bpy.data.lights.new('s', 'SPOT'); l.energy = q[9] * 10 * k * k; l.color = q[6:9]; l.spot_size = q[10]; l.spot_blend = .6; l.shadow_soft_size = .3 * k; o = bpy.data.objects.new('s', l); S.collection.objects.link(o); o.location = R @ (np.array(q[:3]) * k) + T; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = mathutils.Vector(-(R @ np.array(q[3:6]))).to_track_quat('Z', 'Y'); lamps.append((l, l.energy))
def render(name, x0, y0, x1, y1, sc, s=None):       # crop in canvas pixels
    r = S.render; r.resolution_x = int(3000 * sc); r.resolution_y = int(1920 * sc); r.resolution_percentage = 100; r.use_border = r.use_crop_to_border = True; r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = x0 / 3000, x1 / 3000, 1 - y1 / 1920, 1 - y0 / 1920
    r.filepath = os.path.join(os.environ.get('TEMP', '.'), 'orbit_' + name + '.exr'); S.cycles.samples = s or spp; bpy.ops.render.render(write_still=True); a = load_image(r.filepath); os.remove(r.filepath); print(name, a.shape, time.time() - t0); return a
def mode(day): 
    so.hide_render = not day; bg.inputs[1].default_value = WS if day else 0.
    for i, v in EM: i.default_value = 0 if day else v
    for l, v in lamps: l.energy = 0 if day else v
def idmode():                                     # window number as grey, everything else black
    m = bpy.data.materials.new('id'); m.use_nodes = True; n = m.node_tree; n.nodes.clear(); a = n.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'idc'; e = n.nodes.new('ShaderNodeEmission'); o = n.nodes.new('ShaderNodeOutputMaterial'); n.links.new(a.outputs['Color'], e.inputs[0]); n.links.new(e.outputs[0], o.inputs[0]); so.hide_render = True; bg.inputs[1].default_value = 0
    k = bpy.data.materials.new('blk'); k.use_nodes = True; n = k.node_tree; n.nodes.clear(); e = n.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (0, 0, 0, 1); o = n.nodes.new('ShaderNodeOutputMaterial'); n.links.new(e.outputs[0], o.inputs[0])
    for ob in S.objects:
        if ob.type == 'MESH':
            for i in range(len(MATS)): ob.data.materials[i] = m if i == WIN else k
    for l, v in lamps: l.energy = 0
    S.cycles.use_denoising = False; S.cycles.pixel_filter_type = 'BOX'; S.cycles.filter_width = .01; S.cycles.use_adaptive_sampling = False
def disp(c): c = np.maximum(c, 0) * .92; c = np.clip((c * (2.51 * c + .03)) / (c * (2.43 * c + .59) + .14), 0, 1); return c ** (1 / 2.2)
def proj(p): return 1500 + p[0] / -p[2] * F, 960 - p[1] / -p[2] * F
def beacons(g, R, T, k):
    out = []; dg = bpy.context.evaluated_depsgraph_get()
    for q in g.beacons:
        p = R @ (np.array(q[:3]) * k) + T; d = unit(p); hit = S.ray_cast(dg, mathutils.Vector((0, 0, 0)), mathutils.Vector(d), distance=np.linalg.norm(p) - .6 * k)[0]
        if not hit: out.append((*proj(p), *q[3:6], q[6], q[7], q[8] * k / -p[2] * 333))
    return out
def bstr(name, B): return 'static const int N%s=%d;static const float4 %sA[%d]={%s};static const float4 %sB[%d]={%s};\n' % (name, len(B), name, len(B), ','.join('float4(%.1f,%.1f,%.2f,%.2f)' % (b[0], b[1], b[5], b[6]) for b in B), name, len(B), ','.join('float4(%.2f,%.2f,%.2f,%.2f)' % (b[2], b[3], b[4], b[7]) for b in B))
if what == 'station':
    g = Geo(7); D = 345.; px, py = 925., 985.; T = np.array([(px - 1500) / F * D, (960 - py) / F * D, -D]); tl, ro = np.radians(13.5), np.radians(-4.0)
    ax = np.array([np.sin(-ro) * np.cos(tl), np.cos(ro) * np.cos(tl), np.sin(tl)]); sp_ = np.radians(20.); u = unit(np.cross(ax, (0, 0, 1))) * -1; v = np.cross(ax, u); R = np.stack([u, v, ax], 1) @ rotz(sp_ + np.pi * 0)
    e = R.T @ np.array([.93, 0, .36]); g.dock = np.arctan2(e[1], e[0]); f = R.T @ np.array([0, 0, 1.]); g.face = np.sign(rotz(g.dock)[:, 1] @ f); station(g)   # the docked ship sits on the camera's right
    ob = add(g, 'station'); ob.matrix_world = mathutils.Matrix([[*R[i], T[i]] for i in range(3)] + [[0, 0, 0, 1]]); bpy.context.view_layer.update(); lights(g, R, T, 1.); B = beacons(g, R, T, 1.); print(len(B), 'beacons', len(lamps), 'lamps')
    mode(True); A = render('sun', *CROP, scale); mode(False); E = render('lit', *CROP, scale); idmode(); I = render('id', *CROP, scale, 1)[..., 0]; Z0 = np.zeros_like(I)
    for ay in (-1, 0, 1):
        for ax_ in (-1, 0, 1): Z0 = np.maximum(Z0, np.roll(I, (ay, ax_), (0, 1)))
    I = np.where(I > .02, I, Z0)
    save_png(os.path.join(SHOT, 'orbit_station.png'), disp(A[..., :3] + E[..., :3] + (1 - A[..., 3:4]) * np.array([.02, .04, .09]))); save_png(os.path.join(SHOT, 'orbit_lit.png'), disp(E[..., :3]))
    if SAVE:
        save_hdr(os.path.join(OUT, 't0.bdl'), A); save_hdr(os.path.join(OUT, 't1.bdl'), E); save_one(os.path.join(OUT, 't2.bdl'), np.clip(A[..., 3], 0, 1)); save_one(os.path.join(OUT, 't6.bdl'), np.clip(I, 0, 1)); open(os.path.join(ROOT, 'looks', 'orbit', 'beacons.hlsl'), 'w').write('// station lights: pixel x, y, period s, phase s / colour, size\n' + bstr('BS', B))
if what == 'ships':                                # small atlas: freighter 720x440, three small craft 240x120, moon 240x240
    AT = [np.zeros((560, 960, n), np.float32) for n in (3, 3, 2)]; txt = ''
    def craft(name, kind, L, W, seed, px, py, D, head, up, w, h, ax, ay):
        global txt, MATS
        g = Geo(seed); ship(g, L, W, seed, kind); T = np.array([(px - 1500) / F * D, (960 - py) / F * D, -D]); x = unit(head); y = unit(np.cross(unit(up), x)); R = np.stack([x, y, np.cross(x, y)], 1); ob = add(g, name); ob.matrix_world = mathutils.Matrix([[*R[i], T[i]] for i in range(3)] + [[0, 0, 0, 1]]); bpy.context.view_layer.update(); lights(g, R, T, 1.)
        B = beacons(g, R, T, 1.); eng = proj(R @ np.array([-L * .5, 0, 0]) + T); box = (px - w // 2, py - h // 2, px + w // 2, py + h // 2); mode(True); a = render(name, *box, 1.); mode(False); e = render(name + 'l', *box, 1.); AT[0][ay:ay + h, ax:ax + w] = a[..., :3]; AT[1][ay:ay + h, ax:ax + w] = e[..., :3]; AT[2][ay:ay + h, ax:ax + w, 0] = a[..., 3]
        print(name, 'engine at', eng[0] - px, eng[1] - py); txt += 'static const float2 %s_E=float2(%.1f,%.1f);\n' % (name, eng[0] - px, eng[1] - py) + bstr(name, [(b[0] - px, b[1] - py, *b[2:]) for b in B] or [(0, 0, 0, 0, 0, 9, 0, .1)]); ob.hide_render = True; bpy.data.objects.remove(ob)
        for l, v in lamps: l.energy = 0
        lamps.clear()
    craft('FR', 'freighter', 60, 9.5, 21, 2640, 1020, 400, (-.83, .05, -.62), (.10, 1, .36), 720, 440, 0, 0)
    craft('SA', 'shuttle', 14, 5, 5, 1500, 960, 330, (.86, .10, .40), (-.05, 1, .35), 240, 120, 0, 440); craft('SB', 'shuttle', 14, 5, 8, 1500, 960, 420, (-.80, .05, -.55), (.05, 1, .45), 240, 120, 240, 440); craft('SC', 'freighter', 30, 4.6, 33, 1500, 960, 450, (.93, .03, -.30), (0, 1, .30), 240, 120, 480, 440)
    # moon
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=8, radius=1); m = bpy.context.object; n = len(m.data.vertices); v = np.empty(n * 3, np.float32); m.data.vertices.foreach_get('co', v); v = v.reshape(-1, 3); v /= np.linalg.norm(v, axis=1)[:, None]; r = np.random.RandomState(3); h = np.zeros(n)
    for i in range(1500):
        c = unit(r.normal(size=3)); q = .012 + .16 * r.rand() ** 9 + .035 * r.rand() ** 2; d = np.linalg.norm(v - c, axis=1) / q; k = d < 1.7; e = d[k]; h[k] += q * (.10 * np.where(e < 1, np.minimum(e ** 3 - 1, -.0) * .9 + .25 * e ** 6, .25 * np.exp(-((e - 1) * 4) ** 2 * 1.0)))
    v = v * (1 + h * .9)[:, None]; m.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); m.data.update(); m.data.polygons.foreach_set('use_smooth', np.ones(len(m.data.polygons), bool)); m.scale = (17, 17, 17); m.location = ((2800 - 1500) / 3, (960 - 600) / 3, -1000)
    mm = bpy.data.materials.new('moon'); mm.use_nodes = True; N = mm.node_tree.nodes; b = [x for x in N if x.type == 'BSDF_PRINCIPLED'][0]; b.inputs['Roughness'].default_value = 1; b.inputs['Specular IOR Level'].default_value = 0; no = N.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 2.1; no.inputs['Detail'].default_value = 9; cr2 = N.new('ShaderNodeValToRGB'); cr2.color_ramp.elements[0].position = .40; cr2.color_ramp.elements[0].color = (.16, .155, .15, 1); cr2.color_ramp.elements[1].position = .60; cr2.color_ramp.elements[1].color = (.42, .41, .39, 1); tcc = N.new('ShaderNodeTexCoord'); L2 = mm.node_tree.links; L2.new(tcc.outputs['Object'], no.inputs['Vector']); L2.new(no.outputs[0], cr2.inputs[0]); L2.new(cr2.outputs[0], b.inputs['Base Color']); m.data.materials.append(mm)
    so.rotation_quaternion = mathutils.Vector((-.80, .10, .25)).to_track_quat('Z', 'Y'); WS = .05; mode(True); bg.inputs[1].default_value = .04; a = render('moon', 2680, 480, 2920, 720, 1.); AT[0][0:240, 720:960] = a[..., :3]; AT[2][0:240, 720:960, 0] = a[..., 3]
    save_png(os.path.join(SHOT, 'orbit_ships.png'), disp(AT[0] + AT[1] + (1 - AT[2][..., :1]) * np.array([.02, .04, .09])))
    if SAVE: save_hdr(os.path.join(OUT, 't3.bdl'), AT[0]); save_hdr(os.path.join(OUT, 't4.bdl'), AT[1]); save_one(os.path.join(OUT, 't7.bdl'), np.clip(AT[2][..., 0], 0, 1)); open(os.path.join(OUT, 'ships.hlsl'), 'w').write('// lights of the ships, pixels from each sprite centre\n' + txt)
print('all done', time.time() - t0)
