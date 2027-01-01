// Ready-made life for a picture. A look switches on what suits it and says how strong, then includes this file:
//   #define SWAY 4.
//   #define WATER 1.
//   #include "fx.hlsl"
// T0 picture. T1 what's where: r leaves and grass, g water, b sky, a road. T2: r nearness (1 = close), g lamps and lit windows, b falling water or lava, a = keep still.
// Sizes are in canvas units (3000 x 1920). A look can add its own with  #define OVER(c,p,m,z) myname(c,p,m,z)  (c colour, p place, m T1, z T2).
#ifndef WIND
#define WIND 1.            // direction and strength: -1 blows to the left
#endif
#ifndef WINDSPEED
#define WINDSPEED 1.
#endif
#ifndef GRADE
#define GRADE(c) c
#endif
float gustAt(float2 p){float a=vn(float2(p.x/520.-t*.34*WINDSPEED*sign(WIND),p.y/900.+3.)),b=vn(float2(p.x/170.-t*.62*WINDSPEED*sign(WIND),p.y/260.+9.));return saturate(a*.95+b*.35-.25);}
// how far the wind pushes a leaf from its place
float2 swayAt(float2 p,float s){float g=.25+.9*gustAt(p);float2 q=p/46.;float2 n=vn2(q+float2(t*1.15*WINDSPEED,t*.35))-.5,f=vn2(p/13.+float2(t*2.3*WINDSPEED,-t*1.7))-.5;float slow=sin(t*1.25*WINDSPEED+p.x*.0062+p.y*.0031+4.*vn(p/300.));return float2(WIND*(slow*.55+.35)*g+n.x*1.3*g+f.x*.55*g,(n.y*.8+f.y*.45)*g+.12*slow*g)*s;}
#ifdef PLAIN               // a photo nobody has looked at yet: go by colour and place. PLAINWATER 1 = the lower part is water
#ifndef PLAINWATER
#define PLAINWATER 0.
#endif
float2 cover(float2 p){float2 z;T0.GetDimensions(z.x,z.y);return (p-REF*.5)/(z*max(REF.x/z.x,REF.y/z.y))+.5;}
float4 pic(float2 p){return T0.SampleLevel(S,cover(p),0);}
float4 whats(float2 p){float3 c=.25*(pic(p+float2(9,4)).rgb+pic(p+float2(-9,-4)).rgb+pic(p+float2(-4,9)).rgb+pic(p+float2(4,-9)).rgb);float y=p.y/REF.y,hi=max(c.r,max(c.g,c.b)),lo=min(c.r,min(c.g,c.b)),sat=(hi-lo)/max(hi,.04);
 float leaf=max(smoothstep(.02,.09,c.g-max(c.b,c.r*.93)),smoothstep(.10,.30,c.r-c.b)*smoothstep(.02,.08,c.g-c.b))*smoothstep(.22,.42,sat)*smoothstep(.06,.14,hi)*(1.-smoothstep(.80,.95,hi));float w=PLAINWATER*smoothstep(.60,.72,y);
 return float4(leaf*(1.-w),w,smoothstep(.55,.25,y)*(1.-leaf),0);}
