Shader "Court/PaintStroke" {
Properties{_MainTex("Field",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline"}Pass{
Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha ColorMask RGB
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Bristle.hlsl"
struct V{float4 pos:POSITION;float2 uv:TEXCOORD0;float2 attr:TEXCOORD1;};
struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 attr:TEXCOORD1;float2 paper:TEXCOORD2;};
float4 _Frame,_Media;
float _Seed,_TimeArt,_Mono,_Empty;
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
O vert(V v){
    O o;o.uv=v.uv;o.attr=v.attr;
    o.paper=(v.pos.xy-_Frame.xy)/_Frame.zw+.5;
    o.pos=float4((o.paper-.5)*float2(2,-2),0,1);
    return o;
}
half4 frag(O i):SV_Target{
    float d=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.paper).a;
    float x=i.uv.x,y=i.uv.y,t=i.attr.y;
    float grain=hash(floor(i.pos.xy));
    float2 p=float2(x,y)+_Seed;
    float v=y+.14*(noise(p*float2(8,4))-.5);
    float edge=abs(v),hair=noise(float2(8*x,43*v)+_Seed),pool=noise(p*float2(12,5));
    float dry=.36*x+.19*_Empty+.13*_Media.z;
    float body=1-edge+.72*(hair-.5)+.56*(pool-.5)+.31*(grain-.5)-dry;
    float alpha=max(smoothstep(.02,.28,body),.27*saturate(1-edge));
    float white=smoothstep(.22,.48,d+.06*(pool-.5));
    float3 ink=float3(.007,.012,.024)+.043*pool*hair+.055*_Empty*max(0,ddx(hair)-ddy(hair));
    float3 col=lerp(ink,float3(.994,.989,.95),white);
    if(_Empty>.5)col=lerp(col,float3(.29,.42,.46),smoothstep(.61,1,edge));
    float sliver=1-smoothstep(.013,.055,abs(v-.63+.06*pool));
    alpha*=1-sliver*smoothstep(.15,.78,x);
    alpha*=1-smoothstep(.74,1,edge);
    if(t==1){
        float thread=(1-smoothstep(.013,.083,abs(v+.28)))*smoothstep(.34,.51,pool);
        col=lerp(col,float3(.81,.038,.008),thread);alpha=max(alpha,thread);
    }
    if(t==2){alpha=.8*(1-smoothstep(.22,.97,edge));col=ink;}
    if(t==3){alpha=.91-.42*step(.82,grain);col=float3(.65,.03,.008);}
    if(_Mono>.5)col=dot(col,float3(.2126,.7152,.0722)).xxx;
    alpha*=smoothstep(i.attr.x,i.attr.x+.105,_TimeArt);
    return half4(col,alpha);
}
ENDHLSL
}}}
