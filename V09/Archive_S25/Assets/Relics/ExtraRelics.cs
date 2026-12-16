using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Court {
    int stolen,path,affix,fury,wards,wardHits,revived,swords,streak;
    long lastTarget;
    float furyEnd,bonusCrit,goldTime;
    Vector3 goldPos;
    bool whirl;
    float Wind=>affix==5?1.2f:1;
    float Tempo=>Wind*(1+(elapsed<furyEnd?.12f*fury:0))*(path==1&&move<3&&attack>0?1.25f:1);
    float ChargeSpeed=>(path==2?1.35f:1)*Wind;
    int Capacity=>path==3?3:2;
    float EvadeWindow=>path==3?.18f:.15f;
    readonly List<int> pigments=new();
    void Recount(){
        pigments.Clear();int bits=1;
        for(int i=1;i<RelicCatalog.All.Length;i++)if(bag[i]>0){
            int bit=1<<(int)RelicCatalog.All[i].mineral;
            if((bits&bit)==0){bits|=bit;pigments.Add(i);}
        }
    }
    float Range(int k)=>(path==2&&k>=3?1.25f:1)*(1+.09f*pigments.Count*bag[30]);
    void ResetExtras(){
        stolen=fury=wards=wardHits=revived=swords=streak=0;lastTarget=0;
        furyEnd=bonusCrit=0;goldTime=-5;whirl=false;Recount();ClearRoomArt();
    }
    void Prepare(Cast a,Fighter e){
        a.back=bag[37]>0&&Vector3.Angle(e.dir,a.p-e.p)>100;
        a.rolled=bonusCrit>0&&rolls.NextDouble()<Min(1,bonusCrit*(bag[24]>0?2:1));
    }
    float HitPower(Cast a,Fighter e){
        streak=lastTarget==e.uid?streak+1:0;lastTarget=e.uid;
        float x=a.fixedPower?a.power:Damage(a)*(1+.2f*bag[39]*streak);
        if(bag[36]>0&&e.hp<e.maxLife*Min(.5f,.35f+.05f*(bag[36]-1)))x=Max(x,e.hp);
        return x;
    }
    void ReturnEdge(Cast a,float len){
        if(bag[25]==0||a.shape==Shape.Return)return;
        var b=a.Copy();b.shape=Shape.Return;b.p=a.p+a.d*len;b.d=-a.d;b.range=len;
        b.width=a.shape==Shape.Line?.74f:a.width;b.power*=.7f+.35f*(bag[25]-1);
        Spawn(a,25,null,b,.035f);
    }
    Cast Burst(Vector3 p,float radius,float damage,Shape kind=Shape.Sweep)=>new(){shape=kind,p=p,d=Vector3.forward,width=radius,power=damage};
    Cast Lure(Fighter e){
        if(bag[26]>0)foreach(var a in pending)if(a.shape==Shape.Decoy&&a.age<1.5f&&(a.p-e.p).sqrMagnitude<25)return a;
        return null;
    }
    void Spend(int amount){
        bag.coins-=amount;Emit(Signal.OnSpendCoin,Root(-1,me.p,me.dir),null,amount);
    }
    void Fund(){
        swords=0;
        if(bag[40]==0||bag.coins<10)return;
        int cost=Max(10,FloorToInt(bag.coins*.4f));Spend(cost);
        swords=Clamp(cost/15,1,3);
    }
    void Rebirth(){
        if(revived>=bag[33])return;
        revived++;me.hp=Min(2,bag.maxHp);
        foreach(var e in mob)if(e.hp>0){e.push=Unit(e.p-me.p)*30;e.wind=e.travel=0;e.CancelTell();e.hurt=.5f;}
        int n=Min(2,bag.Total);
        for(int i=0;i<n;i++)bag.Lose(rolls.Next(bag.Total));
        for(int i=0;i<2;i++)Take(DrawItem(true));
        Recount();Accent(33,me.p,me.dir);
    }
    void Extras(Notice n){
        var a=n.a;var e=n.e;
        switch(n.kind){
        case Signal.OnSwing:
            if(a.shape==Shape.Line)ReturnEdge(a,a.width);
            if(swords>0){
                for(int i=0;i<swords;i++){
                    var v=Rot(a.d,12*(i-(swords-1)*.5f));
                    var blade=new Cast{shape=Shape.Blade,d=v,p=Floating(i),width=.51f,power=1.25f*bag[40]};
                    blade.slot=i+1;Spawn(a,40,null,blade);
                }
            }
            if(a.k==2)ColourShot(a);
            break;
        case Signal.OnCast:
            if(a.autoSwing)ColourShot(a);
            if(a.shape==Shape.Blade)a.range=5.5f*Range(-1);
            break;
        case Signal.OnDashThrough:
            if(bag[26]>0)Spawn(a,26,null,Burst(a.p,2+.35f*bag[26],1+bag[26],Shape.Decoy));
            break;
        case Signal.OnDash:
            if(n.value==0&&bag[31]>0){
                int count=Min(48,2+bag[31]);
                for(int i=1;i<=count;i++){
                    var lotus=Burst(Bound(a.p+a.d*(4f*i/count)),1.6f,.8f+.45f*bag[31],Shape.Lotus);
                    lotus.slot=i;Spawn(a,31,null,lotus,.17f*i/count);
                }
            }
            break;
        case Signal.OnPerfectEvade:
            if(bag[32]>0)whirl=true;
            goto case Signal.OnCrit;
        case Signal.OnCrit:
            if(bag[27]>0){
                stolen+=1+bag[27];bag.coins+=1+bag[27];
                if(Near(me.p) is Fighter target)Spawn(a,27,target,new Cast{shape=Shape.Seek,target=target,p=me.p,d=me.dir,power=.65f*bag[27]});
            }
            break;
        case Signal.OnHit:
            if(bag[28]>0&&++wardHits>=10){wardHits=0;wards=Min(1+bag[28],wards+1);}
            if(bag[29]>0&&a.k>=4)Spawn(a,29,e,Burst(e.p,2.2f,3.6f*bag[29],Shape.Thunder));
            if(bag[35]>0&&a.shape is Shape.Sweep or Shape.Slash or Shape.Field or Shape.Butterfly or Shape.Thunder){
                var wave=Burst(e.p,2.2f,n.value*(.45f+.2f*(bag[35]-1)));
                wave.exclude=e.uid;wave.fixedPower=true;Spawn(a,35,e,wave);
            }
            break;
        case Signal.OnKill:
            if(bag[34]>0){
                fury=Min(5+bag[34]-1,elapsed<furyEnd?fury+1:1);
                furyEnd=elapsed+3+.55f*(bag[34]-1);
            }
            break;
        case Signal.OnHurt:
            if(n.value==0&&wards>0){wards--;a.paid=true;Spawn(a,28,null,Burst(me.p,2.8f,1.5f));}
            break;
        }
    }
    void ColourShot(Cast a){
        if(bag[30]==0||pigments.Count==0||Near(a.p) is not Fighter f)return;
        Spawn(a,30,f,new Cast{shape=Shape.Seek,p=a.p,d=a.d,target=f,power=1.1f*bag[30],pigment=pigments[rolls.Next(pigments.Count)]});
    }
    Vector3 Floating(int i)=>me.p-me.dir*.96f+Vector3.right*((i-(swords-1)*.5f)*.79f)+Vector3.forward*.9f;
    void SpinFx(Cast a){var b=a.Copy();b.id=32;b.shape=Shape.Sweep;ArcFx(b,a.width);}
}
