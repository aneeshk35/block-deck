#define WK(k) (6.2831853*(k)/7200.)   // speeds that fit the 2 h clock exactly
// The planet: a real sphere in front of the camera. Ground and cloud maps (t5: height, moisture, city lights, cloud) turn under us at different speeds.
static const float3 PC=float3(.0423,-.9786,-.8347);        // centre, radius 1
static const float3 PS=normalize(float3(-.74,.24,-.62));   // sun
static const float3 PM=float3(0,.959,.284),PF=float3(0,.284,-.959),PE=float3(.978,.0591,-.1995),PA=float3(-.208,.2778,-.9379);
static const float2 UVS=float2(1./1.0472,-1./.9076);
float3 ray(float2 p){return normalize(float3((p.x-1500.)/3000.,(960.-p.y)/3000.,-1.));}
float2 llv(float3 n){return float2(atan2(dot(n,PE),dot(n,PM)),asin(dot(n,PA)))*UVS+float2(0,.5);}
float4 pm(float2 u){return T5.SampleLevel(SW,u,0);}
float4 pmf(float2 u,float2 d,int k){float4 s=0;[loop]for(int i=0;i<k;i++)s+=pm(u+d*((i+.5)/k-.5));return s/k;}
static const float GS=8./7200.,CS=15./7200.;                // turns of the map per second: ground about 6 px/s, clouds about 10 px/s; whole turns in the 2 h clock, so its wrap is seamless
// storm cells ride with the clouds; each fires a short burst of flashes now and then
float storms(float2 u){float s=0;[loop]for(int i=0;i<6;i++){float per=6.+i*2.3,x=t/per+i*.37,e=floor(x),f=frac(x)*per;float3 h=h33(float2(e*3.1+i*17.,i+4.));if(h.z>.62)continue;
  float2 q=float2(.02+.27*h.x,.34+.30*h.y),d=u-q;d.y*=.87;float a=0;[loop]for(int k=0;k<4;k++){float z=f-.25-k*(.11+.10*h11(e+k*7.+i));a+=step(0.,z)*exp(-z*16.)*(.35+.65*h11(e*5.+k*3.+i));}
  float w=.010+.016*h.x;s+=a*(exp(-dot(d,d)/(w*w))+.25*exp(-dot(d,d)/(w*w*9.)));}return s;}
