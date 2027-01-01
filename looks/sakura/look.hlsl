// Sakura Lake: gusting petals that land on the water, live lake reflections, drifting block clouds, breathing lanterns, swaying canopies, lake mist.
#include "cam.hlsl"
static const float WY=20.9;                       // lake surface height
static const float2 WIND=float2(.94,.34);
// The engine clock restarts every 7200 s. Everything here runs on tt, and the last ten seconds melt into the first moment, so nothing jumps.
static float tt;
float flickT(float seed,float amt,float hz){return 1.+amt*(2.*vn(float2(tt*hz,seed*13.7+.5))-1.);}
float windDistT(float base,float gust){return base*tt+gust*(sin(tt*.19)*2.1+sin(tt*.083+1.)*4.7);}
float motesT(float2 p,float cell,float size,float2 v,float dens,float sd){p-=v*tt;float2 i=floor(p/cell);float3 h=h33(i+sd*17.);if(h.z>dens)return 0.;float2 c=(h.xy-.5)*cell*.5+cell*.14*float2(sin(tt*(.4+h.x)+h.y*6.),cos(tt*(.3+h.y)+h.x*6.));float l=.5+.5*sin(tt*(.5+h.y*1.3)+h.x*40.);return l*smoothstep(size,0.,length((frac(p/cell)-.5)*cell-c));}
float2 rippleT(float2 p,float s,float v){float2 a=p/s;float2 n=vn2(a+float2(tt*v,tt*v*.6))-vn2(a*1.03+float2(5.3-tt*v*.7,2.1+tt*v*.8));return n+.5*(vn2(a*2.1-float2(tt*v*1.1,-tt*v*.4))-vn2(a*2.17+float2(tt*v*.6,tt*v*.9)+3.));}
float plumeT(float2 p,float2 o,float h,float w,float v,float lean,float sd){float y=(o.y-p.y)/h;if(y<0.||y>1.)return 0.;float x=p.x-o.x-lean*y*y*h-(vn(float2(y*2.5-tt*v/h*2.,sd))-.5)*w*5.*y;float ww=w*(.6+4.*y);float d=exp(-x*x/(ww*ww));float n=fbm(float2(x/(w*2.2),(p.y+tt*v)/(w*2.6))+sd*9.,3);return d*smoothstep(.30,.75,n+.25*(1.-y))*smoothstep(0.,.06,y)*(1.-smoothstep(.45,1.,y));}
// ---- sharp resampling (Catmull-Rom, 5 taps) so that swaying leaves stay crisp
float3 crisp(Texture2D x,float2 p){float2 c=floor(p-.5)+.5,f=p-c,f2=f*f,f3=f2*f;float2 w0=f2-.5*(f3+f),w1=1.5*f3-2.5*f2+1.,w3=.5*(f3-f2),w2=1.-w0-w1-w3,s=w1+w2,m=c+w2/s;
 float a=s.x*w0.y,b=w0.x*s.y,e=s.x*s.y,g=w3.x*s.y,h=s.x*w3.y;
 return max((tex(x,float2(m.x,c.y-1.)).rgb*a+tex(x,float2(c.x-1.,m.y)).rgb*b+tex(x,m).rgb*e+tex(x,float2(c.x+2.,m.y)).rgb*g+tex(x,float2(m.x,c.y+2.)).rgb*h)/(a+b+e+g+h),0.);}
