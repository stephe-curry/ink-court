Shader "Court/Backdrop" {
Properties{_MainTex("Court",2D)="white"{}}
SubShader {Pass {
Cull Off
HLSLPROGRAM
float _ImpactFlash,_ImpactMode;
 #pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 p:POSITION;float2 uv:TEXCOORD0;};
struct O{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;return o;}
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
half4 frag(O i):SV_Target{half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
 return half4(lerp(c.rgb,lerp(float3(.00439,.00402,.00368),float3(1,.97,.92),_ImpactMode),_ImpactFlash),1);}
ENDHLSL
}}}
