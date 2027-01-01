"""Shared maths for the cloudsea look: threaded noise, fracture cells, mesh and render helpers."""
import numpy as np, bpy, math, os, time
from concurrent.futures import ThreadPoolExecutor
F32=np.float32
F=2200.0; PCX=1700.0; PCY=960.0           # focal length and principal point in canvas pixels
SUN=np.array([-0.82,0.245,-0.50]); SUN=SUN/np.linalg.norm(SUN)   # look space: x right, y up, z forward
def par(fn,n,chunk=60000,workers=18):
    s=[(i,min(i+chunk,n)) for i in range(0,n,chunk)]
    with ThreadPoolExecutor(workers) as ex: r=list(ex.map(lambda a:fn(*a),s))
    return [np.concatenate([x[k] for x in r]) for k in range(len(r[0]))] if isinstance(r[0],tuple) else np.concatenate(r)
def hsh(x,y,z,s):
    h=(x.astype(np.uint32)*np.uint32(374761393)+y.astype(np.uint32)*np.uint32(668265263)+z.astype(np.uint32)*np.uint32(2147483647)+np.uint32((s*1274126177)&0xffffffff))
    h=(h^(h>>np.uint32(13)))*np.uint32(1274126177); h=(h^(h>>np.uint32(15)))*np.uint32(2246822519); return h^(h>>np.uint32(14))
def r01(h,k=0):
    if k: h=(h+np.uint32(k*2654435769&0xffffffff)); h=(h^(h>>np.uint32(16)))*np.uint32(73244475); h=h^(h>>np.uint32(15))
    return (h&np.uint32(0xffffff)).astype(F32)/F32(16777216)
def vnoise(P,s=0):   # smooth gradient-free value noise 0-1
    def f(a,b):
        p=P[a:b]; i=np.floor(p); q=(p-i).astype(F32); i=i.astype(np.int64); q=q*q*q*(q*(q*6-15)+10); o=0
        for dx in(0,1):
            for dy in(0,1):
                for dz in(0,1):
                    w=(q[:,0] if dx else 1-q[:,0])*(q[:,1] if dy else 1-q[:,1])*(q[:,2] if dz else 1-q[:,2]); o=o+w*r01(hsh(i[:,0]+dx,i[:,1]+dy,i[:,2]+dz,s))
        return o
    return par(f,len(P))
M3=np.array([[0.0,1.6,1.2],[-1.6,0.72,-0.96],[-1.2,-0.96,1.28]])
def fbm(P,o=5,s=0,g=.5,ridge=False):
    a=1.;S=0;W=0;P=P.astype(np.float64)
    for k in range(o):
        n=vnoise(P,s+k)
        if ridge: n=1-np.abs(2*n-1); n=n*n
        S=S+a*n;W+=a;a*=g;P=P@M3.T+7.3
    return S/W
def cells(P,s=0,jit=.95):   # fracture cells: random per cell (3), offset to its centre (3), edge distance F2-F1
    def f(a,b):
        p=P[a:b]; i=np.floor(p); q=(p-i).astype(F32); i=i.astype(np.int64); n=b-a
        d1=np.full(n,9,F32);d2=np.full(n,9,F32);H=np.zeros(n,np.uint32);V=np.zeros((n,3),F32)
        for dx in(-1,0,1):
            for dy in(-1,0,1):
                for dz in(-1,0,1):
                    h=hsh(i[:,0]+dx,i[:,1]+dy,i[:,2]+dz,s); v=np.stack([dx+.5+(r01(h,1)-.5)*jit-q[:,0],dy+.5+(r01(h,2)-.5)*jit-q[:,1],dz+.5+(r01(h,3)-.5)*jit-q[:,2]],1)
                    d=np.sqrt((v*v).sum(1)); m=d<d1; d2=np.where(m,d1,np.minimum(d2,d)); d1=np.where(m,d,d1); H=np.where(m,h,H); V[m]=v[m]
        return np.stack([r01(H,4),r01(H,5),r01(H,6)],1),V,d2-d1
    return par(f,len(P))
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def bl(P): return np.stack([P[:,0],P[:,2],P[:,1]],1)      # look space -> blender space
def grid_mesh(name,P,nu,nv,wrap,mat,attrs={}):   # P (nv*nu,3) in look space, rows = v
    iu=np.arange(nu if wrap else nu-1); iv=np.arange(nv-1); a=(iv[:,None]*nu+iu[None]).ravel(); b=(iv[:,None]*nu+(iu[None]+1)%nu).ravel()
    q=np.stack([a,b,b+nu,a+nu],1).astype(np.int32); return raw_mesh(name,bl(P),q,mat,attrs)
def raw_mesh(name,V,Q,mat,attrs={},smooth=True):
    k=Q.shape[1]; me=bpy.data.meshes.new(name); me.vertices.add(len(V)); me.vertices.foreach_set('co',V.astype(F32).ravel()); me.loops.add(Q.size); me.loops.foreach_set('vertex_index',Q.astype(np.int32).ravel())
    me.polygons.add(len(Q)); me.polygons.foreach_set('loop_start',np.arange(0,Q.size,k,dtype=np.int32)); me.update(calc_edges=True)
    if smooth: me.polygons.foreach_set('use_smooth',np.ones(len(Q),bool))
    for n,v in attrs.items():
        if v.ndim==2: at=me.attributes.new(n,'FLOAT_VECTOR','POINT'); at.data.foreach_set('vector',v.astype(F32).ravel())
        else: at=me.attributes.new(n,'FLOAT','POINT'); at.data.foreach_set('value',v.astype(F32))
    me.materials.append(mat); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
