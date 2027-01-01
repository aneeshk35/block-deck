// Autumn Valley: a real photo of the Carpathians near Synevyr. A sea of fog streams down the valley, laps over the hills and thins again; low sun breathes across the trees; leaves fall.
// t0 photo + front trees, t1 fog colour, t2 r fog, g how near the fog is, b sky, a sunlit land
#define LOW 3
// The engine's clock restarts every 7200 s. All motion here runs on tt, and the last ten seconds melt into the first moment, so nothing jumps.
static float tt=0.;
#define t tt
float2 rip(float2 p,float s,float v){float2 a=p/s;float2 n=vn2(a+float2(t*v,t*v*.6))-vn2(a*1.03+float2(5.3-t*v*.7,2.1+t*v*.8));return n+.5*(vn2(a*2.1-float2(t*v*1.1,-t*v*.4))-vn2(a*2.17+float2(t*v*.6,t*v*.9)+3.));}
float ono(float seed,float period,float on){float x=t/period+h11(seed)*7.;float i=floor(x),f=frac(x)*period;return lerp(step(h11(seed*3.1+i-1.),on),step(h11(seed*3.1+i),on),smoothstep(0.,.5,f));}
float wdist(float base,float gust){return base*t+gust*(sin(t*.19)*2.1+sin(t*.083+1.)*4.7);}
float2 gnd(float2 p){float D=900./max(p.y-478.,40.);return float2((p.x-1900.)*D/900.,D*1.15);} // fog sea as a flat plane in perspective
float sea(float2 g,float s,float2 v,float sd,int o){float2 u=(g+v*t)*s+sd;float2 w=float2(fbm(u*.7+float2(t*.022,sd),2),fbm(u*.7+float2(sd+9.,-t*.018),2))-.5;return fbm(u+w*.62+float2(0,t*.02),o);}
float4 lowA(float2 p){float4 r=0;
 if(p.y>585.&&p.y<1460.){float2 g=gnd(p);float fa=smoothstep(600.,760.,p.y);float2 v=float2(.030,.018);
  int o=p.y>860.?5:4;float a=sea(g,1.9,v,3.,o),a2=sea(g+float2(-.05,.035),1.9,v,3.,o),b=sea(g,3.6,v*1.6,8.,4),big=vn((g+v*.7*t)*1.25+float2(5.,t*.012));
  r.x=.5+((a-a2)*1.7+(a-.5)*.9+(b-.5)*.35*fa)*lerp(.25,1.,fa); // light and shade of the billows, sun low on the right
  r.y=a*.62+big*.46+(b-.5)*.22;}
 if(p.y<520.){float2 u=float2((p.x+4.*t)/760.,p.y/150.);float n=fbm(u+float2(fbm(u*1.7,3)*1.2,t*.004),5);r.z=smoothstep(.46,.86,n)*smoothstep(470.,120.,p.y);} // thin high cloud
 r.w=smoothstep(.33,.67,fbm(float2(p.x+15.*t,p.y*1.6-p.x*.3)/680.+float2(0.,t*.006),3)); // sun and shade
 return r;}
float bird(float2 p,float2 o,float s,float ph){float2 d=(p-o)/s;if(abs(d.x)>1.3||abs(d.y)>1.)return 0.;float f=.42*sin(t*7.5+ph)*smoothstep(-.6,.2,sin(t*.9+ph));float y=d.y+f*abs(d.x)-.18*sin(min(abs(d.x),1.)*3.14);return saturate((.13-abs(y))*s*.8+.2)*saturate((1.-abs(d.x))*s*.7)*step(.02,.13-.1*abs(d.x));}
// one drifting leaf per cell, tumbling as it falls
float4 leaves(float2 p,float cell,float size,float v,float dens,float sd){
 p.x+=wdist(26.,9.);p.y-=v*t;float cx=floor(p.x/cell);p.y+=h11(cx+sd*7.)*cell*9.;float2 i=float2(cx,floor(p.y/cell));float3 h=h33(i+sd*31.);if(h.z>dens)return 0.;
 float ph=h.x*40.;float2 c=(h.xy-.5)*cell*.45+float2(sin(t*(1.1+h.y*.6)+ph)*cell*.13,cos(t*(2.2+h.y*1.2)+2.*ph)*cell*.04);float2 d=(frac(p/cell)-.5)*cell-c;
 float a=ph+.9*sin(t*(1.1+h.y*.6)+ph+.8)+t*(.35*h.y-.15);float cs=cos(a),sn=sin(a);d=float2(d.x*cs-d.y*sn,d.x*sn+d.y*cs);float fl=.30+.70*abs(cos(t*(1.7+h.x)+ph));
 float s=size*(.7+.5*h.y);float2 e=float2(d.x/s,d.y/(s*.62*fl));float r=length(e+float2(0,.35*e.x*e.x*sign(e.y)*0.));float k=saturate((1.-r)*s*.7);k*=saturate(1.15-.25*abs(e.x));
 float3 col=lerp(float3(.86,.24,.07),float3(.97,.66,.12),h.y);col=lerp(col,float3(.62,.16,.08),step(.75,frac(h.x*9.)));return float4(col*(.62+.5*fl),k);}
