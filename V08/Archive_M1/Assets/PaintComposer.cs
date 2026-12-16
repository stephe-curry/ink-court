using UnityEngine;
using static UnityEngine.Mathf;
using static CombatPaintLog;
using System.Collections.Generic;

sealed class PaintComposer {
    public readonly Vector4[] forces=new Vector4[32],shape=new Vector4[32],inks=new Vector4[6],
        pools=new Vector4[6],routes=new Vector4[12],hits=new Vector4[16];
    public Vector4 accent,media;
    public int count,last=-1;
    public readonly List<int> bones=new(8);
    public readonly int[] repeat=new int[112];
    public float grain,energy;
    public CombatPaintLog log;
    public bool empty=>log.h==0;
    static Vector4 Pair(Vector2 a,Vector2 b)=>new(a.x,a.y,b.x,b.y);
    static Vector4 Lch(float l,float c,float h){
        float a=c*Cos(h*Deg2Rad),b=c*Sin(h*Deg2Rad);
        float Cub(float x)=>x*x*x;
        float x=Cub(l+.39633778f*a+.21580376f*b),y=Cub(l-.10556135f*a-.06385417f*b),z=Cub(l-.08948418f*a-1.29148555f*b);
        return new(Clamp(4.07674f*x-3.30771f*y+.23097f*z,.003f,1),Clamp(-1.26844f*x+2.60976f*y-.34132f*z,.003f,1),
            Clamp(-.0042f*x-.70342f*y+1.70761f*z,.003f,1),1);
    }
    static readonly int[] seeds={11,27,53,89,137,211};
    static readonly Vector3[] hues={new(303,41,59),new(185,86,36),new(258,207,85),new(147,104,58),new(246,180,27),new(213,72,43)};
    public PaintComposer(CombatPaintLog data,int seed){
        log=data;
        var rng=new System.Random(seed);
        float J()=>2*(float)rng.NextDouble()-1;
        int f=System.Array.IndexOf(seeds,seed);
        var hue=hues[f<0?rng.Next(6):f]+Vector3.one*(J()*11);
        grain=20+J()*18;
        accent=Lch(.7f,.21f,hue.z);
        int[] guest=new int[6];
        for(int i=0;i<data.h;i++){
            var a=data.hits[i];var p=XY(a.pos);
            hits[i]=Pair(p,p+a.push*.103f);guest[Max(0,a.order-1)]=a.id;
            if(a.order>0)pools[a.order-1]=hits[i];
        }
        for(int i=0;i<6;i++){
            bool bridge=i==1||i==4;
            inks[i]=Lch((bridge?.77f:i==0?.38f:i==3?.6f:i==2?.48f:.32f)+J()*.034f,
                (f==5?.054f:bridge?.111f:.127f)+.011f*J(),(bridge?hue.y:hue.x)+4*J());
            Vector2 R(int j){
                var uv=data.route[guest[i]*4+j];
                return uv==Vector2.zero?(Vector2)pools[i]:XY(uv);
            }
            routes[i*2]=Pair(R(0),R(1));routes[i*2+1]=Pair(R(2),R(3));
        }
        float[] score=new float[112],dist=new float[112];
        int[] prev={-1,-1,-1,-1,-1,-1,-1,-1};
        int active=0,dash=0,iai=0,heavy=0,draw=-1;
        var cuts=data.cuts;
        for(int i=0;i<data.n;i++){
            var a=cuts[i];int m=a.move;
            if(a.count<2)continue;
            if(m==7)dash++;else if(m>=5)iai++;else if(m>=2)heavy++;
            int j=prev[m];
            float s=a.kill>0?5:m>=2&&m<=6?3:a.Full?2.5f:a.Hit?1.5f:m==7?1:.3f;
            if(i==0||i==data.n-1)s+=.65f;
            // Adjacent in a move track, within one three-cut cycle.
            if(j>=0&&i-j<=3&&(XY(a.center)-XY(cuts[j].center)).sqrMagnitude<.2025f&&Vector2.Dot(a.dir,cuts[j].dir)>.906308f){
                repeat[i]=repeat[j];repeat[j]=0;s=Max(s,score[j]);
                if(j==last)last=i;
            }else active++;
            prev[m]=i;repeat[i]++;score[i]=s;dist[i]=500;
            if(a.kill==6)last=i;
            if(m==5||m==6)draw=i;
        }
        int n=Max(1,data.n);
        float imp=.13f+(n-dash-iai+heavy*.5f)/n,water=.32f+3f*dash/n+.45f*iai/n,ink=.24f+1.7f*iai/n+3f/n;
        media=new Vector4(imp,water,ink,0)/(imp+water+ink);
        bool[] picked=new bool[112];
        for(int k=0;k<Min(32,active);k++){
            int best=-1;float high=-1;
            for(int i=0;i<n;i++)if(repeat[i]>0&&!picked[i]){
                float value=i==last?1000:i==draw?900:score[i]*(.9f+Sqrt(dist[i]));
                if(value>high){best=i;high=value;}
            }
            picked[best]=true;
            for(int i=0;i<n;i++)if(repeat[i]>0)
                dist[i]=Min(dist[i],(XY(cuts[best].center)-XY(cuts[i].center)).sqrMagnitude);
        }
        for(int k=0;k<Min(empty?3:7,active);k++){
            int best=-1;float high=-1;
            for(int i=0;i<n;i++)if(picked[i]&&!bones.Contains(i)){
                float v=i==last?100:i==draw?90:score[i]+.01f*i/n;
                if(v>high){high=v;best=i;}
            }
            bones.Add(best);
        }
        bones.Sort();
        for(int i=0;i<n;i++)if(picked[i]){
            var a=cuts[i];int m=a.move;
            Vector2 c=XY(a.center),end=data.Point(i,a.count-1);
            float z=(.52f+score[i]*.235f)*(1+Log(repeat[i]));
            float len=0;
            for(int j=1;j<a.count;j++)len+=Vector2.Distance(data.Point(i,j),data.Point(i,j-1));
            energy+=z*len;
            if(m>=5){
                forces[count]=Pair(data.Point(i,0),end);
                shape[count]=new(z*1.5f,m==7?.55f:.32f,0,0);
            }else{
                forces[count]=Pair(c,a.dir);
                shape[count]=new(m==1?-z:z,.29f+.055f*m,2.04f+.12f*m,m==2? -2:-.45f);
            }
            count++;
        }
        float factor=Clamp(energy,55,110)/Max(.01f,energy);
        for(int i=0;i<count;i++)shape[i].x*=factor;
        energy*=factor;
    }
}
