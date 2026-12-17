using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Court : MonoBehaviour {
    // Only recycle visual components. Each spawn still receives a fresh UID and combat data.
    readonly Dictionary<string,Stack<(Puppet body,Brush shade)>> puppets=new();
    class Fighter {
        readonly Stack<(Puppet body,Brush shade)> pool;
        static long serial; public readonly long uid=++serial;
        public Puppet rig;
        public Vector3 p,dir=Vector3.forward;
        public int reaction=-1;
        public Vector3 normalSize=Vector3.one;
        public float squeeze,bouncedAt=-1;
        public Duel master;
        public bool fast; public Vector3 push;
        public Cast flight;public float airborne; public int cuts;public int type; public float maxLife,reveal,chill;
        public Vector3 deathScale; public float litUntil,litPower;
        public Vector3 hitDir,basePos;
        public bool heavyKill,jittered;
        public float hp,wait,wind,travel,step,hurt,death,swipe;
        public Brush shadow,tell;
        public void CancelTell(){tell?.Dispose();tell=null;}
        public Fighter(string model, Vector3 pos,float life,Court court=null){
            p=pos;fast=model=="Courier";hp=maxLife=life;
            if(court!=null&&!court.review&&!court.plum){
                if(!court.puppets.TryGetValue(model,out var store))court.puppets[model]=store=new();
                pool=store;
                if(pool.Count>0){
                    (rig,shadow)=pool.Pop();
                    rig.root.gameObject.SetActive(true);
                    rig.root.localScale=Vector3.one;
                    rig.root.SetPositionAndRotation(pos,Quaternion.identity);
                    rig.Variant(0);rig.Tint(0);rig.Pose(0,0,0,0,0,0,0);
                    basePos=pos;heavyKill=false;jittered=false;
                    shadow.Ground(pos,0);return;
                }
            }
            rig=new Puppet(model);
            if(model=="D2")rig.Variant(-1);
            shadow=new Brush(-1);
            shadow.AsShadow();
            shadow.Dot(Vector3.zero,.18f,.19f,1.65f);
            for(int k=0;k<14;k++){
                float u=k/14f;
                shadow.Dot(new Vector3(.78f*u,0,-.59f*u),.21f+u*.1f,.054f-.027f*u,1.33f);
            }
            
            shadow.Apply();shadow.Move(pos);
            rig.root.position=basePos=p;
        }
        public void Dispose(){
            CancelTell();rig.root.localScale=normalSize;shadow.Ground(p,0);
            if(pool!=null&&pool.Count<12){
                rig.root.gameObject.SetActive(false);shadow.Move(Vector3.down*100);
                pool.Push((rig,shadow));return;
            }
            shadow.Dispose();rig.Release();
        }
    }
    Camera cam;
    Fighter me;
    readonly List<Fighter> mob=new();
    readonly List<Brush> marks=new();
    Vector3 aim,dashDir;
    float clock,attack,hold,comboWindow,buffer,dash,regen,inv,freeze,slow,shake,enemyGap,elapsed;
    int combo,move,charges,kills,queued=-1;
    bool pause,crit,hit,charging,review,ended;
    AudioSource source;
    Transform backdrop;
    static Vector3 P(float x,float z)=>new Vector3(x,0,z);
    static Vector3 Rot(Vector3 d,float a)=>Quaternion.AngleAxis(a,Vector3.up)*d;
    static Vector3 Bound(Vector3 p)=>P(Clamp(p.x,-8.1f,8.1f),Clamp(p.z,-5.6f,5.6f));
    static Vector3 Unit(Vector3 v)=>v.sqrMagnitude<.00001f?Vector3.forward:v.normalized;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch(){
#if D2_STUDY
        new GameObject("D2").AddComponent<D2Study>();
#else
        new GameObject("Ink Court").AddComponent<Court>();
#endif
    }
    void Start(){
        review=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-inkReview")>=0;
        stress=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-relicStress")>=0;
        showcase=Flag("-showcase");runVerify=Flag("-pilotOnly")||Flag("-runVerify")||showcase||Flag("-frames3a");plum=Flag("-plumVerify");
        Application.runInBackground=Auto;Application.targetFrameRate=60;
        if(!review&&!plum){
            // Triple-buffered hardware VSync pacing avoids both software sleep jitter and Metal drawable stalls.
            QualitySettings.maxQueuedFrames=3;
            double hz=Screen.currentResolution.refreshRateRatio.value;
            int divisor=Clamp(RoundToInt((float)hz/60),1,4);
            if(System.Math.Abs(hz/divisor-60)<1){
                QualitySettings.vSyncCount=divisor;
                Application.targetFrameRate=-1;
            }else{
                QualitySettings.vSyncCount=0;
                Application.targetFrameRate=60;
            }
            if(UnityEngine.Scripting.GarbageCollector.isIncremental)
                UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds=1000000;
        }
        cam=Camera.main;
        cam.orthographic=true;cam.orthographicSize=6.1f;
        cam.transform.rotation=Quaternion.Euler(52,0,0);
        cam.backgroundColor=new Color(.95f,.92f,.88f);cam.clearFlags=CameraClearFlags.SolidColor;
        var plane=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(plane.GetComponent<Collider>());
        backdrop=plane.transform;backdrop.rotation=cam.transform.rotation;
        var bg=new Material(Resources.Load<Shader>("Backdrop"));
        bg.mainTexture=Resources.Load<Texture2D>("Court");
        plane.GetComponent<Renderer>().sharedMaterial=bg;
        source=cam.gameObject.AddComponent<AudioSource>();
        PaperMode(false);InitFoley();
        shakeEnabled=PlayerPrefs.GetInt("Shake",1)!=0;
        if(!review&&!plum){LoadArt();LoadScroll();WarmPaint();}
        ResetRoom();
        if(!review&&!plum)PrimeCombat();
        if(review)StartCoroutine(Proof());else if(stress)StartCoroutine(Stress());
        else if(showcase)StartCoroutine(Showcase());
        else if(runVerify)StartCoroutine(RunTests());
        else if(plum)StartCoroutine(PlumTests());
        else NewGame(System.Environment.TickCount);
    }
    void ResetRoom(){
        ResetRun();ResetEffects();me?.Dispose();foreach(var e in mob)e.Dispose();mob.Clear();
        foreach(var m in marks)m.Dispose();marks.Clear();
        me=new Fighter("D2",Vector3.zero,bag.maxHp);me.dir=Unit(P(1,.42f));
        Vector3[] sp={P(4,2),P(-5,2),P(6,-3),P(-6,-2),P(1,5),P(-1,-5)};
        for(int i=0;i<sp.Length;i++){
            var e=new Fighter(i%3==2?"Courier":"Servant",sp[i],i%3==2?2:3,this);
            e.wait=i*.35f;e.dir=Unit(-e.p);mob.Add(e);
        }
        aim=me.dir;keyboardFacing=false;visualYaw=Quaternion.LookRotation(me.dir).eulerAngles.y;
        combo=kills=0;charges=2;queued=-1;
        attack=hold=comboWindow=buffer=dash=regen=inv=freeze=slow=shake=enemyGap=elapsed=0;
        crit=pause=charging=ended=false;
        if(!campaign&&bag[40]>0)Fund();
        SparringHealth();
    }
    Brush Mark(float life){var b=new Brush(life);marks.Add(b);return b;}
    void OnApplicationFocus(bool focused){
        if(!focused&&!Auto&&me!=null&&!ended){if(campaign){if(page==Page.Fight)Show(Page.Book);}else pause=true;charging=false;hold=buffer=0;queued=-1;}
    }
    Vector2 mouseAnchor;
    bool keyboardFacing;
    Vector3 releaseDir;
    static Vector3 Movement(bool w,bool a,bool s,bool d)=>
        P((d?1:0)-(a?1:0),(w?1:0)-(s?1:0)).normalized;
    void Direct(Vector3 walk,Vector2 cursor,Vector3 pointer){
        if(walk.sqrMagnitude>.01f){
            keyboardFacing=true;
            mouseAnchor=cursor;
            aim=walk;
            return;
        }
        // Screen coordinates avoid camera shake stealing the last keyboard direction.
        if(keyboardFacing&&(cursor-mouseAnchor).sqrMagnitude<=16)return;
        if(pointer.sqrMagnitude<.015f)return;
        keyboardFacing=false;
        aim=pointer.normalized;
    }
    void Update(){
        if(Auto)return;
        if(Input.GetKeyDown(KeyCode.F9)){if(campaign){campaign=false;path=affix=0;LoadSet(0);pure=false;}else NewGame(System.Environment.TickCount);return;}
        if(campaign?RunInput():Sandbox())return;
        if(!campaign&&Input.GetKeyDown(KeyCode.R)){ResetRoom();return;}
        if(ended&&bag.Active){FadePaint(Time.unscaledDeltaTime);return;}
        if(!campaign&&Input.GetKeyDown(KeyCode.Escape))pause=!pause;
        if(Input.GetKeyDown(KeyCode.V)){ToggleShake();}
        if(pause||ended)return;
        var ray=cam.ScreenPointToRay(Input.mousePosition);
        Vector3 walk=Movement(Input.GetKey(KeyCode.W),Input.GetKey(KeyCode.A),Input.GetKey(KeyCode.S),Input.GetKey(KeyCode.D));
        Direct(walk,Input.mousePosition,ray.origin-ray.direction*(ray.origin.y/ray.direction.y)-me.p);
        if(Input.GetMouseButtonDown(0)&&!Counter(true))buffer=.2f;
        if(charging&&!Input.GetMouseButton(1)&&!Input.GetMouseButtonUp(1)){hold=0;charging=false;}
        if(Input.GetMouseButtonDown(1))RightDown();
        if(charging&&Input.GetMouseButtonUp(1))ReleaseCharge();
        if(Input.GetKeyDown(KeyCode.Space))Evade(walk);
        float dt=Min(Time.unscaledDeltaTime,.05f);
        Simulate(dt,walk,Input.GetMouseButton(0));
    }
    void ReleaseCharge(){
        releaseDir=aim;
        queued=hold>=.95f&&hold<=1.15f?6:hold>=.95f||stored?5:hold>=.5f?4:3;
        charging=false;hold=0;
    }
    bool Threatens(Fighter e){
        if(e.master!=null)return InsideTell(e);
        var v=me.p-e.p;
        if(!e.fast)return v.magnitude<1.92f&&Vector3.Angle(v,e.dir)<70;
        var end=Bound(e.p+e.dir*4.08f)-e.p;
        float u=Clamp01(Vector3.Dot(v,end)/Max(.001f,end.sqrMagnitude));
        return (v-end*u).sqrMagnitude<.88f*.88f;
    }
    void Evade(Vector3 walk){
        if(charges>0&&dash<=0){
            CaptureEntry();
            EndStroke();
            charges--;dash=.17f;inv=Max(inv,.21f);
            dashDir=walk==Vector3.zero?aim:walk;
            evade=Root(-1,me.p,dashDir);
            Emit(Signal.OnDash,evade);
            attack=hold=buffer=0;charging=false;queued=-1;
            foreach(var e in mob)if(e.wind>0&&e.wind<=EvadeWindow&&Threatens(e)){
                Emit(Signal.OnPerfectEvade,evade,e);slow=.3f;crit=true;charges++;break;
            }
            Play(0,1);
        }
    }
    void Simulate(float dt,Vector3 walk,bool primary){
        feedbackTime+=dt;
        float used=Min(freeze,dt);
        freeze-=used;dt-=used;
        slow-=dt;dt*=slow>0?.3f:1;
        if(dt<=.00001f||ended)return;
        while(dt>.00001f&&!ended){
            float h=Min(dt,1/90f);
            if(charging)hold+=h*ChargeSpeed;
            // Let held or buffered light attacks carry the previous pose into the next wind-up.
            if(attack>0&&move<2&&queued<0&&!charging&&(primary||buffer>0)
                &&pattern.duration-attack>=pattern.exit+.034f)Begin(combo);
            if(dash<=0&&attack<=0){
                if(queued>=0)Begin(queued);
                else if(!charging&&(primary||buffer>0))Begin(combo);
            }
            continuing=(primary||buffer>0)&&!charging&&queued<0;
            Tick(h,walk);dt-=h;
            if(freeze>0){freeze=Max(0,freeze-dt);break;}
        }
        // Preserve every integration step, submit only the final visible mesh.
        foreach(var spray in impacts)spray.Commit();
        me.rig.CommitMeshes();
        for(int j=0;j<echoCount;j++)shadows[j].body.CommitMeshes();
        trail?.Redraw();
    }
    void Tick(float dt,Vector3 walk){
        clock+=dt;elapsed+=dt;enemyGap-=dt;inv-=dt;buffer-=dt;comboWindow-=dt;
        if(comboWindow<=0)combo=0;
        if(charges<Capacity){regen+=dt;if(regen>=Recharge){charges++;regen=0;}}else regen=0;
        for(int i=impacts.Count-1;i>=0;i--)if(impacts[i].Advance(dt))impacts.RemoveAt(i);
        var origin=me.p;bool moving=dash>0;
        AnimateHero(dt,walk*Tempo);
        if(OnScroll)Aftermath.Step(0,me.p,elapsed,moving&&dash<=0);
        if(plum)Track(origin,me.p);
        if(campaign)Hazards(dt);
        if(bag.Active||campaign){
            if(moving)DashSegment(origin);
            if(me.p!=origin)Emit(Signal.OnMoveStep,null,null,(me.p-origin).magnitude);
            Drain(dt);
            MasterTick(dt);

        }
        for(int i=strokes.Count-1;i>=0;i--)if(strokes[i].Tick(dt))strokes.RemoveAt(i);
        if(!stationaryStudy)foreach(var e in mob)Enemy(e,dt);
        for(int i=marks.Count-1;i>=0;i--)if(marks[i].Tick(dt))marks.RemoveAt(i);
        ended=me.hp<=0||mob.TrueForAll(e=>e.death>.7f);
        CameraPose(dt);
    }
    void CameraPose(float dt){
        shake=MoveTowards(shake,0,dt*.85f);
        focus=Vector3.Lerp(focus,me.p*(campaign?.30f:.16f),1-Exp(-9*dt));
        kick*=Exp(-24*dt);flash*=Exp(-16*dt);
        float size=Max(9.05f/cam.aspect,mob.Count-kills>=4?5.93f:5.43f);
        if(Enhanced){
            framing=Lerp(framing,size,dt*2);
            chargeZoom=Lerp(chargeZoom,charging&&hold>.08f?.05f:0,1-Exp(-dt*(charging?6:40)));
            cam.orthographicSize=framing*(1-(shakeEnabled?Zoom()+chargeZoom:0));
        }else cam.orthographicSize=Lerp(cam.orthographicSize,size,dt*2)-(shakeEnabled?flash*.17f:0);
        cam.transform.position=focus-cam.transform.forward*24+
            (shakeEnabled?kick+Random.insideUnitSphere*shake:Vector3.zero);
        float height=Max(13.5f,cam.orthographicSize*cam.aspect*2/1.777f+1.15f);
        backdrop.position=cam.transform.forward*10;
        backdrop.localScale=new Vector3(height*1.777f,height,1);
    }
    void Draw(Fighter f,float dt,float run,float angle,float reach,float bend){
        f.step+=dt*Lerp(2.4f,12,run);
        f.hurt=Max(0,f.hurt-dt);
        f.rig.root.position=f.p;
        f.rig.root.rotation=Quaternion.LookRotation(f.dir);
        if(f.hurt>0&&f.reaction>=0){
            float u=SmoothStep(0,1,f.hurt/(f.reaction==2?.32f:.24f));
            float sway=f.reaction==0?19:f.reaction==1?-12:0;
            f.rig.root.rotation*=Quaternion.Euler(f.reaction==1?-12*u:0,sway*u,sway*u);
            if(f.reaction==1)f.rig.root.position+=Vector3.up*(.135f*Sin(PI*u));
        }
        if(Enhanced){
            float recoil=Clamp01(f.hurt/.32f);
            if(f.reaction>=2&&recoil>0){
                var axis=Vector3.Cross(Vector3.up,f.hitDir);
                f.rig.root.rotation=Quaternion.AngleAxis((f.reaction==2?22:38)*recoil,axis)*f.rig.root.rotation*
                    Quaternion.Euler(0,f.reaction==2?66*recoil:0,0);
            }
            f.squeeze=Max(0,f.squeeze-dt);
            float q=Sin(PI*f.squeeze/.085f);
            f.rig.root.localScale=Vector3.Scale(f.normalSize,new Vector3(1,1+.14f*q,1-.15f*q));
            if(f.flight!=null)f.rig.root.position+=Vector3.up*(.56f*Sin(PI*Clamp01(f.airborne/.41f)));
        }
        f.basePos=f.rig.root.position;
        f.jittered=false;
        f.rig.Pose(f.step,run,angle,reach,bend,Sin(clock*7+f.step*.27f),f.hurt*4);
        if(f.master!=null&&OnScroll)Aftermath.Step(1,f.p,elapsed,f.travel<=0&&run==1);
        if(campaign)f.shadow.Ground(f.p,f.basePos.y,Veiled(f)?.24f:1);else f.shadow.Move(f.p);
    }
    void Harm(Fighter e){
        if(inv>0||me.hp<=0)return;
        var hurt=Root(-1,me.p,e.dir);
        Emit(Signal.OnHurt,hurt,e);
        if(!hurt.paid){LoseInk(1);if(plum)cracks.Add(me.p);if(me.hp<=0)Rebirth();}
        else {inv=.9f;Play(3,0);return;}
        Emit(Signal.OnHurt,hurt,e,1);
        me.hurt=.23f;inv=.9f;shake=.11f;
        impacts.Add(new Impact(me.p+Vector3.up,e.dir,false,true));Play(1,3);
    }
    void Enemy(Fighter e,float dt){
        if(e.death>.72f)return;
        var contact=e.p+e.push*dt;
        var momentum=e.push;
        e.p=Bound(contact);
        bool thrown=e.flight!=null;
        e.push*=Exp(-(e.flight==null?10:3)*dt);
        if(thrown)Crash(e,dt);
        if(Enhanced&&contact!=e.p&&momentum.sqrMagnitude>30.25f&&elapsed-e.bouncedAt>.12f){
            e.bouncedAt=elapsed;
            e.push=.45f*Vector3.Reflect(momentum,(contact-e.p).normalized);
            freeze=Max(freeze,.02f);
            if(!thrown){
                var splat=Mark(.2f);
                for(int i=0;i<6;i++)splat.Dot(e.p+Rot(Unit(e.push),i*29-70)*(.12f+.07f*i),.062f-i*.006f,.68f);
                splat.Apply();
            }
        }
        if(e.hp<=0){
            e.death+=dt;
            if(Enhanced){
                if(e.death<=dt)e.deathScale=e.normalSize;
                e.rig.root.localScale=e.deathScale*(1-.69f*SmoothStep(0,1,InverseLerp(.08f,.44f,e.death)));
                float fly=SmoothStep(0,1,e.death/(e.heavyKill?.34f:.38f));
                float arc=e.heavyKill?(.62f*Sin(fly*PI)+.10f*(1-fly)):(.34f*Sin(fly*PI));
                e.rig.root.position=e.basePos=e.p+Vector3.up*arc;
                e.jittered=false;
                var tumble=e.heavyKill
                    ?Quaternion.Euler(-142*fly-48*e.death,26*fly,32*fly)
                    :Quaternion.Euler(-104*fly,18*fly,20*fly);
                e.rig.root.rotation=Quaternion.LookRotation(e.dir)*tumble;
                e.rig.Pose(e.step,0,72,.74f,.45f,0,1f);
                e.rig.Tint(Lit(e),SmoothStep(0,1,InverseLerp(.06f,.44f,e.death)));
            }else{
                float fall=SmoothStep(0,1,e.death/.44f);
                e.rig.root.position=e.basePos=e.p+Vector3.up*(.24f*Sin(fall*PI));
                e.rig.root.rotation=Quaternion.LookRotation(e.dir)*Quaternion.Euler(-86*fall,14*fall,15*fall);
                e.rig.Pose(e.step,0,63,.63f,.4f,0,.91f);
                if(bag.Active||campaign)e.rig.Tint(Lit(e),SmoothStep(0,1,e.death/.42f));else e.rig.Tint(.36f*Clamp01(1-e.death/.07f),SmoothStep(0,1,InverseLerp(.18f,.68f,e.death)));
            }
            if(campaign)e.shadow.Ground(e.p,e.basePos.y);else e.shadow.Move(e.p);
            if(e.death>.68f){e.rig.root.localScale=e.normalSize;e.rig.root.gameObject.SetActive(false);e.shadow.Move(Vector3.down*100);}
            return;
        }
        dt*=Wind*(e.chill>elapsed?.52f:1);
        e.rig.Tint(Enhanced?Lit(e):.26f*Clamp01((e.hurt-.185f)/.055f),Veiled(e)?.76f:0);
        if(e.master!=null){DuelTick(e,dt);return;}
        var lure=Lure(e);var v=(lure?.p??me.p)-e.p;float distance=v.magnitude,run=0,bend=0;
        e.wait-=dt;e.swipe=Max(0,e.swipe-dt);
        if(e.hurt>0){bend=.4f;}
        else if(e.travel>0){
            e.p=Bound(e.p+e.dir*Min(dt,e.travel)*17*Footing(e));e.travel-=dt;run=1;
            if((me.p-e.p).magnitude<.88f)Harm(e);
        }else if(e.wind>0){
            e.wind-=dt;
            float tension=Clamp01(1-e.wind/(e.fast?.63f:.56f));
            bend=.35f+.65f*tension;
            e.tell?.Tension(tension,e.wind<=.15f);
            if(e.wind<=0){
                e.CancelTell();e.swipe=.26f;e.wait=Lerp(affix==2?1.344f:1.4f,.95f,Aggression);
                if(lure!=null&&distance<2){lure.age=2;}else if(e.fast)e.travel=.24f;
                else if(Threatens(e))Harm(e);
                Mark(.22f).Arc(e.p+Vector3.up*.5f,e.dir,1.43f,-65,65,.14f);
            }
        }else{
            e.dir=Unit(v);
            if(distance<(e.fast?3.9f:1.58f)&&enemyGap<=0&&e.wait<=0){
                e.wind=(e.fast?.63f:.56f)*(1-.23f*Aggression);enemyGap=Lerp(.48f,.28f,Aggression);
                e.tell=new Brush(-1);
                if(Enhanced)e.tell.Foreground();
                e.tell.Warn(e.p,e.dir,e.fast);
            }else{
                var d=e.fast&&e.wait>.54f?Rot(e.dir,124):distance>1.14f?e.dir:Rot(e.dir,93);
                foreach(var o in mob)if(o!=e&&o.hp>0&&(o.p-e.p).magnitude<1.13f)d+=Unit(e.p-o.p)*1.1f;
                e.p=Bound(e.p+d.normalized*dt*(e.fast?2.28f:1.55f)*Footing(e)*(1+.25f*Aggression));run=1;
            }
        }
        Draw(e,dt,run,e.wind>0?Lerp(32,-102,bend):e.swipe>0?SmoothStep(76,32,1-e.swipe/.26f):32,e.wind>0?.7f:e.swipe>0?1:.13f,bend);
    }
}
