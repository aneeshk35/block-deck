// Aurora Village: moving curtains and their reflection, rippling lake, chimney smoke, breathing lamplight, snow at real depths.
// t0 moon + sky light | t1,t2 two lamp groups | t3 r sky, g water, b glowing surface, a leaves | t4 distance
#include "cam.hlsl"
#define LOW 3
static const float WRAP=7200.,FADE=5.; // the engine clock restarts every two hours: the last seconds blend into the new start, so nothing jumps
static float T;                        // the clock used by everything below
static const float3 SMK[5]={float3(182,43.1,161),float3(65,42.1,141),float3(188,46.1,131),float3(173,36.1,101),float3(85,41.1,91)};
static const float3 LAMP=float3(1.,.56,.20);
float wrapW(){return smoothstep(WRAP-FADE,WRAP,t);}
// kit helpers on the clock T
float flickT(float seed,float amt,float hz){return 1.+amt*(2.*vn(float2(T*hz,seed*13.7+.5))-1.);}
float windT(float base,float gust){return base*T+gust*(sin(T*.19)*2.1+sin(T*.083+1.)*4.7);}
float2 rippleT(float2 p,float s,float v){float2 a=p/s;float2 n=vn2(a+float2(T*v,T*v*.6))-vn2(a*1.03+float2(5.3-T*v*.7,2.1+T*v*.8));return n+.5*(vn2(a*2.1-float2(T*v*1.1,-T*v*.4))-vn2(a*2.17+float2(T*v*.6,T*v*.9)+3.));}
float starsT(float2 p,float cell,float dens,float sd){float2 i=floor(p/cell);float3 h=h33(i+sd*11.);if(h.z>dens)return 0.;float2 d=(frac(p/cell)-.5)*cell-(h.xy-.5)*cell*.8;float b=pow(h33(i+sd*5.).x,5.);return (.25+2.*b)*exp(-dot(d,d)/(.55+.9*b))*(1.+.35*sin(T*(.7+h.x*1.3)+h.y*40.));}
// flakes: every one has its own size, brightness, sway and spin
float flakesT(float2 p,float cell,float size,float v,float wd,float sway,float dens,float sq,float sd){
 p.x-=wd;p.y-=v*T;float cx=floor(p.x/cell);p.y+=h11(cx+sd*7.)*cell*9.;float2 i=float2(cx,floor(p.y/cell));float3 h=h33(i+sd*31.);if(h.z>dens)return 0.;
 float2 f=(frac(p/cell)-.5)*cell;float m=max(cell*.5-size-abs(sway),0.);float2 c=(h.xy-.5)*2.*float2(m,cell*.5-size);c.x+=sway*sin(T*(.6+.7*h.x)+h.y*6.28);float2 d=f-c;float s=size*(.55+.45*h.y),br=.55+.45*frac(h.z*91.7);
 if(sq>.5){float a=T*(.3+.5*h.x)*(h.y>.5?1.:-1.)+h.x*6.;float cs=cos(a),sn=sin(a);d=float2(d.x*cs-d.y*sn,d.x*sn+d.y*cs);return br*saturate(s-max(abs(d.x),abs(d.y))+.5);}
 return br*saturate(1.-smoothstep(s*.35,s,length(d)));}
