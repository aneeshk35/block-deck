// Skylands at golden hour: a live sea of block clouds with real depth, two waterfalls, swaying vines, birds, drifting light.
#include "cam.hlsl"
#define LOW 3
static const float3 SC=float3(7.4,3.4,1.35)*.86;
// everything periodic closes after 7200 s, when the engine clock starts again: NQ = noise speed, WQ = sine speed, both moved to the nearest fitting value
#define NQ(v) (round((v)*112.5)/112.5)
#define WQ(f) (round((f)*1145.9156)/1145.9156)
float gust2(){return sin(t*WQ(.19))*2.1+sin(t*WQ(.083)+1.)*4.7;}
float fb2(float2 p){return .6667*vn(p)+.3333*vn(p*2.+float2(17.3,41.7));} // tiles every 64 cells
float fb3(float2 p){return .5714*vn(p)+.2857*vn(p*2.+float2(17.3,41.7))+.1429*vn(p*4.+float2(33.1,5.9));}
static const float DT=42.; // highest a deck cloud can reach
// ---------- sky, the same formula the renderer used, so clouds melt into it
float az01(float3 d){return dot(normalize(float3(SUN.x,0,SUN.z)),normalize(float3(d.x,1e-4,d.z)))*.5+.5;}
float3 haze(float3 d){float a=az01(d);return .86*lerp(float3(.55,.38,.52),float3(1.7,.72,.24),a*a*a);}
float3 skyc(float3 d){float a=az01(d),y=max(d.y,0.),m=max(dot(d,SUN),0.);float3 lo=lerp(float3(.55,.38,.52),float3(1.7,.72,.24),a*a*a),mi=lerp(float3(.20,.30,.64),float3(.88,.48,.42),a*a);
 float3 c=lerp(lo,mi,smoothstep(0.,.25,y));c=lerp(c,float3(.045,.12,.42),smoothstep(.14,.7,y));c=c*.86+SC*(.05*pow(m,18.)+.10*pow(m,140.));return c;}
float3 disc(float3 d){float3 u=normalize(cross(SUN,float3(0,1,0))),v=cross(u,SUN);float k=max(dot(d,SUN),.01);float2 q=float2(dot(d,u),dot(d,v))/k;float e=.0405-max(abs(q.x),abs(q.y));return SC*1.15*saturate(e*1100.+.5)*step(.5,k);}
static float NEAR=0.; // clouds are known to be at least this far away here (from the low picture)
// ---------- cloud sea: columns of cloud whose tops rise and sink slowly while everything drifts
static const float CS=7.; // blocks per cloud cube
float2 deckMove(){return float2(t*(7168./7200.)+.22*gust2(),0.);}
float deckH(float2 g){float2 m=vn2(g*.375+float2(17.3,7.+t/112.5));float n=.6667*vn(g*.125+float2(0,t/112.5))+.3333*m.x,k=floor(m.y*4.6)/3.;float v=n+.16*(k-.5);return 12.+smoothstep(.36,.47,v)*8.5+smoothstep(.50,.60,v)*9.5+smoothstep(.62,.72,v)*8.+k*3.;}
struct CH{float d;float3 n;float3 p;float h;float2 g;};
bool deck(float3 o,float3 d,float tm,out CH r){r=(CH)0;if(d.y>-.012)return false;float t0=max((DT-o.y)/d.y,NEAR);float y0=o.y+d.y*t0;if(t0>tm)return false;
 float2 mv=deckMove(),q=(o.xz-mv+d.xz*t0)/CS,dv=d.xz/CS;float2 g=floor(q),st=sign(dv),iv=1./max(abs(dv),1e-5);float2 nx=(st*(g-q)+step(0.,st))*iv;float a=0.;float3 n=float3(0,1,0);
 [loop]for(int i=0;i<70;i++){float b=min(nx.x,nx.y),h=deckH(g);float ya=y0+d.y*a;
  if(ya<h&&i>0||ya+d.y*(b-a)<h){float k=a;if(ya>=h){k=a+(h-ya)/d.y;n=float3(0,1,0);}r.d=t0+k;if(r.d>tm)return false;r.n=n;r.p=o+d*r.d;r.h=h;r.g=g;return true;}
  if(t0+b>tm||t0+b>1050.)return false;a=b;if(nx.x<nx.y){g.x+=st.x;nx.x+=iv.x;n=float3(-st.x,0,0);}else{g.y+=st.y;nx.y+=iv.y;n=float3(0,0,-st.y);}}
 return false;}
