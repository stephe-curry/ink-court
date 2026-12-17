Shader "Court/Stroke" {
 Properties { _Warning("Warning",Float)=0
 _Impasto("Relief",Range(0,1))=.15
 _Opacity("Ink load",Float)=1
 _Mask("Reserve figures",Float)=0
 _MineralWeight("Density",Float)=0 _Mineral("Pigment",Vector)=(0,0,0,0)
 _Fade("Wash",Float)=0 _Seed("Seed",Float)=0 _Cut("Cut",Float)=-1
 _Batch("Batch",Float)=0 }
 SubShader { Tags { "Queue"="Transparent+2" "RenderType"="Transparent" }
 Pass { Stencil { Ref 0 ReadMask [_Mask] Comp Equal }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 float _ImpactFlash,_ImpactMode;
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 p:POSITION;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;float4 c:COLOR;};
 struct O {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;float4 c:COLOR;};
 O vert(V v){O o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;o.uv2=v.uv2;o.c=v.c;return o;}
 float _Impasto,_Warning,_Batch;float4 _Mineral; float _MineralWeight;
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
 // Single-lookup C1 analytical value noise + gradient (zero ddx/ddy pixel hatching).
 float3 noiseGrad(float2 p) {
    float2 i=floor(p),f=frac(p);
    float2 u=f*f*(3.0-2.0*f);
    float2 du=6.0*f*(1.0-f);
    float a=hash(i);
    float b=hash(i+float2(1,0));
    float c=hash(i+float2(0,1));
    float d=hash(i+float2(1,1));
    float k0=a, k1=b-a, k2=c-a, k3=a-b-c+d;
    float val=k0+k1*u.x+k2*u.y+k3*u.x*u.y;
    float2 grad=du*float2(k1+k3*u.y, k2+k3*u.x);
    return float3(val, grad);
 }
 half4 frag(O i):SV_Target {
    float x=i.uv.x,y=(i.uv.y-.5)*1.33+.5;
    float seed=_Batch>0.5?i.uv2.x:_Seed;
    float3 mineralCol=_Batch>0.5?i.c.rgb:_Mineral.rgb;
    float mineralWt=_Batch>0.5?saturate(i.uv2.y):_MineralWeight;
    float opacity=_Batch>0.5?(i.c.a*_Opacity):_Opacity;
    // Batched soft-wash dab mode (uv2.y < 0 encodes soft wet-on-wet watercolor dab/petal/mist/mote).
    // Zero trig and zero discard so Apple Silicon TBDR stays at peak throughput.
    if(_Batch>0.5&&i.uv2.y<0.0){
        float2 d=(i.uv-0.5)*2.0;
        float tex=noise(i.uv*5.5+seed);
        float dist=sqrt(dot(d,d))+(tex-0.5)*0.24;
        float softness=saturate(-i.uv2.y);
        float core=1.0-smoothstep(0.18*(1.0-softness*0.7),0.96,dist);
        float washEdge=smoothstep(0.35,0.85,dist)*(1.0-smoothstep(0.85,1.06,dist));
        float a=saturate(core*(0.78+0.26*tex)+washEdge*0.24*(1.0-softness*0.5));
        float3 col=mineralCol*(0.88+0.20*tex);
        col=lerp(col,col*0.80,washEdge*(1.0-softness)*0.55);
        float3 flashCol=lerp(float3(1,.965,.86),float3(.79,.021,.004),_ImpactMode);
        col=lerp(col,flashCol,_ImpactFlash*(1-step(.35,col.r)));
        return half4(col,a*opacity);
    }
    float2 p=float2(x,y)+seed;
    float3 ng=noiseGrad(p*float2(4.0,2.2));
    float pool=ng.x;
    float v=y+.068*(pool-.5)+.028*sin(10*x+seed);
    float2 q=float2(p.x,v+seed);
    float fiber=noise(q*float2(5.0,13.0));
    float grain=noise(q*float2(13.0,7.5));
    float edge=abs(2*v-1);
    // Wet-on-wet shallow-ochre / pale ink outer halo bleeding softly into rice paper.
    float haloBand=smoothstep(0.42,0.92,edge)*(1.0-smoothstep(0.92,1.38,edge));
    float halo=0.22*haloBand*(0.65+0.35*pool)*smoothstep(0.0,0.09,x)*smoothstep(0.0,0.09,1.0-x);
    // Calligraphic dry-brush flying-white (飞白) bristle modulation reusing fiber/grain (zero extra noise lookup).
    float bristle=_Batch>0.5?((fiber-0.5)*0.55+sin(y*38.0+seed*3.1)*0.22*(1.0-fiber)):0.0;
    float coverage=1.05-edge+(fiber-.5)*0.96+(grain-.5)*0.30+(pool-.48)*0.55+bristle;
    float dry=.30+.38*smoothstep(.20,.78,x)+.46*_Fade+(_Batch>0.5?.08*smoothstep(.35,.92,x):0.0);
    coverage+=.14*sin(x*9+seed);
    float body=smoothstep(dry-.16,dry+.12,coverage);
    float wash=.32*saturate(1-edge*1.08+.38*(pool-.5));
    float alpha=max(body,wash)*smoothstep(0,.075,x)*smoothstep(0,.045,1-x)*saturate(4.5-4.2*edge);
    float flank=(v-.5)*2;
    float ridges=abs(flank)-.92-.12*sin(8*x+seed)-.07*pool;
    float split=(1-smoothstep(.022,.095,abs(ridges)))*smoothstep(.34,.66,fiber);
    float outer=smoothstep(.54,.92,edge)*(1-smoothstep(1.08,1.34,edge));
    float wet=.28*(1-smoothstep(.10,.96,edge))*(1-smoothstep(.22,.56,x));
    alpha=max(alpha,(wet+outer*.68*split)*smoothstep(0,.12,x)*smoothstep(0,.20,1-x));
    alpha=max(alpha,halo);
    alpha*=1-smoothstep(.12,1,_Fade+.19*x*_Fade);
    float gray=.012+.048*grain*grain+.085*pool*edge+_Fade*.16;
    float3 pigment=float3(gray,gray*.94,gray*.97);
    if(_Batch<0.5){
        if(_Cut==0){
            alpha=max(alpha,.92*(1-smoothstep(.04,.13,abs(flank+.18)))*sin(3.14159*x)*(1-_Fade));
        }else if(_Cut==1){
            float gap=abs(flank-.12*sin(8*x)-.06*grain);
            float mist=smoothstep(.06,.35,x)*(1-smoothstep(.68,1,x));
            alpha=max(alpha,.34*mist*(1-_Fade)*(1-smoothstep(.35,1,abs(flank))))*smoothstep(.07,.25,gap);
            pigment=lerp(pigment,float3(.10,.19,.18),smoothstep(.01,.45,flank));
        }else if(_Cut==2){
            float thread=(1-smoothstep(.025,.105,abs(flank+.36)))*smoothstep(.24,.52,fiber);
            float w2=saturate(1-abs(flank)*1.25)*sin(3.14159*x);
            alpha=max(alpha,.78*w2*(1-_Fade));
            pigment=lerp(pigment,float3(.59,.037,.009),thread);
            alpha=max(alpha,thread*(1-_Fade)*sin(3.14159*x));
        }
    }
    float tint=mineralWt*saturate(.24+edge*1.35+.24*fiber);
    pigment=lerp(pigment,mineralCol*(.84+.18*pool),tint);
    if(mineralCol.r>.96&&mineralCol.g>.86&&mineralWt>.5){
        pigment=lerp(float3(.1,.084,.063),float3(1,.965,.88),1-smoothstep(.39,.93,edge));
        alpha=max(alpha,.91*sin(3.14159*x)*(1-smoothstep(.15,.4,edge)));
    }
    // Analytical smooth sculptural impasto relief normal (arched ridge + low-frequency oil wave).
    float arch=smoothstep(0.0,0.72,1.0-edge);
    float dArchDy=-sign(flank)*smoothstep(0.02,0.72,1.0-edge)*(1.0-smoothstep(0.70,0.95,1.0-edge))*1.85;
    float hC=arch*(0.62+0.38*pool);
    float dhdx=arch*0.38*ng.y*0.85;
    float dhdy=dArchDy*(0.62+0.38*pool)+arch*0.38*ng.z*0.75;
    float3 N=normalize(float3(-dhdx*2.4,-dhdy*2.4,1.0));
    float light=dot(N,normalize(float3(-.42,.74,.52)));
    float3 creamRidge=mineralCol.b>mineralCol.r?float3(.975,.958,.905):(mineralCol.g<.12?float3(1.0,.885,.74):float3(1.0,.965,.875));
    float3 baseInk=lerp(pigment,mineralCol,saturate(mineralWt*(.45+.50*pool)));
    float3 relief=baseInk*(.44+.72*saturate(light))*(1-.18*smoothstep(.72,.96,edge));
    float ridgeMask=smoothstep(.64,.90,light)*smoothstep(.24,.64,hC);
    relief=lerp(relief,creamRidge,ridgeMask*0.92);
    float3 haloTint=lerp(float3(.48,.46,.43),lerp(mineralCol,float3(.95,.92,.85),.55),mineralWt);
    relief=lerp(relief,haloTint,haloBand*0.52);
    pigment=lerp(pigment,relief,_Impasto);
    float3 flashInk=lerp(float3(1,.965,.86),float3(.79,.021,.004),_ImpactMode);
    pigment=lerp(pigment,flashInk,_ImpactFlash*(1-_Warning)*(1-step(.99,mineralWt)*step(.9,mineralCol.r)*_ImpactMode));
    return half4(pigment,alpha*opacity);
 }
 ENDHLSL
 }}}