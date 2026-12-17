Shader "Court/AlbumInk"{
 Properties{_MainTex("Ink painting",2D)="white"{}}
 SubShader{Tags{"Queue"="Transparent-4" "RenderType"="Transparent"}
 Pass{
 Stencil { Ref 0 ReadMask 32 Comp Equal }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V{float4 p:POSITION;float2 uv:TEXCOORD0;};
 struct O{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
 float4 _Wash;
 O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;return o;}
 half4 frag(O i):SV_Target{
    float4 ink=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    return ink*_Wash;
 }
 ENDHLSL
 }}}
