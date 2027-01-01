// Manhattan Night: the real city from above Sixth Avenue at blue hour. Live windows, traffic on the true street grid, ferries, aircraft, cloud, steam.
// t0 sky light, t1 windows, t2 floodlight, t5 streets, t3 classes and window ids, t4 depth, t6 soft glow, t7 ground height. Sources: blend/manhattan/
#include "cam.hlsl"
#define LOW 3
// The engine clock wraps at 7200 s: every speed is nudged so that whole cycles fit.
#define W(w) (round((w)*1145.9156)/1145.9156)
#define VK(k) (max(1.,round((k)*112.5))/112.5)
static const float GC=.8746197,GS=.4848096;               // the street grid is turned 29 degrees
float wrapI(float i,float n){return i-n*floor(i/n);}
float win2(float seed,float period,float on){float n=round(7200./period),x=t*n/7200.+h11(seed)*7.;float i=floor(x),f=frac(x)*7200./n;return lerp(step(h11(seed*3.1+wrapI(i-1.,n)),on),step(h11(seed*3.1+wrapI(i,n)),on),smoothstep(0.,.5,f));}
float3 dirOf(float2 p){return CX*((p.x-PC.x)/FP)+CZ+float3(0,0,(PC.y-p.y)/FP);}   // CP + dir * depth = world
float3 prj(float3 w){float3 d=w-CP;float z=dot(d.xy,CZ.xy);return float3(PC.x+FP*dot(d.xy,CX.xy)/z,PC.y-FP*d.z/z,z);}
float3 skyCol(float3 n){float up=max(n.z,0.);float we=max(n.x*-.92+n.y*-.38,0.);return (lerp(float3(.007,.017,.050),float3(.026,.060,.128),exp(-up*2.6))+float3(.30,.135,.045)*exp(-up*10.)*we*we*we*.30)*.86;}
// x cloud, y how much of it is lit from below, z haze bank round the tall spires, w a slower bank far out
float4 low0(float2 p,float t){float3 d=dirOf(p);float c=0.,l=0.;
 if(d.z>-.02){float2 q=d.xy/(d.z+.13);q=float2(dot(q,CX.xy),dot(q,CZ.xy))*float2(1.,.75);q+=float2(t*.0085,-t*.0045);float w=fbm(q*.8+float2(t*.0012,0.),3);float2 a=q*1.9+w*1.3;c=fbm(a,6);l=c-fbm(a+float2(.10,.42),3);c=smoothstep(.44,.80,c+.10*w);}
 float X=(p.x-PC.x)/FP*1050.,h=CP.z+(PC.y-p.y)/FP*1050.;float m=fbm(float2((X-t*5.2)/120.,h/46.-t*.010),4);float g=vn(float2((X-t*5.2)/420.+7.,.5+h/300.));
 float mb=smoothstep(.46,.82,m*.7+g*.42)*smoothstep(330.,415.,h)*smoothstep(560.,455.,h);
 float n2=fbm(float2((X*3.-t*7.)/420.,h/90.+3.),3);return float4(c,saturate(l*2.2+.5),mb,n2);}
float4 low(float2 p){float4 a=low0(p,t);[branch]if(t>7160.)a=lerp(a,low0(p,t-7200.),smoothstep(7160.,7199.5,t));return a;}
// one direction of traffic. u = metres along the flow, l = metres from the first lane's middle; face 1 = coming at us; pw,pu = pixel size across and along
float3 cars(float u,float l,float lanes,float lw,float v,float gap,float face,float pw,float pu,float sd){
 float k=floor(l/lw+.5);if(k<0.||k>=lanes)return 0;float x=l-k*lw;float N=round(v*(1.+.10*k)*7200./gap);float a=u-N*gap/7200.*t+h11(k*7.3+sd)*900.;float i=wrapI(floor(a/gap),N);float3 h=h33(float2(i,k*13.+sd));
 float pack=.30+.62*vn(float2(i*.23*0.+u/210.-t*VK(.05),sd));if(h.z>pack)return 0;
 float f=a-(floor(a/gap)+.5)*gap-(h.x-.5)*(gap-10.);float e=face>0.?f-2.1:f+2.1;float rw=max(.22,pw*.78),ru=max(.32,pu*.66);float n=min(1.,.20/rw)*min(1.,.75/ru);
 float2 s=float2(abs(x)-.62,e);float sp=exp(-s.x*s.x/(rw*rw)-s.y*s.y/(ru*ru));float b=f-7.5;
 float3 c=face>0.?lerp(float3(1.,.80,.54),float3(.84,.93,1.),step(.45,h.y)):float3(1.,.05,.02);
 return c*(sp*(face>0.?13.:11.)*(.45+1.1*frac(h.y*7.3))*(n+.02)+(face>0.?.16*exp(-x*x/2.2-b*b/22.):.10*exp(-x*x/2.-e*e/6.))*min(1.,1.5/pu));}
