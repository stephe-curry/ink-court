using UnityEngine;
using static UnityEngine.Mathf;
public sealed partial class PoeticAftermath {
    struct Track {public Vector3 p;public float birth;}
    readonly Track[] prints=new Track[6];
    readonly int[] cursor=new int[2];
    readonly Vector3[] last=new Vector3[2];
    Vector3 view,boatPos,windPos;
    float breeze,boatAlpha,boatU,leapU;
    int realm;
    bool scenery;
    void ResetLandscape(){
        scenery=false;boatAlpha=leapU=0;
        for(int i=0;i<prints.Length;i++)prints[i].birth=-1;
        last[0]=last[1]=Vector3.zero;
    }
    public void Step(int actor,Vector3 p,float time,bool stop){
        if((p-last[actor]).sqrMagnitude<.88f&&!stop)return;
        int n=cursor[actor]++;
        prints[actor*3+n%3]=new Track{p=p+Vector3.right*(n%2==0?.09f:-.09f),birth=time};
        last[actor]=p;
    }
    public void Boat(Vector3 p,float u,float alpha){boatPos=p;boatU=u;boatAlpha=alpha;}
    public void Leap(Vector3 p,float u){windPos=p;leapU=u;}
    public void Landscape(Vector3 focus,float time,int room){scenery=true;view=focus;breeze=time;realm=room;}
    void DrawLandscape(float now,Camera cam){
        var x=Vector3.right;var y=cam.transform.up;var z=Vector3.forward;
        if(boatAlpha>0)DrawSkiff(x,y,z);
        if(leapU>0)for(int i=0;i<3;i++){
            var p=windPos-y*(.1f+i*.18f);
            Flick(washBatch,p,p-x*1.35f,p-x*(2.3f+i*.24f)-y*Cos(PI*leapU),.105f,PineInk,.21f*Sin(PI*leapU),i+6,.35f);
        }
        if(!scenery)return;
        scenery=false;
        foreach(var foot in prints){
            float age=(now-foot.birth)/.65f;
            if(age>=0&&age<1)washBatch.AddDab(foot.p,x,z,.17f+.14f*age,.28f,PineInk,.156f*(1-age),11,.89f);
        }
        for(int k=-1;k<=1;k+=2){
            var at=x*(k*5+Sin(realm))+z*(k*3.4f);
            washBatch.AddDab(at,x,z,2.2f,.19f,PineInk,.06f,5+k,.92f);
            var p=cam.ViewportToWorldPoint(new Vector3(k<0?0:1,.036f,15))-view*1.28f;
            for(int j=0;j<4;j++){
                var end=p-x*(k*(.59f+j*.48f))+y*(.49f-.19f*j);
                Flick(washBatch,p+x*k*1.3f-y*.32f,p-x*k*.42f+y*.38f,end,.078f,PineInk,.145f,7+j,.35f);
                washBatch.AddDab(end,x,y,.27f,.09f,PineInk,.12f,j,.9f);
            }
        }
        for(int i=0;i<9;i++){
            var p=cam.ViewportToWorldPoint(new Vector3(Repeat(.37f*i+.018f*breeze,1),Repeat(.62f*i-.021f*breeze+.04f*Sin(i+breeze),1),16))-view*1.28f;
            washBatch.AddDab(p,x,y,.036f,.052f,PineInk,.27f,9+i,.75f);
        }
    }
    void DrawSkiff(Vector3 x,Vector3 y,Vector3 z){
        float a=boatAlpha;
        var p=boatPos;
        washBatch.AddDab(p-y*.25f,x,z,2.85f,.49f,PineInk,a*.24f,42,.97f);
        for(int j=0;j<5;j++){
            float u=Repeat(boatU*4+j*.2f,1);
            var wake=p-x*(1.65f+u*1.45f)-y*.23f;
            for(int k=-1;k<=1;k+=2)
                Flick(washBatch,wake+x*1.57f,wake+z*k*(.25f+u*.78f),wake-x*(1+u*1.56f),.044f,PineInk,a*(1-u)*.54f,j+15,.42f);
        }
        for(int j=0;j<5;j++){
            for(int i=0;i<=32;i++){
                float u=tmpU[i]=i/32f,b=2*u-1;
                tmpPts[i]=p+x*(b*(2.32f-.12f*j))+y*(.12f-.066f*j+.36f*b*b*b*b);
                tmpW[i]=(.067f+.045f*Sin(PI*u))*(j==0?.46f:1);
            }
            StrokePath(inkBatch,33,PineInk,a,15+j,.4f);
        }
        Flick(inkBatch,p-x*2.32f+y*.43f,p-x*1.7f+y*.18f,p-x*.32f+y*.13f,.065f,PineInk,a,37,.24f);
        Flick(inkBatch,p-x*1.52f+y*.41f,p-x*1.96f,p-x*2.7f-y*.29f,.047f,PineInk,a,6,.34f);
        Flick(inkBatch,p+x*1.82f+y*.19f,p+x*2.11f+y*.22f,p+x*2.44f+y*.58f,.071f,PineInk,a,4,.46f);
    }
}
