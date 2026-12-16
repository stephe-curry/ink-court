using UnityEngine;
using System.IO;
using System.Runtime.InteropServices;
using static UnityEngine.Mathf;
using Watch=System.Diagnostics.Stopwatch;
public partial class Court {
    [DllImport("MetalTime")] static extern System.IntPtr PaintMarker();
    [DllImport("MetalTime")] static extern double Millis();
    sealed class Print {
        readonly Material field=new(Resources.Load<Shader>("InkMarbling")),pen=new(Resources.Load<Shader>("PaintStroke"));
        readonly Texture2D paper=Resources.Load<Texture2D>("Court");
        readonly CompositionFramer frame=new();
        readonly RenderTexture under,layer;
        public readonly RenderTexture result;
        public float initial;
        public double framing;
        public static Texture2D Read(RenderTexture rt,bool alpha=false){
            var prev=RenderTexture.active;RenderTexture.active=rt;
            var pic=new Texture2D(rt.width,rt.height,alpha?TextureFormat.RGBA32:TextureFormat.RGB24,false);
            pic.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            RenderTexture.active=prev;return pic;
        }
        public Print(PaintComposer a,bool mono,int width){
            int work=width==960?1920:width;
            under=new(work,work*9/16,0,RenderTextureFormat.ARGB32);
            layer=work==width?null:new RenderTexture(work,work*9/16,0,RenderTextureFormat.ARGB32);
            result=new(width,width*9/16,0,RenderTextureFormat.ARGB32);
            field.SetVectorArray("_Pool",a.pools);field.SetVectorArray("_Route",a.routes);
            field.SetVectorArray("_Hit",a.hits);field.SetVectorArray("_Ink",a.inks);
            field.SetVectorArray("_Force",a.forces);field.SetVectorArray("_Shape",a.shape);
            field.SetVector("_Accent",a.accent);field.SetInt("_N",a.count);field.SetInt("_H",a.log.h);
            foreach(var mat in new[]{field,pen}){
                mat.SetFloat("_Seed",a.grain);mat.SetFloat("_Mono",mono?1:0);
                mat.SetFloat("_Empty",a.empty?1:0);mat.SetVector("_Media",a.media);
                mat.SetVector("_Frame",frame.frame);
            }
            var sw=Watch.StartNew();
            var thumb=RenderTexture.GetTemporary(64,36,0,RenderTextureFormat.ARGB32);
            Color32[] Probe(){
                var prev=RenderTexture.active;
                Graphics.Blit(paper,thumb,field);
                var img=Read(thumb,true);var pixels=img.GetPixels32();Destroy(img);
                RenderTexture.active=prev;return pixels;
            }
            float radius=1.62f;
            field.SetFloat("_Seed",1);field.SetInt("_N",0);field.SetFloat("_TimeArt",1);
            for(int k=0;k<4;k++){
                field.SetFloat("_Radius",radius);
                float area=0;foreach(var c in Probe())if(c.a>25)area++;
                initial=area/2304;
                if(a.empty||Abs(initial-.31f)<.035f)break;
                radius*=Clamp(Pow(.31f/Max(initial,.01f),.65f),.6f,1.8f);
            }
            field.SetInt("_N",a.count);field.SetFloat("_TimeArt",2.2f);
            frame.Choose(Probe(),a);field.SetFloat("_Seed",a.grain);
            RenderTexture.ReleaseTemporary(thumb);
            framing=sw.Elapsed.TotalMilliseconds;
            frame.Build(a,mono);
            field.SetVector("_Frame",frame.frame);pen.SetVector("_Frame",frame.frame);
            pen.mainTexture=under;
        }
        public void Draw(float time,bool measure=false){
            var prev=RenderTexture.active;
            field.SetFloat("_TimeArt",time);pen.SetFloat("_TimeArt",time);
            if(measure)GL.IssuePluginEvent(PaintMarker(),0);
            Graphics.Blit(paper,under,field);Graphics.Blit(under,layer??result);
            RenderTexture.active=layer??result;
            GL.PushMatrix();GL.LoadOrtho();pen.SetPass(0);Graphics.DrawMeshNow(frame.mesh,Matrix4x4.identity);GL.PopMatrix();
            if(layer)Graphics.Blit(layer,result);
            if(measure)GL.IssuePluginEvent(PaintMarker(),1);
            RenderTexture.active=prev;
        }
        public void Save(string name,bool raw=false){
            var pic=Read(result);
            string path=Path.Combine(output,name);
            File.WriteAllBytes(path+".png",pic.EncodeToPNG());
            if(raw)File.WriteAllBytes(path+".rgb",pic.GetRawTextureData());
            Destroy(pic);
        }
        public void Dispose(){
            if(layer){layer.Release();Destroy(layer);}
            under.Release();result.Release();Destroy(under);Destroy(result);Destroy(field);Destroy(pen);Destroy(frame.mesh);
        }
    }
    void WarmPaper(){
        var blank=new Print(new PaintComposer(log,paintSeed),false,64);
        blank.Draw(0);blank.Dispose();
    }
    Print art;
    partial void CleanupPaint(){art?.Dispose();art=null;}
    partial void Reveal(float seconds){
        art??=new Print(new PaintComposer(log,paintSeed),false,1280);
        if(seconds<=2.26f)art.Draw(Min(2.2f,seconds));
    }
    partial void SaveArt(){
        Directory.CreateDirectory(Path.Combine(output,"Saved"));
        var hd=new Print(new PaintComposer(log,paintSeed),false,2048);
        hd.Draw(Min(settling,2.2f));
        hd.Save("Saved/"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        hd.Dispose();
    }
    partial void Export(int mode){
        Directory.CreateDirectory(output);
        var state=Random.state;
        foreach(int seed in new[]{11,27,53,89,137,211}){
            foreach(bool mono in new[]{false,true}){
                if(mono&&seed>89)continue;
                string id=$"{(mono?"A":"B")}_P{mode}_{seed}";
                var a=new PaintComposer(log,seed);
                var sw=Watch.StartNew();
                for(int j=0;j<8;j++)a=new PaintComposer(log,seed);
                double cpu=sw.Elapsed.TotalMilliseconds/8;
                var print=new Print(a,mono,960);
                print.Draw(2.2f);Destroy(Print.Read(print.result));
                print.Draw(2.2f,true);print.Save(id,true);
                Debug.Log($"ART {id} {cpu:F5} {Millis():F5} {print.initial:F5} {a.count} {a.bones.Count+(a.empty?0:1)} {print.framing:F4} {a.energy:F2}");
                if(mode==4&&seed==27&&!mono)foreach(int t in new[]{0,4,8,12,16,22}){
                    print.Draw(t*.1f);print.Save("T"+t);
                }
                print.Dispose();
            }
        }
        if(mode==4){paintSeed=27;settling=2.2f;Reveal(settling);SaveArt();CleanupPaint();}
        if(!state.Equals(Random.state))Debug.LogError("Paint RNG drift");
    }
}
