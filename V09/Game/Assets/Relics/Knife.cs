using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    Vector3 flockOrigin;
    float flockAt=-10;
    void Flock(Vector3 p){
        if(elapsed-flockAt<.72f)return;
        flockOrigin=p;flockAt=elapsed;
    }
    void DrawBirds(){
        float t=elapsed-flockAt;
        if(t<0||t>.89f)return;
        for(int j=0;j<8;j++){
            float u=t-.013f*j;if(u<=0)continue;
            float s=.45f+.28f*Cos(12.91f*j);
            var d=P((flockOrigin.x>1?-1:1)*(5+5*Sin(j*7.4f)),3+5*Cos(j*2.3f));
            var p=flockOrigin+d*u+Vector3.up*(.74f+u*(7+j));
            float beat=Sin(21*u+4*j),a=Clamp01((.88f-u)*5);
            for(int k=-1;k<=1;k+=2){
                var wing=Ink(.145f*s,1,1,a);
                for(int n=0;n<=16;n++){
                    float v=n/16f;
                    wing.Add(p+P(k*v,.52f*Sin(PI*v)+beat*v-.23f*v*v)*s+Vector3.up*(v*beat*s*.46f),v);
                }
                wing.Redraw();
            }
            Wisp(p-P(.17f,.26f)*s,p+P(.15f,.29f)*s,.13f*s,-1,a,.02f,2997);
            Wisp(p,p-(d.normalized+Vector3.up)*s*1.6f,.058f,5,a*.77f,.073f);
        }
    }
    void Cursive(Vector3 p,Vector3 q,bool torn,float alpha){
        var side=Vector3.Cross(q-p,Vector3.up).normalized;
        for(int k=0;k<2;k++){
            var s=Ink(k==0?(torn?.31f:.154f):.075f,torn?(k==0?2:29):(k==0?1:39),.95f,alpha);
            for(int j=0;j<=44;j++){
                float u=j/44f;
                float turn=Sin(2*PI*u+.3f*Sin(clock*6))*Sin(PI*u);
                s.Add(Vector3.Lerp(p,q,u)+side*(turn*(.43f+.05f*k)+.11f*k+.06f*Sin(13*u)),u);
            }
            s.Redraw();
        }
    }
    void Scars(Vector3 p,int count,bool burst,float t){
        for(int n=0;n<count;n++){
            float z=Repeat(n*.618f+p.z*.13f,1);
            var dir=Rot(Vector3.right,-17-53*z);
            var c=p+P((n-2)*.12f,.26f*Sin(5*n));
            var v=dir*((burst?4.3f+3*t:.52f)*(.65f+.58f*z));
            float w=(burst?.35f:.081f)*(.64f+z);
            Wisp(c-v,c+v,w,2,1-t,.07f);
            if(burst)Wisp(c-v*1.23f,c+v*.8f,w*.62f,-1,1-t,.12f,2997);
        }
    }
    void Wall(Vector3 p,Vector3 d,float t){
        var side=Rot(d,90);
        for(int j=0;j<5;j++){
            var s=Ink(.72f-j*.061f,j==0?5:j==1||j==3?29:-1,.97f,1-t*t,2994+j);
            for(int i=0;i<=48;i++){
                float u=i/48f,h=Sin(u*PI);
                s.Add(p+side*((2*u-1)*(2+j*.23f+2*t))+d*(h*(1+2*t)-.2f*j)+Vector3.up*(.27f+h*j*.25f),u);
            }
            s.Redraw();
        }
    }
    Material sealInk;
    void Impression(Vector3 p,float t){
        if(!sealInk)sealInk=new Material(Resources.Load<Shader>("AlbumInk")){mainTexture=Stamp(34),renderQueue=2997};
        float drop=Clamp01(t*.46f/.16f),size=5.1f-drop*1.21f;
        wash.SetVector("_Wash",new Vector4(1,.67f,.55f,.92f*(1-t*t)));
        var pose=Matrix4x4.TRS(p+Vector3.up*(.07f+2*(1-drop*drop)),Quaternion.Euler(90,13,0),new Vector3(size,size,1));
        Graphics.DrawMesh(leafMesh,pose,sealInk,0,cam,0,wash,false,false);
        if(drop>=1)Wall(p,Vector3.right,t);
    }
}
