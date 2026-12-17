Shader "Court/ShadowInk"{
 SubShader{Tags {"Queue"="Transparent-9" "RenderType"="Transparent"}
 Pass { Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Stencil {Ref 0 ReadMask 32 Comp Equal}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;};
 struct O{float4 p:SV_POSITION;float f:TEXCOORD0;};
 O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.f=abs(TransformObjectToWorldNormal(v.n).y)*.45+v.c.r*.55;return o;}
 half4 frag(O i):SV_Target{
    float grain=frac(52.982*frac(dot(floor(i.p.xy),float2(.06711,.00583))));
    return half4(float3(.018,.020,.025)+i.f*float3(.063,.068,.07),.74+.15*grain-.13*i.f);
 }
 ENDHLSL
 }}
}