// ---- a boat: hull with lit decks, seen side on; its light on the water is added with the wake
void boat(inout float3 c,float2 p,float z,float2 a,float2 b,float s,float len,float hgt,float cls,float3 P,float3 lc,float sd){
 float2 w=lerp(a,b,s),v=normalize(b-a);float3 q=prj(float3(w,0.));if(q.z<50.||abs(p.x-q.x)>420.)return;float sc=FP/q.z;float2 e=p-q.xy;float vx=dot(v,CX.xy);float L=len*max(abs(vx),.28)*sc,H=hgt*sc;float dir=vx>0.?1.:-1.;
 float vis=smoothstep(0.,.03,s)*smoothstep(1.,.97,s);
 if(z>q.z-160.){float2 u=float2(e.x*dir/L,-e.y/H);                                             // u.x -.5 stern .. .5 bow, u.y 0..1 up
  if(abs(u.x)<.62&&u.y>-.1&&u.y<2.3){float hull=step(abs(u.x),.5)*step(0.,u.y)*step(u.y,.34);float up=step(abs(u.x+.05),.36)*step(.34,u.y)*step(u.y,1.);
   float row=max(smoothstep(.20,.02,abs(u.y-.50)),.8*smoothstep(.18,.02,abs(u.y-.84)));float pane=.55+.45*step(.3,frac(u.x*13.+sd));
   c=lerp(c,float3(.010,.013,.018)*(1.+u.y),max(hull,up)*.95*vis);c+=lc*up*row*pane*1.5*vis+lc*.12*hull*vis;}
  float2 m=e-float2(-.05*L*dir,-1.65*H);c+=float3(1.,.93,.8)*exp(-dot(m,m)/1.3)*1.2*vis;m=e-float2(.42*L*dir,-.45*H);c+=(vx>0.?float3(.1,1.,.35):float3(1.,.08,.05))*exp(-dot(m,m)/1.7)*1.3*vis;}
 if(cls>.5){float2 r=P.xy-w;float al=dot(r,v),ac=dot(r,float2(-v.y,v.x));float bk=-al-len*.35;                                      // wake, spreading behind
  if(bk>-len*.2&&bk<900.){float wd=5.+bk*.13;float n=vn(float2(al/9.+t*VK(.5),ac/7.+sd));float arm=exp(-pow((abs(ac)-wd)/(4.+bk*.022),2.));float core=exp(-ac*ac/(30.+bk*.35));c+=(float3(.10,.13,.17)*(arm*.75+core*.9)*(.35+1.1*n))*exp(-max(bk,0.)/330.)*smoothstep(-len*.2,8.,bk)*vis;}
  float2 g=p-q.xy;if(g.y>-1.){float jx=(vn(float2(g.y*.55-t*VK(1.1),sd*9.))-.5)*7.;float br=smoothstep(.25,.75,vn(float2(g.y*.8+t*VK(.9),sd+p.x*.05)));c+=lc*.55*exp(-pow((g.x-jx)/(L*.42),2.))*exp(-max(g.y,0.)/16.)*br*vis;}}}