float4 more(float2 p){return float4(smoothstep(.15,1.,p.y/REF.y)*.9,0,0,0);}
#else
float4 pic(float2 p){return T0.SampleLevel(S,p/REF,0);}
float4 whats(float2 p){return T1.SampleLevel(S,p/REF,0);}
float4 more(float2 p){return T2.SampleLevel(S,p/REF,0);}
#endif
// the picture streaming along v without ever running out: two copies take turns
float3 stream(float2 p,float2 v,float cyc,float nz){float n=vn(p/nz);float a=frac(t/cyc+n),b=frac(a+.5);float w=abs(2.*a-1.);return lerp(pic(p-v*(a-.5)).rgb,pic(p-v*(b-.5)).rgb,w);}
float lum(float3 c){return dot(c,float3(.3,.59,.11));}
// a flat leaf or petal turning in the air: how much of it covers p, and how lit it is
float2 leafBit(float2 p,float cell,float size,float fall,float drift,float dens,float sd){
 p.x-=windDist(drift*WIND,drift*.5*WIND);p.y-=fall*t;float2 i=floor(p/cell);float3 h=h33(i+sd*17.);if(h.z>dens)return 0.;float ph=t*(.7+h.x)+h.y*40.;float2 o=(h.xy-.5)*cell*.5+float2(sin(ph)*cell*.13,cos(ph*.7)*cell*.05);float2 d=(frac(p/cell)-.5)*cell-o;
 float a=ph*.9+h.z*50.;float cs=cos(a),sn=sin(a);d=float2(cs*d.x+sn*d.y,-sn*d.x+cs*d.y);float turn=.25+.75*abs(sin(ph*1.7+h.x*9.));size*=.6+.7*h.y;float x=d.x/size,y=d.y/(size*.62*turn)+.22*x*x-.1;float w=pow(saturate(1.-x*x),.8)*(1.-.28*x);float l=abs(y)/max(w,.02);float vein=smoothstep(.16,.0,abs(y))*.22;return float2(abs(x)<1.?saturate((1.-l)*w*size*.7):0.,(.55+.6*turn)*(1.-vein)*(y>0.?1.:.86));}
float fallRain(float2 p,float g,float sp,float len,float dens,float sd){p.x+=p.y*.075*WIND;float cx=floor(p.x/g);float3 h=h33(float2(cx,sd));float y=p.y/len-t*sp*(.85+.3*h.x)+h.y*31.;float3 k=h33(float2(cx+sd*3.,floor(y)));float f=frac(y),x=abs(frac(p.x/g)-.5-(k.x-.5)*.7)*g;return step(k.y,dens)*smoothstep(1.25,.25,x)*smoothstep(0.,.5,f)*smoothstep(.62,.5,f)*(.5+.5*k.z);}
// rings where drops land on water or a wet road
float2 drops(float2 p,float cell,float rate,float dens,float sd){float2 q=p/cell;float2 i=floor(q);float2 o=0;[loop]for(int y=-1;y<=1;y++)[loop]for(int x=-1;x<=1;x++){float2 c=i+float2(x,y);float3 h=h33(c+sd);float u=t*rate*(.8+.4*h.z)+h.x*9.;float3 k=h33(c+floor(u)*7.3+sd);if(k.z>dens)continue;u=frac(u);float2 d=q-c-.2-.6*k.xy;float l=length(d),r=u*.62;o+=d/max(l,.02)*sin((l-r)*42.)*exp(-pow((l-r)*13.,2.))*(1.-u)*(1.-u);}return o;}
#ifdef TRAFFIC
// Lights of cars along the look's roads. Each road: static const float4 name[N] = {x, y, width of one lane there, 0}, from far to near.
// dirn 1 = towards us (white), -1 = away (red). Adds light, and a streak of it on the road below.
float3 cars(float2 p,float4 a,float4 b,float from,float len,float total,float dirn,float every,float sp,float sd){
 float2 ab=b.xy-a.xy;float L=length(ab);float2 u=ab/max(L,1.);float2 d=p-a.xy;float s=dot(d,u),v=dot(d,float2(-u.y,u.x));float f=saturate(s/L);float w=lerp(a.z,b.z,f);if(abs(v)>w*2.2||s<-w*3.||s>L+w*3.)return 0.;
 // cars drive at the same speed everywhere, so they cross far pixels slowly: distance along the road goes with 1/width
 float z=(from+f*len)/total;float road=z*every-dirn*t*sp;float i=floor(road);float3 c=0;
 [unroll]for(int k=-1;k<=1;k++){float3 h=h33(float2(i+k,sd*7.));if(h.x>.72)continue;float at=(i+k+.5+.55*(h.y-.5)+dirn*t*sp)/every;float sf=(at*total-from)/len;if(sf<0.||sf>1.)continue;float cw=lerp(a.z,b.z,sf);float2 q=float2(v-(h.z-.5)*cw*.16,s-sf*L);float half_=cw*.25,r=max(cw*.075,1.1);
  float2 l1=q-float2(half_,0),l2=q+float2(half_,0);float core=exp(-dot(l1,l1)/(r*r))+exp(-dot(l2,l2)/(r*r));float glow=(exp(-dot(l1,l1)/(r*r*22.))+exp(-dot(l2,l2)/(r*r*22.)))*.20;
  float beam=exp(-pow(q.x/(cw*.34),2.))*smoothstep(0.,cw*.3,q.y*1.)*exp(-max(q.y,0.)/(cw*1.5))*.16;
  c+=dirn>0.?float3(1.,.93,.78)*(core*1.5+glow+beam):float3(1.,.10,.05)*(core*1.15+glow*.9+beam*.25);}
 return c;}
