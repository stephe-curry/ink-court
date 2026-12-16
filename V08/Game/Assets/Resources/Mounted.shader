Shader "Court/Mounted"{
Properties{_MainTex("Print",2D)="white"{}}
SubShader{Pass{ZTest Always Cull Off ZWrite Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 pos:POSITION;float2 uv:TEXCOORD0;};
struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
O vert(V v){O o;o.pos=TransformObjectToHClip(v.pos.xyz);o.uv=v.uv;return o;}
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
float4 _Hero;
half4 frag(O i):SV_Target{
    half3 ink=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
    float2 p=(i.uv-_Hero.xy)*float2(1280,720);
    if(abs(p.x)<15&&abs(p.y)<30){
        float brim=abs(p.x-.8)+2.1*abs(p.y-17+.12*p.x);
        float robe=abs(p.x+.15*(p.y-10))-.18*(15-p.y);
        float d=min(max(brim-9,15-p.y-.12*p.x),max(robe-2.4,abs(p.y-9)-6));
        d=min(d,max(abs(abs(p.x)-1.83)-.81,abs(p.y-2.3)-2.4));
        d=min(d,max(abs(p.y-8-.37*p.x)-.55,abs(p.x+5)-6.8));
        ink=lerp(ink,half3(.015,.022,.028),.86*_Hero.z*(1-smoothstep(-.55,.55,d)));
    }
    return half4(ink,1);
}
ENDHLSL
}}}
