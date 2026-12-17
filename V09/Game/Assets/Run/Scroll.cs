using UnityEngine;
using static UnityEngine.Mathf;

public partial class Court {
    [System.Serializable] class Tile {public string name; public int width;}
    [System.Serializable] class Stop {public int room; public float scrollPx,duration;public string realm,transition;}
    [System.Serializable] class Panorama {
        public int totalWidth,height,viewportWidth;
        public float[] paperLinear;
        public float combatMist=.9f;
        public Tile[] tiles;
        public Stop[] stops;
    }
    Panorama scroll;
    Transform strip;
    Material[] panels;
    Color oldPaper=new(.93367f,.82121f,.75235f),newPaper;
    float scrollPx,travelStart,travelTime,duration,veil,chargeZoom;
    string passage;
    Stop Station(int n)=>scroll.stops[Max(0,n-1)%scroll.stops.Length];
    bool OnScroll=>campaign&&!review&&!plum&&!stress;
    bool sailing=>page==Page.Travel&&passage=="ferry";
    bool filmTravel,warming;
    void LoadScroll(){
        if(strip)return;
        scroll=JsonUtility.FromJson<Panorama>(Resources.Load<TextAsset>("Scroll/scroll_manifest").text);
        var c=scroll.paperLinear;newPaper=new Color(c[0],c[1],c[2]);
        strip=new GameObject("Handscroll").transform;
        strip.SetParent(backdrop,false);
        panels=new Material[scroll.tiles.Length];
        int offset=0;
        for(int i=0;i<panels.Length;i++){
            var tile=scroll.tiles[i];
            var tex=Resources.Load<Texture2D>("Scroll/"+tile.name);
            if(!tex||tex.width!=tile.width||tex.height!=scroll.height)throw new System.Exception("Invalid scroll tile "+tile.name);
            var obj=new GameObject(tile.name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(strip,false);
            obj.transform.localScale=new Vector3(tile.width,scroll.height,1);
            obj.transform.localPosition=Vector3.right*(offset+.5f*tile.width);
            obj.GetComponent<MeshFilter>().sharedMesh=leafMesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=panels[i]=new Material(Resources.Load<Shader>("Backdrop")){mainTexture=tex};
            offset+=tile.width;
        }
        if(offset!=scroll.totalWidth||scroll.stops.Length==0)throw new System.Exception("Invalid scroll extent");
        strip.gameObject.SetActive(false);
    }
    void PaperMode(bool active){
        Shader.SetGlobalColor("_PaperColor",active?newPaper:oldPaper);
        Shader.SetGlobalFloat("_ScrollActive",active?1:0);
        Shader.SetGlobalFloat("_CombatMist",active?veil:0);
        cam.backgroundColor=active?newPaper.gamma:new Color(.95f,.92f,.88f);
        backdrop.GetComponent<Renderer>().enabled=!active;
        if(strip)strip.gameObject.SetActive(active);
    }
    void ScrollPose(){
        if(strip.gameObject.activeSelf!=OnScroll){
            PaperMode(OnScroll);
            if(!OnScroll)CameraPose(0);
        }
        if(!OnScroll)return;
        var tr=cam.transform;
        float height=2*cam.orthographicSize;
        float unit=Max((height+1.18f)/scroll.height,(height*cam.aspect+1.46f)/scroll.viewportWidth);
        backdrop.localScale=Vector3.one;
        backdrop.position=tr.position+tr.forward*34-focus*.18f;
        strip.localScale=new Vector3(unit,unit,1);
        strip.localPosition=Vector3.left*((scrollPx+scroll.viewportWidth*.5f)*unit);
        float target=page==Page.Fight&&quiet<0?1:0;
        veil=MoveTowards(veil,target,Time.unscaledDeltaTime/.6f);
        Shader.SetGlobalFloat("_CombatMist",SmoothStep(0,Clamp(scroll.combatMist,.84f,.92f),veil));
    }
    void BeginTravel(){
        var stop=Station(room);
        bool rewind=room==1&&loop>0;
        passage=rewind?"roll":stop.transition;
        travelStart=scrollPx;
        duration=rewind?.9f:stop.duration;
        travelTime=0;
        if(!OnScroll||(Auto||warming)&&!filmTravel||duration<=0||passage=="none"){
            scrollPx=stop.scrollPx;StartBattle();return;
        }
        Wave(0);Show(Page.Travel);AdvanceTravel(0,false);
    }
    void AdvanceTravel(float dt,bool skip){
        travelTime=skip?duration:Min(duration,travelTime+dt);
        float u=travelTime/duration;
        clock+=dt;
        scrollPx=SmoothStep(travelStart,Station(room).scrollPx,u);
        float y=0,x=0,z=0;
        if(sailing){
            float board=Clamp01(u/.16f),land=Clamp01((u-.84f)/.16f);
            float sail=SmoothStep(0,1,(u-.16f)/.68f);
            float bob=.047f*Sin(u*22);
            var boat=P(Lerp(-4.4f,3.1f,sail)-.42f*(1-board),-3.59f)+Vector3.up*bob;
            x=boat.x+.86f+Lerp(-2.7f,0,board)+1.92f*land;
            z=boat.z*Lerp(.53f,1,board)*Lerp(1,.32f,land);
            y=1.55f*Sin(PI*(board+land))+(.16f+bob)*board*(1-land);
            Aftermath.Boat(boat,u,1-SmoothStep(0,1,land));
        }else if(passage=="leap"){
            x=Lerp(-5,5,u);y=2.67f*Sin(PI*u);
            Aftermath.Leap(P(x,0)+Vector3.up*y,u);
        }
        me.p=P(x,z);me.dir=aim=Vector3.right;visualYaw=90;
        me.rig.root.SetPositionAndRotation(me.p+Vector3.up*y,Quaternion.LookRotation(aim));
        me.rig.Hero(clock,clock,Vector3.zero,38,-.25f,.2f,0,.15f+.15f*Sin(u*PI),-12,0,10,.35f);
        me.rig.Flutter(dt,clock,.7f);me.rig.CommitMeshes();me.rig.Tint(0);
        me.shadow.Ground(me.p,y);
        CameraPose(dt);
        if(u>=1){
            me.p=Bound(me.p);me.rig.root.position=me.p;me.shadow.Ground(me.p,0);
            Aftermath.Clear();StartBattle();
        }
    }
    void TravelUI(float m){
        Roller(28+4*Sin(travelTime*7));
        var stop=Station(room);
        if(stop.realm==Station(room==1?8:room-1).realm)return;
        var c=inkUI;c.a=SmoothStep(0,1,Min(travelTime,Min(duration,1.8f)-travelTime)/.32f);
        Word(m,84,stop.realm,23,c);
    }
    void ColdSpark(){
        var mark=Mark(.16f);
        var center=me.rig.edge.position-cam.transform.forward*2;
        var axis=cam.transform.right+.28f*cam.transform.up;
        for(int i=0;i<2;i++){
            var across=Vector3.Cross(axis,cam.transform.forward);
            for(int layer=0;layer<2;layer++)for(int j=-9;j<=9;j++){
                float u=j/9f;
                var p=center+axis*u*(i==0?.86f:.58f);
                var w=across*(layer==0?.095f:.058f)*Pow(1-Abs(u),2);
                mark.Pair(p-w,p+w,layer==0?new Color(.10f,.21f,.24f,.56f):Color.white,j==-9);
            }
            axis=across;
        }
        mark.Apply();
        EmitClip(breathFx,.56f);
    }
}
