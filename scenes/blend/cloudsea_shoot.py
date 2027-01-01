"""cloudsea rocks, step 2:  bash tools/gpu.sh bash tools/blender.sh blend/cloudsea_shoot.py <scale> <spp> [save]
Renders the saved rocks: sun light and sky light. Run again with the word dist for distance and the packed arrays."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cloudsea_lib import *; from bdl import *
SC=float(sys.argv[1]);SPP=int(sys.argv[2]);SAVE='save' in sys.argv; OUT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/renders/cloudsea/'
bpy.ops.wm.open_mainfile(filepath=OUT+'rock.blend'); sc=setup(scale=SC,spp=SPP); T0=time.time(); pl=bpy.data.objects['deck']; pl.location.z=-33   # below the lowest the clouds ever sink, so its shadow line never shows

if 'dist' not in sys.argv:   # light, in one run; distance in a second, fresh one (memory)
    bg=add_sky(0.0); sun=add_sun(5.2,(1.,.60,.33))
    A=render(OUT+'sun.exr'); sun.hide_render=True; bg.inputs[1].default_value=1.0; B=render(OUT+'sky.exr'); print('light done'); raise SystemExit(0)
A=load_image(OUT+'sun.exr'); B=load_image(OUT+'sky.exr')
sc.view_layers[0].material_override=dist_mat(); sc.cycles.samples=1; sc.cycles.use_denoising=False; sc.cycles.filter_width=.01; pl.hide_render=True; D=load_image(OUT+'dist.exr') if 'reuse' in sys.argv else render(OUT+'dist.exr')   # reuse: only the light changed
d=np.where(D[...,3]>.5,D[...,0],60000.); al=B[...,3]; cs=A[...,:3]+B[...,:3]
np.savez(OUT+('rock.npz' if SAVE else 'rock_small.npz'),sun=A[...,:3].astype(np.float16),sky=B[...,:3].astype(np.float16),alpha=al.astype(np.float16),dist=d.astype(F32))
hz=np.array([.62,.50,.60])*.9; k=(1-np.exp(-np.minimum(d,30000)/5200.))[...,None]; im=cs*(1-k)+hz*k*al[...,None]; im=im+(1-al[...,None])*np.array([.40,.42,.62]); save_png(OUT+'rock.png',film(im)); print('done',round(time.time()-T0,1))
