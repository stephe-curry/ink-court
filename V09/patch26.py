from pathlib import Path
def patch(p,*args):
 s=Path(p).read_text()
 for a,b in args:
  assert a in s,a
  s=s.replace(a,b)
 Path(p).write_text(s)
def section(p,a,b,repl):
 s=Path(p).read_text()
 Path(p).write_text(s[:s.index(a)]+repl+s[s.index(b,s.index(a)):])
p='Relics/RelicCatalog.cs'
lines=Path(p).read_text().splitlines()
for j,line in enumerate(lines):
 for i,data in {
 5:'风卷残云 质变 奇物 石青 重击或第三剑卷敌至刀前',
 17:'醉草入魔 质变 奇物 朱砂 失墨永久扩锋增伤，一墨挥巨弧',
 20:'排山倒海 质变 奇物 赤金 重击或第三剑击飞，撞人撞壁爆墨',
 29:'破墨惊雷 质变 绝世 赤金 重击裂墨落雷，引爆阵纹与湿墨',
 34:'画龙点睛 质变 绝世 朱砂 重击斩杀后，限时瞬发拔刀',
 39:'笔走龙蛇 连锁 奇物 青绿 牵丝传伤，暴击炸断墨丝',
 40:'一纸分身 质变 绝世 胭脂 入卷花铜召墨影，随剑同斩',
 41:'刃后凝墨 质变 绝世 朱砂 留痕叠至五层，收剑齐爆',
 42:'大墨泼纸 质变 奇物 青绿 湿墨滞敌易伤，重击连片爆开'}.items():
  if f'new({i},' in line:
   name,cat,rar,m,s=data.split()
   lines[j]=f'        new({i},"{name}","{cat}","{rar}",{m},"{s}"),'
lines.insert(-2,'        new(41,"刃后凝墨","质变","绝世",朱砂,"留痕叠至五层，收剑齐爆"),\n        new(42,"大墨泼纸","质变","奇物",青绿,"湿墨滞敌易伤，重击连片爆开")')
Path(p).write_text('\n'.join(lines)+'\n')
p='Relics/CombatEventBus.cs'
patch(p,('OnSwing,','OnSheathe,OnSwing,'),('Return,Thunder','Return,Thunder,Vortex,Collision,Relay,Rend,Soak'),('public bool critical,','public bool echo,critical,'))
p='Relics/ExtraRelics.cs'
section(p,'    int stolen','    float furyEnd','    int stolen,path,affix,wards,wardHits,revived;\n')
section(p,'    float Tempo=>','    float ChargeSpeed','    float Tempo=>Wind*(path==1&&move<3&&attack>0?1.25f:1);\n')
section(p,'        streak=','        if(bag[36]', '''        float x=a.fixedPower?a.power:Damage(a);
        if(IsWet(e.p))x*=1.25f;
''')
section(p,'    void Fund(){','    void Rebirth()', '')
section(p,'            if(swords>0)','            if(a.k==2)','')
section(p,'        case Signal.OnKill:', '        case Signal.OnHurt:','')
section(p,'    Vector3 Floating','    void SpinFx','')
patch(p,('float furyEnd,','float '),('stolen=fury=wards=wardHits=revived=swords=streak=0;lastTarget=0;', 'stolen=wards=wardHits=revived=0;ResetMastery();'),('furyEnd=bonusCrit','bonusCrit'),('float Range(int k)=>','float Range(int k)=>ArcScale(k)*'),('1+bag[27]','bag[27]'),('a.k>=4','a.k>=3'))
p='Relics/RelicEngine.cs'
section(p,'        if(a.k>=0&&a.k<3)x*=1+.05f','        if(a.k>=5)x*=', '        x*=1+.4f*lostInk*bag[17];\n')
patch(p,('*(bag[5]>0?.8f:1)',''),('        if(me.hp==1)x*=1f+bag[17];',''),('kills++;\n        if(campaign)','kills++;\n        if(campaign)'),('bag.coins+=2;', 'bag.coins+=e.type==0?1:2;'),('        Extras(n);','        Mastery(n);\n        Extras(n);'),('if(echo.shape==Shape.Contact','if(echo.shape is Shape.Relay or Shape.Rend or Shape.Collision or Shape.Soak){echo.shape=Shape.Sweep;echo.width=1.6f;}\n                if(echo.shape==Shape.Contact'),('float prev=a.age;a.age+=dt;', '''float prev=a.age;a.age+=dt;
        if(a.shape==Shape.Vortex)return DrawIn(a,dt);
        if(a.shape is Shape.Relay or Shape.Collision or Shape.Rend or Shape.Soak){
            Touch(a,a.target);return false;
        }
        if(a.echo&&prev==0)Mimic(a);'''),('bolts.Add((a.p,elapsed));','bolts.Add((a.p,elapsed));Conduct(a);'),('            Touch(a,e);\n        }','            Touch(a,e);\n        }'))
