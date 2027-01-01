// Autumn Castle: block clouds crossing the sky and their shadows crossing the land, waving flags, birds round the keep, leaves on the wind.
// t0 = everything lit, t1 = lamps, t2 = the same view with the sun off (so a cloud shadow removes exactly the sunlight), t3 = masks, t4 = distance
#include "cam.hlsl"
// the engine clock wraps at 7200 s: every speed is rounded so that all motion is back where it began by then (no jump)
#define TW(w) (round((w)*1145.91559)/1145.91559)   // for sin(t*w)
#define TN(v) (round((v)*112.5)/112.5)             // for noise scrolled by t*v
#define WIND float2(1.5644444,.7822222)  // clouds, blocks per second (1024 and 512 cells per wrap)
static const float CB=116.,CT=7.,CC=11.; // cloud base height, thickness, cell size
float lum(float3 c){return dot(c,float3(.3,.6,.1));}
// cloud density on the block grid (g in cells)
float cmap(float2 g){return vn(g*.25+3.13)*.64+vn(g*.625+20.3)*.36;}
static const float TH=.636;
float3 cloudOne(float3 rd,out float a){
 a=0;if(rd.y<.018)return 0;float k0=(CB-CP.y)/rd.y,k1=(CB+CT*2.-CP.y)/rd.y;float2 v=rd.xz/CC,o=(CP.xz-WIND*t)/CC;float2 p=o+v*k0;int2 c=int2(floor(p));int2 st=int2(sign(v));float2 iv=1./max(abs(v),1e-5);
 float2 nx=k0+(v>0?(c+1-p):(p-c))*iv;float k=k0;int f=0;
 [loop]for(int i=0;i<26;i++){float n=cmap(c);if(n>TH){float top=CB+CT*(n>TH+.085?2.:1.);if(CP.y+rd.y*k<top){
   float3 bas=lerp(float3(.98,1.07,1.24),float3(.68,.79,1.00),smoothstep(TH,TH+.2,cmap(o+v*k-.5)));float3 col=f==0?bas:f==1?(st.x>0?float3(2.35,2.10,1.76):float3(.66,.76,.98)):float3(1.85,1.78,1.70);
   if(f>0)col*=.90+.12*saturate((CP.y+rd.y*k-CB)/(CT*2.));a=.93*smoothstep(980.,380.,k)*smoothstep(.03,.12,rd.y);return col;}}
  if(nx.x<nx.y){k=nx.x;nx.x+=iv.x;c.x+=st.x;f=1;}else{k=nx.y;nx.y+=iv.y;c.y+=st.y;f=2;}if(k>k1)break;}
 return 0;}
float cloudShade(float3 w){float2 q=(w.xz+SUN.xz*((CB-w.y)/SUN.y)-WIND*t)/CC;return smoothstep(TH-.05,TH+.07,cmap(q-.5));}
// sharp sampling between pixels, so swaying leaves do not go soft
float3 sharp(Texture2D x,float2 p){float2 q=p-.5,i=floor(q)+.5,f=q-floor(q);float2 w0=f*(-.5+f*(1.-.5*f)),w1=1.+f*f*(-2.5+1.5*f),w2=f*(.5+f*(2.-1.5*f)),w3=f*f*(-.5+.5*f),w=w1+w2,m=i+w2/w;
 float3 s=tex(x,m).rgb*w.x*w.y+tex(x,float2(m.x,i.y-1)).rgb*w.x*w0.y+tex(x,float2(i.x-1,m.y)).rgb*w0.x*w.y+tex(x,float2(i.x+2,m.y)).rgb*w3.x*w.y+tex(x,float2(m.x,i.y+2)).rgb*w.x*w3.y;float k=w.x*w.y+w.x*w0.y+w0.x*w.y+w3.x*w.y+w.x*w3.y;
 float3 a=x.SampleLevel(SP,i/REF,0).rgb,b=x.SampleLevel(SP,(i+float2(1,0))/REF,0).rgb,c=x.SampleLevel(SP,(i+float2(0,1))/REF,0).rgb,d=x.SampleLevel(SP,(i+1)/REF,0).rgb;return clamp(s/k,min(min(a,b),min(c,d)),max(max(a,b),max(c,d)));} // never darker or brighter than its neighbours: no dark rims against the sky}
