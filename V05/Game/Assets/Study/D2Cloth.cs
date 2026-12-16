#if UNITY_EDITOR || D2_STUDY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class D2Study {
    static V Pelvis(float at)=>new V(Track(at,1),1.022f-Track(at,5)+.006f*Sin(6*at),Track(at,15));
    static Q Spine(float at)=>Y(Track(at,2))*Q.Euler(Curve(at,4,.057f),0,Curve(at,13,.068f))*Y(Curve(at+.012f,3,.076f));
    static Q Look(float at)=>Y(Track(at,14))*Q.Euler(1-Track(at,4)*.10f,0,Track(at,13)*.39f);
    const int fps=180, nodes=18, locks=13;
    // Persist the fixed-step simulation so the same pose can be inspected backwards.
    readonly V[,,] baked=new V[6*fps+1,locks+2,nodes];
    static float Side(int j)=>j<locks?2f*j/(locks-1)-1:2*(j-locks)-1;
    void Bake(){
        for(int i=1;i<poses.Length;i++)
            if(poses[i][0]<=poses[i-1][0]||poses[i].Length!=16)throw new System.Exception("D2 pose track");
        var w=new V[locks+2,nodes];var prev=new V[locks+2,nodes];
        for(int f=-144;f<=6*fps;f++){
            float at=Max(0,f/(float)fps);
            V root=Pelvis(at);Q torso=Spine(at),head=Look(at);
            V neck=root+torso*U*.503f;

            float rush=Clamp01(Abs(Track(at,1)-Track(at-.1f,1))*1.6f);
            for(int j=0;j<locks+2;j++){
                float s=Side(j);bool hair=j<locks;
                float length=hair?.605f+.105f*Cos(j*4.1f)+.086f*(1-Abs(s)):1.14f+.132f*s;
                float link=length/(nodes-1);
                V anchor=hair?neck+head*new V(s*.072f,.177f,-.085f):root+torso*new V(.105f+s*.019f,.071f,-.083f);

                w[j,0]=anchor;
                // Inertial chains with a soft rest tangent. A distant guide follows 
                // the previous pose, distributing the turn down each strand.
                float energy=Clamp01(.56f*rush+.4f*Track(at,5)*2.6f+.003f*Abs(DeltaAngle(Facing(at-.14f),Facing(at))));
                for(int i=1;i<nodes;i++){
                    float u=i/(nodes-1f);
                    float old=at-u*(hair?.16f:.225f);
                    float wave=Sin(old*9-u*4+2.1f*s);
                    float lift=Lerp(hair?.88f:1.04f,.05f,energy);
                    float bend=lift+(.34f*wave+.11f*s)*u-.25f*(1-u)+(hair?.085f*Sin(j*41f)+.26f*(1-energy):0);
                    V away=-F(Track(old,2));
                    float moving=Clamp((Track(at,1)-Track(old-.06f,1))*2.1f,-1,1);
                    away=(away-X*moving*.78f).normalized;
                    V lateral=V.Cross(away,U);
                    V guide=(away*Cos(bend)-U*Sin(bend)+lateral*(s*(hair?.23f:.25f)+.165f*wave)).normalized;
                    V parent=w[j,i-1];
                    V pos=w[j,i];
                    if(f==-144)pos=prev[j,i]=parent+guide*link;
                    V predict=pos+(pos-prev[j,i])*(hair?.77f:.83f)-U*(11f/(fps*fps));
                    prev[j,i]=pos;
                    V direction=V.Lerp((predict-parent).normalized,guide,.24f+.28f*(1-u));
                    if(i>1)direction=V.Lerp(direction,(parent-w[j,i-2]).normalized,.34f);
                    direction=(direction+guide*Max(0,.45f-V.Dot(direction,guide))).normalized;
                    if(parent.y<.16f)direction.y=Max(direction.y,-(parent.y-.05f)/(.11f));
                    w[j,i]=parent+direction.normalized*link;
                }
                if(f>=0)for(int i=0;i<nodes;i++)baked[f,j,i]=w[j,i];
            }
        }
    }
    void Strands(){
        float frame=t*fps;int a=Clamp(FloorToInt(frame),0,6*fps-1);
        for(int j=0;j<locks+2;j++){
            bool hair=j<locks;float s=Side(j);
            V p=V.zero;
            for(int i=0;i<nodes;i++){
                float u=i/(nodes-1f);
                V prev=p;p=V.Lerp(baked[a,j,i],baked[a+1,j,i],frame-a);
                V dir=i==0?V.down:p-prev;
                V side=V.Cross(dir,cam.transform.forward).normalized;
                float width=hair?.021f*(1-.98f*u*u):(.031f-.018f*u)*(.8f+.2f*Sin(9*u+7*t+s));
                V edge=side*width;
                Color c=hair?Color.Lerp(black,ink,(j%4)*.24f):red;
                Add(p-edge,c*.69f);Add(p,c*1.48f);Add(p+edge,c);
                if(i>0)Join(3,false);
            }
        }
    }
    void Dress(V hip,float facing,float drive){
        const int N=104;
        // Each panel has an anchored waist and an independently trailing lower hem.
        for(int layer=0;layer<3;layer++){
            for(int i=0;i<=30;i++){
                float u=i/30f;
                float delay=(.143f+.042f*layer)*u*u;
                float old=t-delay,heading=Facing(old)+Track(old,3)*(.64f-.41f*u);
                float spin=Clamp(DeltaAngle(heading,facing+Track(t,3)*.64f)/100,-1,1);
                float speed=Clamp((Track(t,1)-Track(t-.115f-.064f*layer,1))*1.25f,-1,1);
                float flare=Clamp01(.56f*drive+.48f*Abs(speed)+.53f*Abs(spin));
                V wind=-F(heading)*(.018f+.32f*drive)-X*speed*.23f;
                V belt=hip+Spine(t)*U*.054f;
                for(int j=0;j<=N;j++){
                    float v=j/(float)N;
                    float opening=.018f+layer*.013f+u*.053f+(.51f+u*.35f)*drive;
                    float a=Lerp(opening,2*PI-opening,v);
                    float phase=13*a+u*(1.1f+.49f*Sin(old*5+3*a))+layer*.17f;
                    float fold=Cos(phase)+.22f*Cos(phase*2.7f);
                    V dir=F(heading+a*Rad2Deg+u*spin*20);
                    float front=Max(0,V.Dot(dir,F(facing)));
                    float length=.856f-.039f*layer+.031f*Sin(3*a+.41f*layer)+.019f*fold+.036f*Sin(5*a-old*7)*flare;
                    float radius=.139f+.009f*layer+(.17f+.105f*flare)*Pow(u,.85f);
                    radius+=.048f*Sin(u*PI)*(1-drive);
                    V p=belt+dir*(radius*(1+.062f*fold))+wind*(u*u);
                    float billow=flare*(.33f+.11f*Sin(a*3-old*6)+.066f*Cos(phase))+.24f*front*drive;
                    p.y=Max(.081f,p.y-length*u*(1-billow*u)-.039f*u*Sin(a*2+old*5));
                    // Keep the front panels over the bent knee, opening into a split during the lunge.
                    float cover=front*(1-Ease(.19f,.83f,drive));
                    p+=F(facing)*(.132f*cover*Sin(u*PI));
                    float slash=u+.247f*Sin(a-.28f)+.009f*fold+.012f*Sin(j*43+i*14);
                    Color c=layer==0?cloth:layer==1?bone:Color.Lerp(ink,grey,.15f+.36f*u);
                    if(layer==2){
                        float stroke=SmoothStep(0,1,InverseLerp(.035f,.08f+.021f*Sin(j*71),Abs(slash-.67f)));
                        c=Color.Lerp(bone,c,stroke);
                        if(slash>.58f&&slash<.96f&&Sin(j*13+i*27)>.92f)c=grey;
                    }
                    Add(p,c*(.8f+.21f*fold+.12f*u));
                }
                if(i>0)Join(N+1,false);
            }
        }
    }

}
#endif
