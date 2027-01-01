"""Last step for the photo looks: small repairs made straight on the finished layers (safe to run again).
stormy-lake: clean matte round the thin trunks.  autumn-valley: two stray bush tops floating in the fog are covered.  misty-peaks: no pale rim on the skyline."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from photos_lib import *
import struct,zlib
def load(p):
    b=open(p,'rb').read(); w,h,f=struct.unpack('<III',b[4:16]); assert f==28; return (np.frombuffer(zlib.decompress(b[16:],-15),np.uint8).reshape(h,w,4)/255.).astype(np.float32)
which=sys.argv[1:] or ['lake','autumn','peaks']; Y,X=np.mgrid[0:H,0:W].astype(np.float32)
if 'lake' in which:
    o=out('stormy-lake'); a=load(o('t0.bdl')); L=lum(a[...,:3]); n=a[...,3]
    def strip(x0,y0,x1,y1,r): c=x0+(x1-x0)*np.clip((Y-y0)/(y1-y0),0,1); return ss(r+4,r,np.abs(X-c))
    zone=np.maximum(strip(1980,880,1974,1206,7),strip(2182,880,2201,1172,7)*ss(1184,1176,Y)); core=n*zone   # the trunks only; twigs dissolve into the mist
    z=ss(1890,1915,X)*ss(2236,2222,X)*ss(870,940,Y)*ss(1200,1184,Y)
    n2=lerp(n,core,z); show('touch_near',np.dstack([n,n2,z*0]),(1850,800,2500,1300)); a[...,3]=n2; save_mask(o('t0.bdl'),a)
if 'autumn' in which:
    o=out('autumn-valley'); a=load(o('t0.bdl')); m=load(o('t2.bdl')); k=np.zeros((H,W),np.float32)
    for x,y,rx,ry in [(1762,1238,75,42),(1850,1254,48,26),(1932,1260,46,34),(2222,1127,24,26)]: k=np.maximum(k,ss(1.,.72,np.hypot((X-x)/rx,(Y-y)/ry)))
    m[...,0]=np.maximum(m[...,0],k*(1-a[...,3])); m[...,3]*=1-k*(1-a[...,3]); m[...,1]=np.maximum(m[...,1],k); show('touch_fog',np.dstack([m[...,0],a[...,3],k]),(1500,1000,2500,1500)); save_mask(o('t2.bdl'),m)
if 'peaks' in which:   # no pale rim where the rock meets the darker live sky
    o=out('misty-peaks'); a=load(o('t0.bdl')); c=a[...,:3]; s=a[...,3]; near=ss(.0,.35,blur(dil((s>.5).astype(np.float32),6),1,1))*(Y<1150)
    solid=(dil((s>.02).astype(np.float32),7)<.5).astype(np.float32); inn=inpaint(c,solid); L=lum(c); k=near*ss(1.02,1.22,L/np.maximum(lum(inn),.03)); a[...,:3]=lerp(c,inn*(.94+.06*np.minimum(L/np.maximum(lum(inn),.03),1.5))[...,None],k)
    grow=blur(dil(s,1),1,1); a[...,3]=np.where((s>.003)|(grow>.02),np.maximum(s,grow*ss(1.05,1.35,L/np.maximum(lum(inn),.03))),s)*(Y<1150)
    show('touch_peak',lerp(a[...,:3],np.float32([.55,.6,.75])*np.ones_like(c),a[...,3]),(1600,440,2300,860)); save_mask(o('t0.bdl'),a)
