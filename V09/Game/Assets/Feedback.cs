using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    bool Enhanced=>!review&&!plum&&(campaign||bag.Active);
    float feedbackTime,peakAt=-10,zoomAt=-10,zoomSize,framing=6.1f,impactAt=-10,lastFlash=-10;
    int impactFrame=-10,impactMode;
    void ToggleShake(){
        shakeEnabled=!shakeEnabled;PlayerPrefs.SetInt("Shake",shakeEnabled?1:0);
        kick=Vector3.zero;shake=flash=0;impactAt=zoomAt=-10;
        if(Enhanced)cam.orthographicSize=framing;
    }
    float Zoom(){
        float t=Clamp01((feedbackTime-zoomAt)/.16f);
        return zoomSize*(1-t)*(1-t)*Cos(3.7f*t);
    }
    float Lit(Fighter e)=>feedbackTime>=e.litUntil?0:e.litPower*(e.litUntil-feedbackTime>.035f?1:.82f);
    void ContactFX(Cast a,Fighter e){
        bool dead=e.hp<=0,critical=IsCrit(a),strong=dead||critical||a.k>=2;
        e.litUntil=feedbackTime+.075f;e.litPower=strong?1:.8f;
        bool multi=dead&&++a.chain.kills==2;
        if(multi&&critical&&!(bag[34]>0&&a.depth==0&&a.k>=3))Flock(e.p);
        bool reverse=a.k==6&&a.depth==0||dead&&critical||a.shape==Shape.Rend;
        if(reverse||multi||a.shape==Shape.Collision)Peak(reverse,a.shape==Shape.Rend?1:0);
        if(shakeEnabled&&(a.depth==0||strong)&&feedbackTime-zoomAt>.095f){
            zoomSize=dead||critical?.041f:strong?.031f:.008f;
            zoomAt=feedbackTime;kick=-a.d*(strong?.13f:.039f);
        }
    }
    void Peak(bool reverse,int mode=0){
        if(!Enhanced)return;
        if(feedbackTime-peakAt>=.22f){
            peakAt=feedbackTime;freeze=Max(freeze,reverse?.064f:.049f);
        }
        if(reverse&&shakeEnabled&&Time.unscaledTime-lastFlash>=.35f){
            lastFlash=impactAt=Time.unscaledTime;impactFrame=Time.frameCount;impactMode=mode;
            PlayImpactBoom();
        }
    }
    void FlashFrame(){
        bool on=Enhanced&&shakeEnabled&&Time.frameCount-impactFrame<2&&Time.unscaledTime-impactAt<.04f&&(!campaign||page==Page.Fight);
        Shader.SetGlobalFloat("_ImpactFlash",on?1:0);
        Shader.SetGlobalFloat("_ImpactMode",impactMode);
    }
    // High-frequency perpendicular hitstop micro-tremor during freeze > 0, seamlessly restored on release.
    void ApplyHitstopJitter(){
        if(!Enhanced||!shakeEnabled)return;
        bool activeFreeze=freeze>0;
        float wave=Sin(Time.unscaledTime*230f);
        for(int i=0;i<mob.Count;i++){
            var e=mob[i];
            if(activeFreeze&&e.litUntil>feedbackTime&&e.death<.68f){
                var d=e.hitDir.sqrMagnitude>.01f?e.hitDir:e.dir;
                var perp=Vector3.Cross(Vector3.up,d).normalized;
                float amp=.045f*Sin(Time.unscaledTime*230f+e.uid*1.3f);
                if(Abs(amp)<.01f)amp=.045f*Sign(wave==0?1:wave);
                e.rig.root.position=e.basePos+perp*amp;
                e.jittered=true;
            }else if(e.jittered){
                e.rig.root.position=e.basePos;
                e.jittered=false;
            }
        }
    }
    // Run the real pose, mesh and hit paths once before the first visible court.
    void PrimeCombat(){
        var state=Random.state;var sound=source.mute;var enabledFX=shakeEnabled;
        source.mute=true;shakeEnabled=false;
        bag.Take(5);bag.Take(29);bag.Take(23);bag.Take(41);bag.Take(40);
        Wave(12);bag.coins=60;Fund();aim=Vector3.right;mob[0].p=P(1.5f,0);
        Begin(6);
        for(int i=0;i<28;i++)Simulate(1/60f,Vector3.zero,false);
        // Exercise the paths that otherwise first run in LateUpdate after entering combat.
        Aftermath.Clear();
        Aftermath.SpawnPhoenix(Vector3.zero,aim,feedbackTime);
        Aftermath.SpawnDragon(Vector3.zero,elapsed);
        Aftermath.SpawnWaveWall(Vector3.zero,aim,elapsed);
        Aftermath.Render(elapsed+.19f,cam,feedbackTime+.16f);
        DrawMastery();
        HideBrushes(0);
        source.Stop();source.mute=sound;shakeEnabled=enabledFX;
        // Warm real room entry (variants, positioning, pooled meshes) before the opening page.
        bag.Clear();warming=true;campaign=true;room=7;Enter(0);
        Simulate(.02f,Vector3.zero,false);
        Aftermath.Boat(Vector3.zero,.5f,1);Aftermath.Render(0,cam);Aftermath.Clear();
        room=2;Enter(0);
        warming=false;campaign=false;room=wave=waves=0;ResetRoom();
        clock=feedbackTime=0;framing=cam.orthographicSize=6.1f;
        Random.state=state;rolls=new(27);
        System.GC.Collect();
    }
    void WarmPaint(){
        font=Font.CreateDynamicFontFromOSFont(new[]{"Songti SC","PingFang SC","Microsoft YaHei","Arial"},28);
        const string hud="●○续守卷宗添墨回一滴烟江渡口盘崖云海刀宗九瞬铜第〇一二三四五六七八卷·素墨初庭狂草破卷残墨疾风点睛藏锋0123456789/";
        foreach(var pt in new[]{16,17,19})font.RequestCharactersInTexture(hud,pt);
        aftermath??=new PoeticAftermath();
        aftermath.SpawnCranes(Vector3.zero,0,2);
        aftermath.Render(.1f,cam);
        aftermath.Clear();
        var variants=new ShaderVariantCollection();
        foreach(string name in new[]{"Backdrop","Stroke","Ink","Paper","ShadowInk","StoneSeal","AlbumInk","PaperPrint"}){
            var shader=Resources.Load<Shader>(name);
            variants.Add(new ShaderVariantCollection.ShaderVariant(shader,UnityEngine.Rendering.PassType.Normal));
        }
        variants.WarmUp();
        Destroy(variants);
        var state=Random.state;
        // Budget for simultaneous wings, sparks and trails. Allocate their vertex buffers up front.
        for(int i=0;i<144;i++){
            var s=Ink(.25f,5,.9f,1);
            for(int j=0;j<=70;j++)s.Add(P(j*.04f,0),j/70f);
            s.Redraw();
        }
        HideBrushes(0);
        Impact.Warm();Stroke.Warm();
        Random.state=state;
    }
}
