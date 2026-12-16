Shader "Court/Paper"{
 Properties { _Kind("Type",Float)=0 _Hit("Light",Float)=0 _Gone("Wash",Float)=0 }
 SubShader { Pass {
 Stencil { Ref 32 WriteMask 32 Comp Always Pass Replace }
 Cull Off
 HLSLPROGRAM
 float _ImpactFlash,_ImpactMode;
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
 float3 c=lerp(cloth*t*(.79+.34*grain),float3(.85,.74,.63),_Hit*(.45+.55*l));
 float rim=1-abs(dot(normalize(i.n),normalize(float3(0,.79,-.61))));
 float3 fire=lerp(float3(1,.97,.86),float3(.87,.018,.005),smoothstep(.56,.8,rim+.13*grain+step(.9,_Hit)*.23));
 c=lerp(c,fire,step(.63,_Hit)*_Hit);
 return half4(lerp(c,lerp(fire,float3(.58,.01,.002)*(.24+rim),_ImpactMode),_ImpactFlash),1);}
 ENDHLSL
 }}}
