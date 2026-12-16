using UnityEngine;
using static UnityEngine.Mathf;

// Both sides use the same elbow plane and palm frame. Local +Y runs across
// the knuckles, +Z points out of the palm. Reflect X only in actor space.
public static class CourtArm {
    public struct Pose {
        public Quaternion upper,lower,wrist;
        public float curl;
    }
    public static Pose Solve(Vector3 direction,float side,float flex,float roll,float curl){
        var axis=Quaternion.FromToRotation(Vector3.down,direction)*Quaternion.Euler(0,side*roll,0);
        float half=Clamp(flex,12,96)*.5f;
        var lower=axis*Quaternion.Euler(-half,0,0);
        return new Pose{
            upper=axis*Quaternion.Euler(half,0,0),lower=lower,
            wrist=lower*Quaternion.Euler(-10+18*curl,side*(9-17*curl),-side*90),
            curl=Clamp01(curl)
        };
    }
}

// Reuse the original sleeve renderer. Replace the ellipsoid with eleven
// tapered volumes (palm, thumb and four paired finger segments).
sealed class CourtHand {
    readonly Mesh mesh;
    readonly Vector3[] pos,norm;
    readonly int first;
    readonly float side;
    const int Pieces=11;
    static readonly int[] Faces={0,2,3,0,3,1,4,5,7,4,7,6,0,1,5,0,5,4,
                                2,6,7,2,7,3,0,4,6,0,6,2,1,3,7,1,7,5};
    public CourtHand(Mesh m,float s,int firstSkin){
        mesh=m;side=s;first=firstSkin;
        pos=m.vertices;norm=m.normals;
        var colors=m.colors;
        var triangles=m.triangles;
        int start=System.Array.FindIndex(triangles,i=>i>=firstSkin);
        int n=first+8*Pieces;
        if(first<0||n>pos.Length||start<0||start+Pieces*36>triangles.Length)
            throw new System.InvalidOperationException("Unexpected D2 cuff topology");
        System.Array.Resize(ref pos,n);System.Array.Resize(ref norm,n);
        System.Array.Resize(ref colors,n);System.Array.Resize(ref triangles,start+Pieces*36);
        for(int j=0;j<Pieces;j++){
            for(int i=0;i<8;i++)colors[first+8*j+i]=colors[first]*((i&4)==0?.82f:1f);
            for(int i=0;i<36;i++)triangles[start+j*36+i]=first+j*8+Faces[i];
        }
        m.Clear();m.MarkDynamic();m.vertices=pos;m.colors=colors;m.normals=norm;m.triangles=triangles;
        m.bounds=new Bounds(new Vector3(0,-.21f,0),new Vector3(.42f,.62f,.42f));
    }
    void Block(int piece,Vector3 center,Quaternion q,float width,float span,float depth){
        for(int i=0;i<8;i++){
            float x=(i&1)==0?-1:1,y=(i&2)==0?-1:1,z=(i&4)==0?-1:1;
            int k=first+piece*8+i;
            pos[k]=center+q*new Vector3(x*width,y*span,z*depth*(1-.12f*x*side));
            norm[k]=q*new Vector3(.48f*x,.42f*y,.77f*z);
        }
    }
    Quaternion previous;
    float previousCurl=-1;
    public void Shape(Quaternion q,float curl){
        if(curl==previousCurl&&q.Equals(previous))return;
        previous=q;previousCurl=curl;
        Vector3 c=new Vector3(0,-.33f,0);
        Vector3 palm=c+q*new Vector3(0,0,-.033f*curl);
        Block(0,palm,q,.034f,.041f,.018f);
        for(int j=0;j<4;j++){
            float offset=1.5f-j;
            float length=.018f-.0012f*j;
            var joint=palm+q*new Vector3(side*.028f,.019f*offset,0);
            var bend=q*Quaternion.Euler(0,-side*(10+74*curl+j*2),side*offset*7*(1-curl));
            var firstBone=bend*Vector3.right*(side*length);
            Block(1+2*j,joint+firstBone,bend,length,.009f,.010f);
            var distal=bend*Quaternion.Euler(0,-side*(15+74*curl),0);
            Block(2+2*j,joint+2*firstBone+distal*Vector3.right*(side*length),distal,length,.008f,.009f);
        }
        var thumb=q*Quaternion.Euler(0,side*53,side*(30-47*curl));
        var basePoint=palm+q*new Vector3(-side*.022f,.023f,.009f);
        var bone=thumb*Vector3.left*(side*.018f);
        Block(9,basePoint+bone,thumb,.021f,.012f,.012f);
        thumb*=Quaternion.Euler(0,side*(22+66*curl),0);
        Block(10,basePoint+2*bone+thumb*Vector3.left*(side*.016f),thumb,.018f,.011f,.011f);
        mesh.SetVertices(pos,0,pos.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        mesh.normals=norm;
    }
}
