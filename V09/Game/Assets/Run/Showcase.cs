using UnityEngine;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;
public partial class Court {
    bool showcase;
    void Tableau(int scene){
        comparisonLayout=false;
        // Build one actual wave per shot without constructing and discarding two starter waves.
        campaign=true;seed=27;rolls=new(27);bag.Clear();bag.Take(new[]{2,5,29,41,23}[scene]);
        path=1;room=2;duel=seedCoins=slain=0;ResetRun();me.hp=bag.maxHp;
        clock=0;crit=charging=ended=false;shake=0;Enter(0);me.p=P(-2,0);aim=me.dir=Vector3.right;
        visualYaw=90;me.rig.root.position=me.p;
        foreach(var enemy in mob){Variant(enemy,0);enemy.rig.root.localScale=enemy.normalSize=Vector3.one;}
        if(scene==0){Take(40);Take(18);bag.coins=110;Fund();}
        if(scene==1){Take(20);Take(42);}
        if(scene==2)Take(34);
        if(scene==3)Take(39);
        if(scene==4){Take(13);Take(2);Take(11);}
        notice=-10;
        for(int i=0;i<mob.Count;i++){
            var e=mob[i];
            e.wait=.28f+.19f*i;e.hp=e.maxLife=scene==4?3:scene==2?(i%2==0?5:10):9;
            e.p=P(.1f+1.71f*(i%3),i==0?0:i<4?(i%2==0?1.8f:-1.8f):i==4?3.2f:i==5?-3.2f:0);
            if(scene==1)e.p=me.p+Rot(Vector3.right,i*49)*3.6f;
            if(scene==4&&i==0)e.hp=1;
            if(scene==4&&i>2)e.hp=10;
        }
        veil=1;framing=5.5f;
    }
    void Perform(int scene,int tick){
        var e=Near(me.p);
        if(e!=null)aim=Unit(e.p-me.p);
        if(tick==0)Begin(scene==1?4:scene==2?5:scene==4?6:0);
        if(scene==0&&tick==110&&bag[18]>0&&mob.Count>0){inv=0;Harm(mob[0]);}
        if(attack<=0&&freeze<=0&&dash<=0&&e!=null){
            if(tick>98&&scene==1)Begin(5);
            else if(scene==2)Begin(eyeUntil>elapsed?5:4);
            else if((e.p-me.p).magnitude<2.6f)Begin(combo);
        }
        Simulate(1/60f,e!=null&&(e.p-me.p).magnitude>2?aim:Vector3.zero,false);
    }
    IEnumerator Showcase(){
        source.mute=true;shakeEnabled=true;
        Time.captureFramerate=60;
        mixdown=new float[44100*19];recording=true;
        var capture=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var end=new WaitForEndOfFrame();
        var data=new byte[1280*720*3];
        using(var file=File.Create(Out("s3a.rgb"))){
            for(int n=0;n<1140;n++){
                sampleStart=n*735;
                if(n<300){
                    if(n==0)Crossing(3);
                    AdvanceTravel(1/60f,false);
                }else if(n<660){
                    int k=(n-300)%180,scene=n<480?1:2;
                    if(k==0)Tableau(scene);
                    Perform(scene,k);
                }else if(n<792){
                    if(n==660)Crossing(5);
                    AdvanceTravel(1/60f,false);
                }else{
                    int k=n-792;
                    if(k==0){
                        MasterScene();Take(2);Take(25);Take(21);Take(17);
                        me.hp=2;lostInk=3;RightDown();
                    }
                    var boss=mob[0];aim=Unit(boss.p-me.p);
                    if(charging&&hold>=.95f)ReleaseCharge();
                    if(boss.wind>0&&boss.wind<.11f&&Threatens(boss))Evade(Rot(boss.dir,90));
                    Simulate(1/60f,(boss.p-me.p).magnitude>2&&!charging?aim:Vector3.zero,!charging);
                }
                RecordBed();
                yield return end;
                capture.ReadPixels(new Rect(0,0,1280,720),0,0,false);
                capture.GetRawTextureData<byte>().CopyTo(data);
                file.Write(data,0,data.Length);
                yield return null;
            }
        }
        recording=false;
        using(var audio=new BinaryWriter(File.Create(Out("s3a.pcm"))))
            for(int i=0;i<mixdown.Length;i++)audio.Write((short)(27400*Tanh(.83f*mixdown[i])*Clamp01((mixdown.Length-i)/3200f)));
        Destroy(capture);Debug.Log("SHOWCASE 1140");Application.Quit();
    }
    IEnumerator MeasureCuts(){
        var timing=new FrameTiming[1];
        var gpus=new System.Collections.Generic.List<double>(1200);
        float worst=0;
        int over22=0;
        // Warm one brief rendered combat pass (including first contact) so Metal PSOs are live before timing starts.
        Tableau(0);
        for(int w=0;w<18;w++){Perform(0,w);yield return null;}
        // Hold the samples until the last frame. Disk I/O is not part of combat.
        var samples=new (float ms,double gpu,double us,int collections)[1200];
        for(int j=0;j<20;j++){
                for(int k=0;k<60;k++){
                    int before=System.GC.CollectionCount(0);
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
                    if(k==0)Tableau(j%5);
                    Perform(j%5,k);
                    double us=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1e6/System.Diagnostics.Stopwatch.Frequency;
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    double gpu=FrameTimingManager.GetLatestTimings(1,timing)>0?timing[0].gpuFrameTime:0;
                    float ms=Time.unscaledDeltaTime*1000;
                    if(gpu>0)gpus.Add(gpu);
                    worst=Max(worst,ms);
                    if(ms>22f)over22++;
                    samples[j*60+k]=(ms,gpu,us,System.GC.CollectionCount(0)-before);
                }
        }
        using(var file=new StreamWriter(Out("s3a-frames.csv"))){
            file.WriteLine("scene,frame,interval,gpu,us,collections");
            for(int i=0;i<samples.Length;i++)
                file.WriteLine($"{i/60},{i%60},{samples[i].ms:F3},{samples[i].gpu:F5},{samples[i].us:F3},{samples[i].collections}");
        }
        gpus.Sort();
        double p95=gpus.Count>0?gpus[CeilToInt(gpus.Count*.95f)-1]:999;
        Test($"720p first strikes GPU P95 {p95:F3}",gpus.Count>1100&&p95<=5.0);
        Test($"worst interval {worst:F3} over22={over22}",over22==0&&worst<=22f);
    }
}