float gust(float2 xz){return smoothstep(.36,.74,vn(float2(dot(xz,float2(.030,.012))-t*TN(.34),xz.y*.018+4.)));} // broad gusts running over the land
// one flag: pole (world, top), waving cloth in block columns
void flag(inout float3 c,float2 p,float3 rd,float d,float3 o,float L,float H,float sd,float sun){
 float k=(o.z-CP.z)/rd.z;if(k<0.||k>d+.6)return;float3 w=CP+rd*k;float2 u=float2(w.x-o.x,o.y-w.y);if(u.x<0.||u.x>L+.5||u.y<-2.||u.y>H+3.)return;
 float g=.75+.25*sin(t*TW(.31)+sd)*sin(t*TW(.13)+sd*2.);float ux=(floor(u.x*4.)+.5)/4.,e=ux/L,ph=ux*1.45-t*TW(4.2)+sd;float y=u.y-(sin(ph)*.72*e*g+(1.-g)*1.9*e*e+.16*sin(ux*.7-t*TW(1.9))*e);
 float px=1./(k*FV/540.);float a=saturate((L-u.x)*px+.5)*saturate(y*px+.5)*saturate((H-y)*px+.5);if(a<=0.)return;
 float2 q=floor(float2(u.x,y)*4.)+.5;float2 m=abs(q-float2(L*2.,H*2.));float em=step(m.x+m.y,H*1.25)*step(H*.55,m.x+m.y);float bd=step(H*4.-1.5,q.y)+step(q.y,1.5);
 float3 al=lerp(float3(.265,.034,.036),float3(.50,.335,.125),saturate(em+bd));float sh=1.+.5*cos(ph)*(.3+.7*e);c=lerp(c,al*(float3(2.1,1.75,1.3)*sun+float3(.42,.55,.8))*sh*.82,a);}
float seg(float2 p,float2 a,float2 b){float2 q=p-a,e=b-a;return length(q-e*saturate(dot(q,e)/dot(e,e)));}
// bird at pixel offset q, seen a little from the front: s = half wingspan px, w = how side-on (0-1), f = flap phase, gl = gliding
float wing(float2 q,float2 a,float2 b,float r0,float r1){float2 u=q-a,e=b-a;float h=saturate(dot(u,e)/dot(e,e));return length(u-e*h)-lerp(r0,r1,h);}
float bird(float2 q,float s,float dir,float f,float gl){if(dot(q,q)>s*s*1.9)return 0.;float x=abs(q.x),sp=1.-.38*abs(dir);float a=lerp(sin(f),.28,gl),b1=lerp(sin(f-.9),.10,gl);
 float2 e=float2(.42*s*sp,-.30*s*a),tp=float2(1.*s*sp,-.30*s*a-.36*s*b1+.06*s);float2 k=float2(x,q.y);
 float d=min(wing(k,float2(0,0),e,.125*s,.10*s),wing(k,e,tp,.10*s,.012*s));float2 bd=float2(q.x*sign(dir+.001),q.y);d=min(d,wing(bd,float2(-.34*s*abs(dir),.05*s),float2(.30*s*abs(dir),.02*s),.05*s,.10*s));return saturate(.5-d);}
// chimney smoke: chunky puffs that rise, grow, slow down, thin out; each is a small block picture lit from the left
float4 smoke(float2 p,float2 o,float k,float sd){
 float4 r=0;float lean=.40+.14*sin(t*TW(.23)+sd)+.08*sin(t*TW(.61)+sd*2.);[loop]for(int i=0;i<20;i++){float x=t/9.6+i/20.+sd*.37,f=frac(x),id=fmod(floor(x),750.)*20.+i;float3 h=h33(float2(id*1.7+3.,sd*9.1));
  float y=k*20.*(1.-pow(1.-f,1.45));float2 c=o+float2(lean*y*y/(k*20.)*1.5+k*(h.x-.5)*(.5+2.6*f)+k*.35*sin(t*TW(.8)+h.y*6.28)*f,-y-k*.3);float s=k*(.66+1.9*f)*(.72+.56*h.y);float2 q=(p-c)/s;if(any(abs(q)>1.))continue;
  float2 g=floor((q+1.)*4.);float2 e=abs(g-3.5);if(e.x+e.y>5.5||(e.x+e.y>4.5&&h21(g+id)>.45))continue;float2 px=(1.-abs(q))*s;float a=.46*smoothstep(0.,.05,f)*pow(1.-f,1.35)*saturate(min(px.x,px.y)+.5)*(.80+.20*h21(g*1.3+id*2.));
  float3 col=lerp(float3(.50,.54,.64),float3(1.05,.98,.90),saturate(.55-.10*(g.x-3.5)-.10*(g.y-3.5)));r.rgb=lerp(r.rgb,col,a/max(a+r.a*(1.-a),1e-3));r.a=a+r.a*(1.-a);}
 return r;}
