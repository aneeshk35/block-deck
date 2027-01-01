"""cloudsea: renders/cloudsea/rock.npz -> looks/cloudsea/t0..t3.bdl    bash tools/blender.sh blend/cloudsea_pack.py [small]"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cloudsea_lib import *; from bdl import *
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); z=np.load(R+'/renders/cloudsea/'+('rock_small.npz' if 'small' in sys.argv else 'rock.npz')); L=R+'/looks/cloudsea/'
s=z['sun'].astype(F32); k=z['sky'].astype(F32); c=s+k; a=z['alpha'].astype(F32)
save_hdr(L+'t0.bdl',c); 
# t1: rock coverage, share of direct sun, meadow coverage, how much each blade bends
m=np.zeros((1920,3000,4),F32); f=1920//a.shape[0]; up=lambda x:np.repeat(np.repeat(x,f,0),f,1); m[...,0]=up(a); m[...,1]=up(s.sum(-1)/np.maximum(c.sum(-1),1e-4))
if os.path.exists(R+'/renders/cloudsea/meadow.npz'): g=np.load(R+'/renders/cloudsea/meadow.npz'); m[1230:1920,400:2560,2]=g['alpha']; m[1230:1920,400:2560,3]=g['bend']; save_hdr(L+'t7.bdl',g['col'].astype(F32))
save_mask(L+'t1.bdl',m)
 
save_half(L+'t3.bdl',z['dist']); print(c.shape,c.max(),'lit mean',c[a>.9].mean(0))
