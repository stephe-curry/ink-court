Shader "Court/Backdrop" {
Properties{_MainTex("Court",2D)="white"{}}
SubShader {Pass {
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 p:POSITION;float2 uv:TEXCOORD0;};
struct O{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;return o;}
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
half4 frag(O i):SV_Target{return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);}
ENDHLSL
}}}
