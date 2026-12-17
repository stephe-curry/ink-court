exec(open('../../patch26.py').read().split("p='Relics/RelicCatalog.cs'")[0])
p='Relics/RelicStress.cs'
section(p,'        a=Case(5,','        Case(6)', '''        a=Case(5,3);Emit(Signal.OnSwing,a);
        for(int i=0;i<29;i++)Drain(.01f);
        Test("05",mob[3].p.x<1.65f&&mob[3].hurt>=.35f&&mob[5].p.x==6);
''')
section(p,'        a=Case(17);','        Case(18)', '''        a=Case(17);LoseInk(4);bool huge=ArcScale(1)>2.5f;me.hp++;
        Test("17",huge&&Approximately(Damage(a),2.6f)&&Approximately(ArcScale(1),2.12f));
''')
section(p,'        a=Case(20);','        a=Case(21)', '''        a=Case(20,3);var struckOne=mob[0];var second=mob[1];
        LaunchEnemy(a,struckOne,aim);struckOne.p=P(1.3f,0);Crash(struckOne,.01f);Drain(.01f);
        bool hitPair=second.flight!=null&&Approximately(second.hp,7.8f);
        second.p=P(8.1f,0);Crash(second,.01f);Drain(.01f);
        Test("20",hitPair&&crashes==2&&Approximately(struckOne.hp,7.8f));
''')
patch(p,('StressS25','StressS26'),('j<=40','j<=42'),('seedCoins+2*count','seedCoins+count'),('set==1||set==6','set==2||set==6'),('else if(set==3&&stored)Begin(5);','else if(set==1&&range<4.6f||set==2&&stored)Begin(5);'),('set==3||set==6','set==6'),('new int[3],overCPU=new int[3]','new int[6],overCPU=new int[6]'),('int set=pass%2==1?0:2;','int set=pass%2==1?0:5;'),('overCPU[2]','overCPU[5]'),('overGPU[2]','overGPU[5]'),('int set=j==6?2:j==7?3:j;', 'int set=j==6?5:j==7?1:j;'),('if(set==2){','if(set==5){'),('if(set==1)Evade(aim);','if(set==2)Evade(aim);'),('else if(j==3)Begin(5);','else if(set==1)Begin(5);'))
p='Run/Checks.cs'
patch(p,('bag.coins==2&&pending','bag.coins==1&&pending'),('s25','s26'),('bag.coins==30);\n        Setup();f','bag.coins==18);\n        Setup();f'),('Test("lamp",explosions>0);','Drain(.011f);Test("pool",explosions>0&&pools.Count<3);'),('steps<=6600','steps<=6300'),('i<=40;i++)if(bag','i<=42;i++)if(bag'),('seed=','seed=') if False else ('comparisonLayout=true;','comparisonLayout=true;'))
section(p,'        a=Case(34);','        a=Case(35);','''        a=Case(34,3);Emit(Signal.OnKill,a,mob[0]);RightDown();Simulate(.01f,Vector3.zero,false);
        Test("34",attack>0&&move==5&&eyeUntil==0);
''')
section(p,'        a=Case(39);','    }\n    IEnumerator Shot', '''        a=Case(39);var l=mob[0];var r=mob[1];Emit(Signal.OnHit,a,l,1);Emit(Signal.OnHit,a,r,1);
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
''')
section(p,'                    case Page.Market:', '                        Enter(nextEffect);break;', '''                    case Page.Market:
                        // Shop for two upgrades, favouring rare pieces. Leave when no affordable stock remains.
                        for(int bought=0;bought<2;){
                            int pick=-1;
                            for(int i=0;i<3;i++)if(cards[i]!=24&&cards[i]>0&&Price(cards[i])<=bag.coins&&
                                (pick<0||Price(cards[i])>Price(cards[pick])))pick=i;
                            if(refreshes<4&&bag.coins>=Fee+36&&(pick<0||Price(cards[pick])<36)){Refresh();continue;}
                            if(pick>=0){Buy(pick);bought++;continue;}
                            if(bag.coins<Fee+15||!Refresh())break;
                        }
''')
patch(p,('room==3?0:bag.Total<10?0:2','0'),('        bool captured=false','        var balances=new int[10];\n        bool captured=false'),('            bool won=', '            balances[j]=bag.coins;\n            bool won='),('        Debug.Log("RUN COMPLETE', '''        System.Array.Sort(balances);float median=(balances[4]+balances[5])*.5f;
        Test("balance "+median,median>=15&&median<=110);
        Debug.Log("RUN COMPLETE'''),('        Setup(1);var a=', '''        Setup();bag.coins=100;OpenMarket();bool fees=true;
        foreach(int expected in new[]{5,8,12,16,16})fees&=Fee==expected&&Refresh();
        OpenMarket();Test("fees",fees&&Fee==5&&bag.coins==43);
        Setup(1);var a='''),('if(range<6&&attack<=0&&dash<=0&&!charging&&freeze<=0&&draw){charging=true;hold=0;}', 'if(range<6&&attack<=0&&dash<=0&&!charging&&freeze<=0&&draw)RightDown();'))
