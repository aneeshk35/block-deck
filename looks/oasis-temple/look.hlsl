// Oasis Temple
#define WATER .9
#define SWAY 4.
#define CLOUDS 15.
#define LIGHTS .9
#define GLOW 1.
#define GLOWCOLOR float3(1.,.50,.16)
#define BIRDS 520.
#define MOTES .5
#define MOTECOLOR float3(1.,.75,.45)
#define PARALLAX 5.
float3 oasis(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) oasis(c,p,m,z)
#include "fx.hlsl"
// small paper lamps float over the pool, each with its light on the water; sand blows low over the banks
float3 oasis(float3 c,float2 p,float4 m,float4 z){
 float sand=smoothstep(.48,.80,fbm(float2(p.x-t*120.-60.*vn(p/400.+t*.1),p.y*9.)/330.,4))*smoothstep(.30,.62,vn(float2(p.x/700.-t*.11,t*.05)));
 c=lerp(c,float3(1.,.74,.46),sand*.42*(1.-m.b)*(1.-.8*m.g)*smoothstep(760.,960.,p.y)*smoothstep(1420.,1130.,p.y)*(1.-.5*z.r));
 [unroll]for(int i=0;i<8;i++){
  float h=h11(i+2.7),y=1235.+pow((i+.5)/8.,1.4)*300.,per=330.+120.*h,k=frac(t/per+h11(i+9.1)),x=lerp(420.,2860.,k)+22.*sin(t*.21+i*2.);y+=5.*sin(t*.5+i*1.7);
  float s=(y-1049.)/7.8*.62;float2 d=p-float2(x,y);if(abs(d.x)>s*6.||d.y<-s*6.||d.y>s*12.)continue;
  float w=whats(float2(p.x,y+3.)).g*whats(float2(x,y+3.)).g;if(w<.01)continue;float f=.86+.14*sin(t*(1.1+h)+i*3.)*vn(float2(t*1.7,i*5.));
  float px=s/5.;float2 q=(floor(d/px)+.5)*px;float body=step(abs(q.x),s*.62)*step(-s*1.5,q.y)*step(q.y,-s*.2),base=step(abs(q.x),s)*step(-s*.2,q.y)*step(q.y,s*.12);
  float3 b=lerp(float3(1.15,.56,.16),float3(1.5,1.15,.62),saturate(1.-length((q+float2(0,s*.6))/s)))*f;if(abs(abs(q.x)-s*.55)<px*.6||q.y<-s*1.3)b*=.74;
  float halo=exp(-dot(d+float2(0,s*.7),d+float2(0,s*.7))/(s*s*3.5));float rip=.55+.45*sin(d.y/max(s*.13,1.)+t*2.2+3.*vn(p/18.+t));float streak=exp(-pow(d.x/(s*(.55+.25*rip)),2.))*exp(-d.y/(s*3.6))*step(0.,d.y)*rip;
  c+=float3(1.,.50,.16)*(halo*.55*(.4+.6*m.g)+streak*.75*m.g)*w*f;c=lerp(c,b,body*w);c=lerp(c,float3(.26,.15,.09),base*w);}
 return c;}
