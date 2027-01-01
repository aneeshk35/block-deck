// Stormy Lake: a real photo of the Almsee. Glinting water that travels, rain rings, drifting swans, mist between the cliff, the far wall and the trees.
// t0 photo + near trees, t1 calm water colour, t2 r water, g ripples and glints, b far wall behind the cliff, a swans
#define LOW 3
// The engine's clock restarts every 7200 s. All motion here runs on tt, and the last ten seconds melt into the first moment, so nothing jumps.
static float tt=0.;
#define t tt
float2 rip(float2 p,float s,float v){float2 a=p/s;float2 n=vn2(a+float2(t*v,t*v*.6))-vn2(a*1.03+float2(5.3-t*v*.7,2.1+t*v*.8));return n+.5*(vn2(a*2.1-float2(t*v*1.1,-t*v*.4))-vn2(a*2.17+float2(t*v*.6,t*v*.9)+3.));}
float ono(float seed,float period,float on){float x=t/period+h11(seed)*7.;float i=floor(x),f=frac(x)*period;return lerp(step(h11(seed*3.1+i-1.),on),step(h11(seed*3.1+i),on),smoothstep(0.,.5,f));}
float wdist(float base,float gust){return base*t+gust*(sin(t*.19)*2.1+sin(t*.083+1.)*4.7);}
float curl(float2 p,float v,float s,float sd,int o){float2 u=float2((p.x-v*t)/s,p.y*1.45/s+sd*7.3);float2 w=float2(fbm(u*.8+float2(t*.020,sd),3),fbm(u*.8+float2(sd+9.,-t*.016),3))-.5;return fbm(u+w*.9+float2(0.,t*.011),o);}
float4 lowA(float2 p){float4 r=0;if(p.y>1260.)return r;
 // x: cloud hanging on the far wall, y: mist creeping round the cliff foot, z: thin shore mist, w: a slanted curtain of rain
 float a=curl(p,12.,430.,1.,5),b=curl(p,19.,290.,3.,5);
 r.x=smoothstep(.40,.70,a+.16*vn(float2((p.x-9.*t)/640.,t*.012))-.06)*(.30+.70*smoothstep(860.,60.,p.y));
 r.y=smoothstep(.36,.66,b+.10)*exp(-pow((p.y-1010.-60.*(vn(float2((p.x-8.*t)/500.,3.))-.5))/150.,2.));
 r.z=smoothstep(.34,.62,curl(p*float2(1.,1.8),-11.,200.,6.,5))*smoothstep(1010.,1120.,p.y)*smoothstep(1235.,1165.,p.y);
 float q=p.x+p.y*.16-34.*t;r.w=smoothstep(.46,.80,fbm(float2(q/520.,t*.018+p.y/2600.),2))*(.62+.76*vn(float2(q/16.,p.y/900.-t*.8)));
 return r;}
float glint(float2 q,float k){ // the photo's own ripples, streaming sideways and towards us, each sparkle living a second or two
 float2 f=float2(-15.,5.)*k;float n=vn(q/float2(420.,150.)/k);float a=frac(t/2.3+n*2.),b=frac(a+.5);
 return lerp(tex(T2,q-f*(a-.5)).g,tex(T2,q-f*(b-.5)).g,abs(2.*a-1.));}
float2 rings(float2 p,float k,float cell,float sd){ // rain landing: small flat rings
 float2 u=p/float2(cell*k,cell*k*.42);float2 i=floor(u);float3 h=h33(i+sd*13.);float T=t*(.55+.35*h.x)+h.y*9.;float3 g=h33(i+sd+floor(T)*7.);if(g.z>.42)return 0.;float l=frac(T);
 float2 d=frac(u)-(.3+.4*g.xy);float r=length(d),R0=l*.30;float w=.035;return float2((smoothstep(w,0.,abs(r-R0))-.6*smoothstep(w,0.,abs(r-R0+.05)))*(1.-l)*(1.-l)*step(l,.98),0);}
