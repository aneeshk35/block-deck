// Ember Coast
#define WATER .75
#define LAVA 16.
#define STARLIGHT .8
#define EMBERS .9
#define GLOW .5
#define GLOWCOLOR float3(1.,.42,.12)
#define PARALLAX 5.
#define FOG .65
#define FOGCOLOR float3(.30,.27,.42)
#define FOGBAND(y) exp(-pow((y-.63)/.06,2.))
#define SMOKECOLOR float3(.62,.47,.46)
#define SMOKE PLUME(2030.,1290.,330.,40.) PLUME(1960.,1300.,250.,26.) PLUME(1350.,1262.,230.,24.)
float3 stormcoast(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) stormcoast(c,p,m,z)
#include "fx.hlsl"
// the lighthouse turns its beam, and now and then lightning runs through the ash
float bolt(float2 p,float2 a,float2 b,float sd){float2 d=b-a;float L=length(d);d/=L;float2 q=p-a;float s=dot(q,d),v=dot(q,float2(-d.y,d.x));if(s<-60.||s>L+60.)return 0.;float e=saturate(s/L);float w=(vn(float2(s/46.,sd))-.5)*90.*sin(e*3.14)+(vn(float2(s/13.,sd+7.))-.5)*26.;v=abs(v-w);return (smoothstep(3.2,.6,v)+.30*exp(-v/16.))*smoothstep(-6.,10.,s)*smoothstep(L+6.,L-30.,s);}
float3 stormcoast(float3 c,float2 p,float4 m,float4 z){
 float2 o=float2(468.,768.);float a=t*.42,sn=sin(a),cs=cos(a);float2 q=p-o;float mk=1.-smoothstep(.14,.20,z.r)*(1.-m.b);float b=0;
 [unroll]for(int i=0;i<2;i++){float k=i?-1.:1.;float x=max(q.x*sign(sn*k),-1.),len=1500.*abs(sn)+1.;float y=q.y+x*.02;float w=9.+x*.055;b+=step(0.,x)*exp(-y*y/(w*w))*exp(-x/(len*.42))*smoothstep(0.,.25,abs(sn))*smoothstep(0.,16.,x);}
 c+=float3(1.,.80,.50)*b*.34*mk;float fl=pow(saturate(cs),24.)+pow(saturate(-cs),24.);float l=length(q*float2(1.,1.2));c+=float3(1.,.78,.45)*fl*(.55*exp(-l/26.)+.22*exp(-l/90.)+.20*exp(-abs(q.y)/3.)*exp(-abs(q.x)/130.));
 float n=floor(t/15.);float3 h=h33(float2(n,5.)),g=h33(float2(n,9.));float u=t-n*15.-h.x*6.;if(u>0.&&u<3.5){float f=smoothstep(0.,.07,u)*exp(-u*2.0)+.55*smoothstep(.55,.66,u)*exp(-max(u-.6,0.)*2.4);
  float2 A=float2(2080.+700.*h.y,130.+190.*h.z),B=A+float2(-240.+480.*g.x,210.+150.*g.y);float ash=(1.-m.b)*smoothstep(760.,640.,p.y)*(1.-smoothstep(.22,.30,z.r));float r=exp(-dot(p-.5*(A+B),p-.5*(A+B))/(420.*420.));
  c+=f*(c*3.2*r*ash*float3(.75,.85,1.35)+m.b*r*float3(.10,.11,.20)+c*.18*(1.-ash)*float3(.8,.9,1.2));
  float2 M=lerp(A,B,.45);float k=bolt(p,A,B,n*3.1)+.6*bolt(p,M,M+float2(170.*(g.z>.5?1.:-1.),150.),n*3.1+4.);c+=k*f*float3(.82,.80,1.)*max(ash,.7*m.b);}
 return c;}
