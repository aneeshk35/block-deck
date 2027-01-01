// Neon City: a real photo of Pudong. The river below is rebuilt live from the skyline; windows switch, the tower's colours climb, LED walls play, clouds drift, searchlights sweep.
// t0 photo + sky matte, t1 clear evening sky, t2 r lit windows, g window number, b broadcast tower, a LED walls, t3 the photo's clouds (wraps), t4 soft skyline for the mirror
#define LOW 2
// The engine's clock restarts every 7200 s. All motion here runs on tt, and the last ten seconds melt into the first moment, so nothing jumps.
static float tt=0.;
#define t tt
float2 rip(float2 p,float s,float v){float2 a=p/s;float2 n=vn2(a+float2(t*v,t*v*.6))-vn2(a*1.03+float2(5.3-t*v*.7,2.1+t*v*.8));return n+.5*(vn2(a*2.1-float2(t*v*1.1,-t*v*.4))-vn2(a*2.17+float2(t*v*.6,t*v*.9)+3.));}
float ono(float seed,float period,float on){float x=t/period+h11(seed)*7.;float i=floor(x),f=frac(x)*period;return lerp(step(h11(seed*3.1+i-1.),on),step(h11(seed*3.1+i),on),smoothstep(0.,.5,f));}
float wdist(float base,float gust){return base*t+gust*(sin(t*.19)*2.1+sin(t*.083+1.)*4.7);}
static const float RL=1419.;
float3 pearl(float3 c,float2 p){ // colour climbing the tower
 float w=.5+.5*sin(p.y*.0062+t*.42),w2=.5+.5*sin(p.y*.0041+t*.23+2.);float3 k=lerp(float3(1.12,.84,.98),float3(.66,.92,1.26),smoothstep(.15,.85,w)*(.35+.65*w2));
 float y0=1360.-frac(t/11.)*1500.;float s=exp(-pow((p.y-y0)/70.,2.))+.5*exp(-max(p.y-y0,0.)/170.)*step(y0,p.y);float l=dot(c,float3(.3,.5,.2));
 float tw=smoothstep(.45,.9,l)*(vn(p/9.+float2(t*.5,-t*.8))-.5)*.5;return c*k*(.93+.10*sin(t*.31))*(1.+tw)+c*s*float3(.42,.36,.50);}
float3 led(float3 c,float2 p){float l=dot(c,float3(.33,.33,.33));
 if(p.x<382.){float w=vn(float2(p.x/90.,p.y/70.+t*.35));return c*lerp(float3(.55,.68,1.05),float3(.95,1.12,1.25),smoothstep(.25,.75,w))*(1.+.35*exp(-pow((frac(t/7.+p.y/900.)-.5)*9.,2.)));} // blue tower: light running down
 if(p.x<520.){float2 q=float2(p.x-430.,p.y-1130.);float a=vn(float2(p.x/70.+t*.22,p.y/46.-t*.55)),b=vn(float2(p.x/38.-t*.4,p.y/90.+t*.3+9.));float3 k=lerp(float3(1.05,.42,.86),float3(.42,.62,1.12),smoothstep(.3,.7,a));k=lerp(k,float3(1.05,.92,.98),smoothstep(.55,.8,b));return c*lerp(float3(1.,1.,1.),k,.85)*(.92+.2*b);} // purple block: a slow picture plays
 if(p.x<760.){float w=.5+.5*sin(t*.7+p.y*.03);return c*lerp(float3(1.,.78,1.04),float3(.72,.94,1.12),w);}
 float a=vn(float2(p.x/30.,p.y/26.+t*.8));return c*lerp(float3(.55,.75,1.05),float3(1.05,.80,.95),smoothstep(.3,.7,a));}
float3 cloud(float2 p){float2 w=(vn2(p/120.+float2(t*.012,-t*.009))-.5)*26.+(vn2(p/44.+t*.02)-.5)*9.;
 float3 a=T3.SampleLevel(SW,(p+w-float2(6.*t,0.))/REF,0).rgb;float2 q=float2(p.x*1.25-3.6*t+1330.,p.y*1.25-60.);float3 b=T3.SampleLevel(SW,(q-w)/REF,0).rgb*step(0.,q.y)*step(q.y,1500.);return a+b*.42*smoothstep(1180.,700.,p.y);}
float beam(float2 p,float2 o,float a,float w){float2 d=p-o;float2 u=float2(sin(a),-cos(a));float l=dot(d,u);if(l<0.)return 0.;float x=abs(d.x*u.y-d.y*u.x)/(w+l*.028);return (.7*exp(-x*x*1.3)+.3*exp(-x*x*9.))*exp(-l/620.)*smoothstep(0.,120.,l);}
float3 sky(float2 p){float3 s=tex(T1,p).rgb;s*=float3(.80,.80,.90)*lerp(.80,1.,smoothstep(0.,1300.,p.y));
 float h=fbm(float2((p.x-9.*t)/520.,p.y/170.+t*.006),4);s+=float3(.13,.085,.17)*smoothstep(.45,.85,h)*smoothstep(250.,1150.,p.y);float2 u=float2((p.x-7.*t)/430.,p.y/250.);float2 wq=float2(fbm(u*.8+float2(t*.014,2.),3),fbm(u*.8+float2(9.,-t*.012),3))-.5;float d=fbm(u+wq*.65,6),d2=fbm(u+wq*.65+float2(.02,.10),4);float cv=smoothstep(.47,.74,d);float3 lit=lerp(float3(.10,.085,.21),float3(.58,.37,.54),saturate(.30+3.4*(d-d2)+.45*smoothstep(500.,1250.,p.y)));s=lerp(s,lit,cv*.62*smoothstep(-200.,500.,p.y));s+=cloud(p)*float3(.95,.88,1.)*.62*(1.-.5*cv);
 float hz=.6+.8*vn(float2(p.x/160.-t*.11,p.y/110.));s+=hz*.55*(beam(p,float2(1392.,900.),.62*sin(t*.121),9.)*float3(.20,.13,.30)+beam(p,float2(690.,520.),-.35+.5*sin(t*.093+2.),7.)*float3(.15,.14,.32)+beam(p,float2(1928.,1096.),.25+.5*sin(t*.079+4.),8.)*float3(.13,.13,.26));return s;}