float3 sceneA(float2 p){
 float4 m=tex(T2,p);
 // small leaves and twigs shiver in the gusts
 float gust=.45+.55*vn(float2(t*.23-p.x/900.,4.));float2 q=p;float4 b=tex(T0,p);
 if(b.a>.02&&m.r<.5){float2 s=(vn2(p/34.+float2(t*.6,t*.35))-.5)*float2(3.6,1.6)*gust*b.a*smoothstep(1240.,900.,p.y);b.rgb=tex(T0,p+s).rgb;}
 float3 c=b.rgb;float4 l=tex(LO,p);float near=b.a;
 float3 fog=lerp(float3(.66,.76,.83),float3(.52,.62,.68),smoothstep(100.,1100.,p.y));
 if(m.r<.999){
  c=lerp(c,c*float3(.86,.90,.94),(1.-near)*.8);
  float o=l.x*m.b*.74;o=max(o,l.x*(1.-m.b)*.20*smoothstep(700.,0.,p.y));c=lerp(c,fog*(1.05+.10*l.x),o*(1.-near));
  c=lerp(c,fog*.92,l.w*.30*(1.-near*.85));
  c=lerp(c,fog*.88,l.y*.60*(1.-near)*lerp(1.,.72,smoothstep(1880.,1960.,p.x)));}
 if(m.r>.001){
  float k=lerp(.22,1.5,saturate((p.y-1150.)/760.));float2 n=rip(p*float2(.25,1.),30.*k,.5);float2 r=n*float2(5.,9.)*k;
  float3 w=tex(T1,p+r*1.6).rgb;float g=glint(p+r*float2(.22,.14),k);
  float tw=vn(float2(p.x/(15.*k)+t*.45,p.y/(5.*k)-t*1.5)),sw=vn(float2(p.x/(230.*k)-t*.10,p.y/(20.*k)-t*.75));
  g*=.30+1.15*tw*(.45+1.1*sw)*1.55;
  // wind patches roughen the lake as they cross it
  float wp=smoothstep(.40,.70,fbm(float2((p.x-26.*t)/520.,(p.y+3.*t)/(120.*k+30.)),3));w*=.90+.16*wp;g*=.80+.45*wp;
  float3 tint=lerp(w/max(dot(w,.333),.04)*.62,float3(1.02,1.,.93),smoothstep(.05,.42,g));
  w+=tint*g*.78;
  float path=saturate(tex(T2,p).g*2.);float2 cell=float2(30.,11.)*k;float2 i=floor(p/cell);float3 h=h33(i+floor(t*.9+h21(i)*5.)*3.);float lf=frac(t*.9+h21(i)*5.);float2 d=(frac(p/cell)-.5-(h.xy-.5)*.5)*cell;
  float st=step(h.z,.05)*sin(lf*3.1416)*path;w+=float3(1.,.97,.88)*st*(exp(-dot(d,d)/(1.6*k*k+.5))+.35*exp(-abs(d.y)*2.2-abs(d.x)*.32/k));
  float rg=rings(p,k,74.,1.).x+rings(p+37.,k,118.,2.).x;w+=rg*(.10+.22*w)*smoothstep(1160.,1300.,p.y);
  // swans ride the swell; the one alone paddles slowly about
  float sx=p.x>1450.?26.*sin(t*.055)+3.*sin(t*.31):(5.*sin(t*.11+floor(p.x/110.)*2.));float sy=.9*sin(t*1.15+floor(p.x/110.)*1.7);
  if(p.y>1150.&&p.y<1215.){float2 sp=p-float2(sx,sy);float a=tex(T2,sp).a;w=lerp(w,tex(T0,sp).rgb,a);
   float2 rp=float2(sp.x+n.x*7.,2.*(p.x>1450.?1206.:1176.)-sp.y);w=lerp(w,tex(T0,rp).rgb*.7,tex(T2,rp).a*.30*(1.-a)*step(p.x>1450.?1203.:1172.,sp.y));}
  w=lerp(w,fog*.62,.10);c=lerp(c,w,m.r);}
 c=lerp(c,fog*.86,l.z*.50*(1.-near));
 c=saturate(c);c=lerp(c,c*c*(3.-2.*c),.26);float g2=dot(c,float3(.3,.6,.1));return saturate(lerp(g2.xxx,c,1.08));}
#undef t
float4 low(float2 p){tt=t;float4 c=lowA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,lowA(p),k);}return c;}
float3 scene(float2 p){tt=t;float3 c=sceneA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,sceneA(p),k);}return c;}
