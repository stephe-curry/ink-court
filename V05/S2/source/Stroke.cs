using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

// Each cross section follows the projected tip as the animation advances.
public sealed class Stroke {
    readonly Vector3[] path=new Vector3[160];
    readonly float[] progress=new float[160];
    readonly Mesh mesh=new Mesh();
    readonly GameObject obj=new GameObject("Brush | laid ink");
    readonly Material mat;
    readonly List<Vector3> points=new(194);
    readonly List<Vector2> uv=new(194);
    readonly List<int> tris=new(576);
    readonly float width,life,seed;
    int count;
    float age;
    public bool sealedEnd;
    public Stroke(float width,float life){
        this.width=width;this.life=life;
        mesh.MarkDynamic();
        mat=new Material(Resources.Load<Shader>("Stroke"));
        seed=Random.Range(.5f,90f);mat.SetFloat("_Seed",seed);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    public void Add(Vector3 point,float phase){
        if(count>=path.Length||sealedEnd)return;
        if(count>0&&(path[count-1]-point).sqrMagnitude<.0001f)return;
        progress[count]=phase;
        path[count++]=point;
    }
    public void Redraw(){
        if(count<2)return;
        points.Clear();uv.Clear();tris.Clear();
        for(int i=0;i<count;i++){
            // Texture stays pinned to deposited ink as the tip advances.
            float u=progress[i];
            Vector3 tangent=path[Min(count-1,i+1)]-path[Max(0,i-1)];
            Vector3 across=Vector3.Cross(Vector3.up,tangent).normalized;
            float pressure=Pow(Max(0,Sin(PI*u)),.68f)*(1.65f-1.24f*u);
            float tip=SmoothStep(0,1,(progress[count-1]-u)/.19f);
            float pulse=1+.13f*Sin(19*u+seed)+.08f*Sin(39*u+seed*.4f);
            Vector3 span=across*width*(.018f+pressure*tip*pulse)*1.33f;
            points.Add(path[i]-span);points.Add(path[i]+span);
            uv.Add(new Vector2(u,0));uv.Add(new Vector2(u,1));
            int n=2*i;
            if(i>0){tris.Add(n-2);tris.Add(n);tris.Add(n-1);tris.Add(n-1);tris.Add(n);tris.Add(n+1);}
        }
        mesh.Clear();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
    }
    public bool Tick(float dt){
        if(!sealedEnd){Redraw();return false;}
        if(age==0)Redraw();
        age+=dt;
        if(age>=life){Dispose();return true;}
        mat.SetFloat("_Fade",age/life);
        return false;
    }
    public void Dispose(){Object.Destroy(mesh);Object.Destroy(mat);Object.Destroy(obj);}
}
