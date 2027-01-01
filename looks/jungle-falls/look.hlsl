// Spring Temple
#define WATER .9
#define SWAY 4.5
#define FALLS 105.
#define CLOUDS 20.
#define LIGHTS .8
#define GLOW .6
#define GLOWCOLOR float3(1.,.62,.28)
#define MOTES .7
#define MOTECOLOR float3(1.,.86,.5)
#define PARALLAX 6.
#define FOG .55
#define FOGCOLOR float3(.86,.80,.66)
#define FOGBAND(y) exp(-pow((y-.60)/.07,2.))
#define SMOKECOLOR float3(.90,.92,.90)
#define SMOKE PLUME(565.,1235.,260.,62.) PLUME(2710.,1140.,200.,40.) PLUME(1520.,1122.,150.,26.) PLUME(2270.,1180.,170.,44.)
float3 macaws(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) macaws(c,p,m,z)
#include "fx.hlsl"
// three macaws cross the gorge now and then
float3 macaws(float3 c,float2 p,float4 m,float4 z){
 {float2 d=p-float2(1290.,500.);float l=length(d);d/=max(l,1.);float b=vn(d*4.5+float2(20.+t*.05,31.))*.65+vn(d*10.+float2(7.,45.-t*.07))*.35;c+=float3(1.,.78,.45)*.17*smoothstep(.40,.85,b)*exp(-l/1250.)*smoothstep(30.,260.,l)*(.35+.65*(1.-z.r))*(1.-.5*m.b);}
 float n=floor(t/48.),u=t-n*48.-4.;if(u<0.||u>30.||z.r>.36)return c;float3 h=h33(float2(n,11.));float dir=h.x>.5?1.:-1.;float2 o=float2(dir>0.?-150.+u*115.:3150.-u*115.,760.+150.*h.y+60.*sin(u*.35+h.z*6.));
 [loop]for(int i=0;i<3;i++){float2 d=p-o-float2(-dir*(i*105.+18.*sin(t*.5+i)),(i==1?-46.:i==2?34.:0.)+9.*sin(t*.9+i*2.));d.x*=dir;if(abs(d.x)>62.||abs(d.y)>46.)continue;d=(floor(d/2.6)+.5)*2.6;
  float fl=sin(t*6.2+i*2.1)*smoothstep(-.5,.3,sin(t*.7+i*1.7))+.25;float a=0;float3 k=float3(.82,.10,.07);
  if(d.x>-16.&&d.x<14.&&abs(d.y)<5.)a=1.;if(d.x>=12.&&d.x<23.&&d.y>-8.&&d.y<3.){a=1.;if(d.x>19.)k=float3(.12,.10,.10);else if(d.y>-4.&&d.x>15.)k=float3(.93,.88,.80);}
  if(d.x<=-16.&&d.x>-50.&&abs(d.y-(-16.-d.x)*.14)<3.4+d.x*.03){a=1.;k=lerp(float3(.82,.10,.07),float3(.10,.30,.80),step(d.x,-32.));}
  float w=-d.y/(36.*(abs(fl)>.12?fl:.12));if(w>0.&&w<1.&&abs(d.x+w*9.-1.)<11.-5.*w){a=1.;k=w<.34?float3(.82,.10,.07):w<.58?float3(.96,.74,.14):float3(.10,.32,.84);k*=fl>0.?.92:.72;}
  c=lerp(c,k*(.62+.25*smoothstep(8.,-10.,d.y)),a*.94);}
 return c;}