float plumeT(float2 p,float2 o,float h,float w,float v,float lean,float sd){float y=(o.y-p.y)/h;if(y<0.||y>1.)return 0.;float x=p.x-o.x-lean*y*y*h-(vn(float2(y*2.5-T*v/h*2.,sd))-.5)*w*5.*y;float ww=w*(.6+4.*y);float d=exp(-x*x/(ww*ww));float n=fbm(float2(x/(w*2.2),(p.y+T*v)/(w*2.6))+sd*9.,3);return d*smoothstep(.30,.75,n+.25*(1.-y))*smoothstep(0.,.06,y)*(1.-smoothstep(.45,1.,y));}
// aurora along a view ray: a few soft sheets hanging above the peaks, folds drifting sideways, fine rays shimmering. j = where in each step to sample
float3 aurora(float3 d,float j){
 if(d.y<.015)return 0;float3 a=0;const int N=36;const float SG0=.00333;float2 q0=d.xz/(d.y+.22);float sg=SG0+pow(.62*1.47/N*(abs(q0.y*.95+q0.x*.42)+.8),2.); // sheets no thinner than the steps can resolve, so no stripes

 [loop]for(int i=0;i<N;i++){float k=(i+j)/N;float2 q=d.xz/(d.y+.22)*(1.+k*1.05);
  float2 w=float2(fbm(q*2.1+float2(T*.014,3.),3)-.5,fbm(q*2.1+float2(11.,T*.011),3)-.5)*1.5;
  float u=q.y*.95+q.x*.42+w.x+T*.0042;float rb=abs(frac(u*.70)-.5)*2.;float c=exp(-rb*rb*.5/sg)*1.35*sqrt(SG0/sg)+.20*exp(-rb*rb*18.);
  float ry=vn(float2(q.x*26.+w.y*9.+T*.09,T*.26));c*=.30+1.9*ry*ry;c*=smoothstep(.28,.62,vn(q*1.5+float2(20.+T*.014,7.)));
  float v=exp(-k*2.3)*smoothstep(0.,.10,k);float3 col=lerp(float3(.08,1.,.45),float3(.50,.14,1.),smoothstep(.10,.72,k+.10*w.x));a+=lerp(col,float3(.05,.75,.95),.3*vn(q+40.))*c*v;}
 return a/N*4.1*smoothstep(.015,.16,d.y)*(.90+.20*sin(T*.13)*sin(T*.047+2.));}
