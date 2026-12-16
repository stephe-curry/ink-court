Shader "Court/Paper"{
 Properties { _Hit("Light",Float)=0 _Gone("Wash",Float)=0 }
 SubShader { Pass {
 Stencil { Ref 32 WriteMask 32 Comp Always Pass Replace }
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 p:POSITION;float4 c:COLOR;float3 n:NORMAL;};
 struct O {float4 p:SV_POSITION;float4 c:COLOR;float3 n:TEXCOORD0;};
 O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.n=TransformObjectToWorldNormal(v.n);o.c=v.c;return o;}
 float _Hit,_Gone;
 half4 frag(O i):SV_Target{
 float l=abs(dot(normalize(i.n),normalize(float3(-0.4,1,-.3))));
 float t=.55+.36*smoothstep(.25,.52,l)+.28*smoothstep(.72,.95,l);
 float grain=frac(52.982*frac(dot(floor(i.p.xy*.75),float2(.06711,.00583)))); clip(grain+0.001-_Gone*1.01); return half4(lerp(i.c.rgb*t*(.79+.34*grain),float3(.85,.74,.63),_Hit*(.45+.55*l)),1);}
 ENDHLSL
 }}}
