// Neon Rain: an invented megacity from a high window. Real 3D traffic, air lanes, humming signs, drifting mist, rain at true distances.
#include "cam.hlsl"
#define LOW 3
static const float3 FOG=float3(.024,.050,.070);
static const float HZ=34.,HX=170.,HY=350.,HR=110.;            // the raised road, as built in city.py
// The engine clock wraps at 7200 s. Every speed is nudged so that a whole number of cycles fits, so nothing jumps there.
static const float2 BA=float2(840.,1330.);   // screen rows that the first path can touch
#define W(w) (round((w)*1145.9156)/1145.9156)
#define VK(k) (max(1.,round((k)*112.5))/112.5)
float wrapI(float i,float n){return i-n*floor(i/n);}
float win2(float seed,float period,float on){float n=round(7200./period),x=t*n/7200.+h11(seed)*7.;float i=floor(x),f=frac(x)*7200./n;return lerp(step(h11(seed*3.1+wrapI(i-1.,n)),on),step(h11(seed*3.1+wrapI(i,n)),on),smoothstep(0.,.5,f));}
float3 dirOf(float2 p){return CX*((p.x-PC.x)/FP)+CZ+float3(0,0,(PC.y-p.y)/FP);}   // one unit deep: CP + dir * depth = world
float3 prj(float3 w){float3 d=w-CP;float z=dot(d.xy,CZ.xy);return float3(PC.x+FP*dot(d.xy,CX.xy)/z,PC.y-FP*d.z/z,z);}
// mist hanging between the towers at one distance: each sheet slides at its own speed
float sheet(float2 p,float Z,float v,float sd,float t){float X=(p.x-PC.x)/FP*Z,h=CP.z+(PC.y-p.y)/FP*Z;float n=fbm(float2((X-v*t)/95.+sd,h/42.+sd-t*.006),4);float g=vn(float2((X-v*t*.6)/260.+sd*3.,h/150.+3.));return smoothstep(.42,.80,n*.75+g*.38)*exp(-max(h,0.)/150.)*smoothstep(-45.,10.,h);}
float4 low0(float2 p,float t){float3 d=dirOf(p);float c=0;if(d.z>-.02){float2 q=d.xy/(d.z+.20);float w=fbm(q*1.6+float2(t*.004,-t*.002),3);c=smoothstep(.30,.78,fbm(q*2.1+w*1.4+float2(t*.011,t*.004),5));}
 return float4(sheet(p,300.,2.2,1.,t),sheet(p,560.,-2.8,4.,t),sheet(p,1050.,4.5,8.,t),c);}
float4 low(float2 p){float4 a=low0(p,t);[branch]if(t>7170.)a=lerp(a,low0(p,t-7200.),smoothstep(7170.,7199.5,t));return a;}   // cloud and mist fade over to their start
// headlights and tail lights of one direction of flow. u = metres along the flow, l = metres across from the first lane's middle
// (pw, pu = size of a pixel across and along the lane; fa = 1 when the lane runs straight at us, 0 when it crosses the view)
void lane(float u,float l,float lanes,float lw,float v,float gap,float sd,out float x,out float f,out float3 h,out float edge){
 float k=floor(l/lw+.5);x=l-k*lw;h=float3(0,0,1);f=0;edge=0;if(k<0.||k>=lanes)return;float N=round(v*(1.+.10*k)*7200./gap);float a=u-N*gap/7200.*t+h11(k*7.3+sd)*900.;float i=floor(a/gap);h=h33(float2(wrapI(i,N),k*13.+sd));
 f=a-(i+.5)*gap;edge=smoothstep(0.,2.6,gap*.5-abs(f))*smoothstep(lw*.5,lw*.5-.75,abs(x));f-=(h.x-.5)*(gap-9.);}                        // f: 0 = middle of the car, + = its front
