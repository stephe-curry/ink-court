#if UNITY_EDITOR || D2_STUDY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class D2Study{
    float Facing(float time)=>Track(time,2);
    static V Tip(float at){
        var hand=PoseArm(at,true);
        return hand.wrist+hand.axis*1.16f;
    }
    // Rebuild a short interval from the same tracks so reverse stepping stays deterministic.
    Stroke trace;
    static readonly Vector2[] windows={new(1.309f,1.576f),new(1.863f,2.086f),new(2.729f,3.03f),new(3.754f,3.957f)};
    void Trace(){
        if(trace!=null){trace.Dispose();trace=null;}
        if(!wide)return;
        foreach(var win in windows){
            if(t<=win.x||t>win.y+.22f)continue;
            var saved=Random.state;Random.InitState((int)(win.x*100));
            trace=new Stroke(win.x>3?.195f:.29f,.22f);
            Random.state=saved;
            for(int k=0;k<=100;k++){
                float u=k*.01f,at=Lerp(win.x,win.y,u);
                if(at>t)break;
                trace.Add(Tip(at),u);
            }
            trace.sealedEnd=t>=win.y;
            if(trace.Tick(Max(0,t-win.y)))trace=null;
            break;
        }
    }
    void DrawActor(){
        v.Clear();indices.Clear();colors.Clear();
        float yaw=Facing(t),depth=Track(t,5);
        float drive=Clamp01(depth*2.7f);
        V hip=Pelvis(t);
        Q body=Spine(t);
        V neck=hip+body*U*.503f;
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            V foot=Foot(i,t,out float toe);
            Leg(hip+Y(yaw)*X*(.096f*side),foot,toe,side);
            sole[i].Move(foot-U*foot.y);
        }
        Trunk(hip,body);Dress(hip,yaw,drive);
        Face(neck,Look(t));
        Strands();
        DrawArm(PoseArm(t,false),false);
        DrawArm(PoseArm(t,true),true);
        Trace();
        surface.Clear();surface.SetVertices(v);surface.SetColors(colors);surface.SetTriangles(indices,0);
        surface.RecalculateNormals();
    }
}
#endif
