using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    static readonly int[][] sets={new int[0],new[]{2,7,8,12,14},new[]{1,11,13,15,23},new[]{4,6,16,21,22},new[]{17,18,19,24},new[]{3,5,20}};
    static readonly string[] titles={"素墨庭院","无限瞬身刀神","全屏蝶爆核弹","御剑蓄势墨阵","一命豪赌神仙","捡垃圾满地爬"};
    static readonly string[] hints={"","穿敌后回旋必暴，杀敌再瞬身","叠斩杀敌，纸蝶追击成群","走动蓄锋，拔刀留阵","一滴墨起手，八十铜护身","五铜起手，连斩只剩两剑"};
    int seedCoins;
    bool hidden,list,stress,pure;
    float notice;
    string title,detail,seal;
    void ResetRun(){
        pending.Clear();events.Clear();paidKills.Clear();ordered.Clear();evade=swing=null;
        derived=peak=capped=reentries=refunds=spends=clears=duplicates=0;
        stored=list=false;walked=0;lastAccent=-1;
        bag.coins=seedCoins;bag.coinsSpent=bag.maxChainDepth=0;bag.maxSingleBurstDamage=0;
        ResetExtras();notice=-10;ClearPaint();
    }
    void Take(int id){
        pure=false;bag.Take(id);Recount();me.hp=Min(me.hp,bag.maxHp);
        var r=RelicCatalog.All[id];
        title=r.name+(bag[id]>1?$" ×{bag[id]-1} → ×{bag[id]}":"");detail=r.summary;seal=r.rarity;notice=Time.unscaledTime;
    }
    void LoadSet(int index){
        pure=index==0;bag.Clear();seedCoins=index==4?80:index==5?5:0;
        foreach(int id in sets[index])bag.Take(id);
        ResetRoom();
        if(index==0)return;
        title=titles[index];seal="试剑";detail=hints[index];
        notice=Time.unscaledTime;
    }
    void Wave(int count){
        pending.Clear();ClearPaint();ResetEffects();paidKills.Clear();
        foreach(var f in mob)f.Dispose();mob.Clear();
        foreach(var m in marks)m.Dispose();marks.Clear();
        attack=dash=freeze=slow=buffer=hold=enemyGap=comboWindow=0;queued=-1;combo=kills=0;
        ended=pause=charging=crit=false;
        if(me.hp<=0)me.hp=bag.maxHp;
        for(int i=0;i<count;i++){
            var pos=Rot(Vector3.right,360f*i/count)*4.55f;
            var f=new Fighter(i%3==2?"Courier":"Servant",pos,i%3==2?2:3);
            f.wait=i*.09f;f.dir=Unit(me.p-pos);mob.Add(f);
        }
    }
    bool Sandbox(){
        if(Input.GetKeyDown(KeyCode.H)){if(pure)pure=false;else hidden=!hidden;}
        if(Input.GetKeyDown(KeyCode.Tab))list=!list;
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
            TextAt(0,682,w,"0 素墨    1 瞬身    2 蝶爆    3 剑阵    4 豪赌    5 拾荒      ·      G 拾取    T 六人    Y 十二人    Tab 行囊    H 隐藏    R 重试",14,new Color(.1f,.07f,.04f,.56f));
            float t=Time.unscaledTime-notice;
            if(t<2.2f){
                float x=w-286+290*(1-SmoothStep(0,1,Min(t,2.2f-t)/.23f));
                Paper(x,84,262,84,paper);Paper(x+14,98,44,24,red);
                TextAt(x+14,87,44,seal,14,paper);TextAt(x+60,88,188,title,19,dark);
                TextAt(x,120,262,detail,15,dark);
            }
        }
        if(!list)return;
        float col=Min(436,(w-60)/2),left=w/2-col;
        Paper(left,65,2*col,582,paper);
        TextAt(left,82,2*col,"行   囊      ·      铜  "+bag.coins+"     已用  "+bag.coinsSpent+"     最深  "+bag.maxChainDepth,20,red);
        int n=0;
        foreach(var r in RelicCatalog.All)if(r!=null&&bag[r.id]>0){
            float x=left+n%2*col,y=136+n/2*37;
            TextAt(x,y,142,r.name+" ×"+bag[r.id],16,red);TextAt(x+136,y,col-142,r.summary,15,dark);n++;
        }
        if(n==0)TextAt(0,330,w,"行囊空空    ·    G 拾取",19,dark);
        TextAt(0,590,w,"Tab   收 起",15,red);
    }
}
