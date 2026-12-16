using UnityEngine;
using static UnityEngine.Mathf;

// A pair of tapered strips. Advect along the previous travel direction; keep segment length fixed.
public sealed class Silk {
    const int N=14;
    readonly Mesh mesh=new Mesh();
    readonly Vector3[] verts=new Vector3[N*2],rest=new Vector3[N],nodes=new Vector3[N];
    readonly float sign;
    bool init;
    public Silk(Transform anchor, float side){
        sign=side;
        var f=anchor.GetComponent<MeshFilter>();
        f.sharedMesh=mesh;
        mesh.MarkDynamic();
        int[] tris=new int[(N-1)*6];Color[] c=new Color[N*2];
        for(int i=0;i<N;i++){
            c[i*2]=new Color(.39f,.009f,.005f);
            c[i*2+1]=new Color(.77f,.05f,.019f);
            if(i==0)continue;
            int n=i*2,k=i*6-6;
            tris[k]=n-2;tris[k+1]=n;tris[k+2]=n-1;
            tris[k+3]=n-1;tris[k+4]=n;tris[k+5]=n+1;
        }
        mesh.vertices=verts;mesh.colors=c;mesh.triangles=tris;
        origin=anchor;
    }
    readonly Transform origin;
    public void Step(float dt,float time,float energy){
        float len=(sign<0?1.35f:1.13f)/(N-1);
        Transform basis=origin.root;
        nodes[0]=origin.position;
        for(int i=0;i<N;i++){
            float u=i/(N-1f),phase=time*6-u*6+sign*.7f;
            var flow=basis.TransformDirection(new Vector3(sign*.26f+Sin(phase)*.32f,
                -.62f+energy*.56f+.27f*Cos(phase),-.91f)).normalized;
            if(i>0){
                rest[i]=nodes[i-1]+flow*len;
                var want=init?Vector3.Lerp(nodes[i],rest[i],1-Exp(-dt*19)):rest[i];
                nodes[i]=nodes[i-1]+(want-nodes[i-1]).normalized*len;
            }
        }
        init=true;lastTime=time;
    }
    float lastTime;
    public void Commit(){
        Transform basis=origin.root;
        for(int i=0;i<N;i++){
            float u=i/(N-1f),phase=lastTime*6-u*6+sign*.7f;
            Vector3 width=(basis.right*Cos(phase*.75f)+Vector3.up*Sin(phase*.75f))*(.045f-.013f*u);
            verts[2*i]=origin.InverseTransformPoint(nodes[i]-width);
            verts[2*i+1]=origin.InverseTransformPoint(nodes[i]+width);
        }
        mesh.vertices=verts;mesh.RecalculateNormals();mesh.RecalculateBounds();
    }
    public void Dispose()=>Object.Destroy(mesh);
}
