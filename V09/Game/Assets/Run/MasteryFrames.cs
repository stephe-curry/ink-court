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
        Begin(3);yield return Frames(15);yield return Shot("vortex");yield return Frames(12);yield return Shot("vortex_maple");

        Stage(20);mob[0].p=P(.22f,0);mob[1].p=P(2.1f,0);mob[2].p=P(4.2f,.1f);Begin(3);
        for(int i=0;i<52&&crashes<1;i++)yield return Frames(1);
        yield return Frames(16);yield return Shot("wave_fixed");

        Stage(39);Take(39);Take(39);notice=-10;
        for(int j=0;j<4;j++){
            mob[j].p=P(j==0?-1.2f:j==1?4.6f:2.6f,j==0?0:j==1?.3f:j==2?3.1f:-2.95f);
            Touch(Root(0,me.p,aim),mob[j]);
        }
        var critThread=Root(2,me.p,aim);critThread.critical=true;
        Emit(Signal.OnHit,critThread,mob[0],2);Drain(.01f);
        yield return Frames(12);yield return Shot("cursive_reeds");

        Stage(41);
        for(int j=0;j<4;j++)for(int k=0;k<3;k++)Touch(Root(1,me.p,aim),mob[j]);
        Begin(2);
        for(int i=0;i<50&&marksBurst==0;i++)yield return Frames(1);
        yield return Frames(7);yield return Shot("rend");yield return Frames(38);yield return Shot("petals_rend");

        Stage(34);mob[0].hp=1;mob[0].p=P(.7f,0);Begin(5);
        yield return Frames(25);yield return Shot("dragon_fixed");yield return Frames(26);yield return Shot("cloud");

        Stage(29);mob[0].p=P(.3f,0);mob[2].p=P(6.5f,-2.8f);Begin(5);
        yield return Frames(24);yield return Shot("zhuque_fixed");yield return Frames(19);yield return Shot("zhuque_fade");
        Stage(1);mob[0].p=P(-.26f,0);Begin(4);
        yield return Frames(15);yield return Shot("heavy_ink");
        Stage(1);mob[0].p=P(.4f,0);Begin(6);
        for(int i=0;i<28&&Cut.All[6].duration-attack<Cut.All[6].exit+.051f;i++)yield return Frames(1);
        framing=cam.orthographicSize=3.1f;yield return Shot("zanshin");
        framing=cam.orthographicSize=6.1f;

        Stage(1);mob[0].p=P(-.31f,0);Begin(0);yield return Frames(7);yield return Shot("hitflash_red");

        Stage(2);mob[0].p=P(1.4f,0);framing=3.85f;cam.orthographicSize=3.85f;
        Begin(2);yield return Frames(16);yield return Shot("impasto_smooth");
        framing=6.1f;cam.orthographicSize=6.1f;

        Stage(2);mob[0].p=P(.65f,0);mob[0].hp=1;framing=3.8f;cam.orthographicSize=3.8f;
        Begin(2);
        for(int i=0;i<30&&kills==0;i++)yield return Frames(1);
        yield return Frames(18);yield return Shot("dissolve_ink");
        framing=6.1f;cam.orthographicSize=6.1f;

        Stage(18);bag.coins=60;Harm(mob[0]);
        yield return Frames(12);yield return Shot("gold_ward");

        Stage(23);
        mob[0].p=P(.35f,0);mob[0].hp=1;
        mob[1].p=P(2.4f,1.8f);mob[2].p=P(2.6f,-1.9f);mob[3].p=P(-3.8f,2.1f);
        lastFlash=-10;
        Begin(6);
        for(int i=0;i<26&&impactFrame!=Time.frameCount;i++){
            Simulate(1/60f,Vector3.zero,false);
            if(impactFrame==Time.frameCount)break;
            yield return null;
        }
        Test("impact captured",impactFrame==Time.frameCount);
        yield return new WaitForEndOfFrame();
        var flashShot=ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(Out("s3a_impact_clean.png"),flashShot.EncodeToPNG());Destroy(flashShot);
        yield return null;yield return Frames(30);yield return Shot("crane_burst");
    }
}
