using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Court {
    readonly List<Fighter> ordered=new();
    readonly HashSet<long> paidKills=new();
    System.Random rolls=new(27);
    float walked,lastAccent;
    bool stored;
    int refunds,spends,clears,duplicates;
    float Speed=>Tempo*(move>=3?1:(bag[3]>0?1.35f+.15f*(bag[3]-1):1));
    float Recharge=>Max(.45f,1.5f+(path==2?.4f:0)-.2f*Max(0,bag[14]-1));
    float Chance=>Min(1,(1-Pow(.8f,bag[11]))*(bag[24]>0?2:1));
    Fighter Near(Vector3 p,Fighter except=null){
        Fighter best=null;float dist=float.PositiveInfinity;
        foreach(var e in mob)if(e!=except&&e.hp>0){
            float sq=(e.p-p).sqrMagnitude;
            if(sq<dist){dist=sq;best=e;}
        }
        return best;
    }
    Cast Root(int k,Vector3 p,Vector3 d)=>new(){
        chain=new(),p=p,d=d,k=k,shape=k>=5?Shape.Line:Shape.Slash,
        power=k<2?1:k<4?2:3,width=k<0?0:Cut.All[k].reach,critical=k==6
    };
    bool IsCrit(Cast a)=>a.back||a.rolled||a.critical||a.k==2&&bag[2]>0;
    float Damage(Cast a){
        float x=a.power;
        if(path==1&&a.k>=0&&a.k<3)x*=.85f;
        if(a.k==0)x*=1+.5f*bag[1];
        x*=1+.4f*lostInk*bag[17];
        if(a.k>=5)x*=1+.4f*bag[6]*a.hits.Count;
        if(IsCrit(a)&&a.shape!=Shape.Parry)x*=2+(a.back?.35f*(bag[37]-1):0)+(a.k==2?.4f*Max(0,bag[2]-1):0);

        return x*(1+.05f*(bag.coinsSpent/20)*bag[19]);
    }
    void Award(Fighter e){
        if(!paidKills.Add(e.uid)){duplicates++;return;}
        kills++;
        if(campaign){RoomKill(e);return;}
        bag.coins+=e.type==0?1:2;
        if(kills==mob.Count){bag.coins+=10;clears++;}
    }
    void DamageEvent(Cast a,Fighter e,float x){
        e.reveal=elapsed+1.2f;
        if(e.master!=null)CheckArmour(e);
        if(Enhanced)ContactFX(a,e);
        if(plum&&e.hp<=0)flowers.Add((e.p,IsCrit(a)));
        a.hits.Add(e.uid);a.burst+=x;
        bag.maxSingleBurstDamage=Max(bag.maxSingleBurstDamage,a.burst);
        trace.Log(a,e,x,"hit");
        Emit(Signal.OnHit,a,e,x);
        if(IsCrit(a))Emit(Signal.OnCrit,a,e,x);
        if(e.hp<=0){trace.Log(a,e,0,"kill");Emit(Signal.OnKill,a,e);}
    }
    void Dispatch(Notice n){
        var a=n.a;var e=n.e;
        Mastery(n);
        Extras(n);
        switch(n.kind){
        case Signal.OnSwing:
            if(bag[21]>0&&a.k<3){
                var b=a.Copy();b.shape=Shape.Blade;b.width=.38f*(1+.35f*(bag[21]-1));b.power*=1+.35f*(bag[21]-1);
                Spawn(a,21,null,b);
            }
            if(bag[22]>0&&a.k>=3)
                Spawn(a,22,null,new Cast{shape=Shape.Field,p=a.p+a.d*1.45f,d=a.d,width=2.35f+.3f*(bag[22]-1),power=.72f+.32f*(bag[22]-1),next=.35f});
            if(bag[15]>0){
                var weak=a.Copy();weak.power*=.45f;
                Spawn(a,15,null,weak,.05f,bag[15]);
            }
            break;
        case Signal.OnCast:
            if(a.autoSwing&&bag[21]>0){
                var blade=a.Copy();blade.autoSwing=false;blade.shape=Shape.Blade;blade.width=.38f*(1+.35f*(bag[21]-1));
                blade.power*=1+.35f*(bag[21]-1);
                Spawn(a,21,e,blade);
            }
            if(a.id!=11&&bag[11]>0&&rolls.NextDouble()<Chance){
                var clone=a.Copy();clone.autoSwing=false;clone.next=a.next;
                Spawn(a,11,e,clone,Max(0,a.due-elapsed)+.06f);
            }
            break;
        case Signal.OnHit:
            if(a.hits.Count==2&&bag[10]>0)
                Spawn(a,10,e,new Cast{shape=Shape.Blade,p=a.p,d=Unit(e.p-a.p),width=.46f,power=1.25f*bag[10]});
            if(a.k>=5&&bag[16]>0){
                Spawn(a,16,e,new Cast{shape=Shape.Sweep,p=e.p,d=a.d,width=2.4f,power=2*bag[16]},.28f);
            }
            break;
        case Signal.OnCrit:
            if(bag[12]>0&&Near(e.p,e) is Fighter other)
                Spawn(a,12,other,new Cast{shape=Shape.Seek,p=e.p,d=Unit(other.p-e.p),target=other,power=.6f*(1+bag[12])});
            break;
        case Signal.OnKill:
            if(bag[14]>0){charges=Min(Capacity,charges+1);refunds++;}
            if(bag[23]>0)
                Spawn(a,23,e,new Cast{shape=Shape.Butterfly,p=e.p,d=a.d,width=1.4f,power=1.65f},0,1+bag[23]);
            if(bag[13]>0){
                var echo=a.Copy();echo.echo=false;echo.autoSwing=false;echo.p=e.p;echo.power*=.75f+.35f*(bag[13]-1);
                if(echo.shape==Shape.Phoenix||echo.shape==Shape.Field||echo.shape==Shape.Butterfly)echo.shape=Shape.Sweep;
                if(echo.shape==Shape.Seek){echo.shape=Shape.Blade;echo.width=.42f;}
                if(echo.shape is Shape.Relay or Shape.Rend or Shape.Collision or Shape.Soak){echo.shape=Shape.Sweep;echo.width=1.6f;}
                if(echo.shape==Shape.Contact||echo.shape==Shape.Parry){echo.shape=Shape.Slash;echo.width=2.2f;echo.target=null;echo.critical=false;}
                Spawn(a,13,e,echo,.08f);
            }
            break;
        case Signal.OnDashThrough:
            if(bag[7]>0)Spawn(a,7,e,new Cast{shape=Shape.Contact,p=e.p,d=a.d,power=bag[7],target=e});
            break;
        case Signal.OnDash:
            if(n.value>0&&bag[8]>0){
                var landing=Root(2,me.p,a.d);landing.autoSwing=true;landing.power*=1+.5f*(bag[8]-1);
                Spawn(a,8,null,landing);
            }
            break;
        case Signal.OnMoveStep:
            if(bag[4]>0&&!stored&&(walked+=n.value)>=4.5f/(1+.35f*(bag[4]-1))){
                stored=true;walked=0;Play(3,0);
            }
            break;
        case Signal.OnHurt:
            int cost=Max(5,20-5*(bag[18]-1));
            if(n.value==0&&bag[18]>0&&!a.paid&&bag.coins>=cost){
                bag.coins-=cost;a.paid=true;Emit(Signal.OnSpendCoin,a,e,cost);
                goldTime=elapsed;goldPos=me.p;Accent(18,me.p,e.dir);
                if(Enhanced){Aftermath.SpawnGoldWard(me.p,elapsed);PlayCoinChime();}
            }
            break;
        case Signal.OnSpendCoin: bag.coinsSpent+=(int)n.value;spends++;trace.Log(a,e,0,"spend");break;
        case Signal.OnPerfectEvade:trace.Log(a,e,0,"perfect");break;
        }
    }
    bool Counter(bool down){
        if(!down||bag[9]==0||dash>0)return false;
        foreach(var e in mob)if(e.hp>0&&e.wind>0&&e.wind<=.16f&&Threatens(e)){
            var d=Unit(e.p-me.p);
            if(bag[32]>0)whirl=true;
            e.wind=0;e.CancelTell();e.hurt=.24f;buffer=0;
            if(Enhanced)PlaySwordRing(.78f);
            Spawn(Root(-1,me.p,d),9,e,new Cast{shape=Shape.Parry,p=me.p,d=d,target=e,critical=true,power=1f+bag[9]});
            return true;
        }
        return false;
    }
    void DashSegment(Vector3 from){
        var v=me.p-from;
        foreach(var e in mob)if(e.hp>0){
            float u=Clamp01(Vector3.Dot(e.p-from,v)/Max(.000001f,v.sqrMagnitude));
            if((from+v*u-e.p).sqrMagnitude<.48f&&evade.hits.Add(e.uid))Emit(Signal.OnDashThrough,evade,e);
        }
        if(dash<=0)Emit(Signal.OnDash,evade,null,1);
    }
    IEnumerable<Fighter> Targets(Vector3 p,Vector3 d,bool sort){
        if(!sort)return mob;
        ordered.Clear();ordered.AddRange(mob);
        ordered.Sort((a,b)=>Vector3.Dot(a.p-p,d).CompareTo(Vector3.Dot(b.p-p,d)));
        return ordered;
    }
    void Touch(Cast a,Fighter e){
        if(e==null||a.exclude==e.uid||e.hp<=0||a.hits.Contains(e.uid))return;
        Prepare(a,e);float x=HitPower(a,e);e.hp-=x;
        if(e.hp<=0)Award(e);
        if(e.master==null||e.hp<=0){e.wind=e.travel=e.swipe=0;e.CancelTell();
        e.hurt=Max(e.hurt,.16f);e.wait=Max(e.wait,.27f);}
        e.hitDir=a.d;
        if(e.hp<=0){
            if(IsCrit(a)||a.k>=2||a.shape==Shape.Rend)e.heavyKill=true;
            e.push=a.d*(Enhanced&&e.heavyKill?12.5f:4f);
        }
        Splash(a,e.p);
        if(!a.chain.accent){
            a.chain.accent=true;freeze=Max(freeze,.012f);shake=Max(shake,.024f);Play(e.hp<=0?2:1,1);
        }
        DamageEvent(a,e,x);
    }
    bool Advance(Cast a,float dt){
        float prev=a.age;a.age+=dt;
        if(a.shape==Shape.Vortex)return DrawIn(a,dt);
        if(a.shape is Shape.Relay or Shape.Collision or Shape.Rend or Shape.Soak){
            Touch(a,a.target);if(a.shape==Shape.Collision)Touch(a,a.other);return false;
        }
        if(a.echo&&prev==0)Mimic(a);
        if(a.shape==Shape.Decoy||a.shape==Shape.Lotus){
            bool lotus=a.shape==Shape.Lotus;
            if(lotus&&a.age>3.5f)return false;
            if(lotus?Near(a.p)==null||(Near(a.p).p-a.p).magnitude>.9f:a.age<1.5f)return true;
            a.shape=Shape.Sweep;
        }
        if(a.shape==Shape.Phoenix){
            Peak(true);phoenixHits.Add((a.p,elapsed));Conduct(a);Splash(a,a.p);
            if(Enhanced&&Aftermath.SpawnPhoenix(a.p,a.d,feedbackTime))PlayPhoenix();
            for(int i=0;i<pending.Count;i++){
                var f=pending[i];
                if(f.shape==Shape.Field&&(f.p-a.p).magnitude<=2.2f)f.next=Min(f.next,f.age);
            }
        }
        if(a.shape==Shape.Seek||a.shape==Shape.Butterfly){
            bool wing=a.shape==Shape.Butterfly;
            var target=wing?Near(a.p):a.target;
            if(target==null||target.hp<=0||a.age>1.8f){if(wing)Shards(a);return false;}
            a.d=Unit(target.p-a.p);
            float step=dt*(wing?8.5f:22);
            if((target.p-a.p).magnitude>step+.12f){
                a.p+=a.d*step;
                
                if(!wing)Flight(a,a.p,Min(1.65f,a.age*22));
                return true;
            }
            a.p=target.p;
            if(!wing){Touch(a,target);return false;}
            Flock(a.p);Shards(a);
        }
        if(a.shape==Shape.Contact||a.shape==Shape.Parry){
            ArcFx(a,1.24f);Touch(a,a.target);return false;
        }
        bool field=a.shape==Shape.Field,blade=a.shape==Shape.Blade||a.shape==Shape.Return,line=a.shape==Shape.Line;
        if(field){
            if(kills==mob.Count||a.age>2.5f)return false;
            if(a.age<a.next)return true;
            a.next+=.35f;a.Pulse();
        }
        
        float front=Min(a.range,a.age*24);
        if(blade)Flight(a,a.p+a.d*front,Min(front,2.8f));
        else if(line)Flight(a,a.p+a.d*a.width,a.width);
        else if(a.shape!=Shape.Phoenix)ArcFx(a,a.width);
        foreach(var e in Targets(a.p,a.d,line||blade)){
            if(e.hp<=0)continue;
            var delta=e.p-a.p;float along=Vector3.Dot(delta,a.d);
            if(blade||line){
                if(along<(blade?prev*24-.15f:-.15f)||along>(blade?front:a.width)||(delta-a.d*along).magnitude>(blade?a.width:.74f))continue;
            }else{
                if(delta.magnitude>a.width+(a.shape==Shape.Slash?.24f:0))continue;
                if(a.shape==Shape.Slash&&a.k>=0&&a.k!=2){
                    var c=Cut.All[a.k];float angle=Vector3.SignedAngle(a.d,delta,Vector3.up)*Sign(c.start);
                    if(angle>Abs(c.start)+10||angle< -Abs(c.end)-3)continue;
                }
            }
            if(a.id==31)e.chill=elapsed+1.45f;
            Touch(a,e);
        }
        if(a.shape==Shape.Blade&&front>=a.range)ReturnEdge(a,a.range);
        return field||blade&&front<a.range;
    }
}
