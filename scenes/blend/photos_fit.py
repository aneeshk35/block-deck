import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from photos_lib import *
S=ROOT+'/photos/src/'
def save(n,a): np.save(TMP+f'/{n}.npy',a.astype(np.float16)); show('fit_'+n,a); print(n,a.shape,a.mean())
which=sys.argv[1:] or ['lake','autumn','peaks','city']
if 'lake' in which: save('lake',fit(S+'almsee.jpg',C(W,.78125,0),C(H,.78125,102)))
if 'autumn' in which: save('autumn',fit(S+'autumn-valley.jpg',C(W,.78125,0),C(H,.78125,51)))
if 'peaks' in which:
    s=H/2179; print(3840-W/s)
    save('peaks_up',fit(S+'watzmann.jpg',C(W,s,3840-W/s),C(H,s,-250/s))); save('peaks_lo',fit(S+'watzmann.jpg',C(W,s,3840-W/s),C(H,s,0)))
if 'city' in which:
    k=3072/2406; X=np.arange(W)+.5-100; X=np.where(X<0,-X,np.where(X>2406,2406-(X-2406)*.87,X))*k-.5
    d=np.arange(0,1560,.25); sc=np.interp(d,[0,505,545,980,1015,1170,1200,1450,1470,1560],[1,1,.8,.8,1,1,.85,.85,1,1]); y=np.concatenate([[0],np.cumsum(sc)[:-1]*.25]); y+=455-np.interp(365,d,y); yy=np.interp(np.arange(H)+.5,y,d); print('river line',np.interp(1465,d,y),'tops',y[0],y[-1]); yy=np.where(np.arange(H)<y[0],y[0]-np.arange(H),yy)
    save('city',fit(ROOT+'/photos/neon-city.jpg',X,yy*1966/1540-.5))
