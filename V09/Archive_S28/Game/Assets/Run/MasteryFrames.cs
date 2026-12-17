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
        // 1. 05 风卷残云: 天青风卷 + 奶油浪沫 + 红枫落叶
        Stage(5);mob[0].p=P(-5,.6f);mob[1].p=P(-3,-3.7f);mob[2].p=P(.9f,.9f);mob[3].p=P(-1,3.3f);
        Begin(3);yield return Frames(22);yield return Shot("vortex_maple");

        // 2. 20 排山倒海: 奶油海浪厚白卷脊 + 浪花
        Stage(20);mob[0].p=P(.22f,0);mob[1].p=P(2.1f,0);mob[2].p=P(4.2f,.1f);Begin(3);
        for(int i=0;i<52&&crashes<1;i++)yield return Frames(1);
        yield return Frames(6);yield return Shot("wave_wall");

        // 3. 39 笔走龙蛇: 狂草连笔胡粉亮边 + 暴击炸断枯苇墨叶
        Stage(39);Take(39);Take(39);notice=-10;
        for(int j=0;j<4;j++){
            mob[j].p=P(-.25f+1.7f*j,j==0?-.8f:j==1?1.95f:j==2?-.2f:-2.05f);
            Touch(Root(0,me.p,aim),mob[j]);
        }
        var critThread=Root(2,me.p,aim);critThread.critical=true;
        Emit(Signal.OnHit,critThread,mob[0],2);Drain(.01f);
        yield return Frames(11);yield return Shot("cursive_reeds");

        // 4. 41 刃后凝墨: 乱锋齐爆 + 漫天落杏/红枫
        Stage(41);
        for(int j=0;j<4;j++)for(int k=0;k<3;k++)Touch(Root(1,me.p,aim),mob[j]);
        Begin(2);
        for(int i=0;i<50&&marksBurst==0;i++)yield return Frames(1);
        yield return Frames(18);yield return Shot("petals_rend");

        // 5. 34 画龙点睛: 零文字！落霞橘红淡彩晕染 + 2 只修长流金赤霞飞鹤 + 剑尖赤锋
        Stage(34);mob[0].hp=1;mob[0].p=P(.7f,0);Begin(5);
        yield return Frames(28);yield return Shot("eye_no_text");

        // 6. 29 破墨惊雷: 破纸竖劈 + 淡墨青烟 + 细长墨色松针
        Stage(29);mob[0].p=P(.3f,0);Begin(5);
        yield return Frames(20);yield return Shot("thunder_mist");

        // 7. 浅宣纸烈朱砂受击闪光 + 细焦墨边
        Stage(1);mob[0].p=P(-.31f,0);Begin(0);yield return Frames(7);yield return Shot("hitflash_red");

        // 8. 无像素排线的奶油厚涂 + 浅绛淡墨外晕近景
        Stage(2);mob[0].p=P(1.4f,0);framing=3.85f;cam.orthographicSize=3.85f;
        Begin(2);yield return Frames(16);yield return Shot("impasto_smooth");
        framing=6.1f;cam.orthographicSize=6.1f;

        // 9. 柔滑水墨消融无麻点 (击杀翻滚后仰 + 低频水墨化烟溶解)
        Stage(2);mob[0].p=P(.65f,0);mob[0].hp=1;framing=3.8f;cam.orthographicSize=3.8f;
        Begin(2);
        for(int i=0;i<30&&kills==0;i++)yield return Frames(1);
        yield return Frames(18);yield return Shot("dissolve_ink");
        framing=6.1f;cam.orthographicSize=6.1f;

        // 10. 18 破财消灾 (零浮字！赤金圆点微芒 + 淡金墨晕)
        Stage(18);bag.coins=60;Harm(mob[0]);
        yield return Frames(12);yield return Shot("gold_ward");

        // 11. 无灰影管 + 白侠斩赤祟反相影响帧 & 12. 《瑞鹤图》级瑞鹤惊鸿飞鹤群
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
        System.IO.File.WriteAllBytes(Out("s28_impact_clean.png"),flashShot.EncodeToPNG());Destroy(flashShot);
        yield return null;yield return Frames(21);yield return Shot("crane_burst");
    }
}
