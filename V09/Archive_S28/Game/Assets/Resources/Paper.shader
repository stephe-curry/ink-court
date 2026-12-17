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
 struct O {float4 p:SV_POSITION;float4 c:COLOR;float3 n:TEXCOORD0;float3 wp:TEXCOORD1;};
 O vert(V v){
    O o;
    o.p=TransformObjectToHClip(v.p.xyz);
    o.n=TransformObjectToWorldNormal(v.n);
    o.wp=TransformObjectToWorld(v.p.xyz);
    o.c=v.c;
    return o;
 }
 float _Hit,_Gone,_Kind;
 float hash2(float2 v){
    float3 p=frac(v.xyx*float3(.1031,.1030,.0973));
    p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
 }
 float noise2(float2 p){
    float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash2(i),hash2(i+float2(1,0)),f.x),lerp(hash2(i+float2(0,1)),hash2(i+1),f.x),f.y);
 }
 half4 frag(O i):SV_Target{
    float3 wn=normalize(i.n);
    float l=abs(dot(wn,normalize(float3(-0.4,1,-.3))));
    float t=.55+.36*smoothstep(.25,.52,l)+.28*smoothstep(.72,.95,l);
    float rim=1-abs(dot(wn,normalize(float3(0,.79,-.61))));
    // Smooth low-frequency ink-smoke dissolve (no checkerboard pixel mosaic).
    float n1=noise2(i.wp.xz*2.3+float2(i.wp.y*1.4,-i.wp.y*1.1));
    float n2=noise2(i.wp.xz*4.8-float2(i.wp.y*2.1,i.wp.y*1.7));
    float cloud=n1*.68+n2*.32;
    float dissolve=saturate(i.wp.y*.42)*.30+(1-rim)*.24+cloud*.62;
    clip(dissolve+0.008-_Gone*1.18);
    float smokeEdge=(1-smoothstep(0.0,0.16,dissolve-_Gone*1.18))*step(0.01,_Gone);
    float paperTex=.84+.24*n2;
    float3 cloth=i.c.rgb;
    bool isHero=_Kind<-0.5;
    if(_Kind>.5&&_Kind<1.5){
        float ember=smoothstep(.56,.94,rim+.14*n2)+.46*_Hit;
        cloth=lerp(cloth,float3(.52,.031,.009),saturate(ember));
    }
    if(_Kind>2.5)cloth*=.31;
    float3 c=cloth*t*paperTex;
    // Normal rice-paper hit flash: deep sculptural cinnabar red preserving 3D normal shading (t) + burnt-ink contour rim.
    if(_Hit>0.01){
        if(isHero){
            c=lerp(c,float3(.76,.08,.04)*t,_Hit*.52);
        }else{
            float3 deepCinnabar=float3(.76,.065,.028)*(.46+.62*t)*paperTex;
            float3 inkContour=float3(.045,.018,.018);
            float3 shadedHit=lerp(deepCinnabar,inkContour,smoothstep(.54,.84,rim));
            c=lerp(c,shadedHit,saturate(_Hit*1.08));
        }
    }
    // Soft pale ink-smoke edge during dissolve.
    c=lerp(c,float3(.42,.40,.38),smokeEdge*.55);
    // Impact frame cinematic separation: pure white hero, blazing deep-cinnabar hit/dying enemy, dark charcoal bystander.
    if(_ImpactFlash>0.5){
        float3 impactCol;
        if(isHero){
            impactCol=lerp(float3(.98,.96,.92),float3(.03,.025,.03),smoothstep(.68,.90,rim));
        }else if(_Hit>0.2||_Gone>0.01){
            float3 blaze=float3(.82,.055,.018)*(.68+.42*t);
            impactCol=lerp(blaze,float3(.14,.01,.008),smoothstep(.62,.88,rim));
        }else{
            impactCol=float3(.22,.21,.22)*(.85+.35*rim);
        }
        return half4(impactCol,1);
    }
    return half4(c,1);
 }
 ENDHLSL
 }}}