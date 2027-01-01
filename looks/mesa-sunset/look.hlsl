// Mesa Sunset
#define WATER 1.
#define SWAY 4.
#define CLOUDS 15.
#define SHADE .65
#define MOTES .6
#define MOTECOLOR float3(1.,.68,.42)
#define LIGHTS .7
#define GLOW .7
#define GLOWCOLOR float3(1.,.55,.2)
#define BIRDS 470.
#define PARALLAX 5.
float3 balloon(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) balloon(c,p,m,z)
#include "fx.hlsl"
// a striped balloon made of little squares drifts across the sky behind the rocks; its burner lights it from inside now and then
float3 balloon(float3 c,float2 p,float4 m,float4 z){
 c/=1.+.26*(1.-m.b)*smoothstep(.55,1.05,lum(c));
 [unroll]for(int i=0;i<2;i++){
  float per=i?310.:230.,k=frac(t/per+(i?.72:.30)),s=i?4.5:8.5;float2 o=float2(lerp(-220.,3220.,k),(i?620.:330.)+(i?16.:34.)*sin(t*.11+i*2.)-60.*sin(k*3.14));
  float2 q=floor((p-o)/s)+.5;if(abs(q.x)>13.||q.y<-15.||q.y>18.)continue;
  float y=q.y,r=y<2.?sqrt(max(0.,156.-y*y)):max(12.4-(y-2.)*.86,0.);float a=step(abs(q.x),r)*step(y,11.);float n=q.x/max(r,.5);
  float st=floor((asin(clamp(n,-1.,1.))/3.1416+.5)*6.);float3 b=fmod(st,2.)<.5?float3(.93,.82,.66):(i?float3(.16,.50,.52):float3(.74,.20,.16));if(y>-3.&&y<0.)b=i?float3(.90,.55,.22):float3(.95,.66,.24);
  float lit=.50+.62*saturate(-n*.75+.35)-.16*saturate(y/11.);float burn=pow(saturate(sin(t*.55+i*2.)*1.4-.5),2.);b*=lit*float3(1.10,.88,.88);b+=float3(1.,.50,.14)*burn*.42*exp(-pow((y-8.)/9.,2.)-n*n);
  float ro=step(abs(abs(q.x)-1.5-(15.-y)*.0),.6)*step(11.,y)*step(y,14.);float bk=step(abs(q.x),2.6)*step(14.,y)*step(y,17.6);if(ro>.5)b=float3(.22,.13,.13);if(bk>.5)b=float3(.36,.22,.15)*(q.x<-.8?1.35:.8);
  float al=max(a,max(ro,bk))*smoothstep(.55,.95,m.b);c=lerp(c,lerp(b,float3(.78,.50,.62),i?.34:.10),al);}
 return c;}
