Shader "Court/FlightSilk"{
 Properties { _Hit("Light",Float)=0 _Gone("Wash",Float)=0 }
 SubShader { Pass {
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
 float3 n=normalize(i.n);
 float light=abs(dot(n,normalize(float3(-.45,.94,-.36))));
 float rim=pow(1-saturate(abs(dot(n,GetWorldSpaceNormalizeViewDir(float3(0,0,0))))),3);
 float shade=.48+.34*smoothstep(.12,.72,light)+.29*smoothstep(.53,1.0,light);
 float grain=frac(52.982*frac(dot(floor(i.p.xy),float2(.06711,.00583))));
 return half4(i.c.rgb*(shade+.085*(grain-.5))*(1-.33*rim)+float3(.014,.011,.010)*(1-light),1);
 }
 ENDHLSL
 }}}
