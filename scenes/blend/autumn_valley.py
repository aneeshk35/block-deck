"""autumn-valley layers from photos/src/autumn-valley.jpg (run blend/photos_fit.py autumn first)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from photos_lib import *
o=out('autumn-valley'); I=np.load(TMP+'/autumn.npy').astype(np.float32); K=1.24688; P=lambda l:[(x*K,y*K) for x,y in l]
Y,X=np.mgrid[0:H,0:W].astype(np.float32); L=lum(I); sat=(I.max(-1)-I.min(-1))
sky=poly(P([(-9,-9),(-9,197),(120,214),(235,225),(255,232),(490,228),(560,205),(690,212),(770,207),(830,218),(930,262),(1060,318),(1110,333),(1160,336),(1220,320),(1330,310),(1480,305),(1575,294),(1700,310),(1800,328),(1930,304),(2020,315),(2150,342),(2230,370),(2300,352),(2415,334),(2415,-9)]),3)
F=[(-9,868),(80,866),(130,880),(300,838),(400,880),(480,905),(600,898),(640,880),(700,880),(740,852),(785,842),(835,902),(900,938),(960,898),(1000,930),(1080,938),(1170,943),(1220,985),(1280,1015),(1330,1028),(1480,1030),(1510,1062),(1590,1056),(1640,1062),(1700,1110),(1760,1072),(1850,1060),(1880,1010),(1930,985),(2010,915),(2200,845),(2415,850)]
f=poly(P(F+[(2415,1560),(-9,1560)])); col=np.maximum(ss(.12,.24,sat),ss(.62,.46,L)); sure=ero(f,38); mayb=dil(f,34)
front=np.clip(np.maximum(blur(sure,8),blur(mayb,9)*blur(np.maximum(col,ero(dil(col,2),2)),1,1)),0,1)
top=ss(480*K,492*K,Y+8*np.sin(X/170.))
fog=ss(.60,.76,L)*ss(.20,.10,sat)*top*(1-ss(1150*K,1180*K,Y))*(1-front); fog*=1-poly(P([(1572,556),(1700,515),(1830,470),(2100,430),(2415,320),(2415,618),(2250,650),(2060,668),(1930,652),(1830,632),(1788,606),(1850,570),(1700,562)]),4); fog=blur(fog,2,2)
w=(blur(fog,3,2)>.93).astype(np.float32); A=inpaint(I,w); A=lerp(blur(A,9),blur(A,3),blur(w,6)); 
prox=blur(fog,26); prox=np.maximum(prox,blur(fog,60)*.9)*top*(1-sky)
far=1-ss(470*K,500*K,Y)          # hazy mountains behind: never touched by near fog
hill=(1-sky)*(1-blur(fog,3))*(1-far*.7)
save_mask(o('t0.bdl'),rgba(sharpen(I,1,.3),front)); save_hdr(o('t1.bdl'),dith(resize(A,H//2,W//2),1/450)); save_mask(o('t2.bdl'),np.dstack([fog,prox*(1-far),sky,hill]))
show('autumn_mask',np.dstack([front,fog,sky])); show('autumn_A',A,s=2); show('autumn_prox',prox,s=2)
