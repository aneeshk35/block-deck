// Misty Peaks: a real photo of the Watzmann. The valley fog pours and curls, clouds cross behind the summits, sunlight slides over the forest.
// t0 photo + sky matte, t1 sky plate, t2 fog colour, t3 r valley zone, g near trees, b mountain, a near trees soft
#define LOW 3
// The engine's clock restarts every 7200 s. All motion here runs on tt, and the last ten seconds melt into the first moment, so nothing jumps.
static float tt=0.;
#define t tt
float2 rip(float2 p,float s,float v){float2 a=p/s;float2 n=vn2(a+float2(t*v,t*v*.6))-vn2(a*1.03+float2(5.3-t*v*.7,2.1+t*v*.8));return n+.5*(vn2(a*2.1-float2(t*v*1.1,-t*v*.4))-vn2(a*2.17+float2(t*v*.6,t*v*.9)+3.));}
float ono(float seed,float period,float on){float x=t/period+h11(seed)*7.;float i=floor(x),f=frac(x)*period;return lerp(step(h11(seed*3.1+i-1.),on),step(h11(seed*3.1+i),on),smoothstep(0.,.5,f));}
float wdist(float base,float gust){return base*t+gust*(sin(t*.19)*2.1+sin(t*.083+1.)*4.7);}
float bird(float2 p,float2 o,float s,float ph){float2 d=(p-o)/s;if(abs(d.x)>1.3||abs(d.y)>1.)return 0.;float f=.42*sin(t*7.5+ph)*smoothstep(-.6,.2,sin(t*.9+ph));float y=d.y+f*abs(d.x)-.18*sin(min(abs(d.x),1.)*3.14);return saturate((.13-abs(y))*s*.8+.2)*saturate((1.-abs(d.x))*s*.7)*step(.02,.13-.1*abs(d.x));}
// curling mist: noise pushed around by slower noise, wider than tall
float curl(float2 p,float v,float s,float sd,int o){float2 u=float2((p.x-v*t)/s,p.y*2.1/s+sd*7.3);float2 w=float2(fbm(u*.8+float2(t*.021,sd),3),fbm(u*.8+float2(sd+9.,-t*.017),3))-.5;return fbm(u+w*.8+float2(0.,t*.012),o);}
float line_(float x){return lerp(1392.,1436.,smoothstep(500.,1150.,x))-14.*smoothstep(2100.,2600.,x);}
float4 lowA(float2 p){
 float4 r=0;
 if(p.y<1120.){ // two decks of high cloud over the photo's own
  r.x=curl(p*float2(1.,.86),7.,470.,1.,6);r.y=curl(p*float2(1.,.95),13.,250.,4.,6);r.z=r.x-curl(p*float2(1.,.86)+float2(13.,-22.),7.,470.,1.,4);r.w=r.y-curl(p*float2(1.,.95)+float2(9.,-14.),13.,250.,4.,4);}
 if(p.y>=1120.){float y=p.y-line_(p.x);
  float a=curl(p*float2(1.,.80),15.,280.,2.,6),b=curl(p*float2(1.,.80),24.,150.,6.,6),big=vn(float2((p.x-9.*t)/420.,t*.016+3.));
  // the bank itself: a billowing top that rises and falls as it streams past
  float top=-46.-230.*(big-.40)-320.*(a-.5)-80.*(b-.5);r.x=smoothstep(-20.,40.,y-top);
  // torn wisps climbing the slope above it
  float band=exp(-pow((y+95.+70.*(vn(float2((p.x-6.*t)/600.,7.))-.5))/72.,2.));r.y=band*smoothstep(.47,.74,b)*.95*smoothstep(.25,.6,vn(float2((p.x-11.*t)/330.,t*.02+11.)));
  // light and shade inside the fog: lit from the upper left
  float a2=curl((p+float2(13.,15.))*float2(1.,.80),15.,280.,2.,5);r.z=.5+(a-a2)*3.1+(a-.5)*.45+(b-.5)*.30;
  r.w=curl(p,-10.,260.,9.,4);}
 return r;}
