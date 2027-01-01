# where everything stands (run inside cloudsea_rock.py). at(x px, top px, distance, radius, ...)
def at(x,y,D,R,seed,**k): p=px(x,y,D); column(p[0],p[2],p[1],R,seed,**k)
# portrait screen: the great spire and its shoulders
at(650,285,430,34,1,sharp=.26,squash=.9,lean=(5,0)); at(570,470,421,24,21,sharp=.26); at(772,560,415,23,2,sharp=.26); at(480,730,428,22,3,sharp=.32); at(858,850,404,20,4,sharp=.32); at(400,1010,415,20,5,sharp=.35); at(700,1020,392,22,22,sharp=.34)
# main screen, right: the big group
at(2800,490,640,36,6,sharp=.32,squash=.9); at(2905,610,616,30,7,sharp=.30); at(2690,740,612,27,8,sharp=.30); at(2985,530,690,40,9,sharp=.34); at(2590,960,592,25,10,sharp=.32); at(2745,930,572,26,11,sharp=.30); at(2495,1110,604,20,12,sharp=.36); at(2870,1060,556,24,23,sharp=.33)
# main screen, left: smaller, further away
at(1290,770,1080,40,13,sharp=.34); at(1365,850,1050,33,14,sharp=.32); at(1210,880,1130,40,15,sharp=.34); at(1450,960,1010,27,16,sharp=.36); at(1250,960,1020,30,24,sharp=.34)
# lonely ones far out
at(1870,905,2300,42,17,sharp=.36,trees=.3); at(1935,935,2250,36,18,sharp=.34,trees=.3); at(2230,900,2900,52,19,sharp=.4,trees=.3); at(80,860,1700,50,20,sharp=.36,trees=.5); at(190,930,1650,38,25,sharp=.34,trees=.5)
# far ranges: long ridges with spurs
def ridge(D,w,ytop,yvar,seed,nx,nz):
    x0,x1=px(-150,0,D)[0]*1.12,px(3150,0,D)[0]*1.12; x=np.linspace(x0,x1,nx); z=np.linspace(-1,1,nz); X,Z=np.meshgrid(x,z); s=F/D
    P=np.stack([X.ravel()/ (420/s*1.), np.zeros(X.size), np.full(X.size,seed*7.7)],1); crest=(fbm(P,5,seed,.52,True)*.75+fbm(P*.35,3,seed+9)*.6-.45)*yvar/s*2.8+(PCY-ytop)/s
    Q=np.stack([X.ravel(),Z.ravel()*w,np.full(X.size,seed*50.)],1); wob=(fbm(Q/(w*.9),4,seed+5)-.5)*.9; zz=np.abs(Z.ravel()+wob*(1-Z.ravel()**2)); rg=fbm(Q/(w*.42),8,seed+20,.52,True)
    fall=zz**.85*(w*.95); y=crest-fall*(.55+.9*(1-rg))-(1-rg)*w*.10*(.3+zz); y=np.maximum(y,-420)
    G=np.stack([X.ravel(),y,Z.ravel()*w+D],1); N=np.cross(np.gradient(G.reshape(nz,nx,3),axis=0),np.gradient(G.reshape(nz,nx,3),axis=1)).reshape(-1,3); N/=np.linalg.norm(N,axis=1,keepdims=True); ny=np.abs(N[:,1])
    grid_mesh('ridge%d'%seed,G,nx,nz,False,ROCKF,{'crack':np.zeros(len(G)),'green':sm(.45,.75,ny)*.9,'pale':np.zeros(len(G))}); print('ridge',seed,round(time.time()-T0,1),flush=True)
q=max(DET,.3); ridge(3900,520,935,60,31,int(3000*q),int(500*q)); ridge(6400,900,915,75,32,int(3000*q),int(420*q)); ridge(10500,1500,893,80,33,int(3000*q),int(380*q)); ridge(17000,2500,880,85,34,int(3000*q),int(300*q))
