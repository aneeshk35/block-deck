// Above the Clouds: rock towers rendered in Blender, a cloud sea marched live in 3D between them.
// t0 rock light (HDR)  t1 rock coverage, share of direct sun, meadow coverage, blade height  t3 distance in metres  t4 cloud block  t5 cloud detail  t6 map from above  t7 meadow (HDR, cropped)
#define LOW 2
static const float2 PC=float2(1700.,960.);static const float FL=2200.;
static const float3 SUN=normalize(float3(-.82,.245,-.50));
static const float3 SUNC=float3(1.,.60,.35)*1.30,SKYC=float3(.29,.38,.76)*.35;
// n whole turns in the two hours after which the engine clock restarts, so nothing jumps
#define TU(n) (t*(n)*(6.2831853/7200.))
float3 ray(float2 p){return normalize(float3((p.x-PC.x)/FL,(PC.y-p.y)/FL,1.));}
float dist(float2 p){return T3.SampleLevel(SP,p/REF,0).r;}
// sky, wisps and cloud shadows use tm; in the last minute of the two hours they fade into their own start
static float tm=0.;
// one trilinear read of the cloud block: x = metres below the cloud surface, y = sunlight that gets here
float2 blockAt(float3 q){float k=clamp(q.y/4.-.5,0.,30.99),i=floor(k);float2 a=float2(fmod(i,8.),floor(i/8.))*514.+1.+frac(q.xz/2048.)*512.;float4 s=T4.SampleLevel(S,a/float2(4112.,2056.),0);float2 r=lerp(s.xz,s.yw,k-i);r.x=(r.x-.5)*80.;return r;}
float2 fine(float3 q){q=frac(q)*64.;float i=floor(q.y);float2 a=float2(fmod(i,8.),floor(i/8.))*66.+1.+q.xz;float4 s=T5.SampleLevel(S,a/528.,0);return lerp(s.xz,s.yw,q.y-i);}
float4 above(float2 xz){return T6.SampleLevel(S,(xz-float2(-1600.,0.))/4048.,0);}
static const float YB=-196.;
float2 cloud(float3 w,float D,out float hy){
 float4 m=above(w.xz);float near=m.r;
 float y=w.y-YB-(6.*sin(TU(80.))+near*(20.+13.*sin(TU(126.)+w.x*.02+w.z*.013))-m.b*10.);hy=y;
 float2 a=blockAt(float3(w.x-t*(2048.*8./7200.),y,w.z+t*(2048./7200.))),b=blockAt(float3((w.x-t*(1256.4417*22./7200.))*1.63+700.,y*1.25+12.,(w.z-t*(1256.4417/7200.))*1.63+300.));b.x*=.62;
 float2 r=a;float k=saturate(.5+.5*(b.x-a.x)/14.);r=lerp(a,b,k);r.x+=k*(1.-k)*7.;
 float sea=40.+10.*sin(w.x*.0061+1.)*sin(w.z*.0047)+D*.0035-y;float ks=saturate(.5+.5*(sea-r.x)/16.);r.x=lerp(r.x,sea,ks)+ks*(1.-ks)*8.;
 if(r.x>-14.&&D<3200.){float3 q=w-float3(t*(598.*37./7200.),t*(-598.*3./7200.),0.);float2 n=fine(q/46.);float2 n2=fine(q/13.+.37);float e=saturate(1.-D/3200.);r.x+=((n.x-.62)*16.+(n2.x-.55)*7.5*saturate(1.-D/1300.))*e;}
 return r;}
