Shader "Court/PaintStroke" {
Properties{_MainTex("Paper",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline"}Pass{
Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha ColorMask RGB
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Bristle.hlsl"
struct V{float4 pos:POSITION;float2 uv:TEXCOORD0;float2 attr:TEXCOORD1;};
struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 attr:TEXCOORD1;float2 paper:TEXCOORD2;};
float4 _Frame,_Mount;
float _Seed,_TimeArt,_Mono,_Empty,_Style;
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
O vert(V v){
    O o;o.uv=v.uv;o.attr=v.attr;
    o.paper=(v.pos.xy-_Frame.xy)/_Frame.zw*_Mount.zw+_Mount.xy;
    o.pos=float4((o.paper-.5)*float2(2,-2),0,1);
    return o;
}
half4 frag(O i):SV_Target{
    float x=i.uv.x,y=i.uv.y;
    float grain=hash(floor(i.pos.xy));
    float pool=noise(float2(12*x,4*y)+_Seed);
    float v=y+.13*(pool-.5),hair=noise(float2(9*x,41*v)+_Seed);
    float edge=abs(v);
    float3 paper=clamp(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,.32+i.paper*.36).rgb,.74,1);
    float3 col=paper;
    float a;
    if(i.attr.y==3){
        float2 q=float2(2*x-1,y)+.063*(grain-.5);
        float d=max(abs(q.x),abs(q.y));
        float groove=min(max(abs(q.x+.31),abs(q.y+.22)-.34),max(abs(q.y-.35),abs(q.x-.16)-.43));
        float cut=1-smoothstep(.064,.18,groove);
        a=(1-smoothstep(.86,1,d))*(1-cut)*(.95-.61*step(.86,grain));
        col=float3(.58,.032,.012);
    }else if(_Style>1.5||_Empty>.5){
        float body=1-edge+.75*(hair-.5)+.63*(pool-.5)+.33*(grain-.5)-.41*x-.14;
        a=max(smoothstep(.016,.34,body),.19*saturate(1-edge));
        a*=1-smoothstep(.76,1,edge);
        col=float3(.008,.013,.022)+.05*pool*hair+.046*max(0,ddx(hair)-ddy(hair));
        col=lerp(col,float3(.18,.24,.26),smoothstep(.55,1,edge));
    }else{
        float ridge=1-smoothstep(.013,.19,abs(v-.52));
        col=paper*(1+ridge*.074);
        a=(1-smoothstep(.06,.82,edge))*(.35+.29*pool+.18*hair);
        a+=ridge*.13;
        a*=(_Style<.5?.92:.67)*smoothstep(0,.18,x)*smoothstep(0,.22,1-x);
    }
    if(_Mono>.5)col=dot(col,float3(.2126,.7152,.0722)).xxx;
    return half4(col,a*smoothstep(i.attr.x,i.attr.x+.105,_TimeArt));
}
ENDHLSL
}}}
