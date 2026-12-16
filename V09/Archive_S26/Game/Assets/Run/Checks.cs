using UnityEngine;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;
public partial class Court {
    void ExtraUnits(){
        var a=Case(25,5);Emit(Signal.OnSwing,a);Test("25",pending.Count==1&&pending[0].shape==Shape.Return&&Approximately(pending[0].power,2.1f));
        a=Case(26);Emit(Signal.OnDashThrough,a,mob[0]);Test("26",Lure(mob[0])!=null);
        a=Case(27);Emit(Signal.OnCrit,a,mob[0]);Test("27",bag.coins==1&&pending[0].shape==Shape.Seek);
        a=Case(28);for(int i=0;i<10;i++)Emit(Signal.OnHit,a,mob[0]);Harm(mob[0]);Test("28",me.hp==5&&wards==0&&pending.Count==1);
        a=Case(29,5);Emit(Signal.OnHit,a,mob[0]);Drain(.01f);Test("29",mob[0].hp<7&&bolts.Count==1);
        a=Case(30,2);Take(2);Emit(Signal.OnSwing,a);Test("30",Approximately(Range(2),1.18f)&&derived==1);
        a=Case(31);Evade(aim);Test("31",pending.Count==3);
        a=Case(32);Emit(Signal.OnPerfectEvade,a,mob[0]);Begin(0);Strike(0,.13f);Test("32",swing.spin&&swing.width>3);
        Case(33);Take(1);Take(2);me.hp=1;Harm(mob[0]);Test("33",revived==1&&me.hp==2&&bag.Total==3);
        a=Case(34,3);Emit(Signal.OnKill,a,mob[0]);RightDown();Simulate(.01f,Vector3.zero,false);
        Test("34",attack>0&&move==5&&eyeUntil==0);
        a=Case(35);Emit(Signal.OnHit,a,mob[0],2);Drain(.01f);Test("35",mob[1].hp<10&&mob[0].hp==10);
        a=Case(36);mob[0].hp=.95f;mob[0].maxLife=3;a.power=.2f;Test("36",HitPower(a,mob[0])>=.95f);
        a=Case(37);mob[0].dir=aim;Prepare(a,mob[0]);Test("37",Damage(a)==2);
        Case(38);bag.coins=5;Refresh();Test("38",bonusCrit==.08f&&bag.coinsSpent==5);
        a=Case(39);var l=mob[0];var r=mob[1];Emit(Signal.OnHit,a,l,1);Emit(Signal.OnHit,a,r,1);
        Emit(Signal.OnHit,a,l,2);Drain(.01f);bool conducted=Approximately(r.hp,9.1f);
        a=Root(2,me.p,aim);a.critical=true;Emit(Signal.OnHit,a,l,2);Drain(.01f);
        Test("39",conducted&&linked.Count==0&&r.hp<7);
        a=Case(40);bag.coins=120;Fund();Emit(Signal.OnSwing,a);Drain(.01f);
        bool delayed=echoSwings==0;elapsed=.051f;Drain(.01f);
        Test("40",delayed&&echoCount==2&&shadows[1].body.root!=me.rig.root&&derived==2&&echoSwings==2&&bag.coinsSpent==42&&pending.Count==0);
        Case(40);Fund();Emit(Signal.OnPerfectEvade,Root(-1,me.p,aim),mob[0]);bool borrow=echoCount==1;
        elapsed=4.01f;MasterTick(.01f);Test("temporary shade",borrow&&echoCount==0);
        a=Case(41,2);mob[0].hp=30;
        for(int j=0;j<7;j++)Emit(Signal.OnHit,a,mob[0],1);
        Emit(Signal.OnDashThrough,a,mob[1]);Emit(Signal.OnSheathe,a);Drain(.01f);
        Test("41",marksBurst==2&&mob[0].cuts==0&&Approximately(mob[0].hp,15.5f)&&mob[1].hp==8.5f);
        a=Case(42,3);Deposit(P(1,0));Deposit(P(4,0));Deposit(P(6,0));
        bool soaked=Footing(mob[5])==.7f&&HitPower(a,mob[0])==2.5f;
        Emit(Signal.OnSwing,a);Drain(.01f);
        Test("42",soaked&&detonated==3&&mob[5].hp<8&&Footing(mob[5])==1);
    }
    IEnumerator Shot(string name){
        pageTime=Time.unscaledTime-1;
        yield return null;yield return new WaitForEndOfFrame();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Out("s26_"+name+".png"),shot.EncodeToPNG());Destroy(shot);
    }
    void Setup(int effect=0){
        NewGame(27);StartPath(0);bag.Clear();ResetExtras();room=2;Enter(effect);
        aim=Vector3.right;inv=0;notice=-10;
    }
    IEnumerator Panels(){
        var seals=new System.Collections.Generic.HashSet<string>();
        for(int i=1;i<=42;i++){seals.Add(motto[i]);Stamp(i);}
        Test("42 seals",seals.Count==42&&missingLetters==0);
        NewGame(27);yield return Shot("invite");StartPath(2);Take(2);Take(2);
        Simulate(.03f,aim,false);notice=Time.unscaledTime-.45f;yield return Shot("hud");
        lootLeft=1;Reward();cards[0]=2;yield return Shot("loot");Pick(0);yield return Shot("route");
        bag.coins=33;Deal();cards[0]=40;cards[1]=35;cards[2]=1;Show(Page.Market);yield return Shot("market");
        fortune=0;cards[0]=31;Show(Page.Lot);yield return Shot("lot");
        for(int i=1;i<17;i++)Take(i);Show(Page.Book);yield return Shot("book");
        for(int i=17;i<=42;i++)Take(i);
        for(int i=0;i<4;i++){bookPage=i;yield return Shot("seals"+i);}
        Setup();
        Take(24);me.hp=1;Take(18);bag.coins=60;Show(Page.Fight);inv=0;Harm(mob[0]);notice=-10;
        Simulate(.09f,Vector3.zero,false);yield return Shot("gold");
        inv=0;bag.coins=0;Harm(mob[0]);Progress(.02f);yield return Shot("death");
        for(int i=1;i<=3;i++){
            Setup();foreach(var e in mob){e.type=0;e.p*=1.34f;}
            Variant(mob[0],i);mob[0].p=P(2.5f,0);mob[0].wait=3;
            if(i==1){Variant(mob[1],1);mob[1].p=P(-2,1);mob[1].hp=0;Award(mob[1]);}
            Simulate(.05f,Vector3.zero,false);yield return Shot("kind"+i);
        }
        for(int i=1;i<=5;i++){
            Setup(i);elapsed=i==2?3.7f:i==3?4.5f:1;
            if(i==3)sweepZ=0;
            for(int j=0;j<10;j++)Simulate(.016f,Vector3.zero,i==5);
            yield return Shot("affix"+i);
            if(i==1){aim=Unit(pools[0]-me.p);Begin(5);yield return Frames(16);yield return Shot("poolburst");}
            if(i==3){elapsed=5.78f;Simulate(.01f,Vector3.zero,false);yield return Shot("sweep");}
        }
        foreach(int id in new[]{25,29,31,40}){
            Setup();Take(id);notice=-10;bag.coins=125;Fund();me.p=P(-2,0);aim=Vector3.right;
            mob[0].p=P(2,0);mob[0].hp=6;
            if(id==31)Evade(aim);else Begin(id==40?0:5);
            for(int j=0;j<(id==31?17:id==40?12:21);j++){Simulate(1/60f,Vector3.zero,false);yield return null;}
            yield return Shot("item"+id);
        }
    }
    void Boundaries(){
        NewGame(11);StartPath(0);Begin(0);Test("swift",Speed>=1.25f);
        NewGame(11);StartPath(1);Test("mountain",ChargeSpeed==1.35f&&Range(5)>=1.25f&&Recharge>1.5f);
        NewGame(11);StartPath(2);Test("dragon",charges==3&&bag.maxHp==4&&EvadeWindow==.18f);
        Setup();Take(38);bag.coins=20;cards[0]=1;Show(Page.Market);
        Test("market",Buy(0)&&!Buy(0)&&Refresh()&&!Refresh()&&bag.coinsSpent==20&&bonusCrit==.08f);
        Enter(1);Test("leave empty",page==Page.Fight&&bag.coins==0);
        for(int i=0;i<4;i++){
            Setup();fortune=i;me.hp=3;bag.coins=30;cards[0]=31;
            Lot(false);bool ok=bag.Total==0&&bag.coins==30&&page==Page.Fight;
            me.hp=3;Lot(true);
            Test("lot "+i,ok&&(i==0?bag.maxHp==1&&bag.coins==60:i==1?bag[31]==1:i==2?bag.coins==18:bag.coins==12));
            if(i<2){me.hp=1;Show(Page.Lot);Lot(true);Test("one hp "+i,page==Page.Lot);}
        }
        Setup();bag.coins=100;OpenMarket();bool fees=true;
        foreach(int expected in new[]{5,8,12,16,16})fees&=Fee==expected&&Refresh();
        OpenMarket();Test("fees",fees&&Fee==5&&bag.coins==43);
        Setup(1);var a=Root(2,pools[0],aim);
        mob[0].p=pools[0]+aim*.5f;mob[0].hp=8;
        CutPools(a);Drain(.011f);Test("pool",explosions>0&&pools.Count<3&&mob[0].hp<8&&mob[0].push.magnitude>10);
        Setup(2);elapsed=3.6f;Test("mist",Veiled(mob[0]));
        Setup(3);elapsed=4.5f;Hazards(.01f);bool safe=me.hp==5;
        elapsed=5.785f;sweepZ=0;mob[0].p=me.p;Hazards(.01f);Test("sweep",safe&&me.hp==4&&mob[0].push.magnitude>=34);
        Setup(4);var f=mob[0];bool fire=f.type==1;f.hp=0;f.p=me.p;Award(f);elapsed=.46f;Hazards(.01f);
        Test("fire",fire&&explosions>0&&me.hp==4);
        Setup(5);Test("wind",Wind==1.2f);wave=waves;quiet=.5f;Progress(.01f);Test("double",lootLeft==2&&bag.coins==18);
        Setup();f=mob[0];Variant(f,2);bool faded=Veiled(f);f.wind=.3f;Test("shade",faded&&!Veiled(f));
        Variant(f,3);Begin(0);ResolveContact(f,f.p-me.p,pattern);Test("armour",f.wind>0&&f.hp>0);
        me.hp=0;Progress(.01f);bool dead=page==Page.End;NewGame(5);
        Test("restart",dead&&room==0&&slain==0&&bag.Total==0&&bag.coins==0&&pending.Count==0&&page==Page.Invite);
    }
    int Preferred(){
        int best=0,score=-1;
        for(int i=0;i<3;i++){int s=cards[i]==24?0:cards[i]==28||cards[i]==18?90:Price(cards[i]);if(s>score){score=s;best=i;}}
        return best;
    }
    void Pilot(int step){
        var target=Near(me.p);
        if(target!=null)aim=Unit(target.p-me.p);
        float range=target==null?99:(target.p-me.p).magnitude;
        bool danger=false;
        foreach(var e in mob)if(e.wind>0&&e.wind<=EvadeWindow&&Threatens(e))danger=true;
        foreach(var f in fires)if(f.due-elapsed<.17f&&(me.p-f.p).magnitude<2.6f)danger=true;
        if(affix==3&&Abs(me.p.z-sweepZ)<1&&Abs(((elapsed-sweepStart-.9f)*26-10)*SweepDir-me.p.x)<2.2f)danger=true;
        if(danger&&inv<=0&&charges>0){
            float best=-1;Vector3 dir=aim;
            for(int j=0;j<8;j++){
                var v=Rot(aim,j*45);var p=Bound(me.p+v*4);
                float safety=(p-me.p).magnitude;
                foreach(var e in mob)if(e.hp>0)safety=Min(safety,(p-e.p).magnitude);
                if(affix==3&&Abs(p.z-sweepZ)<1.2f)safety=0;
                if(safety>best){dir=v;best=safety;}
            }
            Evade(dir);
        }
        bool draw=path==2&&range>2.25f;
        if(range<6&&attack<=0&&dash<=0&&!charging&&freeze<=0&&draw)RightDown();
        if(charging&&hold>=.95f)ReleaseCharge();
        Simulate(1/30f,range>2.35f&&target!=null?aim:Vector3.zero,range<=2.35f&&!draw);
        Progress(1/30f);
    }
    IEnumerator RunTests(){
        Directory.CreateDirectory(Out(""));source.mute=true;
        yield return null;Boundaries();yield return null;comparisonLayout=true;yield return Panels();yield return MasteryShots();comparisonLayout=false;
        using var log=new StreamWriter(Out("s26-runs.csv")){AutoFlush=true};
        log.WriteLine("seed,path,room,win,items,kills,seconds,depth,burst,coins,spent,inventory");
        using var rooms=new StreamWriter(Out("s26-rooms.csv")){AutoFlush=true};
        rooms.WriteLine("seed,room,waves,enemies,affix,seconds,kills,coins");
        var balances=new int[10];
        bool captured=false,melee=false,finale=false;
        for(int j=0;j<10;j++){
            NewGame(27+j);StartPath(j%3);int steps=0,actions=0,start=0;
            while(page!=Page.End&&steps<30000&&actions++<32000){
                switch(page){
                    case Page.Fight:
                        Pilot(steps++);
                        if(!melee&&room==5&&mob.Exists(f=>f.wind>.04f)&&attack>0){
                            melee=true;yield return Shot("melee");
                        }
                        if(!finale&&room==8&&kills>=1&&pending.Count>0&&kills<5){
                            finale=true;yield return Shot("finale");
                        }
                        if(page!=Page.Fight){
                            rooms.WriteLine($"{seed},{room},{waves},{mob.Count},{weather[affix]},{(steps-start)/30f:F2},{roomKills},{bag.coins}");
                            start=steps;
                        }
                        if(steps%72==0)yield return null;break;
                    case Page.Loot:Pick(Preferred());break;
                    case Page.Route:Route(room==1?j%2==0?2:0:0);break;
                    case Page.Market:
                        // Shop for two upgrades, favouring rare pieces. Leave when no affordable stock remains.
                        for(int bought=0;bought<2;){
                            int pick=-1;
                            for(int i=0;i<3;i++)if(cards[i]!=24&&cards[i]>0&&Price(cards[i])<=bag.coins&&
                                (pick<0||Price(cards[i])>Price(cards[pick])))pick=i;
                            if(refreshes<4&&bag.coins>=Fee+36&&(pick<0||Price(cards[pick])<36)){Refresh();continue;}
                            if(pick>=0){Buy(pick);bought++;continue;}
                            if(bag.coins<Fee+15||!Refresh())break;
                        }
                        Enter(nextEffect);break;
                }
            }
            balances[j]=bag.coins;
            bool won=page==Page.End&&room==8&&me.hp>0;
            string items="";for(int i=1;i<=42;i++)if(bag[i]>0)items+=$"{i}x{bag[i]} ";
            log.WriteLine($"{seed},{path},{room},{won},{bag.Total},{slain},{steps/30f:F2},{bag.maxChainDepth},{bag.maxSingleBurstDamage:F2},{bag.coins},{bag.coinsSpent},{items}");
            Test("run "+seed,won&&bag.Total>=12&&bag.Total<=16&&slain>=100&&slain<=140&&steps>=3000&&steps<=6300);
            if(won&&!captured){yield return Shot("win");captured=true;}
            yield return null;
        }
        System.Array.Sort(balances);float median=(balances[4]+balances[5])*.5f;
        Test("balance "+median,median>=15&&median<=110);
        Debug.Log("RUN COMPLETE errors="+errors);Application.Quit(errors==0?0:2);
    }
}
