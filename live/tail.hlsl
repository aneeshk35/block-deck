float4 vs(uint i:SV_VertexID):SV_Position{return float4(i==1?3.:-1.,i==2?-3.:1.,0,1);}
#ifdef LOW
float4 psLow(float4 pos:SV_Position):SV_Target{return low(pos.xy*LOW);}
#endif
// rain on glass: xy = lens direction, z = wetness. Sizes are for a 1080-line screen; DP = drawn pixels per unit, so bigger screens get bigger drops with the same crisp edge
static float DP;
float3 slide(float2 p,float2 g,float r0,float dens,float sd){
 float cx=floor(p.x*g.x);float3 hc=h33(float2(cx,sd));float s=.10+.24*hc.y*hc.y+.04;float yy=p.y*g.y-t*s*2.+hc.x*17.,iy=floor(yy);float3 h=h33(float2(cx+sd*3.1,iy));if(h.z>dens)return (float3)0;
 float2 f=float2(frac(p.x*g.x)-.5,frac(yy));float a=t*(.12+.18*h.x)+h.y*6.28,dy=.60+.24*sin(a+.7*sin(a));
 float wig=.10*sin(p.y*9.+h.x*40.)+.055*sin(p.y*23.+h.y*30.);float xx=(h.x-.5)*.45+wig;float r=r0*(.6+.7*h.y);
 float2 d=float2((f.x-xx)/g.x,(f.y-dy)/g.y);float2 e=d;if(e.y<0.)e.y*=.55;float l=length(e)/r;float3 q=(float3)0;
 float m=saturate((1.-l)*r*DP/1.4);q.xy=e/r*m;q.z=m;
 float up=dy-f.y;if(up>0.){float fd=pow(max(1.-up/dy,0.),1.4)*smoothstep(0.,.03,up);float w=r*.62*sqrt(fd)+1e-5;float tr=smoothstep(w,w*.55,abs(d.x))*fd;q.z=max(q.z,tr*.95);
  float bg=r*2.9;float by=floor(p.y/bg);float3 b=h33(float2(by,cx+iy*7.));float2 bd=float2(d.x+(b.x-.5)*r*.7,(frac(p.y/bg)-.5+(b.y-.5)*.5)*bg);float br=r*(.12+.30*b.z)*smoothstep(0.,.35,fd);float bl=length(bd)/max(br,1e-5);float bm=saturate((1.-bl)*br*DP/1.4)*step(.0016,br);if(bm>m){q.xy=bd/max(br,1e-5)*bm;q.z=max(q.z,bm);}}
 return q;}
float3 beads(float2 p,float g,float sd){float2 i=floor(p*g),f=frac(p*g)-.5;float3 h=h33(i+sd);float life=frac(t*(.018+.03*h.x)+h.y);float k=smoothstep(0.,.12,life)*smoothstep(1.,.75,life);float r=(.09+.20*h.z*h.z)*k*step(.52,frac(h.x*7.3+h.y*3.1));float2 d=f-(h.xy-.5)*.55;float l=length(d)/max(r,1e-4);float m=saturate((1.-l)*r/g*DP/1.4)*step(.045,r);return float3(d/max(r,1e-4)*m,m);}
float streaks(float2 p,float g,float sp,float sd){p.x+=p.y*.055;float cx=floor(p.x*g);float3 h=h33(float2(cx,sd));float y=p.y*(.8+.5*h.x)-t*sp*(.8+.5*h.y)+h.z*9.;float3 k=h33(float2(cx,floor(y)+sd));float f=frac(y),x=abs(frac(p.x*g)-.5-(k.x-.5)*.6);return step(.62,k.y)*smoothstep(.09,.0,x)*smoothstep(.0,.16*(.6+k.z),f)*smoothstep(.17*(.6+k.z)+.004,.16*(.6+k.z),f);}
float4 ps(float4 pos:SV_Position):SV_Target{float2 px=pos.xy*stepPx;float3 col;
#ifdef RAIN
 float4 sc=screenAt(px);float rs=clamp(min(sc.z-sc.x,sc.w-sc.y)/1080.,.6,4.);DP=1000.*rs/stepPx;
 float2 p=px/(1000.*rs);float3 q=slide(p,float2(8.,1.25),.0205,.58,1.),q2=slide(p+float2(.37,.11),float2(14.,1.8),.0120,.50,5.),q3=slide(p+float2(.71,.4),float2(24.,2.6),.0058,.34,9.),s1=beads(p,24.,3.),s2=beads(p+.37,36.,8.);
 float2 n=q.xy;if(length(n)<.01)n=q2.xy;if(length(n)<.01)n=q3.xy;float wet=max(q.z,max(q2.z,q3.z));float keep=1.-wet;if(length(n)<.01){n=s1.xy*keep;if(length(n)<.01)n=s2.xy*keep;}
 float dm=smoothstep(.0,.12,length(n));col=scene(toRef(px-n*(46.+30.*dot(n,n))*rs));float3 am=.10+.45*col;
 float st=streaks(p,46.,2.1,2.)+streaks(p+.2,80.,2.9,6.)*.7+streaks(p+.43,130.,3.8,11.)*.45;col+=wet*(1.-dm)*(.022+.08*am);col+=st*(1.-dm)*(float3(.15,.17,.20)+.38*am);
 float l=length(n);col*=1.-dm*.34*smoothstep(.45,1.,l)*smoothstep(.5,-.6,n.y);col+=dm*smoothstep(.55,.95,l)*smoothstep(.1,.9,n.y)*(float3(.20,.22,.25)+.42*am);col+=dm*smoothstep(.26,.06,length(n-float2(-.34,-.42)))*.42;
#else
 col=scene(toRef(px));
#endif
 float2 w=frac(float2(h21(pos.xy+frac(t)*61.),h21(pos.xy+frac(t)*37.+9.)));return float4(saturate(col)+(w.x+w.y-1.)/255.,1.);}