float3 skyc(float2 p){float x=p.x+5.*t;x=abs(frac(x/6000.)*6000.-3000.);return tex(T1,float2(clamp(x,2.,2998.),p.y+7.*sin(p.x*.0021+t*.03))).rgb;}
float3 sceneA(float2 p){
 float4 b=tex(T0,p),m=tex(T3,p),l=tex(LO,p);float3 c=b.rgb;
 if(b.a>.003){float3 s=skyc(p);float n=l.x-.5,n2=l.y-.5;s*=lerp(float3(.60,.68,.83),float3(.93,.86,.82),smoothstep(260.,1000.,p.y+260.*abs(p.x/3000.-.45)));float dk=smoothstep(.36,.68,l.x),d2=smoothstep(.42,.70,l.y);float3 cl=lerp(float3(.50,.56,.68),float3(.99,.93,.87),saturate(.42+3.2*l.z+.25*n2));s=lerp(s,cl,dk*.62);cl=lerp(float3(.55,.60,.71),float3(1.,.94,.87),saturate(.45+3.*l.w));s=lerp(s,cl,d2*.42);
  // now and then a few birds cross
  float k=frac(t/210.+.80)*210.;if(k<130.){float2 o=float2(-60.+k*25.,330.+40.*sin(k*.05));float bb=0;[loop]for(int i=0;i<6;i++){float h=h11(i+3.);bb=max(bb,bird(p,o+float2(-26.*i-9.*h,(i%2?1.:-1.)*11.*i*.6+8.*h+6.*sin(t*.5+i)),7.5+2.*h,i*1.7+h*6.));}s=lerp(s,float3(.16,.18,.22),bb*.85);}
  c=lerp(c/max(1.,1.),s,b.a);}
 // sun and cloud shade sliding over the mountain
 float mt=m.b;if(mt>.003){float2 q=float2(p.x-13.*t,p.y*1.5+p.x*.35);float s=smoothstep(.34,.66,fbm(q/520.+float2(0,t*.004),3));float3 k=lerp(float3(.64,.70,.82),float3(1.26,1.17,1.02),s);c=lerp(c,saturate(c*k+(s*.035)*c),mt);}
 // valley: the photo's trees fade in and out as thicker and thinner air passes, over fog that streams
 if(p.y>1123.){float3 A=tex(T2,float2(p.x,max(p.y,line_(p.x)+36.))).rgb*1.10*float3(1.012,1.,.985);float sh=1.+.30*(l.z-.5);
  float z=m.r;if(z>.003){float2 f=float2(26.,-5.);float n=vn(p/130.);float u=frac(t/15.+n),v=frac(u+.5);float3 F=lerp(tex(T2,p-f*(u-.5)).rgb,tex(T2,p-f*(v-.5)).rgb,abs(2.*u-1.))*sh*1.06*float3(1.012,1.,.985);
   float clear=lerp(1.30,.40,smoothstep(.36,.66,l.w));clear=lerp(clear,1.,m.a*.75);c=lerp(c,F+(b.rgb-tex(T2,p).rgb)*clear,z);}
  float o=max(l.x*.93*(1.-z*.72),l.y*(1.-z));o*=1.-m.g*.97;c=lerp(c,A*(1.+.34*(l.z-.5)),saturate(o));
  float nearm=smoothstep(1500.,1900.,p.y)*smoothstep(.50,.78,l.w)*.42;c=lerp(c,A*.98*sh,nearm*(1.-.6*m.g));}
 c=saturate(c);c=lerp(c,c*c*(3.-2.*c),.30);float g=dot(c,float3(.3,.6,.1));return saturate(lerp(g.xxx,c,1.12)*.97);}
#undef t
float4 low(float2 p){tt=t;float4 c=lowA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,lowA(p),k);}return c;}
float3 scene(float2 p){tt=t;float3 c=sceneA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,sceneA(p),k);}return c;}