float3 cars(float u,float l,float lanes,float lw,float v,float gap,float face,float pw,float pu,float refl,float sd){
 float x,f,ed;float3 h;lane(u,l,lanes,lw,v,gap,sd,x,f,h,ed);if(h.z>.52)return 0;float fa=face*face;
 float e=face>0.?f-2.1:f+2.1;float rw=max(.17,pw*.75)*(1.+refl*2.5*(1.-fa)),ru=max(.22,pu*.75)*(1.+refl*7.*fa);float n=min(1.,.17/max(.17,pw*.75))*min(1.,.5/ru*(1.+refl*5.*fa));
 float2 s=float2(abs(x)-.66,e);float sp=exp(-s.x*s.x/(rw*rw)-s.y*s.y/(ru*ru));float gl=exp(-x*x/1.9-e*e/(1.6+ru*ru));
 float3 col=face>0.?lerp(float3(1.,.86,.66),float3(.78,.90,1.),step(.6,h.y)):float3(1.,.045,.02);
 float3 r=col*(sp*(face>0.?20.:13.)*n+gl*ed*(face>0.?.26:.20));
 if(face>0.&&refl<.1){float b=f-6.5;r+=col*.07*ed*exp(-x*x/1.8-b*b/16.);}               // its beam on the wet road
 return r*(1.-refl*.62);}
// a dark car body, so that near cars are cars and not only dots
float body(float u,float l,float lanes,float lw,float v,float gap,float sd){float x,f,ed;float3 h;lane(u,l,lanes,lw,v,gap,sd,x,f,h,ed);if(h.z>.52)return 0;return smoothstep(.25,-.1,length(max(abs(float2(x,f))-float2(.55,1.8),0.))-.3);}
// where a point lies on the raised road: metres along, metres to the right of travel; the local direction of travel
bool deck(float2 w,out float s,out float l,out float2 dr){float L1=2600.-HY-HR;s=0;l=99;dr=float2(0,-1);float2 c=float2(HX+HR,HY+HR);
 if(w.y>c.y){if(w.x>c.x)return false;s=2600.-w.y;l=HX-w.x;}
 else if(w.x>c.x){s=L1+HR*1.5707963+w.x-c.x;l=HY-w.y;dr=float2(1,0);}
 else{float2 q=c-w;float a=atan2(q.y,q.x);s=L1+a*HR;l=length(q)-HR;dr=float2(sin(a),-cos(a));}return abs(l)<15.;}
