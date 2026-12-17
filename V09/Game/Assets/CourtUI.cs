using UnityEngine;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;
public partial class Court {
    Font font;
    GUIStyle label;
    void TextAt(float x,float y,float w,string s,int size,Color color){
        var style=label??=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
        style.fontSize=size;
        style.normal.textColor=color;GUI.Label(new Rect(x,y,w,44),s,style);
    }
    void OnGUI(){
        if(admiring)return;
        if(showcase&&page!=Page.Travel&&room!=8)return;
        if(!font)font=Font.CreateDynamicFontFromOSFont(new[]{"Songti SC","PingFang SC","Microsoft YaHei","Arial"},28);
        float scale=Screen.height/720f;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale;
        var dark=new Color(.09f,.08f,.08f);var red=new Color(.62f,.12f,.07f);
        if(campaign){RunUI(w);Brocade(w);return;}
        if(!review&&!plum&&!pure)Brocade(w);
        GUI.color=new Color(.99f,.955f,.9f,.87f);GUI.DrawTexture(new Rect(24,22,review||hidden||pure?216:177+25*bag.maxHp,46),Texture2D.whiteTexture);GUI.color=Color.white;
        for(int i=0;i<bag.maxHp;i++)TextAt(31+i*25,20,24,i<me.hp?"●":"○",21,dark);
        TextAt(31+25*bag.maxHp,22,80,"瞬  "+charges,17,red);
        if(!review)SandboxUI(w,dark,red);
        if(demoKey!=null)TextAt(0,641,w,demoKey,21,dark);
        if(charging||crit)TextAt(0,608,w,crit?"破 绽":hold>=.95f&&hold<=1.15f?"拔 刀":hold>.5f?"蓄 势":"凝 神",22,red);
        if(!hidden&&elapsed<5&&!ended&&!pause)TextAt(0,652,w,"WASD 移动转向    ·    松开后移动鼠标瞄准    ·    左键连斩    ·    右键蓄力    ·    空格瞬身    ·    R 重试",16,dark);
        if(pause||ended){
            GUI.color=new Color(1,.96f,.9f,.92f);
            GUI.DrawTexture(new Rect(w/2-190,265,380,190),Texture2D.whiteTexture);GUI.color=Color.white;
            TextAt(0,290,w,pause?"暂 歇":me.hp>0?"此卷已清":"墨尽出画",34,dark);
            TextAt(0,349,w,"退敌   "+kills+"   /   "+mob.Count,18,red);
            TextAt(0,395,w,pause?"Esc 继续   R 重试   V 震动"+(shakeEnabled?"开":"关"):"R   重开一卷",18,dark);
        }
    }
    string demoKey;
    bool recording;
    int sampleStart;
    float[] mixdown;
    void DuckMixdown(float seconds,float level){
        if(!recording||mixdown==null)return;
        int len=Min((int)(44100*seconds),mixdown.Length-sampleStart);
        for(int i=0;i<len;i++){
            float u=(float)i/Max(1,len);
            float mult=Lerp(level,1f,SmoothStep(0f,1f,InverseLerp(.82f,1f,u)));
            mixdown[sampleStart+i]*=mult;
        }
    }
    void RecordEffect(AudioClip clip,float gain,float pitch=1f){
        if(!clip||mixdown==null)return;
        float[] samples=new float[clip.samples];clip.GetData(samples,0);
        float p=Clamp(pitch,.5f,2f);
        int outLen=(int)(samples.Length/p);
        for(int i=0;i<outLen&&sampleStart+i<mixdown.Length;i++){
            float src=i*p;
            int i0=(int)src;
            if(i0>=samples.Length-1)break;
            float frac=src-i0;
            float val=samples[i0]*(1f-frac)+samples[i0+1]*frac;
            mixdown[sampleStart+i]+=val*gain;
        }
    }
    void Check(string label,bool pass){
        if(!pass){Debug.LogError("FAIL "+label);Application.Quit(2);}
        else Debug.Log("PASS "+label);
    }
    string ReviewPath(string name)=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"Logs/ReviewS3a",name);
    void CheckDirections(int hz){
        float dt=1f/hz;
        Vector2 mouse=new Vector2(240,260);
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
            if(x==0&&z==0)continue;
            ResetRoom();
            var facing=Unit(P(x,z));var input=Movement(z>0,x<0,z<0,x>0);
            mob[0].p=facing*1.71f;
            Direct(input,mouse,-facing);
            Simulate(dt,input,true);
            for(int i=1;i<hz*.20f;i++)Simulate(dt,input,false);
            Check("keyboard hit "+x+","+z+" "+hz,me.dir==facing&&mob[0].hp==2);
        }
        ResetRoom();Direct(P(-1,0),mouse,P(1,0));
        Direct(Vector3.zero,mouse+Vector2.one,P(1,0));
        Check("keep direction "+hz,aim==P(-1,0));
        Direct(Vector3.zero,mouse+Vector2.right*12,P(1,0));
        Check("mouse takeover "+hz,aim==P(1,0));
        mob[0].p=P(1.75f,0);mob[1].p=P(-1.55f,0);
        for(int i=0;i<hz*.17f;i++)Simulate(dt,Vector3.zero,true);
        Check("first cut right "+hz,me.dir==P(1,0)&&mob[0].hp==2&&mob[1].hp==3);
        Direct(P(-1,0),mouse,P(1,0));
        for(int i=0;i<hz*.29f;i++)Simulate(dt,P(-1,0),true);
        Check("reverse combo "+hz,move==1&&me.dir==P(-1,0)&&mob[1].hp==2);
        ResetRoom();charging=true;hold=1;Direct(P(0,-1),mouse,P(0,1));
        ReleaseCharge();Direct(P(1,0),mouse,P(0,1));Simulate(dt,P(1,0),false);
        Check("charge release lock "+hz,move==6&&me.dir==P(0,-1));
    }
    IEnumerator Proof(){
        Directory.CreateDirectory(ReviewPath(""));
        Random.InitState(7);
        for(int i=0;i<4;i++)yield return null;
        for(int hz=30;hz<=120;hz*=2){
            ResetRoom();
            aim=Unit(P(1,.45f));mob[0].p=aim*2.51f;mob[1].p=Rot(aim,-38)*2.49f;
            foreach(var e in mob)e.wait=5;
            Simulate(1f/hz,Vector3.zero,false);
            Begin(0);
            for(int i=0;i<hz/4;i++){
                Simulate(1f/hz,Vector3.zero,false);
                if(hz==60&&i==6)yield return Capture("strike");
                if(hz==60&&i==12)yield return Capture("recoil");
            }
            Check("two targets once "+hz,mob[0].hp==2&&mob[1].hp==2);
            ResetRoom();Evade(P(1,0));
            for(int i=0;i<hz/4;i++)Simulate(1f/hz,Vector3.zero,false);
            Check("dash "+hz,Abs(me.p.x-4)<.002f);
            ResetRoom();aim=P(1,0);Begin(0);
            for(int i=0;i<hz/4;i++)Simulate(1f/hz,Vector3.zero,false);
            Check("miss "+hz,!hit&&freeze==0&&impacts.Count==0);
            ResetRoom();aim=P(1,0);mob[0].p=P(1.5f,0);mob[0].dir=-aim;mob[0].wind=.12f;
            Begin(1);Evade(P(0,1));
            Check("perfect evade and cancel "+hz,slow>0&&crit&&charges==2&&attack==0);
            ResetRoom();aim=P(1,0);mob[0].p=P(3.2f,0);mob[1].p=P(6,0);mob[2].p=P(4,2);Begin(6);
            for(int i=0;i<hz/4;i++)Simulate(1f/hz,Vector3.zero,false);
            Check("charged line "+hz,mob[0].hp<=0&&mob[1].hp<=0&&mob[2].hp==2&&kills==2);
            ResetRoom();aim=P(1,0);mob[0].p=P(1.6f,0);mob[0].wait=5;
            for(int i=0;i<hz*1.5f;i++)Simulate(1f/hz,Vector3.zero,kills==0);
            Check("three cut combo "+hz,mob[0].hp<=0&&kills>=1&&move==2);
            ResetRoom();aim=P(1,0);mob[0].p=aim*1.52f;
            Simulate(1f/hz,Vector3.zero,false);
            Check("telegraph starts "+hz,mob[0].tell!=null);
            for(int i=0;i<hz*.28f;i++)Simulate(1f/hz,Vector3.zero,true);
            Check("interruption clears tell and chains "+hz,mob[0].tell==null&&move==1&&linking);
            ResetRoom();aim=P(1,0);mob[2].p=P(3,1.2f);mob[2].dir=-aim;mob[2].wind=.12f;
            Evade(aim);Check("outside rush no reward "+hz,!crit&&charges==1);
            CheckDirections(hz);
            yield return null;
        }
        ResetRoom();for(int i=0;i<350;i++)Simulate(1/60f,Vector3.zero,false);
        Check("enemy damage",me.hp<5);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-inkClip")>=0){
            ResetRoom();elapsed=6;
            mob[0].p=P(1.75f,0);mob[1].p=P(-1.55f,0);
            for(int i=0;i<54;i++){
                bool right=i<15,left=i>=15&&i<24,up=i>=24&&i<41;
                var walk=Movement(up,left,false,right);
                demoKey=(right?"D   →":left?"A   ←":up?"W   ↑":"松开方向键")+(i<28?"     ·     按住左键":"");
                Direct(walk,new Vector2(1160,360),P(8,0)-me.p);
                Simulate(1/60f,walk,i<28);
                yield return Capture("turn"+i.ToString("D3"));
            }
            demoKey=null;
            ResetRoom();Random.InitState(27);elapsed=6;mixdown=new float[44100*6];recording=true;
            for(int frame=0;frame<180;frame++){
                sampleStart=frame*1470;
                Fighter target=null;
                foreach(var e in mob)if(e.hp>0&&(target==null||(e.p-me.p).sqrMagnitude<(target.p-me.p).sqrMagnitude))target=e;
                if(target!=null)aim=Unit(target.p-me.p);
                if(frame==75)Evade(Unit(P(1,.5f)));
                charging=frame>=83&&frame<114;
                if(frame==114){ReleaseCharge();Check("release window",queued==6);}
                bool primary=target!=null&&(frame<75||frame>135)&&(target.p-me.p).magnitude<2.3f;
                Simulate(1/30f,(frame<20||frame>139)&&target!=null?aim:Vector3.zero,primary);
                yield return Capture("frame"+frame.ToString("D3"));
            }
            using(var f=new BinaryWriter(File.Create(ReviewPath("effects.raw"))))
                foreach(float x in mixdown)f.Write((short)(30000*Clamp(x,-1,1)));
        }
        Application.Quit();
    }
    IEnumerator Capture(string name){
        yield return new WaitForEndOfFrame();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(ReviewPath(name+".png"),shot.EncodeToPNG());Destroy(shot);
    }
}