float4 lowA(float2 p){return p.y>1400.?(float4)0:float4(sky(p),1.);}
float blink(float2 p,float2 o,float ph,float per){float2 d=p-o;float l=dot(d,d);if(l>1600.)return 0.;float k=frac(t/per+ph);k=smoothstep(0.,.10,k)*smoothstep(.34,.14,k);return k*(exp(-l/5.)+.22*exp(-l/150.));}
float2 rings(float2 p,float k,float cell,float sd){float2 u=p/float2(cell*k,cell*k*.36);float2 i=floor(u);float3 h=h33(i+sd*13.);float T=t*(.6+.4*h.x)+h.y*9.;float3 g=h33(i+sd+floor(T)*7.);if(g.z>.45)return 0.;float l=frac(T);float2 d=frac(u)-(.3+.4*g.xy);float r=length(d),R0=l*.30;return float2((smoothstep(.035,0.,abs(r-R0))-.6*smoothstep(.035,0.,abs(r-R0+.05)))*(1.-l)*(1.-l),0);}
float3 sceneA(float2 p){float3 c;
 if(p.y<RL+1.){
  float4 b=tex(T0,p),m=tex(T2,p);c=b.rgb;
  if(m.r>.02){float id=T2.SampleLevel(SP,p/REF,0).g;float on=ono(id*97.+3.,38.+50.*h11(id*31.),.91);float k=1.+.10*(2.*vn(float2(t*.7,id*61.))-1.);c*=lerp(1.,lerp(.46,k,on),m.r);}
  if(m.b>.004)c=lerp(c,pearl(c,p),m.b);
  if(m.a>.004)c=lerp(c,led(c,p),m.a);
  if(p.y>1375.){float l=dot(c,.333);float i=floor(p.x/17.);c*=1.+smoothstep(.35,.7,l)*.5*(vn(float2(t*1.1,i*3.7))-.5);}
  if(b.a>.003)c=lerp(c,tex(LO,p).rgb,b.a);
  float r=blink(p,float2(238.,610.),0.,4.2)+blink(p,float2(377.,627.),.45,4.2)+blink(p,float2(487.,674.),.2,5.1)+blink(p,float2(1884.,886.),.6,4.7)+blink(p,float2(665.,392.),.3,6.);c+=r*float3(1.,.12,.10);
 }else c=0;
 if(p.y>RL-1.){
  float y=p.y-RL,k=lerp(.16,1.7,saturate(y/500.));
  float2 n=rip(p*float2(.30,1.),24.*k,.42)+.6*rip(p*float2(.42,1.)+90.,9.*k,.8);float sw=vn(float2(p.x/(420.*k)+t*.05,p.y/(26.*k)-t*.55))-.5;
  float sy=RL-6.-y*1.75;float2 q=float2(p.x+(n.x*16.+sw*10.)*k,sy-(n.y*95.+sw*46.)*k);float st=26.*k+3.;float3 r=0;
  r+=tex(T4,q).rgb*.4;r+=tex(T4,q+float2(n.y*6.*k,-st)).rgb*.3;r+=tex(T4,q+float2(-n.y*6.*k,st)).rgb*.3;r=pow(max(r,0.),1.35);r=lerp(dot(r,.333).xxx,r,.86);r*=lerp(float3(.50,.50,.42),float3(1.,1.,1.),smoothstep(.16,.42,max(r.r,r.g)));
  float pm=tex(T2,float2(p.x,min(sy,1400.))).b;r=lerp(r,pearl(r,float2(p.x,sy)),saturate(pm)*.9);
  float cr=saturate(.62+.9*n.y+.9*sw);float3 w=lerp(float3(.045,.045,.105),float3(.075,.075,.16),saturate(y/500.));w+=r*float3(1.,.97,.80)*(.35+.90*cr)*lerp(1.05,.72,saturate(y/480.));
  float g=smoothstep(.60,.95,vn(float2(p.x/(12.*k)+t*.6,p.y/(3.6*k)-t*1.7))*.65+cr*.42);w+=g*r*1.1;
  w+=rings(p,k,64.,1.).x*(.05+.35*w)+rings(p+41.,k,104.,2.).x*(.05+.35*w);
  w*=smoothstep(-2.,10.,y)*.35+.65;c=lerp(c,w,smoothstep(-1.,1.,y));}
 c=saturate(c*float3(1.,.97,1.02));float s=dot(c,float3(.3,.6,.1));c=lerp(c,c*c*(3.-2.*c),.30);return saturate(lerp(s.xxx,c,1.04));}
#undef t
float4 low(float2 p){tt=t;float4 c=lowA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,lowA(p),k);}return c;}
float3 scene(float2 p){tt=t;float3 c=sceneA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,sceneA(p),k);}return c;}
