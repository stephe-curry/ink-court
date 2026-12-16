Shader "Court/Paper"{
 Properties { _Kind("Type",Float)=0 _Hit("Light",Float)=0 _Gone("Wash",Float)=0 }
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
 float _Hit,_Gone,_Kind;
 half4 frag(O i):SV_Target{
 float l=abs(dot(normalize(i.n),normalize(float3(-0.4,1,-.3))));
 float t=.55+.36*smoothstep(.25,.52,l)+.28*smoothstep(.72,.95,l);
 float grain=frac(52.982*frac(dot(floor(i.p.xy*.75),float2(.06711,.00583)))); clip(grain+0.001-_Gone*1.01); float3 cloth=i.c.rgb;
 if(_Kind==1){
    float edge=1-abs(dot(normalize(i.n),normalize(float3(0,.79,-.61))));
    float ember=smoothstep(.56,.94,edge+.16*grain)+.46*_Hit;
    cloth=lerp(cloth,float3(.52,.031,.009),saturate(ember));
 }
 if(_Kind==3)cloth*=.31;
 return half4(lerp(cloth*t*(.79+.34*grain),float3(.85,.74,.63),_Hit*(.45+.55*l)),1);}
 ENDHLSL
 }}}