p='Combat.cs'
patch(p,('        if(k==2&&bag[3]', '''        bool instant=k>=3&&eyeUntil>elapsed;
        if(instant){k=5;eyeUntil=0;}
        if(k==2&&bag[3]'''),('swing=Root(k,me.p,direction);','swing=Root(k,me.p,direction);\n        if(instant)swing.power*=1+.4f*(bag[34]-1);'),('Strike(before,t);','Strike(before,t);\n            if(before<cut.exit&&t>=cut.exit&&move>=2&&move!=3&&bag.Active)Emit(Signal.OnSheathe,swing);'),('var ink=tip+','if(bag[17]>0)tip=origin+(tip-origin)*ArcScale(move);\n                    var ink=tip+'),('trail=new Stroke(cut.width,','trail=new Stroke(cut.width*(Raging&&move<3?2.35f:1),'),('e.push=v*(kill?10:heavy?6.8f:3.5f);','e.push=v*(kill?10:heavy?6.8f:3.5f);\n        if(e.flight!=null)e.push=e.flight.d*12.58f;'))
p='Court.cs'
patch(p,('public int type;', 'public Cast flight;public float airborne; public int cuts;public int type;'),('if(Input.GetMouseButtonDown(1)){charging=true;hold=0;chargePulse=0;}','if(Input.GetMouseButtonDown(1))RightDown();'),('            Drain(dt);','            Drain(dt);\n            MasterTick(dt);'),('if(!hurt.paid){me.hp--;','if(!hurt.paid){LoseInk(1);'),('e.p=Bound(e.p+e.push*dt);e.push*=Exp(-10*dt);','e.p=Bound(e.p+e.push*dt);e.push*=Exp(-(e.flight==null?10:3)*dt);\n        if(e.flight!=null)Crash(e,dt);'),('Min(dt,e.travel)*17','Min(dt,e.travel)*17*Footing(e)'),('dt*(e.fast?2.28f:1.55f)','dt*(e.fast?2.28f:1.55f)*Footing(e)'),('        crit=pause=charging=ended=false;', '        crit=pause=charging=ended=false;\n        if(!campaign&&bag[40]>0)Fund();'))
p='Run/Expedition.cs'
patch(p,('灯火易燃','朱砂墨池'),('红轿冲阵','狂草破卷'),('elapsed=0;furyEnd=0;', 'elapsed=0;ClearVolume();'),('e.type==0?2:3','e.type==0?1:2'),('(14+room/2)*(affix==5?2:1)','RoundToInt((10+room/2)*(affix==5?1.6f:1))'),('bag.coins+=12','bag.coins+=8'),('if(room==1||room==3||room==5){','if(room==7){nextEffect=1+(room+seed%4+4)%4;OpenMarket();return;}\n        if(room==1||room==3||room==5){'),('case 3: Deal();Show(Page.Market);break;', 'case 3: OpenMarket();break;'),('    bool Refresh(){','''    int refreshes;
    int Fee=>refreshes switch{0=>5,1=>8,2=>12,_=>16};
    void OpenMarket(){refreshes=0;Deal();Show(Page.Market);}
    bool Refresh(){'''),('if(bag.coins<5)return false;','if(bag.coins<Fee)return false;'),('Spend(5);bonusCrit','Spend(Fee);refreshes++;bonusCrit'),('me.hp=bag.maxHp=1;','LoseInk((int)me.hp-1);bag.maxHp=1;'),('case 1:me.hp--;','case 1:LoseInk(1);'),('campaign=true;bonusPick','campaign=true;refreshes=0;bonusPick'))
p='Relics/Sandbox.cs'
section(p,'    static readonly int[][]','    int seedCoins;', '''    static readonly int[][] sets={new int[0],new[]{5,20,42,35},new[]{34,41,4,37,14},new[]{40,39,12,2},new[]{17,24,18,19},new[]{11,13,15,23}};
    static readonly string[] titles={"素墨残庭","万叶保龄球泼墨流","维吉尔无限一闪流","四方水墨一纸分身流","残血醉草入魔流","十二敌蝶爆核弹流"};
    static readonly string[] hints={"","右键聚敌，撞壁爆墨","拔刀斩杀后右键瞬发","六十铜起手，墨影牵丝","仅余一墨，挥剑成巨弧","按 Y 召敌，连斩起蝶"};
''')
patch(p,('seedCoins=index==4?80:index==5?5:0;', 'seedCoins=index==3||index==4?60:0;'),('pending.Clear();ClearPaint();','ClearWave();pending.Clear();ClearPaint();'),('1 瞬身    2 蝶爆    3 剑阵    4 豪赌    5 拾荒','1 风卷    2 一闪    3 分身    4 醉草    5 蝶爆'),('Tab 行囊','Tab 博古谱'),('if(Input.GetKeyDown(KeyCode.Tab))list=!list;','if(Input.GetKeyDown(KeyCode.Tab)){list=!list;bookPage=0;}'),('pure=false;bag.Take(id);','pure=false;int oldLife=(int)me.hp;bag.Take(id);'),('me.hp=Min(me.hp,bag.maxHp);','me.hp=Min(me.hp,bag.maxHp);lostInk+=oldLife-(int)me.hp;'))
section(p,'        float col=','    }\n}', '        Mount(w,false);Book(w/2);\n')