// ---- an aircraft: steady lamps, a turning red lamp, a double white flash
void plane(inout float3 c,float2 p,float2 o,float sz,float sd,float dir,float vis,float land){
 float2 e=p-o;if(abs(e.x)>90.||abs(e.y)>60.)return;float T=frac(t*round(7200./1.35)/7200.+sd);float fl=exp(-pow((T-.10)*30.,2.))+exp(-pow((T-.24)*30.,2.));float rd=pow(saturate(.5+.5*sin(t*W(5.1)+sd*40.)),10.);
 float2 q=float2(e.x*dir,e.y);float bd=smoothstep(1.2,.0,length(float2(q.x/(3.2*sz),(q.y+.0*q.x)/(.75*sz))));c=lerp(c,c*.42,bd*vis);
 float2 a=q-float2(-2.8*sz,-.8*sz);float3 l=float3(1.,.97,.92)*fl*(6.*exp(-dot(a,a)/2.4)+.35*exp(-dot(a,a)/60.));a=q-float2(.2*sz,.9*sz);l+=float3(1.,.07,.04)*rd*(4.*exp(-dot(a,a)/2.2)+.22*exp(-dot(a,a)/50.));
 a=q-float2(.6*sz,-.1*sz);l+=(dir>0.?float3(.15,1.,.4):float3(1.,.12,.08))*.8*exp(-dot(a,a)/1.8);a=q-float2(3.*sz,.2*sz);l+=land*float3(1.,.95,.85)*(5.*exp(-dot(a,a)/3.)+.30*exp(-dot(a,a)/90.));c+=l*vis;}
