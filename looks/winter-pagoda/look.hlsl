// Winter Pagoda
#define SWAY 2.6
#define WATER .8
#define WIND .6
#define STARLIGHT .7
#define LIGHTS .6
#define GLOW .6
#define GLOWCOLOR float3(1.,.56,.22)
#define FOG .34
#define FOGCOLOR float3(.34,.46,.74)
#define FOGBAND(y) smoothstep(.34,.52,y)*smoothstep(.72,.58,y)
#define SMOKE PLUME(938.,846.,330.,60.)
#define SMOKECOLOR float3(.62,.70,.88)
#define BLOCKSNOW .9
float3 floors(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) floors(c,p,m,z)
#include "fx.hlsl"
// bedtime in the pagoda: every two minutes or so its floors go dark one by one from the top, and come back from below
static const float2 FL[5]={float2(925.,1030.),float2(826.,902.),float2(727.,803.),float2(631.,706.),float2(538.,612.)};
float3 floors(float3 c,float2 p,float4 m,float4 z){if(abs(p.x-2205.)>190.||p.y<530.||p.y>1035.)return c;float k=frac(t/140.)*140.;[unroll]for(int i=1;i<5;i++){float off=smoothstep(0.,1.4,k-72.-(4-i)*4.)*(1.-smoothstep(0.,1.4,k-102.-i*4.));float b=smoothstep(FL[i].x-6.,FL[i].x+4.,p.y)*smoothstep(FL[i].y+6.,FL[i].y-4.,p.y);c=lerp(c,c*float3(.12,.13,.20)+float3(.055,.07,.15),off*b*smoothstep(.0,.16,z.g)*smoothstep(190.,150.,abs(p.x-2205.)));}return c;}