void birds(inout float3 c,float2 p,float d){
 float2 o=proj(float3(166,93,104));if(all(abs(p-o)<float2(330,190))){[loop]for(int i=0;i<7;i++){float h=h11(i+3.),h2=h11(i*7.+1.);float a=t*TW(.30+.10*h)+i*.9+h2*.8+.4*sin(t*TW(.11)+i);float r=13.+9.*h2+2.*sin(t*TW(.17)+i*2.);
   float3 w=float3(166.+cos(a)*r,90.+12.*h+1.6*sin(t*TW(.4)+i*1.7),104.+sin(a)*r*.9);if(depthOf(w)>d)continue;float s=1.75/(depthOf(w)*FV/540.);float gl=smoothstep(.52,.62,vn(float2(t*TN(.45),i*5.+.5)));c=lerp(c,float3(.045,.05,.065),.92*bird(p-proj(w),s,-sin(a),t*TW(8.+2.*h)+i*2.,gl));}}
 // now and then a small flock crosses the tall screen and carries on over the wide one
 float T=t/90.,k=frac(T)*90.;float2 b=float2(-120.+k*46.,560.+90.*sin(floor(T)*2.4)-k*2.4+14.*sin(k*.35));if(k<76.&&d>500.&&all(abs(p-b)<float2(240,160))){[loop]for(int j=0;j<6;j++){float s1=(j&1)?1.:-1.,n=ceil(j*.5);float2 q=b-float2(n*46.+5.*sin(t*TW(.7)+j),-s1*n*23.+4.*sin(t*TW(.9)+j*2.));c=lerp(c,float3(.05,.055,.07),.88*bird(p-q,15.,1.,t*TW(8.5)+j*1.3,smoothstep(.5,.62,vn(float2(t*TN(.4),j*3.+9.5)))));}}}
// tumbling block leaves: rgb = colour, a = cover. cell = spacing, s = half size px, v = fall px/s, wd = wind distance px
float4 leaves(float2 p,float cell,float s,float v,float wd,float sw,float dens,float sd){
 p.x-=wd;p.y-=v*t;float cx=floor(p.x/cell);p.y+=h11(cx+sd*7.)*cell*9.;float2 i=float2(cx,floor(p.y/cell));float3 h=h33(i+sd*31.);if(h.z>dens)return 0;float h4=h21(i*1.7+sd);
 float w1=.7+.6*h.x,ph=h.y*6.28;float2 f=(frac(p/cell)-.5)*cell,c=(h.xy-.5)*2.*max(cell*.5-s*1.5-float2(sw,sw*.3),0.);c+=float2(sw*sin(t*w1+ph),sw*.28*cos(2.*(t*w1+ph)));float2 q=f-c;if(dot(q,q)>s*s*2.3)return 0;
 float an=ph+.9*sin(t*w1+ph+.6)+t*(h4-.5)*.9,cs=cos(an),sn=sin(an);q=float2(q.x*cs-q.y*sn,q.x*sn+q.y*cs);float fl=cos(t*(1.3+h4*1.5)+ph*3.);q.y/=max(abs(fl),.16);float2 u=q/s*3.2;float2 g=floor(u+.5);// small block leaf: pointed blade with a stem
 float ax=abs(g.x);float wd2=g.y<-2.5?0.:g.y<-1.5?1.:g.y<.5?2.:g.y<1.5?1.:0.;if(ax>wd2+.1||g.y>3.5||g.y<-3.5)return 0;
 float2 l=(.5-abs(u-g))*s*.3125;float a=1.;if(ax>wd2-.5||abs(g.y)>2.5)a=saturate(min(l.x,l.y*max(abs(fl),.16))*2.+.55);float2 ag=float2(ax,ax);
 float3 al=h4<.40?float3(.80,.36,.045):h4<.72?float3(.66,.19,.03):h4<.88?float3(.42,.055,.03):float3(.74,.50,.10);al*=(ag.y<.5?.72:1.)*(.86+.28*h21(g+i));return float4(al*(fl>0.?1.30:.72)*(1.+.5*pow(abs(fl),12.)),a);}
