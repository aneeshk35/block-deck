// BlockDeck live kit: everything a look can use. A look file defines  float3 scene(float2 p)
// p = canvas position in reference pixels (3000 x 1920; portrait screen x 0-1080, landscape screen x 1080-3000, y 441-1521). Return display colour 0-1 (sRGB).
Texture2D T0:register(t0);Texture2D T1:register(t1);Texture2D T2:register(t2);Texture2D T3:register(t3);Texture2D T4:register(t4);Texture2D T5:register(t5);Texture2D T6:register(t6);Texture2D T7:register(t7);
Texture2D NZ:register(t8);   // 512x512 tiling: r,g = smooth noise (8 px cells), b,a = white noise
Texture2D LO:register(t9);   // result of low(p), if the look defines LOW
SamplerState S:register(s0); // linear, clamp
SamplerState SW:register(s1);// linear, wrap
SamplerState SP:register(s2);// point, clamp
// R = desktop size in screen pixels, M = its monitors (left, top, right, bottom), stepPx = screen pixels per drawn pixel (1, or .5 on small screens, more on huge desktops and slow graphics)
cbuffer C:register(b0){float2 R;float t;float rainOn;float4 vid;float4 M[16];float nmon;float stepPx;float2 pad;};
static const float2 REF=float2(3000,1920);
// Canvas to desktop: the canvas covers the whole desktop (all monitors together), centred, and what sticks out is cut off. The app paints wallpaper.jpg the same way, so both line up on any layout.
float2 toRef(float2 px){float k=max(R.x/REF.x,R.y/REF.y);return (px-R*.5)/k+REF*.5;}
float2 toPx(float2 p){return (p-REF*.5)*max(R.x/REF.x,R.y/REF.y)+R*.5;}
// the monitor a screen pixel is on; the whole desktop for the gaps between monitors
float4 screenAt(float2 px){float4 m=float4(0,0,R);[loop]for(int i=0;i<(int)nmon;i++)if(all(px>=M[i].xy)&&all(px<M[i].zw))m=M[i];return m;}
float4 tex(Texture2D x,float2 p){return x.SampleLevel(S,p/REF,0);}
float h11(float p){p=frac(p*.1031);p*=p+33.33;p*=p+p;return frac(p);}
float h21(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
float2 h22(float2 p){float3 q=frac(p.xyx*float3(.1031,.1030,.0973));q+=dot(q,q.yzx+33.33);return frac((q.xx+q.yz)*q.zy);}
float3 h33(float2 p){float3 q=frac(p.xyx*float3(.1031,.11369,.13787));q+=dot(q,q.yzx+19.19);return frac(float3((q.x+q.y)*q.z,(q.x+q.z)*q.y,(q.y+q.z)*q.x));}
// smooth noise 0-1; one unit = one noise cell. Tiles every 64 cells.
float vn(float2 p){return NZ.SampleLevel(SW,p/64.,0).r;}
float2 vn2(float2 p){return NZ.SampleLevel(SW,p/64.,0).rg;}
float fbm(float2 p,int o){float a=.5,s=0.,w=0.;[loop]for(int i=0;i<o;i++){s+=a*vn(p);w+=a;p=mul(p,float2x2(1.6,1.2,-1.2,1.6))+17.3;a*=.5;}return s/w;}
float3 aces(float3 x){return saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));}
// same film look as the block renderer: linear light in, display colour out
float3 film(float3 c,float2 p){float2 q=p/REF-.5;c*=1.-dot(q,q)*.55;c=pow(aces(c*.92),1./2.2);float g=dot(c,float3(.3,.6,.1));c=lerp(g.xxx,c,1.14);return lerp(c,c*c*(3.-2.*c),.22);}
float3 toLin(float3 c){return pow(max(c,0.),2.2);}
float3 toDisp(float3 c){return pow(max(c,0.),1./2.2);}
// steady lamp flicker around 1: seed picks the lamp, amt e.g. .12, hz e.g. 3
float flick(float seed,float amt,float hz){return 1.+amt*(2.*vn(float2(t*hz,seed*13.7+.5))-1.);}
// slow on/off windows: 0-1, each seed changes about every 'period' seconds, eased over half a second
float onoff(float seed,float period,float on){float x=t/period+h11(seed)*7.;float i=floor(x),f=frac(x)*period;return lerp(step(h11(seed*3.1+i-1.),on),step(h11(seed*3.1+i),on),smoothstep(0.,.5,f));}
// gusting wind, px/s style value around 'base'; and its running distance (use for positions so gusts never jump)
float windDist(float base,float gust){return base*t+gust*(sin(t*.19)*2.1+sin(t*.083+1.)*4.7);}
// one layer of falling flakes. cell = spacing px, size = radius px, v = fall speed px/s, wd = sideways distance px, sway px, dens 0-1, sq = 1 for square block flakes
float flakes(float2 p,float cell,float size,float v,float wd,float sway,float dens,float sq,float sd){
 p.x-=wd;p.y-=v*t;float cx=floor(p.x/cell);p.y+=h11(cx+sd*7.)*cell*9.;float2 i=float2(cx,floor(p.y/cell));float3 h=h33(i+sd*31.);if(h.z>dens)return 0.;
 float2 f=(frac(p/cell)-.5)*cell;float m=max(cell*.5-size-abs(sway),0.);float2 c=(h.xy-.5)*2.*float2(m,cell*.5-size);c.x+=sway*sin(t*(.6+.7*h.x)+h.y*6.28);float2 d=f-c;float s=size*(.65+.35*h.y);
 if(sq>.5){float a=t*(.3+.5*h.x)*(h.y>.5?1.:-1.)+h.x*6.;float cs=cos(a),sn=sin(a);d=float2(d.x*cs-d.y*sn,d.x*sn+d.y*cs);return saturate(s-max(abs(d.x),abs(d.y))+.5);}
 return saturate(1.-smoothstep(s*.35,s,length(d)));}