// ---- block clouds: solid boxes on a grid, walked cell by cell
bool cell(float2 g,float th,float sd){float2 v=vn2(g*.37+sd);return v.x*.75+v.y*.25>th;}
float4 cloud(float3 d,float h,float th,float sd,float sp,float thick,int n){
 if(d.y<.035)return 0;float2 st=d.xz/d.y,o=st*h+float2(-tt*sp,tt*sp*.12)+sd*3.;float len=thick*length(st)+1e-4;float2 r=normalize(st+1e-5),ir=1./r;float2 g=floor(o);float2 sg=sign(r);
 float2 nx=(g+max(sg,0.)-o)*ir;float k=0;int face=0;float2 id=abs(ir);
 [loop]for(int i=0;i<n;i++){if(cell(g,th,sd)){float up=saturate(k/len);float az=saturate(dot(normalize(d.xz),normalize(SUN.xz))*.5+.5);
   float3 lit=lerp(float3(.66,.34,.60),float3(1.25,.50,.54),az*az),sh=lerp(float3(.40,.23,.52),float3(.86,.36,.48),az*az);
   float3 c=face==0?sh:face==1?lerp(sh,lit,.55+.45*up):lerp(sh,lit,.22+.45*up);
   return float4(c*(.94+.06*h21(g)),smoothstep(.035,.17,d.y));}
  if(nx.x<nx.y){k=nx.x;nx.x+=id.x;g.x+=sg.x;face=1;}else{k=nx.y;nx.y+=id.y;g.y+=sg.y;face=2;}
  if(k>len)break;}
 return 0;}
float3 clouds(float3 c,float3 d,bool far){float4 a;if(far){a=cloud(d,13.,.68,31.,.016,.8,5);c=lerp(c,a.rgb,a.a*.30);}a=cloud(d,6.2,.64,5.,.042,.62,8);return lerp(c,a.rgb,a.a*.86);}
// ---- one falling petal layer. returns shade in x, cover in y
float2 petals(float2 p,float cl,float size,float v,float wd,float sway,float dens,float sd,float blur){
 p.x-=wd;p.y-=v*tt;float cx=floor(p.x/cl);p.y+=h11(cx+sd*7.)*cl*9.;float2 i=float2(cx,floor(p.y/cl));float3 h=h33(i+sd*31.);if(h.z>dens)return 0;
 float2 f=(frac(p/cl)-.5)*cl;float m=max(cl*.5-size-sway,0.);float2 c=(h.xy-.5)*2.*float2(m,cl*.5-size-sway*.4);float a=tt*(.7+.8*h.x)+h.y*6.28;c+=float2(sway*sin(a),sway*.35*cos(a*2.));
 float2 e=f-c;float ro=a*.8+h.x*6.+.7*cos(a);float cs=cos(ro),sn=sin(ro);e=float2(e.x*cs-e.y*sn,e.x*sn+e.y*cs);float tl=cos(tt*(1.3+h.y*1.7)+h.x*20.);float s=size*(.7+.3*h.y);e.y/=.25+.75*abs(tl);
 float k=abs(e.y)*1.75+e.x*e.x/s*.95-.16*e.x;k=max(k,abs(e.x)-s*.12*(1.-abs(e.y)/s*3.));float cov=saturate((s-k)/blur+.5);return float2(.62+.62*tl*tl*(.5+h.y),cov);}
