Shader "Court/Backdrop" {
Properties{_MainTex("Court",2D)="white"{}}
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
half4 frag(O i):SV_Target{
    half3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,.32+i.uv*.36).rgb;
    return half4(clamp(c,.74,1),1);
}
ENDHLSL
}}}
