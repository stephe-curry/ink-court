using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    static readonly int[][] sets={new int[0],new[]{5,20,42,35},new[]{34,41,4,37,14},new[]{40,39,12,2},new[]{17,24,18,19},new[]{11,13,15,23}};
    static readonly string[] titles={"素墨残庭","万叶保龄球泼墨流","维吉尔无限一闪流","四方水墨一纸分身流","残血醉草入魔流","十二敌蝶爆核弹流"};
    static readonly string[] hints={"","右键聚敌，撞壁爆墨","拔刀斩杀后右键瞬发","六十铜起手，墨影牵丝","仅余一墨，挥剑成巨弧","按 Y 召敌，连斩起蝶"};
    int seedCoins,training;
    bool hidden,list,stress,pure;
    float notice;
    string title,detail,seal;
    void ResetRun(){
        pending.Clear();events.Clear();paidKills.Clear();ordered.Clear();evade=swing=null;
        derived=peak=capped=reentries=refunds=spends=clears=duplicates=0;
        peakAt=zoomAt=-10;stored=list=false;walked=0;lastAccent=-1;
        bag.coins=seedCoins;bag.coinsSpent=bag.maxChainDepth=0;bag.maxSingleBurstDamage=0;
        ResetExtras();notice=-10;ClearPaint();
    }
    void Take(int id){
        if(campaign&&Capped(id))return;
        pure=false;int oldLife=(int)me.hp;bag.Take(id);Recount();me.hp=Min(me.hp,bag.maxHp);lostInk+=oldLife-(int)me.hp;
        var r=RelicCatalog.All[id];
        title=r.name+(bag[id]>1?$" ×{bag[id]-1} → ×{bag[id]}":"");detail=r.summary;seal=r.rarity;notice=Time.unscaledTime;
    }
    void LoadSet(int index){
        training=index;pure=index==0;bag.Clear();seedCoins=index==3||index==4?60:0;
        foreach(int id in sets[index])bag.Take(id);
        ResetRoom();
        if(index==0)return;
        title=titles[index];seal="试剑";detail=hints[index];
        notice=Time.unscaledTime;
    }
    void SparringHealth(){
        if(campaign||Auto||training<1||training>3)return;
        foreach(var f in mob)f.hp=f.maxLife=f.fast?6:8;
    }
    void Wave(int count){
        ClearWave();pending.Clear();ClearPaint();ResetEffects();paidKills.Clear();
        foreach(var f in mob)f.Dispose();mob.Clear();
        foreach(var m in marks)m.Dispose();marks.Clear();
        attack=dash=freeze=slow=buffer=hold=enemyGap=comboWindow=0;queued=-1;combo=kills=0;
        ended=pause=charging=crit=false;
        if(me.hp<=0)me.hp=bag.maxHp;
        for(int i=0;i<count;i++){
            var pos=Rot(Vector3.right,360f*i/count)*4.55f;
            var f=new Fighter(i%3==2?"Courier":"Servant",pos,i%3==2?2:3,this);
            f.wait=i*.09f;f.dir=Unit(me.p-pos);mob.Add(f);
        }
        SparringHealth();
    }
    bool Sandbox(){
        if(Input.GetKeyDown(KeyCode.H)){if(pure)pure=false;else hidden=!hidden;}
        if(Input.GetKeyDown(KeyCode.Tab)){list=!list;bookPage=0;}
        for(int i=0;i<=5;i++)if(Input.GetKeyDown(KeyCode.Alpha0+i)){LoadSet(i);return true;}
        if(Input.GetKeyDown(KeyCode.G))Take(Random.Range(1,RelicCatalog.All.Length));
        if(Input.GetKeyDown(KeyCode.T))Wave(6);
        if(Input.GetKeyDown(KeyCode.Y))Wave(12);
        if(Input.GetKeyDown(KeyCode.R))list=false;
        return list;
    }
    void Paper(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void SandboxUI(float w,Color dark,Color red){
        var paper=new Color(1,.968f,.906f,.94f);
        if(!hidden&&!pure){
            TextAt(101+25*bag.maxHp,22,94,"铜  "+bag.coins,16,dark);
            if(stored)TextAt(326,22,90,"锋 已 藏",17,red);
            TextAt(0,666,w,"0 素墨    1 风卷    2 一闪    3 分身    4 醉草    5 蝶爆      ·      G 拾取    T 六人    Y 十二人    Tab 博古谱    H 隐藏    R 重试",14,new Color(.1f,.07f,.04f,.56f));
            float t=Time.unscaledTime-notice;
            if(t<2.2f){
                float x=w-286+290*(1-SmoothStep(0,1,Min(t,2.2f-t)/.23f));
                Paper(x,84,262,84,paper);Paper(x+14,98,44,24,red);
                TextAt(x+14,87,44,seal,14,paper);TextAt(x+60,88,188,title,19,dark);
                TextAt(x,120,262,detail,15,dark);
            }
        }
        if(!list)return;
        Mount(w,false);Book(w/2);
    }
}