float3 airCol(float3 d){float s=saturate(dot(normalize(d.xz),normalize(SUN.xz))*.5+.55);return lerp(float3(.30,.31,.52),float3(.86,.54,.45),s*s)*.74;}
float hazeK(float D){return 1.-exp(-pow(D/7600.,1.2));}
// marches the cloud sea along the view ray and stops at the rock behind it
float4 low(float2 p){
 if(tex(T1,p).b>.999)return float4(0,0,0,0);float3 d=ray(p);float top=-58.;if(d.y>-.0035)return float4(0,0,0,1);
 float D=min(dist(p),16000.),s=top/d.y,e=min(D,(YB+4.)/d.y);if(s>=e)return float4(0,0,0,1);
 float2 jp=floor(p/LOW);float j=frac(52.9829189*frac(dot(jp,float2(.06711056,.00583715))));float T=1.,pv=0.,ps=0.;float3 c=0;s+=j*(1.6+s*.0085);float ph=.62+.5*pow(saturate(dot(d,SUN)*.5+.5),2.);bool in0=false;
 [loop]for(int i=0;i<64;i++){
  if(s>e||T<.015)break;float3 w=d*s;float hy;float2 v=cloud(w,s,hy);float mn=3.+s*.0095;
  if(v.x>0.){
   if(!in0){in0=true;if(ps>0.){s-=(s-ps)*v.x/(v.x-pv);w=d*s;v=cloud(w,s,hy);v.x=max(v.x,0.);}}
   float den=saturate((v.x+1.)/(11.+s*.004))*saturate((D-s)/(12.+s*.03));float al=1.-exp(-den*mn*.085);
   float sun=v.y*(1.-.85*above(w.xz).g);float crev=saturate(1.2-v.x/30.);float amb=(.30+.70*saturate((hy-20.)/80.))*crev;
   if(s<3000.){float3 w2=w+SUN*(8.+s*.007);float hz;float2 v2=cloud(w2,s,hz);float dl=saturate(.5+(v.x-v2.x)/(15.+s*.011));sun*=(.03+1.52*dl*dl*(3.-2.*dl));}
   float3 L=SUNC*sun*ph+SKYC*amb*1.35;L=lerp(L,airCol(d)*1.12,hazeK(s));c+=T*al*L;T*=1.-al;s+=mn;}
  else{in0=false;pv=v.x;ps=s;s+=max(mn,-v.x*(.8+s*.0007));}}
 return float4(c,T);}
// low-res clouds brought up to full size without bleeding over rock edges
float4 cloudsAt(float2 p,float D){float2 g=p/LOW-.5,i=floor(g),f=g-i;float4 c=0;float W=1e-12;
 for(int k=0;k<4;k++){float2 o=float2(k&1,k>>1),q=clamp(i+o,0.,REF/LOW-1.);float dd=max(dist((q+.5)*LOW),1.);float w=(o.x>.5?f.x:1.-f.x)*(o.y>.5?f.y:1.-f.y)+.004;float r=(D/dd-1.)*14.;w/=1.+min(r*r,1e4)*30.;c+=w*LO.Load(int3(q,0));W+=w;}return c/W;}
float3 sky(float2 p,float3 d){float h=saturate(d.y/.42);float s=saturate(dot(normalize(d.xz),normalize(SUN.xz))*.5+.60);
 float3 c=lerp(lerp(float3(.56,.38,.46),float3(1.02,.60,.40),s),float3(.27,.31,.58),smoothstep(0.,.40,h));c=lerp(c,float3(.085,.145,.36),smoothstep(.22,1.,h));
 // thin high cirrus, combed by the wind
 float2 q=d.xz/(d.y+.12)*1.9;q.x-=tm*.0024;float2 r=float2(q.x*.9+q.y*.42,q.y*1.5-q.x*.36);float wx=fbm(r*.9+3.,3)-.5,wy=fbm(r*1.3+31.,3)-.5;float a=fbm(float2(r.x*1.5+wx*2.4,r.y*4.2+wy*3.4),6),b=fbm(r*.62+float2(9.+tm*.0011,2.),3);
 float ci=smoothstep(.52,.90,a*.60+b*.52)*smoothstep(.03,.16,d.y);return lerp(c,float3(1.12,.76,.64)*(.72+.25*s),ci*.60);}
