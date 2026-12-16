using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Court {
    readonly List<Impact> impacts=new();
    readonly List<Stroke> strokes=new();
    readonly HashSet<Fighter> struck=new();
    Stroke trail;
    Vector3 attackStart,kick,focus;
    float approach,drift,flash,weight,chargePulse;
    struct Posture {
        public float angle,twist,drive,reach,lift,load;
    }
    Posture lastPose,entry;
    bool linking;
    bool shakeEnabled=true;
    Cut pattern=>Cut.All[move];

    void EndStroke(){
        if(trail!=null)trail.sealedEnd=true;
        trail=null;
    }
    void ResetEffects(){
        EndStroke();
        foreach(var s in strokes)s.Dispose();
        foreach(var i in impacts)i.Dispose();
        strokes.Clear();impacts.Clear();struck.Clear();
        attackStart=focus=kick=Vector3.zero;
        lastPose=default;
        drift=flash=weight=chargePulse=0;
    }
    float visualYaw,startYaw;
    void Begin(int k){
        linking=attack>0||lastPose.load>.25f;
        entry=lastPose;
        startYaw=visualYaw;
        Vector3 direction=queued>=0?releaseDir:aim;
        EndStroke();struck.Clear();
        move=k;attack=pattern.duration;hit=false;me.dir=direction;buffer=0;queued=-1;
        combo=k<3?(k+1)%3:0;comboWindow=attack+.42f;
        attackStart=me.p;
        Approach();
        Play(0,move);
    }
    void Approach(){
        approach=pattern.advance;
        foreach(var e in mob){
            var d=e.p-me.p;
            float along=Vector3.Dot(me.dir,d);
            if(e.hp>0&&along>0&&(d-me.dir*along).sqrMagnitude<.81f)
                approach=Min(approach,Max(0,along-1.26f));
        }
    }

    float TurnAngle(float angle,float drive){
        // The third cut turns through a complete revolution. Unwind only the first two cuts.
        if(move!=2)return angle*.53f-27*drive;
        return angle-20*drive;
    }
    void AnimateHero(float dt,Vector3 walk){
        float run=walk.magnitude,angle=31,reach=.06f,load=0,drive=0,twist=-7,lift=0;
        var cut=pattern;
        bool swinging=attack>0;
        float before=0,t=0;
        if(dash>0){
            float eased=SmoothStep(0,1,1-dash/.17f);
            dash=Max(0,dash-dt);
            float step=SmoothStep(0,1,1-dash/.17f)-eased;
            me.dir=dashDir;me.p=Bound(me.p+dashDir*step*4);
            drive=1;run=.3f;angle=135;reach=.6f;twist=39;
            if(trail==null){trail=new Stroke(.19f,.21f);strokes.Add(trail);}
            trail.Add(me.p+Vector3.up*.18f,1-dash/.17f);
            if(dash<=0)EndStroke();
        }else if(swinging){
            run=0;before=cut.duration-attack;
            attack=Max(0,attack-dt);t=cut.duration-attack;
            float wind=SmoothStep(0,1,InverseLerp(0,cut.wind,t));
            // Allow a last input correction before the first bristle touches down.
            if(move<3&&keyboardFacing&&before<cut.wind&&me.dir!=aim){
                me.dir=aim;Approach();
            }
            float finish=SmoothStep(0,1,InverseLerp(cut.exit,cut.duration,t));
            float follow=1-finish;
            load=wind*(1-cut.Drive(t));
            drive=cut.Drive(t)*follow;
            me.p=Bound(attackStart+me.dir*(approach*cut.Drive(t)));
            angle=Lerp(31,cut.Blade(t),wind);
            if(t>cut.exit)angle=Lerp(cut.end,move==2?-329:31,finish);
            reach=Lerp(.06f,1,Min(wind,follow));
            lift=cut.rise*Clamp(cut.Blade(t)/Abs(cut.start)*Sign(cut.start)*-1,-1,1);
            float rest=move==2&&t>cut.exit?-367:-7;
            twist=Lerp(rest,TurnAngle(angle,drive),Min(wind,follow));
            if(linking&&t<cut.wind){
                angle=LerpAngle(entry.angle,cut.start,wind);
                twist=LerpAngle(entry.twist,TurnAngle(cut.start,0),wind);
                drive=Lerp(entry.drive,0,wind);
                reach=Lerp(entry.reach,1,wind);
                load=Lerp(entry.load,1,wind);
                lift=Lerp(entry.lift,-cut.rise,wind);
            }

            drift=Lerp(drift,Sign(cut.start)*70*drive,1-Exp(-23*dt));

            if(t>=cut.wind&&before<cut.wind){
                trail=new Stroke(cut.width,move<2?.265f:.375f);strokes.Add(trail);
            }
            if(trail!=null){
                // Use a higher sample rate than the simulation for a smooth curved tip path.
                float until=Min(t,cut.exit),start=Max(before,cut.wind);
                int steps=Max(1,CeilToInt((until-start)*380));
                for(int i=0;i<=steps;i++){
                    float time=Lerp(start,until,(float)i/steps);
                    float sweep=cut.Blade(time);
                    float slope=cut.rise*(-sweep/cut.start);
                    float lunge=cut.Drive(time);
                    me.rig.root.position=Bound(attackStart+me.dir*(approach*lunge));
                    me.rig.root.rotation=Quaternion.LookRotation(me.dir);
                    PoseCut(sweep,slope,lunge,1-lunge);
                    var tip=me.rig.Tip;
                    var flat=Vector3.ProjectOnPlane(tip-me.rig.root.position,Vector3.up);
                    float phase=InverseLerp(cut.start,cut.end,sweep);
                    float len=Lerp(move>=5?2.18f:cut.reach,flat.magnitude,.62f);
                    len+=.14f*Sin(phase*PI*2);
                    trail.Add(me.rig.root.position+flat.normalized*len+Vector3.up*(.75f+.46f*(tip.y-.75f)),phase);
                }
                if(t>=cut.exit)EndStroke();
            }
            if(t>=(move>=5?cut.contact:cut.wind)&&before<cut.exit)Strike(before,t);
        }else{
            me.dir=aim;me.p=Bound(me.p+walk*dt*(charging?2.25f:4.9f));
            if(charging){
                load=.42f+.58f*Clamp01(hold);
                angle=64+62*load;reach=.38f;twist=41*load;lift=-.3f;
                if(hold>=.95f&&chargePulse==0){chargePulse=1;Play(3,0);}
                if(hold>.12f){
                    var v=Rot(me.dir,clock*620);
                    var m=Mark(.17f);
                    m.Dot(me.p+v*(.56f+.54f*load)+Vector3.up*.18f,.034f,.68f);m.Apply();
                }
            }else chargePulse=0;
        }
        if(!swinging)drift*=Exp(-10*dt);
        me.hurt=Max(0,me.hurt-dt);
        me.step+=dt*Lerp(2,13,run);
        me.rig.root.position=me.p;
        lastPose=new Posture{angle=angle,twist=twist,drive=drive,reach=reach,load=load,lift=lift};
        float targetYaw=Atan2(me.dir.x,me.dir.z)*Rad2Deg;
        if(swinging)visualYaw=LerpAngle(startYaw,targetYaw,SmoothStep(0,1,t/cut.wind));
        else visualYaw=MoveTowardsAngle(visualYaw,targetYaw,(dash>0?3800:1850)*dt);
        me.rig.root.rotation=Quaternion.Euler(0,visualYaw,0);
        me.rig.Hero(clock,me.step,Quaternion.Inverse(me.rig.root.rotation)*walk*run,angle,lift,reach,drive,load,twist,me.hurt*4,drift);
        me.rig.FollowThrough(dt,visualYaw,twist,drive,run);
        me.rig.Flutter(dt,clock,Clamp01(run+drive+load*.3f));
        me.rig.Tint(me.hurt>.185f?.5f:0);
        me.shadow.Move(me.p);
    }
    void PoseCut(float angle,float lift,float drive,float load){
        me.rig.Hero(clock,me.step,Vector3.zero,angle,lift,1,drive,load,TurnAngle(angle,drive),0,drift);
    }
    void Strike(float before,float t){
        var cut=pattern;
        bool first=before<(move>=5?cut.contact:cut.wind);
        if(first){
            fullPower=crit||move==6;
            if(move>=5){
                var line=new Stroke(move==6?.22f:.13f,.35f);strokes.Add(line);
                for(int i=0;i<=60;i++)
                    line.Add(me.p+me.dir*(cut.reach*i/60)+Vector3.up*(.75f+.17f*i/60),i/60f);
                line.sealedEnd=true;
            }
        }
        foreach(var e in mob){
            if(e.hp<=0||struck.Contains(e))continue;
            Vector3 delta=e.p-me.p;
            float along=Vector3.Dot(delta,me.dir);
            if(delta.magnitude>cut.reach+.24f)continue;
            if(move>=5){
                if(!first||along<-.15f||(delta-me.dir*along).magnitude>.74f)continue;
            }else{
                float rel=Vector3.SignedAngle(me.dir,delta,Vector3.up)*Sign(cut.start);
                float upper=cut.Blade(before)*Sign(cut.start);
                float lower=cut.Blade(t)*Sign(cut.start);
                if(upper>160&&rel<-150)rel+=360;
                if(rel>upper+10||rel<lower-3)continue;
            }
            struck.Add(e);
            bool heavy=move>=2||fullPower;
            e.hp-=(move<2?1:move<4?2:3)*(fullPower?2:1);
            bool kill=e.hp<=0;
            if(kill)kills++;
            var v=Unit(Unit(delta)+me.dir*.47f);
            e.push=v*(kill?10:heavy?6.8f:3.5f);
            e.hurt=heavy?.32f:.24f;e.wind=e.travel=e.swipe=0;e.wait=e.hurt+.18f;
            e.CancelTell();e.dir=-v;
            impacts.Add(new Impact(e.p+Vector3.up*.96f-v*.22f,v,heavy,fullPower));
            if(hit)continue;
            hit=true;crit=false;
            freeze=fullPower?Max(.085f,cut.stop):cut.stop;weight=fullPower?.16f:heavy?.105f:.055f;
            kick=-me.dir*weight;flash=weight;
            Play(kill?2:1,move);
        }
    }
    bool fullPower;
}
