using UnityEngine;
using static UnityEngine.Mathf;

public partial class Court {
    enum Form { Rush, Sweep, Cleave, Script }
    sealed class Duel {
        public bool cracked;
        public Form form;
        public int sequence,extra;
        public float duration,length,radius,angle,width;
        public bool Line=>form==Form.Rush||form==Form.Script;
    }
    void SpawnMaster(){
        Wave(0);
        var e=new Fighter("D2",P(4.8f,1),112*LifeFactor,this){master=new Duel(),type=4,wait=.42f};
        e.normalSize=e.rig.root.localScale=Vector3.one*1.35f;
        e.rig.Master();e.dir=Unit(me.p-e.p);mob.Add(e);inv=.45f;
    }
    void CheckArmour(Fighter e){
        var b=e.master;
        if(e.hp<=0||b.cracked||e.hp>e.maxLife*.5f)return;
        b.cracked=true;e.rig.Variant(5);
        e.wind=e.travel=0;e.CancelTell();b.extra=0;b.sequence=0;e.wait=.28f;
        Peak(false);PlayImpactBoom();
        Mark(.32f).Arc(e.p,e.dir,2.4f,-180,180,.21f);
        if((me.p-e.p).magnitude<3&&inv<=0){
            var offset=Unit(me.p-e.p)*1.45f;
            me.p=Bound(me.p+offset);attackStart=Bound(attackStart+offset);
        }
    }
    bool InsideTell(Fighter e){
        var b=e.master;
        var v=me.p-e.p;
        if(!b.Line)return v.magnitude<=b.radius&&Vector3.Angle(v,e.dir)<=b.angle;
        return (v-e.dir*Clamp(Vector3.Dot(v,e.dir),0,b.length)).sqrMagnitude<=b.width*b.width;
    }
    void Telegraph(Fighter e){
        var b=e.master;
        bool repeat=b.extra>0;
        if(repeat)b.extra--;
        else{
            b.form=(Form)(b.sequence++%(b.cracked?4:3));
            b.extra=b.form==Form.Sweep?2:b.form==Form.Rush&&b.cracked?1:0;
        }
        e.dir=Unit(me.p-e.p);
        b.width=b.form==Form.Script?1.24f:.87f;
        b.radius=b.form==Form.Sweep?2.94f:4.28f;
        b.angle=b.form==Form.Sweep?103:65;
        b.length=b.form==Form.Script?22:8.8f;
        b.duration=e.wind=b.form switch{
            Form.Rush=>b.cracked?.54f:.72f,Form.Sweep=>repeat?.34f:.51f,
            Form.Cleave=>.81f,_=>.63f};
        e.tell=new Brush(-1);e.tell.Foreground();
        e.tell.Warn(e.p,e.dir,b.Line,b.length,b.radius,b.angle,b.width);
    }
    void DuelTick(Fighter e,float dt){
        var b=e.master;
        float run=0,load=0;
        e.wait-=dt;e.swipe=Max(0,e.swipe-dt);
        if(e.hurt>0){b.extra=0;e.wait=.22f;}
        else if(e.travel>0){
            e.p=Bound(e.p+e.dir*(Min(dt,e.travel)*40));e.travel-=dt;run=1;
            if((me.p-e.p).magnitude<b.width)Harm(e);
        }else if(e.wind>0){
            e.wind-=dt;load=1-Clamp01(e.wind/b.duration);
            e.tell.Tension(load,e.wind<=EvadeWindow);
            if(e.wind<=0){
                e.CancelTell();e.swipe=.24f;
                e.wait=b.extra>0?(b.form==Form.Rush?.30f:.14f):(b.cracked?.36f:.54f)/(1+.12f*loop);
                Play(0,4);
                if(b.form==Form.Rush)e.travel=b.length/40;
                else{
                    if(InsideTell(e))Harm(e);
                    if(b.form==Form.Script){
                        var s=CutStroke(.52f,.27f,2);strokes.Add(s);
                        for(int i=0;i<=80;i++){
                            float t=i/80f;
                            s.Add(e.p+e.dir*(b.length*t)+Rot(e.dir,90)*(.51f*Sin(t*33))+Vector3.up*(.68f+.29f*Sin(t*42)),t);
                        }
                        s.sealedEnd=true;
                    }else{
                        Mark(.24f).Arc(e.p+Vector3.up*.42f,e.dir,b.radius*.87f,-b.angle,b.angle,b.form==Form.Sweep?.15f:.38f);
                        if(b.form==Form.Cleave)Mark(.34f).Arc(e.p,e.dir,b.radius,-65,65,.16f);
                    }
                }
            }
        }else{
            float range=(me.p-e.p).magnitude;
            bool close=b.extra>0?b.form==Form.Sweep:b.sequence%(b.cracked?4:3) is 1 or 2;
            if(e.swipe<=0||b.extra>0)e.dir=Unit(me.p-e.p);
            if(e.wait<=0&&(!close||range<2.45f))Telegraph(e);
            else if(range>1.55f){
                run=1;e.p=Bound(e.p+e.dir*(b.cracked?4.7f:3.7f)*dt*Footing(e));
            }
        }
        Draw(e,dt,run,e.wind>0?Lerp(27,-125,load):e.swipe>0?Lerp(115,30,1-e.swipe/.24f):30,
             e.swipe>0?1:.26f+.52f*load,load*.81f);
        e.rig.Flutter(dt,clock,run+load);e.rig.CommitSash();
    }
    void BossBar(float m,Fighter e){
        Sheet(m-266,661,532,14,rice);
        Rule(m-260,665,520,6,inkUI);
        Sheet(m-260,665,520*Clamp01(e.hp/e.maxLife),6,sealUI);
        Rule(m,662,1,12,brass);
        Word(m-333,667,"守卷 · 刀宗",17,rust,124);
    }
}