// torn wisps of cloud at a fixed distance, passing in front of or behind the towers. y0 = height on screen, h = thickness
float2 wisp1(float2 p,float Z,float D,float y0,float h,float v,float sd){float n0=fbm(float2((p.x-tm*v)/760.+sd,sd),2)-.5;float y=(p.y-y0-n0*h*1.7)/h;if(abs(y)>1.||D<Z-60.)return 0.;
 float2 q=float2((p.x-tm*v)/210.,p.y/105.)+sd*7.;float2 w=float2(fbm(q*.8+tm*.012,3),fbm(q*.8+9.-tm*.010,3))-.5;float n=fbm(q+w*2.6+float2(0.,tm*.018),5);float g=smoothstep(.42,.66,vn(float2((p.x-tm*v)/520.+sd*3.,sd*5.)));
 float a=smoothstep(.44,.80,n+.10*(1.-y*y))*pow(saturate(1.-y*y),1.3)*g*saturate((D-Z+60.)/120.);return float2(a,saturate(.5+(n-.5)*1.4-y*.35));}
float2 wisp(float2 p,float Z,float D,float y0,float h,float v,float sd,float xf){float2 a=wisp1(p,Z,D,y0,h,v,sd);if(xf>0.){tm=t-7200.;a=lerp(a,wisp1(p,Z,D,y0,h,v,sd),xf);tm=t;}return a;}
float bird(float2 p,float2 c,float sz,float ph,float dir){float2 q=(p-c)/sz;if(dot(q,q)>1.7)return 0.;float fl=sin(ph)*.55+.16;float x=abs(q.x);float y=-fl*x*(1.6-x)*.9+.20*x*x+q.x*dir*.05;float th=.12*(1.-x)+.015;float body=length((q-float2(dir*.05,.03))*float2(1.,2.6));return max(saturate((th-abs(q.y-y))*sz*.9+.4)*step(x,1.),saturate((.24-body)*sz*.8+.4));}
float birds(float2 p){float a=0.;
 // three that never leave the great spire
 if(p.x<1080.&&p.y<900.)for(int i=0;i<3;i++){float k=TU(120.+24.*i)+i*2.3;float2 c=float2(655.+i*30.+(250.+45.*i)*sin(k),470.+i*95.+46.*cos(k)+14.*sin(TU(264.)+i));float gl=smoothstep(.1,.6,sin(TU(355.)+i*2.));a=max(a,bird(p,c,8.5+2.2*cos(k),TU(6417.+573.*i)+i,cos(k)>0.?1.:-1.)*(1.-.35*gl));}
 // now and then a flock crosses the main screen
 float P=7200./28.,u=frac(t/P+.62)*P;float2 o=float2(1040.+u*31.,905.-u*1.7+18.*sin(u*.09));if(u<70.&&abs(p.x-o.x+90.)<190.&&abs(p.y-o.y)<110.)for(int j=0;j<7;j++){float r=(j+1)/2;float2 c=o+float2(-r*36.+7.*sin(TU(573.)+j),(j%2?1.:-1.)*r*15.+5.*sin(TU(802.)+j*2.));a=max(a,bird(p,c,7.5,TU(8021.+458.*j)+j*1.7,1.));}
 return a;}
