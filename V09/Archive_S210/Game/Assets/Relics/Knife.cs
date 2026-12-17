using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    PoeticAftermath aftermath;
    PoeticAftermath Aftermath => aftermath ??= new PoeticAftermath();
    Vector3 flockOrigin;
    float flockAt=-10;
    void Flock(Vector3 p){
        if(elapsed-flockAt<.55f)return;
        flockOrigin=p;flockAt=elapsed;
        if(Enhanced){Aftermath.SpawnCranes(p,elapsed,8);PlayCrane();}
    }
    void Cursive(Vector3 p,Vector3 q,float alpha){
        var side=Vector3.Cross(q-p,Vector3.up).normalized;
        int layers=3;
        for(int k=0;k<layers;k++){
            float w=k==2?.046f:k==0?.154f:.075f;
            int dye=k==2?-1:(k==0?1:39);
            int queue=k==2?2996:2995;
            var s=Ink(w,dye,.95f,k==2?alpha*.92f:alpha,queue);
            for(int j=0;j<=44;j++){
                float u=j/44f;
                float turn=Sin(2*PI*u+.3f*Sin(clock*6))*Sin(PI*u);
                float edgeOff=k==2?.135f:.11f*k;
                s.Add(Vector3.Lerp(p,q,u)+side*(turn*(.43f+.05f*(k==2?1:k))+edgeOff+.06f*Sin(13*u)),u);
            }
            s.Redraw();
        }
    }
    void Scars(Vector3 p,int count,bool burst,float t){
        for(int n=0;n<count;n++){
            float z=Repeat(n*.618f+p.z*.13f,1);
            var dir=Rot(Vector3.right,burst?-13-148*z:-17-53*z);
            var c=p+P((n-2)*.12f,.26f*Sin(5*n));
            var v=dir*((burst?4.3f+3*t:.52f)*(.65f+.58f*z));
            float w=(burst?.35f:.081f)*(.64f+z);
            Wisp(c-v,c+v,w,burst&&n%2==0?0:2,1-t,.07f);
            if(burst)Wisp(c-v*1.23f,c+v*.8f,w*.39f,-1,1-t,.12f,2997);
        }
    }
}
