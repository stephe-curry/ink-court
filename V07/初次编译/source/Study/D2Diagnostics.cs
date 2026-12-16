#if UNITY_EDITOR || D2_STUDY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class D2Study {
    void Measure(){
        for(int side=0;side<2;side++){
            float maxStep=0,maxAngle=0,peak=0,reachLow=1,reachHigh=0,when=0;
            ArmPose prev=PoseArm(0,side==1);
            float leastHeight=1;
            for(int i=1;i<=1440;i++){
                float at=i/240f;
                ArmPose arm=PoseArm(at,side==1);
                float d=(arm.elbow-prev.elbow).magnitude;
                if(d>maxStep){maxStep=d;when=at;}
                maxAngle=Max(maxAngle,V.Angle(arm.side,prev.side));
                float len=V.Distance(arm.wrist,arm.shoulder);
                leastHeight=Min(leastHeight,(arm.wrist+arm.axis*(side==1?1.16f:.148f)).y);
                reachLow=Min(reachLow,len);reachHigh=Max(reachHigh,len);
                peak=Max(peak,Abs((arm.wrist-arm.elbow).magnitude-.334f),Abs((arm.elbow-arm.shoulder).magnitude-.334f));
                prev=arm;
            }
            Debug.Log($"Arm {side} max step {maxStep:F4} at {when:F3}, side {maxAngle:F2} deg, range {reachLow:F3}-{reachHigh:F3}, segment error {peak:F6}, tip height {leastHeight:F3}");
        }
    }
}
#endif
