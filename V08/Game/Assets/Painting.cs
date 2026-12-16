using UnityEngine;
using System.IO;
using System.Runtime.InteropServices;
using static UnityEngine.Mathf;
using Watch=System.Diagnostics.Stopwatch;
public partial class Court {
    [DllImport("MetalTime")] static extern System.IntPtr PaintMarker();
    [DllImport("MetalTime")] static extern double Millis();
    sealed class Print {
        readonly Material field=new(Resources.Load<Shader>("InkMarbling")),pen=new(Resources.Load<Shader>("PaintStroke")),source=new(Resources.Load<Shader>("SourceField"));
        readonly Texture2D paper=Resources.Load<Texture2D>("Court");
        readonly CompositionFramer frame=new();
        readonly RenderTexture pigments=RT(512);
        static RenderTexture atlas;
        static Mesh grid,deposits;
        public RenderTexture result,hd;
        public Vector2 hero;
        public float initial;
        public double framing,bake;
        public bool frozen;
        static RenderTexture RT(int w)=>new(w,w*9/16,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        static Mesh Grid(int w,int h){
            var points=new Vector3[(w+1)*(h+1)];
            var tris=new int[w*h*6];
            int t=0;
            for(int y=0;y<=h;y++)for(int x=0;x<=w;x++){
                int k=y*(w+1)+x;
                points[k]=new((float)x/w,(float)y/h,0);
                if(x<w&&y<h){
                    tris[t++]=k;tris[t++]=k+1;tris[t++]=k+w+1;
                    tris[t++]=k+1;tris[t++]=k+w+2;tris[t++]=k+w+1;
                }
            }
            return new Mesh{vertices=points,triangles=tris};
        }
        static void Init(){
            if(grid)return;
            grid=Grid(192,108);deposits=Grid(80,45);
            atlas=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){wrapMode=TextureWrapMode.Repeat};
            var mat=new Material(Resources.Load<Shader>("GrainAtlas"));
            var prev=RenderTexture.active;Graphics.Blit(null,atlas,mat);RenderTexture.active=prev;Destroy(mat);
        }
        public static Texture2D Read(RenderTexture rt,bool alpha=false){
            var prev=RenderTexture.active;RenderTexture.active=rt;
            var pic=new Texture2D(rt.width,rt.height,alpha?TextureFormat.RGBA32:TextureFormat.RGB24,false);
            pic.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            RenderTexture.active=prev;return pic;
        }
        static void Mark(int end)=>GL.IssuePluginEvent(PaintMarker(),end);
        public Print(PaintComposer a,bool mono,int width,bool measure=false){
            Init();result=RT(width);
            source.SetVectorArray("_Pool",a.pools);source.SetVectorArray("_Route",a.routes);
            var hitOrigin=new Vector4[4];var hitY=new Vector4[4];var hitXDir=new Vector4[4];var hitYDir=new Vector4[4];var hitLength=new Vector4[4];
            for(int i=0;i<16;i++){
                var h=a.hits[i];var delta=new Vector2(h.z-h.x,h.w-h.y);
                int j=i/4,k=i%4;hitOrigin[j][k]=i<a.log.h?h.x:40;hitY[j][k]=h.y;
                hitXDir[j][k]=delta.normalized.x;hitYDir[j][k]=delta.normalized.y;hitLength[j][k]=delta.magnitude;
            }
            source.SetVectorArray("_HX",hitOrigin);source.SetVectorArray("_HY",hitY);
            source.SetVectorArray("_HDX",hitXDir);source.SetVectorArray("_HDY",hitYDir);source.SetVectorArray("_HL",hitLength);
            source.SetVectorArray("_Color",a.inks);
            Vector2 lo=new(40,40),hi=-lo;
            foreach(var line in a.pools)Expand(line);
            foreach(var line in a.routes)Expand(line);
            for(int i=0;i<a.log.h;i++)Expand(a.hits[i]);
            void Expand(Vector4 line){
                Vector2 x=line,y=new(line.z,line.w);
                lo=Vector2.Min(lo,Vector2.Min(x,y));hi=Vector2.Max(hi,Vector2.Max(x,y));
            }
            float margin=1.95f*a.radius+1;
            source.SetVector("_Bounds",new Vector4(lo.x-margin,lo.y-margin,hi.x+margin,hi.y+margin));
            source.SetVectorArray("_Spread",a.spread);
            var km=new Vector4[6];
            for(int i=0;i<6;i++)for(int j=0;j<3;j++){
                float c=a.inks[i][j];km[i][j]=(1-c)*(1-c)/(2*c);
            }
            source.SetVectorArray("_Ink",km);
            source.SetVector("_Accent",a.accent);source.SetInt("_H",a.log.h);source.SetFloat("_Radius",a.radius);
            field.SetVectorArray("_Force",a.forces);field.SetVectorArray("_Shape",a.shape);
            field.SetInt("_N",a.empty?0:a.count);
            foreach(var mat in new[]{field,pen,source}){
                mat.SetFloat("_Seed",a.grain);mat.SetFloat("_Mono",mono?1:0);
                mat.SetFloat("_Empty",a.empty?1:0);mat.SetFloat("_Style",a.style);
                mat.SetVector("_Wind",a.wind);mat.SetTexture("_Atlas",atlas);
                mat.SetVector("_Frame",frame.frame);mat.SetVector("_Mount",frame.mount);
            }
            field.mainTexture=pen.mainTexture=paper;
            var prev=RenderTexture.active;
            pigments.Create();
            if(measure)Mark(0);
            RenderTexture.active=pigments;
            GL.PushMatrix();GL.LoadOrtho();source.SetPass(0);
            Graphics.DrawMeshNow(deposits,Matrix4x4.identity);GL.PopMatrix();
            if(measure)Mark(1);
            RenderTexture.active=prev;
            field.SetTexture("_Field",pigments);
            var sw=Watch.StartNew();
            var thumb=RenderTexture.GetTemporary(64,36,0,RenderTextureFormat.ARGB32);
            Draw(2.2f,thumb,false,true);
            var img=Read(thumb,true);var pixels=img.GetPixels32();Destroy(img);
            if(measure)bake=Millis();
            foreach(var c in pixels)if(c.a>25)initial+=1f/2304;
            frame.Choose(pixels,a);
            RenderTexture.ReleaseTemporary(thumb);
            framing=sw.Elapsed.TotalMilliseconds;
            frame.Build(a,mono);
            hero=frame.Map(CombatPaintLog.XY(a.log.close));
            foreach(var mat in new[]{field,pen}){mat.SetVector("_Frame",frame.frame);mat.SetVector("_Mount",frame.mount);}
        }
        public void Draw(float time,RenderTexture target=null,bool measure=false,bool probe=false){
            var prev=RenderTexture.active;
            field.SetFloat("_TimeArt",time);pen.SetFloat("_TimeArt",time);
            if(measure)Mark(0);
            RenderTexture.active=target??result;
            GL.PushMatrix();GL.LoadOrtho();field.SetPass(0);Graphics.DrawMeshNow(grid,Matrix4x4.identity);
            if(!probe){pen.SetPass(0);Graphics.DrawMeshNow(frame.mesh,Matrix4x4.identity);}
            GL.PopMatrix();
            if(measure)Mark(1);
            RenderTexture.active=prev;
        }
        public double TimeGPU(RenderTexture target){
            Draw(2.2f,target);Destroy(Read(target));
            Draw(2.2f,target,true);Destroy(Read(target));
            return Millis();
        }
        public void Freeze(){
            if(frozen)return;
            hd??=RT(2048);Draw(2.2f,hd);frozen=true;
        }
        public void Save(string name,bool raw=false,RenderTexture target=null){
            var pic=Read(target??result);
            string path=Path.Combine(output,name);
            File.WriteAllBytes(path+".png",pic.EncodeToPNG());
            if(raw)File.WriteAllBytes(path+".rgb",pic.GetRawTextureData());
            Destroy(pic);
        }
        public void Dispose(){
            foreach(var rt in new[]{pigments,result,hd})if(rt){rt.Release();Destroy(rt);}
            Destroy(source);Destroy(field);Destroy(pen);Destroy(frame.mesh);
        }
    }
    void WarmPaper(){
        Debug.Log("M2 color "+QualitySettings.activeColorSpace);
        var blank=new Print(new PaintComposer(log,paintSeed),false,64);
        blank.Draw(0);blank.Dispose();
    }
    float savedUntil;
    Print art;
    partial void CleanupPaint(){art?.Dispose();art=null;savedUntil=0;}
    partial void Reveal(float seconds){
        art??=new Print(new PaintComposer(log,paintSeed),false,1280);
        if(seconds<2.2f)art.Draw(seconds);else art.Freeze();
    }
    partial void SaveArt(){
        if(art==null)return;
        Directory.CreateDirectory(Path.Combine(output,"Saved"));
        if(!art.frozen){art.hd??=new RenderTexture(2048,1152,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);art.Draw(settling,art.hd);}
        art.Save("Saved/"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"),false,art.hd);
        savedUntil=Time.unscaledTime+1.5f;
    }
    partial void Export(int mode){
        Directory.CreateDirectory(output);
        var state=Random.state;
        var window=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        foreach(int seed in new[]{11,27,53,89,137,211}){
            foreach(bool mono in new[]{false,true}){
                if(mono&&seed>89)continue;
                string id=$"{(mono?"A":"B")}_P{mode}_{seed}";
                var a=new PaintComposer(log,seed);
                var sw=Watch.StartNew();
                for(int j=0;j<8;j++)a=new PaintComposer(log,seed);
                double cpu=sw.Elapsed.TotalMilliseconds/8;
                var print=new Print(a,mono,960,true);
                double gpu=print.TimeGPU(print.result),gpu720=print.TimeGPU(window);
                print.Save(id,true);
                Debug.Log($"ART {id} {cpu:F5} {gpu:F5} {print.initial:F5} {a.count} {a.bones.Count+(a.empty?0:1)} {print.framing:F4} {a.energy:F2} {a.style} {a.layout} {gpu720:F5} {print.bake:F5}");
                if(mode==4&&seed==27&&!mono)foreach(int t in new[]{0,4,8,12,16,22}){
                    print.Draw(t*.1f);print.Save("T"+t);
                }
                print.Dispose();
            }
        }
        window.Release();Destroy(window);
        if(mode==4){paintSeed=27;settling=2.2f;Reveal(settling);art.Save("collection",true,art.hd);CleanupPaint();}
        if(!state.Equals(Random.state))Debug.LogError("Paint RNG drift");
    }
}
