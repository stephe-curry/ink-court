Shader "Court/PaperPrint"{
Properties{_MainTex("Original",2D)="white"{}}
SubShader{Pass{
ZTest Always ZWrite Off Cull Off
CGPROGRAM
#pragma vertex vert_img
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
float4 frag(v2f_img i):SV_Target{
 float4 a=tex2D(_MainTex,i.uv);
 float gray=dot(a.rgb,float3(.28,.62,.10));
 float tooth=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00583))));
 float3 color=lerp(a.rgb,gray.xxx,.34)*float3(.98,.946,.88);
 return float4(color,a.a*(1-gray*.58)*(.91+.09*tooth));
}
ENDCG
}}}
