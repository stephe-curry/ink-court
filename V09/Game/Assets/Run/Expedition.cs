using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Court {
    enum Page { Invite,Fight,Loot,Route,Market,Lot,Book,End,Travel }
    Page page;
    bool campaign,runVerify,plum;
    bool Auto=>review||stress||runVerify||plum;
    static bool Flag(string name)=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),name)>=0;
    int room,wave,waves,slain,roomKills,lootLeft,fortune,bookPage,duel,seed;
    int[] cards=new int[3],roads=new int[3],forecast=new int[3];
    float pageTime,quiet;
    static readonly string[] weather={"素墨初庭","狂草破卷","残墨疾风"};
    static readonly string[] styles={"","疾风快剑","重山蓄刃","游龙踏影"};
    static readonly string[] roadNames={"宝物","签筒","死斗"};
    static readonly string[] lots={"画皮易骨","以血换宝","买命添墨","散财求珍"};
    static readonly int[] prices={15,24,36,52};
    static readonly string[] tiers={"凡品","珍品","奇物","绝世"};
    int Price(int id)=>prices[System.Array.IndexOf(tiers,RelicCatalog.All[id].rarity)];
    void Show(Page p){page=p;pageTime=Time.unscaledTime;bookPage=0;}
    int loop;
    bool healed,retired;
    float LifeFactor=>1+.55f*loop;
    float Aggression=>campaign?Clamp01((room-1)/6f+.27f*loop):0;
    bool Capped(int id)=>id==33&&(bag[33]>0||revived>0)||id==28&&bag[28]>=2;
    int DrawItem(bool rare=false,bool market=false){
        bool late=room>=5||duel>0||market||loop>0;
        int r=rare?80:rolls.Next(100);
        string tier=r<(late?34:44)?"凡品":r<(late?67:77)?"珍品":r<(late?95:96)?"奇物":"绝世";
        int id;
        do{id=rolls.Next(1,RelicCatalog.All.Length);}while(Capped(id)||RelicCatalog.All[id].rarity!=tier);
        return id;
    }
    void Deal(bool market=false){
        for(int i=0;i<3;i++){
            int id;do{id=DrawItem(false,market);}while(System.Array.IndexOf(cards,id,0,i)>=0);
            cards[i]=id;
        }
    }
    void NewGame(int n){
        scrollPx=veil=chargeZoom=0;campaign=true;loop=0;retired=false;refreshes=0;bonusPick=false;seed=n;rolls=new(n);
        seedCoins=room=path=affix=wave=slain=roomKills=duel=lootLeft=0;
        bag.Clear();ResetRoom();hidden=pure=false;CameraPose(.02f);Show(Page.Invite);
    }
    void StartPath(int choice){
        path=choice+1;bag.maxHp=path==3?4:5;me.hp=bag.maxHp;charges=Capacity;
        Take(DrawItem(true));Enter(0);
    }
    void Enter(int effect){
        room++;affix=effect;roomKills=wave=0;
        waves=room%8==0?1:(room<=6?2:3)+duel;
        if(room%8==0)affix=0;
        me.p=Vector3.zero;charges=Capacity;regen=0;
        elapsed=0;ClearVolume();goldTime=-5;whirl=false;walked=0;stored=false;
        ClearRoomArt();BeginTravel();
    }
    void StartBattle(){
        Fund();NextWave();Show(Page.Fight);
        if(title!=null&&notice>0&&Time.unscaledTime-notice<8)notice=Time.unscaledTime;
    }
    bool comparisonLayout;
    void NextWave(){
        wave++;quiet=-1;
        if(room%8==0){SpawnMaster();return;}
        Wave(comparisonLayout?4:new[]{0,5,6,7,7,8,9,10,8}[room]);
        float angle=rolls.Next(360);
        for(int i=0;i<mob.Count;i++){
            var e=mob[i];e.p=comparisonLayout?Rot(e.p,angle):Bound(Rot(e.p,angle)*(i%2==0?1.16f:1.56f));
            if((e.p-me.p).sqrMagnitude<5)e.p=Bound(e.p*1.55f);
            int elites=1+room/4+(comparisonLayout||room<3?0:room<5?1:3);
            if(room>=2)Variant(e,i<elites?1+(i+wave+room)%3:0);
            if(!comparisonLayout)e.hp=e.maxLife=((e.type==3?11:e.fast?7:8)+room/3+Max(0,room-3))*LifeFactor;
            e.dir=Unit(me.p-e.p);
        }
        inv=.45f;
    }
    void Variant(Fighter e,int kind){
        e.type=kind;e.rig.Variant(kind);
        if(kind==3){e.hp=e.maxLife=6;e.fast=false;e.rig.root.localScale=e.normalSize=Vector3.one*1.22f;}
    }
    void RoomKill(Fighter e){
        slain++;roomKills++;
        bag.coins+=e.type==0?1:2;
        if(e.type==1)fires.Add((e,e.p,elapsed+.45f));
        if(kills==mob.Count)quiet=0;
    }
    void Progress(float dt){
        if(me.hp<=0){Show(Page.End);return;}
        if(quiet<0)return;
        quiet+=dt;
        if(quiet<(wave==waves?.88f:.45f)||fires.Count>0)return;
        if(wave<waves){NextWave();return;}
        bag.coins+=RoundToInt((10+room/2)*(affix==2?1.6f:1));clears++;
        if(room==8){Show(Page.End);return;}
        lootLeft=1+duel+(affix==2?1:0);duel=0;Reward();
    }
    void Reward(){Deal();Show(Page.Loot);}
    void ChooseLoot(int i){
        if(i<0){bag.coins+=8;bonusCrit+=.08f*bag[38];}
        else Take(cards[i]);
        if(--lootLeft>0){Reward();return;}
        if(room==4||room==7){nextEffect=rolls.Next(2);OpenMarket();return;}
        if(room==1||room==3||room==5){
            roads=new[]{0,1,2};
            int s=rolls.Next(2);
            // Guarantee three distinct realms across the three route cards (zero visual duplication).
            if(room==1){forecast[0]=s;forecast[1]=2;forecast[2]=1-s;}
            else if(room==3){forecast[0]=s;forecast[1]=1-s;forecast[2]=2;}
            else{forecast[0]=2;forecast[1]=s;forecast[2]=1-s;}
            Show(Page.Route);
        }else Enter(rolls.Next(2));
    }
    int nextEffect;
    void Route(int i){
        nextEffect=forecast[i];
        switch(roads[i]){
            case 0: Deal();lootLeft=1;bonusPick=true;Show(Page.Loot);break;
            case 1: fortune=rolls.Next(4);Deal();cards[0]=DrawItem(true);Show(Page.Lot);break;
            case 2: duel=1;Enter(nextEffect);break;

        }
    }
    bool bonusPick;
    void Pick(int i){
        if(!bonusPick){ChooseLoot(i);return;}
        bonusPick=false;
        if(i<0){bag.coins+=8;bonusCrit+=.08f*bag[38];}else Take(cards[i]);
        Enter(nextEffect);
    }
    bool Buy(int i){
        int id=cards[i];if(id==0||bag.coins<Price(id))return false;
        Spend(Price(id));Take(id);cards[i]=0;return true;
    }
    int refreshes;
    int Fee=>refreshes switch{0=>5,1=>8,2=>12,_=>16};
    bool CanHeal=>page==Page.Market&&!healed&&me.hp<bag.maxHp&&bag.coins>=14;
    bool BuyInk(){
        if(!CanHeal)return false;
        Spend(14);me.hp++;healed=true;return true;
    }
    void ContinueScroll(){
        if(page!=Page.End||retired||room!=8||me.hp<=0)return;
        loop++;room=duel=0;me.hp=Min(bag.maxHp,me.hp+2);Enter(0);
    }
    void OpenMarket(){refreshes=0;healed=false;Deal(true);Show(Page.Market);}
    bool Refresh(){
        if(bag.coins<Fee)return false;
        Spend(Fee);refreshes++;bonusCrit+=.08f*bag[38];Deal(true);return true;
    }
    string Block=>fortune<=1&&me.hp<=1?"仅余一滴墨":fortune==2?(bag.coins<12?"缺 "+(12-bag.coins)+" 铜":me.hp>=bag.maxHp?"墨已满":""):fortune==3&&bag.coins<18?"缺 "+(18-bag.coins)+" 铜":"";
    string ForecastLot(){
        string item=RelicCatalog.All[cards[0]].name;
        return fortune switch{
            0=>$"墨 {me.hp} → 1 · 上限永锁 1   得 {item} 与 30 铜",
            1=>$"墨 {me.hp} → {me.hp-1}   得 {item}",
            2=>$"铜 {bag.coins} → {bag.coins-12}   墨 {me.hp} → {Min(bag.maxHp,me.hp+2)}",
            _=>$"铜 {bag.coins} → {bag.coins-18}   得 {item}"};
    }
    void Lot(bool accept){
        if(accept){
            if(Block!="")return;
            switch(fortune){
                case 0:LoseInk((int)me.hp-1);bag.maxHp=1;bag.coins+=30;Take(cards[0]);break;
                case 1:LoseInk(1);Take(cards[0]);break;
                case 2:Spend(12);me.hp=Min(bag.maxHp,me.hp+2);break;
                case 3:Spend(18);Take(cards[0]);break;
            }
        }
        Enter(nextEffect);
    }
    void Select(int i){
        switch(page){
            case Page.Invite:StartPath(i);break;
            case Page.Loot:Pick(i);break;
            case Page.Route:Route(i);break;
            case Page.Market:Buy(i);break;
        }
    }
    bool RunInput(){
        if(Input.GetKeyDown(KeyCode.R)){NewGame(System.Environment.TickCount);return true;}
        if(page==Page.Travel){
            AdvanceTravel(Time.unscaledDeltaTime,Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Escape)||Input.GetMouseButtonDown(0));
            return true;
        }
        if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.Escape)){
            if(page==Page.Book)Show(Page.Fight);else if(page==Page.Fight)Show(Page.Book);
            else if(page==Page.Market||page==Page.Lot)Enter(nextEffect);
            return true;
        }
        if(page==Page.Fight){Progress(Time.unscaledDeltaTime);return page!=Page.Fight;}
        for(int i=0;i<3;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i)){Select(i);return true;}
        return true;
    }
}