// two flight paths, in metres flown: over the raised road from the right, round its bend and away; and down the avenue, round our corner and off to the right
void pathA(float s,out float2 w,out float2 v){if(s<460.){w=float2(740.-s,350.);v=float2(-1,0);}else if(s<632.8){float a=(s-460.)/110.;w=float2(280.-110.*sin(a),460.-110.*cos(a));v=float2(-cos(a),sin(a));}else{w=float2(170.,s-172.8);v=float2(0,1);}}
void pathB(float s,out float2 w,out float2 v){if(s<1010.){w=float2(-9.,1300.-s);v=float2(0,-1);}else if(s<1104.2){float a=(s-1010.)/60.;w=float2(51.-60.*cos(a),290.-60.*sin(a));v=float2(sin(a),-cos(a));}else{w=float2(s-1053.2,230.);v=float2(1,0);}}
// one flying vehicle: position, heading along the screen (+1 right), size in metres
void craft(inout float3 c,float2 p,float z,float3 w,float2 vel,float sz,float sd,float3 am,float vi){
 float3 q=prj(w);if(q.z<20.||z<q.z)return;float2 d=p-q.xy;float k=FP/q.z;if(dot(d,d)>k*k*sz*sz*30.+900.)return;
 float f=vi*exp(-max(q.z-150.,0.)/1100.);float dx=dot(vel,CX.xy),toward=-dot(vel,CZ.xy);float s=dx<0.?-1.:1.;float ln=lerp(.45,1.,abs(dx));   // seen from the side or end on
 float2 e=d/(k*sz);e.x*=s;e.x/=ln;e.y=-e.y;
 float tp=.25*smoothstep(-1.02,-.72,e.x)*(1.-.80*smoothstep(.30,1.,e.x))+.11*exp(-pow((e.x+.05)/.46,4.)),bt=-.15+.07*smoothstep(.5,1.,abs(e.x));float aa=1./(k*sz);
 float hd=max(max(e.y-tp,bt-e.y),abs(e.x)-1.);float m=smoothstep(aa*.7,-aa*.7,hd);
 float3 bc=float3(.004,.006,.009)+am*.10+(FOG*1.6+am*.5)*smoothstep(-.10,0.,e.y-tp);                                                         // dark hull, wet rim light on top
 bc+=float3(.035,.13,.15)*smoothstep(.19,.23,e.y)*smoothstep(.46,.38,abs(e.x+.05))*smoothstep(-.02,-.05,e.y-tp);bc+=float3(1.,.42,.10)*.5*smoothstep(aa+.012,0.,abs(e.y+.02))*step(abs(e.x+.1),.55);   // cabin glass, side strip
 c=lerp(c,lerp(FOG,bc,sqrt(f)),m*vi);
 float px=max(1.,.05*k*sz);float2 a=float2(s*.93*ln,.02)*k*sz,b=float2(-a.x,-.03*k*sz);float2 da=d-a,db=d-b;float hl=toward>0.?1.:.45,tl=toward>0.?.45:1.;float rr=1.6*px*px;
 c+=f*(float3(.85,.94,1.)*hl*(5.*exp(-dot(da,da)/rr)+.32*exp(-dot(da,da)/(rr*26.)))+float3(1.,.05,.03)*tl*(4.*exp(-dot(db,db)/rr)+.28*exp(-dot(db,db)/(rr*26.))));
 float2 u=d-float2(0,.19*k*sz);c+=f*float3(.05,.75,.80)*.5*exp(-u.x*u.x/(k*k*sz*sz*.18*ln*ln)-u.y*u.y/(px*px*3.));                             // lift glow under the hull
 float bl=smoothstep(.93,.99,sin(t*W(4.1)+sd*9.));float2 g=d+float2(0,.42*k*sz);c+=f*bl*float3(1.,.95,.9)*3.*exp(-dot(g,g)/(rr*.8));}
// the big screen: slow glass jellyfish over deep water
float jelly(float2 q,float ph,out float glow){float pu=sin(t*W(.9)+ph);float w=1.+.10*pu;q.x/=w;q.y*=1.+.08*pu;float r=length(q*float2(1.,1.25));float bell=smoothstep(.235,.215,r)*step(-.02,q.y);float rim=exp(-pow((r-.215)/.014,2.))*step(-.03,q.y);
 float rib=.5+.5*cos(atan2(q.x,q.y+.05)*13.);glow=exp(-r*r*14.);float a=bell*(.20+.35*rib*smoothstep(.0,.2,r))+rim*1.2+exp(-pow((q.y+.012+.012*cos(q.x*70.))/.010,2.))*smoothstep(.20,.17,abs(q.x));
 if(q.y<0.&&q.y>-.75){float y=-q.y;float fd=exp(-y*3.4);[loop]for(int i=0;i<6;i++){float b=(i-2.5)*.062;float x=b*(1.-.35*y)+.05*sin(y*9.-t*W(1.3)+i*1.7+ph)*y*2.2+.012*sin(y*31.-t*W(2.1)+i);float wd=(i==2||i==3)?.013:.0045;a+=exp(-pow((q.x-x)/(wd*(1.+y)),2.))*fd*((i==2||i==3)?.75:.9);}}
 return a;}
