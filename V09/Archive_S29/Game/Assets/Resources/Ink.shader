Shader "Court/Ink"{
 Properties { _Mask("Reserve figures",Float)=0
 _Opacity("Opacity",Float)=1
 _Shadow("Ground Shadow",Float)=0 }
 SubShader{
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass{
 Stencil { Ref 0 ReadMask [_Mask] Comp Equal }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 float _ImpactFlash,_ImpactMode;
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 p:POSITION;float4 c:COLOR;};
 struct O {float4 p:SV_POSITION;float4 c:COLOR;};
 O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.c=v.c;return o;}
 float _Opacity,_Shadow;
 half4 frag(O i):SV_Target{
  float a=i.c.a*_Opacity*(1-_ImpactFlash*_Shadow);
  return half4(lerp(i.c.rgb,lerp(float3(1,.86,.65),float3(.65,.016,.003),_ImpactMode),_ImpactFlash*(1-step(.27,i.c.r))),a);
 }
 ENDHLSL
 }}}