float steam(float2 p,float2 o,float h,float w,float sd){float y=(o.y-p.y)/h;if(y<0.||y>1.)return 0.;float x=p.x-o.x-h*(.16*y+.34*y*y)-(vn(float2(y*2.2-t*VK(.22),sd))-.5)*w*4.*y;float ww=w*(.7+4.2*y);if(abs(x)>ww*3.)return 0.;float n=.65*vn(float2(x/(w*1.5)+sd*7.,p.y/(w*1.7)+t*VK(.36)))+.35*vn(float2(x/(w*.7)+3.,p.y/(w*.8)+t*VK(.62)+sd));return exp(-x*x/(ww*ww))*smoothstep(.28,.80,n+.22*(1.-y))*smoothstep(0.,.05,y)*(1.-smoothstep(.35,1.,y));}
// the kit's stars, with a twinkle that fits the clock
float starsW(float2 p,float cell,float dens,float sd){float2 i=floor(p/cell);float3 h=h33(i+sd*11.);if(h.z>dens)return 0.;float2 d=(frac(p/cell)-.5)*cell-(h.xy-.5)*cell*.8;float b=pow(h33(i+sd*5.).x,5.);return (.25+2.*b)*exp(-dot(d,d)/(.55+.9*b))*(1.+.35*sin(t*W(.7+h.x*1.3)+h.y*40.));}
float3 scene(float2 p){
 float z=T4.SampleLevel(SP,p/REF,0).r;float3 d=dirOf(p);float id=floor(T3.SampleLevel(SP,p/REF,0).r*255.+.5);float sky=id<100.5?id/100.:0.;float wat=(id>101.5&&id<102.5)?1.:0.;float road=(id>100.5&&id<101.5)?1.:0.;
 float2 q=p;float4 L=tex(LO,p);float3 glow=tex(T6,p).rgb;float3 P=CP+d*z;float spk=1.;
 // the rivers: small waves pull the reflections about and break them up
 if(wat>.5){float k=CP.z/max(-d.z,.004);P=CP+d*k;float yy=max(p.y-848.,6.);float2 wx=float2((p.x-1500.)/yy*7.,log(yy)*36.);float2 n=ripple(wx,1.,.3555556)+.7*ripple(wx+40.,.45,.533333);float a=saturate(5000./k)*smoothstep(864.,900.,p.y);float2 o=n*float2(2.5,17.)*a;q=p+o;[unroll]for(int w=0;w<4;w++){float ci=floor(T3.SampleLevel(SP,q/REF,0).r*255.+.5);if(abs(ci-102.)>.5){o*=.5;q=w<3?p+o:p;}}spk=1.+(vn(wx*1.3+float2(t*VK(.5),t*VK(.9)))*vn(wx*.6-float2(t*VK(.23),t*VK(.5)))*3.4-.85)*a;}
 float3 c=tex(T0,q).rgb;if(wat>.5)c*=.90+.10*spk;
 // windows: a third of them live their own life
 float3 win=tex(T1,q).rgb;float far=smoothstep(2500.,5000.,z)*(1.-sky);float tw=1.+far*.34*(vn(p*.71+float2(t*VK(.42),-t*VK(.33)))*2.-1.);
 if(id>103.5){float per=55.+130.*h11(id*1.9);float on=win2(id,per,.70);float tv=(id>250.)?(.45+1.1*vn(float2(t*VK(2.1),id*3.7))):1.;win=lerp(max(win*.10,min(win,glow*.35)),win*tv*(tv==1.?float3(1,1,1):float3(.55,.8,1.25)),on);}
 c+=win*tw*(wat>.5?spk:1.);
 // floodlight: the Empire State crown breathes slowly through its colours; a pale wave climbs the glass spire beside it
 float3 fl=tex(T2,q).rgb;float esb=smoothstep(130.,95.,abs(p.x-797.))*step(z,1125.)*step(985.,z);if(esb>0.){float a=t*6.2831853/240.;float3 col=float3(1.,.93,.84)+float3(.0,-.30,-.50)*pow(.5+.5*cos(a),6.)+float3(-.42,-.16,.42)*pow(.5+.5*cos(a+2.094),6.)+float3(-.10,-.42,.12)*pow(.5+.5*cos(a+4.188),6.);fl*=lerp(1.,col*(1.12+.06*sin(t*W(.5)+p.y*.02)),esb);}
 float boa=smoothstep(26.,16.,abs(p.x-1388.))*step(z,640.)*step(p.y,1060.);if(boa>0.){float hh=(1060.-p.y)/440.;fl*=lerp(1.,(.75+1.1*exp(-pow((frac(hh*.5-t*VK(.06)*.5*0.-t*150./7200.)-.5)*5.,2.)))*lerp(float3(.75,.9,1.1),float3(1.1,.85,1.05),.5+.5*sin(t*W(.045))),boa);}
 c+=fl*(wat>.5?spk:1.);
 // street light, very slightly uneven, twinkling far away
 float3 st=tex(T5,q).rgb;c+=st*tw*(1.+.05*sin(t*W(.7)+p.x*.01))*(wat>.5?spk*1.1:1.);
 // colour from the screens of the square falls on the towers round it
 {float2 e=(p-float2(2240,1640))/float2(330,330);float g=exp(-dot(e,e))*step(z,1100.)*(1.-sky);float n=vn(float2(t*VK(.55),3.)),m=vn(float2(t*VK(.8),9.));c+=lerp(float3(.95,.20,.50),float3(.22,.45,1.),smoothstep(.25,.75,n))*g*(.35+.75*m)*(st*1.4+.010);}
 // ---- traffic, on the ground the camera really sees
 if(road>.5&&z<5200.){float k=z;float g=T7.SampleLevel(S,(P.xy-float2(-3400,-5600))/(32.*float2(224,264)),0).r+.7;k=(CP.z-g)/-d.z;P=CP+d*k;float2 G=float2(P.x*GC-P.y*GS,P.x*GS+P.y*GC);float pw=k/FP,pg=pw*k/CP.z;
  static const float AV[10]={-1610.,-1335.,-1061.,-787.,-512.,-238.,73.,385.,695.,912.};static const float DR[10]={-1.,1.,-1.,1.,-1.,1.,-1.,1.,1.,-1.};
  float3 T=0;float hit=0.;[loop]for(int i=0;i<10;i++){float a=G.x-AV[i];if(abs(a)<10.){hit=1.;T+=cars(G.y*DR[i],a+4.8,4.,3.2,8.5+i%3,15.,DR[i],pw,pg,i*3.+2.);
    float n=round((G.y-58.)/79.6),bs=58.+79.6*n+11.;float2 e=float2((abs(a)-8.2)/max(pw,.35),(G.y-bs)/max(pg,.8));float ph=frac(t/90.-n*.055*DR[i]);float3 lc=ph<.52?float3(.08,1.,.45):(ph<.56?float3(1.,.6,.05):float3(1.,.06,.03));T+=lc*1.5*exp(-dot(e,e))*pow(min(1.,.62/pw),2.);}}
  if(hit<.5&&G.y>-1560.){float n=round((G.y-58.)/79.6),bs=58.+79.6*n;float s=frac(n*.5)>.25?1.:-1.;T+=cars(G.x*s,G.y-bs+1.6,2.,3.2,6.5,19.,dot(float2(GC,-GS)*s,-normalize(d.xy))>0.?1.:-1.,pg,pw,n*1.7+50.);}
  c+=T*exp(-k/9000.)*1.15*smoothstep(3000.,1500.,k);}
 // ---- sky
 if(sky>.004){float3 n=normalize(d);float3 s=skyCol(n);float up=saturate(d.z*2.);float hor=exp(-max(n.z,0.)*4.5);
  s+=float3(.8,.9,1.)*starsW(p,46.,.42,3.)*.10*smoothstep(.05,.30,n.z)*(1.-L.x);
  float3 lit=lerp(float3(.026,.030,.048),float3(.076,.057,.056),L.y)*(.36+1.05*hor)+glow*.6;float3 shade=float3(.010,.019,.042);
  s=lerp(s,lerp(shade,lit,.30+.70*L.y),L.x*.86);s=lerp(s,s*1.02+float3(.022,.017,.017),hor*hor*.8*(.6+.6*L.w));c+=sky*(s+glow*.35);}
 // ferries and a slow barge on the Hudson
 [branch]if(p.x>1330.&&p.y>870.&&p.y<1160.&&z>1800.){float3 wl=float3(1.,.80,.50);
  boat(c,p,z,float2(-2380,-3350),float2(-3480,-1650),frac(t*24./7200.+.35),52.,15.,wat,P,wl,.3);
  boat(c,p,z,float2(-3420,-1250),float2(-2560,-3900),frac(t*19./7200.+.62),58.,17.,wat,P,float3(.95,.92,.80),.7);
  boat(c,p,z,float2(-2350,-250),float2(-3150,-5200),frac(t*11./7200.+.30),95.,20.,wat,P,float3(1.,.70,.38),.5);
  boat(c,p,z,float2(-2750,-1300),float2(-2900,700),frac(t*15./7200.+.1),48.,14.,wat,P,wl,.9);}
 // red lamps on the towers, each with its own beat
 [loop]for(int i=0;i<NB;i++){float3 b=prj(BC[i]);float2 e=p-b.xy;float r=dot(e,e);if(r<2200.&&z>b.z-14.){float a=pow(saturate(.5+.5*sin(t*W(1.5+.55*h11(i*3.1))+i*2.4)),5.);float s=saturate(1500./b.z);c+=float3(1.,.05,.03)*a*(.35+.65*s)*(6.*exp(-r/2.8)+.32*exp(-r/90.)+.05*exp(-r/520.));}}
 // aircraft: two high ones, one coming in low over New Jersey, a helicopter that follows the river
 if(sky>.5||z>3000.){float s=frac(t*42./7200.+.2);plane(c,p,float2(-120.+s*3300.,300.-s*70.+26.*s*s),1.9,.13,1.,smoothstep(0.,.02,s),0.);s=frac(t*31./7200.+.55);plane(c,p,float2(3080.-s*3300.,520.-s*330.),1.6,.57,-1.,1.,0.);
  s=frac(t*36./7200.+.75);plane(c,p,float2(3060.-s*1750.,640.+s*212.),1.25,.81,-1.,smoothstep(1.,.93,s),.8*smoothstep(1.,.8,s));s=frac(t*27./7200.+.05);plane(c,p,float2(1250.+s*1850.,842.+34.*s+5.*sin(t*W(.21))),1.5,.35,1.,smoothstep(0.,.05,s)*step(2200.,z),0.);}
 // steam from the roofs
 static const float4 SM[6]={float4(560,1492,150,7),float4(1545,1762,190,8),float4(1238,1288,90,4),float4(2085,1335,120,5),float4(2605,1165,95,4),float4(250,1500,120,5)};static const float SZ[6]={360,300,900,520,700,520};
 [loop]for(int j=0;j<6;j++){float4 m=SM[j];if(abs(p.x-m.x-m.z*.25)<m.z*.6&&p.y<m.y&&p.y>m.y-m.z&&z>SZ[j]*.86){float a=steam(p,m.xy,m.z,m.w,j*1.7+.3);c=lerp(c,glow*.75+float3(.045,.058,.085),a*.50);}}
 // a low bank of cloud drifts past the highest spires and takes their light
 float mk=L.z*smoothstep(800.,1300.,z)*.60;c=lerp(c,glow*1.25+lerp(float3(.035,.044,.070),float3(.075,.056,.050),L.y),mk);
 return film(c*1.55,p);}
