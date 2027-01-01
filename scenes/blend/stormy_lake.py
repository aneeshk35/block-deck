"""stormy-lake layers from photos/src/almsee.jpg (run blend/photos_fit.py lake first)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from photos_lib import *
o=out('stormy-lake'); I=np.load(TMP+'/lake.npy').astype(np.float32); K=1.24688; P=lambda l:[(x*K,y*K) for x,y in l]
Y,X=np.mgrid[0:H,0:W].astype(np.float32); L=lum(I); br=I[...,2]-I[...,0]
water=poly(P([(-9,936),(420,937),(715,935),(690,917),(915,915.5),(1000,918),(1010,929),(1200,933),(1560,938),(1562,975),(1480,988),(1560,991),(1600,993),(1850,995),(2000,1001),(2170,1001),(2415,1007),(2415,1560),(-9,1560)]),2)
# swans: white birds on dark water, kept as little cut-outs
sw=np.zeros((H,W),np.float32); wide=sw.copy()
for x,y,r in [(168,934,9),(289,934,10),(352,939,11),(477,935,18),(706,938,12),(749,939,12),(1250,960,17)]:
    e=np.hypot((X-x*K)/(r*K*1.25),(Y-y*K)/(r*K*.75)); wide=np.maximum(wide,ss(1.35,1.,e)); sw=np.maximum(sw,ss(1.15,.9,e)*ss(.40,.58,blur(L,1,1)))
# trees in front: everything there that is not blue haze
left=poly(P([(-9,335),(80,340),(112,440),(200,400),(300,400),(352,520),(470,475),(565,500),(605,610),(645,620),(720,770),(720,940),(-9,940)]),5)
right=poly(P([(1470,480),(1530,410),(1640,310),(1810,310),(1835,225),(2150,225),(2200,140),(2415,140),(2415,1012),(1470,1000)]),5)
low_=ss(690*K,720*K,Y)*ss(1960*K,1880*K,X)
hz=ss(.10,.035,br); hz2=np.maximum(ss(.17,.10,L)*np.maximum(poly(P([(1572,690),(1604,690),(1600,992),(1563,992)]),2),poly(P([(1730,690),(1762,690),(1780,950),(1750,950)]),2)),ss(.30,.17,L)*poly(P([(1785,690),(1965,690),(1965,960),(1800,960),(1820,850),(1785,760)]),3)); near=np.maximum(left*np.maximum(hz,ss(.20,.12,L)),right*np.maximum(hz*(1-low_),np.maximum(ss(.20,.12,L)*(1-low_),hz2*low_)))
near=blur(near,1,1); near=np.maximum(near,left*ss(700*K,820*K,Y)*ss(655*K,600*K,X)); near=np.maximum(near,poly(P([(1560,962),(1860,955),(2415,940),(2415,1012),(1560,1000)]),4))*(1-water*.0)
# far wall behind the dark cliff
far=poly(P([(655,-9),(700,12),(760,42),(830,80),(870,103),(930,140),(1000,185),(1040,205),(1068,225),(1088,262),(1100,268),(1112,266),(1148,276),(1165,350),(1235,395),(1246,420),(1262,480),(1300,540),(1340,610),(1385,680),(1425,712),(1480,716),(2415,716),(2415,-9)]),2)
far=guided(far,L,9,2e-4)*ss(730*K,690*K,Y); far=np.where(ero((far>.5).astype(np.float32),14)>.5,np.maximum(far,ss(730*K,690*K,Y)),far)
# water: calm underlying colour + the glints on top
n=np.zeros_like(water)+water*(1-wide); W0=inpaint(I,n); lw=np.minimum(L,99); lum0=lum(W0); op=dil(ero(blur(lum0,1,1),10),8); op=blur(op,7,2); g=np.clip(lum0-op,0,1); ch=blur(W0,7,2); calm=ch*(op/np.maximum(lum(ch),.02))[...,None]
g*=water*(1-wide); print('glint',g.max(),g[1500:].mean())
base=sharpen(I,1,.3)
save_mask(o('t0.bdl'),rgba(base,near)); save_hdr(o('t1.bdl'),dith(resize(calm,H//2,W//2),1/500)); save_mask(o('t2.bdl'),np.dstack([water,np.clip(g*1.35,0,1),far,sw]))
show('lake_mask',np.dstack([near,water,far])); show('lake_calm',calm,s=2); show('lake_glint',g*1.35,s=2); show('lake_sw',sw,(1450,1100,1700,1250))
