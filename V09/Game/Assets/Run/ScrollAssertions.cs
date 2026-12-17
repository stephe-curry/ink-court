using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    void ScrollAssertions(){
        var original=strip;
        LoadScroll();LoadScroll();
        Test("manifest dynamic tiles, reuse",strip==original&&panels.Length>=3&&strip.childCount==scroll.tiles.Length&&Station(scroll.stops.Length+1)==Station(1));
        Test("quiet bed and breath",breathFx.length<=.22f&&windBed.loop&&waterBed.loop);
        Aftermath.Clear();
        bool forward=true,dry=true;
        for(int i=0;i<4;i++){
            var dir=Rot(Vector3.right,90*i);
            Aftermath.SpawnWaveWall(Vector3.zero,dir,0);
            Aftermath.Render(.12f,cam);float start=Aftermath.WaveAdvance;
            Aftermath.Render(.34f,cam);
            forward&=Aftermath.WaveAdvance>start&&Aftermath.WaveSpan>1;
            dry&=Aftermath.MaxRibbon<=.82f;Aftermath.Clear();
        }
        Test("wave forward in four directions",forward);
        Aftermath.SpawnPhoenix(Vector3.zero,Vector3.left,0);
        Aftermath.Render(0,cam,.61f);
        dry&=Aftermath.MaxRibbon<=.82f;
        Test("phoenix narrow anchored root and shared decay",Aftermath.TailRoot==0&&Aftermath.TailOffset<.2f&&Aftermath.TailAlpha==Aftermath.PhoenixAlpha&&Aftermath.TailAlpha>0);
        Aftermath.Render(0,cam,.821f);
        Test("no orphan trail",Aftermath.LastVertexCount==0&&Aftermath.TailAlpha==0);
        Aftermath.SpawnDragon(Vector3.zero,0);Aftermath.Render(.38f,cam);
        Test("three dry ribbons",dry&&Aftermath.MaxRibbon<=.82f&&Aftermath.MaxRibbon>0);
        Aftermath.Clear();
        var stamps=new System.Collections.Generic.HashSet<string>();
        for(int i=1;i<=42;i++){stamps.Add(motto[i]);Stamp(i);}
        Test("42 unique complete seals",stamps.Count==42&&missingLetters==0);
        NewGame(66);StartPath(0);bag.Clear();me.hp=3;bag.coins=42;
        OpenMarket();
        Test("market once only",BuyInk()&&!BuyInk()&&me.hp==4&&bag.coins==28);
        Enter(0);Test("no free ink",me.hp==4);
        Take(33);Take(33);Take(28);Take(28);Take(28);
        bool caps=bag[33]==1&&bag[28]==2;
        int rare=0;
        for(int n=0;n<2000;n++){
            Deal(n>=1000);
            caps&=cards[0]!=cards[1]&&cards[0]!=cards[2]&&cards[1]!=cards[2];
            foreach(int id in cards){caps&=id!=28&&id!=33;if(Price(id)==52)rare++;}
        }
        Test("limits, unique offers, weighted peerless "+rare+"/6000",caps&&rare>=240&&rare<=420);
        for(int form=0;form<4;form++){
            MasterScene();var guard=mob[0];guard.p=me.p+Vector3.right*2;
            guard.master.cracked=true;guard.master.sequence=form;
            Telegraph(guard);guard.wind=.12f;charges=1;inv=0;
            bool marked=guard.tell!=null&&Threatens(guard);
            Evade(Vector3.forward);
            Test("perfect evade "+(Form)form,marked&&charges==1&&slow>0&&inv>0);
            MasterScene();Take(9);guard=mob[0];guard.p=me.p+Vector3.right*2;
            guard.master.cracked=true;guard.master.sequence=form;
            Telegraph(guard);guard.wind=.12f;
            bool parried=Counter(true);Drain(.01f);
            Test("counter "+(Form)form,parried&&guard.tell==null&&guard.wind==0&&guard.hp<guard.maxLife);
        }
        MasterScene();var boss=mob[0];
        Touch(TestBurst(boss.p,3,boss.maxLife*.51f),boss);
        Test("armour split",boss.master.cracked&&boss.hp>0);
        Touch(TestBurst(boss.p,3,boss.maxLife),boss);
        Test("no phase immunity",kills==1&&boss.hp<=0);
        MasterScene();boss=mob[0];Take(1);bag.coins=44;me.hp=2;
        Touch(TestBurst(boss.p,3,400),boss);Progress(1);
        Test("one shot from full",page==Page.End&&boss.hp<=0&&!boss.master.cracked&&slain==1);
        int copper=bag.coins;
        ContinueScroll();
        Test("loop retains inventory, heals two, scales hp",loop==1&&room==1&&me.hp==4&&bag.coins==copper&&bag[1]==1&&mob[0].maxLife>=12&&Volume=="续一 · 第一卷"&&Number(1000)=="1000");
        room=7;Enter(0);
        Test("boss next loop",Approximately(mob[0].maxLife,boss.maxLife*1.55f));
        campaign=false;loop=0;path=affix=0;LoadSet(0);
    }
}
