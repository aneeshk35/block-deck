// Mushroom Hollow
#define SWAY 3.
#define WATER .9
#define STARLIGHT 1.
#define MOTES .9
#define MOTECOLOR float3(.45,1.,.92)
#define FIREFLIES 1.2
#define FOG .55
#define FOGCOLOR float3(.13,.34,.42)
#define FOGBAND(y) (smoothstep(.46,.56,y)*smoothstep(.76,.60,y))
#define GLOW .5
#define GLOWCOLOR float3(1.,.62,.28)
float3 hollow(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) hollow(c,p,m,z)
#include "fx.hlsl"
float3 hollow(float3 c,float2 p,float4 m,float4 z){
 // the caps breathe: slow light from stalk to stalk
 {float w=vn(float2(p.x/520.-t*.12,p.y/420.+t*.05)),w2=vn(float2(p.x/190.+t*.15,p.y/160.));float k=z.g*(1.-m.g)*(1.-m.b);c*=1.+k*(.60*smoothstep(.30,.85,w*.7+w2*.3)-.24);float mx=max(c.r,max(c.g,c.b));c/=max(1.,pow(max(mx,.01),.9));c*=1.+m.g*(.5*smoothstep(.3,.8,w)-.15);}
 // golden spores sifting down from the great cap, more of them every half minute
 {float2 o=(p-float2(2030.,660.))/float2(350.,470.);if(abs(o.x)<1.&&o.y>-.08&&o.y<1.){float puff=.45+1.1*pow(saturate(.5+.5*sin(t*.21)),4.);float2 q=p+float2(16.*sin(p.y/90.+t*.5),0.);float a=motes(q,34.,2.3,float2(4.,26.),.55,21.)+motes(q+40.,58.,3.3,float2(7.,38.),.5,22.)*.9;c+=float3(1.,.74,.34)*a*puff*smoothstep(1.,.65,abs(o.x))*smoothstep(-.08,.06,o.y)*smoothstep(1.,.35,o.y);}}
 // a lantern somebody set on the stream
 {float k=frac(t/84.+.40)*84.;if(k<64.){float u=k/64.;u=u*(.45+.55*u);float2 a=float2(1335.,1215.),b=float2(1120.,1350.),d=float2(690.,1990.);float2 o=lerp(lerp(a,b,u),lerp(b,d,u),u);float s=lerp(9.,44.,u*u*.6+u*.4);o+=float2(sin(t*.7)*s*.12,sin(t*1.3)*s*.05);float2 q=(p-o)/s;float fl=.90+.10*vn(float2(t*2.1,3.));float on=smoothstep(0.,3.,k);
   if(abs(q.x)<7.&&abs(q.y)<7.){float2 r=float2(q.x+.10*sin(q.y*9.-t*2.)*step(0.,q.y),q.y);c+=m.g*float3(1.,.50,.16)*on*fl*(.55*exp(-r.x*r.x*2.6-max(r.y,0.)*.75)*step(0.,r.y)+.22*exp(-dot(q*float2(.55,1.1),q*float2(.55,1.1))*.5));
    float e=12./s;float raft=step(abs(q.x),.95)*step(abs(q.y+.10),.13),body=step(abs(q.x),.60)*step(-1.50,q.y)*step(q.y,-.23),lid=step(abs(q.x),.72)*step(abs(q.y+1.58),.11);float bar=max(step(.50,abs(q.x)),max(step(abs(q.x),.05),step(abs(q.y+.86),.05)));float3 lit=lerp(float3(1.,.80,.42),float3(1.,.55,.18),saturate(length(q-float2(0.,-.75))*.9))*fl;c=lerp(c,lerp(lit,float3(.25,.13,.07),bar),body*on);c=lerp(c,float3(.28,.16,.09),max(raft,lid)*on);c+=float3(1.,.55,.2)*.16*exp(-dot(q-float2(0.,-.8),q-float2(0.,-.8))*.35)*on*fl;}}}
 return c;}
