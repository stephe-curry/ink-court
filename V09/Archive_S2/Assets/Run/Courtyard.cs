using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    readonly List<(Fighter owner,Vector3 p,float due)> fires=new();
    readonly List<Vector3> lamps=new();
    readonly List<(Vector3 p,float t)> bolts=new();
    readonly HashSet<long> rammed=new();
    float sedanZ,sedanStart;
    int explosions;
    void ClearRoomArt(){
        fires.Clear();lamps.Clear();bolts.Clear();rammed.Clear();sedanStart=4.5f;explosions=0;
    }
    void SetupHazards(){
        if(affix==1)for(int i=0;i<3;i++)lamps.Add(Rot(Vector3.right,i*120+rolls.Next(75))*(2.3f+(float)rolls.NextDouble()*1.9f));
    }
    bool Veiled(Fighter e)=>e.wind<=0&&e.travel<=0&&e.hurt<=0&&e.reveal<=elapsed&&(e.type==2||e.type==0&&affix==2&&elapsed>=3.5f&&Repeat(elapsed,3.5f)<1.2f);
    void BreakLights(Cast a){
        for(int i=lamps.Count-1;i>=0;i--){
            var v=lamps[i]-a.p;float x=Vector3.Dot(v,a.d);
            bool cut=a.shape switch {
                Shape.Slash=>v.magnitude<=a.width+.32f&&(a.spin||a.k==2||x>0),
                Shape.Line=>x>=0&&x<a.width&&Abs(Vector3.Cross(v,a.d).y)<1,
                Shape.Blade or Shape.Return=>x>=0&&x<Min(a.range,a.age*24)&&Abs(Vector3.Cross(v,a.d).y)<a.width+.3f,
                _=>false};
            if(cut){
                var p=lamps[i];lamps.RemoveAt(i);
                Detonate(p,2.8f,4,18);
            }
        }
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
        if(affix!=3)return;
        float t=elapsed-sedanStart;
        if(t<0)return;
        if(t<dt+.0001f){sedanZ=me.p.z;rammed.Clear();}
        if(t<.9f)return;
        float x=-10+(t-.9f)*26;
        bool Within(Vector3 p)=>Abs(x-p.x)<1.12f&&Abs(p.z-sedanZ)<1;
        foreach(var e in mob)if(e.hp>0&&Within(e.p)&&rammed.Add(e.uid)){
            e.push=P(34,7);e.hurt=.32f;e.wind=e.travel=0;e.CancelTell();
        }
        if(Within(me.p)&&rammed.Add(me.uid))Harm(mob[0]);
        if(x>11)sedanStart+=4.5f;
    }
    void Thread(Vector3 a,Vector3 b,float w,Color c){
        var side=Vector3.Cross(cam.transform.forward,b-a).normalized*w;
        Tri(a-side,a+side,b+side,c);Tri(a-side,b+side,b-side,c);
    }
    void Loop(Vector3 p,float r,Color c,float width){
        var a=p+Vector3.right*r;
        for(int i=1;i<=52;i++){
            var b=p+Rot(Vector3.right,i*360f/52)*r;
            Thread(a,b,width*(1+.26f*Sin(i*3)),c);a=b;
        }
    }
    void Decorate(){
        var gold=Dye(18);var red=Dye(2);var blue=Dye(21);var green=Dye(22);var ink=Dye(1);var up=Vector3.up;var right=Vector3.right;
        float t=elapsed-goldTime;
        if(t<.7f)for(int i=0;i<16;i++){
            var v=Rot(right,i*137);var p=goldPos+v*(.35f+t*2)+up*(.7f+Sin(i)*.38f+3*t-5*t*t);
            var c=gold;c.a=1-t/.7f;Tri(p,p+up*.13f,p+v*.13f,c);
        }
        foreach(var f in fires)Loop(f.p,2.2f,red,.036f+.036f*Clamp01(1-(f.due-elapsed)/.45f));
        foreach(var p in lamps){
            Thread(p,p+up*1.34f,.036f,ink);
            Thread(p+up*.52f,p+up*1.19f,.31f,gold);
            Thread(p+up*.58f,p+up*1.13f,.26f,new Color(1,.78f,.42f));
            Thread(p+up*1.2f-right*.29f,p+up*1.2f+right*.29f,.04f,ink);
            Thread(p,p+up*.54f,.055f,red);
        }
        if(affix==3&&elapsed>=sedanStart){
            var p=P(0,sedanZ);
            for(int i=-1;i<=1;i+=2)Thread(p+P(-10,i),p+P(10,i),.052f,red);
            float dt=elapsed-sedanStart-.9f;
            if(dt>=0){
                p+=right*(-10+26*dt);
                Thread(p,p+up*1.86f,1,ink);
                Thread(p,p+up*1.73f,.68f,red);
                Tri(p+up*1.7f-right*1.5f,p+up*2.55f,p+up*1.7f+right*1.5f,ink);
                Thread(p-right*2.4f,p+right*2.4f,.063f,ink);
                for(int j=-1;j<=1;j+=2)Thread(p+right*j,p+right*j+up*1.6f,.05f,gold);
            }
        }
        for(int i=bolts.Count-1;i>=0;i--){
            var b=bolts[i];float age=elapsed-b.t;
            if(age>.27f){bolts.RemoveAt(i);continue;}
            var p=b.p;var c=gold;c.a=1-age/.27f;
            for(int j=1;j<=15;j++){
                var q=b.p+up*j*.95f+right*(.37f*Sin(j*9.7f)+j*.1f);
                Thread(p,q,.11f,c);Thread(p+right*.1f,q+right*.1f,.024f,ink);p=q;
            }
            Loop(b.p,2.2f,c,.041f);
        }
        for(int j=0;j<swords;j++){
            var p=Floating(j)+up*1.45f;var d=me.dir;
            Tri(p-right*.11f,p+right*.11f,p+up*.82f+d*.43f,Dye(40));
            Thread(p-up*.23f,p,.046f,ink);
        }
        for(int i=0;i<Min(wards,12);i++){
            var p=me.p+Rot(right,elapsed*130+i*360f/wards)*1.1f+up*.83f;
            Thread(p,p+up*.38f,.1f,blue);Thread(p,p+up*.26f,.025f,gold);
        }
        int budget=22;
        foreach(var a in pending){
            if(a.due>elapsed||budget<=0)continue;
            if(a.shape==Shape.Lotus){
                budget--;var p=a.p+up*.05f;
                for(int j=0;j<8;j++){
                    var v=Rot(right,j*45);var q=p+v*.28f;var side=Rot(v,90)*.13f;
                    Tri(p,q-side,q+side,green);Tri(q-side,q+side,p+v*.55f,green);
                }
                Loop(p,.6f,green,.018f);
            }
            if(a.shape==Shape.Decoy){
                budget--;var p=a.p;var c=ink;c.a=.51f;
                Tri(p-right*.42f,p+up*1.83f,p+right*.4f,c);
                p+=up*1.47f;Tri(p-right*.57f,p+up*.42f,p+right*.57f,green);
            }
        }
    }
    void GoldCaption(float scale){
        if(elapsed-goldTime>=.7f)return;
        var p=cam.WorldToScreenPoint(goldPos+Vector3.up*2);
        TextAt(p.x/scale-90,720-p.y/scale-36-(elapsed-goldTime)*40,180,"破 财 消 灾",21,new Color(.7f,.41f,.06f));
    }
}