class NT:   # tiny node helper
    def __init__(s,nt): s.nt=nt; s.nt.nodes.clear()
    def n(s,t,inp={},out=0,**kw):
        d=s.nt.nodes.new(t)
        for k,v in kw.items(): setattr(d,k,v)
        for k,v in inp.items():
            i=d.inputs[k]
            if isinstance(v,tuple) and len(v)==2 and hasattr(v[0],'outputs'): s.nt.links.new(v[0].outputs[v[1]],i)
            elif hasattr(v,'outputs'): s.nt.links.new(v.outputs[0],i)
            else: i.default_value=v
        return d
    def attr(s,name): return s.n('ShaderNodeAttribute',attribute_name=name)
    def math(s,op,a,b=0.,c=0.,clamp=False): return s.n('ShaderNodeMath',{0:a,1:b,2:c},operation=op,use_clamp=clamp)
    def mix(s,f,a,b,mode='MIX'):
        d=s.nt.nodes.new('ShaderNodeMix'); d.data_type='RGBA'; d.blend_type=mode
        for i,v in((0,f),(6,a),(7,b)):
            if isinstance(v,tuple) and len(v)==2: s.nt.links.new(v[0].outputs[v[1]],d.inputs[i])
            elif hasattr(v,'outputs'): s.nt.links.new(v.outputs[0],d.inputs[i])
            else: d.inputs[i].default_value=v
        return (d,2)
    def ramp(s,x,a,b): return s.n('ShaderNodeMapRange',{0:x,1:a,2:b,3:0.,4:1.},interpolation_type='SMOOTHSTEP')
def setup(w=3000,h=1920,scale=1.,spp=64):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='OPTIX'; pr.get_devices()
    for d in pr.devices: d.use=d.type=='OPTIX'
    sc.cycles.device='GPU'; sc.cycles.samples=spp; sc.cycles.use_denoising=True; sc.cycles.denoiser='OPENIMAGEDENOISE'; sc.cycles.denoising_input_passes='RGB_ALBEDO_NORMAL'; sc.cycles.denoising_prefilter='ACCURATE'
    sc.cycles.max_bounces=5; sc.cycles.use_adaptive_sampling=False; sc.cycles.sample_clamp_indirect=6; sc.cycles.filter_width=1.2
    sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.resolution_percentage=int(scale*100); sc.render.film_transparent=True; sc.render.image_settings.file_format='OPEN_EXR'; sc.render.image_settings.color_depth='32'; sc.render.image_settings.color_mode='RGBA'; sc.view_settings.view_transform='Raw'
    c=bpy.data.cameras.new('c'); c.sensor_width=36; c.lens=F/3000*36; c.shift_x=(1500-PCX)/3000; c.shift_y=0; c.clip_start=.1; c.clip_end=60000; o=bpy.data.objects.new('c',c); o.rotation_euler=(math.pi/2,0,0); sc.collection.objects.link(o); sc.camera=o; return sc
def add_sun(strength,col,ang=.9):
    from mathutils import Vector
    l=bpy.data.lights.new('sun','SUN'); l.energy=strength; l.color=col; l.angle=math.radians(ang); o=bpy.data.objects.new('sun',l); o.rotation_euler=Vector((SUN[0],SUN[2],SUN[1])).to_track_quat('Z','Y').to_euler(); bpy.context.scene.collection.objects.link(o); return o
def add_sky(strength):
    w=bpy.data.worlds.new('w'); bpy.context.scene.world=w; w.use_nodes=True; t=NT(w.node_tree); g=t.n('ShaderNodeTexCoord'); x=t.n('ShaderNodeSeparateXYZ',{0:(g,0)}); f=t.ramp((x,2),-.02,.75)
    warm=t.ramp((x,0),.6,-1.); hz=t.mix(warm,(.46,.44,.60,1),(1.0,.66,.52,1)); c=t.mix(f,hz,(.17,.30,.62,1)); b=t.n('ShaderNodeBackground',{0:c,1:strength}); t.n('ShaderNodeOutputWorld',{0:b}); return b
def dist_mat():
    m=bpy.data.materials.new('dist'); m.use_nodes=True; t=NT(m.node_tree); c=t.n('ShaderNodeCameraData'); e=t.n('ShaderNodeEmission',{0:(1,1,1,1),1:(c,2)}); t.n('ShaderNodeOutputMaterial',{0:e}); return m
def render(path):
    from bdl import load_image
    sc=bpy.context.scene; sc.render.filepath=path; t=time.time(); bpy.ops.render.render(write_still=True); print('render',os.path.basename(path),round(time.time()-t,1),'s',flush=True); return load_image(path)
def film(c):   # same as kit film() without vignette, for previews
    x=c*.92; a=np.clip((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0,1)**(1/2.2); g=(a*[.3,.6,.1]).sum(-1,keepdims=True); a=g+(a-g)*1.14; a=np.clip(a,0,1); return a+(a*a*(3-2*a)-a)*.22
