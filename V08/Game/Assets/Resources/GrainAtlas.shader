Shader "Court/GrainAtlas" {
Properties{_MainTex("Paper",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline"}Pass{
Cull Off ZTest Always ZWrite Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Bristle.hlsl"
struct V{float4 pos:POSITION;float2 uv:TEXCOORD0;};
struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
O vert(V i){O o;o.pos=TransformObjectToHClip(i.pos.xyz);o.uv=i.uv;return o;}
float2 rnd(float2 p,float size){
    p=p-size*floor(p/size);
    return float2(hash(p),hash(p+147.37));
}
float2 tile(float2 uv,float size){
    float2 p=uv*size,b=floor(p),t=frac(p);t=t*t*(3-2*t);
    return lerp(lerp(rnd(b,size),rnd(b+float2(1,0),size),t.x),
      lerp(rnd(b+float2(0,1),size),rnd(b+1,size),t.x),t.y);
}
half4 frag(O i):SV_Target{
    float2 p=i.uv;
    return half4(.51*tile(p,12)+.26*tile(p,24)+.14*tile(p,48)+.09*tile(p,96),tile(p,20).x,hash(floor(p*512)));
}
ENDHLSL
}}}