// shadows the islands throw over the cloud tops: how far a sun ray from here passes from each island's body
float isleSh(float3 p){static const float4 I[5]={float4(118,50,126,31),float4(44,50,148,15),float4(226,46,60,15),float4(166,45,168,9),float4(38,42,173,8)};static const float V[5]={1.6,1.2,1.3,1.2,1.2};float s=1.;
 [unroll]for(int i=0;i<5;i++){float3 k=float3(1,V[i],1),q=(I[i].xyz-p)*k,u=normalize(SUN*k);float b=dot(q,u);float m=length(q-u*max(b,0.))/I[i].w;s=min(s,lerp(1.,smoothstep(.72,1.12,m),smoothstep(-.2,.3,b/I[i].w)));}return s;}
float3 deckCol(CH r,float3 rd){
 float2 f=(r.p.xz-deckMove())/CS-r.g;float a=az01(rd);float3 lit=lerp(float3(.80,.43,.40),float3(1.38,.66,.28),a*a),shd=lerp(float3(.17,.15,.38),float3(.33,.18,.31),a*a);
 // light reaching this spot: walk towards the sun over the neighbouring tops
 float2 sd=normalize(SUN.xz);float up=SUN.y/length(SUN.xz)*CS;float2 q=r.g+f;float y=min(r.p.y,r.h)+.4,vis=1.;
 float far=smoothstep(230.,310.,r.d);[branch]if(far<1.)[unroll]for(int i=1;i<5;i++){float hh=deckH(floor(q+sd*(i*.8)));vis=min(vis,1.-saturate((hh-y-up*i*.8)*.45+.15));}
 vis=lerp(vis,.72,far)*isleSh(r.p);float3 c;
 if(r.n.y>.5){float e=0.;float4 nb=0;[branch]if(far<1.)nb=(1.-far)*(float4(deckH(r.g+float2(1,0)),deckH(r.g-float2(1,0)),deckH(r.g+float2(0,1)),deckH(r.g-float2(0,1)))-r.h);float4 ed=float4(1.-f.x,f.x,1.-f.y,f.y);
  float4 oc=saturate(nb*.3)*exp(-ed*4.5);e=max(max(oc.x,oc.y),max(oc.z,oc.w));float4 rm=saturate(-nb*.3)*exp(-ed*9.);float rim=max(max(rm.x,rm.y),max(rm.z,rm.w));
  c=lerp(shd*1.18,lit,.10+.90*vis)*(1.-.34*e)+lit*rim*.30*vis;}
 else{float k=saturate((r.h-r.p.y)/9.);float s=saturate(dot(r.n,float3(sd.x,0,sd.y)));c=lerp(shd*1.25,shd*.86,k)*(abs(r.n.x)>.5?1.06:.94);c+=lit*(.55*exp(-k*6.)*(.35+.65*vis)+.6*s*vis)*(.35+.65*a);}
 return c*.80;}
