#if UNITY_EDITOR || D2_STUDY
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class D2Study {
    Mesh surface;
    readonly List<V> v=new(30000);
    readonly List<int> indices=new(100000);
    readonly List<Color> colors=new(30000);
    static Color C(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    static Color Dye(int hex)=>C(hex).linear;
    static Color ink=Dye(0x39353a),black=Dye(0x211d23),grey=Dye(0x5a5556),bone=Dye(0xf4eadd),cloth=Dye(0xd3c6b6),skin=Dye(0xf1c6a7),red=Dye(0xb32116),wood=Dye(0x73533f),gold=Dye(0xb5946e);
    void InitMesh(){
        surface=new Mesh();surface.MarkDynamic();surface.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        gameObject.AddComponent<MeshFilter>().sharedMesh=surface;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("FlightSilk"));
    }
    void Add(V p,Color c){v.Add(p);colors.Add(c);}
    void Quad(int a,int b,int c,int d){
        indices.Add(a);indices.Add(b);indices.Add(c);indices.Add(a);indices.Add(c);indices.Add(d);
    }
    void Join(int n,bool wrap=true){
        int k=v.Count-2*n;
        for(int i=0;i<(wrap?n:n-1);i++){int j=(i+1)%n;Quad(k+i,k+j,k+j+n,k+i+n);}
    }
    void Ring(V p,Q q,float w,float d,Color color,int n=20,float folds=0){
        for(int j=0;j<n;j++){
            float a=j*2*PI/n,f=1+folds*Cos(7*a);
            Add(p+q*new V(w*Sin(a)*f,0,d*Cos(a)*f),color*(1+folds*2*Cos(7*a)));
        }
    }
    void Ball(V p,Q q,V size,Color c,int n=14){
        for(int i=-5;i<=5;i++){
            float a=i*PI/10;
            Ring(p+q*U*(size.y*Sin(a)),q,size.x*Cos(a),size.z*Cos(a),c,n);
            if(i>-5)Join(n);
        }
    }
    void Line(V a,V b,float r,Color c,float end=-1){
        Q q=Q.FromToRotation(U,b-a);Ring(a,q,r,r,c,8);Ring(b,q,end<0?r:end,end<0?r:end,c,8);Join(8);
    }
    // Hermite skin spanning both sides of each bend, with a wider sleeve at the elbow.
    void Limb(V a,V b,V c,bool arm){
        Q qa=Q.FromToRotation(-U,b-a),qb=Q.FromToRotation(-U,c-b);
        for(int i=0;i<=20;i++){
            float u=i*.05f,blend=Ease(.37f,.63f,u);
            V p=V.Lerp(a,b,2*u)+V.Lerp(V.zero,c-b,2*u-1);
            Q q=Q.Slerp(qa,qb,blend);
            float r=arm?.077f+.047f*Sin(PI*u*1.4f)-.059f*Ease(.56f,.69f,u):.105f+.035f*Sin(PI*u*1.7f)-.04f*Ease(.58f,.73f,u);
            r=Max(r,arm?.043f:.057f);
            r*=(arm?.795f:.838f)*(1+.048f*Sin(42*u)+.043f*Cos(59*u));
            Color col=arm?(i<3?ink:i<13?bone:i==13?cloth:i%2==0?black:grey):(i<13?cloth:i%2==0?ink:black);
            Ring(p-U*(arm?.016f:.01f)*Sin(u*PI),q,r,r*.93f,col,28,.064f);
            if(i>0)Join(28);
        }
    }
    float maxError;
    void Leg(V hip,V foot,float yaw,float s){
        V delta=foot-hip;
        float len=delta.magnitude;
        maxError=Max(maxError,len-.981f);
        V pole=V.ProjectOnPlane(F(yaw+s*10),delta).normalized;
        V knee=(hip+foot)*.5f+pole*Sqrt(Max(0,.4905f*.4905f-len*len*.25f));
        Limb(hip,knee,foot,false);
        Q q=Y(yaw);
        Ball(foot+q*Z*.05f,q,new V(.06f,.06f,.133f),black);
        Ball(foot+q*Z*.052f-U*.043f,q,new V(.062f,.028f,.138f),ink);
    }
    void Face(V neck,Q head){
        V p=neck+head*U*.134f;
        Ball(neck,head,new V(.059f,.11f,.056f),skin);
        Ball(p-head*Z*.026f+head*U*.024f,head,new V(.099f,.133f,.097f),black,24);
        for(int i=0;i<=16;i++){
            float u=i/16f;
            float width=.087f*Pow(Max(0,Sin(PI*u)),.44f)*Lerp(.72f,1,Ease(.02f,.45f,u));
            V center=p+head*(U*Lerp(-.119f,.105f,u)+Z*(.03f+.045f*Pow(1-u,4)));
            Ring(center,head,width,.085f*Pow(Max(0,Sin(PI*u)),.55f),skin*Lerp(1,.64f,Ease(.52f,.8f,u)),32);
            if(i>0)Join(32);
        }
        Ball(p+head*new V(0,-.016f,.111f),head,new V(.012f,.027f,.012f),skin);
        Line(p+head*new V(-.024f,-.051f,.106f),p+head*new V(.024f,-.051f,.106f),.003f,Dye(0x974c3d));
        for(int s=-1;s<=1;s+=2){
            V pt=p+head*new V(.034f*s,.006f,.11f);
            Line(pt-head*X*(.02f*s),pt+head*new V(.026f*s,.008f,-.012f),.005f,black,.002f);
            Ball(pt,head,new V(.008f,.006f,.004f),black,8);
            Line(pt+head*new V(-.02f*s,.016f,0),pt+head*new V(.034f*s,.025f,-.023f),.006f,ink,.002f);
            Line(p+head*new V(.068f*s,.093f,.045f),p+head*new V(.093f*s,-.141f,.081f),.018f,black,.002f);
        }
        Q hat=head*Q.Euler(-8,0,0);
        V top=p+head*U*.077f;
        for(int i=0;i<=34;i++){
            float u=i/34f,r=.393f-.324f*u;
            Ring(top+hat*U*(.116f*u),hat,r,r,i==0?black:i%3==0?wood:gold,88,.002f);
            if(i>0)Join(88);
        }
        for(int i=0;i<64;i++){
            V d=hat*F(i*360f/64);
            Line(top+d*.392f,top+hat*U*.117f+d*.069f,.0021f,wood);
        }
        Ball(top+hat*U*.123f,hat,new V(.066f,.052f,.066f),black);
    }
    void Trunk(V hip,Q q){
        for(int i=0;i<=20;i++){
            float u=i/20f;
            float w=.135f+.078f*Ease(.25f,.9f,u)-.141f*Ease(.9f,1,u);
            Color c=i==5||i==6?red:i==4||i==7?black:Color.Lerp(ink,grey,.13f+.12f*Sin(31*u));
            Ring(hip+q*U*(u*.60f-.095f),q,w,.099f+.019f*Sin(u*PI),c,36,.025f);
            if(i>0)Join(36);
        }
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<=16;i++){
                float u=i/16f;
                V center=hip+q*new V(s*Lerp(.059f,s==1?-.088f:.006f,u),Lerp(.493f,s==1?.118f:.307f,u),.094f+.026f*Sin(u*PI));
                Add(center+q*X*.029f,bone);Add(center-q*X*.029f,cloth);
                if(i>0)Join(2,false);
            }
        }
        Ball(hip+q*new V(.095f,.067f,.105f),q,new V(.039f,.034f,.03f),red);
    }
    void Prop(V p,V d,V side){
        Line(p-d*.161f,p+d*.106f,.018f,black);
        Line(p+d*.106f,p+d*.146f,.058f,gold,.041f);
        Ball(p-d*.164f,Q.identity,V.one*.024f,gold);
        V edge=side*.017f;
        V normal=V.Cross(edge,d).normalized*.008f;
        for(int i=0;i<=2;i++){
            float k=i==0?1:i==1?.68f:0;
            V c=p+d*(i==0?.145f:i==1?1.04f:1.16f);
            Add(c-edge*k,grey);Add(c+normal*k,bone);Add(c+edge*k,ink);Add(c-normal*k,bone);
            if(i>0)Join(4);
        }
    }
}
#endif
