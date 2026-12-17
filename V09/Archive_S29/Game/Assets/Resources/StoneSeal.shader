Shader "Court/StoneSeal" {
 Properties { _MainTex("Glyph atlas",2D)="white"{} }
 SubShader {Pass {
 ZTest Always ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _A0,_A1,_B0,_B1;
 float _Style,_Seed;
 sampler2D _MainTex;
 float hash(float2 p){float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float grain(float2 p){
    float2 i=floor(p),u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
 }
 float letter(float2 u,float4 bottom,float4 top){
    if(any(u<0)||any(u>1))return 0;
    float2 q=lerp(lerp(bottom.xy,bottom.zw,u.x),lerp(top.xy,top.zw,u.x),u.y);
    return tex2D(_MainTex,q).a;
 }
 float4 frag(v2f_img i):SV_Target {
    float2 p=i.uv,st=p+_Seed;
    float n=hash(floor(st*312)),g=grain(st*96);
    float2 q=p+float2(grain(st*23)-.5,grain(st*32)-.5)*.007;
    float2 d=abs(q-.5)-float2(.251,.395);
    float edge=length(max(d,0))+min(max(d.x,d.y),0)-.018;
    float wear=.012*(grain(st*37)-.5)+.009*(n-.5);
    float block=1-smoothstep(-.003,.002,edge+wear);
    float gold=0;
    if(_Style==3){
       gold=1-smoothstep(.006,.009,min(abs(edge+.018),abs(edge+.034)));
    }
    float2 l=(q-float2(.296,.515))/float2(.408,.329);
    float glyph=letter(l,_A0,_A1)+letter(l+float2(0,1.09),_B0,_B1);
    float rim=1-smoothstep(.012,.016,abs(edge+.024));
    float3 pigment=_Style==0?float3(.032,.026,.022):_Style==1?float3(.48,.043,.019):_Style==2?float3(.03,.21,.34):float3(.51,.021,.008);
    float bare=_Style==0||_Style==2;
    float print=lerp(1-saturate(glyph),max(rim,glyph),bare);
    float fiber=grain(st*float2(42,275));
    float damage=(1-smoothstep(.67,.82,g*.53+n*.34+fiber*.13))*(.83+.17*n);
    damage=lerp(damage,.98-.05*n,smoothstep(.008,.058,-edge));
    float3 c=lerp(pigment,float3(.94,.54,.13),gold);
    float wash=saturate(1-length((p-.5)*float2(1.8,1.8)))*(.15+.37*fiber)*.28;
    wash*=smoothstep(.23,.47,grain(st*float2(4,67))+.1*sin(p.x*12+p.y*6));
    float a=block*max(print,gold)*damage;
    return float4(lerp(float3(.06,.05,.04),c,saturate(a*8)),max(wash,a));
 }
 ENDCG
 }}}
