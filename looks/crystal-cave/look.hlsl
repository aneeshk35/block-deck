// Crystal Cave
#define WATER .75
#define MOTES .8
#define MOTECOLOR float3(.62,.66,1.)
#define GLOW .5
#define GLOWCOLOR float3(.50,.32,1.)
float3 cave(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) cave(c,p,m,z)
#include "fx.hlsl"
static const float4 DRIP[5]={float4(1140,438,1206,11.),float4(1612,520,1129,13.),float4(2648,640,1149,15.),float4(1400,330,1560,17.),float4(2290,470,1440,19.)};
float3 cave(float3 c,float2 p,float4 m,float4 z){
 // light wandering through the crystals
 float w=vn(float2(p.x/420.-t*.16,p.y/520.+t*.10));float w2=vn(float2(p.x/150.+t*.11,p.y/210.-t*.13));c*=1.+z.g*(1.-m.g)*(.62*smoothstep(.35,.85,w*.7+w2*.3)-.26);{float mx=max(c.r,max(c.g,c.b));c/=max(1.,pow(max(mx,.01),.9));}
 // and its echo in the lake
 float y2=2280.-p.y;c*=1.+m.g*(.8*smoothstep(.35,.85,vn(float2(p.x/420.-t*.16,y2/520.+t*.10)))-.25);
 // glints: small four pointed stars that open and close on lit blocks
 {float2 q=p/92.;float2 i=floor(q);float3 h=h33(i+3.);float u=frac(t*(.10+.09*h.z)+h.x*7.);float3 k=h33(i+floor(t*(.10+.09*h.z)+h.x*7.)*5.1);float2 d=(frac(q)-.25-.5*k.xy)*92.;float on=more(p-d).g*(1.-whats(p-d).g)*step(k.z,.42);float a=pow(saturate(sin(u*3.1416)),6.)*on;d=abs(d);c+=a*float3(.95,.92,1.)*(exp(-dot(d,d)/7.)+.75*exp(-d.x*.95-d.y*.10)*smoothstep(26.,0.,d.y)+.75*exp(-d.y*.95-d.x*.10)*smoothstep(26.,0.,d.x));}
 // drops from the roof, rings where they land
 [unroll]for(int i=0;i<5;i++){float4 D=DRIP[i];float per=D.w*.55;float u=frac(t/per+i*.37)*per;float s=(D.z-440.)/760.;float y=D.y+1500.*u*u*.5;float2 d=p-float2(D.x,y);float fall=sqrt(max(D.z-D.y,1.)/750.);
  if(u<fall)c+=float3(.75,.85,1.)*exp(-d.x*d.x/3.)*smoothstep(-34.,0.,d.y)*smoothstep(5.,0.,d.y)*.9;
  else{float a=u-fall;float2 e=(p-float2(D.x,D.z))*float2(1.,3.3);float l=length(e),r=a*78.*s;float fade=exp(-a*.75)*smoothstep(0.,.08,a);float g=sin((l-r)*.22/s)*exp(-pow((l-r)/(34.*s),2.))*fade;c+=m.g*(max(g,0.)*float3(.55,.62,1.)*.55-max(-g,0.)*c*.6);}}
 // once in a while something bright swims by under the surface
 {float k=frac(t/70.+.44)*70.;if(k<44.){float2 o=float2(700.+k*47.,1610.-90.*sin(k*.17)+14.*sin(k*1.1));float g=0;[unroll]for(int j=0;j<6;j++){float2 d=(p-o+float2(j*17.,-9.*sin(k*1.7-j*.8)))*float2(1.,1.9);g+=exp(-dot(d,d)/(300.-j*42.))*(1.-j*.14)+.20*exp(-dot(d,d)/4200.);}c+=m.g*g*float3(.10,.62,.75)*smoothstep(0.,4.,k)*smoothstep(44.,38.,k);}}
 return c;}
