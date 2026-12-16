#if UNITY_EDITOR || D2_STUDY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class D2Study {
    struct ArmPose {
        public V shoulder,elbow,wrist,axis,side,forward;
        public float curl;
    }
    // Symmetric filter in animation time. A scrubbed frame and the same frame played
    // in either direction sample identical curves. Do not smooth foot contacts.
    static float Curve(float at,int column,float width){
        float result=0;
        for(int i=-6;i<=6;i++){
            float x=i/7f;
            float w=(1-x*x)*(1-x*x);
            result+=w*Track(at+width*x,column);
        }
        return result/7.4664723f;
    }
    static float Bell(float at,float center,float width){
        float delta=(at-center)/width;
        return Exp(-delta*delta);
    }
    static ArmPose PoseArm(float at,bool right){
        int az=right?7:10, elev=az+1;
        float sign=right?1:-1;
        float time=at+(right?.008f:-.021f);
        float width=right?.091f:.131f;
        float a=Curve(time,az,width),e=Curve(time,elev,width);
        float stretch=Clamp01(Curve(time,right?6:12,width));
        float sweep=Clamp((Curve(time+.03f,az,width)-Curve(time-.03f,az,width))/70,-1,1);
        float coil=Bell(at,1.75f,.169f)+Bell(at,2.43f,.177f)+Bell(at,3.48f,.25f)+Bell(at,4.87f,.23f);
        float open=Bell(at,1.46f,.073f)+Bell(at,1.99f,.073f)+Bell(at,2.877f,.076f)+Bell(at,3.975f,.104f);
        if(right){
            // Carry the hand through each change of direction on a curved path.
            e+=4*Bell(at,1.59f,.108f)-13*Bell(at,1.757f,.135f)
               +7*Bell(at,2.26f,.13f)-6*Bell(at,3.16f,.13f);
            a+=11*Bell(at,1.70f,.15f);
        }
        float motion=Sqrt(sweep*sweep+.003f)-.055f;
        float radius=right?.607f+.051f*stretch-.137f*coil-.062f*motion+.033f*open:
                            .574f+.06f*stretch-.105f*coil-.062f*motion;
        radius=Clamp(radius,.407f,.661f);
        Q body=Spine(at);
        V shoulder=Pelvis(at)+body*new V(sign*.18f,.425f+.015f*stretch,.027f*open-.018f*coil);
        Q orient=Y(a)*Q.Euler(-e,0,0);
        V direction=orient*Z;
        V tangent=orient*X;
        V bend=orient*(-U);
        float swivel=sign*(22+24*coil+21*(1-stretch))+sweep*19;
        V pole=Q.AngleAxis(swivel,direction)*bend;
        // Near the rest pose, bring the elbow down beside the torso.
        float rest=1-Ease(-73,-32,e);
        V restAxis=V.ProjectOnPlane(body*(sign*.49f*X-Z),direction);
        if(restAxis.sqrMagnitude>.001f)
            pole=Q.AngleAxis(rest*V.SignedAngle(pole,restAxis, direction),direction)*pole;
        V wrist=shoulder+direction*radius;
        V elbow=(shoulder+wrist)*.5f+pole*Sqrt(.334f*.334f-.25f*radius*radius);
        V forearm=(wrist-elbow).normalized;
        float roll=sign*(18+24*stretch-31*coil)+sweep*33;
        V side=Q.AngleAxis(roll,forearm)*(Q.FromToRotation(direction,forearm)*tangent);
        V axis;
        if(right){
            float yaw=Curve(at-.003f,az,.089f)+Curve(at,9,.094f);
            // Keep the silhouette readable while the arm reverses behind the torso.
            yaw+=26*Bell(at,1.737f,.16f);
            float lift=Curve(at-.016f,elev,.099f)*.61f+5*sweep-6*coil-16*Bell(at,1.742f,.115f);
            float ground=Asin(Clamp((.062f-wrist.y)/1.16f,-1,1))*Rad2Deg;
            float gap=lift-ground;
            lift=ground+.5f*(gap+Sqrt(gap*gap+4));
            axis=Y(yaw)*Q.Euler(-lift,0,0)*Z;
        }else{
            axis=Q.AngleAxis(12-18*stretch+8*sweep,side)*forearm;
        }
        return new ArmPose{shoulder=shoulder,elbow=elbow,wrist=wrist,forward=forearm,
            side=side,axis=axis,curl=Clamp01(.62f-.49f*stretch+.34f*coil-.1f*sweep)};
    }
    void Digit(V a,V b,float r,float taper){
        Line(a,b,r,skin,r*taper);
        Ball(b,Q.identity,V.one*(r*taper),skin,8);
    }
    void FreeHand(ArmPose pose){
        V f=pose.axis,s=pose.side,n=V.Cross(f,s);
        V palm=pose.wrist+f*.025f;
        Ball(palm,Q.LookRotation(f,n),new V(.039f,.018f,.052f),skin);
        for(int k=0;k<4;k++){
            float spread=(k-1.5f);
            float len=.087f-.008f*Abs(k-1)-.006f*Max(0,k-2);
            V h=palm+f*.036f+s*(spread*.016f);
            float fold=(.6f+.22f*k)*pose.curl;
            V dir=Q.AngleAxis(spread*(7-4*pose.curl),n)*f;
            V a=h+Q.AngleAxis(7+35*fold,s)*dir*(len*.45f);
            V b=a+Q.AngleAxis(12+78*fold,s)*dir*(len*.33f);
            V c=b+Q.AngleAxis(16+103*fold,s)*dir*(len*.22f);
            Digit(h,a,.0095f,.88f);Digit(a,b,.0086f,.85f);Digit(b,c,.0073f,.78f);
        }
        V m=palm-s*.049f-n*.018f;
        Digit(palm,m,.016f,.76f);Digit(m,m+f*.038f-s*(.019f*(1-pose.curl)),.012f,.69f);
    }
    void Grip(ArmPose pose){
        V p=pose.wrist,d=pose.axis;
        V side=Q.FromToRotation(pose.forward,d)*pose.side;
        V n=V.Cross(d,side);
        Ball(p-side*.016f,Q.LookRotation(d,n),new V(.024f,.032f,.05f),skin,10);
        for(int k=0;k<4;k++){
            V c=p+d*((1.5f-k)*.019f);
            V a=c-side*.022f+n*.019f,b=c+side*.018f+n*.027f;
            V mid=c+side*.031f-n*.004f,end=c+side*.011f-n*.021f;
            Digit(a,b,.012f,.94f);Digit(b,mid,.011f,.89f);Digit(mid,end,.01f,.82f);
        }
        V thumb=p+d*.035f-n*.024f;
        Digit(p-side*.026f,thumb,.017f,.85f);Digit(thumb,thumb+side*.034f-d*.016f,.014f,.81f);
        Prop(p,d,side);
    }
    void DrawArm(ArmPose pose,bool right){
        Ball(pose.shoulder,Q.identity,new V(.068f,.07f,.074f),ink);
        Limb(pose.shoulder,pose.elbow,pose.wrist,true);
        Ball(pose.wrist,Q.identity,new V(.034f,.034f,.034f),skin,10);
        if(right)Grip(pose);else FreeHand(pose);
    }
}
#endif
