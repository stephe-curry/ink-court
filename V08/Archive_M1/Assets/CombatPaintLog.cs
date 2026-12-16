using UnityEngine;
using static UnityEngine.Mathf;
using System.Runtime.InteropServices;

sealed class CombatPaintLog {
    public static Vector2 UV(Vector3 p)=>new(.5f+p.x/20,.5f+(.788011f*p.z+.615661f*p.y)/11.25f);
    public static Vector2 XY(Vector2 uv)=>Vector2.Scale(uv-Vector2.one*.5f,new(20,11.25f));
    public struct CutLog {
        public Vector2 center,dir;
        public float time,hold,speed;
        public byte move,count,kill,flags;
        public bool Hit=>(flags&1)!=0;
        public bool Full=>(flags&2)!=0;
    }
    public struct Contact {public Vector2 pos,push;public int order,id;}
    public readonly Contact[] hits=new Contact[16];
    public readonly Vector2[] route=new Vector2[24];
    public readonly Vector3[] hurt=new Vector3[5];
    public readonly CutLog[] cuts=new CutLog[112];
    // Signed 6 cm offsets from centre, packed into two bytes per projected point.
    readonly ushort[] path=new ushort[112*16];
    public int n,h,d;
    public float charge;
    public Vector2 close,dir;
    public void Clear(){n=h=d=0;charge=0;System.Array.Clear(route,0,24);}
    public void Track(int id,Vector3 p){
        int k=id*4;var q=UV(p);
        if((XY(q)-XY(route[k])).sqrMagnitude<.49f)return;
        for(int i=3;i>0;i--)route[k+i]=route[k+i-1];
        route[k]=q;
    }
    public void Begin(int m,Vector3 p,Vector3 v,float t,bool full){
        if(n==112){
            int j=1;
            while(j<n-1&&cuts[j].Hit)j++;
            System.Array.Copy(cuts,j+1,cuts,j,n-j-1);
            System.Array.Copy(path,16*(j+1),path,16*j,16*(n-j-1));n--;
        }
        cuts[n++]=new(){center=UV(p),dir=new Vector2(v.x,v.z*.788011f).normalized,
            time=t,move=(byte)m,hold=m>=3&&m<7?charge:0,flags=(byte)(full?2:0),
            speed=m==7?4/.17f:Cut.All[m].reach/(Cut.All[m].exit-Cut.All[m].wind)};
    }
    public void Sample(Vector3 p,float u){
        ref var a=ref cuts[n-1];int to=Clamp(RoundToInt(15*u),0,15);
        if(to<a.count)return;
        Vector2 q=(XY(UV(p))-XY(a.center))/.06f;
        ushort b=(ushort)(Clamp(128+RoundToInt(q.x),0,255)+256*Clamp(128+RoundToInt(q.y),0,255));
        while(a.count<=to)path[(n-1)*16+a.count++]=b;
    }
    public Vector2 Point(int i,int j){
        int b=path[16*i+j];return XY(cuts[i].center)+new Vector2((b&255)-128,(b>>8)-128)*.06f;
    }
    public void ContactAt(int id,Vector3 p,Vector3 push,int order){
        cuts[n-1].flags|=1;
        if(order>0)cuts[n-1].kill=(byte)order;
        if(h<16)hits[h++]=new(){id=id,pos=UV(p),push=new(push.x,push.z*.788011f),order=order};
    }
}
