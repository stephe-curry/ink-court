using UnityEngine;
using static UnityEngine.Mathf;
using static CombatPaintLog;
using System.Collections.Generic;
sealed class CompositionFramer {
    public Vector4 frame=new(0,0,24,13.5f);
    public Vector2 stamp;
    public Vector4 mount=new(.5f,.5f,1,1);
    public Vector2 Map(Vector2 point)=>new(mount.x+(point.x-frame.x)*mount.z/frame.z,mount.y+(point.y-frame.y)*mount.w/frame.w);
    public float white;
    readonly List<Vector3> vertices=new();
    readonly List<Vector2> uvs=new(),attrib=new();
    readonly List<int> indices=new();
    public readonly Mesh mesh=new();
    public void Choose(Color32[] pixels,PaintComposer art){
        var l=art.log;
        var min=XY(l.close);var max=min;
        if(art.empty)min=max=Vector2.zero;
        foreach(int j in art.bones)for(int i=0;i<l.cuts[j].count;i++){
            Vector2 p=l.Point(j,i);min=Vector2.Min(min,p);max=Vector2.Max(max,p);
        }
        float ratio=art.layout==0?16/9.5f:art.layout==1?4/3f:.75f;
        float h=.84f;
        mount=new(.5f,.533f,h*ratio*9/16,h);
        float best=float.NegativeInfinity;
        Vector2 anchor=(min+max)*.5f;
        bool corner=Abs(anchor.x)>4.5f&&Abs(anchor.y)>2;
        var bias=new Vector2(art.drift*.087f,art.wind.y*.154f);
        var focus=anchor*.59f+art.wind.x*Vector2.right*.45f;
        for(int k=0;k<21;k++){
            float height=8.6f+.52f*(k%7);
            if(art.count>24)height+=1.35f;
            if(art.empty)height=.84f*11.7f/1.31f;
            Vector2 sz=new Vector2(ratio,1)*height;
            sz*=Max(1,Max((max.x-min.x+.72f)/sz.x,(max.y-min.y+.72f)/sz.y));
            Vector2 center=focus+Vector2.Scale(sz,bias+new Vector2(.044f*(k/7-1),0));
            if(art.empty)center=anchor+Vector2.Scale(sz,new Vector2(.125f*Sign(art.drift),.087f*Sign(art.wind.y)));
            center.x=Clamp(center.x,max.x+.35f-sz.x/2,min.x-.35f+sz.x/2);
            center.y=Clamp(center.y,max.y+.35f-sz.y/2,min.y-.35f+sz.y/2);
            float w=0,d=0,mid=0,total=0,m=0,x=0,y=0,edge=0;
            for(int i=0;i<2304;i++){
                float u=(((i%64+.5f)/64-.5f)*24-center.x)/sz.x+.5f;
                float v=(((i/64+.5f)/36-.5f)*13.5f-center.y)/sz.y+.5f;
                if(u<0||u>1||v<0||v>1)continue;
                var c=pixels[i];float a=(1-(c.r*.21f+c.g*.72f+c.b*.07f)/255)*c.a/255f;
                if(c.a<25)w++;else if(a>.57f)d++;else mid++;
                m+=a;x+=u*a;y+=v*a;total++;
                if(u<.02f||v<.02f||u>.98f||v>.98f)edge+=a;
            }
            m=Max(m,.001f);float target=corner?.255f:.14f;
            float rank=-Abs(w/total-(art.style==2?.56f:.43f))-.23f*Abs(d/total-.13f)-.25f*Abs(mid/total-.3f)
                -.53f*(Abs(Abs(x/m-.5f)-target)+Abs(Abs(y/m-.5f)-target))-edge/total;
            if(rank>best){best=rank;frame=new(center.x,center.y,sz.x,sz.y);white=w/total;}
        }
        float low=float.PositiveInfinity;
        for(int k=0;k<4;k++){
            var pos=(Vector2)frame+new Vector2((k%2==0?-1:1)*frame.z*.425f,(k<2?-1:1)*frame.w*.407f);
            float sum=0;
            for(int i=0;i<2304;i++){
                var q=new Vector2((i%64-31.5f)*.375f,(i/64-17.5f)*.375f);
                sum+=pixels[i].a/(1+(q-pos).sqrMagnitude);
            }
            foreach(int b in art.bones)for(int j=0;j<l.cuts[b].count;j++)
                sum+=1000/(.1f+(l.Point(b,j)-pos).sqrMagnitude);
            if(sum<low){low=sum;stamp=pos;}
        }
    }
    void Ribbon(Vector2[] path,float width,float start,float span,int type){
        int n=(path.Length-1)*8;
        Vector2 Point(int j)=>path[Clamp(j,0,path.Length-1)];
        Vector2 At(int i){
            int j=i/8;float t=i%8/8f;
            var a=Point(j-1);var b=Point(j);var c=Point(j+1);var d=Point(j+2);
            return b+t*.5f*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        }
        for(int i=0;i<=n;i++){
            float u=(float)i/n;
            var p=At(i);var normal=Vector2.Perpendicular((At(Min(i+1,n))-At(Max(i-1,0))).normalized);
            float r=type==3?width:width*(.05f+Pow(Max(0,Sin(PI*u)),.53f)*(1.37f-.98f*u+.15f*Sin(16*u)));
            int k=vertices.Count;
            for(int j=-1;j<=1;j+=2){vertices.Add(p+normal*r*j);uvs.Add(new(u,j));attrib.Add(new(start+span*u,type));}
            if(i>0){indices.Add(k-2);indices.Add(k);indices.Add(k-1);indices.Add(k-1);indices.Add(k);indices.Add(k+1);}
        }
    }
    public void Build(PaintComposer art,bool mono){
        var l=art.log;int index=0;
        foreach(int j in art.bones){
            var a=l.cuts[j];var path=new List<Vector2>();
            for(int i=0;i<a.count;i++)if(i==0||l.Point(j,i)!=l.Point(j,i-1))path.Add(l.Point(j,i));
            if(path.Count<2)continue;
            for(int i=1;i<path.Count-1;i++)path[i]=(path[i-1]+4*path[i]+path[i+1])/6;
            float w=art.empty?(a.move==2?.208f:.022f)*(1+Log(art.repeat[j])):(art.style==2?.109f:.076f);
            Ribbon(path.ToArray(),w*(.85f+art.media.z),1.08f+.45f*index++/art.bones.Count,.31f,j==art.last?1:0);
        }
        if(!art.empty){
            var c=XY(l.close);var dir=l.dir;
            Ribbon(new[]{c+dir*1.18f,c+.42f*dir+.14f*Vector2.Perpendicular(dir),c-.27f*dir},.058f,1.74f,.22f,1);
        }
        if(!mono){
            float unit=frame.z/(960*mount.z);
            Ribbon(new[]{stamp-Vector2.right*5*unit,stamp+Vector2.right*5*unit},5*unit,2.06f,0,3);
        }
        mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetUVs(1,attrib);mesh.SetTriangles(indices,0);
    }
}
