// Christmas Village: six light groups coloured and flickered live, chimney smoke, moonlit cloud, snow at real depths.
// t0 moon + sky light | t1 r windows, g switching windows, b lamps | t2 r warm, g red, b blue tree lights | t3 surface tint / 2.5, a sky | t4 distance | t5,t6 glow of t1,t2
#include "cam.hlsl"
#define LOW 3
static const float3 AMB=float3(1.,.50,.135),LMP=float3(1.,.56,.17),WRM=float3(1.,.60,.21);
static const float3 STAR=float3(198.5,64.6,150.5);static const float2 MOON=float2(800,235);
static const float3 SMK[11]={float3(123,41.2,146),float3(139,38.2,123),float3(168,41.2,142),float3(215,41.2,126),float3(189,36.2,111),float3(61,40.2,143),float3(111,36.2,103),float3(167,40.2,91),float3(133,41.2,87),float3(213,49.2,89),float3(91,43.2,87)};
// the engine clock restarts every two hours: moving things ease out just before and back in just after, so nothing jumps
float ease(float s){return smoothstep(0.,s,t)*smoothstep(0.,s,7200.-t);}
float clouds(float3 d){if(d.y<.02)return 0;float2 q=d.xz/(d.y+.16);float n=fbm(q*2.3+float2(t*.0075,t*.0012),5)+.22*(fbm(q*7.+float2(t*.013,3.),3)-.5);return smoothstep(.50,.80,n)*smoothstep(.02,.22,d.y);}
float4 low(float2 p){float3 d=ray(p);float c=clouds(d),c2=clouds(normalize(d+float3(-.012,.03,0)));float2 m=p-MOON;float r=length(m);
 float g=exp(-r*r/90000.);float3 col=lerp(float3(.020,.034,.085),float3(.20,.27,.40),g*.85+.10)*(1.+1.3*saturate(c-c2)*2.);return float4(col*c,c)*ease(8.);}
