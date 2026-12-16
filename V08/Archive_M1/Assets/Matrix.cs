using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections;
using System.IO;
public partial class Court {
    static string output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Output"));
    IEnumerator Matrix(){
        yield return null;
        source.mute=true;shakeEnabled=true;
        for(int m=0;m<5;m++){
            int wild=int.Parse(System.Environment.GetEnvironmentVariable("WILD")??"93");
            int route=int.Parse(System.Environment.GetEnvironmentVariable("ROUTE")??"0");
            if(System.Environment.GetEnvironmentVariable("ONLY") is string only && only!=m.ToString())continue;
            ResetRoom();Random.InitState(27);elapsed=6;clock=0;
            if(m==0)foreach(var e in mob){e.p=P(-7.9f,5.5f);e.wait=500;e.hp=10000;}
            int swords=0,evades=0;double cost=0;int frames=0;
            if(m<2){
                for(int i=1;i<=(m==0?100:wild);i++){
                    Vector3 pos=Vector3.zero;
                    if(m==1){
                        for(int j=0;j<64;j++){
                            int k=i+j*101;
                            pos=P(6.7f*Sin(k*.57f),4.6f*Cos(k*.31f));
                            if(mob.TrueForAll(e=>(e.p-pos).magnitude>4.5f))break;
                        }
                    }
                    if(m==0)foreach(var e in mob)e.p=P(-7.9f,5.5f);
                    me.p=pos;aim=Rot(Vector3.right,m==0?0:i*137.5f);Begin((i-1)%3);
                    while(attack>0&&!ended)Simulate(1/60f,Vector3.zero,false);
                    if(m==0&&(i==1||i==10||i==50||i==100))for(int j=0;j<35;j++)Simulate(1/60f,Vector3.zero,false);
                    if(i%5==0)yield return null;
                }
            }
            bool ready=m!=2;
            for(int f=0;m!=0&&f<(m==4?600:1800)&&!ended;f++){
                Fighter nearest=null;
                foreach(var e in mob)if(e.hp>0&&(nearest==null||(e.p-me.p).sqrMagnitude<(nearest.p-me.p).sqrMagnitude))nearest=e;
                if(nearest!=null)aim=Unit(nearest.p-me.p);
                bool close=nearest!=null&&(nearest.p-me.p).magnitude<2.25f;
                var walk=close||nearest==null?Vector3.zero:aim;
                if(!ready){
                    ready=mob.TrueForAll(e=>e.p.x>3&&e.p.z< -1.5f);
                    walk=Unit(P(7.8f,-5.25f)-me.p);close=false;
                    if((me.p-P(7.8f,-5.25f)).magnitude<.12f)walk=Vector3.zero;
                    if(mob.Exists(e=>e.wind>0&&e.wind<.13f&&Threatens(e)))Evade(P(1,-1).normalized);
                    if(ready)Debug.Log("gather "+clock+" hp "+me.hp);
                }
                if(m==3&&nearest!=null){
                    close=false;walk=Vector3.zero;
                    if(f==0)Evade(Rot(Vector3.right,route*45));
                    if(kills>=2&&attack<=0&&dash<=0&&evades==0){Evade(-aim);evades=-1;}
                    if(dash<=0&&attack<=0&&queued<0){
                        charging=true;
                        if(hold>=.96f)ReleaseCharge();
                    }
                }
                long a=System.Diagnostics.Stopwatch.GetTimestamp();
                Simulate(m==4?1/30f:1/60f,walk,close||(m==1&&kills==6&&log.n<100));
                cost+=System.Diagnostics.Stopwatch.GetTimestamp()-a;frames++;
                if(f%24==0)yield return null;
            }
            evades=0;string seq="";
            for(int i=0;i<log.n;i++){
                var c=log.cuts[i];if(c.move==7)evades++;else swords++;
                if(c.Hit||m>1)seq+=$" {c.move}/{c.kill}@{CombatPaintLog.XY(c.center)}";
            }
            Debug.Log($"M1 P{m} swords={swords} evade={evades} hit={log.h} kills={kills} hp={me.hp} ended={ended} ready={ready} sim_us={cost*1e6/System.Diagnostics.Stopwatch.Frequency/Max(1,frames):F2} {seq}");
            if((m<2&&swords!=100)||(m==0&&log.h!=0)||(m!=0&&(!ended||kills!=6||me.hp<=0||!ready))||(m==3&&(swords>6||evades>2||evades<1))){
                Debug.LogError("M1 invalid P"+m);Application.Quit(3);yield break;
            }
            Export(m);yield return null;
        }
        Debug.Log("M1 DONE");Application.Quit();
    }
}