float3 screenArt(float2 uv){float asp=(SCR.w-SCR.z)/(SCR.y-SCR.x);float2 q=float2(uv.x-.5,(uv.y-.5)*asp);
 float3 c=lerp(float3(.004,.010,.050),float3(.008,.10,.17),smoothstep(-.2,1.1,uv.y+.10*sin(q.x*5.+t*W(.21))));
 float ry=vn(float2(q.x*5.+q.y*1.7+3.,t*VK(.10)))*vn(float2(q.x*13.+q.y*3.9,t*VK(.16)+9.));c+=float3(.05,.42,.46)*ry*smoothstep(.1,1.,uv.y)*.8;
 float g;float2 o=q-float2(.05*sin(t*W(.23))+.02,.30+.09*sin(t*W(.31)));float j=jelly(o,0.,g);c+=lerp(float3(1.,.16,.52),float3(.35,.30,1.),saturate(-o.y*1.8+.2))*j*1.25+float3(.75,.10,.42)*g*.34;
 o=(q-float2(-.24+.04*sin(t*W(.19)+2.),-.42+.10*sin(t*W(.27)+1.)))*2.3;j=jelly(o,2.1,g);c+=float3(.10,.85,.90)*j*.75+float3(.05,.4,.45)*g*.15;
 o=(q-float2(.29+.03*sin(t*W(.17)+4.),-.08+.12*sin(t*W(.22)+3.)))*3.4;j=jelly(o,4.4,g);c+=float3(1.,.55,.20)*j*.6+float3(.5,.2,.05)*g*.12;
 float2 mq=float2(q.x*9.+.5*sin(t*W(.2)+q.y*3.),q.y*9.-t*.22);float2 mi=floor(mq);mi.y=wrapI(mi.y,1584.);float3 mh=h33(mi);c+=float3(.5,.9,1.)*step(mh.z,.35)*exp(-dot(frac(mq)-.2-.6*mh.xy,frac(mq)-.2-.6*mh.xy)*260.)*.8;
 float2 fr=min(uv,1.-uv)*float2(1.,asp);c*=smoothstep(0.,.012,min(fr.x,fr.y));return c;}
