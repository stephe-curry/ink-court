Shader "Court/Ink"{
 Properties { _Mask("Reserve figures",Float)=0
 _Opacity("Opacity",Float)=1 }
 SubShader{
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass{
 Stencil { Ref 0 ReadMask [_Mask] Comp Equal }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 p:POSITION;float4 c:COLOR;};
 struct O {float4 p:SV_POSITION;float4 c:COLOR;};
 O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.c=v.c;return o;}
 float _Opacity;
 half4 frag(O i):SV_Target{return half4(i.c.rgb,i.c.a*_Opacity);}
 ENDHLSL
 }}}