float3 scene(float2 p){
 tm=t;float xf=smoothstep(7135.,7198.,t);float3 d=ray(p);float gust=.5+.5*sin(TU(241.)+sin(TU(149.))*2.);float4 m=tex(T1,p);float2 mp=p;
 // the meadow: every blade leans by its own height, gusts run across from the left
 if(p.x>385.&&p.x<2575.&&p.y>1225.){float g=.35+.9*vn(float2((p.x-t*149.6)/330.,p.y/260.+t*(6.*64./7200.)))*(.55+.6*gust);float b=max(m.a,tex(T1,p+float2(-3,2)).a);float2 of=float2(g*11.+2.2*sin(TU(2636.)+p.x*.021+9.*vn(p/110.))-5.,g*1.6)*b;mp=p-of;}
 float mw=0.;float3 mc=0;if(mp.x>400.5&&mp.x<2559.5&&mp.y>1230.5){float4 m2=tex(T1,mp);mw=m2.b;mc=T7.SampleLevel(S,(mp-float2(400.,1230.))/float2(2160.,690.),0).rgb*1.35;}
 if(mw>.995)return film(mc,p);
 float D=dist(p);float3 c=0;if(m.r<=.997){c=sky(p,d);if(xf>0.){tm=t-7200.;c=lerp(c,sky(p,d),xf);tm=t;}}float3 air=airCol(d);float bd=birds(p);
 // outlines: near and far side of an edge each get their own clouds, mixed by how much of the pixel each covers
 float Dc=D,DF=D,ef=1.;float2 od=0;if(m.r>.003||D<30000.){float4 q=float4(dist(p+float2(1.,0)),dist(p-float2(1.,0)),dist(p+float2(0,1.)),dist(p-float2(0,1.)));float a=min(min(q.x,q.y),min(min(q.z,q.w),D)),b=max(max(q.x,q.y),max(max(q.z,q.w),D));
  if(b>a*1.3){float4 fr=step(a*1.3,q);ef=1.-(dot(fr,1.)+2.*step(a*1.3,D))/6.;od=float2(fr.x-fr.y,fr.z-fr.w);D=a;DF=b;}}
 if(m.r>.003){float3 r=tex(T0,p).rgb/max(m.r,.02);float Dn=Dc;if(Dc>30000.)Dn=min(min(dist(p+float2(1.5,0)),dist(p-float2(1.5,0))),min(dist(p+float2(0,1.5)),dist(p-float2(0,1.5))));
  float3 w=d*Dn;float2 cq=w.xz-w.y*SUN.xz/SUN.y;float cn=fbm((cq-float2(t*7.,0.))/170.,3);if(xf>0.)cn=lerp(cn,fbm((cq-float2((t-7200.)*7.,0.))/170.,3),xf);float cs=smoothstep(.36,.64,cn);r*=lerp(float3(.62,.76,1.08),float3(1.62,1.40,1.18)*(.66+.34*cs)*(1.+.05*sin(TU(30.))),smoothstep(.05,.75,m.g));
  float hz=hazeK(Dn),mz=saturate((.40+.5*smoothstep(1500.,4000.,Dn))*exp(-max(w.y+95.,0.)/(34.+Dn*.012))*smoothstep(150.,1500.,Dn));float fr_=smoothstep(2600.,3600.,Dn);r=lerp(r,air,saturate(hz+mz*fr_));r=lerp(r,lerp(SKYC*1.5,SUNC*.66+SKYC*.8,.8)*lerp(1.,.92,hz),mz*(1.-fr_));if(D>700.)c=lerp(c,float3(.07,.06,.09),bd);c=lerp(c,r,m.r);}
 // what stands behind a rock edge gets its own clouds, so outlines stay smooth
 float4 v=cloudsAt(p,D);
 float2 w3=wisp(p,1500.,D,985.,70.,6.,3.7,xf);c=lerp(c,lerp(SKYC*1.6,SUNC*.62+SKYC*.7,w3.y),w3.x*.45);
 if(ef<.99){float4 vb=cloudsAt(p+od*2.5,DF);v=lerp(vb,v,ef);}c=c*v.a+v.rgb;
 float2 w1=wisp(p,540.,D,1175.,130.,17.,1.3,xf),w2=wisp(p,330.,D,1300.,150.,24.,5.1,xf);c=lerp(c,lerp(SKYC*1.5,SUNC*.62+SKYC*.8,w1.y),w1.x*.50);c=lerp(c,lerp(SKYC*1.5,SUNC*.62+SKYC*.8,w2.y),w2.x*.42);
 c=lerp(c,float3(.05,.045,.07),bd*.9);c=c*(1.-mw)+mc;
 return film(c,p);}
