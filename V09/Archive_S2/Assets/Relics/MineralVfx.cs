using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class Court {
    static readonly Color[] palette={
        new(.02f,.02f,.03f),new(.72f,.14f,.09f),new(.78f,.54f,.16f),
        new(.11f,.34f,.58f),new(.13f,.49f,.41f),new(.66f,.16f,.34f)
    };
    Color Dye(int id)=>palette[(int)RelicCatalog.All[id].mineral].linear;
    float Density(Cast a)=>a.depth>=2||a.id>=21||bag[24]>0?.85f:.55f;
    int frame=-1,quota;
    readonly HashSet<(int,int,int)> cells=new();
    bool Budget(int kind,Vector3 p){
        if(frame!=Time.frameCount){frame=Time.frameCount;quota=9;cells.Clear();}
        if(quota<=0||!cells.Add((kind,RoundToInt(p.x*1.5f),RoundToInt(p.z*1.5f))))return false;
        quota--;return true;
    }
    void Splash(Cast a,Vector3 p){
        if(!Budget(-1,p)||impacts.Count>=30)return;
        impacts.Add(new Impact(p+Vector3.up*.63f,a.d,Density(a)>.8f,false,dye:Dye(a.pigment>0?a.pigment:a.id),density:Density(a)));
    }
    void Accent(int id,Vector3 p,Vector3 d){
        var a=new Cast{id=id,d=d,p=p,shape=Shape.Sweep};Splash(a,p);ArcFx(a,1.78f);
    }
    void ArcFx(Cast a,float radius){
        if(!Budget(1,a.p)||strokes.Count>=24)return;
        bool full=a.shape==Shape.Sweep||a.k==2||a.shape==Shape.Field;
        var s=new Stroke(full?.24f:.19f,.29f);s.Mineral(Dye(a.pigment>0?a.pigment:a.id),Density(a));strokes.Add(s);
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
            if(!Budget(2,a.p)||strokes.Count>=24)return;
            var s=a.ribbon=new Stroke(a.shape==Shape.Seek?.16f:.29f,.42f);
            s.Mineral(Dye(a.pigment>0?a.pigment:a.id),Density(a));strokes.Add(s);
            for(int i=0;i<=42;i++){
                float u=i/42f;
                s.Add(Vector3.forward*(u-1)+Vector3.right*(.13f*Sin(u*PI))+Vector3.up*(.7f+.14f*u),u);
            }
            s.sealedEnd=true;
        }
        if(a.age<.41f)a.ribbon.Project(tip,a.d,len);
    }
    // Folded wings, shards and breathing rings share one transparent draw.
    Mesh paperMesh;
    readonly List<Vector3> verts=new(4096);
    readonly List<int> triangles=new(4096);
    readonly List<Color> colors=new(4096);
    readonly List<(Vector3 p,float t)> shards=new();
    void Shards(Cast a){if(shards.Count<18)shards.Add((a.p,elapsed));}
    void ClearPaint(){shards.Clear();paperMesh?.Clear();frame=-1;}
    void Tri(Vector3 a,Vector3 b,Vector3 c,Color dye){
        int n=verts.Count;
        verts.Add(a);verts.Add(b);verts.Add(c);colors.Add(dye);colors.Add(dye);colors.Add(dye);
        triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
    }
    void Ring(Cast a){
        float t=a.due-elapsed;
        if(a.shape==Shape.Field&&t>0)return;
        var c=Dye(a.pigment>0?a.pigment:a.id);var p=a.p+Vector3.up*.025f;
        float q=a.shape==Shape.Field?1-Repeat(a.age,.35f)/.35f:Clamp01(1-t/.28f);
        for(int j=0;j<(a.shape==Shape.Field?1:2);j++){
            var x=p;var y=p;
            for(int i=0;i<=88;i++){
                float u=i*PI/44+j*PI+a.age*.75f;
                var v=P(Cos(u),Sin(u));
                float r=a.width*(1-j*.096f+.011f*Sin(13*u));
                float f=Sin(i*PI/88);
                var b=p+v*r;var h=b-v*(.026f+(.08f+.04f*Sin(8*u))*f*f*(1-j*.65f));
                c.a=(.52f+.43f*q)*f*(j==1?.24f:1);
                if(i>0){Tri(x,b,h,c);Tri(x,h,y,c);}
                x=b;y=h;
            }
        }
    }
    void Wing(Cast a){
        float phase=a.age*32+a.attackId*2.4f;
        var side=Rot(a.d,90);
        var p=a.p+Vector3.up*(.86f+.16f*Sin(phase))+side*(.59f*Sin(phase*.36f)*Clamp01(a.age*9));
        for(int i=-1;i<=1;i+=2){
            var v=p+side*i*(.32f+.135f*Cos(phase))+Vector3.up*(.16f*Sin(phase));
            Tri(p-a.d*.18f,p+a.d*.16f,v+a.d*.24f,Dye(i<0?2:23));
            Tri(p,p-a.d*.22f,v-a.d*.16f,Dye(23)*.72f);
        }
        var c=Dye(23);c.a=.58f;
        Tri(p+side*.023f,p-side*.023f,p-a.d*.92f+side*.12f,c);
    }
    void PaintRelics(float dt){
        if(!paperMesh){
            var o=new GameObject("矿彩 · 纸蝶与阵纹");
            paperMesh=o.AddComponent<MeshFilter>().mesh;paperMesh.MarkDynamic();
            var m=new Material(Resources.Load<Shader>("Ink")){renderQueue=2994};m.SetFloat("_Mask",32);
            o.AddComponent<MeshRenderer>().sharedMaterial=m;
        }
        verts.Clear();triangles.Clear();colors.Clear();
        int wings=0,rings=0;
        foreach(var a in pending){
            if(a.shape==Shape.Butterfly&&a.age>0&&wings++<24)Wing(a);
            if(kills<mob.Count&&(a.shape==Shape.Field||a.shape==Shape.Sweep&&a.due>elapsed)&&rings++<6)Ring(a);
        }
        for(int i=shards.Count-1;i>=0;i--){
            var s=shards[i];float t=(elapsed-s.t)/.38f;
            if(t>=1){shards.RemoveAt(i);continue;}
            for(int j=0;j<8;j++){
                var v=Rot(Vector3.right,j*137);
                var p=s.p+v*(.18f+1.12f*t)+Vector3.up*(.7f+1.4f*t-2*t*t);
                var c=Dye(j%2==0?2:23);c.a=1-t;
                Tri(p,p+v*.2f,p+Rot(v,86)*.085f,c);
            }
        }
        Decorate();
        paperMesh.Clear();paperMesh.SetVertices(verts);paperMesh.SetColors(colors);paperMesh.SetTriangles(triangles,0);
    }
    void FadePaint(float dt){
        paperMesh?.Clear();
        for(int i=impacts.Count-1;i>=0;i--)if(impacts[i].Tick(dt))impacts.RemoveAt(i);
        for(int i=strokes.Count-1;i>=0;i--)if(strokes[i].sealedEnd&&strokes[i].Tick(dt))strokes.RemoveAt(i);
    }
}