float2 hi1(){return float2(t*(10752./7200.)+.4*gust2(),0.);}
// ---------- flat block clouds in slabs, seen from any side
bool slab(float3 o,float3 d,float tm,float y0,float th,float cs,float2 mv,float cut,float sd,out CH r,out float thick){r=(CH)0;thick=0.;if(abs(d.y)<.004)return false;float ta=(y0-o.y)/d.y,tb=(y0+th-o.y)/d.y;float t0=max(min(ta,tb),NEAR),t1=min(max(ta,tb),tm);if(t0>=t1||t0>1600.)return false;
 float2 q=(o.xz-mv+d.xz*t0)/cs,dv=d.xz/cs;float2 g=floor(q),st=sign(dv),iv=1./max(abs(dv),1e-5);float2 nx=(st*(g-q)+step(0.,st))*iv;float a=0.;float3 n=float3(0,-sign(d.y),0);bool hit=false;
 [loop]for(int i=0;i<18;i++){float b=min(nx.x,nx.y);bool in1=fb2(g*.25+sd)>cut;if(in1){if(!hit){hit=true;r.d=t0+a;r.n=n;r.p=o+d*r.d;r.g=g;}thick+=min(t0+b,t1)-t0-a;}else if(hit)break;
  if(t0+b>=t1)break;a=b;if(nx.x<nx.y){g.x+=st.x;nx.x+=iv.x;n=float3(-st.x,0,0);}else{g.y+=st.y;nx.y+=iv.y;n=float3(0,0,-st.y);}}
 return hit;}
float3 slabCol(CH r,float3 rd,float y0,float th,float thick){float a=az01(rd),m=max(dot(rd,SUN),0.);float3 lit=lerp(float3(1.15,.68,.64),float3(2.2,1.15,.60),a*a),shd=lerp(float3(.26,.23,.50),float3(.62,.33,.36),a*a);float k=saturate((r.p.y-y0)/th);
 float3 c=r.n.y<-.5?shd:r.n.y>.5?lit:lerp(shd*1.12,lit,.25+.45*k)*(abs(r.n.x)>.5?1.05:.95);return .80*c+SC*.16*pow(m,24.)*exp(-thick*.05);}
// nearest visible cloud along a ray: rgb colour, a cover. CD = distance of the solid sea along that ray
static float CD=1e5,HD=0.;
float4 clouds(float3 rd,float tm){
 float4 o=0;CH r;float th;CD=1e5;HD=2000.;
 if(rd.y>0.){if(slab(CP,rd,tm,148.,6.,14.,hi1(),.625,3.,r,th)){HD=min(HD,r.d);float f=exp(-r.d/900.);o=float4(lerp(skyc(rd),slabCol(r,rd,148.,6.,th),f),.86*smoothstep(.05,.6,f));}
  if(o.a<.05&&slab(CP,rd,tm,215.,5.,20.,float2(t*(15360./7200.)+500.,0),.64,29.,r,th)){HD=min(HD,r.d);float f=exp(-r.d/1100.);o=float4(lerp(skyc(rd),slabCol(r,rd,215.,5.,th),f),.62*smoothstep(.08,.6,f));}}
 else if(rd.y<=0.){float3 c=skyc(rd);bool h=deck(CP,rd,tm,r);if(h){CD=r.d;HD=min(HD,r.d);c=lerp(c,deckCol(r,rd),exp(-r.d*r.d/(520.*520.)));}if(h||tm>599.){o.rgb=lerp(c,o.rgb,o.a);o.a=1.;}}
 return o;}
