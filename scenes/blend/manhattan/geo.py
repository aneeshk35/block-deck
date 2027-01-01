# survey -> data/nyc_work/city.npz : one clean mesh with per-face facts. CPU only. Also a plan picture and the street gaps.
import numpy as np, sys
from bdl import *
OUT='data/nyc_work/'; P=[];FL=[];FB=[];FK=[];Z0=[];Z1=[];nb=0
for n in('DA12','DA13'):
    d=np.load('data/nyc/%s.npz'%n); k=d['face_kind']<2; vk=np.repeat(k,d['face_len']); P.append(d['verts'][vk]); FL.append(d['face_len'][k]); FB.append(d['face_bld'][k]+nb); FK.append(d['face_kind'][k]); Z0.append(d['bld_z0']); Z1.append(d['bld_z1']); nb+=len(d['bld_z0'])
v=np.concatenate(P); fl=np.concatenate(FL).astype(np.int64); fb=np.concatenate(FB); fk=np.concatenate(FK); z0=np.concatenate(Z0); z1=np.concatenate(Z1)
fs=np.concatenate([[0],np.cumsum(fl)[:-1]]); fi=np.repeat(np.arange(len(fl)),fl)
nx=np.arange(len(v))+1; nx[fs+fl-1]=fs
o=v[fs][fi].astype(np.float64); a=v-o; b=v[nx]-o; N=np.stack([np.bincount(fi,c) for c in np.cross(a,b).T],1)*.5; ar=np.linalg.norm(N,axis=1); N/=np.maximum(ar,1e-9)[:,None]
# do walls look outwards? compare with the building centre
cx=np.bincount(fb[fi],v[:,0])/np.maximum(np.bincount(fb[fi]),1); cy=np.bincount(fb[fi],v[:,1])/np.maximum(np.bincount(fb[fi]),1); fc=np.stack([np.bincount(fi,v[:,i])/fl for i in range(3)],1)
s=N[:,0]*(fc[:,0]-cx[fb])+N[:,1]*(fc[:,1]-cy[fb]); w=fk==0; print('outward share of walls by area',(ar*w*(s>0)).sum()/(ar*w).sum(),'roofs up',(ar*(~w)*(N[:,2]>0)).sum()/(ar*~w).sum())
flat=np.abs(N[:,2])<.35; tx,ty=-N[:,1],N[:,0]; l=np.maximum(np.hypot(tx,ty),1e-9); tx,ty=tx/l,ty/l
u=v[:,0]*tx[fi]+v[:,1]*ty[fi]; um=np.full(len(fl),1e9); uM=-um; np.minimum.at(um,fi,u); np.maximum.at(uM,fi,u); u=u-um[fi]; uw=uM-um
fz0=np.full(len(fl),1e9);fz1=-fz0; np.minimum.at(fz0,fi,v[:,2]); np.maximum.at(fz1,fi,v[:,2])
np.savez(OUT+'city.npz',v=v.astype(np.float32),fs=fs.astype(np.int32),fl=fl.astype(np.int32),fb=fb.astype(np.int32),wall=flat,area=ar.astype(np.float32),N=N.astype(np.float32),fc=fc.astype(np.float32),u=u.astype(np.float32),uw=uw.astype(np.float32),fz0=fz0.astype(np.float32),fz1=fz1.astype(np.float32),z0=z0,z1=z1,cx=cx.astype(np.float32),cy=cy.astype(np.float32))
# plan, 4 m per pixel: ground covered by roofs
X0,Y0,S=-3400.,-5600.,4.; W,H=2100,3200; occ=np.zeros((H,W),np.float32); hgt=np.zeros((H,W),np.float32)
r=np.where((~flat)&(ar>3))[0]
import bmesh
for f in r:
    q=v[fs[f]:fs[f]+fl[f]]; x=(q[:,0]-X0)/S; y=(q[:,1]-Y0)/S; a0,a1,b0,b1=int(x.min()),int(x.max())+1,int(y.min()),int(y.max())+1
    if a0<0 or b0<0 or a1>=W or b1>=H: continue
    gx,gy=np.meshgrid(np.arange(a0,a1)+.5,np.arange(b0,b1)+.5); ins=np.zeros(gx.shape,bool); j=len(q)-1
    for i in range(len(q)):
        if y[i]!=y[j]: ins^=((y[i]>gy)!=(y[j]>gy))&(gx<(x[j]-x[i])*(gy-y[i])/(y[j]-y[i])+x[i])
        j=i
    s_=occ[b0:b1,a0:a1]; s_[ins]=1; h_=hgt[b0:b1,a0:a1]; h_[ins]=np.maximum(h_[ins],q[:,2].max())
np.savez_compressed(OUT+'plan.npz',occ=occ.astype(np.uint8),hgt=hgt); save_png(OUT+'plan.png',np.clip(occ*.25+hgt/300,0,1)[::-1])
