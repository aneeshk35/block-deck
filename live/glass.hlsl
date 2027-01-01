// The glass of the widgets: the moving picture behind each one, blurred, bent at the edges and lit, like the glass on a Mac.
// Three steps: a small copy (down), blurred both ways (blur), then the glass over the picture (ps).
cbuffer G:register(b1){float4 box;float radius,tint,shown,k;float2 size,dir;float4 lim;}; // box and lim (the monitor) in picture pixels, k = pixels per unit
Texture2D P:register(t0);Texture2D Q:register(t1);SamplerState S:register(s0);
float4 down(float4 pos:SV_Position):SV_Target{float2 p=pos.xy*4.;float3 c=0;[unroll]for(int i=0;i<4;i++){float2 o=float2(i%2?1.:-1.,i/2?1.:-1.);c+=P.SampleLevel(S,clamp(p+o,lim.xy+1.,lim.zw-1.)/size,0).rgb;}return float4(c*.25,1);}
float4 blur(float4 pos:SV_Position):SV_Target{
 float2 p=pos.xy*4.;float3 c=0;float w=0;float sg=5.4*k;int n=(int)min(ceil(sg*1.25),16.);
 [loop]for(int i=-n;i<=n;i++){float x=i*2.+(i==0?0.:.5*sign(i));float g=exp(-x*x/(2.*sg*sg));c+=g*P.SampleLevel(S,clamp(p+dir*x*4.,lim.xy+2.,lim.zw-2.)/size,0).rgb;w+=g;}return float4(c/w,1);}
float sdf(float2 p,float2 h,float r){float2 q=abs(p)-h+r;return length(max(q,0.))+min(max(q.x,q.y),0.)-r;}
float4 ps(float4 pos:SV_Position):SV_Target{
 float2 mid=(box.xy+box.zw)*.5,h=(box.zw-box.xy)*.5,p=pos.xy-mid;float d=sdf(p,h,radius);
 // the shadow the glass throws on the picture
 if(d>1.){float s=sdf(p-float2(0,7.*k),h,radius);float a=.26*shown*exp(-max(s,0.)*max(s,0.)/(2.*pow(13.*k,2.)))*smoothstep(0.,3.,d);return float4(0,0,0,a);}
 float2 e=float2(.75,0);float2 n=float2(sdf(p+e.xy,h,radius)-sdf(p-e.xy,h,radius),sdf(p+e.yx,h,radius)-sdf(p-e.yx,h,radius));n/=max(length(n),1e-4);
 float in_=max(-d,0.)/k,z=saturate(1.-in_/20.);
 // a rounded edge bends the light: what is near the rim comes from further inside, a little different for each colour
 float bend=(1.-sqrt(max(1.-z*z,0.)))*34.*k;float3 c,f;float2 lo=lim.xy+1.,hi=lim.zw-1.;
 [unroll]for(int i=0;i<3;i++){float2 u=clamp(pos.xy-n*bend*(1.+.09*(i-1)),lo,hi)/size;c[i]=Q.SampleLevel(S,u,0)[i];f[i]=P.SampleLevel(S,u,0)[i];}
 c=lerp(c,f,.42*z*z);
 float l=dot(c,float3(.30,.59,.11));c=max(lerp(l.xxx,c,1.62),0.);
 // dark enough for white letters whatever is behind: bright places are held back more
 float dark=saturate((tint-.12)/.70);float far=dot(Q.SampleLevel(S,clamp(pos.xy,lo,hi)/size,0).rgb,float3(.30,.59,.11));
 c*=lerp(.94,.20,dark)*lerp(1.,.62,smoothstep(.34,.92,far));c+=float3(.030,.032,.038)*(1.-.5*dark);
 // light from the upper left, caught by the rim there and again across from it
 float side=dot(n,normalize(float2(-.62,-.78)));float rim=smoothstep(2.1,.5,abs(in_-.9));float lit=pow(saturate(side),1.6)+.62*pow(saturate(-side),2.4);
 c+=rim*(.10+.62*lit)*(.45+.75*far)+pow(z,3.)*(.035+.11*lit);
 c+=.045*saturate(1.-(p.y+h.y)/(2.*h.y)*1.7);
 return float4(saturate(c),saturate(.5-d)*shown);}
