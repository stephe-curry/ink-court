using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    WetBloom darkBloom;
    void OnDestroy(){
        foreach(var group in puppets.Values)foreach(var item in group){
            item.body.Release();item.shade.Dispose();
        }
        Impact.ClearCache();Stroke.ClearCache();
        darkBloom?.Dispose();
        foreach(var s in wet)s.Dispose();
        aftermath?.Dispose();aftermath=null;
        if(shadeInk)Destroy(shadeInk);
        foreach(var rt in impressions)if(rt)rt.Release();
        foreach(var entry in prints.Values)entry.Release();
        if(engraver)Destroy(engraver);
        if(mountInk)Destroy(mountInk);
    }
    void Giant(Cast a){
        if(!Budget(17,a.p))return;
        for(int k=0;k<3;k++){
            var s=Stroke.Rent(k==0?.68f:.21f,.32f);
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
    void VortexLines(Cast a){
        float t=Clamp01(a.age/.28f);
        var p=a.p+a.d*1.38f*t;
        for(int k=0;k<4;k++){
            var s=Ink(k==0?.69f:.48f,k==3?-1:5,.97f,1-t*t);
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

        foreach(var s in stains){
            float u=Clamp01((s.until-elapsed)*2);
            darkBloom.Sheet(cam,s.p,PoolRadius*1.17f,.39f*u,s.p.x*126);
            darkBloom.Sheet(cam,s.p,PoolRadius,.24f*u,s.p.z*36);
        }
        foreach(var a in pending)if(a.shape==Shape.Vortex&&a.age>0)VortexLines(a);
        for(int i=1;i<linked.Count;i++){
            var p=linked[i-1].e.p+Vector3.up*.89f;var q=linked[i].e.p+Vector3.up*.89f;
            Cursive(p,q,false,1);
        }
        foreach(var e in mob)if(e.hp>0){
            if(e.flight!=null){
                Wisp(e.p+Vector3.up*.47f,e.flight.p,.51f,5,.96f,.1f);
                Wisp(e.p+Vector3.up*.78f,e.flight.p,.22f,29,.89f,-.11f);
            }
            if(e.cuts>0)Scars(e.p+Vector3.up*1.38f,e.cuts,false,0);
        }
        if(eyeUntil>elapsed){
            var b=me.rig.edge;
            Wisp(b.position,b.position+b.up*2.25f,.16f,2,1,.05f,2998);
            Wisp(b.position+b.up*.2f,b.position+b.up*2.05f,.062f,-1,.92f,-.025f,2999);
        }
        for(int i=0;i<echoCount;i++){
            var sh=shadows[i];var b=sh.body.edge;
            if(sh.time<Cut.All[sh.k].exit)Wisp(b.position,b.position+b.up*2,.11f,23,.96f,.08f);
        }
        int walls=0;
        foreach(var fx in accents){
            float t=Clamp01((elapsed-fx.start)/.46f);
            var p=fx.p;float opacity=1-t*t;
            switch(fx.id){
                case 20:if(walls++<2)Wall(p,fx.q,t);break;
                case 34:
                    if(t<.42f){
                        float u34=t/.42f;
                        Halo(p,.75f+1.85f*u34,2,.24f*(1-u34*.5f),(1-u34)*(1-u34)*.85f,u34*65);
                    }
                    break;
                case 39:Cursive(p+Vector3.up,fx.q+Vector3.up,true,opacity);break;
                case 41:Scars(p+Vector3.up*.79f,(int)fx.q.x,true,t);break;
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
