using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    WetBloom darkBloom,redBloom;
    void OnDestroy(){
        darkBloom?.Dispose();redBloom?.Dispose();
        foreach(var s in wet)s.Dispose();
        if(shadeInk)Destroy(shadeInk);
        foreach(var rt in impressions)if(rt)rt.Release();
        foreach(var entry in prints.Values)entry.Release();
        if(engraver)Destroy(engraver);
        if(mountInk)Destroy(mountInk);
    }
    void Giant(Cast a){
        if(!Budget(17,a.p))return;
        for(int k=0;k<3;k++){
            var s=new Stroke(k==0?.68f:.21f,.32f);
            s.Mineral(Dye(k==1?2:1),k==1?.65f:.96f);
            strokes.Add(s);
            float extent=a.k==2?178:111;
            for(int i=0;i<=90;i++){
                float u=i/90f,theta=extent*(1-2*u)*(a.k==1?-1:1);
                var v=Rot(a.d,theta);
                s.Add(a.p+v*(a.width*(.86f+.055f*k+.029f*Sin(13*u+k)))+Vector3.up*(.34f+.44f*Sin(u*PI)),u);
            }
            s.sealedEnd=true;
        }
    }
    void InkCross(Vector3 p,float extent,float width,int dye,float alpha){
        for(int j=-1;j<=1;j+=2){
            var v=(Vector3.right+Vector3.forward*j*.9f)*extent;
            Wisp(p-v,p+v,width,1,alpha,.09f*j);
            if(dye<0){
                var light=Ink(width*.69f,-1,1,alpha,2998);
                for(int i=0;i<=38;i++){
                    float u=i/38f;
                    light.Add(p+v*(2*u-1)+Vector3.right*(.035f*Sin(u*7)),u);
                }
                light.Redraw();
            }else Wisp(p-v*1.13f,p+v*.91f,width*.45f,dye,alpha,.12f*j);
        }
    }
    void VortexLines(Cast a){
        float t=Clamp01(a.age/.28f);
        var p=a.p+a.d*1.38f*t;
        for(int k=0;k<4;k++){
            var s=Ink(k==0?.32f:.18f,k==2?5:1,.78f,1-t*t);
            for(int i=0;i<=70;i++){
                float u=i/70f;
                var v=Rot(Vector3.right,90*k+300*t+u*236);
                s.Add(p+v*(a.width*(1-.74f*t)*(1-u*.92f))+Vector3.up*(.12f+u*.72f),u);
            }
            s.Redraw();
        }
        for(int j=0;j<10;j++){
            var v=Rot(Vector3.right,j*137+270*t);
            var b=p+v*a.width*Repeat(.91f*j-t,1);
            Wisp(b,b+Rot(v,60)*.37f,.069f,1,.86f,.026f);
        }
    }
    void DrawMastery(){
        darkBloom??=new WetBloom(new Color(.018f,.022f,.024f));
        redBloom??=new WetBloom(new Color(.4f,.024f,.007f));
        foreach(var p in pools){
            float u=.5f+.5f*Sin(clock*4+p.z);
            darkBloom.Sheet(cam,p,1.39f,.56f,p.z*73);
            redBloom.Sheet(cam,p,.94f+.13f*u,.78f,p.x*107);
            redBloom.Sheet(cam,p,.55f+.15f*u,.76f,p.z*51);
            Wisp(p+P(-.82f,-.24f),p+P(.8f,.24f),.16f,2,.59f,-.29f);
        }
        foreach(var s in stains){
            float u=Clamp01((s.until-elapsed)*2);
            darkBloom.Sheet(cam,s.p,PoolRadius*1.17f,.39f*u,s.p.x*126);
            darkBloom.Sheet(cam,s.p,PoolRadius,.24f*u,s.p.z*36);
        }
        foreach(var a in pending)if(a.shape==Shape.Vortex&&a.age>0)VortexLines(a);
        for(int i=1;i<linked.Count;i++){
            var p=linked[i-1].e.p+Vector3.up*.89f;var q=linked[i].e.p+Vector3.up*.89f;
            Wisp(p,q,.055f,1,.98f,.09f*Sin(clock*14));Wisp(q,p,.04f,39,.88f,.11f);
        }
        foreach(var e in mob)if(e.hp>0){
            if(e.flight!=null)Wisp(e.p+Vector3.up*.47f,e.flight.p,.27f,1,.74f,.1f);
            if(e.cuts>0)InkCross(e.p+Vector3.up*1.38f,.28f+.065f*e.cuts,.058f+.014f*e.cuts,2,.98f);
        }
        foreach(var fx in accents){
            float t=Clamp01((elapsed-fx.start)/.46f);
            var p=fx.p;float opacity=1-t*t;
            switch(fx.id){
                case 20:Halo(p,.5f+2*Sqrt(t),-1,.24f,opacity);break;
                case 34:
                    p+=Vector3.up*1.02f;
                    Halo(p,1.1f+t*.76f,1,.29f,opacity,180*t);
                    redBloom.Sheet(cam,p,.4f,opacity,0);
                    Wisp(p-P(0,.49f),p+P(0,.49f),.21f,2,opacity,.034f);
                    break;
                case 39:Wisp(p+Vector3.up,fx.q+Vector3.up,.12f,2,opacity,.2f);break;
                case 41:InkCross(p+Vector3.up*.79f,1.46f+t,.24f,-1,opacity);break;
                case 42:
                    darkBloom.Sheet(cam,p,PoolRadius*1.28f,.6f*opacity,p.z*84);
                    var flick=Ink(.2f,42,.56f,opacity);
                    for(int j=0;j<=48;j++){
                        float u=j/48f;
                        var v=Rot(Vector3.right,p.x*112+u*228+56*t);
                        flick.Add(p+v*(PoolRadius*(.52f+t+.24f*u+.027f*Sin(u*21))),u);
                    }
                    flick.Redraw();
                    Wisp(p+P(-1.15f,.6f),p+P(1.15f,-.66f),.15f,29,opacity*.72f,.36f);break;
            }
        }
    }
}
