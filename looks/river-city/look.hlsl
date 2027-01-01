// River City Dusk
#define SWAY 3.
#define WATER .85
#define CLOUDS 12.
#define STARLIGHT .6
#define GLOW .45
#define GLOWCOLOR float3(1.,.55,.22)
#define LEAVES .3
#define LEAFCOLOR float3(.95,.52,.16)
#define LEAFCOLOR2 float3(.80,.36,.10)
#define WIND .7
#define OVER(c,p,m,z) cityLive(c,p,m,z)
float3 cityLive(float3 c,float2 p,float4 m,float4 z);
#include "fx.hlsl"
// Towers whose windows go on and off one by one: left edge, distance, width, height in blocks, then how wide and high one window is.
static const float4 TW[8]={float4(114,125,12,20),float4(146,126,13,26),float4(76,128,18,34),float4(56,130,17,44),float4(180,130,12,40),float4(96,132,18,48),float4(160,134,17,62),float4(121,138,26,34)};static const float2 TC[8]={float2(3,4),float2(3,4),float2(2,5),float2(3,4),float2(3,4),float2(3,4),float2(5,3),float2(2,5)};
// The train on the bridge. The camera stands at (0,0,0); the rails run away from us 45 blocks to the right, the water is 8.4 below.
float4 train(float3 ro,float3 rd){
 float k=floor((t+67.7)/80.),u=t+67.7-k*80.;float dir=fmod(k,2.)<.5?1.:-1.;const float len=68.;float at=dir>0.?u*6.5-len+10.:215.-u*6.5; // nearest end
 float d0=max(at,4.),d1=min(at+len,131.);if(d1<=d0)return 0.;
 float3 a=float3(45.2,6.9,-d1),b=float3(48.4,10.3,-d0),iv=1./rd,s=(a-ro)*iv,e=(b-ro)*iv,mn=min(s,e),mx=max(s,e);float n0=max(mn.x,max(mn.y,mn.z)),f0=min(mx.x,min(mx.y,mx.z));if(n0>=f0||n0<=0.)return 0.;
 float3 w=ro+rd*n0;float d=-w.z,v=w.y-6.9,l=d-at;float3 c;float fogk=exp(-d*.0045);
 if(n0==mn.x){float q=fmod(l,17.);float car=floor(l/17.);if(q<.5)c=.03;else{float i=fmod(q-.5,2.75);bool door=abs(q-5.9)<.8||abs(q-11.4)<.8;c=float3(.50,.54,.60)*(.55+.45*v/3.4);if(v<.95&&v>.55)c=float3(.75,.20,.12);if(v<.4)c=.05;
   if(v>1.25&&v<2.75&&i>.35&&i<2.4){float h=h21(float2(floor((q-.5)/2.75)+car*9.,3.));c=lerp(float3(1.25,.86,.46),float3(1.25,1.0,.70),h)*(.85+.15*v);if(h>.55&&abs(i-1.3)<.3&&v<2.2)c*=.25;}if(door&&v>.5&&v<2.9)c=float3(1.1,.80,.46);}}
 else if(n0==mn.y)c=float3(.03,.035,.06);
 else{c=float3(.20,.22,.28);float2 o=float2(abs(w.x-46.8)-.95,v-.9);if(max(abs(o.x),abs(o.y))<.3)c=dir>0.?float3(1.4,.16,.1):float3(1.5,1.35,1.1);if(v>1.3&&v<2.7&&abs(w.x-46.8)<1.2)c=float3(.9,.66,.40);}
 return float4(lerp(float3(.25,.24,.42),c,fogk),1.);}
float3 cityLive(float3 c,float2 p,float4 m,float4 z){
 // windows
 if(z.g>.2&&z.r<.13&&m.g<.1){[loop]for(int i=0;i<8;i++){float4 T=TW[i];float2 w=float2((p.x-1560.)/1159.*T.y+128.-T.x-1.,6.2-(p.y-1080.)/1159.*T.y);if(w.x<-1.||w.x>T.z-1.||w.y<3.||w.y>T.w-2.)continue;float2 g=floor(w/TC[i]);float s=h21(g+i*37.);c=lerp(lerp(c,float3(.20,.20,.35),.93),c,onoff(s*400.,26.+30.*s,.82));break;}}
 // red lamps on the tops breathe
 if(z.g>.3&&c.r>c.g*2.6&&c.r>c.b*2.2&&p.y<700.)c*=.45+.75*smoothstep(-.3,.9,sin(t*1.5+floor(p.x/300.)));
 float3 rd=float3((p.x-1560.)/1159.,(1080.-p.y)/1159.,-1.);
 if(p.x>1880.){
  if(rd.y>.02&&rd.y<.32){float4 a=train(0.,rd);c=lerp(c,a.rgb,a.a);}
  else if(m.g>.3&&rd.y<-.03){float2 j=ripple(p*float2(1.,2.6),lerp(16.,60.,z.r),.7);float3 hp=rd*(-8.4/rd.y);float4 a=train(hp,float3(rd.x+j.x*.03,-rd.y+j.y*.07,-1.));c=lerp(c,a.rgb,a.a*.42*m.g*smoothstep(.1,.5,lum(a.rgb)));}}
 return c;}
