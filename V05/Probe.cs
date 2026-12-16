// Compiled into the isolated measurement player only.
using UnityEngine;
using System.Collections;
using System.IO;
using SW=System.Diagnostics.Stopwatch;
using static UnityEngine.Mathf;
public partial class Court {
    Vector3 auditTip,auditInk;
    bool gotTip;
    float worstTip,worstInk;
    int tipFrames;
    void TipError(){
        if(!gotTip)return;
        gotTip=false;
        Vector2 ScreenPoint(Vector3 p)=>cam.WorldToScreenPoint(p);
        var visible=ScreenPoint(me.rig.edge.TransformPoint(Vector3.up*1.105f));
        worstTip=Max(worstTip,Vector2.Distance(visible,ScreenPoint(auditTip)));
        worstInk=Max(worstInk,Vector2.Distance(visible,ScreenPoint(auditInk)));
        tipFrames++;
    }
    int sampleCount,poses,frame,scenario;
    StreamWriter trace;
    long ticks;
    void State(float h,Vector3 walk){
        if(trace==null)return;
        trace.Write($"{scenario},{frame},{h:R},{walk.x:R},{walk.z:R},{me.p.x:R},{me.p.z:R},{me.dir.x:R},{me.dir.z:R},{me.hp},{move},{attack:R},{hold:R},{dash:R},{inv:R},{charges},{crit},{slow:R},{freeze:R},{hit},{kills},{impacts.Count},{shake:R},{flash:R},{queued},{buffer:R}");
        foreach(var e in mob)trace.Write($",{e.hp},{e.p.x:R},{e.p.z:R},{e.wind:R},{e.tell!=null},{struck.Contains(e)},{e.hurt:R}");
        trace.WriteLine();
    }
    void Room(int k){
        Random.InitState(27);ResetRoom();clock=0;move=0;hit=false;
        aim=P(1,0);scenario=k;
        if(k==1)foreach(var e in mob){e.p=P(-7,4);e.wait=9;}
        if(k==2||k==6){mob[0].p=P(1.75f,0);mob[1].p=P(1.75f,.24f);if(k==6)mob[1].hp=1;}
        if(k==5)ended=true;
        poses=sampleCount=0;ticks=0;
    }
    void Feed(int i,float dt,float time){
        frame=i;
        var walk=Vector3.zero;
        if(scenario==3){
            walk=time<.17f?P(1,0):time<.4f?P(-1,0):P(0,1);
            Direct(walk,Vector2.zero,walk);
            if(time>=.42f&&time-dt<.42f)Evade(walk);
        }
        if(scenario==4){
            if(i==0)charging=true;
            if(hold>=1)ReleaseCharge();
        }
        bool press=scenario==1||scenario==2||scenario==3||scenario==6;
        trace?.WriteLine($"I,{i},{dt:R},{press},{aim.x:R},{aim.z:R},{charging}");
        if(!ended)Simulate(Min(.05f,dt),walk,press);
    }
    IEnumerator Audit(){
        shakeEnabled=true;
        foreach(var c in Cut.All){
            const float h=.00001f;
            float l=-c.Sweep(c.contact-h)/h,r=c.Sweep(c.contact+h)/h;
            float dev=0;
            for(int i=0;i<=500;i++){
                float t=Lerp(c.wind,c.exit,i/500f);
                dev=Max(dev,Abs(c.Sweep(t)-c.Blade(t)));
            }
            Debug.Log($"SPEED {c.start} {l} {r} {dev}");
            Check("centre velocity "+c.start,Abs(r/l-1)<.05f);
        }
        float mirror=0;
        Vector3 Reflect(Vector3 p)=>new Vector3(-p.x,p.y,p.z);
        for(int i=0;i<=360;i++){
            var d=Rot(Vector3.forward,i)+Vector3.down*.35f;
            float curl=i/360f;
            var r=CourtArm.Solve(d,1,12+82*curl,24,curl);
            var l=CourtArm.Solve(Reflect(d),-1,12+82*curl,24,curl);
            mirror=Max(mirror,(Reflect(r.upper*Vector3.down)-l.upper*Vector3.down).magnitude);
            mirror=Max(mirror,(Reflect(r.lower*Vector3.down)-l.lower*Vector3.down).magnitude);
            mirror=Max(mirror,(Reflect(r.wrist*Vector3.forward)-l.wrist*Vector3.forward).magnitude);
            mirror=Max(mirror,(Reflect(r.wrist*Vector3.up)-l.wrist*Vector3.up).magnitude);
        }
        Debug.Log("MIRROR "+mirror);
        Check("mirrored arm bases",mirror<.001f);
        using(trace=new StreamWriter(ReviewPath("events.csv"))){
            foreach(int hz in new[]{30,60,120,0}){
                for(int k=0;k<=6;k++){
                    Room(k);float t=0;
                    for(int i=0;t<2;i++){
                        float dt=hz>0?1f/hz:i%9==1?.1f:i%9==5?.05f:1f/60;
                        Feed(i,dt,t);t+=dt;
                        if(k==1&&move==2&&attack==0){Debug.Log($"TRIPLE {hz} {poses} {sampleCount}");break;}
                    }
                    yield return null;
                }
            }
            foreach(float x in new[]{.001f,.4999f,.5f,.5001f,.9499f,.95f,.9501f,1.1499f,1.15f,1.1501f}){
                Room(4);hold=x;ReleaseCharge();
                Check("threshold "+x,queued==(x<.5f?3:x<.95f?4:x<=1.15f?6:5));
                Simulate(.016f,Vector3.zero,false);
            }
            Room(3);Evade(Vector3.zero);
            for(int i=0;i<10;i++)Simulate(.02f,Vector3.zero,false);
            Evade(P(-1,0));Check("reserve",charges==0);
            for(int i=0;i<68;i++)Simulate(.02f,Vector3.zero,false);
            Check("regen",charges==1);
            Room(1);Direct(P(-1,0),Vector2.zero,aim);Direct(Vector3.zero,Vector2.right*4,P(1,0));
            Check("four pixels",aim.x==-1);
            Room(2);shakeEnabled=false;
            for(int i=0;i<14;i++)Simulate(.01f,Vector3.zero,true);
            Check("no shake",hit&&(cam.transform.position-(focus-cam.transform.forward*24)).magnitude<.001f);
        }
        Debug.Log($"ANCHORS {tipFrames} raw {worstTip} ink {worstInk}");
        trace=null;
        Check("visible tip",tipFrames>1000&&worstTip<2&&worstInk<2);
        shakeEnabled=true;
        for(int k=0;k<3;k++){
            Room(2);
            var target=mob[0];
            mob[1].p=target.p;
            // Locked telegraphs prevent separation steering before contact.
            target.wind=mob[1].wind=.5f;
            target.hp=8;mob[1].hp=1;
            Begin(k);int stops=0;
            for(int j=0;j<45;j++){
                float prev=freeze;
                Simulate(.01f,Vector3.zero,false);
                if(freeze>prev){
                    stops++;
                    Debug.Log($"HIT {k} stop={freeze} hp={target.hp}/{mob[1].hp} impacts={impacts.Count} flash={flash} kick={kick.magnitude}");
                    Check("contact "+k,Abs(freeze-Cut.All[k].stop)<.00001f&&
                        target.hurt>0&&target.tell==null&&impacts.Count==2&&
                        mob[1].hp<=0&&target.hp>0&&flash>0&&kick.sqrMagnitude>0);
                }
            }
            Check("single accent "+k,stops==1);
        }
    }
    IEnumerator Bench(){
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"-syncTest")>=0)QualitySettings.vSyncCount=1;
        shakeEnabled=true;
        Debug.Log($"BENCH {Screen.width} {Screen.height} {Screen.currentResolution.refreshRateRatio} sync {QualitySettings.vSyncCount} {SystemInfo.graphicsDeviceName} {SW.Frequency}");
        var rows=new System.Text.StringBuilder(65536);
        rows.AppendLine("scene,frame,interval_ms,feed_ticks,pose_ticks,full,samples,alloc,gc,unity_bytes");
        Room(2);
        for(int i=0;i<150;i++){Feed(i,1f/60,i/60f);yield return null;}
        for(int k=0;k<6;k++){
            Room(k);yield return null;
            for(int i=0;i<108;i++){
                ticks=poses=sampleCount=0;
                long alloc=System.GC.GetAllocatedBytesForCurrentThread();
                long start=SW.GetTimestamp();
                Feed(i,1f/60,i/60f);
                long cost=SW.GetTimestamp()-start;
                alloc=System.GC.GetAllocatedBytesForCurrentThread()-alloc;
                rows.AppendLine($"{k},{i},{Time.unscaledDeltaTime*1000:R},{cost},{ticks},{poses},{sampleCount},{alloc},{System.GC.CollectionCount(0)},{UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()}");
                yield return null;
            }
        }
        File.WriteAllText(ReviewPath("bench.csv"),rows.ToString());
    }
}