// things that rise or drift (embers, spores, fireflies): soft dots with a life cycle. v = px/s velocity
float motes(float2 p,float cell,float size,float2 v,float dens,float sd){p-=v*t;float2 i=floor(p/cell);float3 h=h33(i+sd*17.);if(h.z>dens)return 0.;float2 c=(h.xy-.5)*cell*.5+cell*.14*float2(sin(t*(.4+h.x)+h.y*6.),cos(t*(.3+h.y)+h.x*6.));float l=.5+.5*sin(t*(.5+h.y*1.3)+h.x*40.);return l*smoothstep(size,0.,length((frac(p/cell)-.5)*cell-c));}
// two-phase flow: samples a texture as if it streams along 'flow' (px over one cycle), never stretching or jumping
float4 flowTex(Texture2D x,float2 p,float2 flow,float cycle){float n=vn(p/90.)*1.;float a=frac(t/cycle+n),b=frac(a+.5);float4 A=tex(x,p-flow*(a-.5)),B=tex(x,p-flow*(b-.5));return lerp(A,B,abs(2.*a-1.));}
// smoke or steam rising from a point: returns 0-1 density. h = height px, w = start width px
float plume(float2 p,float2 o,float h,float w,float v,float lean,float sd){float y=(o.y-p.y)/h;if(y<0.||y>1.)return 0.;float x=p.x-o.x-lean*y*y*h-(vn(float2(y*2.5-t*v/h*2.,sd))-.5)*w*5.*y;float ww=w*(.6+4.*y);float d=exp(-x*x/(ww*ww));float n=fbm(float2(x/(w*2.2),(p.y+t*v)/(w*2.6))+sd*9.,3);return d*smoothstep(.30,.75,n+.25*(1.-y))*smoothstep(0.,.06,y)*(1.-smoothstep(.45,1.,y));}
// small stars with a slow twinkle; p in px
float stars(float2 p,float cell,float dens,float sd){float2 i=floor(p/cell);float3 h=h33(i+sd*11.);if(h.z>dens)return 0.;float2 d=(frac(p/cell)-.5)*cell-(h.xy-.5)*cell*.8;float b=pow(h33(i+sd*5.).x,5.);return (.25+2.*b)*exp(-dot(d,d)/(.55+.9*b))*(1.+.35*sin(t*(.7+h.x*1.3)+h.y*40.));}
// wavy surface slope for water, p in px (or world units); s = size of the waves
float2 ripple(float2 p,float s,float v){float2 a=p/s;float2 n=vn2(a+float2(t*v,t*v*.6))-vn2(a*1.03+float2(5.3-t*v*.7,2.1+t*v*.8));return n+.5*(vn2(a*2.1-float2(t*v*1.1,-t*v*.4))-vn2(a*2.17+float2(t*v*.6,t*v*.9)+3.));}
