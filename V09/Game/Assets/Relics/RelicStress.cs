using UnityEngine;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;
using Watch=System.Diagnostics.Stopwatch;
public partial class Court {
    string Out(string file)=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,stress?"Output/StressS3a":"Output",file);
    int errors;
    void Test(string name,bool ok){
        if(!ok)errors++;
        Debug.Log((ok?"PASS ":"FAIL ")+name);
    }
    Cast Case(int id,int k=0){
        LoadSet(0);Take(id);rolls=new(27);aim=Vector3.right;
        for(int i=0;i<mob.Count;i++){
            mob[i].p=P(1+i,0);mob[i].wait=5;mob[i].hp=10;
        }
        return Root(k,me.p,aim);
    }
    void Units(){
        var a=Case(1);Test("01",Damage(a)==1.5f&&Damage(Root(1,me.p,aim))==1);
        a=Case(2,2);Take(2);Test("02",IsCrit(a)&&Approximately(Damage(a),4.8f));
        Case(3);Begin(1);bool quick=combo==0&&Speed==1.35f;
        Take(8);Take(2);Evade(aim);Simulate(.2f,aim,false);
        Test("03",quick&&mob[4].hp==6);
        Case(4);Emit(Signal.OnMoveStep,null,null,4.51f);ReleaseCharge();Begin(queued);Test("04",move==5&&!stored);
        a=Case(5,3);Emit(Signal.OnSwing,a);
        for(int i=0;i<29;i++)Drain(.01f);
        Test("05",mob[3].p.x<1.65f&&mob[3].hurt>=.35f&&mob[5].p.x==6);
        Case(6);(mob[0].p,mob[1].p)=(mob[1].p,mob[0].p);Begin(5);Strike(0,.15f);
        Test("06",mob[1].hp==7&&Approximately(mob[0].hp,5.8f));
        Case(7);Evade(aim);
        for(int i=0;i<16;i++)Simulate(1/60f,aim,false);
        Test("07",dash==0&&derived==4&&mob[0].hp==9&&mob[1].hp==9&&mob[2].hp==9&&mob[3].hp==9&&mob[4].hp==10);
        Case(8);Evade(aim);Simulate(.2f,aim,false);Test("08",mob[4].hp==8&&attack==0);
        Case(9);var e=mob[0];e.wind=.16f;e.dir=-aim;
        bool held=!Counter(false)&&e.wind>0&&Counter(true);Drain(.01f);
        Test("09",held&&e.wind==0&&e.hp==8);
        a=Case(10);for(int i=0;i<3;i++)DamageEvent(a,mob[i],1);
        Test("10",derived==1&&pending[0].shape==Shape.Blade);
        a=Case(11);for(int i=1;i<32;i++)Take(11);
        Spawn(a,15,null,a.Copy());Test("11",derived==2&&pending[1].id==11&&pending[1].due==.06f);
        a=Case(12);Emit(Signal.OnCrit,a,mob[0]);bool near=pending[0].target==mob[1];
        foreach(var f in mob)f.hp=0;
        Emit(Signal.OnCrit,a,mob[0]);Test("12",near&&derived==1);
        a=Case(13);Emit(Signal.OnKill,a,mob[0]);Test("13",pending[0].due==.08f&&pending[0].power==.75f&&pending[0].p==mob[0].p);
        a=Case(14);Evade(-aim);bool spent=charges==1;Emit(Signal.OnKill,a,mob[0]);Test("14",spent&&charges==2);
        a=Case(15);Take(15);Emit(Signal.OnSwing,a);Test("15",derived==2&&pending[0].power==.45f&&pending[1].due==.05f);
        a=Case(16,5);DamageEvent(a,mob[0],3);Test("16",pending[0].width==2.4f&&pending[0].due==.28f);
        a=Case(17);LoseInk(4);bool huge=ArcScale(1)>2.5f;me.hp++;
        Test("17",huge&&Approximately(Damage(a),2.6f)&&Approximately(ArcScale(1),2.12f));
        Case(18);bag.coins=45;Harm(mob[0]);Harm(mob[1]);Test("18",spends==1&&bag.coins==25&&me.hp==5&&inv==.9f);
        a=Case(19);Emit(Signal.OnSpendCoin,a,null,40);Test("19",Damage(a)==1.1f);
        a=Case(20,3);var struckOne=mob[0];var second=mob[1];
        LaunchEnemy(a,struckOne,aim);struckOne.p=P(1.3f,0);Crash(struckOne,.01f);Drain(.01f);
        bool hitPair=second.flight!=null&&Approximately(second.hp,7.8f);
        second.p=P(8.1f,0);Crash(second,.01f);Drain(.01f);
        Test("20",hitPair&&crashes==2&&Approximately(struckOne.hp,7.8f)&&Approximately(second.hp,5.6f));
        a=Case(21);Emit(Signal.OnSwing,a);for(int i=0;i<25;i++)Drain(.01f);
        Test("21",mob[0].hp==9&&mob[4].hp==9&&mob[5].hp==10);
        a=Case(22,3);Emit(Signal.OnSwing,a);for(int i=0;i<251;i++)Drain(.01f);
        Test("22",Abs(mob[0].hp-4.96f)<.001f&&pending.Count==0);
        a=Case(23);mob[0].hp=0;Emit(Signal.OnKill,a,mob[0]);for(int i=0;i<25;i++)Drain(.01f);
        Test("23",derived==2&&mob[1].hp<7&&mob[2].hp<7);
        a=Case(24);Take(11);Spawn(a,11,null,a.Copy());Test("24",bag.maxHp==1&&me.hp==1&&derived==2&&Approximately(Chance,.4f));
        Spawn(a,11,null,a.Copy());Spawn(a,15,null,a.Copy(),0,100);
        Test("guard",reentries>=1&&peak==48&&capped>0);
        Case(18);Take(19);Take(24);bag.coins=80;Harm(mob[0]);
        Test("ledger",bag.coins==60&&bag.coinsSpent==20&&me.hp==1&&Damage(Root(0,me.p,aim))==1.05f);
        Case(15);Begin(0);Emit(Signal.OnSwing,swing);ResetRoom();
        Test("restart",pending.Count==0&&bag[15]==1&&bag.coins==0&&bag.maxChainDepth==0);
    }
    void Scenario(int set,int count){
        Random.InitState(27);rolls=new(27);clock=0;
        LoadSet(set==6?0:set);
        if(set==6){
            seedCoins=bag.coins=60;
            for(int j=1;j<=42;j++)Take(j);Fund();
            foreach(int j in new[]{11,15,23}){Take(j);Take(j);}
        }
        Wave(count);elapsed=6;notice=-10;
    }
    void Bot(int i,int set){
        var e=Near(me.p);
        if(e!=null)aim=Unit(e.p-me.p);
        float range=e==null?100:(e.p-me.p).magnitude;
        if(e!=null&&attack<=0&&dash<=0&&freeze<=0){
            if((set==2||set==6&&i>0)&&charges>0&&range<5)Evade(aim);
            else if(set==1&&range<4.6f||set==2&&stored)Begin(5);
            else if(range<2.42f||set==6)Begin(combo);
        }
        Simulate(1/60f,range>2.42f&&e!=null?aim:Vector3.zero,false);
    }
    IEnumerator Stress(){
        Directory.CreateDirectory(Out(""));source.mute=true;shakeEnabled=true;
        for(int i=0;i<8;i++)yield return null;
        Debug.Log($"DEVICE {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
        Units();ExtraUnits();yield return null;
        Case(29);yield return new WaitForSecondsRealtime(.36f);
        Peak(true);float first=peakAt;
        Test("peak stop",freeze>=.045f&&freeze<=.068f);
        feedbackTime+=.19f;freeze=0;Peak(true);
        Test("peak cooldown",freeze==0&&peakAt==first);
        yield return null;
        Test("impact frame one",Shader.GetGlobalFloat("_ImpactFlash")==1);
        yield return null;
        Test("impact frame two",Shader.GetGlobalFloat("_ImpactFlash")==1);
        yield return null;
        Test("impact expires",Shader.GetGlobalFloat("_ImpactFlash")==0);
        int oldFrame=impactFrame;Peak(true);
        Test("flash cooldown",impactFrame==oldFrame);
        shakeEnabled=false;yield return new WaitForSecondsRealtime(.36f);Peak(true);
        Test("flash disabled",impactFrame==oldFrame);shakeEnabled=true;
        Scenario(6,12);
        int busiest=0;
        for(int n=0;n<70;n++){
            Bot(n,6);yield return null;
            busiest=Max(busiest,usedBrushes);
        }
        Test("paint rendered",busiest>0&&peak<=48);
        var testCut=Case(2,2);
        mob[0].hp=1;Touch(testCut,mob[0]);
        Test("critical silhouette and zoom",Lit(mob[0])>=.78f&&Zoom()>=.025f&&Zoom()<=.042f);
        feedbackTime+=.17f;
        Test("release silhouette and zoom",Lit(mob[0])==0&&Approximately(Zoom(),0));
        var brush=Stroke.Rent(.2f,.3f);
        bool light=brush.Relief<=.15f;
        brush.Mineral(Dye(5),.9f);bool loaded=brush.Relief>=.75f;
        brush.Dispose();brush=Stroke.Rent(.2f,.3f);
        Test("mineral reset",light&&loaded&&brush.Relief<=.15f);brush.Dispose();

        Test("short sword ring",swordRingFx.length/.96f<=.32f);
        Aftermath.Clear();
        var high=cam.ViewportToWorldPoint(new Vector3(.5f,.86f,24));
        Aftermath.SpawnDragon(high,0);
        Test("one dragon no birds",Aftermath.ActiveElementCount==1);
        bool safeDragon=true,safeWall=true;
        for(int i=1;i<55;i++){
            Aftermath.Render(i/60f,cam);
            safeDragon&=Aftermath.Highest(cam)<=.9201f&&Aftermath.LastVertexCount>0;
        }
        Test("dragon below brocade",safeDragon);
        Aftermath.Render(.98f,cam);
        Test("cloud clears",Aftermath.ActiveElementCount==0&&Aftermath.LastVertexCount==0);
        bool spawned=Aftermath.SpawnPhoenix(Vector3.zero,Vector3.right,0);
        Aftermath.Render(0,cam,.21f);
        int bright=Aftermath.LastVertexCount;
        Test("phoenix enters",spawned&&bright>0&&Aftermath.ActiveMeshCount==2);
        Test("phoenix merges",!Aftermath.SpawnPhoenix(high,Vector3.left,.249f)&&Aftermath.ActiveElementCount==1);
        Aftermath.Render(0,cam,.61f);
        Test("phoenix tail during stop",bright>Aftermath.LastVertexCount&&Aftermath.LastVertexCount>0);
        Aftermath.Render(0,cam,.84f);
        Test("phoenix clears",Aftermath.ActiveElementCount==0&&Aftermath.LastVertexCount==0);
        Aftermath.SpawnWaveWall(high,Vector3.forward,0);
        Aftermath.SpawnWaveWall(high,Vector3.right,.05f);
        Test("wave merges",Aftermath.ActiveElementCount==1);
        for(int i=1;i<38;i++){
            Aftermath.Render(i/60f,cam);
            safeWall&=Aftermath.Highest(cam)<=.9201f&&Aftermath.LastVertexCount>0;
        }
        Test("wave below brocade",safeWall);
        Aftermath.Render(.7f,cam);
        Test("wave clears",Aftermath.ActiveElementCount==0&&Aftermath.LastVertexCount==0);
        Aftermath.SpawnVortexAftermath(Vector3.zero,0);
        Aftermath.Render(.2f,cam);
        Test("two cloud arcs without hooks",Aftermath.LastVertexCount==92&&Aftermath.ActiveElementCount==1);
        Aftermath.Render(.5f,cam);
        Aftermath.SpawnCursiveReeds(Vector3.zero,Vector3.right,0);
        Test("five cursive flicks",Aftermath.ActiveElementCount==5);
        Aftermath.Clear();
        Aftermath.SpawnRendPetals(Vector3.zero,0,5);
        Test("eight frost leaves",Aftermath.ActiveElementCount==8);
        Aftermath.Clear();
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
        bool zeroCombatText=typeof(Court).GetField("sealInk",flags)==null
            &&typeof(Court).GetMethod("Impression",flags)==null
            &&typeof(Court).GetMethod("GoldCaption",flags)==null;
        Test("zero combat text and seal stamp",zeroCombatText);

        Case(34,3);mob[0].hp=1;Emit(Signal.OnKill,Root(3,me.p,aim),mob[0]);
        Case(18);bag.coins=40;Harm(mob[0]);
        Aftermath.Render(elapsed+.06f,cam);
        int meshObjs=0;
        foreach(var mf in Object.FindObjectsByType<MeshFilter>())
            if(mf.gameObject.name.StartsWith("PoeticAftermath"))meshObjs++;
        bool batchedActive=aftermath!=null&&aftermath.ActiveMeshCount==2&&aftermath.ActiveElementCount>0&&aftermath.LastVertexCount>0&&meshObjs==2;
        ClearPaint();
        bool clearedClean=aftermath.ActiveMeshCount==2&&aftermath.ActiveElementCount==0;
        Test("poetic aftermath batched stroke mesh zero leak",batchedActive&&clearedClean);

        // Verify hitstop micro-jitter offsets enemy during freeze and restores cleanly after freeze.
        Case(2,2);var target=mob[0];target.basePos=target.rig.root.position=target.p;
        target.hitDir=Vector3.right;target.litUntil=feedbackTime+.1f;freeze=.05f;
        ApplyHitstopJitter();
        float jitDist=(target.rig.root.position-target.basePos).magnitude;
        bool jitterActive=target.jittered&&jitDist>.005f&&jitDist<=.05f;
        freeze=0;ApplyHitstopJitter();
        bool jitterRestored=!target.jittered&&(target.rig.root.position-target.basePos).magnitude<.0001f;
        Test("hitstop jitter and restore",jitterActive&&jitterRestored);


        using(var log=new StreamWriter(Out("trace.csv")))
        using(var stats=new StreamWriter(Out("runs.csv"))){
            log.WriteLine("chainId,depth,sourceRelicId,targetUid,damage,stopReason,attackId");
            stats.WriteLine("count,set,seconds,depth,derived,peak,reentry,limit,kills,coins,spent,burst,ok");
            trace.Write(log);
            for(int count=6;count<=12;count+=6)for(int set=0;set<=6;set++){
                Scenario(set,count);
                bool clean=pending.Count==0&&paidKills.Count==0&&derived==0&&impacts.Count==0&&strokes.Count==0;
                int i=0;
                while(kills<count&&i<1800&&me.hp>0){Bot(i++,set);if(i%50==0)yield return null;}
                bool ok=clean&&kills==count&&paidKills.Count==count&&duplicates==0&&clears==1&&peak<=48&&bag.coins+bag.coinsSpent==seedCoins+count+10+stolen;
                // Drain the remaining attacks without generating new player inputs.
                for(int t=0;t<300&&pending.Count>0;t++){
                    elapsed+=1/60f;Drain(1/60f);
                }
                ok&=pending.Count==0&&events.Count==0&&duplicates==0&&kills==count&&clears==1&&bag.coins+bag.coinsSpent==seedCoins+count+10+stolen;
                stats.WriteLine($"{count},{set},{i/60f:F3},{bag.maxChainDepth},{derived},{peak},{reentries},{capped},{kills},{bag.coins},{bag.coinsSpent},{bag.maxSingleBurstDamage:F2},{ok}");
                Test($"scenario {count} {set}",ok);trace.Write(log);yield return null;
            }
        }
        ScrollAssertions();
        yield return Interleaved();
        // Keep PNG readback, compression and file writes outside the timing run.
        yield return Gallery();
        Debug.Log($"COMPLETE errors={errors}");Application.Quit(errors==0?0:2);
    }
    IEnumerator Interleaved(){
        campaign=false;path=affix=0;
        System.GC.Collect();
        var timing=new FrameTiming[1];int valid=0;
        int[] overGPU=new int[6],overCPU=new int[6];
        int over22=0;
        var samples=new (int pass,int set,int i,double us,double gpu,float ms,int count)[816];
        int saved=0;
        {
            for(int pass=0;pass<=6;pass++){
                int set=pass%2==1?0:5;
                Scenario(set,12);
                for(int i=0;i<136;i++){
                    var start=Watch.GetTimestamp();
                    Bot(i,set);
                    double us=(Watch.GetTimestamp()-start)*1e6/Watch.Frequency;
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    if(pass==0)continue;
                    double gpu=FrameTimingManager.GetLatestTimings(1,timing)>0?timing[0].gpuFrameTime:0;
                    float ms=Time.unscaledDeltaTime*1000;
                    if(gpu>0)valid++;
                    if(gpu>5.0)overGPU[set]++;
                    if(us>1000000.0/60)overCPU[set]++;
                    if(ms>22f)over22++;
                    samples[saved++]=(pass,set,i,us,gpu,ms,derived);
                }
            }
        }
        using(var file=new StreamWriter(Out(stress?"perf.csv":"s3a-interleaved.csv"))){
            file.WriteLine("pass,set,frame,us,gpu,interval,derived");
            foreach(var s in samples)file.WriteLine($"{s.pass},{s.set},{s.i},{s.us:F3},{s.gpu:F5},{s.ms:F3},{s.count}");
        }
        Test("timing",saved==samples.Length&&valid>600&&Screen.width==1280&&Screen.height==720);
        Test($"60Hz CPU and GPU p95 over22={over22}",overCPU[0]<=20&&overCPU[5]<=20&&overGPU[0]<=20&&overGPU[5]<=20&&over22==0);
    }
    IEnumerator Gallery(){
        for(int j=0;j<8;j++){
            int set=j==6?5:j==7?1:j;
            Scenario(set,j==6?12:6);
            aim=Vector3.right;me.p=P(-2,0);
            for(int i=0;i<mob.Count;i++){
                var e=mob[i];e.wait=3;
                e.p=P(-.4f+i%3*1.86f,(i/3-1)*1.55f+.23f);
            }
            var rush=mob[2];rush.p=P(-3.7f,3);rush.dir=Unit(me.p-rush.p);rush.wind=.53f;
            rush.tell=new Brush(-1);rush.tell.Warn(rush.p,rush.dir,true);
            if(j==7){
                mob[3].p=P(3.36f,0);mob[4].p=P(2.4f,1.9f);mob[5].p=P(.4f,2.8f);
            }
            if(set==5){
                // A wounded front rank gives the first cut a lethal target.
                mob[0].hp=1;mob[3].hp=1;
                if(j==6)mob[6].hp=1;
            }
            if(set==2)Evade(aim);
            else if(set==1)Begin(5);
            else Begin(0);
            if(set==4)Harm(mob[0]);
            int steps=new[]{10,15,20,21,8,12,26,18}[j];
            for(int k=0;k<steps;k++){
                Simulate(1/60f,Vector3.zero,false);yield return null;
            }
            Debug.Log($"SHOT {j} derived={derived} kills={kills} wings={pending.FindAll(a=>a.shape==Shape.Butterfly).Count}");
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Out("court"+j+".png"),shot.EncodeToPNG());Destroy(shot);
        }
    }
}
