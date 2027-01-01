// Lush cave: streaming falls with foam and mist, a rippling pool with caustics and drip rings, sunbeams with dust, breathing glow berries, swaying vines, fireflies.
// t0 sun+sky light, t1 lamplight, t2 swaying plants (premultiplied), t3 r plant distance, g pool, b berry, a plant coverage, t4 distance, t5 r sway, g plant distance, b berry halo, t6 sunlight map
#include "cam.hlsl"
// The engine clock restarts every 7200 s: all motion here runs on tt and the last eight seconds melt into the first moment, so nothing jumps.
static float tt=0;
#define t tt
#define flakes flakesT
#define motes motesT
#define ripple rippleT
#define windDist windDistT
float windDist(float base,float gust){return base*t+gust*(sin(t*.19)*2.1+sin(t*.083+1.)*4.7);}
float flakes(float2 p,float cell,float size,float v,float wd,float sway,float dens,float sq,float sd){
 p.x-=wd;p.y-=v*t;float cx=floor(p.x/cell);p.y+=h11(cx+sd*7.)*cell*9.;float2 i=float2(cx,floor(p.y/cell));float3 h=h33(i+sd*31.);if(h.z>dens)return 0.;
 float2 f=(frac(p/cell)-.5)*cell;float m=max(cell*.5-size-abs(sway),0.);float2 c=(h.xy-.5)*2.*float2(m,cell*.5-size);c.x+=sway*sin(t*(.6+.7*h.x)+h.y*6.28);float2 d=f-c;float s=size*(.65+.35*h.y);
 if(sq>.5){float a=t*(.3+.5*h.x)*(h.y>.5?1.:-1.)+h.x*6.;float cs=cos(a),sn=sin(a);d=float2(d.x*cs-d.y*sn,d.x*sn+d.y*cs);return saturate(s-max(abs(d.x),abs(d.y))+.5);}
 return saturate(1.-smoothstep(s*.35,s,length(d)));}
float motes(float2 p,float cell,float size,float2 v,float dens,float sd){p-=v*t;float2 i=floor(p/cell);float3 h=h33(i+sd*17.);if(h.z>dens)return 0.;float2 c=(h.xy-.5)*cell*.5+cell*.14*float2(sin(t*(.4+h.x)+h.y*6.),cos(t*(.3+h.y)+h.x*6.));float l=.5+.5*sin(t*(.5+h.y*1.3)+h.x*40.);return l*smoothstep(size,0.,length((frac(p/cell)-.5)*cell-c));}
float2 ripple(float2 p,float s,float v){float2 a=p/s;float2 n=vn2(a+float2(t*v,t*v*.6))-vn2(a*1.03+float2(5.3-t*v*.7,2.1+t*v*.8));return n+.5*(vn2(a*2.1-float2(t*v*1.1,-t*v*.4))-vn2(a*2.17+float2(t*v*.6,t*v*.9)+3.));}
#define LOW 4
#define WL 21.81
float sunMap(float3 w){float2 g=w.xz-SUN.xz/SUN.y*(w.y-22.);return T6.SampleLevel(S,(g-float2(90,85))/96.,0).r*smoothstep(31.,26.,length(g-float2(134,130)));}
// beams: brighter and darker strips that drift slowly, plus a cloud passing now and then
float beam(float3 w){float2 g=w.xz-SUN.xz/SUN.y*(w.y-22.);float a=vn(g*.42+float2(t*.055,-t*.03)),b=vn(g*1.05+float2(-t*.07,t*.05)+9.);return .10+2.6*a*a*a+1.5*b*b*a;}
float sunny(){return .84+.16*sin(t*.11)*sin(t*.047+1.);}
float4 lowA(float2 p){float3 rd=ray(p);float d=tex(T4,p).r;float sh=0,mi=0;
 // sunbeams
 const int N=36;float t0=(148.-CP.z)/rd.z,t1=min((92.-CP.z)/rd.z,d),st=((92.-148.)/rd.z)/N;float T=t0+st*h21(p);
 [loop]for(int i=0;i<N;i++){if(T>t1)break;float3 w=CP+rd*T;if(w.y<92.&&w.y>21.)sh+=sunMap(w)*beam(w)*(.7+.6*vn(w.xy*.16+float2(t*.10,-t*.06)));T+=st;}
 sh*=st*.0085*sunny();
 // spray clouds standing over the feet of the falls
 float3 F[2]={float3(117.,22.,103.),float3(86.5,22.,135.5)};
 [unroll]for(int k=0;k<2;k++){float z=(F[k].z-CP.z)/rd.z;float3 w=CP+rd*z;float2 q=w.xy-F[k].xy;float R0=k==0?9.:5.5;if(abs(q.x)<R0*2.6&&q.y>-3.&&q.y<R0*2.2){float n=fbm(float2(q.x*.30+.05*q.x*sin(t*.2),q.y*.26-t*.42)+k*31.,4);float g=exp(-q.x*q.x/(R0*R0*(.55+.05*max(q.y,0.)))-max(q.y,0.)/(R0*.55));mi+=g*smoothstep(.15,.75,n+.12)*1.7*smoothstep(-2.,2.,d-z)*smoothstep(-3.,0.,q.y);}}
 // thin mist creeping over the water
 float3 w=CP+rd*min(d,95.);float f=fbm(w.xz*float2(.055,.09)+float2(t*.035,t*.012),4);float lo2=exp(-max(w.y-22.,0.)/3.2)*smoothstep(35.,95.,d)*smoothstep(.34,.72,f);
 return float4(sh,mi,lo2,1);}
