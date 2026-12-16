Shader "Court/InkMarbling" {
Properties{_MainTex("Paper",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline"}Pass{
Cull Off ZTest Always ZWrite Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Bristle.hlsl"
struct V{float4 pos:POSITION;};
struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 src:TEXCOORD1;};
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);
TEXTURE2D(_Field);SAMPLER(sampler_Field);
float4 _Force[32],_Shape[32],_Frame,_Mount,_Wind;
float _Seed,_TimeArt,_Mono,_Empty,_Style;
int _N;
float2 rot(float2 p,float a){float s,c;sincos(a,s,c);return float2(c*p.x-s*p.y,s*p.x+c*p.y);}
O vert(V i){
    O o;o.uv=i.pos.xy;o.pos=float4((o.uv-.5)*float2(2,-2),0,1);
    float2 p=(o.uv-_Mount.xy)/_Mount.zw*_Frame.zw+_Frame.xy;
    float flow=smoothstep(.25,1.74,_TimeArt);
    p-=flow*_Wind.xy*(.6+.32*sin(dot(p,float2(.59,.35))+_Seed));
    [loop]for(int j=_N-1;j>=0;j--){
        float4 a=_Force[j],b=_Shape[j];float2 q=p-a.xy;
        float z=b.x*flow;
        if(b.z==0){
            float2 m=a.zw-a.xy;
            float d=length(q-m*saturate(dot(q,m)/max(.0001,dot(m,m))));
            p-=z*m/max(.01,length(m))*b.y/(d+b.y);
        }else{
            float r=length(q);
            float w=smoothstep(b.w-.54,b.w+.58,dot(q,a.zw)/max(.001,r));
            float d=r-b.z;
            p=a.xy+rot(q,-z*b.y*w/(sqrt(d*d+.034)+b.y));
        }
    }
    o.src=p;
    return o;
}
half4 finish(half3 col,half d){
    if(_Mono>.5)col=dot(col,half3(.2126,.7152,.0722)).xxx;
    return half4(col,d);
}
half4 frag(O i):SV_Target{
    float2 uv=i.uv,local=(uv-_Mount.xy)/_Mount.zw;
    half3 paper=clamp(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,.32+uv*.36).rgb,.74,1);
    float2 canvas=uv*float2(16,9);
    float2 edge=(.5-abs(local))*_Mount.zw*float2(16,9);
    float border=min(edge.x,edge.y);
    if(_TimeArt<=0||border<-.08)return finish(paper,0);
    half4 cloud=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,canvas*.158+_Wind.zw)-.5;
    half4 grit=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,canvas*.81+_Wind.zw)-.5;
    half tooth=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,canvas*.112+_Seed).a-.5;
    border+=.084*grit.r+.021*tooth+.09*cloud.r;
    half rim=smoothstep(-.018,.023,border)*smoothstep(0,.43,_TimeArt);
    half3 sheet=paper*(1+.052*rim-.041*(1-smoothstep(.001,.023,abs(border))));
    if(_Empty>.5||border<-.02)return finish(sheet,0);
    float2 p=i.src;
    float2 dx=ddx(p),dy=-ddy(p);
    half fibre=clamp((paper.g-.84)*7+(paper.r-paper.g-.073)*5,-.5,.5);
    half imp=_Style<.5?1:0, dry=_Style>1.5?1:0;
    float2 shift=cloud.rg*.38+grit.rg*(.095+.2*dry);
    half relief=0,face=0,glaze=0;
    if(imp>.5){
        // Local principal stretch on the sheet. Knife facets are anchored in canvas cells.
        float2 g=float2(dot(dx,dx)-dot(dy,dy),2*dot(dx,dy));
        float2 axis=normalize(g+float2(.000026,.000017));
        float2 dir=float2(sqrt(saturate((1+axis.x)*.5)),sign(axis.y)*sqrt(saturate((1-axis.x)*.5)));
        // A pair of broad palette-knife swaths sampled in sheet space.
        // Bias the footprint with the principal axis, never the advected position.
        float2 uvBrush=rot(canvas,.47)+_Wind.zw+cloud.rg*.26;
        half4 a=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,uvBrush*float2(.068,.245)+dir*.007);
        half4 b=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,rot(uvBrush,1.04)*float2(.114,.32)-dir*.006);
        float f=lerp(a.b,b.b,smoothstep(.23,.87,abs(dir.y)))+.17*cloud.b+.047*grit.g;
        float ridge=1-smoothstep(.0,.058,abs(f-.51));
        face=(smoothstep(.39,.59,f)-.5)*.37+cloud.b*.52;
        glaze=ridge*smoothstep(-.13,.26,cloud.g);
        shift+=face*dir*.26;
        half height=face*.48+glaze*.21+cloud.b*.29+grit.g*.086;
        relief=clamp((ddx(height)-ddy(height))*.79,-.17,.22);
    }
    float2 sampleUV=(p+shift)/float2(24,13.5)+.5;
    half4 wash=SAMPLE_TEXTURE2D(_Field,sampler_Field,sampleUV);
    float2 bound=min(sampleUV,1-sampleUV)*float2(24,13.5);
    half m=wash.a*smoothstep(0,.75,min(bound.x,bound.y));
    half valley=.31*fibre+.69*tooth+.55*grit.r;
    half spread=smoothstep(.02,.76,_TimeArt);
    half d=m-(1-spread)*.81+(.067+.09*dry)*cloud.g+.041*grit.b;
    half lip=1-smoothstep(.002,.048,abs(d-.098));
    half inner=1-smoothstep(0,.094,abs(d-.163));
    half density=smoothstep(.024+.054*dry,.22+.11*dry-.083*imp,d+valley*(.03+.07*dry));
    half opacity=.52+.43*m+.14*cloud.b+.20*imp+.165*lip-.145*inner;
    opacity+=.13*valley+.21*face+.13*glaze+dry*(.31*grit.g-.092);
    half3 pigment=wash.rgb*(1+face*.44+relief-.22*lip+.33*cloud.r);
    pigment+=max(0,relief)*.29+glaze*.013;
    half coverage=density*rim*saturate(opacity)*smoothstep(0,.28,_TimeArt);
    return finish(lerp(sheet,pigment,coverage),coverage);
}
ENDHLSL
}}}