float3 planet(float2 p,float3 rd,out float cover,out float air){
 float b=dot(rd,PC),h=sqrt(max(dot(PC,PC)-b*b,0.)),px=2.75e-4;cover=saturate((1.-h)/px+.5);float3 ng=normalize(rd*b-PC);float sl=dot(ng,PS);
 // air seen edge-on outside the disc
 float alt=max(h-1.,0.);float dayl=smoothstep(-.16,.30,sl),sun0=smoothstep(-.10,.02,sl)*smoothstep(.34,.04,sl);float breathe=1.+.05*sin(t*WK(180))+.03*sin(t*WK(81)+2.);
 float3 blue=lerp(float3(.22,.52,1.25),float3(.05,.16,.85),saturate(alt/.022));float3 rim=blue*(exp(-alt/.0050)*1.5+exp(-alt/.016)*.30)*dayl*(1.-.62*sun0*smoothstep(.016,.0,alt));
 rim+=lerp(float3(1.5,.55,.10),float3(.20,.30,.85),smoothstep(.001,.013,alt))*exp(-alt/.0060)*sun0*.85;
 rim+=float3(.10,.55,.26)*exp(-pow((alt-.0125)/.0028,2.))*.055*(1.-dayl)+float3(.05,.12,.30)*exp(-alt/.006)*.10*(1.-dayl);air=saturate(exp(-alt/.010))*dayl;
 float glow=pow(saturate(dot(rd,normalize(float3(-.66,.02,-.75)))),14.);rim+=float3(.5,.62,1.)*glow*.05*dayl;
 float3 col=rim*breathe*(1.-cover);if(cover<=0.)return col;
 float disc=max(b*b-(dot(PC,PC)-1.),0.);float s=b-sqrt(disc);float3 n=normalize(rd*s-PC);float mu=saturate(-dot(n,rd)),nl=dot(n,PS);
 float2 u=llv(n),ug=u-float2(t*GS,0),uc=u-float2(t*CS,0);
 float fp=s*3.33e-4/max(mu,.05);float2 dv=normalize(float2(dot(rd-n*dot(rd,n),PE),dot(rd-n*dot(rd,n),PA))+1e-5)*fp*UVS;int k=clamp((int)(fp/4.2e-4)+1,1,6);
 float2 sd=float2(dot(PS,PE),dot(PS,PA))*UVS;float dt=saturate(6.5e-4/fp);
 float4 g=pmf(ug,dv,k);float cl=pmf(uc,dv,k).a;
 // fine detail that rides with the maps
 float2 gq=ug*float2(1600,1000),cq=uc*float2(1600,1000);float dg=(fbm(gq,3)-.5)*dt,dc=(fbm(cq+7.,4)-.5)*dt;
 float2 e=float2(1.1/4608.,1.1/3072.);float hx=pm(ug+float2(e.x,0)).r-pm(ug-float2(e.x,0)).r,hy=pm(ug+float2(0,e.y)).r-pm(ug-float2(0,e.y)).r;
 float H=(g.r-.40)/.62+dg*.022,mo=g.g+dg*.11;float land=smoothstep(-.003,.004,H);
 float3 dry=lerp(float3(.30,.185,.090),float3(.40,.27,.15),saturate(dg*2.+.5)),wet=lerp(float3(.060,.105,.028),float3(.018,.052,.018),smoothstep(.55,.85,mo));
 float3 lc=lerp(dry,wet,smoothstep(.30,.60,mo+H*.10));lc=lerp(lc,float3(.15,.11,.08),smoothstep(.22,.50,H));lc=lerp(lc,float3(.80,.84,.90),smoothstep(.46,.74,H+dg*.05+.08*mo));
 float relief=clamp(1.+(hx*sd.x+hy*sd.y)*-52.*dt,.2,2.1);lc*=relief*(1.+dg*1.5);
 float3 oc=lerp(float3(.006,.022,.060),float3(.010,.060,.105),smoothstep(-.08,-.012,H));oc=lerp(oc,float3(.020,.150,.165),smoothstep(-.016,-.001,H)*.7);
 float C=saturate(cl+dc*(.16+.35*cl*(1.-cl)*4.)*smoothstep(.02,.25,cl));C*=C;
 float cs=pm(uc+sd*.0022).a,ct=pm(uc+sd*.0062).a;float sh=pm(uc+sd*.0045).a;sh*=sh;
 float up=smoothstep(-.03,.10,nl);float3 sunc=lerp(float3(1.35,.66,.30),float3(1.0,1.,.98),smoothstep(-.02,.13,nl))*5.4*saturate(nl*1.15+.03)*up;
 float3 sky=float3(.10,.20,.42)*smoothstep(-.12,.25,nl)*.8;
 float3 hv=normalize(PS-rd);float2 wv=(vn2(gq*1.7+t*.05)-.5)*.03;float nh=saturate(dot(n,hv)+wv.x*.12);float gl=pow(nh,60.)*.55+pow(nh,420.)*3.;float fr=.03+.97*pow(1.-mu,5.);
 float3 surf=lerp(oc*(sunc+sky)+sunc*gl*(.12+fr)*(.8+dg)+sky*fr*.22,lc*(sunc+sky*.8),land)*(1.-.72*sh*smoothstep(0.,.12,nl));
 float shade=clamp(1.+(cl-cs)*1.9+(cl-ct)*1.0,.38,1.45)*(1.+dc*.35);float3 cc=float3(.70,.765,.82)*(sunc*shade*.82+sky*1.5);
 float3 c=lerp(surf,cc,saturate(C*1.12));
 // night side: cities under broken cloud, moonlit cloud tops, lightning
 float nt=smoothstep(.045,-.075,nl);if(nt>0.){float L=g.b;float tw=.86+.28*vn(ug*float2(3712,2460)+float2(t*.702222,t*.453333));float v=L*L*(.35+1.5*L*L)*tw;v/=1.+.40*v;float3 lit=lerp(float3(1.,.46,.13),float3(1.,.80,.52),smoothstep(.35,.95,L))*v*1.55;
  c+=nt*(lit*(1.-.88*smoothstep(.05,.6,C))*(.35+.65*mu/(mu+.12)*1.2)+C*float3(.020,.030,.055)*(.55+.6*(shade-.4))+float3(.0022,.0042,.0095)*(1.+land));
  float st=storms(u);c+=nt*st*(.10+1.6*C)*float3(.60,.68,1.)*(.7+.6*shade);}
 // air over the disc
 float path=pow(1.-mu,3.2);float3 ac=lerp(float3(.62,.27,.13),float3(.17,.42,1.05),smoothstep(-.06,.12,nl))*smoothstep(-.10,.24,nl);
 c=c*(1.-float3(.30,.42,.62)*saturate(path*1.05+.06))+ac*(path*.72+.022)*breathe;
 c+=ac*pow(1.-mu,9.)*.55+float3(.03,.09,.22)*pow(1.-mu,7.)*.35*(1.-dayl);
 return col+c*cover;}