// falling rain at one distance: long thin lines, slanted by the wind
float rain(float2 p,float cw,float len,float v,float wd,float dens,float sd){p.x+=p.y*.105+3.*sin(t*W(.13)+sd);float i=floor(p.x/cw);float3 h=h33(float2(i,sd));float N=round(v*(.85+.3*h.x)*7200./(len*3.2));float y=p.y/(len*3.2)-t*N/7200.+h.y*37.;float j=wrapI(floor(y),N);float3 g=h33(float2(i+sd*3.,j));if(g.z>dens)return 0;float f=frac(y)*3.2;float x=(frac(p.x/cw)-.5)*cw-(g.x-.5)*(cw-wd*3.);return exp(-x*x/(wd*wd))*smoothstep(0.,.75,f)*smoothstep(1.,.92,f)*(.5+.5*g.y);}
float3 scene(float2 p){
 float z=tex(T4,p).r;float3 d=dirOf(p);float3 w=CP+d*z;float m3=floor(T3.SampleLevel(SP,p/REF,0).r*255.+.5);float sky=m3<127.5?m3/127.:0.;float2 q=p;
 float street=(w.z<.5&&z<5e4)?1.:0.;float road=street;if(abs(w.z-HZ)<.5&&z<1400.){float s,l;float2 dr;if(deck(w.xy,s,l,dr)&&abs(l)<14.)road=1.;}
 if(road>.5){float2 n=ripple(w.xy,2.2,.266667)+.6*ripple(w.xy+7.,.8,.533333);q=p+n*float2(520.,1900.)/max(z,120.);if(abs(tex(T4,q).r-z)>z*.12)q=p;}   // wet road shimmers
 float2 qb=lerp(p,q,.22);
 float4 L=tex(LO,p);float3 glow=tex(T7,p).rgb;
 // steady light, windows (some change), signs that hum
 float3 c=tex(T0,qb).rgb;
 float3 win=tex(T1,q).rgb;float id=m3;
 float mist=1.-exp(-max(z-190.,0.)/880.*(.55+.75*exp(-(85.+.5*clamp(w.z,0.,500.))/110.)));float3 dark=max(win*.09,min(win,glow*.45*mist));                 // a window with its light out still has the mist in front of it
 float2 qa=max(abs(p-float2(2010,640))-float2(530,95),0.),qd=max(abs(p-float2(2040,1400))-float2(250,50),0.);float quiet=max(1.-smoothstep(20.,190.,length(qa)),.7*(1.-smoothstep(10.,130.,length(qd))));   // fewer rooms are lit behind the clock and the dock
 if(id>127.5){float on=id>244.?(.45+.75*vn(float2(t*VK(2.3),id*3.7))*vn(float2(t*VK(.7),id*1.3+9.))*2.):win2(id,70.+90.*h11(id*1.9),.62);win=id>244.?win*lerp(1.,float3(.45,.75,1.25),.8)*on:lerp(dark,win,on);}
 win=lerp(win,dark,quiet*((id>127.5&&h11(id*5.3)>.42)?.88:.40));c+=win;
 float hum=1.+.07*(2.*vn(float2(t*VK(2.1)+p.y/420.,p.x/150.))-1.);hum*=(1.+.02*sin(t*W(9.)))*(1.-.25*quiet);
 if(abs(p.x-2705.)<110.&&abs(p.y-675.)<140.){float k=(419.9-CP.y)/d.y;float2 P=(CP+d*k).xz-float2(624.4,226.);float a=atan2(P.y,P.x);hum*=lerp(1.,.50+1.6*pow(.5+.5*cos(a+t*W(.55)),5.),smoothstep(7.,3.,abs(length(P)-35.))*step(k-5.,z));}   // a light runs slowly round the ring
 c+=tex(T2,q).rgb*hum;
 // the faulty sign
 float2 fu=(p-FAULTC.xy)/(FAULTC.zw-FAULTC.xy);
 if(all(fu>0.)&&all(fu<1.)){float k=floor(t/40.),s0=t-k*40.-4.-h11(k*3.7)*26.;float st=(s0>0.&&s0<1.5)?smoothstep(.40,.62,vn(float2(t*VK(17.),3.)))*.95+.05:1.;st*=.93+.07*vn(float2(t*VK(11.),8.));c+=T5.SampleLevel(S,fu,0).rgb*st;}
 // the big screen and the light it throws
 float2 su=(p-SCREENC.xy)/(SCREENC.zw-SCREENC.xy);
 if(all(su>0.)&&all(su<1.)){c+=T6.SampleLevel(S,su,0).rgb*(1.+.14*sin(t*W(.37))+.05*sin(t*W(1.3)));float k=(SCRY-CP.y)/d.y;float3 P=CP+d*k;float2 uv=float2((P.x-SCR.x)/(SCR.y-SCR.x),(P.z-SCR.z)/(SCR.w-SCR.z));if(all(uv>0.)&&all(uv<1.)&&z>k-3.)c+=screenArt(uv)*1.05;}
 // traffic on the avenue: towards us on the left, away on the right
 if(d.z<-.02){float3 T=0;
  [unroll]for(int r=0;r<2;r++){float k=(CP.z-(r?-.7:.7))/-d.z;float3 P=CP+d*k;if(k<z*1.012+3.&&k<2400.&&abs(P.x)<19.&&(r==0||street>.5)){float pw=k/FP,pu=pw*k/CP.z;float f=exp(-max(k-190.,0.)/1000.);
    if(P.x<0.)T+=f*cars(-P.y,-P.x-2.1,5.,3.6,9.,25.,1.,pw,pu,r,3.);else T+=f*cars(P.y,P.x-2.1,5.,3.6,8.,23.,-1.,pw,pu,r,8.);
    if(r==0&&k<700.)c=lerp(c,.004+glow*.16,.88*(P.x<0.?body(-P.y,-P.x-2.1,5.,3.6,9.,25.,3.):body(P.y,P.x-2.1,5.,3.6,8.,23.,8.)));}
   // and on the raised road
   k=(CP.z-HZ-(r?-.7:.7))/-d.z;P=CP+d*k;float s,l;float2 dr;if(k<z*1.012+3.&&k<2000.&&(r==0||abs(w.z-HZ)<.7)&&deck(P.xy,s,l,dr)){float2 vw=normalize(P.xy-CP.xy);float fa=-dot(dr,vw);float pw=k/FP,pg=pw*k/(CP.z-HZ),pu=lerp(pw,pg,abs(fa)),pl=lerp(pg,pw,abs(fa));float f=exp(-max(k-190.,0.)/1100.);
    if(l>0.)T+=f*cars(s,l-2.4,4.,3.4,11.,27.,fa,pl,pu,r*.6,21.);else T+=f*cars(-s,-l-2.4,4.,3.4,10.,24.,-fa,pl,pu,r*.6,34.);
    if(r==0&&k<800.)c=lerp(c,.006+glow*.22,.75*(l>0.?body(s,l-2.4,4.,3.4,11.,27.,21.):body(-s,-l-2.4,4.,3.4,10.,24.,34.)));}}
  c+=T;}
 // sky: low cloud lit by the city
 if(sky>.004){float up=saturate(d.z*1.5);float3 under=lerp(float3(.030,.052,.064),float3(.050,.027,.052),smoothstep(.35,.75,vn(d.xy/(d.z+.3)*1.3+t*VK(.003))));c+=sky*(lerp(FOG*1.5,lerp(float3(.004,.009,.017),under,L.w*(1.-.5*up)),smoothstep(-.02,.30,d.z))+glow*.30);}
 // beacons
 [loop]for(int i=0;i<NB;i++){float3 b=prj(BC[i]);float2 e=p-b.xy;float r=dot(e,e);if(r<2600.&&z>b.z-4.){float a=pow(saturate(.5+.5*sin(t*W(1.5+.5*h11(i*3.1))+i*2.4)),6.);c+=float3(1.,.05,.03)*a*exp(-b.z/1600.)*(7.*exp(-r/3.2)+.40*exp(-r/110.)+.07*exp(-r/600.));}}
 // air lanes: far streams between the towers, and a few near ones
 [loop]for(int n=0;n<16;n++){
  if(n==0&&(p.x<1150.||p.y<BA.x||p.y>BA.y))n=6;if(n==6&&abs(p.y-720.)>95.)n=11;if(n==11&&(p.x<740.||p.y<830.||p.y>1330.))n=14;if(n==14&&(p.x<600.||p.y<940.||p.y>1400.))break;   // skip paths that never pass here
  float3 h=h33(float2(n,5.));float3 W;float2 V;float sz=7.5,vi=1.;
  if(n<6){float s=frac(n/6.+t*40./7200.+h.x*.05);pathA(s*1600.,W.xy,V);W.z=78.+h.z*22.;vi=smoothstep(1.,.96,s);}
  else if(n<11){float x=frac((n-6)/5.+t*29./7200.+h.x*.08);W=float3(1150.-x*1500.,640.+h.y*10.,205.+h.z*12.);V=float2(-1,0);}
  else if(n<14){float s=frac((n-11)/3.+t*47./7200.+h.x*.1);pathB(s*1593.,W.xy,V);W.x+=h.y*4.;W.z=105.+h.z*15.;vi=smoothstep(0.,.05,s);}
  else{float x=frac((n-14)/2.+t*52./7200.+.2*h.x);W=float3(-160.+x*880.,n==14?292.:318.,n==14?118.:92.);W.z+=2.*sin(t*W(.4)+n);V=float2(1,0);sz=11.;}
  craft(c,p,z,W,V,sz,h.x*7.,glow,vi);}
 // mist between the towers, lit by whatever glows near it
 float3 fc=glow*.85+FOG*.75;float3 fa=saturate(L.xyz*float3(.34,.42,.50)*smoothstep(float3(280.,520.,980.),float3(420.,700.,1300.),z)*(1.-sky*float3(.6,.5,.3)));
 c=lerp(c,fc,fa.z);c=lerp(c,fc,fa.y);c=lerp(c,fc,fa.x);
 // rain outside, far to near
 float3 rl=.020+glow*.55+.05*c;
 c+=rl*(rain(p,9.,34.,430.,.75,.55,1.)*.55*step(420.,z)+rain(p+50.,17.,62.,640.,.95,.5,2.)*.75*step(180.,z)+rain(p+20.,46.,130.,930.,1.35,.42,3.)*.9+rain(p,150.,250.,1350.,2.3,.30,4.)*.55);
 c+=glow*.05;
 return film(c*1.5,p);}
