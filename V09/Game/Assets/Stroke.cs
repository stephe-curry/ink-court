using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

// Each cross section follows the projected tip as the animation advances.
public sealed class Stroke {
    readonly Vector3[] path=new Vector3[160];
    readonly float[] progress=new float[160];
    readonly Mesh mesh=new Mesh();
    readonly GameObject obj=new GameObject("Brush | laid ink");
    static Shader inkShader;
    readonly Material mat;
    readonly List<Vector3> points=new(194);
    readonly List<Vector2> uv=new(194);
    readonly List<int> tris=new(576);
    float width,life,seed;bool vertical;
    int cut;
    static readonly Stack<Stroke> dry=new();
    bool pooled;
    public static Stroke Rent(float width,float life,int cut=-1){
        var s=dry.Count==0?new Stroke(width,life,cut):dry.Pop();
        if(s.pooled){
            s.width=width;s.life=life;s.cut=cut;s.age=0;s.count=0;s.sealedEnd=false;
            s.seed=Random.Range(.5f,90f);
            s.mat.SetFloat("_Seed",s.seed);s.mat.SetFloat("_Cut",cut);s.mat.SetFloat("_Fade",0);
            s.mat.SetFloat("_Mask",32);s.mat.SetFloat("_Impasto",.15f);
            s.mat.SetVector("_Mineral",Vector4.zero);s.mat.SetFloat("_MineralWeight",0);
            s.obj.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            s.obj.transform.localScale=Vector3.one;s.obj.SetActive(true);
        }
        s.mat.renderQueue=2996;s.mat.SetFloat("_Mask",32);s.pooled=true;
        return s;
    }
    public static void Warm(){
        var loaded=new Stroke[48];
        for(int j=0;j<loaded.Length;j++)loaded[j]=Rent(.34f,.32f);
        foreach(var s in loaded)s.Dispose();
    }
    public static void ClearCache(){
        while(dry.Count>0)dry.Pop().Release();
    }
    int count;
    float age;
    public bool sealedEnd;
    public Stroke(float width,float life,int cut=-1){
        this.cut=cut;
        this.width=width;this.life=life;
        mesh.MarkDynamic();
        if(!inkShader)inkShader=Resources.Load<Shader>("Stroke");
        mat=new Material(inkShader);
        seed=Random.Range(.5f,90f);mat.SetFloat("_Seed",seed);mat.SetFloat("_Cut",cut);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    public float Relief=>mat.GetFloat("_Impasto");
    public void Mineral(Color color,float density){
        mat.SetFloat("_Impasto",.95f);mat.renderQueue=2996;mat.SetFloat("_Mask",32);
        mat.SetVector("_Mineral",color);mat.SetFloat("_MineralWeight",density);
    }
    public void Hide()=>obj.SetActive(false);
    int lastQueue=-1;
    float lastDensity=-1,lastOpacity=-1;
    Color lastPigment;
    public void Reserve(float span,Color color,float tint,float opacity,int queue,bool screen){
        if(!obj.activeSelf)obj.SetActive(true);
        width=span;count=0;vertical=screen;
        // Reserve is only used by reusable, continuously drawn brush meshes.
        if(lastQueue<0){mat.SetFloat("_Mask",32);mat.SetFloat("_Impasto",.95f);}
        if(lastQueue!=queue){
            mat.SetFloat("_Warning",queue>=3008?1:0);
            mat.renderQueue=lastQueue=queue;
        }
        if(lastPigment!=color)mat.SetVector("_Mineral",lastPigment=color);
        if(lastDensity!=tint)mat.SetFloat("_MineralWeight",lastDensity=tint);
        if(lastOpacity!=opacity)mat.SetFloat("_Opacity",lastOpacity=opacity);
    }
    public void Project(Vector3 tip,Vector3 direction,float length){
        obj.transform.SetPositionAndRotation(tip,Quaternion.LookRotation(direction));
        obj.transform.localScale=new Vector3(1,1,length);
    }
    public void Add(Vector3 point,float phase){
        if(count>=path.Length||sealedEnd)return;
        if(count>0&&(path[count-1]-point).sqrMagnitude<.0001f)return;
        progress[count]=phase;
        path[count++]=point;
    }
    public void Redraw(){
        if(count<2){mesh.Clear();return;}
        points.Clear();uv.Clear();tris.Clear();
        for(int i=0;i<count;i++){
            // Texture stays pinned to deposited ink as the tip advances.
            float u=progress[i];
            Vector3 tangent=path[Min(count-1,i+1)]-path[Max(0,i-1)];
            Vector3 across=vertical?Vector3.right:Vector3.Cross(Vector3.up,tangent).normalized;
            float pressure=Pow(Max(0,Sin(PI*u)),.68f)*(1.65f-1.24f*u);
            // A fine lateral slash, an expanding upstroke and a loaded circle.
            if(cut==0)pressure*=.46f+.32f*u;
            if(cut==1)pressure*=.50f+2.24f*u;
            if(cut==2)pressure*=.94f+.24f*Sin(PI*3*u);
            float tip=SmoothStep(0,1,(progress[count-1]-u)/.19f);
            float pulse=1+.13f*Sin(19*u+seed)+.08f*Sin(39*u+seed*.4f);
            Vector3 span=across*width*(.018f+pressure*tip*pulse)*1.17f;
            points.Add(path[i]-span);points.Add(path[i]+span);
            uv.Add(new Vector2(u,0));uv.Add(new Vector2(u,1));
            int n=2*i;
            if(i>0){tris.Add(n-2);tris.Add(n);tris.Add(n-1);tris.Add(n-1);tris.Add(n);tris.Add(n+1);}
        }
        bool sameSize=mesh.vertexCount==points.Count;
        if(!sameSize)mesh.Clear();
        mesh.SetVertices(points);mesh.SetUVs(0,uv);
        if(!sameSize)mesh.SetTriangles(tris,0);
        else mesh.RecalculateBounds();
    }
    public bool Tick(float dt){
        if(!sealedEnd)return false;
        if(age==0)Redraw();
        age+=dt;
        if(age>=life){Dispose();return true;}
        mat.SetFloat("_Fade",age/life);
        return false;
    }
    public void Dispose(){
        if(!pooled||dry.Count>=56){Release();return;}
        Hide();mesh.Clear();dry.Push(this);
    }
    void Release(){Object.Destroy(mesh);Object.Destroy(mat);Object.Destroy(obj);}
}
