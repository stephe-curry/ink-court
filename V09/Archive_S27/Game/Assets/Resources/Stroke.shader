Shader "Court/Stroke" {
 Properties { _Warning("Warning",Float)=0
 _Impasto("Relief",Range(0,1))=.15
 _Opacity("Ink load",Float)=1
 _Mask("Reserve figures",Float)=0
 _MineralWeight("Density",Float)=0 _Mineral("Pigment",Vector)=(0,0,0,0)
 _Fade("Wash",Float)=0 _Seed("Seed",Float)=0 _Cut("Cut",Float)=-1 }
 SubShader { Tags { "Queue"="Transparent+2" "RenderType"="Transparent" }
 Pass { Stencil { Ref 0 ReadMask [_Mask] Comp Equal }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 float _ImpactFlash,_ImpactMode;
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 p:POSITION;float2 uv:TEXCOORD0;};
 struct O {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;return o;}
 float _Impasto,_Warning;float4 _Mineral; float _MineralWeight;
 float _Fade,_Seed,_Cut,_Opacity;
 float hash(float2 v) {
    float3 p = frac(v.xyx*float3(.1031,.1030,.0973));
    p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
 }
 float noise(float2 p) {
    float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
 }
 half4 frag(O i):SV_Target {
    float x=i.uv.x,y=(i.uv.y-.5)*1.33+.5;
    float paper=hash(floor(i.p.xy));
    float2 p=float2(x,y)+_Seed;
    float pool=noise(p*float2(8,4));
    float v=y+.115*(noise(p*float2(16,6))-.5)+.043*sin(14*x+_Seed);
    float2 q=float2(p.x,v+_Seed);
    float fiber=noise(q*float2(6,24));
    float grain=noise(q*float2(42,18));
    float hair=noise(q*float2(9,51));
    float edge=abs(2*v-1);
    float coverage=1.03-edge + (fiber-.52)*1.52+(grain-.5)*.58+(hair-.5)*.58+(pool-.48)*.7;
    float dry=.31+.42*smoothstep(.19,.76,x)+.45*_Fade;
    coverage+=.26*(noise(q*float2(25,8))-.5)+.19*sin(x*11+_Seed);
    float body=smoothstep(dry-.14,dry+.1,coverage+.19*(paper-.5));
    float wash=.30*saturate(1-edge*1.15+.45*(pool-.5));
    float alpha=max(body, wash)*smoothstep(0,.075,x)*smoothstep(0,.045,1-x)*saturate(5-5*edge);
    // Split fibres pull away from the wet core, then taper into broken dry marks.
    float flank=(v-.5)*2;
    float ridges=abs(flank)-.93-.14*sin(9*x+_Seed)-.08*pool;
    float split=(1-smoothstep(.013,.072,abs(ridges)))*smoothstep(.32,.62,grain+.12*fiber);
    float spatter=smoothstep(.705,.84,noise(q*float2(66,24))+.14*(paper-.5));
    float outer=smoothstep(.56,.9,edge)*(1-smoothstep(1.1,1.32,edge));
    float wet=.26*(1-smoothstep(.12,.96,edge))*(1-smoothstep(.22,.52,x));
    alpha=max(alpha,(wet+outer*max(.78*split,.85*spatter))*smoothstep(0,.12,x)*smoothstep(0,.22,1-x));
    alpha*=1-smoothstep(.12,1,_Fade+.19*x*_Fade);
    float gray=.005+.056*grain*grain+.107*paper*edge+.07*pool*pool+_Fade*.18;
    float3 pigment=float3(gray,gray*.94,gray*.98);
    if(_Cut==0){
        // Thin wet leading edge.
        alpha=max(alpha,.92*(1-smoothstep(.04,.13,abs(flank+.18)))*sin(3.14159*x)*(1-_Fade));
    }else if(_Cut==1){
        // Two brush tips with an irregular paper-white channel.
        float gap=abs(flank-.12*sin(8*x)-.08*grain);
        float mist=smoothstep(.06,.35,x)*(1-smoothstep(.68,1,x));
        alpha=max(alpha,.34*mist*(1-_Fade)*(1-smoothstep(.35,1,abs(flank))))*smoothstep(.07,.25,gap);
        pigment=lerp(pigment,float3(.10,.19,.18),smoothstep(.01,.45,flank));
    }else if(_Cut==2){
        // A broken cinnabar filament inside the finishing wash.
        float thread=(1-smoothstep(.025,.105,abs(flank+.36)))*smoothstep(.22,.5,fiber);
        float wash=saturate(1-abs(flank)*1.25)*sin(3.14159*x);
        alpha=max(alpha,.78*wash*(1-_Fade));
        pigment=lerp(pigment,float3(.59,.037,.009),thread);
        alpha=max(alpha,thread*(1-_Fade)*sin(3.14159*x));
    }
    float tint=_MineralWeight*saturate(.21+edge*1.7+.26*fiber);
    pigment=lerp(pigment,_Mineral.rgb*(.76+.35*paper),tint);
    if(_Mineral.r>.97&&_Mineral.g>.86){
        pigment=lerp(float3(.1,.084,.063),float3(1,.965,.86),1-smoothstep(.39,.93,edge));
        alpha=max(alpha,.91*sin(3.14159*x)*(1-smoothstep(.15,.4,edge)));
    }
    float h=(.48*fiber+.27*hair+.16*pool+.09*grain)*saturate(1.35-edge);
    float3 N=normalize(float3(-ddx(h)*5,-ddy(h)*5,1));
    float light=dot(N,normalize(float3(-.45,.72,.55)));
    float3 ridge=_Mineral.b>_Mineral.r?float3(.956,.913,.823):(_Mineral.g<.1?float3(1,.815,.618):float3(1,.93,.73));
    float3 baseInk=lerp(pigment,_Mineral.rgb,saturate(_MineralWeight*(.37+.7*fiber)));
    float3 relief=baseInk*(.28+.92*saturate(light))*(1-.29*smoothstep(.68,.93,edge));
    relief=lerp(relief,ridge,smoothstep(.73,.984,light)*smoothstep(.24,.62,h));
    pigment=lerp(pigment,relief,_Impasto);
    float3 flashInk=lerp(float3(1,.965,.86),float3(.79,.021,.004),_ImpactMode);
    pigment=lerp(pigment,flashInk,_ImpactFlash*(1-_Warning)*(1-step(.99,_MineralWeight)*step(.9,_Mineral.r)*_ImpactMode));
    return half4(pigment,alpha*_Opacity);
 }
 ENDHLSL
 }}}
