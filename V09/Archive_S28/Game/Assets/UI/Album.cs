using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Court {
    static readonly Color inkUI=new(.145f,.136f,.111f),sealUI=new(.63f,.16f,.096f),rust=new(.39f,.09f,.067f),rice=new(.99f,.958f,.88f),brass=new(.7f,.49f,.21f),mist=new(.36f,.41f,.37f);
    static readonly Color tierCommon=new(.35f,.36f,.34f),tierFine=new(.18f,.39f,.51f),tierRare=new(.63f,.43f,.16f),tierPeerless=new(.74f,.13f,.08f),goldRim=new(.92f,.75f,.35f);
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
    void TierSeal(float x,float y,string s){
        Color bg=s switch{
            "凡品"=>tierCommon,
            "珍品"=>tierFine,
            "奇物"=>tierRare,
            "绝世"=>tierPeerless,
            "青锋"=>tierFine,
            "拔刀"=>tierPeerless,
            "身法"=>tierRare,
            _=>sealUI
        };
        Sheet(x-17,y-30,34,60,bg);
        if(s=="绝世"){
            Rule(x-17,y-30,34,1.5f,goldRim);
            Rule(x-17,y+28.5f,34,1.5f,goldRim);
            Rule(x-17,y-30,1.5f,60,goldRim);
            Rule(x+15.5f,y-30,1.5f,60,goldRim);
        }
        Vertical(x,y-11,s,17,rice);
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
    void Print(Texture tex,float x,float y,float width,float height,float opacity=1){
        GUI.color=new Color(.91f,.89f,.87f,opacity);
        GUI.DrawTexture(new Rect(x-width/2,y-height/2,width,height),tex,ScaleMode.ScaleToFit,true);
        GUI.color=Color.white;
    }
    void Brocade(float w){
        const float band=20;
        for(int k=0;k<2;k++){
            float y=k==0?0:720-band;
            GUI.color=new Color(.81f,.76f,.67f);float span=w/Max(1,RoundToInt(w/326));
            for(int i=0;i<RoundToInt(w/span);i++){
                GUI.DrawTextureWithTexCoords(new Rect(span*i,y,span+.35f,band),paintings["ui_scroll_brocade"],new Rect(i%2,.34f,i%2==0?1:-1,.32f));
            }
            GUI.color=Color.white;Rule(0,k==0?19:700,w,1,new Color(.49f,.32f,.12f,.75f));
        }
    }
    void Roller(float x){
        var old=GUI.matrix;
        GUIUtility.RotateAroundPivot(90,new Vector2(x,360));
        Print(paintings["ui_scroll_roller"],x,360,720,46);
        GUI.matrix=old;
    }
    void Crest(float x,float y,int id){
        if(id<0)Print(Printed(id==-1?"emblem_sword_wind":id==-2?"emblem_heavy_blade":"emblem_swallow"),x,y,148,131);
        else StampAt(id,x,y,142);
    }
    void Mount(float w,bool intro){
        Sheet(-12,-12,w+24,744,new Color(1,.98f,.924f,intro?1:.95f));
        if(intro){
            Print(paintings["emblem_plum"],w-87,530,290,320,.29f);
            Print(Printed("emblem_swallow"),142,127,167,138,.28f);
        }
    }
    void Heading(float mid,string heading,string label){
        Word(mid,74,heading,35,inkUI);
        Word(mid,116,label,17,mist);
    }
    void RunUI(float w){
        float m=w/2,t=SmoothStep(0,1,(Time.unscaledTime-pageTime)/.29f);
        bool fight=page==Page.Fight;
        if(fight||page==Page.Route){
            int hp=bag.maxHp;
            Sheet(21,31,191+hp*25+(eyeUntil>elapsed||stored?90:0),48,rice);
            for(int i=0;i<hp;i++)Word(44+i*25,55,i<me.hp?"●":"○",19,inkUI,25);
            Word(68+hp*25,55,"瞬  "+charges,17,sealUI,68);
            Word(151+hp*25,55,"铜  "+bag.coins,16,inkUI,90);
            if(eyeUntil>elapsed)Word(250+hp*25,55,"点 睛",17,rust,80);else if(stored)Word(250+hp*25,55,"藏 锋",16,brass,80);
            if(fight){
                Sheet(w-282,31,260,48,rice);Word(w-152,55,$"第{numerals[room]}卷  ·  {weather[affix]}   {wave}/{waves}",17,inkUI,255);
                float age=Time.unscaledTime-notice;
                if(age<2.2f){
                    float x=w-282+290*(1-SmoothStep(0,1,Min(age,2.2f-age)/.21f));
                    Sheet(x,92,261,98,rice);Seal(x+30,140,seal);
                    Word(x+150,124,title,18,rust,216);Word(x+150,157,detail,15,inkUI,222);
                }
                if(room==1&&elapsed<7)Word(m,672,"WASD 移动    左键连斩    右键蓄力    空格瞬身    Tab 博古谱",16,mist,680);
                if(charging||crit)Word(m,619,crit?"破 绽":hold>=.95f&&hold<=1.15f?"拔 刀":"蓄 势",23,rust);
                return;
            }
            float left=w-384*t;
            Fold(left);
            Print(paintings["emblem_plum"],left+306,600,180,179,.23f);
            Word(left+201,92,"手 卷 岔 路",28,inkUI);
            Word(left+201,135,"将入第"+numerals[room+1]+"卷",16,mist);
            for(int i=0;i<3;i++){
                float y=230+i*140;
                if(Hover(left+35,y-55,328,110))Sheet(left+35,y-55,328,110,new Color(.9f,.84f,.71f));
                Seal(left+90,y,roadNames[roads[i]]);
                Word(left+222,y-16,(i+1)+"   "+weather[forecast[i]],21,inkUI);
                Word(left+222,y+17,new[]{"再取一宝","摇签试命","加一波 · 双宝"}[roads[i]],15,mist);
                if(Click(left+35,y-55,328,110)){Route(i);return;}
            }
            return;
        }
        bool intro=page==Page.Invite,shop=page==Page.Market;
        Mount(w,intro);
        if(intro){
            Roller(39);
            Word(m,75,"入 画 录",45,inkUI);
            Word(m,126,"开卷除祟  ·  择一本命剑意",19,rust);
            Word(m,654,"按  1  /  2  /  3  或点选剑笺    ·    随卷赠奇物一件",17,mist,710);
        }else if(shop)Heading(m,"画 中 市 集","尚余  "+bag.coins+"  铜     ·     已花  "+bag.coinsSpent+"  铜");
        else if(page==Page.Loot)Heading(m,bonusPick?"秘 匣 藏 珍":"卷 中 拾 遗","第"+numerals[room]+"卷     ·     三选一     ·     尚可取 "+lootLeft+" 次");
        else if(page==Page.Book){Book(m);return;}
        else if(page==Page.End){Ending(m);return;}
        else if(page==Page.Lot){Bamboo(m);return;}
        for(int i=0;i<3;i++){
            float x=m+(i-1)*312,y=(intro?163:147)+24*(1-t);
            bool hot=Hover(x-139,y-10,278,460);if(hot)y-=8;
            int id=intro?-i-1:cards[i];var def=intro?null:RelicCatalog.All[id];
            bool sold=shop&&id==0;int price=shop&&!sold?Price(id):0;
            bool enough=bag.coins>=price;
            Sheet(x-142,y+4,285,450,hot?sealUI:new Color(.34f,.245f,.12f,.24f));
            Sheet(x-141,y,282,450,new Color(1,.984f,.927f));
            if(sold){Vertical(x,y+158,"已售罄",24,mist);continue;}
            var color=enough?inkUI:mist;
            Rule(x-121,y+16,242,1,brass);Rule(x-121,y+432,242,1,brass);
            TierSeal(x+99,y+62,intro?new[]{"青锋","拔刀","身法"}[i]:def.rarity);
            Word(x-102,y+49,"0"+(i+1),17,mist,46);
            Crest(x,y+104,id);
            Vertical(x,y+199,intro?styles[i+1]:def.name,27,color);
            Word(x,y+333,intro?new[]{"普攻提速 25% · 连段放宽","蓄力快 35% · 重击广 25%","三瞬身 · 精闪 0.18 秒"}[i]:def.summary,16,intro?rust:color,272);
            Word(x,y+366,intro?new[]{"单剑伤害 × 0.85","瞬身回复慢 0.4 秒","初始仅四滴墨"}[i]:bag[id]>0?$"已持 ×{bag[id]} → ×{bag[id]+1}":def.category+"   ·   "+def.mineral,17,intro||bag[id]>0?sealUI:mist,260);
            Word(x,y+405,shop?price+" 铜"+(enough?"":" · 缺 "+(price-bag.coins)+" 铜"):intro?"执  剑":"取  宝",19,enough?rust:mist);
            if(enough&&Click(x-139,y,278,450)){Select(i);return;}
        }
        if(shop){
            if(Action(m-310,647,"摇铃换货   ·   "+Fee+" 铜",bag.coins>=Fee))Refresh();
            if(Action(m+310,647,"拂 袖 离 去"))Enter(nextEffect);
        }else if(!intro&&Action(m,647,"舍宝换 8 铜"))Pick(-1);
    }
    void Bamboo(float m){
        Sheet(m-461,77,922,562,new Color(.4f,.26f,.12f,.14f));
        Sheet(m-460,73,920,562,rice);
        Print(Printed("ui_bamboo_lot"),m-238,355,216,427);
        Word(m+123,157,"问 命 签 筒",31,inkUI);
        Word(m+123,204,"现有  "+bag.coins+"  铜",17,mist);
        Word(m+123,293,lots[fortune],36,inkUI);
        Word(m+123,358,ForecastLot(),19,rust,536);
        if(Action(m+123,456,Block==""?"接 下 此 签":Block,Block==""))Lot(true);
        if(Action(m+123,536,"放 下 签 筒"))Lot(false);
    }
    int Group(int id)=>RelicCatalog.All[id].category switch{"普攻" or "重击"=>1,"身法"=>2,"连锁"=>3,_=>4};
    void Book(float m){
        Heading(m,"百 物 博 古 谱",styles[path]+"   ·   "+bag.Total+" 件     铜 "+bag.coins+"     额外暴击 "+RoundToInt(100*bonusCrit)+"%");
        var ids=new List<int>();
        for(int g=1;g<=4;g++)for(int i=1;i<=42;i++)if(bag[i]>0&&Group(i)==g)ids.Add(i);
        int pages=Max(1,(ids.Count+11)/12);
        if(Event.current.type==EventType.ScrollWheel){bookPage=Clamp(bookPage+(int)Sign(Event.current.delta.y),0,pages-1);Event.current.Use();}
        int hover=0;
        for(int i=0;i<12&&i+bookPage*12<ids.Count;i++){
            int id=ids[i+bookPage*12];float x=m-360+i%4*240,y=211+i/4*108;
            Sheet(x-112,y-49,224,99,rice);
            if(Hover(x-112,y-49,224,99)){hover=id;Rule(x-112,y-49,3,99,sealUI);}
            StampAt(id,x-75,y,84);
            Word(x+12,y-13,RelicCatalog.All[id].name+"  ×"+bag[id],18,inkUI,177);
            Word(x+12,y+17,RelicCatalog.All[id].category+"  ·  "+RelicCatalog.All[id].mineral,15,mist);
        }
        Word(m,513,hover==0?"移至藏品查看效用    ·    滚轮翻页":RelicCatalog.All[hover].summary+"    "+Detail(hover),17,rust,960);
        if(Action(m-160,561,"上一页",bookPage>0,110))bookPage--;
        Word(m,561,$"{bookPage+1} / {pages}",16,mist);
        if(Action(m+160,561,"下一页",bookPage+1<pages,110))bookPage++;
        if(Action(m-276,645,"震动 / 闪屏  "+(shakeEnabled?"开":"关")))ToggleShake();
        if(Action(m,645,"重 开 一 卷")){if(campaign)NewGame(System.Environment.TickCount);else ResetRoom();}
        if(Action(m+276,645,"继 续 试 剑")){if(campaign)Show(Page.Fight);else list=false;}
    }
    string Detail(int id){
        int n=bag[id];
        return id switch{
            1=>$"+{50*n}%",2=>$"×{2+.4f*(n-1):0.0}",3=>$"+{35+15*(n-1)}%",4=>$"{4.5f/(1+.35f*(n-1)):0.00} 米",5=>$"{4.8f+.6f*(n-1):0.0} 米",6=>$"+{40*n}%",
            7=>$"{n} 伤",8=>$"×{.5f+.5f*n}",9=>$"{1+n} 伤",10=>$"{1.25f*n} 伤",11=>$"{Chance:P0}",12=>$"{.6f*(1+n)} 伤",13=>$"{.75f+.35f*(n-1):P0}",14=>$"{Recharge:0.00} 秒",15=>$"{n} 记",16=>$"{2*n} 伤",17=>$"+{lostInk*40*n}%",18=>$"{Max(5,25-5*n)} 铜",19=>$"+{5*n*(bag.coinsSpent/20)}%",20=>$"碰撞 {2.2f*n:0.0} 伤",21=>$"+{35*(n-1)}%",22=>$"{2.35f+.3f*(n-1):0.00} 米",23=>$"{1+n} 蝶",24=>$"追加 {n} 次",25=>$"{70+35*(n-1)}%",26=>$"{1+n} 伤",27=>$"{n} 铜",28=>$"{wards}/{n+1} 枚",29=>$"{3.6f*n:0.0} 伤",30=>$"+{9*pigments.Count*n}%",31=>$"{2+n} 朵",32=>$"+{35*(n-1)}%",33=>$"余 {Max(0,n-revived)} 次",34=>$"瞬发 +{40*(n-1)}%",35=>$"{45+20*(n-1)}%",36=>$"{Min(50,30+5*n)}%",37=>$"+{35*(n-1)}%",38=>$"+{8*n}%",39=>$"{45+20*(n-1)}% 传伤",40=>$"墨影 {echoCount} 尊",41=>$"齐爆 +{45*(n-1)}%",_=>$"导墨 {2.8f*n:0.0} 伤"};
    }
    void Ending(float m){
        bool won=me.hp>0&&room==8;
        Sheet(m-483,74,966,562,rice);Rule(m,126,1,411,brass);
        Word(m-239,160,won?"此卷已清":"墨尽出画",45,rust);
        Word(m-239,245,$"第{numerals[room]}卷    ·    斩敌 {slain}    ·    得宝 {bag.Total}",20,inkUI);
        Word(m-239,294,$"链深 {bag.maxChainDepth}    单击 {bag.maxSingleBurstDamage:0.0}    余铜 {bag.coins}",17,mist);
        Word(m-239,370,styles[path],24,inkUI);
        int n=0;
        for(int i=42;i>0&&n<3;i--)if(bag[i]>0){
            float yy=409+41*n++;
            StampAt(i,m-324,yy,44);
            Word(m-231,yy,RelicCatalog.All[i].name+"  ×"+bag[i],18,mist,166);
        }
        int rare=0;for(int i=42;i>0;i--)if(Price(i)==52&&bag[i]==0){rare=i;break;}
        Word(m+238,171,rare==0?"下回再会":"此卷未藏   ·   绝世",19,mist);
        if(rare>0){Crest(m+238,273,rare);Word(m+238,366,RelicCatalog.All[rare].name,32,rust);Word(m+238,428,RelicCatalog.All[rare].summary,18,inkUI);}
        if(Action(m,578,"R    重 开 一 卷"))NewGame(System.Environment.TickCount);
    }
}