float4 low(float2 p){float4 c=clouds(ray(p),4000.);return float4(c.rgb*c.a+skyc(ray(p))*(1.-c.a),HD);}
// the low picture tells where cloud edges are; only those pixels take two samples, or four where the two disagree
float4 cloudsAA(float2 p,float tm){float4 a=tex(LO,p);float3 b=0,dg[2]={-2.*a.rgb,-2.*a.rgb};float nr=a.a,fr=a.a;[unroll]for(int i=0;i<4;i++){float4 q=tex(LO,p+float2((i&1)*2-1,(i&2)-1)*2.8);dg[i==0||i==3?0:1]+=q.rgb;b=max(b,abs(q.rgb-a.rgb));nr=min(nr,q.a);fr=max(fr,q.a);}NEAR=max(nr*.97-3.,0.);
 CD=1e5;if(NEAR>tm)return 0;float bm=max(b.x,max(b.y,b.z));float3 rd=ray(p),bb=max(abs(dg[0]),abs(dg[1]));float cv=max(bb.x,max(bb.y,bb.z));
 if(tm>3999.&&(bm<.0035+.004*a.g||bm<.022&&cv<.0022+.002*a.g)&&fr-nr<.05*nr&&dot(rd,SUN)<.998){if(rd.y<0.)CD=a.a;return float4(a.rgb,1.);} // smooth here: the low picture is already exact
 if(bm<.03)return clouds(rd,tm);
 float4 s=0;float cd=1e5;static const float2 O[4]={float2(-.125,-.375),float2(.125,.375),float2(.375,-.125),float2(-.375,.125)};float3 f=0;int k=0;[loop]for(;k<4;k++){float4 c=clouds(ray(p+O[k]),tm);c.rgb*=c.a;s+=c;cd=min(cd,CD);if(k==0)f=c.rgb;else if(k==1){float3 e=abs(c.rgb-f);if(max(e.x,max(e.y,e.z))<.05){k++;break;}}}CD=cd;s/=k;s.rgb/=max(s.a,1e-4);return s;}
// ---------- falling water: u = position across (blocks, 0 = middle), s = blocks fallen, hw = half width at the lip
float4 water(float u,float s,float hw,float len,float sd){
 if(s<0.||s>len)return 0;const float g=4.5,v0=3.2;float w=hw+.02*s+.0009*s*s;if(abs(u)>w+.6)return 0;
 float tf=(sqrt(v0*v0+2.*g*s)-v0)/g,ph=tf-t;float x=floor(u*8.)/8.; // block-pixel columns
 float n=vn(float2(x*5.+sd,ph*3.2+h11(x*8.+91.)*.8)),m=vn(float2(x*2.1+sd+9.,ph*NQ(1.4))),f=vn(float2(x*8.+sd+3.,ph*8.));
 float br=s/len;float foam=smoothstep(.42,.80,n*.6+f*.25+m*.3+br*.22);
 float3 c=lerp(float3(.15,.32,.50),float3(1.08,.95,.92),foam*.8+.1);c+=float3(.55,.30,.14)*foam*foam*.6;c=lerp(c,float3(.98,.80,.80),br*.55);
 float a=lerp(.84,.99,foam)*smoothstep(w+.06,w-.06,abs(u)+(.45*br+.08)*(vn(float2(ph*4.+sd,7.+sign(u)*3.))-.3));
 a*=smoothstep(0.,.35,n*.55+m*.45+.62-1.25*smoothstep(.45,1.,br));return float4(c,a*smoothstep(0.,.25,s));}
