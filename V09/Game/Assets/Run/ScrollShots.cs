using UnityEngine;
using System.Collections;
public partial class Court {
    Cast TestBurst(Vector3 p,float radius,float power){
        var cast=Burst(p,radius,power);
        cast.chain=new Chain();cast.fixedPower=true;
        return cast;
    }
    void Crossing(int to){
        NewGame(27);path=1;room=to-1;scrollPx=Station(room).scrollPx;
        notice=-10;filmTravel=true;Enter(0);filmTravel=false;
    }
    void MasterScene(){
        NewGame(41);path=1;room=7;Enter(0);aim=Vector3.right;
        me.p=P(-2,0);mob[0].p=P(3,0);veil=1;notice=-10;
    }
    IEnumerator ScrollShots(){
        NewGame(27);StartPath(0);notice=-10;
        Wave(0);Show(Page.Travel);veil=0;admiring=true;
        Simulate(.04f,Vector3.zero,false);
        yield return Shot("scroll_admire");
        admiring=false;NewGame(27);StartPath(0);
        yield return Frames(48);yield return Shot("scroll_combat_mist");
        Crossing(3);AdvanceTravel(2.5f,false);yield return Shot("ferry");
        AdvanceTravel(0,true);
        Test("skip ferry",page==Page.Fight&&mob.Count>0&&me.rig.root.position.y<.01f);
        Crossing(5);AdvanceTravel(1.11f,false);yield return Shot("leap");
        AdvanceTravel(0,true);
        veil=1;me.p=Vector3.zero;aim=Vector3.right;
        foreach(var f in mob)f.wait=3;
        RightDown();yield return Frames(59);yield return Shot("charge_glint");
        room=4;bag.coins=74;me.hp=3;OpenMarket();yield return Shot("market_heal");
        MasterScene();yield return Frames(51);yield return Shot("boss_p1");
        var e=mob[0];
        Touch(TestBurst(e.p,4,e.maxLife*.58f),e);
        yield return Frames(39);yield return Shot("boss_p2");
        Touch(TestBurst(e.p,4,99),e);
        yield return Frames(36);Progress(1f);yield return Shot("ending_loop");
    }
    bool admiring;
}
