Shader "Court/InkMarbling" {
Properties{_MainTex("Paper",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline"}Pass{
Cull Off ZTest Always ZWrite Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Bristle.hlsl"
struct V{float4 pos:POSITION;float2 uv:TEXCOORD0;};
struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
O vert(V i){O o;o.pos=TransformObjectToHClip(i.pos.xyz);o.uv=i.uv;return o;}
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
float4 _Pool[6],_Route[12],_Hit[16],_Ink[6],_Force[32],_Shape[32],_Media,_Frame,_Accent;
float _Seed,_Radius,_TimeArt,_Mono,_Empty;
int _N,_H;
float dseg(float2 p,float2 a,float2 b){
    float2 v=b-a;
    return length(p-a-v*saturate(dot(p-a,v)/max(.00001,dot(v,v))));
}
float2 rot(float2 p,float a){float s,c;sincos(a,s,c);return float2(c*p.x-s*p.y,s*p.x+c*p.y);}
float fb(float2 p){
    return .54*noise(p)+.26*noise(rot(p,1.1)*2.4)+.14*noise(p*6)+.06*noise(p*17)-.5;
}
float3 km(float3 r){return (1-r)*(1-r)/max(.004,2*r);}
half4 frag(O i):SV_Target{
    float2 uv=i.uv,p=(uv-.5)*_Frame.zw+_Frame.xy;
    float3 paper=clamp(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,.32+uv*.36).rgb,.74,1);
    float grain=hash(floor(i.pos.xy)+_Seed)-.5;
    float fibre=clamp((paper.g-.84)*9+(paper.r-paper.g-.073)*6,-.5,.5);
    float flow=smoothstep(.34,1.64,_TimeArt),drop=smoothstep(1.27,1.76,_TimeArt);
    float2 v=p-_Pool[5].zw;
    float r2=dot(v,v),rd=.041*drop;
    float core=1-smoothstep(rd-.024,rd+.021,r2+.05*fb(p*8)+.012*grain);
    p=_Pool[5].zw+v*sqrt(saturate(1-rd/max(.00001,r2)));
    [loop]for(int j=_N-1;j>=0;j--){
        float4 a=_Force[j],b=_Shape[j];
        float2 q=p-a.xy;
        float z=b.x*flow;
        if(b.z==0){
            float2 m=a.zw-a.xy;
            p-=z*m/max(.01,length(m))*b.y/(dseg(p,a.xy,a.zw)+b.y);
        }else{
            float rad=length(q);
            float ang=-z*b.y/(abs(rad-b.z)+b.y);
            float w=smoothstep(b.w-.48,b.w+.45,dot(q,a.zw)/max(rad,.001));
            w=smoothstep(b.w-.48,b.w+.45,dot(rot(q,.5*ang*w),a.zw)/max(rad,.001));
            p=a.xy+rot(q,ang*w);
        }
    }
    float2 dx=ddx(p),dy=ddy(p);
    float aa=min(.42,length(fwidth(p))*.44);
    float2 q=p+float2(fb(p*.89),fb(p*.87+13))*1.39;
    q+=.17*float2(fb(p*4+_Seed),fb(p*4-_Seed))+.022*(grain+fibre);
    float3 sum=0;float mass=0,peak=0;
    [unroll]for(int j=0;j<6;j++){
        float4 a=_Pool[j],b=_Route[j*2],c=_Route[j*2+1];
        float d=dseg(q,a.xy,a.zw);
        float tail=min(dseg(q,b.xy,b.zw),min(dseg(q,b.zw,c.xy),dseg(q,c.xy,c.zw)));
        d=min(d,tail*1.42+.24);
        float size=_Radius*(.76+.36*noise(a.xy*4))*smoothstep(.006*j,.55+.048*j,_TimeArt);
        float t=d/max(.001,size);
        float w=exp2(-t*t*2.75);
        mass+=w;peak=max(peak,w);
        sum+=km(_Ink[j].rgb)*w*w*w;
    }
    float contact=0;
    [loop]for(int k=0;k<_H;k++)contact=max(contact,1-smoothstep(.04,.62,dseg(q,_Hit[k].xy,_Hit[k].zw)));
    float m=max(peak,mass*.34)+contact*.19*smoothstep(0,.42,_TimeArt);
    float3 ks=sum/max(.000001,pow(peak,2.6)+.04*mass);
    float3 col=1/(1+ks+sqrt(ks*(ks+2)));
    float edge=1-smoothstep(.01,.09+aa,abs(m-.118));
    float den=smoothstep(.038,.24+aa,m+.031*(grain+fibre))*smoothstep(0,.22,_TimeArt);
    float wet=saturate(.65+.62*peak+.25*edge+.39*fb(q*3)+.08*grain-.17*_Media.y);
    col*=1-edge*(.19+.5*_Media.y);
    // Dominant left singular vector of the inverse map.
    float2 g=float2(dx.x*dx.x+dy.x*dy.x-dx.y*dx.y-dy.y*dy.y,2*(dx.x*dx.y+dy.x*dy.y));
    float angle=.5*atan2(g.y,g.x+1e-9);
    float2 axis=float2(cos(angle),sin(angle));
    
    float stretch=length(dx)+length(dy);
    float ridges=noise(p*float2(9,2)+axis*.21+_Seed);
    float comb=noise(p*float2(2,19)+rot(axis,1)*.26+_Seed);
    float bristle=lerp(.5,lerp(ridges,comb,abs(axis.y)),1-smoothstep(.075,.32,stretch));
    float cracks=smoothstep(.55,.84,bristle+.22*grain)*(1-smoothstep(.05,.24,stretch));
    col=lerp(col,col*.47+.54,cracks*.53);
    float height=(.47*bristle+.23*peak+.035*grain)*den;
    float light=clamp((ddx(height)-ddy(height))*1.68,-.38,.38)*_Media.x*(1-smoothstep(.07,.38,aa));
    col=col*(1+light)+max(0,light)*.35;
    float flecks=smoothstep(.67,.83,noise(v*26)+grain*.25)*(1-smoothstep(.04,.34,r2));
    core=saturate(core+flecks);
    col=lerp(col,_Accent.rgb*(.9+.24*grain+.25*fb(v*5)),core*drop);
    den=max(den,core*drop)*(1-_Empty);
    col=lerp(paper,col,den*wet);
    if(_Mono>.5)col=dot(col,float3(.2126,.7152,.0722)).xxx;
    return half4(col,den);
}
ENDHLSL
}}}
