// First Light
#define WATER .55
#define SWAY 3.
#define CLOUDS 20.
#define LIGHTS .5
#define GLOW .7
#define GLOWCOLOR float3(1.,.58,.24)
#define PARALLAX 6.
#define FOG .85
#define FOGCOLOR float3(.90,.72,.82)
#define FOGBAND(y) (exp(-pow((y-.585)/.045,2.))+.35*exp(-pow((y-.50)/.05,2.)))
#define BIRDS 620.
#define MOTES .5
#define MOTECOLOR float3(1.,.85,.9)
#define SMOKECOLOR float3(1.,.90,.92)
#define SMOKE PLUME(2538.,1008.,430.,15.)
float3 balloon(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) balloon(c,p,m,z)
#include "fx.hlsl"
// a hot air balloon drifts over the peaks, its flame lit for a moment now and then; it takes four minutes to cross
float3 balloon(float3 c,float2 p,float4 m,float4 z){
 c=lerp(c,float3(1.,.90,.92),.45*plume(p,float2(2538.,1008.),430.,12.,46.,.38,4.));
 float w=frac(t/240.+.22);float2 o=float2(-160.+w*3320.,400.+70.*sin(w*9.)+10.*sin(t*.23));float2 d=p-o;if(abs(d.x)>90.||d.y<-90.||d.y>130.||m.b<.3)return c;
 d=(floor(d/5.)+.5)*5.;float fire=pow(saturate(sin(t*.55)*.5+.5),6.)*(.85+.15*vn(float2(t*5.,3.)));
 float r=78.;float2 e=d;float low=smoothstep(10.,92.,e.y);float R=e.y<14.?sqrt(max(r*r-e.y*e.y,0.)):lerp(77.,15.,pow(saturate((e.y-14.)/72.),1.15));float3 k=c;float a=0;
 if(abs(e.x)<R&&e.y<86.){a=1.;float u=asin(clamp(e.x/max(R,1.),-1.,1.))/3.1416*8.+4.;float s=frac(floor(u)*.5)>.25?1.:0.;k=lerp(float3(.93,.80,.70),float3(.80,.20,.20),s);if(abs(e.y+6.)<9.)k=float3(.96,.68,.24);float li=saturate(.62-.55*e.x/R-.25*e.y/r);k*=lerp(float3(.50,.42,.66),float3(1.12,.94,.90),li);k+=float3(1.,.50,.16)*fire*.45*low;}
 if(abs(e.x)<13.&&e.y>104.&&e.y<124.){a=1.;k=float3(.42,.25,.17)*(e.x<-3.?1.3:.8);if(e.y<110.)k*=.7;}
 if(e.y>=86.&&e.y<=104.){if(abs(abs(e.x)-10.)<2.6){a=1.;k=float3(.25,.16,.18);}else if(abs(e.x)<5.&&e.y>90.){a=fire;k=float3(1.,.74,.32);}}
 return lerp(c,lerp(k,c,.12),a*saturate(m.b*1.5-.2));}
