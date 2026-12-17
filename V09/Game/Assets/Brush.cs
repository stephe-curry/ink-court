using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
// One stroke shares a centreline across the wet body and the dry bristles.
public class Brush {
    readonly List<Vector3> points=new();
    readonly List<int> indices=new();
    readonly List<Color> colors=new();
    readonly Mesh mesh;
    readonly GameObject obj;
    static Shader inkShader;
    readonly Material material;
    readonly float life;
    float age;
    static readonly Color ink=new(.012f,.009f,.014f,1);
    public Brush(float duration){
        life=duration;
        obj=new GameObject("Trace");
        mesh=obj.AddComponent<MeshFilter>().mesh;
        if(!inkShader)inkShader=Resources.Load<Shader>("Ink");
        material=obj.AddComponent<MeshRenderer>().material=new Material(inkShader);
    }
    public void Pair(Vector3 a,Vector3 b,Color c,bool start){
        int i=points.Count;
        if(!start){
            indices.Add(i-2);indices.Add(i-1);indices.Add(i);
            indices.Add(i);indices.Add(i-1);indices.Add(i+1);
        }
        points.Add(a);points.Add(b); colors.Add(c);colors.Add(c);
    }
    public void Foreground(){
        material.renderQueue=3010;
        material.SetFloat("_Mask",32);
    }
    public void AsShadow(){
        material.SetFloat("_Shadow",1);
    }
    public void Ground(Vector3 p,float altitude,float visibility=1){
        Move(p);
        float t=Clamp01((altitude-.02f)/2);
        obj.transform.localScale=Vector3.one*(1-.53f*t);
        material.SetFloat("_Opacity",visibility*(1-.86f*t));
    }
    public void Warn(Vector3 p,Vector3 dir,bool fast,float length=4.08f,float radius=1.92f,float angle=70,float width=.88f){
        Vector3 side=Vector3.Cross(Vector3.up,dir);
        var edge=new Color(.48f,.034f,.012f,.92f);
        var wash=new Color(.42f,.025f,.008f,.114f);
        p+=Vector3.up*.024f;
        if(fast){
            // Rounded end of the rush and two tapered rails.
            for(int i=0;i<=32;i++){
                float t=i/32f;
                var c=p+dir*(length*t);
                Pair(c-side*width,c+side*width,wash,i==0);
            }
            for(int k=-1;k<=1;k+=2){
                for(int i=0;i<=32;i++){
                    float t=i/32f;
                    var c=p+dir*(length*t)+side*(k*width);
                    Pair(c,c-side*k*(.012f+.055f*Sin(t*PI)),edge,i==0);
                }
            }
            p+=dir*length;
        }
        float r=fast?width:radius;
        for(int layer=0;layer<2;layer++)for(int i=0;i<=48;i++){
            float t=i/48f;
            Vector3 d=Quaternion.AngleAxis((2*t-1)*(fast?90:angle),Vector3.up)*dir;
            float w=.014f+.081f*Sin(t*PI)*(.87f+.13f*Sin(25*t));
            Pair(layer==0?p:p+d*(r-w),p+d*r,layer==0?wash:edge,i==0);
        }
        Apply();Tension(0,false);
    }
    public void Tension(float t,bool urgent){
        material.SetFloat("_Opacity",urgent?1:.27f+.42f*t);
    }
    public void Arc(Vector3 origin,Vector3 dir,float radius,float from,float to,float width,float alpha=1){
        int strands=width>.09f?25:1;
        for(int b=0;b<strands;b++){
            float off=b==0?0:Random.Range(-1.35f,1.35f)*width;
            float phase=Random.value*6;
            for(int i=0;i<=46;i++){
                float t=i/46f,f=Max(0,Sin(t*PI)),w=width*(b==0?.53f:.086f)*f;
                Vector3 d=Quaternion.AngleAxis(Lerp(from,to,t),Vector3.up)*dir;
                var mid=origin+d*(radius+off*f+width*.24f*Sin(12*t)+.025f*Sin(23*t+phase)*f);
                if(strands>1){
                    float pressure=.6f+.39f*Sin(7*t+phase);
                    w*=b==0?.64f:pressure*1.9f;
                    if(Random.value>.86f)w*=.18f;
                }
                var c=ink;c.a=alpha*(strands==1?1:Random.Range(.26f,1f)*Sqrt(f));
                Pair(mid-d*w,mid+d*w,c,i==0);
            }
        }
        Apply();
    }
    public void Dot(Vector3 p,float r,float opacity,float aspect=1, bool red=false){
        var c=red?new Color(.54f,.018f,.007f,1):ink;c.a=opacity;
        for(int i=0;i<=14;i++){
            var t=PI*2*i/14;Pair(p,p+new Vector3(Cos(t)*aspect,0,Sin(t))*r,c,i==0);
        }
    }
    public void Apply(){mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(indices,0);}
    public bool Tick(float dt){
        if(life<0)return false;
        age+=dt;material.SetFloat("_Opacity",Clamp01(1-age/life));
        if(age<life)return false;
        Dispose();return true;
    }
    public void Dispose(){Object.Destroy(obj);Object.Destroy(material);Object.Destroy(mesh);}
    public void Move(Vector3 pos)=>obj.transform.position=pos;
}