float3 sceneA(float2 p){
 float4 b=tex(T0,p),m=tex(T2,p),l=tex(LO,p);float gust=.35+.65*vn(float2(t*.21+p.x/1000.,4.));
 if(b.a>.02&&m.a>.3){float2 s=(vn2(p/22.+float2(-t*.5,t*.3))-.5)*float2(3.0,1.7)*gust*b.a*smoothstep(.05,.16,b.r-b.g);b.rgb=tex(T0,p+s).rgb;}
 float3 c=b.rgb;
 c=lerp(c,float3(.98,.955,.93),l.z*.55*m.b);
 float k0=frac(t/260.+.80)*260.;if(m.b>.5&&k0<125.){float2 o=float2(3060.-k0*26.,215.+34.*sin(k0*.06));float bb=0;[loop]for(int i=0;i<5;i++){float h=h11(i+5.);bb=max(bb,bird(p,o+float2(27.*i+9.*h,(i%2?1.:-1.)*8.*i+8.*h+6.*sin(t*.5+i)),7.+2.*h,i*1.7+h*6.));}c=lerp(c,float3(.25,.27,.33),bb*.8);}
 // sunlight breathing and sliding over the land
 float br=.5+.5*sin(t*.105)*sin(t*.041+1.);float3 sun=lerp(float3(.70,.72,.84),float3(1.20,1.11,.98),l.w*(.72+.28*br));c=lerp(c,c*sun,m.a*.92);
 // the fog itself: the photo's fog streaming, with live billows
 if(p.y>585.&&p.y<1500.){
  float k=lerp(.30,1.35,saturate((p.y-600.)/760.));float2 f=float2(-38.,12.)*k;float n=vn(p/float2(170.,80.));float u=frac(t/13.+n),v=frac(u+.5);float3 F=lerp(tex(T1,p-f*(u-.5)).rgb,tex(T1,p-f*(v-.5)).rgb,abs(2.*u-1.));
  float s=l.x-.5;F=lerp(F,dot(F,float3(.3,.6,.1))*float3(1.02,1.,.975),.65);float3 lit=F*(1.+.30*s)*lerp(float3(.85,.885,.965),float3(1.03,.985,.92),saturate(.5+1.7*s))*(.945+.03*br)*lerp(float3(1.,1.,1.),lerp(float3(.87,.90,.95),float3(1.,1.,1.),smoothstep(820.,1080.,p.y)),smoothstep(605.,740.,p.y));
  c=lerp(c,lit,m.r);
  // tongues of fog lapping over the hillsides, always behind the front trees
  float o=smoothstep(.62,1.02,m.g*.95+(l.y-.5)*1.45+.12)*smoothstep(.02,.16,m.g);o=max(o,smoothstep(.25,.75,m.g)*.22);c=lerp(c,lit,o*(1.-b.a)*.96);
  // and thinning, so the wooded slopes show darker through it
  }
 float4 q=leaves(p,150.,6.,44.,.10,1.);c=lerp(c,q.rgb,q.a*smoothstep(1000.,1250.,p.y));q=leaves(p+70.,330.,10.,62.,.16,2.);c=lerp(c,q.rgb,q.a*.95*smoothstep(700.,1000.,p.y));
 c=saturate(c*float3(1.,.985,.97));c=lerp(c,c*c*(3.-2.*c),.34)*.965;float g=dot(c,float3(.3,.6,.1));return saturate(lerp(g.xxx,c,1.05));}
#undef t
float4 low(float2 p){tt=t;float4 c=lowA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,lowA(p),k);}return c;}
float3 scene(float2 p){tt=t;float3 c=sceneA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,sceneA(p),k);}return c;}
