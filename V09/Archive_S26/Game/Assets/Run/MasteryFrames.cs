using UnityEngine;
using System.Collections;
public partial class Court {
    void Stage(int id){
        Setup();Take(id);notice=-10;me.p=P(-2,0);aim=me.dir=Vector3.right;clock=0;
        for(int j=0;j<mob.Count;j++){
            var f=mob[j];Variant(f,0);f.hp=f.maxLife=16;f.wait=6;f.p=P(.15f+j*1.3f,j%2==0?1.7f:-1.7f);
        }
    }
    IEnumerator Frames(int n){
        for(int i=0;i<n;i++){Simulate(1/60f,Vector3.zero,false);yield return null;}
    }
    IEnumerator MasteryShots(){
        Stage(5);mob[0].p=P(-5,.6f);mob[1].p=P(-3,-3.7f);mob[2].p=P(.9f,.9f);mob[3].p=P(-1,3.3f);
        Begin(3);yield return Frames(10);yield return Shot("ace05");
        Stage(20);mob[0].p=P(.22f,0);mob[1].p=P(2.1f,0);mob[2].p=P(4.2f,.1f);Begin(3);
        for(int i=0;i<52&&crashes<1;i++)yield return Frames(1);
        yield return Frames(6);yield return Shot("ace20");
        Stage(39);Take(39);Take(39);notice=-10;
        for(int j=0;j<4;j++){
            mob[j].p=P(-.25f+1.7f*j,j==0?-.8f:j==1?1.95f:j==2?-.2f:-2.05f);
            Touch(Root(0,me.p,aim),mob[j]);
        }
        yield return Frames(13);yield return Shot("ace39");
        Stage(41);
        for(int j=0;j<4;j++)for(int k=0;k<3;k++)Touch(Root(1,me.p,aim),mob[j]);
        Begin(2);
        for(int i=0;i<50&&marksBurst==0;i++)yield return Frames(1);
        yield return Frames(3);yield return Shot("ace41");
        Stage(42);
        for(int j=0;j<4;j++){
            mob[j].p=P(.5f+1.59f*j,j==0?-.5f:j==1?1.56f:j==2?.27f:-1.53f);
            Deposit(mob[j].p);
        }
        yield return Frames(3);yield return Shot("wet");Begin(3);yield return Frames(13);yield return Shot("ace42");
        Stage(17);LoseInk(4);Begin(2);yield return Frames(25);yield return Shot("ace17");
        Stage(34);mob[0].hp=1;mob[0].p=P(.7f,0);Begin(5);yield return Frames(22);yield return Shot("ace34");
    }
}
