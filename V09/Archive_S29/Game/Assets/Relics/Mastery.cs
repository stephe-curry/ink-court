using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    int lostInk,echoCount,crashes,echoSwings,marksBurst,detonated;
    float eyeUntil,borrowUntil;
    bool Raging=>bag[17]>0&&me.hp==1;
    float ArcScale(int k)=>Max(1+.28f*lostInk*(bag[17]>0?1:0),Raging&&k>=0&&k<3?2.65f:1);
    void LoseInk(int amount){lostInk+=amount;me.hp-=amount;}
    void RightDown(){
        if(eyeUntil>elapsed){charging=false;hold=0;releaseDir=aim;queued=5;return;}
        charging=true;hold=0;chargePulse=0;
    }
    readonly List<(Fighter e,float end)> linked=new();
    readonly List<(Vector3 p,float until)> stains=new();
    readonly List<(Vector3 p,Vector3 q,float start,int id)> accents=new();
    readonly List<Vector3> flood=new();
    void ClearWave(){
        linked.Clear();accents.Clear();flood.Clear();
        foreach(var e in mob){e.flight=null;e.cuts=0;}
    }
    void ClearVolume(){
        ClearWave();stains.Clear();eyeUntil=borrowUntil=0;SetEchoes(0);
    }
    void ResetMastery(){
        lostInk=(path==3?4:5)-bag.maxHp;crashes=echoSwings=marksBurst=detonated=0;
        ClearVolume();
    }
    void Mastery(Notice n){
        var a=n.a;var e=n.e;
        switch(n.kind){
            case Signal.OnSwing:
                if(bag[5]>0&&a.k>=2)
                    Spawn(a,5,null,Burst(a.p,4.8f+.6f*(bag[5]-1),0,Shape.Vortex),0);
                if(a.k>=3&&bag[42]>0){Conduct(a);Deposit(Bound(a.p+a.d*1.5f));}
                if(Raging&&a.k<3)Giant(a);
                for(int i=0;i<echoCount;i++){
                    var copy=a.Copy();copy.p=shadows[i].body.root.position;copy.echo=true;
                    copy.slot=i+1;copy.power*=.71f+.16f*(bag[40]-1);
                    Spawn(a,40,null,copy,.05f);
                }
                break;
            case Signal.OnHit:
                if(bag[20]>0&&a.k>=2&&e.hp>0)LaunchEnemy(a,e,Unit(e.p-a.p+a.d*.5f));
                if(bag[39]>0&&a.shape!=Shape.Relay)ThreadHit(a,e,n.value);
                if(bag[41]>0&&(a.k>=5||a.k>=0&&a.k<3))e.cuts=Min(5,e.cuts+1);
                if(Raging&&a.k>=0&&a.k<3&&a.id==0)Splash(new Cast{id=17,d=a.d},e.p);
                break;
            case Signal.OnDashThrough:
                if(bag[39]>0)Weave(e);
                if(bag[41]>0)e.cuts=Min(5,e.cuts+1);
                break;
            case Signal.OnSheathe:
                int beforeBurst=marksBurst;
                if(bag[41]>0)foreach(var f in mob)if(f.cuts>0&&f.hp>0){
                    float count=f.cuts;f.cuts=0;marksBurst++;
                    DirectInk(a,f,41,Shape.Rend,(count*1.15f+count*count*.35f)*(1+.45f*(bag[41]-1)));
                    accents.Add((f.p,new Vector3(count,0,0),elapsed,41));
                    if(Enhanced&&marksBurst==beforeBurst+1)Aftermath.SpawnRendPetals(f.p,elapsed,(int)count);
                }
                if(Enhanced&&marksBurst>beforeBurst)PlaySwordRing(.92f);
                break;
            case Signal.OnPerfectEvade:
                if(bag[40]>0&&!funded){borrowUntil=elapsed+4;SetEchoes(1);}
                break;
            case Signal.OnKill:
                if(bag[34]>0&&a.depth==0&&a.k>=3){
                    Peak(true);eyeUntil=elapsed+2.8f;accents.Add((e.p,e.p,elapsed,34));
                    if(Enhanced){Aftermath.SpawnDragon(e.p,elapsed);}
                }
                if(bag[42]>0)Deposit(e.p);
                break;
        }
    }
    void DirectInk(Cast parent,Fighter e,int id,Shape shape,float amount){
        Spawn(parent,id,e,new Cast{target=e,d=Unit(e.p-parent.p),p=e.p,power=amount,fixedPower=true,shape=shape});
    }
    bool DrawIn(Cast a,float dt){
        if(a.age<=dt+.00001f){
            a.d=me.dir;
            foreach(var e in mob)if(e.hp>0&&(e.p-a.p).magnitude<=a.width){
                a.hits.Add(e.uid);e.hurt=Max(e.hurt,.35f);e.wind=e.travel=0;e.CancelTell();
            }
        }
        var center=Bound(a.p+a.d*1.38f);
        foreach(var e in mob)if(a.hits.Contains(e.uid)&&e.hp>0){
            var v=e.p-center;
            e.p=Bound(center+Rot(v,dt*176)*Exp(-dt*(10+bag[5]*1.6f)));
        }
        if(a.age>=.14f&&a.age-dt<.14f&&Enhanced)Aftermath.SpawnVortexAftermath(center,elapsed);
        if(a.age>=.28f)Splash(new Cast{id=5,d=a.d,depth=2},center);
        return a.age<.28f;
    }
    void LaunchEnemy(Cast a,Fighter e,Vector3 d){
        if(!a.chain.thrown.Add(e.uid))return;
        e.flight=a.Copy();e.flight.d=d;e.flight.p=e.p;e.airborne=.41f;e.push=d*(6.8f*1.85f);
        e.hurt=Max(.36f,e.hurt);
    }
    void Crash(Fighter e,float dt){
        var a=e.flight;
        e.airborne-=dt;
        if(e.airborne<=0||e.hp<=0){e.flight=null;return;}
        Fighter struckOther=null;
        foreach(var other in mob)if(other!=e&&other.hp>0&&(other.p-e.p).sqrMagnitude<.92f&&Vector3.Dot(other.p-e.p,a.d)>0){
            struckOther=other;break;
        }
        if(struckOther==null&&Bound(e.p+a.d*.03f)==e.p+a.d*.03f)return;
        e.flight=null;e.push=-a.d*1.4f;crashes++;
        float amount=2.2f*bag[20];
        var blow=new Cast{shape=Shape.Collision,p=e.p,target=e,other=struckOther,d=a.d,power=amount,fixedPower=true};
        Spawn(a,20,e,blow);
        if(struckOther!=null){

            LaunchEnemy(a,struckOther,a.d);
        }
        freeze=Max(freeze,.015f);
        accents.Add((e.p,a.d,elapsed,20));
        if(Enhanced)Aftermath.SpawnWaveSplash(e.p,a.d,elapsed);
        Splash(new Cast{id=20,pigment=1,depth=2,d=a.d},e.p);
    }
    void Weave(Fighter e){
        if(e.hp<=0)return;
        for(int i=linked.Count-1;i>=0;i--)if(linked[i].e==e)linked.RemoveAt(i);
        linked.Add((e,elapsed+4));
        if(linked.Count>Min(4,2+bag[39]-1))linked.RemoveAt(0);
    }
    void ThreadHit(Cast a,Fighter e,float amount){
        bool existing=false;
        for(int i=0;i<linked.Count;i++)if(linked[i].e==e)existing=true;
        if(existing&&linked.Count>1){
            bool red=IsCrit(a),leaves=false;
            foreach(var knot in linked)if(knot.e!=e&&knot.e.hp>0){
                DirectInk(a,knot.e,39,Shape.Relay,amount*(.45f+.2f*(bag[39]-1))+(red?1.5f*bag[39]:0));
                if(red){
                    accents.Add((e.p,knot.e.p,elapsed,39));
                    if(Enhanced&&!leaves){Aftermath.SpawnCursiveReeds(e.p,knot.e.p,elapsed);leaves=true;}
                }
            }
            if(red){linked.Clear();return;}
        }
        if(a.k>=0&&a.k<3||a.shape==Shape.Contact)Weave(e);
    }
    const float PoolRadius=1.67f;
    void Deposit(Vector3 p){
        for(int i=0;i<stains.Count;i++)if((p-stains[i].p).sqrMagnitude<.2f){stains[i]=(p,elapsed+4);return;}
        stains.Add((p,elapsed+4));
    }
    bool IsWet(Vector3 p){
        foreach(var s in stains)if(s.until>elapsed&&(s.p-p).sqrMagnitude<=PoolRadius*PoolRadius)return true;
        return false;
    }
    float Footing(Fighter f)=>IsWet(f.p)?.7f:1;
    void Conduct(Cast a){
        if(stains.Count==0)return;
        flood.Clear();
        for(int i=stains.Count-1;i>=0;i--)if(Crosses(a,stains[i].p,PoolRadius)){
            flood.Add(stains[i].p);stains.RemoveAt(i);
        }
        for(int j=0;j<flood.Count;j++)for(int i=stains.Count-1;i>=0;i--)
            if((flood[j]-stains[i].p).magnitude<=2*PoolRadius){
                flood.Add(stains[i].p);stains.RemoveAt(i);
            }
        foreach(var p in flood){
            detonated++;accents.Add((p,p,elapsed,42));
            Splash(new Cast{id=42,depth=2,d=a.d},p);
        }
        foreach(var e in mob)if(e.hp>0)foreach(var p in flood)if((e.p-p).magnitude<=PoolRadius){
            DirectInk(a,e,42,Shape.Soak,2.8f*bag[42]);break;
        }
    }
    void MasterTick(float dt){
        for(int i=linked.Count-1;i>=0;i--)if(linked[i].end<=elapsed||linked[i].e.hp<=0)linked.RemoveAt(i);
        for(int i=stains.Count-1;i>=0;i--)if(stains[i].until<=elapsed)stains.RemoveAt(i);
        for(int i=accents.Count-1;i>=0;i--)if(elapsed-accents[i].start>.52f)accents.RemoveAt(i);
        if(!funded&&echoCount>0&&borrowUntil<=elapsed)SetEchoes(0);
        for(int j=0;j<echoCount;j++)AnimateShade(j,dt);
    }
}
