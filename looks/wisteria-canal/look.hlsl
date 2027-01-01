// Wisteria Canal
#define SWAY 4.5
#define WATER .9
#define CLOUDS 16.
#define WIND .8
#define LIGHTS .4
#define GLOW .6
#define GLOWCOLOR float3(1.,.55,.22)
#define RAYS .3
#define SUN float2(1937.,826.)
#define SUNCOLOR float3(1.,.66,.36)
#define LEAVES .9
#define LEAFCOLOR float3(.80,.62,.98)
#define LEAFCOLOR2 float3(.92,.70,.96)
#define BIRDS 560.
#define FOG .25
#define FOGCOLOR float3(.96,.72,.60)
#define FOGBAND(y) smoothstep(.40,.50,y)*smoothstep(.66,.56,y)
float3 canal(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) canal(c,p,m,z)
#include "fx.hlsl"
// things on the water: a pleasure boat that drifts up and down the canal, and paper lanterns floating by
static const float2 EYE=float2(1850.,1040.);static const float FC=1158.,HH=5.6;
float bx(float2 q,float x0,float x1,float y0,float y1,float s){float2 d=min(q-float2(x0,y0),float2(x1,y1)-q)*s;return saturate(min(d.x,d.y)+.5);}
float4 boatAt(float2 q,float s){float ax=abs(q.x);float4 o=0;float3 wood=float3(.20,.11,.065);
 float a=bx(float2(ax,q.y),-1.,2.5,0.,1.,s);o=lerp(o,float4(wood*(.55+.5*q.y),1),a);a=bx(float2(ax,q.y),-1.,2.75,.8,1.15,s);o=lerp(o,float4(wood*1.9,1),a);
 a=bx(float2(ax,q.y),-1.,1.9,1.15,2.9,s);float2 g=float2(frac(ax*1.55+.5),frac(q.y*1.15));float fr=step(.12,g.x)*step(.12,g.y);o=lerp(o,float4(lerp(wood*1.2,float3(1.15,.82,.42)*(.80+.28*exp(-ax*ax*.6))*(1.1-.12*abs(q.y-2.)),fr),1),a);
 a=bx(float2(ax,q.y),-1.,2.9,2.9,3.3,s);o=lerp(o,float4(.17,.15,.19,1),a);a=bx(float2(ax,q.y),-1.,2.0,3.3,3.7,s);o=lerp(o,float4(.24,.20,.25,1),a);
 a=bx(float2(ax,q.y),2.1,2.75,1.9,2.75,s);o=lerp(o,float4(1.25,.66+.1*q.y,.28,1),a);a=bx(float2(ax,q.y),-1.,.45,0.,1.75,s);o=lerp(o,float4(wood*1.35,1),a);float gr=h21(floor(q*7.)+40.);o.rgb*=.84+.30*gr;o.rgb=lerp(o.rgb,float3(.95,.66,.46),.10);return o;}
float3 canal(float3 c,float2 p,float4 m,float4 z){if(m.g<.02)return c;float w=smoothstep(.1,.7,m.g);float2 rp=ripple(p*float2(1.,2.6),lerp(14.,60.,z.r),.6);
 [loop]for(int i=0;i<9;i++){float3 h=h33(float2(i*3.1+1.,5.));float u=frac(h.x+i*.111+t/130.);float Z=57.-37.*u;float s=FC/Z;float2 o=EYE+float2((-4.5+13.*h.y+.5*sin(t*.23+i*2.))*s,HH*s);float2 q=(p-o)/s;q.y=-q.y+.05*sin(t*1.1+i);if(abs(q.x)>3.||abs(q.y)>3.)continue;float k=smoothstep(0.,.08,u)*smoothstep(1.,.90,u)*w;
  float b=bx(q,-.42,.42,.12,1.,s);float3 pc=lerp(float3(1.,.74,.38),float3(1.,.52,.28),step(.6,h.z))*(.86+.14*vn(float2(t*2.,i*7.)));pc*=(1.05+.35*exp(-dot(q-float2(0,.45),q-float2(0,.45))*9.))*(abs(q.x)<.04||abs(q.y-.95)<.05?.70:1.);c=lerp(c,pc,b*k);c=lerp(c,float3(.16,.09,.06),bx(q,-.55,.55,0.,.14,s)*k);
  float2 r=q+rp*float2(.5,.3);float f=bx(r,-.45,.45,-1.5,-.02,min(s,6.))*(1.+r.y*.5);c+=pc*f*.5*k;c+=float3(1.,.5,.2)*exp(-dot(q,q)*1.0)*.26*k;}
 float a=t*6.2832/170.+2.2;float Z=39.+10.*cos(a);float s=FC/Z;float2 o=EYE+float2((3.+2.*sin(a*2.))*s,HH*s);float2 q=(p-o)/s;q.y=-q.y+.05*sin(t*.9);if(abs(q.x)<6.&&q.y<5.&&q.y>-5.){if(q.y>=0.){float4 b=boatAt(q,s);c=lerp(c,b.rgb,b.a*w);}else{float2 r=float2(q.x+rp.x*.7,-q.y+rp.y*.6);float4 b=boatAt(r,min(s,10.));c=lerp(c,b.rgb*.62,b.a*.72*w*saturate(1.+q.y*.2));}c+=float3(1.,.5,.2)*exp(-dot(q-float2(0,1.8),q-float2(0,1.8))*.14)*.13*w;}
 return c;}