float3 scene(float2 p){
 float d=tex(T4,p).r;float3 rd=ray(p);float4 m=tex(T3,p);float2 q=p;float3 w=CP+rd*d;float leafy=m.a;
 // leaves lean with the gusts; a pixel beside a tree looks for the leaf that may have moved onto it
 float2 sg=(float2(vn(p/15.+float2(-t*TN(.62),t*TN(.21))),vn(p/13.+float2(7.-t*TN(.47),t*TN(.53))))-.5)*.75+(float2(vn(p/260.+float2(-t*TN(.30),3.)),vn(p/240.+float2(9.,t*TN(.21))))-.5)*.9;float dl=d;
 if(m.a<.4){float2 e=p-normalize(sg+1e-4)*2.5;if(tex(T3,e).a>.6){dl=tex(T4,e).r;leafy=1.;}}
 bool wat=m.g>.02;float2 n=0;float3 c,s0;float gs=gust((CP+rd*dl).xz);
 if(leafy>.3&&!wat){float A=min(110./dl,3.4)*(.55+1.*gs);q=p+sg*A*2.;float4 m2=tex(T3,q);if(m2.g>.02){q=p;m2=m;}m=m2;d=tex(T4,q).r;w=CP+rd*d;c=sharp(T0,q);s0=sharp(T2,q);}
 else{if(wat){n=ripple(w.xz,1.5,.1777778)+.7*ripple(w.xz+9.,.5,.2666667)*smoothstep(110.,30.,d);n*=.22+.78*smoothstep(150.,35.,d);q=p+n*float2(230.,420.)/max(d,8.)*m.g;if(tex(T3,q).g<.5)q=p;}c=tex(T0,q).rgb;s0=tex(T2,q).rgb;}
 // cloud shadows take away the sunlight only
 float sh=d<590.?cloudShade(w):0.;s0=min(s0,c);float3 sun=c-s0;float sky=m.r;c=s0*(1.+.14*sh)+sun*(1.-.62*sh);
 if(sky<.5)c+=s0*.30*exp(-lum(c)*5.)*(1.-m.g); // open up the deepest shade a little
 // wind over leaves and grass: broad bright bands, plus a finer twinkle on foliage
 float gr=saturate((min(c.g,c.r*1.6)-c.b*1.5)/max(c.g,.02)*2.)*step(d,240.)*(1.-saturate(m.g*9.))*(1.-m.b);float tw=vn(w.xz*2.3+float2(w.y*2.1-t*TN(1.7),t*TN(1.1)+w.y))-.5;
 if(sky<.5)c*=1.+(m.a*(.20*(gs-.35)+tw*.75*(.35+gs))+(1.-m.a)*gr*.17*(gs-.35))*smoothstep(260.,60.,d);
 // sky
 if(sky>.004){float ca,a1;float3 cc=cloudOne(ray(p+float2(-.375,-.375)),ca),k1=cloudOne(ray(p+float2(.375,.375)),a1);bool edge=abs(ca-a1)>.02||dot(abs(cc-k1),1)>.03;cc=(cc*ca+k1*a1)*.5;ca=(ca+a1)*.5;
  if(edge){float a2,a3;float3 k2=cloudOne(ray(p+float2(.375,-.375)),a2),k3=cloudOne(ray(p+float2(-.375,.375)),a3);cc=cc*.5+(k2*a2+k3*a3)*.25;ca=ca*.5+(a2+a3)*.25;}
  c=lerp(c,c*(1.-ca)+cc*.62,saturate(sky*1.02));}
 // water: sky with its clouds, and small square glints
 if(wat){float3 r=normalize(float3(rd.x+n.x*.14,abs(rd.y)+.02+abs(n.y)*.08,rd.z+n.y*.2));float fr=(.03+.97*pow(1.-saturate(-rd.y),5.))*m.g;float2 g=(w.xz+r.xz*((CB-w.y)/max(r.y,.03))-WIND*t)/CC;float ck=smoothstep(TH-.05,TH+.05,cmap(g-.5))*smoothstep(.03,.12,r.y);c+=fr*ck*float3(.42,.44,.46);
  float2 gc=floor(w.xz*3.);float h=h21(gc);float gl=pow(saturate(sin(t*TW(.5+h*.9)+h*61.)),24.)*step(.955,h21(gc+7.7))*smoothstep(110.,20.,d)*(1.-sh);c+=gl*float3(.75,.68,.52)*m.g*saturate(lum(sun)*4.);}
 // lamps and windows
 float3 wi=w+rd*.05;float id=h21(floor(float2((wi.x+wi.z*3.-157.)/4.,(wi.y-(wi.z<116.&&wi.z>112.?55.:43.))/(wi.z<116.&&wi.z>112.?6.:7.))));float fl=flick(id*31.,.30,TN(1.3))*flick(id*57.+3.,.14,5.0044444);
 float3 lamp=tex(T1,q).rgb;if(m.b<.02&&!wat)lamp=(lamp+tex(T1,q+float2(1.5,.5)).rgb+tex(T1,q+float2(-.5,1.5)).rgb+tex(T1,q+float2(-1.5,-.5)).rgb+tex(T1,q+float2(.5,-1.5)).rgb)*.2; // lamplight alone is smoothed: no speckle on the walls
 c+=lamp*(m.b>.02?fl*lerp(.30,1.,onoff(id*97.,75.,.86)):flick(2.,.12,TN(1.6)))*(.95+.35*sh);
 // colour: calmer than the raw render
 c*=lerp(1.,float3(1.05,1.13,.80),m.a*(1.-sky)); // foliage: golden, not salmon
 {float hi=max(c.r,max(c.g,c.b)),st=(hi-min(c.r,min(c.g,c.b)))/max(hi,1e-3);c=lerp(lum(c).xxx,c,.90-.11*smoothstep(.72,1.,st)*smoothstep(.06,.4,hi));} // the hottest reds and oranges are held back most
 // flags, birds, smoke, leaves
 float fs=1.-.75*cloudShade(float3(165,85,110));
 flag(c,p,rd,d,float3(144.7,76.,94.5),6.,3.4,1.,fs);flag(c,p,rd,d,float3(186.7,78.,94.5),6.,3.4,2.6,fs);flag(c,p,rd,d,float3(166.7,98.,104.5),7.5,4.2,4.1,fs);flag(c,p,rd,d,float3(144.7,74.,130.5),6.,3.4,5.3,fs);flag(c,p,rd,d,float3(186.7,74.,130.5),6.,3.4,.4,fs);
 birds(c,p,d);
 static const float3 CH[4]={float3(121,37,153),float3(136,35,175),float3(80,32,140),float3(190,45,167)};
 [unroll]for(int i=0;i<4;i++){float2 o=proj(CH[i]);float z=depthOf(CH[i]),k=1272./z;if(p.x>o.x-k*4.&&p.x<o.x+k*20.&&p.y<o.y&&p.y>o.y-k*24.&&d>z-1.5){float4 a=smoke(p,o,k,i+2.);c=lerp(c,a.rgb*(1.-.35*cloudShade(CH[i])),a.a);}}
 float wd=windDist(20.,11.);float4 L;float lt=.80,le=saturate(t*.4)*saturate((7199.5-t)*.4); // falling leaves fade out and in around the clock wrap
 L=leaves(p,74.,3.,30.,wd*.55,7.,.17,1.);c=lerp(c,L.rgb*lt,L.a*le*step(120.,d));
 L=leaves(p+40.,130.,4.6,44.,wd*.85,14.,.20,2.);c=lerp(c,L.rgb*lt,L.a*le*step(62.,d));
 L=leaves(p+9.,230.,7.5,62.,wd*1.25,26.,.22,3.);c=lerp(c,L.rgb*lt,L.a*le*step(28.,d));
 L=leaves(p+77.,430.,14.,88.,wd*1.9,46.,.17,4.);c=lerp(c,L.rgb*lt,L.a*le);
 return film(c,p);}