// single petals that fall onto the near water: landing place and seconds since landing (negative while falling)
void hero(int j,out float3 L,out float ag){float T=8.+j*.83,ph=tt/T+j*.37;float2 h=h22(float2(floor(ph),j*7.+1.));ag=frac(ph)*T-4.6;L=float3(108.+58.*h.x,WY,lerp(158.,192.,h.y));}
// how far up its own block a plant pixel is: 0 at the root (and for petal carpets, which must stay put), 1 at the tip
float tip(float2 p){float d=T4.SampleLevel(SP,p/REF,0).r;return smoothstep(.16,1.,frac(CP.y+ray(p).y*d+.03));}
float3 sceneA(float2 p){
 float4 m=tex(T3,p);float d=tex(T4,p).r;float3 rd=ray(p),w=CP+rd*d;float2 q=p;
 float gust=.5+.32*sin(tt*.19)+.18*sin(tt*.083+1.);
 // sway: canopies and flowers move, the ground and trunks behind them do not
 float amp=max(saturate(1.25-length((p-float2(420.,640.))/float2(900.,420.))),saturate(1.25-length((p-float2(2900.,760.))/float2(760.,420.))))*3.8;
 amp=max(amp,p.y>1080.?saturate(45./max(d,8.))*4.2:1.2);
 float2 sw=(vn2(p/170.+float2(-tt*.36,tt*.09))-.5)*2.4+(vn2(p/46.+float2(-tt*.8,tt*.3)+7.)-.5)*.7;sw*=amp*(.55+.7*gust)*float2(1.,.6);
 float lf=0;if(m.g<.02){lf=m.a;bool pl=p.y>1060.&&d<120.;if(pl&&m.a>.5)sw*=max(tip(p),tip(p+sw));float a2=tex(T3,p+sw).a;
  if(pl&&m.a<=.5&&a2>.02){sw*=tip(p+sw);a2=tex(T3,p+sw).a;}
  float4 z=T4.Gather(S,(p+sw)/REF);bool front=max(max(z.x,z.y),max(z.z,z.w))<d+(m.a>.5?6.:.3);              // never pull a leaf over something nearer (posts, lanterns)
  if(front&&a2>.02&&tex(T3,p+sw).g<.02){lf=max(lf,a2);q=p+sw;}}
 // water
 float2 n=0;float ring=0;float4 fl=0;
 [branch]if(m.g>.02){
  float3 u=CP+rd*((WY-CP.y)/min(rd.y,-.004));float2 x=u.xz;float du=length(u-CP);float fp=du*du/12000.; // world size of one pixel, lengthways
  n+=rippleT(x*float2(.40,1.)+gust*.2,3.4,.10)*.40*saturate(1.6-fp*.5);
  n+=rippleT(x*float2(.42,1.)+9.,1.0,.20)*.85*saturate(1.4-fp*.9);
  n+=rippleT(x*float2(.6,1.)+4.,.36,.34)*.50*saturate(1.2-fp*2.2);
  n*=.75+.5*vn(x*.07-tt*.05);
  // petals resting on the lake, each one landing with a small ring
  float2 y=x-float2(tt*.10,tt*.035);float2 i=floor(y/3.2);float3 h=h33(i+3.);
  float T=18.+14.*h.x,ph=tt/T+h.y*5.,ag=frac(ph)*T;float3 h2=h33(i+floor(ph)*7.3+51.);float2 e=(frac(y/3.2)-.5)*3.2-(h2.xy-.5)*1.5;
  if(h.z<.62){float l=length(e);float rr=ag*.42;float rg=sin((l-rr)*16.)*exp(-pow((l-rr)*5.,2.))*exp(-ag*1.0)*smoothstep(1.6,1.1,l);n+=e/max(l,.02)*rg*.7*saturate(1.4-fp*1.4);
   float ra=h2.z*6.+tt*.12;e=float2(e.x*cos(ra)-e.y*sin(ra),e.x*sin(ra)+e.y*cos(ra));float k=max(abs(e.x),abs(e.y)*1.3);float aa=max(fp,.02);fl.a=saturate((.17-k)/aa+.5)*smoothstep(0.,.15,ag)*smoothstep(T,T-3.,ag)*saturate(.30/aa);fl.r=.8+.3*h2.x;}
  [unroll]for(int j=0;j<9;j++){float3 L;float ag;hero(j,L,ag);float l=length(x-L.xz);float g=max(ag,0.);n+=(x-L.xz)/max(l,.03)*sin((l-g*.75)*11.)*exp(-pow((l-g*.75)*2.6,2.))*exp(-g*.65)*step(0.,ag)*1.1;}
  float2 o=n*float2(34.,92.);q=p+o*smoothstep(0.,1.,m.g);
  [unroll]for(int j=0;j<3;j++)if(tex(T3,q).g<.6)q=lerp(q,p,.55);if(tex(T3,q).g<.5)q=p;
 }
 float3 c,l1,l2;float rs=0;if(m.g>.02){ // four taps across the pixel's footprint: glints stay fine lines, not dots
  float2 dx=clamp(ddx(q),-24.,24.),dy=clamp(ddy(q),-24.,24.);c=l1=l2=0;float ws=1e-4;[unroll]for(int j=0;j<4;j++){float2 o=dx*((j&1)?.32:-.32)+dy*((j&2)?.32:-.32);float4 k=tex(T3,q+o);float g=k.g>.5?1.:.001;c+=tex(T0,q+o).rgb*g;l1+=tex(T1,q+o).rgb*g;l2+=tex(T2,q+o).rgb*g;rs+=k.a*g;ws+=g;}c/=ws;l1/=ws;l2/=ws;rs/=ws;}
 else if(lf>.02){c=crisp(T0,q);l1=tex(T1,q).rgb;l2=tex(T2,q).rgb;}else{c=tex(T0,q).rgb;l1=tex(T1,q).rgb;l2=tex(T2,q).rgb;}
 if(lf>.02&&p.y<1060.){float l=dot(c,float3(.3,.5,.2));c=lerp(c,l*float3(1.75,.55,1.0),lf*saturate((c.g-c.b*.85)*9./(l+.004)*.2));}
 float sky=tex(T3,q).r;if(m.g>.02)sky=0;
 // wind running over the blossom: bands of light and shade
 float wave=vn(w.xz*.085-WIND*(windDistT(.55,.35)*.5)+w.y*.03)-.5;
 c*=1.+lf*(1.-sky)*wave*(.45+.35*gust)*(p.y>1060.?1.7:1.);
 // the near meadow sits in tree shade: open it up a little so it is not a dark slab
 c*=1.+(1.-m.g)*(1.-sky)*(.95*smoothstep(1180.,1650.,p.y)+.35*lf*step(1060.,p.y));
 // slow cloud shade over the land
 c*=1.-.20*(1.-sky)*saturate(d/30.)*smoothstep(.45,.72,vn(w.xz*.022-float2(tt*.028,0.)));
 [branch]if(sky>.01){float3 k=0;static const float2 J[4]={float2(-.375,-.125),float2(.125,-.375),float2(.375,.125),float2(-.125,.375)};[unroll]for(int j=0;j<4;j++)k+=clouds(c,ray(p+J[j]),true);c=lerp(c,k*.25,sky);}
 // reflected clouds and wave shading on the open lake
 if(m.g>.02){float3 r=normalize(float3(rd.x+n.x*.10,abs(rd.y)+.01+n.y*.22,rd.z));r.y=abs(r.y);if(rs>.02){float4 a=cloud(r,6.2,.64,5.,.042,.62,5);c=lerp(c,a.rgb,a.a*.8*rs);};float fr=pow(1.-saturate(-rd.y),5.);
  c*=1.+clamp(n.y*1.5,-.35,.5)*m.g;c+=m.g*fr*float3(.55,.26,.42)*smoothstep(.10,.34,n.y+.4*n.x)*.55;}
 // lanterns: two groups, and each neighbourhood breathes on its own
 float br=1.+.26*(vn(p/260.+float2(tt*.55,3.))-.5)+.10*(vn(p/170.+float2(5.,tt*2.3))-.5);
 float f1=flickT(1.,.12,1.1)*flickT(5.,.04,5.)*br,f2=flickT(2.,.12,.9)*flickT(6.,.04,6.)*(2.-br);
 c+=l1*f1+l2*f2;c+=(tex(T5,p).rgb*f1*f1+tex(T6,p).rgb*f2*f2)*float3(.43,.22,.09);
 c=lerp(c,float3(.98,.27,.48)*fl.r*(.55+.4*vn(p/200.)),fl.a*m.g);
 // now and then a small flock of block birds crosses the evening sky
 {float c0=floor(tt/137.),b=tt-c0*137.-52.;if(b>0.&&b<46.&&d>300.){float2 o=float2(-120.+b*72.,lerp(330.,610.,h11(c0+3.))-b*2.2+18.*sin(b*.31));[unroll]for(int j=0;j<6;j++){float2 e=p-o-float2(-abs(j-2.)*46.-9.*sin(b*.5+j*2.),(j-2.)*25.+5.*sin(b*.8+j));
   if(abs(e.x)<16.&&abs(e.y)<14.){float fp=sin(tt*6.5+j*1.9+2.*sin(b*.7+j))*.75+.1;float x=abs(e.x);float y=e.y+floor(x/3.5)*3.5*fp*.75;float k=max(max(abs(y)-1.7+x*.03,x-13.),-1.);k=min(k,max(abs(e.x-1.)-5.5,abs(e.y)-2.1));c=lerp(c,float3(.16,.055,.16),saturate(.5-k)*.92);}}}}
 // smoke from the cabin
 {float2 o=proj(float3(172.,38.,107.));float s=plumeT(p,o,340.,11.,22.,.30+.25*gust,2.);c=lerp(c,float3(.80,.52,.66),saturate(s*.75)*step(100.,d));}
 // mist lying on the lake
 {float mi=0;[unroll]for(int j=0;j<6;j++){float k=34.+j*17.;if(k>d+4.)break;float3 x=CP+rd*k;float y=x.y-WY;float in_=saturate(1.3-length((x.xz-float2(140.,150.))/float2(62.,58.)))*1.8;
   float nn=fbm(x.xz*float2(.05,.09)+float2(-tt*.045,j*3.1+tt*.008)+float2(0,y*.12),3);mi+=saturate(in_)*(m.g>.02?1.:smoothstep(48.,80.,d))*exp(-max(y,0.)*.42)*smoothstep(-1.5,.6,y)*smoothstep(.36,.72,nn)*saturate((d+4.-k)/8.);}
  c=lerp(c,float3(.80,.42,.60),saturate(mi*.34));}
 // the falling petals of those landings, then afloat for a few seconds
 if(p.x>850.&&p.y>560.&&p.y<1330.){[unroll]for(int j=0;j<9;j++){float3 L;float ag;hero(j,L,ag);float f=max(-ag,0.);float T=8.+j*.83-4.6;float3 P=L+float3(-f*1.7+.7*sin(f*2.3+j)*saturate(f),f*1.75,-f*.5);P.x+=max(ag,0.)*.1;
  float2 s=proj(P);float k=1272./length(P-CP)*.20;float2 e=p-s;if(dot(e,e)<k*k*6.){float a=f*1.9+j*1.7;float cs=cos(a),sn=sin(a);if(ag<0.)e=float2(e.x*cs-e.y*sn,e.x*sn+e.y*cs)/float2(1.,.45+.55*abs(cos(f*2.7+j)));else e/=float2(1.1,.42);
   c=lerp(c,float3(1.05,.32,.54)*(ag<0.?.65+.5*abs(cos(f*2.7+j)):.85),saturate((k-max(length(e),abs(e.x)+abs(e.y)*.9))+.5)*smoothstep(-4.6,-4.,ag)*smoothstep(T,T-.8,ag)*step(length(P-CP),d+1.5));}}}
 // fireflies over the grass
 {float s=motesT(p,150.,5.,float2(5.,-6.),.35,3.)*step(24.,d)+motesT(p+70.,240.,7.,float2(-7.,-5.),.35,4.)*step(12.,d);s*=smoothstep(1000.,1250.,p.y)*(1.-m.g);c+=float3(1.5,1.05,.30)*s*s;}
 // petals, five distances
 float wd=windDistT(20.,16.);float2 s;float3 pc=float3(1.05,.27,.50);
 s=petals(p,34.,2.3,17.,wd*.35,3.,.36,1.,1.);c=lerp(c,pc*s.x*.80,s.y*.75*step(80.,d));
 s=petals(p+99.,64.,4.2,27.,wd*.6,7.,.42,2.,1.);c=lerp(c,pc*s.x*.88,s.y*.9*step(42.,d));
 s=petals(p+31.,120.,7.,40.,wd,14.,.46,3.,1.);c=lerp(c,pc*s.x,s.y*.95*step(20.,d));
 s=petals(p+7.,250.,11.,58.,wd*1.6,30.,.40,4.,1.4);c=lerp(c,pc*s.x,s.y*.95);
 s=petals(p+77.,620.,24.,84.,wd*2.5,60.,.28,5.,9.);c=lerp(c,pc*s.x*.9,s.y*.6);
 return film(c,p);}
float3 scene(float2 p){tt=t;float3 c=sceneA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,sceneA(p),k);}return c;}
