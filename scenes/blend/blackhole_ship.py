"""Event Horizon: the little survey ship. An original design: shielded nose, open truss spine, tank clusters, four radiator wings, three engines.
bash tools/blender.sh blend/blackhole_ship.py   -> looks/blackhole/t7.bdl (half-float RGBA, light premultiplied)"""
import bpy, os, sys, random, numpy as np
from mathutils import Vector, Matrix
from math import *
from bdl import *
from bdl import _put
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); W, H = 540, 300; random.seed(4)
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
def mat(n, col, rough, metal, em=0):
    m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if em: b.inputs['Emission Color'].default_value = (*col, 1); b.inputs['Emission Strength'].default_value = em
    return m
hull = mat('hull', (.55, .54, .52), .42, .6); dark = mat('dark', (.07, .075, .085), .5, .5); foil = mat('foil', (.80, .52, .22), .3, .9); rad = mat('rad', (.16, .17, .20), .35, .7); win = mat('win', (1, .80, .5), .5, 0, 9); white = mat('white', (.8, .8, .8), .5, .1)
def add(m): o = bpy.context.object; o.data.materials.append(m); return o
def cyl(x0, x1, r0, r1, m, y=0, z=0, n=48):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r0, radius2=r1, depth=x1 - x0, location=((x0 + x1) / 2, y, z), rotation=(0, pi / 2, 0)); return add(m)
def box(c, s, m, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=c, rotation=rot); o = bpy.context.object; o.scale = s; return add(m)
def rod(a, b, r, m):
    a, b = Vector(a), Vector(b); d = b - a; bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=r, depth=d.length, location=(a + b) / 2, rotation=d.to_track_quat('Z', 'Y').to_euler()); return add(m)
# x forward. nose with a blunt shield
cyl(4.55, 4.75, .95, .80, white); cyl(4.75, 4.9, .80, .35, white); cyl(3.0, 4.35, .50, .50, hull); cyl(4.35, 4.55, .50, .3, dark); cyl(2.6, 3.0, .32, .50, hull); cyl(3.55, 3.7, .56, .56, dark); cyl(3.05, 3.12, .55, .55, foil)
for a in range(10):
    t = a / 10 * 2 * pi
    if a % 4: box((3.35, .505 * cos(t), .505 * sin(t)), (.16, .05, .05), win, (t, 0, 0))
    if a % 3: box((4.05, .505 * cos(t), .505 * sin(t)), (.08, .05, .05), win, (t, 0, 0))
box((3.9, 0, .66), (.5, .28, .22), dark); box((3.4, 0, -.62), (.8, .3, .2), hull)
# truss spine
q = .27; nb = 11; x0, x1 = -3.2, 2.7; st = (x1 - x0) / nb
for y in (-q, q):
    for z in (-q, q): rod((x0, y, z), (x1, y, z), .035, hull)
for i in range(nb + 1):
    x = x0 + i * st; c = [(-q, -q), (q, -q), (q, q), (-q, q)]
    for k in range(4):
        a, b = c[k], c[(k + 1) % 4]; rod((x, *a), (x, *b), .025, hull)
        if i < nb: rod((x, *a), (x + st, *b), .018, dark)
cyl(-3.2, 2.7, .10, .10, dark)
# tanks and cargo round the spine
for x, r in ((1.55, .42), (.55, .42)):
    for k in range(4):
        t = k * pi / 2 + pi / 4; y, z = .66 * cos(t), .66 * sin(t); bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=20, radius=r, location=(x, y, z)); o = add(foil if k % 2 else white); bpy.ops.object.shade_smooth(); rod((x, y * .3, z * .3), (x, y, z), .05, dark)
for k in range(4):
    t = k * pi / 2; box((-.45, .52 * cos(t), .52 * sin(t)), (.62, .42, .42), hull if k % 2 else dark, (t, 0, 0)); box((-.45, .75 * cos(t), .75 * sin(t)), (.4, .06, .22), foil, (t, 0, 0))
# radiator wings
for k in range(4):
    t = k * pi / 2 + pi / 4 + .12; u = Vector((0, cos(t), sin(t)))
    for j in range(5):
        c = Vector((-1.85 - .02 * j, 0, 0)) + u * (.62 + j * .46); box(c, (1.25 - .13 * j, .43, .022), rad, (t, 0, 0)); box(c + u * .22, (1.27 - .13 * j, .03, .05), hull, (t, 0, 0))
    rod(Vector((-1.85, 0, 0)), Vector((-1.9, 0, 0)) + u * 2.75, .035, hull)
