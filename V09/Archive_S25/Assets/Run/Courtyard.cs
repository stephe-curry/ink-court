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
        float x=SedanDir*(-10+(t-.9f)*26);
        bool Within(Vector3 p)=>Abs(x-p.x)<1.12f&&Abs(p.z-sedanZ)<1;
        foreach(var e in mob)if(e.hp>0&&Within(e.p)&&rammed.Add(e.uid)){
            e.push=P(SedanDir*34,7);e.hurt=.32f;e.wind=e.travel=0;e.CancelTell();
        }
        if(Within(me.p)&&rammed.Add(me.uid))Harm(mob[0]);
        if(x*SedanDir>11)sedanStart+=4.5f;
    }
    int SedanDir=>1-2*((int)(sedanStart/4.5f-1)%2);
    void Thunder(Vector3 point,float age){
        float life=Clamp01(age/.18f);
        float alpha=1-SmoothStep(0,1,(life-.43f)/.57f);
        for(int part=0;part<3;part++){
            bool gold=part==2;
            var s=Ink(part==0?.4f:gold?.062f:.16f,gold?29:1,gold?1:.68f,alpha,2997,true);
            float seed=point.x*4+point.z*7;
            for(int j=0;j<=74;j++){
                float u=j/74f;
                float h=(1-u)*11;
                float turn=.23f*Sin(h*1.8f+seed)+.11f*Sin(h*4.6f+seed)+.046f*Sin(13*h+3*seed);
                float lean=(.105f+.12f*Sin(seed))*h;
                float split=part==1?.068f*h*Sin(1.36f*h+seed):gold?.052f:0;
                s.Add(point+Vector3.up*h+Vector3.right*(lean+(turn+split)*Min(1,h*3)),u);
            }
            s.Redraw();
        }
        Halo(point,1.1f+1.08f*Sqrt(life),29,.16f,.71f*alpha);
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
            Halo(f.p,2.2f+.23f*(1-u),2,.13f+.09f*u,.72f+.28f*u,125*u,2999);
        }
        foreach(var p in lamps){
            FloorInk(p,.84f);
            Illustrate("prop_lantern",p+cam.transform.up*.99f,1,2,1.95f*Sin(clock*1.45f+p.x));
        }
        if(affix==3&&elapsed>=sedanStart){
            var p=P(0,sedanZ);
            float dt=elapsed-sedanStart-.9f;
            var dir=right*SedanDir;
            for(int i=-1;i<=1;i+=2){
                var a=p-dir*11+P(0,i);var b=p+dir*11+P(0,i);
                Wisp(a,b,.089f,2,.91f,.025f,2999);
                Wisp(b,a,.075f,2,.87f,.028f,2999);
                Wisp(a,b,.23f,2,.15f,.03f,2998);
            }
            if(dt>=0){
                p+=dir*(-10+26*dt);
                FloorInk(p,2.25f);
                for(int i=0;i<4;i++){
                    var q=p+cam.transform.up*(.34f+i*.4f);
                    Wisp(q,q-dir*(5+Sin(7*i)),i==1?.32f:.21f,i==2?2:1,.66f,.17f*Sin(clock*13+i));
                }
                Illustrate("prop_sedan",p+cam.transform.up*1.12f,-SedanDir*2.96f,2.67f,2*Sin(clock*24));
            }
        }
        int lightning=0;
        for(int i=bolts.Count-1;i>=0;i--){
            var b=bolts[i];float age=elapsed-b.t;
            if(age>.18f){bolts.RemoveAt(i);continue;}
            if(lightning++<5)Thunder(b.p,age);
        }
        for(int j=0;j<swords;j++){
            var foot=Floating(j);
            FloorInk(foot,.61f);
            var p=foot+cam.transform.up*(1.05f+.11f*Sin(clock*3.6f+j));
            Illustrate("prop_sword",p,1.27f,1.39f,10-32*me.dir.x+6*(j-(swords-1)*.5f)+1.7f*Sin(clock+j));
        }
        for(int i=0;i<Min(wards,10);i++){
            var p=me.p+Rot(right,elapsed*130+i*360f/wards)*1.1f+Vector3.up*.83f;
            Illustrate("emblem_jade_disc",p,.42f,.42f);
        }
    }
    void GoldCaption(float scale){
        if(elapsed-goldTime>=.7f)return;
        var p=cam.WorldToScreenPoint(goldPos+Vector3.up*2);
        TextAt(p.x/scale-90,720-p.y/scale-36-(elapsed-goldTime)*40,180,"破 财 消 灾",21,new Color(.7f,.41f,.06f));
    }
}
