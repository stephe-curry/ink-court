using UnityEngine;
using static UnityEngine.Mathf;

// Fixed camera axes, in metres. Projecting the tip onto the backdrop also
// preserves its apparent height through camera translations and zoom.
sealed class CourtWash {
    const int W=336,H=216, Scale=14;
    readonly Texture2D sheet;
    readonly Vector3 up;
    readonly Material paper;
    bool dirty;
    int mass;
    Vector2 last;
    public CourtWash(Material bg,Vector3 cameraUp){
        up=cameraUp;paper=bg;
        sheet=new Texture2D(W,H,TextureFormat.R8,false,true){
            name="Court pigment",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        bg.SetTexture("_Wash",sheet);
        bg.SetVector("_PaperScale",new Vector4((float)Scale/W,(float)Scale/H,0,0));
    }
    public void Clear(){
        var pixels=sheet.GetRawTextureData<byte>();
        for(int i=0;i<pixels.Length;i++)pixels[i]=0;
        mass=0;dirty=true;Commit();
        paper.SetFloat("_Settled",0);
    }
    public void Settle(float t)=>paper.SetFloat("_Settled",SmoothStep(0,1,t));
    public void StartCut(){
        last=new Vector2(-100,-100);
        // Age by pigment load rather than elapsed time. Pausing or waiting
        // never erases the painting. Saturated areas cannot accumulate black.
        if(mass<W*H*6)return;
        int factor=RoundToInt(256*Clamp((float)(W*H*10)/mass,.73f,.97f));
        var pixels=sheet.GetRawTextureData<byte>();
        mass=0;
        for(int i=0;i<pixels.Length;i++){
            byte v=(byte)((pixels[i]*factor)>>8);
            pixels[i]=v;mass+=v;
        }
        dirty=true;
    }
    public void Deposit(Vector3 tip,float phase,float width){
        var p=new Vector2(tip.x,Vector3.Dot(tip,up))*Scale+new Vector2(W*.5f-.5f,H*.5f-.5f);
        if((last-p).sqrMagnitude<1.8f&&phase<.99f)return;
        last=p;
        float swell=Sin(PI*phase);
        float r=Scale*width*(.31f+1.06f*swell)*(.89f+.23f*Sin(phase*17));
        int x0=Max(0,FloorToInt(p.x-r)),x1=Min(W-1,CeilToInt(p.x+r));
        int y0=Max(0,FloorToInt(p.y-r)),y1=Min(H-1,CeilToInt(p.y+r));
        float peak=235*(.09f+.91f*swell)*(.83f+.17f*Cos(phase*22)),inv=1/(r*r);
        var pixels=sheet.GetRawTextureData<byte>();
        for(int y=y0;y<=y1;y++){
            float dy=(y-p.y)*(y-p.y);
            for(int x=x0;x<=x1;x++){
                float q=1-((x-p.x)*(x-p.x)+dy)*inv;
                if(q<=0)continue;
                int k=y*W+x;
                int v=(int)(peak*q*q);
                int delta=v-pixels[k];
                if(delta<=0)continue;
                pixels[k]=(byte)v;mass+=delta;dirty=true;
            }
        }
    }
    public void Commit(){
        if(!dirty)return;
        sheet.Apply(false,false);dirty=false;
    }
    public void Dispose()=>Object.Destroy(sheet);
}
