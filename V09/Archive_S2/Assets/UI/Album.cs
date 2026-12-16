using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Court {
    static readonly Color inkUI=new(.145f,.136f,.111f),sealUI=new(.63f,.16f,.096f),rust=new(.39f,.09f,.067f),rice=new(.99f,.958f,.88f),brass=new(.7f,.49f,.21f),mist=new(.36f,.41f,.37f);
    static readonly string[] numerals={"〇","一","二","三","四","五","六","七","八"};
    Texture2D torn;
    void Sheet(float x,float y,float w,float h,Color c){
        if(!torn){
            torn=new Texture2D(384,512,TextureFormat.RGBA32,false);
            var rng=new System.Random(18);var px=new Color32[384*512];
            for(int i=0;i<px.Length;i++){
                int u=i%384,v=i/384;
                byte g=(byte)rng.Next(243,256);
                px[i]=new Color32(g,g,g,(byte)(Min(Min(u,383-u),Min(v,511-v))<rng.Next(3)?0:255));
            }
            torn.SetPixels32(px);torn.Apply();
        }
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),torn);GUI.color=Color.white;
    }
    void Rule(float x,float y,float w,float h,Color c)=>Paper(x,y,w,h,c);
    void Word(float x,float y,string s,int size,Color c,float width=400)=>TextAt(x-width/2,y-22,width,s,size,c);
    void Vertical(float x,float y,string s,int size,Color c){
        for(int i=0;i<s.Length;i++)Word(x,y+i*(size+5),s[i].ToString(),size,c,66);
    }
    void Seal(float x,float y,string s){
        Sheet(x-17,y-30,34,60,sealUI);Vertical(x,y-11,s,17,rice);
    }
    bool Hover(float x,float y,float w,float h)=>new Rect(x,y,w,h).Contains(Event.current.mousePosition);
    bool Click(float x,float y,float w,float h){
        var evt=Event.current;
        if(evt.type!=EventType.MouseUp||evt.button!=0||!Hover(x,y,w,h))return false;
        evt.Use();return true;
    }
    bool Action(float x,float y,string name,bool enabled=true,float width=200){
        bool hover=enabled&&Hover(x-width/2,y-24,width,48);
        if(hover)Sheet(x-width/2,y-23,width,46,rust);
        else Rule(x-width/2+8,y+22,width-16,1,enabled?brass:mist);
        Word(x,y,name,18,hover?rice:enabled?rust:mist,width);
        return enabled&&Click(x-width/2,y-24,width,48);
    }
    void BrushLine(Vector2 a,Vector2 b,float thick,Color c){
        var old=GUI.matrix;
        GUIUtility.RotateAroundPivot(Atan2(b.y-a.y,b.x-a.x)*Rad2Deg,a);
        Rule(a.x,a.y-thick/2,(a-b).magnitude,thick,c);
        GUI.matrix=old;
    }
    void Crest(float x,float y,int id){
        var o=new Vector2(x,y);
        var c=id<0?new[]{mist,brass,sealUI}[-id-1]:palette[(int)RelicCatalog.All[id].mineral];
        int sides=Abs(id)%5+3;
        Vector2 V(float angle)=>new Vector2(Cos(angle),Sin(angle));
        for(int j=0;j<44;j++){
            float u=j*.137f;
            BrushLine(o+V(u)*33,o+V(u+.14f)*33,1+2*Sin(u*.5f),c);
        }
        if(id<0){
            int n=-id;
            for(int j=0;j<n;j++){
                var d=V(-.92f+.24f*j);var b=o+V(.65f)*(j-(n-1)*.5f)*12;
                BrushLine(b-d*21,b+d*28,n==2?5:3,inkUI);
                BrushLine(b-d*11-V(.65f)*7,b-d*11+V(.65f)*7,2,c);
            }
        }else for(int j=0;j<sides;j++){
            float u=2*PI*j/sides+id*.28f;
            BrushLine(o+V(u)*25,o+V(u+2*PI*(1+id%2)/sides)*25,2,inkUI);
            BrushLine(o+V(u)*6,o+V(u+.42f)*18,2,c);
        }
    }
    void Heading(float mid,string heading,string label){
        Word(mid,65,heading,32,inkUI);
        Word(mid,107,label,15,mist);
    }
    void RunUI(float w){
        float m=w/2,t=SmoothStep(0,1,(Time.unscaledTime-pageTime)/.29f);
        bool fight=page==Page.Fight;
        if(fight||page==Page.Route){
            int hp=bag.maxHp;
            Sheet(21,20,191+hp*25,48,rice);
            for(int i=0;i<hp;i++)Word(44+i*25,44,i<me.hp?"●":"○",19,inkUI,25);
            Word(68+hp*25,44,"瞬  "+charges,17,sealUI,68);
            Word(151+hp*25,44,"铜  "+bag.coins,16,inkUI,90);
            if(stored)Word(250+hp*25,44,"藏 锋",16,brass,80);
            if(fight){
                Sheet(w-282,20,260,48,rice);Word(w-152,44,$"第{numerals[room]}院  ·  {weather[affix]}   {wave}/{waves}",17,inkUI,255);
                float age=Time.unscaledTime-notice;
                if(age<2.2f){
                    float x=w-282+290*(1-SmoothStep(0,1,Min(age,2.2f-age)/.21f));
                    Sheet(x,92,261,98,rice);Seal(x+30,140,seal);
                    Word(x+150,124,title,18,rust,216);Word(x+150,157,detail,14,inkUI,222);
                }
                if(room==1&&elapsed<7)Word(m,684,"WASD 移动    左键连斩    右键蓄力    空格瞬身    Tab 博古谱",16,mist,680);
                if(charging||crit)Word(m,619,crit?"破 绽":hold>=.95f&&hold<=1.15f?"拔 刀":"蓄 势",23,rust);
                GoldCaption(Screen.height/720f);return;
            }
            float left=w-384*t;
            Sheet(left,0,390,720,rice);Rule(left+18,8,3,704,brass);
            Word(left+201,92,"手 卷 岔 路",28,inkUI);
            Word(left+201,135,"将入第"+numerals[room+1]+"院",16,mist);
            for(int i=0;i<3;i++){
                float y=230+i*140;
                if(Hover(left+35,y-55,328,110))Sheet(left+35,y-55,328,110,new Color(.9f,.84f,.71f));
                Seal(left+90,y,roadNames[roads[i]]);
                Word(left+222,y-16,(i+1)+"   "+weather[forecast[i]],21,inkUI);
                Word(left+222,y+17,new[]{"再取一宝","摇签试命","加一波 · 双宝","花铜易物"}[roads[i]],15,mist);
                if(Click(left+35,y-55,328,110)){Route(i);return;}
            }
            return;
        }
        bool intro=page==Page.Invite,shop=page==Page.Market;
        Rule(0,0,w,720,new Color(.977f,.945f,.868f,intro?1:.88f));
        if(intro){
            Sheet(m-502,32+32*(1-t),1004,656,rust);
            Rule(m-485,53,970,1,brass);Rule(m-485,665,970,1,brass);
            Word(m,93,"无 客 喜 宴",39,rice);Word(m,137,"入 宴 红 帖    /    择 一 本 命 剑 意",16,new Color(.91f,.74f,.48f));
            Word(m,631,"一　 二　 三　　择剑赴宴　·　随帖赠奇物一件",16,rice,630);
        }else if(shop)Heading(m,"纸 马 鬼 市","尚余  "+bag.coins+"  铜     ·     已花  "+bag.coinsSpent+"  铜");
        else if(page==Page.Loot)Heading(m,bonusPick?"秘 匣 藏 珍":"庭 静 拾 遗","第"+numerals[room]+"院     ·     三选一     ·     尚可取 "+lootLeft+" 次");
        else if(page==Page.Book){Book(m);return;}
        else if(page==Page.End){Ending(m);return;}
        else if(page==Page.Lot){Bamboo(m);return;}
        for(int i=0;i<3;i++){
            float x=m+(i-1)*282,y=175+24*(1-t);
            bool hot=Hover(x-116,y-10,232,429);if(hot)y-=9;
            int id=intro?-i-1:cards[i];var def=intro?null:RelicCatalog.All[id];
            bool sold=shop&&id==0;int price=shop&&!sold?Price(id):0;
            bool enough=bag.coins>=price;
            Sheet(x-120,y+4,242,425,hot?sealUI:new Color(.12f,.08f,.04f,.19f));
            Sheet(x-119,y,238,424,rice);
            if(sold){Vertical(x,y+158,"已售罄",24,mist);continue;}
            var color=enough?inkUI:mist;
            Rule(x-101,y+18,202,1,brass);Rule(x-101,y+402,202,1,brass);
            Seal(x+77,y+67,intro?new[]{"青锋","拔刀","身法"}[i]:def.rarity);
            Word(x-76,y+48,"0"+(i+1),16,mist,46);
            Crest(x,y+78,id);
            Vertical(x,y+150,intro?styles[i+1]:def.name,27,color);
            Word(x,y+300,intro?new[]{"普攻提速 25% · 宽连段","蓄势快 35% · 重击广 25%","三瞬身 · 精闪 0.18 秒"}[i]:def.summary,14,color,232);
            Word(x,y+336,intro?new[]{"单剑伤害 × 0.85","瞬身回复慢 0.4 秒","初始仅四滴墨"}[i]:bag[id]>0?$"已持 ×{bag[id]} → ×{bag[id]+1}":def.category+"   ·   "+def.mineral,15,mist,223);
            Word(x,y+376,shop?price+" 铜"+(enough?"":" · 缺 "+(price-bag.coins)+" 铜"):intro?"执  剑":"取  宝",17,enough?sealUI:mist);
            if(enough&&Click(x-116,y,232,424)){Select(i);return;}
        }
        if(shop){
            if(Action(m-285,651,"摇铃换货   ·   5 铜",bag.coins>=5))Refresh();
            if(Action(m+285,651,"拂 袖 离 去"))Enter(nextEffect);
        }else if(!intro&&Action(m,651,"舍宝换 12 铜"))Pick(-1);
    }
    void Bamboo(float m){
        Sheet(m-416,65,832,590,rice);Word(m+100,141,"摇 签 问 命",30,inkUI);Word(m+100,183,"现有  "+bag.coins+"  铜",16,mist);
        var o=new Vector2(m-224,365);
        for(int i=-4;i<=4;i++){
            var a=o+new Vector2(i*12,64);var b=o+new Vector2(i*24,-121-18*Sin(i));
            if(i==2)b+=new Vector2(35,-97);
            BrushLine(a,b,12,brass);BrushLine(b,Vector2.Lerp(b,a,.14f),12,i==2?sealUI:inkUI);
        }
        Sheet(m-303,345,158,176,new Color(.86f,.74f,.52f));
        for(int i=0;i<8;i++)Rule(m-300+i*21,350,1,167,mist);
        Rule(m-306,355,164,6,rust);Rule(m-306,493,164,6,rust);Seal(m-225,430,"吉凶");
        Word(m+100,245,lots[fortune],33,rust);
        Word(m+100,324,ForecastLot(),18,inkUI,510);
        if(Action(m+100,425,Block==""?"接 下 此 签":Block,Block==""))Lot(true);
        if(Action(m+100,516,"放 下 签 筒"))Lot(false);
    }
    int Group(int id)=>RelicCatalog.All[id].category switch{"普攻" or "重击"=>1,"身法"=>2,"连锁"=>3,_=>4};
    void Book(float m){
        Heading(m,"百 物 博 古 谱",styles[path]+"   ·   "+bag.Total+" 件     铜 "+bag.coins+"     额外暴击 "+RoundToInt(100*bonusCrit)+"%");
        var ids=new List<int>();
        for(int g=1;g<=4;g++)for(int i=1;i<=40;i++)if(bag[i]>0&&Group(i)==g)ids.Add(i);
        int pages=Max(1,(ids.Count+11)/12);
        if(Event.current.type==EventType.ScrollWheel){bookPage=Clamp(bookPage+(int)Sign(Event.current.delta.y),0,pages-1);Event.current.Use();}
        int hover=0;
        for(int i=0;i<12&&i+bookPage*12<ids.Count;i++){
            int id=ids[i+bookPage*12];float x=m-360+i%4*240,y=211+i/4*108;
            Sheet(x-112,y-49,224,99,rice);
            if(Hover(x-112,y-49,224,99)){hover=id;Rule(x-112,y-49,3,99,sealUI);}
            Seal(x-81,y,RelicCatalog.All[id].category);
            Word(x+12,y-13,RelicCatalog.All[id].name+"  ×"+bag[id],19,inkUI,177);
            Word(x+12,y+17,RelicCatalog.All[id].mineral.ToString(),14,mist);
        }
        Word(m,513,hover==0?"移至藏品查看效用    ·    滚轮翻页":RelicCatalog.All[hover].summary+"    "+Detail(hover),17,rust,960);
        if(Action(m-160,561,"上一页",bookPage>0,110))bookPage--;
        Word(m,561,$"{bookPage+1} / {pages}",16,mist);
        if(Action(m+160,561,"下一页",bookPage+1<pages,110))bookPage++;
        if(Action(m-276,645,"震动   "+(shakeEnabled?"开":"关")))shakeEnabled=!shakeEnabled;
        if(Action(m,645,"重 开 喜 宴"))NewGame(System.Environment.TickCount);
        if(Action(m+276,645,"继 续 试 剑"))Show(Page.Fight);
    }
    string Detail(int id){
        int n=bag[id];
        return id switch{
            1=>$"+{50*n}%",2=>$"×{2+.4f*(n-1):0.0}",3=>$"+{35+15*(n-1)}%",4=>$"{4.5f/(1+.35f*(n-1)):0.00} 米",5=>$"+{80*n}%",6=>$"+{40*n}%",
            7=>$"{n} 伤",8=>$"×{.5f+.5f*n}",9=>$"{1+n} 伤",10=>$"{1.25f*n} 伤",11=>$"{Chance:P0}",12=>$"{.6f*(1+n)} 伤",13=>$"{.75f+.35f*(n-1):P0}",14=>$"{Recharge:0.00} 秒",15=>$"{n} 记",16=>$"{2*n} 伤",17=>$"×{1+n}",18=>$"{Max(5,25-5*n)} 铜",19=>$"+{5*n*(bag.coinsSpent/20)}%",20=>$"+{5*n*(bag.coins/10)}%",21=>$"+{35*(n-1)}%",22=>$"{2.35f+.3f*(n-1):0.00} 米",23=>$"{1+n} 蝶",24=>$"追加 {n} 次",25=>$"{70+35*(n-1)}%",26=>$"{1+n} 伤",27=>$"{1+n} 铜",28=>$"{wards}/{n+1} 枚",29=>$"{3.6f*n:0.0} 伤",30=>$"+{9*pigments.Count*n}%",31=>$"{2+n} 朵",32=>$"+{35*(n-1)}%",33=>$"余 {Max(0,n-revived)} 次",34=>$"上限 {4+n}",35=>$"{45+20*(n-1)}%",36=>$"{Min(50,30+5*n)}%",37=>$"+{35*(n-1)}%",38=>$"+{8*n}%",39=>$"+{20*n}%",_=>$"每剑 {1.25f*n} 伤"};
    }
    void Ending(float m){
        bool won=me.hp>0&&room==8;
        Sheet(m-483,74,966,562,rice);Rule(m,126,1,411,brass);
        Word(m-239,160,won?"宴  散":"墨  尽",45,rust);
        Word(m-239,245,$"第{numerals[room]}院    ·    斩敌 {slain}    ·    得宝 {bag.Total}",20,inkUI);
        Word(m-239,294,$"链深 {bag.maxChainDepth}    单击 {bag.maxSingleBurstDamage:0.0}    余铜 {bag.coins}",17,mist);
        Word(m-239,370,styles[path],24,inkUI);
        int n=0;
        for(int i=40;i>0&&n<3;i--)if(bag[i]>0)Word(m-239,415+32*n++,RelicCatalog.All[i].name+"  ×"+bag[i],17,mist);
        int rare=0;for(int i=40;i>0;i--)if(Price(i)==52&&bag[i]==0){rare=i;break;}
        Word(m+238,171,rare==0?"下回再会":"此局未藏   ·   绝世",19,mist);
        if(rare>0){Crest(m+238,273,rare);Word(m+238,366,RelicCatalog.All[rare].name,32,rust);Word(m+238,428,RelicCatalog.All[rare].summary,18,inkUI);}
        if(Action(m,578,"R    再 入 喜 宴"))NewGame(System.Environment.TickCount);
    }
}