// where a fall meets the clouds: the tops around that spot, blended so the foot glides as they pass
float foot(float2 w){float2 q=(w-deckMove())/CS-.5,g=floor(q),f=smoothstep(.3,.7,q-g);return lerp(lerp(deckH(g),deckH(g+float2(1,0)),f.x),lerp(deckH(g+float2(0,1)),deckH(g+1.),f.x),f.y);}
// soft spray around the foot of a fall. o = foot (pixels), z = pixels per block
float mist(float2 p,float2 o,float z,float sd){float2 q=(p-o)/z;float r=q.x*q.x/60.+(q.y-1.)*(q.y-1.)/(q.y<0.?75.:22.);if(r>3.)return 0.;float n=fb3(float2(q.x*.30,q.y*.30+t*.32)+sd)*.6+fb2(float2(q.x*.7+t*NQ(.10),q.y*.6+t*NQ(.7))+sd*2.)*.4;return saturate(1.5*exp(-r*1.6)*saturate(3.-r)*smoothstep(.12,.66,n+.22*exp(-r*2.)));}
float bird(float2 p,float ph,float s){float f=sin(t*WQ(7.5)+ph)*(.4+.6*smoothstep(-.2,.5,sin(t*WQ(.7)+ph*2.)));p/=s;float x=abs(p.x);if(x>1.4||abs(p.y)>1.4)return 0.;float y=-f*.55*x+.22*x*x*sign(f)*.6;float w=lerp(.17,.06,saturate(x));return saturate((w-abs(p.y-y))*s+.5)*saturate((1.-x)*s+.5);}
float3 scene(float2 p){
 float WR=smoothstep(0.,2.,t)*smoothstep(7200.,7198.,t); // small loose things fade out and in where the clock restarts
 // ---- leaves, vines and grass lean with the wind; what they uncover comes from the picture without leaves
 float4 m=tex(T3,p);float d=T4.SampleLevel(SP,p/REF,0).r;float3 rd=ray(p),w=CP+rd*d;float3 c=tex(T0,p).rgb;float3 lamp=tex(T1,p).rgb;float sk=m.r,lf=m.a;
 if(m.b>.004){float gust=.55+.75*vn(float2(p.x*.0016-t*.16,3.));float ph=p.x*.016+p.y*.004; /* screen based, so a leaf and the air beside it always agree */float2 of=m.b*12.*gust*float2(sin(t*WQ(.95)+ph)*.7+sin(t*WQ(1.63)+ph*1.7-p.y*.012)*.35+.25*sin(t*WQ(.31)),.22*sin(t*WQ(1.21)+ph*1.3));
  float2 q=p+of;float4 mq=tex(T3,q);float4 dg=T4.GatherRed(S,q/REF);float dq=min(min(dg.x,dg.y),min(dg.z,dg.w));
  if(m.a>.02){c=tex(T2,p).rgb;sk=m.g;lamp=0;d=m.g>.5?600.:d+10.;}
  if(mq.a>.02&&dq<d+2.){float z=mq.a/max(1.-mq.r,mq.a);c=c*(1.-mq.a)+tex(T0,q).rgb*z;lamp=lamp*(1.-mq.a)+tex(T1,q).rgb*z;sk*=1.-mq.a;lf=mq.a;d=min(d,dq);}else{lf=0.;if(sk>.5)d=600.;}
  if(sk>.98)d=600.;w=CP+rd*d;}
 // pond surface glints
 if(m.g>.5&&m.a<.01&&m.r<.01){float2 n=ripple(w.xz,.8,.35);c*=1.+n.x*.25;c+=float3(1.,.75,.5)*pow(saturate(n.x+n.y+.12),3.)*.55*WR;}
 if(sk<.98){ // shadows of the high clouds slide over the islands; leaves glitter
  float2 g=(w.xz+SUN.xz/SUN.y*(148.-w.y)-hi1())/14.;float s=smoothstep(.46,.70,fb2(g*.25+3.));c*=lerp(1.08,.80,s*(1.-sk));
  if(lf>.05){float3 k=floor(w*2.+.01);c*=1.+lf*.22*(vn(float2(k.x*.7+k.y*3.1+t*NQ(.9),k.z*.9+k.y*1.7))-.5)*2.;}
  c+=lamp*(1.+.26*(vn(float2(w.x*.09+w.z*.05,t*NQ(1.9)))-.5)+.14*(vn(float2(w.z*.11+40.,t*NQ(7.)))-.5));}
 // ---- clouds: behind the islands through the sky mask, in front of them by true distance
 float cd=1e5;
 if(sk<.98&&d<599.){float4 k=cloudsAA(p,d);k.a*=saturate((d-CD)*.45); /* rock and vines sink softly into the cloud */c=lerp(c,k.rgb,k.a);cd=CD;if(k.a>.5)sk=0.;}
 if(sk>.02){float4 k=cloudsAA(p,4000.);c+=sk*lerp(skyc(rd)+disc(rd),k.rgb,k.a);if(sk>.5)cd=CD;}
 float sd=min(d>599.?1e5:d,cd);
 // ---- birds, far away, in front of the clouds
 {float u=fmod(t+4.,240.);if(u<150.){float2 o=float2(-160.+u*24.,815.-60.*sin(u*.021)+5.*sin(u*.5));if(abs(p.x-o.x+60.)<150.&&abs(p.y-o.y)<90.){float b=0.;[loop]for(int i=0;i<7;i++){float k=(i+1)/2;float side=(i&1)?-1.:1.;float2 q=o+float2(-k*30.-6.*h11(i),side*k*13.+4.*sin(t*WQ(.6)+i));b=max(b,bird(p-q,i*1.9,9.-k*.7));}c=lerp(c,float3(.13,.08,.13),b*step(250.,sd)*.85);}}}
 // chimney smoke
 {float2 o=proj(float3(127.,77.,118.));float k=plume(p,o,190.,6.,17.,.35,4.);c=lerp(c,float3(1.0,.74,.66),k*.42*WR*step(118.,sd));}
 // ---- waterfalls and their spray
 {float3 mc=float3(1.25,.92,.86);
  [branch]if(abs(p.x-1535.)<330.&&p.y>1000.){float fy=foot(float2(105.5,154.)),q=(153.15-CP.z)/rd.z;float3 h=CP+rd*q;if(q<sd+.6){float4 f=water(h.x-105.5,62.85-h.y,1.5,64.-fy,1.);c=lerp(c,f.rgb,f.a);}
   float k=mist(p,proj(float3(105.5,fy+2.,155.)),15.5,2.);if(k>0.)c=lerp(c,mc,k*.92*saturate((sd-depthOf(float3(105.5,fy,155.))+10.)/7.));}
  [branch]if(abs(p.x-950.)<290.&&p.y>1000.){float fy=foot(float2(65.,152.5)),q=(64.15-CP.x)/rd.x;if(q>0.&&q<sd+.6){float3 h=CP+rd*q;float4 f=water(h.z-152.5,60.85-h.y,1.5,62.-fy,5.);c=lerp(c,f.rgb,f.a);}
   float k=mist(p,proj(float3(65.,fy+2.,152.5)),13.,6.);if(k>0.)c=lerp(c,mc,k*.90*saturate((sd-depthOf(float3(65.,fy,152.5))+10.)/7.));}}
 // ---- sunlight in the air: shafts turning slowly around the sun, breathing glow
 {float2 s=proj(CP+SUN*500.),v=p-s;float r=length(v);float2 a=v/max(r,1.);float ry=vn(a*4.5+float2(t*NQ(.03),2.+t*NQ(.02)))*vn(a*11.+float2(9.,t*NQ(.045)))*2.2+.12;ry*=.55+.9*vn(a*4.+float2(20.,t*NQ(.09)+5.));
  float air=lerp(.30,1.,saturate((d-60.)/420.));c+=float3(1.,.55,.24)*(ry*.30*exp(-r/760.)*smoothstep(40.,230.,r)*air+.16*exp(-r/210.)*(1.+.10*sin(t*WQ(.37))));}
 // drifting pollen, golden near the sun
 {float g=.35+.9*exp(-length(p-float2(2700.,800.))/1100.);float k=motes(p,74.,2.2,float2(9.,-5.),.42,1.)*.6+motes(p+40.,150.,3.6,float2(16.,-8.),.40,2.)+motes(p+9.,330.,6.5,float2(27.,-11.),.35,3.)*.45;c+=float3(1.,.66,.30)*k*g*.75*WR;}
 // a few gold leaves let go of the trees
 {float wd=windDist(16.,6.);float x=min(min(abs(p.x-760.),abs(p.x-2060.)),min(abs(p.x-2590.),abs(p.x-2830.)));float k=flakes(p,105.,4.2,38.,wd,14.,.20,1.,7.)*smoothstep(330.,120.,x)*smoothstep(840.,930.,p.y);c=lerp(c,float3(.85,.30,.045)*(.8+.5*sin(t*WQ(2.)+p.x*.01)),k*WR);}
 c=film(c*.90,p);return lerp(c,c*c*(3.-2.*c),.32);}