#define ROAD(name,n,dirn,every,sp,sd) {float tot=0.;int q_;[unroll]for(q_=0;q_<n-1;q_++)tot+=2.*length(name[q_+1].xy-name[q_].xy)/(name[q_].z+name[q_+1].z);float fr=0.;[unroll]for(q_=0;q_<n-1;q_++){float le=2.*length(name[q_+1].xy-name[q_].xy)/(name[q_].z+name[q_+1].z);car+=cars(p,name[q_],name[q_+1],fr,le,tot,dirn,every,sp,sd);fr+=le;}}
#endif
float3 scene(float2 p){
 float4 z0=more(p);float2 at=p;
#ifdef PARALLAX          // the camera drifts a little, so near things move against far ones
 {float2 cam=float2(sin(t*.11)+.4*sin(t*.047+2.),.55*sin(t*.083+1.))*PARALLAX;float n=z0.r;[unroll]for(int i=0;i<2;i++)n=max(n*.999,more(p-cam*(n-.35)).r);at-=cam*(n-.35);}
#endif
 float4 m=whats(at),z=more(at);float2 here=at;float far=1.-z.r;
#ifdef SWAY              // leaves and grass in the wind
 {float2 s=swayAt(at,SWAY*(.35+.9*z.r));float k=whats(at-s).r*m.r;k=max(k,.6*m.r*whats(at-s*.5).r);here=at-s*k*(1.-z.a);}
#endif
 float3 c=pic(here).rgb;
#ifdef CLOUDS            // the sky moves on
 if(m.b>.01){float3 k=stream(at,float2(CLOUDS*WIND,CLOUDS*.06),34.,700.);c=lerp(c,k,smoothstep(.72,.98,m.b)*smoothstep(.5,.95,whats(at+float2(0,16)).b)*smoothstep(.5,.95,whats(at+float2(14,0)).b)*smoothstep(.5,.95,whats(at-float2(14,0)).b));}
#endif
#ifdef WATER             // ripples, bigger when closer, with light dancing on them
 if(m.g>.01){float s=lerp(9.,64.,z.r*z.r);float2 q=at*float2(1.,2.6);float2 r=ripple(q,s*2.2,.55)+.6*ripple(q*1.7+40.,s*.9,.9);
  #ifdef RAINFALL
  r+=drops(at*float2(1.,2.4),lerp(16.,74.,z.r),1.15,.75,3.)*1.1*RAINFALL;
  #endif
  float2 o=r*float2(.55,1.)*lerp(1.9,6.2,z.r)*WATER;o*=whats(at+o).g;float3 w=pic(at+o).rgb;float l=lum(w);float sp=pow(saturate(r.y*.9+.15),3.);w+=w*sp*smoothstep(.15,.45,l)*(1.-.88*smoothstep(.38,.72,l))*lerp(.5,.28,z.r)*WATER;w*=1.+.06*r.x*WATER;c=lerp(c,w,m.g);}
#endif
#ifdef FALLS             // falling water
 if(z.b>.01){float3 f=stream(at,float2(0.,FALLS),.9+.6*far,38.);float n=vn(float2(at.x/5.,at.y/60.-t*3.4))*.6+vn(float2(at.x/11.,at.y/120.-t*2.5))*.6;f*=.80+.42*n;c=lerp(c,f,z.b);}
#endif
#ifdef LAVA              // glowing, crawling
 if(z.b>.01){float3 f=stream(at,float2(LAVA*.5,LAVA),9.,120.);float n=fbm(at/90.+float2(t*.05,-t*.08),4);f*=.72+.75*n;f+=float3(.30,.08,.0)*smoothstep(.5,.8,n)*lum(f);c=lerp(c,f,z.b);}
#endif
#ifdef STARLIGHT         // stars that twinkle, now and then one that falls
 if(m.b>.01){float s=stars(at,46.,.42,1.)+.7*stars(at+900.,27.,.30,5.);float l=lum(c);float ar=.25*(lum(pic(at+float2(5,0)).rgb)+lum(pic(at-float2(5,0)).rgb)+lum(pic(at+float2(0,5)).rgb)+lum(pic(at-float2(0,5)).rgb));float n=vn(at/17.+t*1.3);c+=m.b*STARLIGHT*(s*(1.-smoothstep(.10,.42,l))*float3(.80,.88,1.)*(.35+.65*n)+c*smoothstep(.10,.30,l-ar)*(n-.45)*1.5);
  float k=floor(t/19.);float3 h=h33(float2(k,7.));float u=(t-k*19.-4.)*1.15;if(u>0.&&u<1.&&h.z<.8){float2 a=float2(300.+2400.*h.x,60.+430.*h.y),v=normalize(float2(h.z>.4?1.:-1.,.42)),d=at-a-v*u*900.;float s0=dot(d,v);float w=abs(dot(d,float2(-v.y,v.x)));c+=m.b*smoothstep(1.9,.2,w)*smoothstep(-260.,0.,s0)*step(s0,0.)*sin(u*3.14)*float3(.9,.95,1.);}}
#endif
#ifdef AURORA            // curtains of light
 if(m.b>.01){float y=at.y/REF.y;float3 a=0;[unroll]for(int i=0;i<3;i++){float x=at.x/REF.x*3.+i*1.7;float w=vn(float2(x*3.+t*.035*(1+i*.4),i*9.+t*.02))*.34+.05+i*.07;float d=y-w;float ray=.45+.75*vn(float2(at.x/(16.+9.*i)+t*.5,i*5.+t*.13));float b=smoothstep(.0,.03,d+.03)*0.+exp(-max(-d,0.)/.13)*smoothstep(.045,-.01,d)*ray*smoothstep(.25,.65,vn(float2(x*1.3-t*.03,i+20.)));a+=b*lerp(float3(.16,1.,.55),float3(.55,.25,1.),saturate(-d/.16));}c+=a*m.b*.55*AURORA*(1.-.6*lum(c));}
#endif
#ifdef LIGHTS            // windows and lamps: alive, each a little different
 if(z.g>.01){float2 q=floor(at/26.);float f=flick(h21(q)*9.,.28,2.3)*flick(h21(q+5.)*7.,.12,9.);c*=1.+z.g*(f-.86)*LIGHTS;}
#endif
#ifdef GLOW              // warm light around them, breathing. Costs a few samples
 {float g=0;[unroll]for(int i=0;i<10;i++){float a=i*2.4,r=9.+i*i*1.15;g+=more(at+float2(cos(a),sin(a))*r).g*(1.-i*.07);}c+=GLOWCOLOR*g*.052*GLOW*(.85+.3*vn(float2(t*1.9,at.x/300.)));}
#endif
#ifdef RAYS              // sunbeams from SUN
 {float2 d=at-SUN;float a=atan2(d.y,d.x);float r=length(d)/REF.x;float b=vn(float2(a*9.+t*.05,3.+t*.06))*.6+vn(float2(a*23.-t*.07,8.))*.4;c+=SUNCOLOR*RAYS*smoothstep(.42,.85,b)*exp(-r*2.1)*(.35+.65*far)*.5;}
#endif
#ifdef TRAFFIC
 {float3 car=0;CARS;float vis=lerp(1.,saturate(m.a*1.6),ONROAD);c+=car*vis*TRAFFIC;
  #ifdef WETROAD
  if(m.a>.05){float2 o=ripple(at*float2(1.,2.),13.,.6)*float2(2.,9.)*z.r;c=lerp(c,pic(at+o).rgb+car*vis*TRAFFIC,m.a*.65*WETROAD);}
  #endif
 }
#endif
#ifdef SHADE             // cloud shadows gliding over the land
 {float s=smoothstep(.36,.66,fbm(float2(at.x-t*17.*WIND,at.y*1.9)/620.,3));float k=(1.-m.b)*(1.-.5*m.g)*SHADE;c*=lerp(1.,lerp(.66,1.13,s),k);}
#endif
#ifdef FOG               // mist that drifts between near and far
 {float a=fbm(float2(at.x-t*22.*WIND,at.y*2.3)/430.+float2(0.,t*.014),5),b=fbm(float2(at.x-t*40.*WIND,at.y*2.)/190.+7.,4);float q=smoothstep(.34,.74,a*.72+b*.28);float band=FOGBAND(at.y/REF.y);c=lerp(c,FOGCOLOR,saturate(q*band*(.25+.95*far*far)*FOG*(1.-.55*m.b)));}
#endif
#ifdef SMOKE             // from chimneys: list PLUME(x,y,height,width) in SMOKE
 {float s=0;
  #define PLUME(x,y,h,w) s=max(s,plume(at,float2(x,y),h,w,.55,.45*WIND,x*.37));
  SMOKE c=lerp(c,SMOKECOLOR,s*.5);}
#endif
#ifdef BIRDS             // a few far away, now and then
 {float k=frac(t/95.+.35)*95.;if(k<62.){float2 o=float2(WIND>0.?-120.+k*54.:3120.-k*54.,BIRDS+60.*sin(k*.09));float b=0;[loop]for(int i=0;i<7;i++){float h=h11(i+3.);float2 d=(at-o-float2(-34.*i*sign(WIND)-12.*h,(i%2?1.:-1.)*9.*i+10.*h+7.*sin(t*.6+i)))/(8.5+2.5*h);if(abs(d.x)<1.3&&abs(d.y)<1.1){float f=.5*sin(t*(7.+h)+i*1.9)*smoothstep(-.7,.1,sin(t*.8+i));float y=d.y+f*abs(d.x)-.16*sin(min(abs(d.x),1.)*3.14);b=max(b,saturate((.14-.1*abs(d.x)-abs(y))*9.)*saturate((1.-abs(d.x))*6.));}}c=lerp(c,c*.16+.03,b*.85*saturate(m.b*1.6));}}
#endif
#ifdef RAINFALL          // rain inside the picture: thin and slow far away, long and fast up close
 {float r=fallRain(p,7.,3.1,150.,.34,1.)*.34*far+fallRain(p+70.,15.,3.4,300.,.30,2.)*.42+fallRain(p+310.,34.,3.3,560.,.20,3.)*.55;float veil=fbm(float2(p.x*1.4-t*60.*WIND,p.y*.35-t*330.)/300.,3);c=lerp(c,float3(.60,.66,.74)*(.35+.65*lum(c))+.05,saturate(far*far*.34*veil*RAINFALL*(1.-.4*m.b)));c+=r*(float3(.16,.18,.21)+.45*c)*RAINFALL;
  if(m.a>.05){float2 o=drops(at*float2(1.,2.6),lerp(14.,60.,z.r),1.3,.8,9.);c+=(abs(o.x)+abs(o.y))*.10*m.a*RAINFALL;}}
#endif
#ifdef LIGHTNING         // a storm far off
 {float k=floor(t/11.);float3 h=h33(float2(k,3.));float u=t-k*11.-h.x*6.;float f=u>0.&&h.z<.75?exp(-u*7.)+.8*exp(-max(u-.16,0.)*9.)*step(.16,u):0.;float2 o=float2(REF.x*h.y,REF.y*.16);float g=exp(-dot(at-o,at-o)/(900.*900.));float n=fbm(at/260.+k,4);c+=LIGHTNING*f*(m.b*g*(.35+1.1*n)*float3(.72,.78,1.)+.10*(1.-m.b)*lum(c)*float3(.8,.86,1.));}
#endif
#ifdef SNOW              // flakes at four distances, the far ones behind what is near
 {float s=flakes(p,24.,1.7,62.,windDist(14.,7.)*WIND,.35,.55,0.,1.)*.55*far+flakes(p,44.,2.8,92.,windDist(22.,11.)*WIND,.40,.5,0.,2.)*.75*saturate(far*1.5)+flakes(p,92.,4.6,140.,windDist(34.,17.)*WIND,.42,.42,0.,3.)*.9+flakes(p,230.,10.,215.,windDist(56.,28.)*WIND,.42,.28,0.,4.)*.42;c=lerp(c,float3(.95,.97,1.),saturate(s*SNOW));}
#endif
#ifdef BLOCKSNOW         // square flakes for block worlds
 {float s=flakes(p,40.,2.6,80.,windDist(16.,8.)*WIND,.35,.5,1.,1.)*.7*saturate(far*1.5)+flakes(p,96.,5.,128.,windDist(26.,13.)*WIND,.4,.42,1.,2.)*.9+flakes(p,240.,10.,190.,windDist(40.,20.)*WIND,.4,.25,1.,3.)*.5;c=lerp(c,float3(.95,.97,1.),saturate(s*BLOCKSNOW));}
#endif
#ifdef LEAVES            // leaves or petals coming down
 {float2 a=leafBit(p,120.,6.5,44.,26.,.34*LEAVES,1.);c=lerp(c,LEAFCOLOR*a.y*(.45+.75*lum(c)),a.x*.85*saturate(far*1.6));a=leafBit(p,250.,12.,72.,44.,.36*LEAVES,2.);c=lerp(c,LEAFCOLOR2*a.y,a.x*.9);a=leafBit(p,640.,27.,120.,80.,.30*LEAVES,3.);c=lerp(c,LEAFCOLOR*a.y*.9,a.x*.55);}
#endif
#ifdef MOTES             // dust or spores hanging in the light
 {float a=motes(p,70.,2.1,float2(5.*WIND,-3.),.5,1.)*.6+motes(p,160.,3.6,float2(9.*WIND,-5.),.5,2.)*.8+motes(p,420.,10.,float2(15.*WIND,-9.),.4,3.)*.22;float tw=.55+.45*vn(p/90.+t*.5);c+=MOTECOLOR*a*tw*MOTES;}
#endif
#ifdef FIREFLIES         // they wander and blink
 {float3 a=0;[unroll]for(int i=0;i<2;i++){float cell=i?260.:170.;float2 q=p/cell+float2(.17*sin(t*.21+i),.13*cos(t*.17+i));float2 k=floor(q);float3 h=h33(k+31.*i);if(h.z<.55){float2 d=(frac(q)-.5-.28*float2(sin(t*(.3+.4*h.x)+h.y*40.),cos(t*(.25+.4*h.y)+h.x*40.)))*cell;float b=pow(saturate(.5+.5*sin(t*(.9+h.x)+h.y*60.)),3.);float l=dot(d,d);a+=b*(exp(-l/7.)*1.3+exp(-l/190.)*.34);}}c+=float3(1.,.86,.34)*a*FIREFLIES*smoothstep(.22,.45,p.y/REF.y);}
#endif
#ifdef EMBERS            // sparks rising
 {float a=motes(p+float2(18.*sin(p.y/70.+t),0),64.,1.9,float2(10.*WIND,-62.),.34,1.)+motes(p+float2(26.*sin(p.y/110.+t*.8),0),150.,3.2,float2(18.*WIND,-95.),.36,2.);c+=float3(1.,.42,.09)*a*EMBERS*(.45+.75*vn(p/25.+t*3.));}
#endif
#ifdef BUBBLES           // up through water
 {float2 q=p+float2(9.*sin(p.y/60.+t*1.3),0);float a=motes(q,110.,4.,float2(0,-46.),.35,4.)*.5+motes(q,260.,8.,float2(0,-70.),.35,5.)*.35;c+=float3(.55,.85,1.)*a*BUBBLES;}
#endif
#ifdef CAUSTICS          // light playing under water
 {float2 q=at/float2(74.,46.)/lerp(.7,1.5,z.r);q+=.5*(vn2(q*.6+t*.11)-.5);float a=vn(q+float2(t*.30,t*.10)),b=vn(q*1.3-float2(t*.24,-t*.15)+5.),d=vn(q*.21+t*.05);float k=pow(saturate(1.-abs(a-b)*2.7),4.)*smoothstep(.30,.65,d);c+=c*k*CAUSTICS*1.1*(1.-m.g)*(1.-m.b)*smoothstep(.08,.45,z.r)*smoothstep(.10,.45,lum(c));}
#endif
#ifdef OVER
 c=OVER(c,at,m,z);
#endif
 return saturate(GRADE(c));}
