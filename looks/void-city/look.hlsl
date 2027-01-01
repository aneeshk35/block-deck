// Void City
#define STARLIGHT .9
#define MOTES 1.7
#define MOTECOLOR float3(1.,.62,.95)
#define GLOW .7
#define GLOWCOLOR float3(1.,.48,.55)
float3 voidcity(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) voidcity(c,p,m,z)
#include "fx.hlsl"
static const float3 CP=float3(129.60000,62.60000,23.60000),CX=float3(-0.94210,0.00000,-0.33532),CY=float3(0.01137,0.99942,-0.03195),CZ=float3(-0.33513,0.03391,0.94156);
float3 voidcity(float3 c,float2 p,float4 m,float4 z){
 // the sky: clouds of colour slowly turning over, darker the deeper you look
 if(m.b>.01){float a=fbm(float2(p.x-t*9.,p.y*1.3+t*3.)/620.,4),b=fbm(float2(p.x+t*6.,p.y*1.2)/340.+9.,4);float3 k=c*(.66+.80*smoothstep(.32,.72,a))+float3(.10,.03,.17)*smoothstep(.50,.80,b)+float3(.0,.06,.12)*smoothstep(.55,.8,a);k*=lerp(1.,.50,smoothstep(1050.,1900.,p.y));k+=float3(.05,.0,.11)*smoothstep(1000.,1900.,p.y);c=lerp(c,k,m.b);}
 {float h=smoothstep(.62,1.,lum(c))*(1.-z.g)*(1.-m.b);c*=lerp(float3(1.,1.,1.),float3(.80,.70,.90),h);}
 // pale dust on its way from one island to the next
 {float2 q=p+float2(0.,26.*sin(p.x/260.+t*.2));float a=motes(q,120.,3.4,float2(-26.,5.),.55,31.)+motes(q,260.,6.5,float2(-44.,9.),.5,32.)*.55;c+=float3(.95,.72,1.)*a*.8;}
 // rooms: each window keeps its own hours
 {float2 w=floor(p/float2(34.,58.));float3 h=h33(w+11.);float on=smoothstep(-.25,-.1,sin(t*(.05+.05*h.x)+h.y*40.)+.55);if(p.x>1300.)c*=lerp(float3(1.,1.,1.),lerp(float3(.42,.20,.50),float3(1.05,1.05,1.05),on),z.g*(1.-m.b)*step(h.z,.6)*step(p.y,1180.));}
 // the gate
 {float3 d=normalize(CX*(p.x-2020.)*0.000805+CY*(960.-p.y)*0.000805+CZ);float s=(75.375-CP.z)/d.z;float2 q=(CP+d*s).xy-float2(159.5,64.5);q.x=-q.x;float r=length(q);if(r<15.){float in_=smoothstep(.25,.7,z.g)*step(r,7.4);
   float tw=atan2(q.y,q.x)+(7.5-r)*.42+t*.42;float2 k=float2(cos(tw),sin(tw))*r;float n=fbm(k*.42+float2(3.,7.),4),n2=fbm(k*.95+float2(t*.10,1.),3);float arm=.5+.5*sin(tw*3.+r*.55+n*5.);float v=arm*.55+n*.75+n2*.25-.42;
   float3 g=lerp(float3(.10,.01,.26),float3(.52,.10,.92),smoothstep(.05,.55,v));g=lerp(g,float3(1.,.50,.96),smoothstep(.48,.80,v));g=lerp(g,float3(.72,.96,1.),smoothstep(.78,1.02,v)*.8);g+=float3(.95,.75,1.)*exp(-r*r*.30)*(.75+.25*sin(t*.9));float ring=frac(t/9.);g+=float3(.8,.6,1.)*.45*exp(-pow((r-ring*8.5)*1.6,2.))*(1.-ring);
   c=lerp(c,g,in_);c+=float3(.50,.14,.80)*(1.-in_)*exp(-max(r-6.,0.)*.42)*(.20+.12*sin(t*.7+n*3.));
   // sparks drawn in, turning as they fall
   float sa=atan2(q.y,q.x)+t*.25+r*.10;float2 cell=float2(floor(sa*5.09),floor((r+t*.9)*.9));float3 h=h33(cell+float2(0.,5.));float2 e=(float2(frac(sa*5.09),frac((r+t*.9)*.9))-.5-(h.xy-.5)*.5)*float2(r*.196,1.1);c+=float3(1.,.70,1.)*step(h.z,.30)*smoothstep(.16,.03,length(e))*smoothstep(15.,10.,r)*smoothstep(4.,8.,r);}}
 // a small sky boat now and then, sailing behind the towers
 {float k=frac(t/90.+.42)*90.;if(k<66.){float2 o=float2(3060.-k*49.,705.-70.*sin(k*.045)+7.*sin(k*.6));float2 q=floor((p-o)/5.);float2 g=(p-o)/5.;if(abs(g.x)<26.&&abs(g.y)<26.){float a=0.;float3 s=0;
   float hull=step(0.,q.y)*step(q.y,4.)*step(-13.+q.y*1.5,q.x)*step(q.x,12.-q.y*1.5);if(hull>.5){a=1.;s=float3(.30,.13,.38)*(q.y<1.?1.5:1.)*(fmod(abs(q.x),4.)<1.&&q.y==2.?0.:1.)+(fmod(abs(q.x),4.)<1.&&q.y==2.?float3(1.,.74,.36):0.);}
   if(q.x==0.&&q.y<0.&&q.y>-19.){a=1.;s=float3(.24,.11,.30);}float bl=floor(1.5*sin((q.y+17.)/13.*3.14));if(q.y<-3.&&q.y>-17.&&q.x>=-9.-bl&&q.x<0.){a=1.;s=float3(.72,.66,.86)*(.75+.05*fmod(abs(q.y),3.))*(1.+.02*q.x);}
   if(q.y<-4.&&q.y>-13.&&q.x>1.&&q.x<9.+(q.y+4.)*.6){a=1.;s=float3(.20,.46,.56);}float2 l=g-float2(-14.,-2.);s+=0.;c=lerp(c,s,a*m.b);c+=float3(1.,.66,.30)*(exp(-dot(l,l)/1.6)+.30*exp(-dot(l,l)/26.))*m.b;}}}
 return c;}