// a hanging wire from a to b with the given sag: coverage 0-1 and its distance (exact for a straight-in-plan string)
float2 wire(float2 p,float3 a,float3 b,float sag){float s=(p.x-PC.x)*FV/540.;float3 u=a-CP,v=b-a;float k=(-s*u.z-u.x)/(v.x+s*v.z);if(k<0.||k>1.)return 0;float3 w=a+v*k;w.y-=sag*4.*k*(1.-k);float2 q=proj(w);return float2(saturate(1.25-abs(p.y-q.y)),length(w-CP));}
float3 scene(float2 p){
 float3 rd=ray(p);float d=tex(T4,p).r;float3 w=CP+rd*d;float4 m=tex(T3,p);float3 tint=m.rgb*2.5,A=tex(T1,p).rgb,B=tex(T2,p).rgb,GA=tex(T5,p).rgb,GB=tex(T6,p).rgb;float sky=m.a;
 float3 c=tex(T0,p).rgb*float3(.52,.60,.76);
 // sky: stars, a square moon with a halo, thin cloud sliding across both
 [branch]if(sky>.004){float4 cl=tex(LO,p);float2 q=p-MOON;float e=max(abs(q.x),abs(q.y));float mo=saturate(38.5-e);float cr=vn(floor(q/9.5+40.)*1.7);
  float3 s=c*1.5+(stars(p,30.,.34,1.)+stars(p+500.,64.,.20,2.)*1.6)*float3(.72,.84,1.)*.55*smoothstep(0.,.15,rd.y)*(1.-mo);
  // a meteor every couple of minutes
  {float k=floor(t/137.),f=frac(t/137.)*137.;if(f<1.3){float2 a=float2(300.+2300.*h11(k+3.),40.+430.*h11(k+8.)),v=normalize(float2(h11(k+5.)>.5?1.:-1.,.42));float2 e2=p-a-v*f*620.;float x=-dot(e2,v),y=dot(e2,float2(-v.y,v.x));s+=float3(.8,.9,1.)*2.2*smoothstep(-2.,2.,x)*exp(-max(x,0.)/95.)*exp(-y*y/2.6)*smoothstep(0.,.25,f)*smoothstep(1.3,.8,f)*(1.-mo);}}
  s=lerp(s,float3(1.5,1.6,1.7)*(.45+.75*step(.42,cr)+.25*cr),mo);s+=float3(.10,.15,.26)*exp(-length(q)/120.)*.9;s=s*(1.-cl.a*.80)+cl.rgb;c=lerp(c,s,sky);}
 // windows: a slow breath each, and a few houses whose lights go on and off now and then
 float wn=.90+.20*vn(float2(t*.55,w.x*.11+w.z*.07));
 float2 hp[5]={float2(141,124),float2(165,146),float2(218,130),float2(58,146),float2(90,162)};float so=0,sw=1e-4;
 [branch]if(A.g+GA.g>.0015)[loop]for(int i=0;i<5;i++){float2 q=w.xz-hp[i];float k=exp(-dot(q,q)/110.);so+=k*onoff(i*7.3+2.,71.+i*13.,.72);sw+=k;}
 float on=lerp(1.,(so+1e-4*.8)/sw,ease(6.));
 // lamps: each burns like a candle, out of step with its neighbours
 float sp=w.x*.17+w.z*.29;float la=1.+.24*(vn(float2(t*2.7,sp))-.5)+.12*(vn(float2(t*7.1,sp+9.))-.5);
 // tree lights: three colour groups fading at their own pace, with a small twinkle running through
 // on the pond the colour and twinkle come from the bulb that is mirrored there, not from the ice itself
 float3 tl=w;if(abs(w.y-22.)<.3&&w.z>164.&&w.x>140.){float k=(w.z-157.)/max(-rd.z,.05);tl=float3(w.x+rd.x*k,22.-rd.y*k,157.);}
 float k0=.86+.14*sin(t*.570723),k1=.58+.42*sin(t*.762709+1.),k2=.58+.42*sin(t*.626573+3.6);
 float tw=.50+1.0*vn(tl.xy*1.3+float2(t*.31,-t*.23)+tl.z),tw2=.45+1.1*vn(tl.yx*1.1+float2(-t*.27,t*.35)+31.);
 float hu=smoothstep(.42,.58,vn(tl.z==157.?tl.xy*.43+11.:floor(tl.xy*.5+.05)*3.7+11.));
 float3 red=lerp(float3(1.,.055,.03),float3(1.,.07,.22),hu),blu=lerp(float3(.05,.28,1.),float3(.05,.85,.24),hu);
 float3 star=1;if(w.y>60.5&&w.x>193.&&w.x<204.&&d<100.){tw=.80+.12*sin(t*1.100429);star=float3(1.,.98,.62);}
 c+=tint*(AMB*(A.r*wn+A.g*on*wn)*1.15+LMP*A.b*la*1.25+WRM*star*B.r*k0*tw+red*B.g*k1*tw2*1.5+blu*B.b*k2*tw2*1.7);
 float3 glow=AMB*(GA.r+GA.g*on)*wn+LMP*GA.b*la+WRM*GB.r*k0+float3(1.,.07,.08)*GB.g*k1*1.5+float3(.05,.45,.8)*GB.b*k2*1.7;
 // glitter in the lamplit snow
 if(d<75.&&sky<.5){float2 g=w.xz*7.;float2 i=floor(g);float3 h=h33(i);float gl=step(h.z,.10)*pow(saturate(sin(t*(.5+h.x)+h.y*40.)),14.)*smoothstep(.30,.05,length(frac(g)-.5));c+=gl*smoothstep(.55,.75,min(m.r,m.b)*2.5)*(c*5.+.02)*smoothstep(75.,45.,d);}
 // thin frost mist lying between the far houses and hills
 float mi=smoothstep(85.,230.,d)*(1.-sky)*exp(-max(w.y-22.,0.)*.030)*(.25+.95*fbm(float2(w.x*.030+t*.022,w.y*.075+w.z*.012),3));c=lerp(c,float3(.030,.052,.115)+glow*.2,saturate(mi*.42));
 // chimney smoke
 [branch]if(p.x>1000.&&p.y>560.&&p.y<1080.)[loop]for(int s=0;s<11;s++){float2 o=proj(SMK[s]);float dd=length(SMK[s]-CP),z=1484./dd;if(abs(p.x-o.x)<z*11.&&p.y<o.y+2.&&p.y>o.y-z*17.&&d>dd-1.){float a=plume(p,o,z*16.,z*.42,z*1.05,.16+.10*sin(t*.11+s)+.05*sin(t*.31+s*2.),s*3.1+1.);float y=(o.y-p.y)/(z*16.);c=lerp(c,float3(.100,.130,.205)+AMB*.16*exp(-y*7.)*wn+glow*.35,saturate(a*1.15)*.8*ease(5.));}}
 if(p.x>1000.&&p.x<2100.&&p.y>1000.&&p.y<1250.){float2 a=wire(p,float3(113.5,30.84,178.5),float3(127.5,32.84,153.5),2.5),b=wire(p,float3(127.5,31.84,153.5),float3(159.5,31.84,151.5),4.);c*=1.-.8*max(a.x*step(a.y,d+.4),b.x*step(b.y,d+.4));}
 c+=glow*.42;
 // star: a slow breathing halo with faint rays
 if(p.x>2250.&&p.y<1000.){float2 q=p-proj(STAR);float r=length(q);float a=atan2(q.y,q.x);float ry=pow(abs(cos(a*2.)),24.)*exp(-r/75.)+.45*pow(abs(sin(a*2.)),40.)*exp(-r/42.);float br=.80+.14*sin(t*1.100429)+.08*vn(float2(t*1.9,3.));c+=WRM*float3(1.,1.12,1.5)*br*(.24*exp(-r/38.)+.10*exp(-r/130.)+.30*ry*(.8+.4*vn(float2(a*5.,t*.4))));}
 // snow: every layer passes behind whatever stands nearer than it
 float wd=windDist(9.,6.);float3 sn=0;float al=0;float s1;
 s1=flakes(p,24.,1.5,30.,wd*.40,3.,.55,0.,1.)*.42*step(120.,d);al=max(al,s1);
 s1=flakes(p+99.,40.,2.3,46.,wd*.62,6.,.48,1.,2.)*.55*step(75.,d);al=max(al,s1);
 s1=flakes(p+31.,74.,3.3,66.,wd*.85,9.,.40,1.,3.)*.70*step(42.,d);al=max(al,s1);
 s1=flakes(p+57.,140.,4.8,92.,wd*1.2,14.,.34,1.,4.)*.80*step(20.,d);al=max(al,s1);
 s1=flakes(p+7.,330.,7.5,128.,wd*1.7,24.,.22,1.,5.)*.62;al=max(al,s1);
 c=lerp(c,float3(.26,.34,.50)+min(glow*2.2,1.2),saturate(al)*ease(3.));
 return film(c,p);}
