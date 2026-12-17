Shader "Court/Backdrop" {
Properties{_MainTex("Court",2D)="white"{}}
SubShader {Pass {
Cull Off
HLSLPROGRAM
float _ImpactFlash,_ImpactMode,_CombatMist,_ScrollActive;
float4 _PaperColor,_MainTex_TexelSize;
 #pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 p:POSITION;float2 uv:TEXCOORD0;};
struct O{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 screen:TEXCOORD1;float3 ground:TEXCOORD2;};
O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;
 o.screen=ComputeScreenPos(o.p);
 // Project the orthographic viewing ray onto y=0, independent of scroll speed.
 float3 world=TransformObjectToWorld(v.p.xyz);
 float3 view=UNITY_MATRIX_V[2].xyz;
 o.ground=world-view*(world.y/view.y);
 if(_ScrollActive>.5)o.uv.x=lerp(.5*_MainTex_TexelSize.x,1-.5*_MainTex_TexelSize.x,v.uv.x);
 return o;}
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
half4 frag(O i):SV_Target{half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
 if(_CombatMist>0 && _ImpactFlash<.5){
    float2 q=(i.screen.xy/i.screen.w-float2(.52,.44))/float2(.44,.40);
    float veil=_CombatMist*(1-smoothstep(.89,1.55,length(q)));
    float2 g=i.ground.xz;
    float2 f=floor(g*float2(12,51));
    float fibre=frac(52.982*frac(dot(f,float2(.06711,.00584))));
    float thread=sin(g.y*108+g.x*.21);
    float grain=(fibre-.5)*.024+.004*thread;
    c.rgb=lerp(c.rgb,_PaperColor.rgb+grain,veil);
 }
 return half4(lerp(c.rgb,lerp(float3(.00439,.00402,.00368),float3(1,.97,.92),_ImpactMode),_ImpactFlash),1);}
ENDHLSL
}}}