// one sheet of falling water in the plane z=c.z: x centre c.x, top c.y, bottom b, half width hw. Speed grows as it falls.
float2 sheet(float3 o,float3 rd,float dm,float3 c,float b,float hw,float sd){
 float T=(c.z-o.z)/rd.z;if(T<0.||T>dm+1.)return 0;float3 w=o+rd*T;float h=c.y-w.y;if(h<-.3||w.y<b)return 0;float u=w.x-c.x;hw*=1.+.012*h;if(abs(u)>hw+1.5)return 0;
 float V=sqrt(max(h,0.)+1.)*5.2-t*5.6;u+=.03*sin(h*.23+sd)*sqrt(max(h,0.));float2 k2=sd>1.5?float2(1.7,.42):float2(1.15,.85);
 float n=vn(float2(u*1.25*k2.x+sd*7.,V*.42*k2.y)),m=vn(float2(u*3.1*k2.x+sd*13.,V*.95*k2.y+3.)),k=vn(float2(u*7.5+sd*3.,V*1.9*k2.y));
 float e=smoothstep(hw+.5,hw-1.6,abs(u)+(m-.5)*1.7+(n-.5)*1.2);float s=n*.40+m*.36+k*.32+.30*exp(-(w.y-b)*.55)+.10*exp(-max(h,0.)*.8);
 return float2(e*lerp(.50,1.,smoothstep(.30,.62,s)),min(smoothstep(.30,.74,s)*(.78+.45*k),1.15));}
static float FT;
float4 falls(float3 o,float3 rd,float dm){float4 r=0;
 float2 a=sheet(o,rd,dm,float3(117.,77.,101.4),21.8,5.2,1.);FT=1e4;if(a.x>0.){FT=(101.4-o.z)/rd.z;float3 w=o+rd*FT;float l=.62+.75*smoothstep(44.,78.,w.y);r=float4(lerp(float3(.10,.30,.36),float3(.86,1.,1.05),a.y)*l,1)*a.x;}
 a=sheet(o,rd,dm,float3(86.5,55.05,129.3),39.6,3.1,2.);if(a.x>0.)FT=(129.3-o.z)/rd.z;r=r*(1.-a.x)+float4(lerp(float3(.15,.42,.46),float3(.72,.95,.98),a.y)*.52,1)*a.x;
 a=sheet(o,rd,dm,float3(88.3,40.2,133.4),21.8,3.7,3.);if(a.x>0.)FT=(133.4-o.z)/rd.z;r=r*(1.-a.x)+float4(lerp(float3(.15,.42,.46),float3(.72,.95,.98),a.y)*.52,1)*a.x;return r;}