# engine block
cyl(-4.0, -3.1, .74, .52, hull); cyl(-4.12, -4.0, .80, .80, dark); cyl(-3.5, -3.42, .72, .72, foil)
for k in range(3): t = k * 2 * pi / 3 + pi / 2; cyl(-4.75, -4.1, .36, .15, dark, .40 * cos(t), .40 * sin(t))
# greebles and antennas
for i in range(150):
    x = random.choice([random.uniform(3.0, 4.3), random.uniform(-3.9, -3.15)]); t = random.uniform(0, 2 * pi); r = .50 if x > 0 else .52 + (-3.1 - x) * .24; box((x, r * cos(t), r * sin(t)), (random.uniform(.04, .2), random.uniform(.03, .12), random.uniform(.03, .1)), random.choice([hull, dark, dark, white]), (t, 0, 0))
rod((3.9, 0, .7), (3.6, 0, 1.75), .015, hull); rod((3.8, .1, -.7), (4.1, .1, -1.5), .012, hull); bpy.ops.mesh.primitive_uv_sphere_add(radius=.32, location=(2.55, 0, .95), segments=32); o = bpy.context.object; o.scale = (1, 1, .3); o.rotation_euler = (0, .9, 0); add(white); rod((2.5, 0, .3), (2.52, 0, .9), .03, dark)
# camera: three quarter view from a little behind and above; nose right, tipped down toward the hole
cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); S.collection.objects.link(co); S.camera = co; cam.type = 'ORTHO'; cam.ortho_scale = 10.6
v = Vector((-.42, -1, .30)).normalized(); z = v; x = Vector((0, 0, 1)).cross(z).normalized(); y = z.cross(x); r = Matrix((x, y, z)).transposed(); co.matrix_world = Matrix.Translation(v * 30) @ (r @ Matrix.Rotation(radians(9), 3, 'Z')).to_4x4()
def sun(d, col, e, ang):   # d = where the light comes from, in screen axes (right, up, to viewer)
    l = bpy.data.lights.new('s', 'SUN'); l.color = col; l.energy = e; l.angle = ang; o = bpy.data.objects.new('s', l); S.collection.objects.link(o); w = x * d[0] + y * d[1] + z * d[2]; o.rotation_euler = w.to_track_quat('Z', 'Y').to_euler()
sun((1, -.10, -.30), (1, .72, .40), 9, .10); sun((.9, .35, .30), (1, .70, .38), 1.3, .3); sun((-.5, .8, .5), (.35, .55, 1), .16, .6)
wd = bpy.data.worlds.new('w'); S.world = wd; wd.use_nodes = True; wd.node_tree.nodes['Background'].inputs[0].default_value = (.010, .012, .018, 1)
S.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
for d in p.devices: d.use = d.type == 'OPTIX'
S.cycles.device = 'CPU'; S.cycles.samples = 400; S.cycles.use_denoising = False; S.render.film_transparent = True; S.render.resolution_x, S.render.resolution_y = W, H; S.cycles.filter_width = 1.1; S.render.image_settings.file_format = 'OPEN_EXR'; S.render.image_settings.color_mode = 'RGBA'; S.render.filepath = os.path.join(ROOT, 'renders', 'shots', 'blackhole_ship.exr'); bpy.ops.render.render(write_still=True)
a = load_image(S.render.filepath); a[..., :3] = np.minimum(a[..., :3], 5); _put(os.path.join(ROOT, 'looks', 'blackhole', 't7.bdl'), W, H, 10, a.astype('<f2').tobytes()); print(a.max((0, 1)))
bg = np.array([.05, .03, .015]); save_png(os.path.join(ROOT, 'renders', 'shots', 'blackhole_ship.png'), np.clip(a[..., :3] + bg * (1 - a[..., 3:]), 0, 1) ** (1 / 2.2)); os.remove(S.render.filepath)
# where lamps sit, in 0-1 picture coordinates
from bpy_extras.object_utils import world_to_camera_view as wc
for n, q in (('top', (3.6, 0, 1.78)), ('tail', (-4.0, 0, .85)), ('wingA', (-1.9, 2.75 * cos(pi * .75 + .12), 2.75 * sin(pi * .75 + .12))), ('wingB', (-1.9, 2.75 * cos(pi * 1.25 + .12), 2.75 * sin(pi * 1.25 + .12))), ('engine', (-4.75, 0, 0)), ('back', (-6.75, 0, 0))): c = wc(S, co, Vector(q)); print(n, round(c.x, 4), round(1 - c.y, 4))