// the sample offset repeats every 2x2 small pixels and never changes with time; aur() averages exactly one such block, so no grain is left
float4 low(float2 p){float2 i=fmod(floor(p/LOW),2.);float j=(i.x*2.+i.y+(i.x*i.y>0.?-1.:i.x>0.?1.:0.)+.5)/4.;float3 d=ray(p);T=t;float3 a=aurora(d,j);float k=wrapW();[branch]if(k>0.){T=t-WRAP;a=lerp(a,aurora(d,j),k);}return float4(a,1);}
float3 aur(float2 p){const float o=LOW*.5;return .25*(tex(LO,p+float2(-o,-o))+tex(LO,p+float2(o,-o))+tex(LO,p+float2(-o,o))+tex(LO,p+float2(o,o))).rgb;}
// lamplight without the lone bright specks left by the renderer
float3 lampTex(Texture2D x,float2 p){float3 c=tex(x,p).rgb,m=max(max(tex(x,p+float2(1.5,.5)).rgb,tex(x,p+float2(-1.5,-.5)).rgb),max(tex(x,p+float2(-.5,1.5)).rgb,tex(x,p+float2(.5,-1.5)).rgb));return min(c,m);}
float3 shot(float2 p){
 float4 m=tex(T3,p);float d=tex(T4,p).r;float3 rd=ray(p);float3 w=CP+rd*d;float2 q=p;float2 n=0;
 [branch]if(m.g>.02){n=rippleT(w.xz,1.3,.18)+.7*rippleT(w.xz+9.,.45,.25)*saturate(40./d);
  // calmer against ice and posts, so their edges stay clean
  float e=min(min(tex(T3,p+float2(9,0)).g,tex(T3,p-float2(9,0)).g),min(tex(T3,p+float2(0,9)).g,tex(T3,p-float2(0,9)).g));
  q=p+clamp(n*float2(200.,330.)/max(d,14.),-9.,9.)*m.g*(.30+.70*e);if(tex(T3,q).g<.97)q=p;}
 float3 c=tex(T0,q).rgb,au=aur(p);
 // the sky's colour falls on the snow and slides along the valley with the curtains
 float3 fall=0;[loop]for(int k=0;k<8;k++)fall+=tex(LO,float2(clamp(p.x+(k-3.5)*105.,10.,2990.),240.+90.*(k*3%4))).rgb*.125;
 c+=c*fall*(1.-m.r)*(1.-m.g)*2.2;
 [branch]if(m.r>.004){float3 s=au+starsT(p,34.,.34,1.)*float3(.7,.82,1.)*.55*smoothstep(0.,.12,rd.y);
  // a meteor every couple of minutes
  {float k=floor(T/149.),f=T-k*149.-60.;if(f>0.&&f<1.3){float2 a=float2(250.+2300.*h11(k+13.),60.+430.*h11(k+8.)),v=normalize(float2(h11(k+5.)>.5?1.:-1.,.42));float2 e2=p-a-v*f*620.;float x=-dot(e2,v),y=dot(e2,float2(-v.y,v.x));s+=float3(.8,.9,1.)*2.2*smoothstep(-2.,2.,x)*exp(-max(x,0.)/95.)*exp(-y*y/2.6)*smoothstep(0.,.25,f)*smoothstep(1.3,.8,f);}}
  c+=m.r*s;}
 // reflection of the aurora in open water, broken up by the ripples
 [branch]if(m.g>.02){float3 r=normalize(float3(rd.x+n.x*.16,abs(rd.y)+.02+abs(n.y)*.25,rd.z+n.y*.2));float fr=.04+.96*pow(1.-saturate(-rd.y),5.);float2 rp=proj(CP+r*900.);c+=m.g*fr*aur(clamp(rp,0.,REF))*1.7*smoothstep(-40.,420.,rp.y);}
 // lamplight in two groups that breathe apart from each other
 c+=lampTex(T1,q)*flickT(1.,.13,1.7)*flickT(5.,.05,7.)+lampTex(T2,q)*flickT(2.,.13,1.4)*flickT(6.,.05,6.);
 // soft halo round each dock lantern, each burning like its own candle
 float3 halo=0;
 [branch]if(p.x<1700.&&p.y>950.&&p.y<1700.)[loop]for(int i=0;i<8;i++){float3 L=float3(i%2?104.5:99.5,25.5,177.5+12.*(i/2));float dd=length(L-CP),z=1272./dd;float2 e=p-proj(L);float r=length(e)/z;halo+=LAMP*(.20*exp(-r/.55)+.055*exp(-r/1.7))*flickT(i*3.+20.,.30,2.3)*smoothstep(-3.,3.,d-dd+1.5);}
 // thin frost mist creeping over the far end of the lake
 float mi=smoothstep(70.,170.,d)*(1.-m.r)*exp(-max(w.y-21.,0.)*.16)*smoothstep(.34,.72,fbm(float2(w.x*.055+T*.05,w.y*.16+w.z*.02),3));c=lerp(c,float3(.15,.25,.40)+fall*.5,mi*.38);
 // chimney smoke
 [branch]if(p.x>800.&&p.y>520.&&p.y<1000.)[loop]for(int s=0;s<5;s++){float2 o=proj(SMK[s]);float dd=length(SMK[s]-CP),z=1272./dd;if(abs(p.x-o.x)<z*13.&&p.y<o.y+2.&&p.y>o.y-z*18.&&d>dd-1.){
  float a=plumeT(p,o,z*17.,z*.66,z*1.25,.18+.10*sin(T*.11+s)+.05*sin(T*.31+s*2.),s*3.1+1.),y=(o.y-p.y)/(z*17.);c=lerp(c,float3(.36,.42,.53)+LAMP*.14*exp(-y*10.)*flickT(s+40.,.4,1.9)+fall*.6,saturate(a*1.3)*.78);}}
 c+=halo;
 // snow: every layer passes behind whatever stands nearer than it
 float wd=windT(9.,6.),al=0;
 al=max(al,flakesT(p,22.,1.5,30.,wd*.40,3.,.60,0.,1.)*.50*step(120.,d));
 al=max(al,flakesT(p+99.,36.,2.2,46.,wd*.62,6.,.52,0.,2.)*.70*step(75.,d));
 al=max(al,flakesT(p+31.,66.,3.2,66.,wd*.85,9.,.44,1.,3.)*.85*step(42.,d));
 al=max(al,flakesT(p+57.,120.,4.6,92.,wd*1.2,14.,.38,1.,4.)*.95*step(20.,d));
 al=max(al,flakesT(p+7.,290.,7.2,128.,wd*1.7,24.,.26,1.,5.)*.80);
 al=max(al,flakesT(p+211.,620.,20.,165.,wd*2.2,40.,.22,0.,6.)*.14);
 c=lerp(c,float3(.44,.54,.72)+fall*.5+halo*4.,saturate(al));
 return film(c,p);}
float3 scene(float2 p){T=t;float3 c=shot(p);float k=wrapW();[branch]if(k>0.){T=t-WRAP;c=lerp(c,shot(p),k);}return c;}
