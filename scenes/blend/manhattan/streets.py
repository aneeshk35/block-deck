import numpy as np, math
d=np.load('data/nyc_work/plan.npz'); occ=d['occ']; X0,Y0,S=-3400.,-5600.,4.
def samp(x,y): i=((y-Y0)/S).astype(int); j=((x-X0)/S).astype(int); ok=(i>=0)&(j>=0)&(i<occ.shape[0])&(j<occ.shape[1]); return np.where(ok,occ[np.clip(i,0,occ.shape[0]-1),np.clip(j,0,occ.shape[1]-1)],0)
def prof(ang,a,b): A=math.radians(ang); aa,bb=np.meshgrid(a,b); return samp(aa*math.cos(A)+bb*math.sin(A),-aa*math.sin(A)+bb*math.cos(A))
best=max((np.var(prof(g,np.arange(-1500,1700,3.),np.arange(-1400,1500,6.)).mean(0)),g) for g in np.arange(28,30,.1)); print('grid angle',best)
g=best[1]
def gaps(a,p,th,mn):
    o=[];i=0
    while i<len(a):
        if p[i]<th:
            j=i
            while j<len(a) and p[j]<th: j+=1
            if a[j-1]-a[i]>=mn and i>0 and j<len(a): o.append((round((a[i]+a[j-1])/2,1),round(a[j-1]-a[i]+2)))
            i=j
        else: i+=1
    return o
a=np.arange(-2100,2100,2.)
for b0,b1 in((-2200,-1500),(-1500,-800),(-800,-100),(-100,700),(700,1500),(1500,2200)): print('avenues b %d..%d'%(b0,b1),gaps(a,prof(g,a,np.arange(b0,b1,4.)).mean(0),.12,14))
b=np.arange(-2300,2300,2.)
for a0,a1 in((-1200,-500),(-500,100),(100,700),(700,1300)): print('streets a %d..%d'%(a0,a1),gaps(b,prof(g,np.arange(a0,a1,4.),b).mean(1),.25,8))
# terrain fit
c=np.load('data/nyc_work/city.npz'); x,y,z,h=c['cx'],c['cy'],c['z0'],c['z1']-c['z0']; k=(y<2600)&(x<3500)&(z>-1)&(h>8); x,y,z=x[k]/3000,y[k]/3000,z[k]
for deg in(2,3,4,5):
    T=[(i,j) for i in range(deg+1) for j in range(deg+1-i)]; M=np.stack([x**i*y**j for i,j in T],1); q=np.linalg.lstsq(M,z,rcond=None)[0]; r=z-M@q
    for _ in range(3): w=np.abs(r)<2.5*r.std(); q=np.linalg.lstsq(M[w],z[w],rcond=None)[0]; r=z-M@q
    print(deg,'resid',r.std(),np.percentile(r,[2,10,50,90,98]))
