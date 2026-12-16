using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    readonly List<Vector3> cracks=new(),routeInk=new();
    readonly List<(Vector3 p,bool crit)> flowers=new();
    bool stationaryStudy;
    void Track(Vector3 a,Vector3 b){
        if(routeInk.Count==0)routeInk.Add(a);
        if((b-routeInk[^1]).sqrMagnitude>.025f)routeInk.Add(b);
    }
    IEnumerator PlumTests(){
        Directory.CreateDirectory(Out(""));source.mute=true;
        using var log=new StreamWriter(Out("plum.csv"));
        log.WriteLine("script,event,x,z,crit");
        for(int j=0;j<5;j++){
            Random.InitState(27);LoadSet(0);clock=0;
            cracks.Clear();routeInk.Clear();flowers.Clear();aim=Vector3.right;
            stationaryStudy=j==0;
            if(j==0){
                Wave(1);mob[0].p=P(0,-5);mob[0].wait=500;
                for(int i=0;i<100;i++){
                    Begin(0);approach=0;
                    for(int k=0;k<10;k++)Simulate(1/30f,Vector3.zero,false);
                    if(i%10==0)yield return null;
                }
            }else if(j==1){
                Wave(12);
                var goals=new[]{P(-7,4),P(6,5),P(7,-4),P(-6,-4),P(-5,3),P(5,-3)};
                for(int i=0;i<410&&!ended;i++){
                    aim=Unit(goals[i/70]-me.p);
                    if(i%55==0)Evade(aim);
                    if(i%28==12&&attack<=0&&dash<=0){aim=Rot(aim,i*91);Begin(i%3);}
                    Simulate(1/30f,aim,false);
                    if(i%55==0)yield return null;
                }
            }else if(j<4){
                Wave(j==2?5:3);me.p=j==2?P(-7.7f,-4.9f):P(-5,-2);
                aim=Unit(P(1,.44f));
                for(int i=0;i<mob.Count;i++){
                    var f=mob[i];f.p=me.p+aim*(j==2?1+i*.49f:1.7f+i*2.2f)+Rot(aim,90)*(i%2==0?.21f:-.31f);f.wait=5;
                }
                Begin(j==2?5:6);
                for(int i=0;i<22;i++)Simulate(1/60f,Vector3.zero,false);
            }else{
                Wave(12);for(int i=0;i<108;i++)Simulate(1/30f,Vector3.zero,false);
                for(int i=0;i<920&&!ended;i++){
                    if(i%92==5&&Near(me.p) is Fighter e)Evade(Unit(e.p-me.p));
                    Bot(i,0);if(i%90==0)yield return null;
                }
            }
            foreach(var p in routeInk)log.WriteLine($"P{j},move,{p.x},{p.z},");
            foreach(var f in flowers)log.WriteLine($"P{j},kill,{f.p.x},{f.p.z},{f.crit}");
            foreach(var p in cracks)log.WriteLine($"P{j},hurt,{p.x},{p.z},");
            Test("plum P"+j,flowers.Count==kills&&routeInk.Count>0);
            Debug.Log($"P{j} path={routeInk.Count} flowers={flowers.Count} cracks={cracks.Count}");
            new AlbumLeaf().Save(Out($"plum_P{j}.png"),routeInk,flowers,cracks);
            yield return null;
        }
        Debug.Log("PLUM COMPLETE errors="+errors);Application.Quit(errors==0?0:2);
    }
    sealed class AlbumLeaf {
        readonly System.Random rng=new(27);
        readonly Color32[] paper=new Color32[960*540];
        readonly Color black=new(.14f,.14f,.13f),cinnabar=new(.69f,.12f,.07f);
        float R()=> (float)rng.NextDouble();
        Vector2 At(Vector3 p)=>new(480+46*p.x,270+37*p.z);
        Vector2 Dir(float t)=>new(Cos(t),Sin(t));
        void Dot(Vector2 p,float r,Color color,float opacity){
            for(int y=Max(0,(int)(p.y-r-1));y<=Min(539,p.y+r+1);y++)
            for(int x=Max(0,(int)(p.x-r-1));x<=Min(959,p.x+r+1);x++){
                float a=Clamp01(r+.4f-(new Vector2(x,y)-p).magnitude);
                if(a>0){int k=x+y*960;paper[k]=Color.Lerp(paper[k],color,a*opacity*(.72f+.28f*R()));}
            }
        }
        void Line(Vector2 a,Vector2 b,float w,float tail,float op){
            int steps=Max(1,CeilToInt((a-b).magnitude));
            for(int i=0;i<=steps;i++){
                float t=i/(float)steps;
                var p=Vector2.Lerp(a,b,t)+Dir(R()*6.28f)*R()*.7f;
                Dot(p,Lerp(w,tail,t)*(.7f+.48f*R()),black,op);
            }
        }
        void Blossom(Vector2 p,bool red){
            float turn=R()*6;
            for(int i=0;i<5;i++){
                float a=turn+i*1.257f;var center=p+Dir(a)*8;
                Dot(center,7,new Color(.99f,.974f,.91f),.82f);
                for(int k=0;k<22;k++){
                    var pos=center+Dir(a-2.15f+k*.207f)*(6.4f+R());
                    Dot(pos,.45f+R()*.72f,black,.56f);
                }
                Line(p,p+Dir(a+.22f)*5,.65f,.26f,.48f);
                Dot(p+Dir(a+.22f)*5,1,black,.8f);
            }
            Dot(p,red?3.6f:1.42f,red?cinnabar:black,1);
        }
        public void Save(string file,List<Vector3> path,List<(Vector3 p,bool crit)> kills,List<Vector3> hurt){
            for(int i=0;i<paper.Length;i++){
                float f=R()*.034f+Mathf.PerlinNoise(i%960*.016f,i/960*.013f)*.026f;
                paper[i]=new Color(.992f-f,.969f-f,.894f-f);
            }
            for(int i=1;i<path.Count;i++){
                var a=At(path[i-1]);var b=At(path[i]);float width=1.3f+2.5f*(1-i/(float)path.Count);
                Line(a,b,width,width*.89f,.23f);
                if(i>=2&&Vector3.Angle(path[i]-path[i-1],path[i-1]-path[i-2])>38){
                    Dot(a,width+1.5f,black,.61f);
                    Line(a,a+Dir(i*1.47f)*14,2,.3f,.38f);
                }
            }
            if(path.Count==1)Dot(At(path[0]),4,black,.7f);
            foreach(var k in kills){
                Vector2 p=At(k.p),basePt=At(path[0]);
                foreach(var v in path)if((At(v)-p).sqrMagnitude<(basePt-p).sqrMagnitude)basePt=At(v);
                var bend=Vector2.Lerp(basePt,p,.58f)+new Vector2(-6+R()*12,6+R()*15);
                Line(basePt,bend,2.3f,1,.34f);Line(bend,p,1.3f,.5f,.46f);
                Line(bend,bend+(p-basePt).normalized*13+Vector2.up*15,1,.22f,.51f);
            }
            foreach(var k in hurt){
                var p=At(k);var a=p+Dir(R()*3)*22;
                Line(p,a,3,1.7f,.86f);Line(a,a+new Vector2(-10,7),1.6f,.36f,.9f);
            }
            foreach(var k in kills)Blossom(At(k.p),k.crit);
            for(int x=0;x<21;x++)for(int y=0;y<24;y++)
                if(x<2||x>18||y<2||y>21||x%6<2&&y>4&&y<20||y%7==3&&x>3&&x<17)
                    if(R()>.06f)paper[897+x+(39+y)*960]=cinnabar;
            var tex=new Texture2D(960,540,TextureFormat.RGBA32,false);
            tex.SetPixels32(paper);tex.Apply();File.WriteAllBytes(file,tex.EncodeToPNG());Destroy(tex);
        }
    }
}
