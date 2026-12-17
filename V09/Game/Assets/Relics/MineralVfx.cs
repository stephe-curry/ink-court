using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class Court {
    static readonly Color[] palette={
        new(.02f,.02f,.03f),new(.86f,.165f,.102f),new(.91f,.651f,.212f),
        new(.353f,.651f,.812f),new(.13f,.49f,.41f),new(.43f,.22f,.23f)
    };
    Color Dye(int id)=>id<0?new Color(1,.93f,.76f):palette[id==0?0:(int)RelicCatalog.All[id].mineral].linear;
    float Density(Cast a)=>a.depth>=2||a.id>=21||bag[24]>0?.85f:.55f;
    int frame=-1,quota;
    readonly HashSet<(int,int,int)> cells=new();
    bool Budget(int kind,Vector3 p){
        if(frame!=Time.frameCount){frame=Time.frameCount;quota=18;cells.Clear();}
        if(quota<=0||!cells.Add((kind,RoundToInt(p.x*1.5f),RoundToInt(p.z*1.5f))))return false;
        quota--;return true;
    }
    void Splash(Cast a,Vector3 p){
        if(!Budget(-1,p)||impacts.Count>=52)return;
        impacts.Add(Impact.Acquire(p+Vector3.up*.63f,a.d,Density(a)>.8f,false,dye:Dye(a.pigment>0?a.pigment:a.id),density:Density(a)));
    }
    void Accent(int id,Vector3 p,Vector3 d){
        var a=new Cast{id=id,d=d,p=p,shape=Shape.Sweep};Splash(a,p);ArcFx(a,1.78f);
    }
    void ArcFx(Cast a,float radius){
        if(!Budget(1,a.p)||strokes.Count>=48)return;
        bool full=a.shape==Shape.Sweep||a.k==2||a.shape==Shape.Field;
        var s=Stroke.Rent(full?.24f:.19f,.29f);s.Mineral(Dye(a.pigment>0?a.pigment:a.id),Density(a));strokes.Add(s);
        float angle=full?171:96;
        for(int i=0;i<=56;i++){
            float u=i/56f;
            var dir=Rot(a.d,angle*(1-2*u)+a.age*145);
            s.Add(a.p+dir*(radius*(.84f+.12f*u))+Vector3.up*(.24f+.22f*Sin(5*u)),u);
        }
        s.sealedEnd=true;
    }
    void Flight(Cast a,Vector3 tip,float len){
        if(a.ribbon==null){
            if(!Budget(2,a.p)||strokes.Count>=48)return;
            var s=a.ribbon=Stroke.Rent(a.shape==Shape.Seek?.16f:.29f,.42f);
            s.Mineral(Dye(a.pigment>0?a.pigment:a.id),Density(a));strokes.Add(s);
            for(int i=0;i<=42;i++){
                float u=i/42f;
                s.Add(Vector3.forward*(u-1)+Vector3.right*(.13f*Sin(u*PI))+Vector3.up*(.7f+.14f*u),u);
            }
            s.sealedEnd=true;
        }
        if(a.age<.41f)a.ribbon.Project(tip,a.d,len);
    }
    // LateUpdate submits paint once per rendered frame, even during hit stop.
    readonly List<Stroke> wet=new();
    int usedBrushes;
    readonly List<(Vector3 p,float t)> shards=new();
    void Shards(Cast a){
        if(shards.Count<16)shards.Add((a.p,elapsed));
        Splash(a,a.p);
    }
    void ClearPaint(){flockAt=-10;zoomAt=-10;impactAt=-10;shards.Clear();aftermath?.Clear();frame=-1;HideBrushes(0);}
    void HideBrushes(int first){
        for(int j=first;j<usedBrushes;j++)wet[j].Hide();
        usedBrushes=first;
    }
    Stroke Ink(float width,int id,float weight,float alpha,int queue=2995,bool vertical=false){
        if(usedBrushes==wet.Count)wet.Add(new Stroke(width,1));
        var s=wet[usedBrushes++];
        s.Reserve(width,Dye(id),weight,alpha,queue,vertical);
        return s;
    }
    void Halo(Vector3 p,float radius,int dye,float width,float opacity,float angle=0,int queue=2995){
        for(int layer=0;layer<2;layer++){
            var s=Ink(width*(layer==0?1:.64f),dye,.92f,opacity*(layer==0?1:.79f),queue);
            for(int j=0;j<=68;j++){
                float u=j/68f,theta=u*298+angle+layer*180;
                float r=radius*(.995f+.009f*Sin(theta*.102f)+.011f*Sin(theta*.038f+layer));
                s.Add(p+Rot(Vector3.right,theta)*r,u);
            }
            s.Redraw();
        }
    }
    void Wisp(Vector3 a,Vector3 b,float width,int dye,float alpha,float bend,int queue=2995){
        var s=Ink(width,dye,.9f,alpha,queue);
        var side=Vector3.Cross(b-a,Vector3.up).normalized;
        int steps=(b-a).sqrMagnitude switch {<.64f=>9,<4f=>15,_=>32};
        for(int i=0;i<=steps;i++){
            float u=(float)i/steps;
            s.Add(Vector3.Lerp(a,b,u)+side*(Sin(PI*u)*bend+.016f*Sin(14*u)),u);
        }
        s.Redraw();
    }
    void FloorInk(Vector3 p,float size){
        Wisp(p-Vector3.right*(size*.5f),p+Vector3.right*size,.14f*size,1,.19f,.06f);
    }
    void Wing(Cast a){
        float phase=a.age*32+a.attackId*2.4f;
        var side=Rot(a.d,90);
        var p=a.p+Vector3.up*(.86f+.16f*Sin(phase))+side*(.59f*Sin(phase*.36f)*Clamp01(a.age*9));
        for(int i=-1;i<=1;i+=2){
            var v=Rot(a.d,i*(41+23*Sin(phase)));
            Wisp(p-a.d*.12f,p+v*.51f,.18f,23,.96f,i*.07f);
            Wisp(p,p+Rot(v,37*i)*.32f,.107f,1,.72f,-i*.064f);
        }
        Wisp(p,p-a.d*1.46f-side*.16f,.062f,23,.86f,.16f*Sin(phase));
    }
    void LateUpdate(){
        if(review||plum||me==null)return;
        ScrollPose();Ambience();
        if(OnScroll)Aftermath.Landscape(focus,Time.unscaledTime,room);
        if(OnScroll&&page!=Page.Fight)Aftermath.Render(elapsed,cam,feedbackTime);
        FlashFrame();
        ApplyHitstopJitter();
        int old=usedBrushes;usedBrushes=0;
        if((campaign&&page==Page.Fight||!campaign&&bag.Active&&!ended)){
            Decorate();DrawMastery();aftermath?.Render(elapsed,cam,feedbackTime);
            int wings=0,rings=0,flowers=0;
            foreach(var a in pending){
                if(a.shape==Shape.Butterfly&&a.age>0&&wings++<16)Wing(a);
                if(a.shape==Shape.Field&&a.age>0&&kills<mob.Count&&rings++<5)
                    Halo(a.p,a.width,22,.102f,.45f+.36f*(1-Repeat(a.age,.35f)/.35f),a.age*35);
                if(a.shape==Shape.Sweep&&a.due>elapsed&&rings++<6)
                    Halo(a.p,a.width,a.id,.086f,.62f,elapsed*90);
                if(a.shape==Shape.Lotus&&a.age>0&&flowers++<14){
                    float open=SmoothStep(.05f,1,a.age/.18f);
                    Illustrate("prop_lotus",a.p+Vector3.up*.05f,1.21f*open,1.18f*open,7*Sin(a.p.z),1,true);
                    Halo(a.p,.72f*open,31,.08f,.42f,elapsed*24);
                }
                if(a.shape==Shape.Decoy&&a.age>0){
                    Wisp(a.p+P(.14f,.4f)+Vector3.up*1.75f,a.p+P(-.36f,-.15f),.6f,1,.64f,.19f);
                    Wisp(a.p+Vector3.up*1.4f-Vector3.right*.61f,a.p+Vector3.up*1.4f+Vector3.right*.57f,.2f,26,.8f,.14f);
                }
            }
            for(int i=shards.Count-1;i>=0;i--){
                var drop=shards[i];float t=(elapsed-drop.t)/.36f;
                if(t>=1){shards.RemoveAt(i);continue;}
                if(i>5)continue;
                for(int j=0;j<4;j++){
                    var v=Rot(Vector3.right,j*137);
                    var p=drop.p+v*(.18f+1.12f*t)+Vector3.up*(.7f+1.4f*t-2*t*t);
                    Wisp(p,p+v*.29f,.078f,j%2==0?2:23,1-t,.042f);
                }
            }
        }
        for(int j=usedBrushes;j<old;j++)wet[j].Hide();
    }
    void FadePaint(float dt){
        HideBrushes(0);
        for(int i=impacts.Count-1;i>=0;i--)if(impacts[i].Tick(dt))impacts.RemoveAt(i);
        for(int i=strokes.Count-1;i>=0;i--)if(strokes[i].sealedEnd&&strokes[i].Tick(dt))strokes.RemoveAt(i);
    }
}
