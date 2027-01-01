// Coral Garden
#define SWAY 5.
#define CAUSTICS .5
#define BUBBLES .9
#define MOTES .5
#define MOTECOLOR float3(.6,.9,1.)
#define RAYS .6
#define SUN float2(2230.,-90.)
#define SUNCOLOR float3(.45,.80,.95)
#define PARALLAX 6.
#define LIGHTS .35
#define WINDSPEED .6
float3 reef(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) reef(c,p,m,z)
#include "fx.hlsl"
float bx(float2 d,float2 h){float2 q=saturate(h-abs(d)+.5);return q.x*q.y;}
// a shoal of little block fish: o middle, s size, n how many, w how wide the shoal is, dir where they look
float3 shoal(float3 c,float2 p,float2 o,float2 w,float s,int n,float dir,float3 col,float3 col2,float vis,float sd){
 if(vis<.01||any(abs(p-o)>w+s*3.))return c;
 [loop]for(int i=0;i<n;i++){float3 h=h33(float2(i,sd));float2 f=o+(h.xy-.5)*1.8*w*float2(1.,.9)+float2(sin(t*(.3+.3*h.z)+h.x*30.)*s*1.6,sin(t*(.5+.4*h.x)+h.y*30.)*s*.9);
  float k=s*(.7+.5*h.z);float2 d=(p-f)*float2(dir,1.);if(any(abs(d)>k*2.2))continue;float wag=sin(t*(5.+3.*h.x)+h.y*40.);
  float body=max(bx(d,float2(k,k*.42)),bx(d-float2(.05*k,0),float2(k*.62,k*.62)));float tail=bx(d+float2(k*1.3,wag*k*.12),float2(k*.3*(.75+.25*wag),k*.55));
  float3 q=lerp(col,col2,saturate((d.y/k+.1)*3.));q=lerp(q,col2*.55,bx(d-float2(-.15*k,0),float2(k*.13,k*.7)));q*=1.08-.35*saturate(d.y/k+.3);
  c=lerp(c,col*.85,tail*vis);c=lerp(c,q,body*vis);c=lerp(c,float3(.03,.05,.09),bx(d-float2(.68*k,-.12*k),float2(k,k)*.11)*vis);}
 return c;}
float3 reef(float3 c,float2 p,float4 m,float4 z){
 // the surface never lies still
 float up=smoothstep(620.,420.,p.y)*smoothstep(.15,.11,z.r)*(1.-m.r);
 if(up>.01){float2 o=(vn2(p/float2(120.,42.)+float2(t*.22,t*.34))-.5)*float2(46.,17.)+(vn2(p/float2(44.,17.)-float2(t*.3,t*.5))-.5)*float2(16.,7.);float same=smoothstep(.17,.12,more(p+o).r)*(1.-whats(p+o).r);c=lerp(c,pic(p+o).rgb*(.94+.16*vn(p/float2(160.,60.)+t*.4)),up*same);}
 // a whale far off, once in a while
 float far=smoothstep(.115,.095,z.r)*(1.-.8*m.r);
 {float u=frac(t/110.+.01)*110.;float2 o=float2(3500.-u*48.,715.+40.*sin(u*.11));float2 d=p-o;if(far>.01&&abs(d.x)<460.&&abs(d.y)<170.){
  float a=0;float sw=sin(t*.9);[unroll]for(int i=0;i<9;i++){float x=-220.+i*56.;float H=i<1?52.:i<4?76.:i==4?66.:i==5?50.:i==6?34.:i==7?21.:14.;float yy=sw*.018*pow(max(x+40.,0.)/14.,2.)*2.2+(i<1?8.:0.);a=max(a,bx(d-float2(x,yy-(i>4?(i-4)*5.:0.)),float2(28.6,H)));}
  float ty=sw*.018*pow(300./14.,2.)*2.2-24.;a=max(a,bx(d-float2(286.,ty),float2(26.,10.)));a=max(a,bx(d-float2(318.,ty-16.-8.*sw),float2(22.,10.)));a=max(a,bx(d-float2(-60.,88.+10.*sin(t*.9+1.)),float2(22.,34.)));a=max(a,bx(d-float2(60.,-72.),float2(18.,14.)));
  float belly=smoothstep(10.,60.,d.y)*.35;c=lerp(c,float3(.035,.20,.36)+belly*float3(.25,.35,.35),a*.46*far);c=lerp(c,float3(.01,.06,.12),bx(d-float2(-196.,14.),float2(6.,6.))*.7*far);}}
 // shoals, each at its own distance
 {float a=frac(t/74.+.06)*74.;c=shoal(c,p,float2(-500.+a*58.,690.+60.*sin(a*.13)),float2(190.,75.),9.,20,1.,float3(.66,.90,.98),float3(.30,.62,.80),smoothstep(.105,.085,z.r),3.);}
 {float a=frac(t/88.+.10)*88.;c=shoal(c,p,float2(3350.-a*46.,980.+70.*sin(a*.16)),float2(210.,95.),17.,15,-1.,float3(1.,.80,.22),float3(.98,.50,.12),smoothstep(.20,.17,z.r),7.);}
 {float a=frac(t/63.+.87)*63.;c=shoal(c,p,float2(-420.+a*64.,1240.+80.*sin(a*.19)),float2(230.,110.),30.,8,1.,float3(1.,.55,.62),float3(.97,.92,.90),smoothstep(.45,.40,z.r),12.);}
 return c;}
