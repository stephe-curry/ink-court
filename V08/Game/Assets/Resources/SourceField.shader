Shader "Court/SourceField" {
Properties{_MainTex("Paper",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline"}Pass{
Cull Off ZTest Always ZWrite Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Bristle.hlsl"
struct V{float4 pos:POSITION;};
struct O{float4 pos:SV_POSITION;half4 wash:TEXCOORD0;};

TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);
float4 _Pool[6],_Route[12],_HX[4],_HY[4],_HDX[4],_HDY[4],_HL[4],_Bounds,_Color[6],_Ink[6],_Spread[6],_Accent,_Wind;
float _Radius,_Empty;
int _H;
float ds(float2 p,float2 a,float2 b){
    float2 v=b-a,r=p-a;
    r-=v*saturate(dot(r,v)/max(1e-5,dot(v,v)));
    return dot(r,r);
}
half4 bake(float2 uv){
    if(_Empty>.5)return 0;
    float2 world=(uv-.5)*float2(24,13.5);
    if(any(world<_Bounds.xy)||any(world>_Bounds.zw))return 0;
    float2 f=SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,world*.071+_Wind.zw,0).rg-.5;
    float2 q=world+f*1.85;
    half3 sum=0,veil=0;half bridge=0;
    half mass=0,sumW=0,peak=0;
    [unroll]for(int k=0;k<6;k++){
        float4 a=_Pool[k],b=_Route[k*2],c=_Route[k*2+1],s=_Spread[k];
        float2 p=q+s.xy*dot(q-a.xy,s.xy)*(s.w-1);
        float d=ds(p,a.xy,a.zw);
        float trail=min(ds(q,b.xy,b.zw),min(ds(q,b.zw,c.xy),ds(q,c.xy,c.zw)));
        d=min(d,trail*1.83+.24);
        float size=_Radius*s.z;
        half w=exp2(-2.9*d/(size*size));
        mass+=w;peak=max(peak,w);
        half weight=w*sqrt(w);
        sumW+=weight;
        sum+=_Ink[k].rgb*weight;
        if(k==1||k==4){bridge+=weight;veil+=_Color[k].rgb*weight;}
    }
    half4 nearest=4;
    [unroll]for(int j=0;j<4;j++){
        float4 x=q.x-_HX[j],y=q.y-_HY[j];
        float4 t=clamp(x*_HDX[j]+y*_HDY[j],0,_HL[j]);
        x-=t*_HDX[j];y-=t*_HDY[j];
        nearest=min(nearest,x*x+y*y);
    }
    half contact=saturate(1-min(min(nearest.x,nearest.y),min(nearest.z,nearest.w))*2.8);
    half den=saturate(max(peak,.34*mass)+.16*contact);
    float3 ks=sum/max(.0001,sumW);
    half3 col=1/(1+ks+sqrt(ks*(ks+2)));
    // A transparent transition glaze on the dried KM ground.
    float ratio=bridge/max(sumW,.0001);
    col=lerp(col,veil/max(bridge,.0001),smoothstep(.19,.64,ratio+.18*f.x)*.76);
    // The last guest's warm wash is deposited along the knockback, before advection.
    float4 a=_Pool[5];float2 v=a.zw-a.xy;
    float2 t=q+f*.8-a.xy;
    float2 u=normalize(v+1e-5);
    float2 brush=float2(dot(t,u)*.67,dot(t,float2(-u.y,u.x))*1.74);
    half glow=exp2(-1.7*dot(brush,brush))*saturate(.84+f.y);
    col=lerp(col,_Accent.rgb,glow);
    return half4(col,den);
}
// Evaluate broad guest deposits at mesh nodes, rasterize once into the bilinear 512 x 288 field.
O vert(V i){
    O o;
    o.pos=float4((i.pos.xy-.5)*float2(2,-2),0,1);
    o.wash=bake(i.pos.xy);
    return o;
}
half4 frag(O i):SV_Target{return i.wash;}
ENDHLSL
}}}
