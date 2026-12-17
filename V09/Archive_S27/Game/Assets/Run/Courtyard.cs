using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    readonly List<(Fighter owner,Vector3 p,float due)> fires=new();

    readonly List<(Vector3 p,float t)> bolts=new();
    readonly HashSet<long> rammed=new();
    float nextSpatter,sweepZ,sweepStart;
    int explosions;
    void ClearRoomArt(){
        fires.Clear();bolts.Clear();rammed.Clear();sweepStart=4.5f;nextSpatter=0;explosions=0;
    }
    bool Veiled(Fighter e)=>e.wind<=0&&e.travel<=0&&e.hurt<=0&&e.reveal<=elapsed&&e.type==2;
    bool Crosses(Cast a,Vector3 p,float radius){
        var v=p-a.p;float x=Vector3.Dot(v,a.d);
        float across=Abs(Vector3.Cross(v,a.d).y);
        return a.shape switch {
            Shape.Slash=>v.magnitude<=a.width+radius&&(a.spin||a.k==2||x>=-radius),
            Shape.Line=>x>=-radius&&x<a.width+radius&&across<.74f+radius,
            Shape.Blade or Shape.Return=>x>=-radius&&x<Min(a.range,a.age*24)+radius&&across<a.width+radius,
            Shape.Thunder or Shape.Sweep or Shape.Field=>v.magnitude<=a.width+radius,
            Shape.Seek=>v.magnitude<radius,
            _=>false};
    }
    void Detonate(Vector3 p,float radius,float power,int dye){
        explosions++;
        var b=Burst(p,radius,power);b.chain=new Chain();b.id=dye;b.depth=1;
        ArcFx(b,radius);Splash(b,p);
        foreach(var e in mob)if(e.hp>0&&(e.p-p).sqrMagnitude<radius*radius)Touch(b,e);
    }
    void Hazards(float dt){
        for(int i=fires.Count-1;i>=0;i--){
            var f=fires[i];if(elapsed<f.due)continue;
            fires.RemoveAt(i);Detonate(f.p,2.2f,3,2);
            if((me.p-f.p).magnitude<2.2f)Harm(f.owner);
        }
        if(affix!=1)return;
        float t=elapsed-sweepStart;
        if(t<0)return;
        if(t<dt+.0001f){sweepZ=me.p.z;rammed.Clear();}
        if(t<.9f)return;
        float x=SweepDir*(-10+(t-.9f)*26);
        if(elapsed>=nextSpatter){
            nextSpatter=elapsed+.055f;
            Splash(new Cast{id=1,depth=2,d=Vector3.right*SweepDir},P(x,sweepZ));
        }
        bool Within(Vector3 p)=>Abs(x-p.x)<1.12f&&Abs(p.z-sweepZ)<1;
        foreach(var e in mob)if(e.hp>0&&Within(e.p)&&rammed.Add(e.uid)){
            e.push=P(SweepDir*34,7);e.hurt=.32f;e.wind=e.travel=0;e.CancelTell();
        }
        if(Within(me.p)&&rammed.Add(me.uid))Harm(mob[0]);
        if(x*SweepDir>11)sweepStart+=4.5f;
    }
    int SweepDir=>1-2*((int)(sweepStart/4.5f-1)%2);
    void Thunder(Vector3 point,float age,bool secondary=false){
        float t=Clamp01(age/.22f);
        for(int k=0;k<(secondary?2:4);k++){
            float breadth=k==0?1.38f:k==1?.83f:k==2?.27f:.09f;
            var s=Ink(secondary?.52f*breadth:breadth,k==0?1:k==1?29:-1,1,1-t*t,2994+k,true);
            for(int j=0;j<=68;j++){
                float u=j/68f;
                float x=(1-u)*(-1.6f+.15f*k)+.26f*Sin(PI*u)+.084f*Sin(u*17)+.04f*Sin(u*61);
                s.Add(point+P(x,0)+Vector3.up*(10-11*u),u);
            }
            s.Redraw();
        }
        for(int j=0;j<(secondary?3:9);j++){
            var p=point+Vector3.up*(.7f+.53f*j);
            Wisp(p,p+P((j%2==0?1:-1)*(1.2f+t),.43f*Sin(j*6.7f)),.14f,j%3==0?29:1,1-t,.22f);
        }
    }
    void Decorate(){
        var right=Vector3.right;
        float t=elapsed-goldTime;
        if(t<.7f)for(int i=0;i<9;i++){
            var v=Rot(right,i*137);var p=goldPos+v*(.35f+t*2)+Vector3.up*(.7f+Sin(i)*.38f+3*t-5*t*t);
            Wisp(p,p+v*.36f,.073f,18,1-t/.7f,.02f);
        }
        foreach(var f in fires){
            float u=Clamp01(1-(f.due-elapsed)/.45f);
            Halo(f.p,2.2f+.23f*(1-u),2,.13f+.09f*u,.72f+.28f*u,125*u,3009);
        }
        if(affix==1&&elapsed>=sweepStart){
            var p=P(0,sweepZ);
            float dt=elapsed-sweepStart-.9f;
            var dir=right*SweepDir;
            for(int i=-1;i<=1;i+=2){
                var a=p-dir*11+P(0,i);var b=p+dir*11+P(0,i);
                Wisp(a,b,.089f,2,.91f,.025f,3009);
                Wisp(b,a,.075f,2,.87f,.028f,3009);
                Wisp(a,b,.23f,2,.15f,.03f,3008);
            }
            if(dt>=0){
                p+=dir*(-10+26*dt);
                for(int i=0;i<6;i++){
                    var q=p+P(0,.31f*(i-3)+Sin(clock*47+i)*.11f);
                    Wisp(q+dir*.75f,q-dir*(10+1.36f*Sin(i)),i==3?1.6f:.52f,i==1?2:1,.94f,.28f*Cos(i));
                }
                Wisp(p+dir*.69f,p-dir*8,.14f,-1,.94f,-.25f);
                Wisp(p+dir*.68f,p-dir*11,.21f,2,.71f,.18f);
            }
        }
        int lightning=0;
        for(int i=bolts.Count-1;i>=0;i--){
            var b=bolts[i];float age=elapsed-b.t;
            if(age>.22f){bolts.RemoveAt(i);continue;}
            if(lightning<5)Thunder(b.p,age,lightning++>0);
        }
        for(int i=0;i<Min(wards,10);i++){
            var p=me.p+Rot(right,elapsed*130+i*360f/wards)*1.1f+Vector3.up*.83f;
            Halo(p,.23f,28,.066f,.78f,clock*136);
        }
    }
    void GoldCaption(float scale){
        if(elapsed-goldTime>=.7f)return;
        var p=cam.WorldToScreenPoint(goldPos+Vector3.up*2);
        TextAt(p.x/scale-90,720-p.y/scale-36-(elapsed-goldTime)*40,180,"破 财 消 灾",21,new Color(.7f,.41f,.06f));
    }
}