// the same falls as a soft broken mirror image
float mir(float3 o,float3 r,float3 c,float hw){float T=(c.z-o.z)/r.z;if(T<0.)return 0;float3 h=o+r*T;return smoothstep(hw*1.7,hw*.35,abs(h.x-c.x))*smoothstep(c.y+4.,c.y-10.,h.y)*(.65+.7*vn(float2(h.x*.9,h.y*.10+t*1.3)));}
// light net on the pool floor (folded sine waves, four folds)
float caus(float2 g){float2 q=g*1.05+3.2*vn2(g*.13+3.),i=q;float c=1.;[unroll]for(int k=0;k<4;k++){float T=t*.62*(1.-3.5/(k+1.))+23.;i=q+float2(cos(T-i.x)+sin(T+i.y),sin(T-i.y)+cos(T+i.x));c+=1./length(1.25/(float2(sin(i.x+T),cos(i.y+T))+1e-3));}c=1.17-pow(c*.2,1.4);c*=c;c*=c;return saturate(c*c);}
// drips: every slot lets a drop fall somewhere on the pool, then rings spread
float3 drip(int i,out float age){float P=5.+4.5*h11(i*3.7);float x=t/P+h11(i*1.9);float k=floor(x);age=frac(x)*P;float3 h=h33(float2(k,i*7.));float z=lerp(203.,150.,h.x);return float3(150.+(222.-z)*lerp(-.42,.80,h.y),22.,z);}
float3 sceneA(float2 p){
 float4 m=tex(T3,p);float d=tex(T4,p).r;float3 rd=ray(p);float3 w=CP+rd*d;float2 q=p;float3 lo=tex(LO,p).rgb;float wat=m.g;float2 n=0;float ring=0,fz=d*d/12200.;
 // pool
 if(wat>.02){n=ripple(w.xz,1.6,.20)*saturate(1.5-fz*1.7)+.6*ripple(w.xz+9.,.55,.28)*saturate(1.3-fz*5.);
  float2 a=w.xz-float2(117.,102.),b=w.xz-float2(86.5,135.);float ra=length(a),rb=length(b);n+=a/ra*sin(ra*1.9-t*4.2+3.*vn(w.xz*.3))*.16*exp(-ra*.055)+b/rb*sin(rb*2.3-t*4.6+3.*vn(w.xz*.3))*.14*exp(-rb*.08);
  [loop]for(int i=0;i<7;i++){float ag;float3 c=drip(i,ag);float2 v=w.xz-c.xz;float r=length(v)+.001,x=r-ag*1.5;float e=exp(-x*x*2.2)*exp(-ag*.70)*smoothstep(0.,.1,ag);n+=v/r*cos(x*7.)*e*.42;ring+=e*pow(.5+.5*cos(x*7.),4.)*(1.-.3*v.y/r);}
  q=p+n*float2(260.,520.)/max(d,34.)*wat*.8;if(tex(T3,q).g<.985)q=p;}
 float3 sun=tex(T0,q).rgb,lamp=tex(T1,q).rgb;
 if(d>520.){float2 g=rd.xz/(rd.y+.12);float cl=fbm(g*3.2+float2(t*.022,t*.006),5);sun=lerp(float3(.20,.46,.86),float3(1.05,1.08,1.10),smoothstep(.40,.68,cl))*.62;lamp=0;}
 float lit=sunMap(w)*smoothstep(-1.,1.5,w.y-20.);float bm=beam(w)*sunny();
 float3 c=sun*lerp(1.,.45+.75*bm,lit*.8);
 // lamplight breathes in slow patches
 c+=lamp*float3(.80,.86,1.)*.62*(1.+.34*(vn(float2(p.x/210.+t*.10,p.y/210.-t*.16))-.5)+.20*(vn(float2(p.x/90.,t*.8+p.y/90.))-.5));
 if(wat>.02){
  float sh=smoothstep(120.,14.,d);float cz=lerp(.16,caus(w.xz*.62+n*.5),saturate(1.5-fz*1.7));{float L=dot(c,float3(.3,.6,.1));c=lerp(c,float3(.66,1.02,.94)*(L<.36?L:.36+.20*(L-.36)),wat*max(smoothstep(.20,.60,L),smoothstep(.36,.70,c.b)));}c*=1.+wat*(cz*(.5+2.0*sh)-.16*sh);c+=wat*lit*bm*float3(.45,.75,.72)*cz*1.1;
  // falls mirrored in the moving surface, small glints
  float3 r=normalize(float3(rd.x+n.x*.30,abs(rd.y)+.01+abs(n.y)*.10,rd.z+n.y*.2));float fr=.06+.94*pow(1.-saturate(-rd.y),5.);c+=wat*ring*float3(.23,.40,.38);float mf=mir(w,r,float3(117.,77.,101.4),5.2)+.55*mir(w,r,float3(87.4,55.,131.),3.4);c=lerp(c,float3(.62,.88,.92)*.80,wat*fr*saturate(mf)*.85*smoothstep(24.,60.,d));
  float2 gn=ripple(float2(w.x*1.7,p.y*.36)+33.,1.,.5);float gl=smoothstep(.34,.72,gn.x+gn.y*.6)*(.08+1.1*lit*bm+.5*sunMap(w-float3(0,0,14)));c+=wat*gl*float3(.75,.95,.90)*smoothstep(45.,95.,d);
  // foam pushed away from the feet of the falls
  float2 a=(w.xz-float2(117.,102.5))*float2(.62,1.),b=(w.xz-float2(86.5,134.2))*float2(.7,1.);float ra=length(a),rb=length(b);float fn=vn(float2(w.x*.7-a.x/ra*t*.5,p.y*.15-t*.9))*.6+vn(float2(w.x*1.9,p.y*.36-t*1.5))*.5,fm=vn(float2(w.x*.9+9.,p.y*.17-t*.8))*.6+vn(float2(w.x*2.3,p.y*.38-t*1.4))*.5;
  float fo=smoothstep(.0,.35,fn-.06-ra*.034)+smoothstep(.0,.35,fm-.06-rb*.055);c=lerp(c,float3(.62,.86,.88)*(.6+.8*fn),saturate(fo)*wat*.85);
 }else{ // light from the water playing over the shore
  c*=1.+.55*smoothstep(70.,25.,d);float k=exp(-max(w.y-22.,0.)/3.)*smoothstep(130.,20.,d);c*=1.+k*(caus(w.xz*.8+w.y*.5)*.8-.12);}
 float4 fa=falls(CP,rd,d);c=c*(1.-fa.a)+fa.rgb;
 // mist, spray and sunbeams
 c=lerp(c,float3(.30,.62,.66)*.62,saturate(lo.b*.20));c=lerp(c,float3(.66,.90,.94)*.86,saturate(lo.g*.95));float3 sc=lo.r*float3(1.,.93,.70);c+=sc;
 float dust=(flakes(p,17.,1.35,5.,windDist(3.,2.),3.,.55,0.,21.)+flakes(p+50.,31.,1.9,-4.,windDist(-5.,3.),5.,.5,0.,22.));
 c+=dust*sc*1.6;
 // drops on their way down
 [loop]for(int i=0;i<7;i++){float ag;float3 g=drip(i,ag);float P=5.+4.5*h11(i*3.7);float l=P-ag;float x=t/P+h11(i*1.9);if(l<1.5){float3 h=h33(float2(floor(x)+1.,i*7.));float z=lerp(203.,150.,h.x);float3 s=float3(150.+(222.-z)*lerp(-.42,.80,h.y),22.+14.*l*l,z);float2 e=p-proj(s);float px=1272./(222.4-z);if(abs(e.x)<4.&&abs(e.y)<40.){float L=.10*px+l*px*.22;c+=smoothstep(.055*px+.8,0.,abs(e.x))*smoothstep(L,0.,abs(e.y))*float3(.5,.8,.85)*.8*step(length(s-CP),d);}}}
 // swaying plants on their own plate: everything behind them is really there
 float2 g=tex(T5,p).rg;float gust=.55+.9*vn(float2(p.x/420.-t*.32,p.y/900.+3.));float wv=(sin(t*.95+p.x*.0065+p.y*.0016)*.62+sin(t*1.57+p.x*.017-p.y*.003)*.30)*gust+.35*(gust-.9);
 float2 v=p-float2(wv,.12*wv*wv)*g.r*21.;float4 vm=tex(T3,v);float3 vc=tex(T2,v).rgb;if(vm.a>.5&&vm.r*256.<37.){float4 u=float4(vc,1);[unroll]for(int j=0;j<8;j++){float2 o=float2(j<3?-1:j<5?0:1,j<3?j-1:j<5?(j==3?-1:1):j-6)*1.25;float4 z=tex(T3,v+o);float k=step(.97,z.a)*step(abs(z.b-vm.b),.12)*step(abs(z.r-vm.r)*256.,1.2);u+=float4(tex(T2,v+o).rgb,1)*k;}vc=u.rgb/u.w;} float pu=.5+.5*sin(t*(.75+.5*vn(floor(v/190.)*7.3))*1. + 25.*vn(v/70.));float pulse=.72+.62*pu*pu*(3.-2.*pu);
 float hid=1.-fa.a*step(FT,vm.r*256.);vc*=hid;vm.a*=hid; // plants behind a fall stay behind it
 vc*=(1.+.45*smoothstep(75.,30.,g.g*256.)*(1.-vm.b))*lerp(float3(.90,.94,1.05),pulse*1.05,vm.b);c=c*(1.-vm.a)+vc+sc*vm.a*smoothstep(85.,125.,g.g*256.);
 c+=tex(T5,v).b*float3(1.,.46,.10)*.34*pulse*pulse;
 // fireflies near and far, spores, a few petals
 float3 ff=0;float dd=lerp(d,g.g*256.,vm.a);
 ff+=motes(p+float2(18.*sin(t*.21),0),120.,3.4,float2(5.,-3.),.55,3.)*smoothstep(70.,82.,dd)*.8;
 float2 p2=p+float2(26.*sin(t*.17+1.),14.*sin(t*.29));ff+=(motes(p2,210.,4.2,float2(-8.,-5.),.50,5.)*1.3+motes(p2,210.,24.,float2(-8.,-5.),.50,5.)*.12)*smoothstep(34.,48.,dd);
 float2 p3=p+float2(40.*sin(t*.13+2.),24.*sin(t*.23+1.));ff+=(motes(p3,430.,6.,float2(13.,-7.),.42,8.)*1.6+motes(p3,430.,46.,float2(13.,-7.),.42,8.)*.14)*smoothstep(13.,24.,dd);
 c+=ff*float3(1.,.92,.32);
 float wd=windDist(6.,4.);c+=flakes(p,64.,1.7,7.,wd,8.,.40,0.,11.)*float3(.35,.62,.42)*.40*step(30.,dd)+flakes(p,150.,2.8,-11.,wd*1.6,14.,.34,0.,12.)*float3(.45,.70,.45)*.42;
 float pe=flakes(p,260.,4.6,31.,wd*2.2,34.,.16,1.,14.)*step(22.,dd);c=lerp(c,float3(.80,.30,.46)*.8,pe*.85);
 return film(c*1.22,p);}
#undef t
float4 low(float2 p){tt=t;float4 c=lowA(p);float k=smoothstep(7192.,7199.9,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,lowA(p),k);}return c;}
float3 scene(float2 p){tt=t;float3 c=sceneA(p);float k=smoothstep(7192.,7199.9,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,sceneA(p),k);}return c;}
