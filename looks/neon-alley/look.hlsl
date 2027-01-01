// Neon Koi Street
#define WATER .5
#define RAINFALL .9
#define WIND .6
#define SMOKE PLUME(1740.,1268.,330.,17.) PLUME(1010.,1150.,420.,24.) PLUME(2085.,1215.,250.,12.)
#define SMOKECOLOR float3(.62,.40,.58)
#define OVER(c,p,m,z) koiLive(c,p,m,z)
float3 koiLive(float3 c,float2 p,float4 m,float4 z);
#include "fx.hlsl"
// block cars, worked out as boxes in the street. x = place across, seen from the camera at (0,0,0), road 4.2 below.
float2 slab(float3 ro,float3 rd,float3 a,float3 b,out float3 n){float3 iv=1./rd,u=(a-ro)*iv,v=(b-ro)*iv,mn=min(u,v),mx=max(u,v);float n0=max(mn.x,max(mn.y,mn.z)),f0=min(mx.x,min(mx.y,mx.z));n=n0==mn.x?float3(-sign(rd.x),0,0):n0==mn.y?float3(0,-sign(rd.y),0):float3(0,0,1);return float2(n0,f0);}
// one look along a ray: rgb and how much covers
float4 carRay(float3 rd,float3 ro,float X,float dirn,float sp,float sd,float fade){
 float4 best=0;float bt=1e5;const float gap=46.;float run=t*sp;
 [loop]for(int k=-1;k<4;k++){float s=dirn>0.?run:-run;float slot=floor(s/gap)-k;float3 h=h33(float2(slot+300.,sd*7.));if(h.x>.74)continue;float d;
  // d = distance ahead of us: cars towards us come nearer, the others go away
  d=dirn>0.?130.-(s-(slot+.25+.5*h.y)*gap):(slot+.25+.5*h.y)*gap-s;if(d<1.||d>132.)continue;
  float3 pz=float3(X+(h.z-.5)*.5,-4.2,-d);float3 col=h.y<.3?float3(.72,.46,.08):h.y<.55?float3(.10,.22,.42):h.y<.78?float3(.46,.07,.09):float3(.45,.46,.52);
  float3 n,n2;float2 a=slab(ro-pz,rd,float3(-1.1,.22,-5.),float3(1.1,1.15,0.),n),b=slab(ro-pz,rd,float3(-.92,1.15,-4.1),float3(.92,1.95,-1.2),n2);bool ha=a.x<a.y&&a.x>0.,hb=b.x<b.y&&b.x>0.&&(!ha||b.x<a.x);if(!ha&&!hb)continue;float q=hb?b.x:a.x;if(q>=bt)continue;bt=q;
  float3 w=ro+rd*q-pz;float3 N=hb?n2:n;float px=.92+.16*h21(floor((w+9.)*6.).xy+floor(w.z*6.)*3.);float3 c;
  if(hb){c=N.y>.5?col*.95:float3(.05,.06,.10)+float3(.20,.10,.16)*smoothstep(1.2,1.9,w.y);if(N.y<.5&&(abs(w.y-1.9)<.09))c=col*.6;}
  else if(N.z>.5){c=col*.42;if(w.y<.45)c=.05;float2 l=float2(abs(w.x)-.76,w.y-.78);if(max(abs(l.x),abs(l.y)*1.25)<.2)c=dirn>0.?float3(1.5,1.42,1.2):float3(1.35,.13,.10);}
  else if(N.y>.5)c=col*float3(1.,.82,.9);
  else{c=col*.34;float2 wh=float2(abs(w.z+2.5)-1.55,w.y-.42);if(max(abs(wh.x),abs(wh.y))<.36)c=.03;}
  c*=px;c=lerp(float3(.44,.25,.38),c,exp(-d*fade));best=float4(c,smoothstep(132.,112.,d));}
 return best;}
// light around the lamps of the cars
float3 carGlow(float2 p,float X,float dirn,float sp,float sd,float yy){float3 c=0;const float gap=46.;
 [loop]for(int k=-1;k<4;k++){float s=dirn>0.?t*sp:-t*sp;float slot=floor(s/gap)-k;float3 h=h33(float2(slot+300.,sd*7.));if(h.x>.74)continue;float d=dirn>0.?130.-(s-(slot+.25+.5*h.y)*gap):(slot+.25+.5*h.y)*gap-s;if(d<2.||d>132.)continue;float f=1159./d;
  float2 o=p-float2(1900.+(X+(h.z-.5)*.5)*f,1130.+yy*f);o.x=abs(o.x)-.76*f;float r=f*.55+2.;c+=(dirn>0.?float3(1.,.9,.7):float3(1.,.10,.07))*exp(-dot(o,o)/(r*r))*.55*smoothstep(132.,112.,d)*smoothstep(2.,5.,d);}
 return c;}
// the koi: light swims along it, and every 48 s it goes dark and lights up again from nose to tail. Windows far off go on and off.
float3 koiLive(float3 c,float2 p,float4 m,float4 z){
 if(p.y>1120.&&abs(p.x-1900.)<(p.y-1060.)*3.+60.){float3 rd=float3((p.x-1900.)/1159.,(1130.-p.y)/1159.,-1.);float3 ro=0;float2 j=ripple(p*float2(1.,2.),15.,.6);
  // mirrored in the wet road first, then the cars themselves
  if(m.a>.05&&rd.y<-.005){float3 hp=rd*(-4.2/rd.y);float3 r2=normalize(float3(rd.x+j.x*.025,-rd.y+j.y*.05,-1.));float4 a=carRay(r2,hp,-6.6,1.,13.,1.,.012),b=carRay(r2,hp,-1.6,-1.,11.,2.,.012);a=b.a>0.?b:a;c=lerp(c,a.rgb,a.a*.5*m.a);}
  float2 pr=p+j*float2(6.,14.);c+=(carGlow(pr,-6.6,1.,13.,1.,4.95)+carGlow(pr,-1.6,-1.,11.,2.,4.95))*m.a*.45;
  float4 a=carRay(rd,ro,-6.6,1.,13.,1.,.012),b=carRay(rd,ro,-1.6,-1.,11.,2.,.012);a=b.a>0.?b:a;c=lerp(c,a.rgb,a.a);c+=carGlow(p,-6.6,1.,13.,1.,3.42)+carGlow(p,-1.6,-1.,11.,2.,3.42);}
 float2 q=p;if(q.y>1600.)q.y=2260.-q.y;float k=smoothstep(1240.,1262.,q.x)*smoothstep(2310.,2290.,q.x)*smoothstep(395.,410.,q.y)*smoothstep(975.,960.,q.y);if(p.y>1600.)k=smoothstep(1240.,1300.,p.x)*smoothstep(2310.,2240.,p.x)*smoothstep(1640.,1700.,p.y);
 if(k>.01){float x=(2290.-p.x)/1010.;float u=frac(t/48.)*48.;float off=u<38.?0.:smoothstep(38.,38.5,u)*(1.-smoothstep(40.5+x*3.6,40.9+x*3.6,u));
  float wave=.92+.22*sin(x*9.-t*1.7)+.10*sin(x*23.-t*2.9);float l=p.y>1600.?.8*smoothstep(.1,.4,max(c.r,max(c.g,c.b))):smoothstep(.2,.7,z.g);c*=lerp(1.,lerp(wave,.13,off),l*k);}
 else if(z.r<.16&&z.g>.3&&c.r>c.b*1.2&&abs(p.x-1910.)>190.&&p.y>520.){float2 g=floor(p/float2(21.,24.));c*=lerp(.4,1.,onoff(h21(g)*91.,31.,.72));}
 return c;}
