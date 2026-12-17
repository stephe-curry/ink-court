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
    bool linking,continuing,carry,poseReady;
    float angularSpeed,twistSpeed,entrySpeed,entryTwist;
    // Cubic Hermite in degrees. Limit extrapolation after a fast cancel.
    static float Join(float from,float to,float speed,float u,float duration){
        float tangent=Clamp(speed*duration,-90,90);
        return from+DeltaAngle(from,to)*SmoothStep(0,1,u)+tangent*u*(1-u)*(1-u);
    }
    void CaptureEntry(){
        entry=poseReady?lastPose:new Posture{angle=31,twist=-7,reach=.06f};
        entrySpeed=angularSpeed;entryTwist=twistSpeed;
    }
    bool shakeEnabled=true;
    Cut pattern=>Cut.All[move];

    Stroke CutStroke(float span,float life,int cut=-1)=>Enhanced?Stroke.Rent(span,life,cut):new Stroke(span,life,cut);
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
        bank=0;lastPose=default;poseReady=false;angularSpeed=twistSpeed=0;
        drift=flash=weight=chargePulse=0;
    }
    float visualYaw,startYaw,bank;
    void Begin(int k){
        bool instant=k>=3&&eyeUntil>elapsed;
        if(instant){k=5;eyeUntil=0;}
        if(k==2&&bag[3]>0)k=0;
        if(k>=3&&stored){k=k==6?6:5;stored=false;}
        linking=attack>0||lastPose.load>.25f;
        CaptureEntry();carry=false;
        startYaw=visualYaw;
        Vector3 direction=queued>=0?releaseDir:aim;
        EndStroke();struck.Clear();
        move=k;attack=pattern.duration;hit=false;me.dir=direction;buffer=0;queued=-1;
        swing=Root(k,me.p,direction);
        if(instant)swing.power*=1+.4f*(bag[34]-1);
        combo=k<3?(k+1)%(bag[3]>0?2:3):0;comboWindow=attack/Speed+(path==1?.62f:.42f);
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

    // Enhanced roguelike whip-snap presentation curve (Pow 2.9+ snap + elastic overshoot + crisp poised settle).
    // V06 -inkReview keeps cut.Sweep/Blade untouched so 30/60/120Hz regression stays bit-identical.
    float VisualSweep(Cut cut,float t){
        if(!Enhanced)return cut.Sweep(t);
        if(t<=cut.wind)return cut.start;
        if(t<=cut.contact){
            float u=Clamp01((t-cut.wind)/Max(.001f,cut.contact-cut.wind));
            float power=move<2?2.95f:move==2?3.15f:2.85f;
            return cut.start*(1f-Pow(u,power));
        }
        float q=Clamp01((t-cut.contact)/Max(.001f,cut.exit-cut.contact));
        float whip=1f-Pow(1f-q,3.1f);
        // Subtle whip-snap overshoot at peak release that settles crisply into zanshin (定势残心).
        float overshoot=(move>=2?11f:7.5f)*Sign(cut.end)*Sin(q*PI)*(1f-q);
        return cut.end*whip+overshoot;
    }
    // Body compression is independent of root travel and damage timing.
    float Compression(Cut cut,float t){
        if(move==0)return SmoothStep(0,1,InverseLerp(.022f,.099f,t));
        if(move==1)return .91f-.77f*SmoothStep(0,1,InverseLerp(.065f,.162f,t));
        if(move==2)return .32f+.68f*SmoothStep(0,1,InverseLerp(.123f,.222f,t));
        return cut.Drive(t);
    }
    float Elevation(Cut cut,float angle){
        float phase=InverseLerp(cut.start,cut.end,angle);
        if(move==0)return .21f-.39f*phase;
        if(move==1)return -.36f+1.06f*SmoothStep(0,1,phase);
        if(move==2)return .42f*Cos(phase*PI*2)-.08f;
        return cut.rise*(-angle/cut.start);
    }
    float TurnAngle(float angle,float drive){
        // The third cut turns through a complete revolution. Unwind only the first two cuts.
        if(move==0)return angle*.66f-36*drive;
        if(move==1)return angle*.74f+24*(1-drive);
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
            float u=Clamp01((.17f-dash)/.055f);
            float settle=SmoothStep(0,1,1-dash/.071f);
            float pull=SmoothStep(0,1,u);
            angle=LerpAngle(Join(entry.angle,135,entrySpeed,u,.055f),31,settle);
            twist=LerpAngle(Join(entry.twist,39,entryTwist,u,.055f),-7,settle);
            reach=Lerp(Lerp(entry.reach,.6f,pull),.06f,settle);
            drive=Lerp(entry.drive,1,pull)*(1-settle);
            lift=entry.lift*(1-pull);load=entry.load*(1-pull);
            run=.3f*(1-settle);
            if(trail==null){trail=CutStroke(.19f,.21f);strokes.Add(trail);}
            trail.Add(me.p+Vector3.up*.18f,1-dash/.17f);
            if(dash<=0)EndStroke();
        }else if(swinging){
            run=0;before=cut.duration-attack;
            attack=Max(0,attack-dt*Speed);t=cut.duration-attack;
            float wind=SmoothStep(0,1,InverseLerp(0,cut.wind,t));
            // Allow a last input correction before the first bristle touches down.
            if(move<3&&keyboardFacing&&before<cut.wind&&me.dir!=aim){
                me.dir=aim;Approach();
            }
            float finish=SmoothStep(0,1,InverseLerp(cut.exit,cut.duration,t));
            bool held=Enhanced&&move>=3&&!carry&&t>cut.exit;
            float settle=held?SmoothStep(0,1,InverseLerp(.34f,1f,finish)):finish;
            float follow=1-settle;
            float progress=cut.Drive(t);
            float pressure=Compression(cut,t);
            load=wind*(1-pressure)*follow;
            drive=pressure*follow;
            me.p=Bound(attackStart+me.dir*(approach*progress));
            float sweepAngle=VisualSweep(cut,t);
            angle=sweepAngle;
            if(t>cut.exit){
                // Crisp zanshin hold on the opening fraction of recovery before returning to guard.
                float settleT=held?settle:Enhanced?SmoothStep(0,1,InverseLerp(.22f,1f,finish)):finish;
                angle=Lerp(cut.end,move==2?-329:31,settleT);
            }
            reach=Lerp(.06f,1,Min(wind,follow));
            lift=Elevation(cut,sweepAngle);
            float rest=move==2&&t>cut.exit?-367:-7;
            twist=Lerp(rest,TurnAngle(angle,drive),Min(wind,follow));
            if(t<cut.wind){
                float u=t/cut.wind;
                float atWind=Compression(cut,cut.wind);
                angle=Join(entry.angle,cut.start,entrySpeed,u,cut.wind);
                twist=Join(entry.twist,TurnAngle(cut.start,atWind),entryTwist,u,cut.wind);
                drive=Lerp(entry.drive,atWind,wind);
                reach=Lerp(entry.reach,1,wind);
                load=Lerp(entry.load,1-atWind,wind);
                lift=Lerp(entry.lift,Elevation(cut,cut.start),wind);
            }
            if(before<=cut.exit&&t>cut.exit)carry=continuing&&move<2;
            if(carry){
                // If released before the chain window, flow back from the
                // same extended pose instead of snapping to normal recovery.
                float u=SmoothStep(0,1,InverseLerp(cut.exit+.034f,cut.duration,t));
                float arc=SmoothStep(0,1,InverseLerp(cut.exit,cut.exit+.085f,t));
                angle=Lerp(Lerp(cut.end,Cut.All[move==1&&bag[3]>0?0:move+1].start,arc),31,u);
                drive=(1-u)*Lerp(pressure,move==0?.89f:.35f,arc);
                load=(1-u)*(1-pressure)*(1-arc);
                reach=(1-u)*(.98f-.18f*arc)+.06f*u+.02f*(1-arc);
                twist=Lerp(TurnAngle(angle,drive),-7,u);
            }
            if(t>cut.exit)lift*=carry?1-SmoothStep(0,1,InverseLerp(cut.exit+.034f,cut.duration,t)):follow;

            drift=Lerp(drift,Sign(cut.start)*(Enhanced?(move>=2?118f:92f):70f)*drive,1-Exp(-26*dt));

            if(t>=cut.wind&&before<cut.wind){
                trail=CutStroke(cut.width*(Enhanced&&move>=2?1.38f:1)*(Raging&&move<3?2.35f:1),move==0?.18f:move==1?.24f:.375f,Enhanced&&(move==6||crit&&move<2)?2:move<3?move:-1);strokes.Add(trail);
            }
            if(trail!=null){
                // Use a higher sample rate than the simulation for a smooth curved tip path.
                float until=Min(t,cut.exit),start=Max(before,cut.wind);
                int steps=Max(1,CeilToInt((until-start)*380));
                var facing=Quaternion.LookRotation(me.dir);
                float recoil=Max(0,me.hurt-dt)*4;
                for(int i=0;i<=steps;i++){
                    float time=Lerp(start,until,(float)i/steps);
                    float sweep=VisualSweep(cut,time);
                    float slope=Elevation(cut,sweep);
                    float lunge=cut.Drive(time);
                    var origin=Bound(attackStart+me.dir*(approach*lunge));
                    float compression=Compression(cut,time);
                    var tip=origin+facing*me.rig.SampleTip(clock,sweep,slope,compression,TurnAngle(sweep,compression),recoil);
                    float phase=InverseLerp(cut.start,cut.end,sweep);
                    // A small dry-brush flare, zero at the centre of the cut.
                    float flare=.028f*Sin(PI*sweep/cut.start);
                    if(bag[17]>0)tip=origin+(tip-origin)*ArcScale(move);
                    var ink=tip+Vector3.ProjectOnPlane(tip-origin,Vector3.up).normalized*flare;
                    trail.Add(ink,phase);
                }
                if(t>=cut.exit)EndStroke();
            }
            if(t>=(move>=5?cut.contact:cut.wind)&&before<cut.exit)Strike(before,t);
            if(before<cut.exit&&t>=cut.exit&&move>=2&&move!=3&&bag.Active)Emit(Signal.OnSheathe,swing);
        }else{
            me.dir=aim;me.p=Bound(me.p+walk*dt*(charging?2.25f:4.9f));
            if(charging){
                float draw=SmoothStep(0,1,hold/.105f);
                float tension=.42f+.58f*Clamp01(hold);
                load=draw*tension;angle=Lerp(31,64+62*tension,draw);
                reach=Lerp(.06f,.38f,draw);twist=Lerp(-7,41*tension,draw);lift=-.3f*draw;
                if(hold>=.95f&&chargePulse==0){chargePulse=1;if(Enhanced)ColdSpark();else Play(3,0);}
                if(hold>.12f){
                    var v=Rot(me.dir,clock*620);
                    var m=Mark(.17f);
                    m.Dot(me.p+v*(.56f+.54f*tension)+Vector3.up*.18f,.034f,.68f);m.Apply();
                }
            }else{
                chargePulse=0;
                float sway=Sin(me.step)*run;
                angle+=sway*6;twist-=sway*7;reach+=.035f*run;
            }
        }
        if(!swinging)drift*=Exp(-10*dt);
        me.hurt=Max(0,me.hurt-dt);
        me.step+=dt*Lerp(2,13,run);
        me.rig.root.position=me.p;
        UpdateFacing(swinging,dash>0,t,cut,dt,run,ref twist);
        if(poseReady){
            angularSpeed=DeltaAngle(lastPose.angle,angle)/dt;
            twistSpeed=DeltaAngle(lastPose.twist,twist)/dt;
        }
        poseReady=true;
        lastPose=new Posture{angle=angle,twist=twist,drive=drive,reach=reach,load=load,lift=lift};
        float drama=Enhanced?(swinging?(move>=2?1f:.76f):charging?.88f:0f):0f;
        me.rig.Hero(clock,me.step,Quaternion.Inverse(me.rig.root.rotation)*walk*run,angle,lift,reach,drive,load,twist,me.hurt*4,drift,drama);
        me.rig.FollowThrough(dt,visualYaw,twist,drive*(Enhanced&&move>=2?1.28f:1f),run);
        me.rig.Flutter(dt,clock,Clamp01(run+drive*(Enhanced?1.55f:1f)+load*.45f));
        me.rig.Tint(me.hurt>.185f?.5f:0);
        me.shadow.Move(me.p);
    }
    void UpdateFacing(bool swinging,bool evading,float t,Cut cut,float dt,float run,ref float twist){
        float targetYaw=Atan2(me.dir.x,me.dir.z)*Rad2Deg;
        if(swinging)visualYaw=LerpAngle(startYaw,targetYaw,SmoothStep(0,1,t/cut.wind));
        else visualYaw=MoveTowardsAngle(visualYaw,targetYaw,(evading?3800:1850)*dt);
        // Bank into a turn without filtering the input vector or delaying the cut.
        float lean=Clamp(DeltaAngle(visualYaw,targetYaw)*.25f,-19,19)*run;
        bank=Lerp(bank,lean,1-Exp(-26*dt));
        if(!swinging&&!evading)twist+=bank;
        me.rig.root.rotation=Quaternion.Euler(0,visualYaw,0);
    }
    void Strike(float before,float t){
        var cut=pattern;
        bool first=before<(move>=5?cut.contact:cut.wind);
        if(first){
            swing.critical=crit||move==6;
            fullPower=IsCrit(swing);
            swing.p=me.p;swing.d=me.dir;
            swing.width*=Range(move);
            if(whirl){swing.spin=true;swing.width*=1.45f;swing.power*=1+.35f*(bag[32]-1);whirl=false;SpinFx(swing);}
            
            if(bag.Active)Emit(Signal.OnSwing,swing);
            if(move>=5){
                var line=CutStroke((move==6?.22f:.13f)*(Enhanced?1.45f:1),.35f,Enhanced&&move==6?2:-1);strokes.Add(line);
                for(int i=0;i<=60;i++)
                    line.Add(me.p+me.dir*(swing.width*i/60)+Vector3.up*(.75f+.17f*i/60),i/60f);
                line.sealedEnd=true;
            }
        }
        foreach(var e in Targets(me.p,me.dir,move>=5&&bag[6]>0)){
            if(e.hp<=0||struck.Contains(e))continue;
            Vector3 delta=e.p-me.p;
            float along=Vector3.Dot(delta,me.dir);
            if(delta.magnitude>swing.width+.24f)continue;
            if(swing.spin){if(!first)continue;}else if(move>=5){
                if(!first||along<-.15f||(delta-me.dir*along).magnitude>.74f*Range(move))continue;
            }else{
                float rel=Vector3.SignedAngle(me.dir,delta,Vector3.up)*Sign(cut.start);
                float upper=cut.Blade(before)*Sign(cut.start);
                float lower=cut.Blade(t)*Sign(cut.start);
                if(upper>160&&rel<-150)rel+=360;
                if(rel>upper+10||rel<lower-3)continue;
            }
            ResolveContact(e,delta,cut);
        }
    }

    // Per-target interruption and spray, one shared accent for the cut.
    void ResolveContact(Fighter e,Vector3 delta,Cut cut){
        struck.Add(e);
        Prepare(swing,e);
        bool heavy=move>=2||IsCrit(swing);
        float amount=bag.Active||campaign?HitPower(swing,e):(move<2?1:move<4?2:3)*(fullPower?2:1);
        e.hp-=amount;
        bool kill=e.hp<=0;
        if(kill)Award(e);
        DamageEvent(swing,e,amount);
        var v=Unit(Unit(delta)+me.dir*.47f);
        if(!kill&&e.type==3&&move<2&&e.wind>0)return;
        e.reaction=move<3?move:Enhanced?3:-1;
        if(Enhanced&&!kill&&e.master==null)e.squeeze=.085f;
        e.hitDir=v;
        if(kill&&heavy)e.heavyKill=true;
        e.push=v*(kill?(Enhanced&&heavy?(fullPower?15.5f:13.2f):10f):heavy?6.8f:3.5f);
        if(e.flight!=null)e.push=e.flight.d*12.58f;
        if(kill||e.master==null){
        e.hurt=heavy?.32f:.24f;e.wind=e.travel=e.swipe=0;e.wait=e.hurt+.18f;
        e.CancelTell();e.dir=-v;
        }else {e.push=Vector3.zero;e.reaction=-1;}
        var at=e.p+Vector3.up*.96f-v*.22f;
        impacts.Add(Enhanced?Impact.Acquire(at,v,heavy,fullPower,move,Dye(fullPower?2:0),heavy&&fullPower?.38f:0)
            :new Impact(at,v,heavy,fullPower,cutIndex:move));
        if(hit)return;
        hit=true;crit=false;
        weight=fullPower?.16f:heavy?.105f:.055f;
        if(Enhanced){
            float factor=swing.chain.accent?.18f:Clamp((elapsed-lastAccent)/.21f,.4f,1);
            weight*=factor;freeze=Max(freeze,(move switch{0=>.026f,1=>.032f,2=>.054f,3 or 4=>.064f,5=>.080f,_=>.088f})*factor);
            lastAccent=elapsed;swing.chain.accent=true;
        }else freeze=fullPower?Max(.085f,cut.stop):cut.stop;
        var accent=move==0?Rot(me.dir,58):move==1?Rot(me.dir,-42):me.dir;
        kick=-accent*weight;flash=weight;
        Play(kill?2:1,move);
    }
    bool fullPower;
}
