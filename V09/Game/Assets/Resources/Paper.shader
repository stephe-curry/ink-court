Shader "Court/Paper"{
 Properties { _Kind("Type",Float)=0 _Hit("Light",Float)=0 _Gone("Wash",Float)=0 }
 SubShader { Pass {
 Stencil { Ref 32 WriteMask 32 Comp Always Pass Replace }
 Cull Off
 HLSLPROGRAM
 float _ImpactFlash,_ImpactMode,_ScrollActive;
 float4 _PaperColor;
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
    float n2=noise2(i.wp.xz*4.8-float2(i.wp.y*2.1,i.wp.y*1.7));
    // Identical threshold through all surfaces at each pixel keeps the stencil porous.
    float smokeEdge=0;
    if(_Gone>0){
        float powder=.70*noise2(i.p.xy*.085)+.30*hash2(floor(i.p.xy));
        clip(powder-_Gone);
        smokeEdge=smoothstep(.18,.92,_Gone);
    }
    float paperTex=.84+.24*n2;
    float3 cloth=i.c.rgb;
    bool isHero=_Kind<-0.5;
    if(_Kind>.5&&_Kind<1.5){
        float ember=smoothstep(.56,.94,rim+.14*n2)+.46*_Hit;
        cloth=lerp(cloth,float3(.52,.031,.009),saturate(ember));
    }
    if(_Kind>3.5){
        float trim=smoothstep(.09,.33,cloth.r-cloth.g);
        cloth=lerp(float3(.009,.012,.016)+cloth*.057,float3(.41,.157,.036),trim);
        if(_Kind>4.5){
            float crack=abs(frac(i.wp.x*3+i.wp.y*1.3+n2*1.8)-.5);
            cloth+=float3(.49,.021,.005)*(1-smoothstep(.006,.055,crack))*(.25+.75*rim);
        }
    }else if(_Kind>2.5)cloth*=.31;
    float3 c=cloth*t*paperTex;
    // Normal rice-paper hit flash: deep sculptural cinnabar red preserving 3D normal shading (t) + burnt-ink contour rim.
    if(_Hit>0.01){
        if(isHero){
            c=lerp(c,float3(.76,.08,.04)*t,_Hit*.52);
        }else{
            float3 deepCinnabar=float3( .62,.045,.025)*(.39+.54*t)*paperTex;
            float3 inkContour=float3(.045,.018,.018);
            float3 shadedHit=lerp(deepCinnabar,inkContour,smoothstep(.40,.76,rim));
            c=lerp(c,shadedHit,saturate(_Hit*1.08));
        }
    }
    // Soft pale ink-smoke edge during dissolve.
    c=lerp(c,_PaperColor.rgb,smokeEdge);
    c=lerp(c,_PaperColor.rgb,.07*_ScrollActive*saturate((i.wp.z+5.6)/11.2));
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