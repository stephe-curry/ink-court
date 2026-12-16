Shader "Court/Backdrop" {
Properties{_MainTex("Court",2D)="white"{} _Wash("Pigment",2D)="black"{}}
SubShader {Pass {
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 p:POSITION;float2 uv:TEXCOORD0;};
struct O{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float2 paper:TEXCOORD1;};
float2 _PaperScale;
half _Settled;
O vert(V v){
    O o;
    o.p=TransformObjectToHClip(v.p.xyz);
    o.uv=v.uv;
    float3 ws=TransformObjectToWorld(v.p.xyz);
    o.paper=mul((float3x3)UNITY_MATRIX_V,ws).xy*_PaperScale+.5;
    return o;
}
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_Wash); SAMPLER(sampler_Wash);
half4 frag(O i):SV_Target{
    half4 base=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    // Grain and tide lines follow the existing paper fibres.
    half fibre=saturate(.5+(base.r-base.g-.073)*6+(base.g-.84)*2.4);
    float2 p=i.paper;
    float2 ripple=sin(p.yx*float2(153,177)+sin(p.xy*63)*3);
    p+=(ripple*.00094+(fibre-.5)*.003);
    half wet=SAMPLE_TEXTURE2D(_Wash,sampler_Wash,p).r;
    half edge=saturate(1-abs(wet-.21)*9);
    half pool=saturate(wet*1.15+edge*.18);
    half blue=saturate(.46+.30*ripple.y+.25*sin(p.x*47+p.y*22));
    half3 color=lerp(half3(.06,.53,.39),half3(.012,.23,.41),blue);
    half tint=min(.34h,pool*(.26h+.08h*_Settled)*(.83h+.34h*fibre));
    base.rgb=lerp(base.rgb,base.rgb*color,tint);
    return base;
}
ENDHLSL
}}}
