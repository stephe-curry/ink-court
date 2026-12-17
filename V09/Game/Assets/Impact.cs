using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// One transient mesh per burst, including its landing stains.
public sealed class Impact {
    const MeshUpdateFlags FastMesh = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
    struct Drop { public Vector3 v,origin,heading,unit; public float r,land; public Color c; }
    readonly Drop[] drops;
    readonly Mesh mesh=new Mesh();
    readonly GameObject root=new GameObject("Ink | spray");
    readonly Vector3[] verts;
    readonly Color[] colors;
    Vector3 point,forward;
    readonly bool heavy,lean;
    float life;
    readonly Mesh bloom;
    readonly Vector3[] stain;
    readonly Color[] ink;
    readonly Vector3[] contour;
    const int count=52;
    // A wet, irregular pressure mark underneath the heavier impacts.
    void Bleed(){
        float t=Clamp01((age-.055f)/(lean?.62f:density>0?1.145f:.78f));
        float opacity=(lean?.20f:.46f)*SmoothStep(0,1,t*4)*(1-t);
        float scale=.47f+Sqrt(t)*.65f;
        var pigment=Color.Lerp(new Color(.018f,.011f,.016f),dye,density);
        for(int j=0;j<count;j++){
            for(int band=0;band<3;band++){
                int n=3*j+band;
                float radius=band==0?0:band==1?.47f:1;
                stain[n]=contour[j]*(radius*scale);
                ink[n]=pigment;ink[n].a=opacity*(band==0?1:band==1?.48f:0);
            }
        }
        bloom.SetVertices(stain,0,stain.Length,FastMesh);bloom.SetColors(ink,0,ink.Length,FastMesh);
    }
    float age;
    static Material shared,mineralMat;
    Color dye;float density;
    static readonly System.Collections.Generic.Stack<Impact> large=new(),small=new();
    Renderer spray,blotRenderer;
    bool reusable;
    public static Impact Acquire(Vector3 at,Vector3 dir,bool heavy,bool red,int cutIndex=-1,Color dye=default,float density=0){
        var free=heavy?large:small;
        if(free.Count==0)return new Impact(at,dir,heavy,red,false,cutIndex,dye,density,true){reusable=true};
        var fx=free.Pop();
        fx.Reset(at,dir,red,cutIndex,dye,density);
        fx.root.SetActive(true);return fx;
    }
    public static void Warm(){
        var buffer=new Impact[48];
        for(int i=0;i<buffer.Length;i++)buffer[i]=Acquire(Vector3.up,Vector3.right,i<36,false,dye:Color.black,density:.8f);
        foreach(var fx in buffer)fx.Dispose();
    }
    public static void ClearCache(){
        while(large.Count>0)large.Pop().Release();
        while(small.Count>0)small.Pop().Release();
    }
    static float R(float a,float b)=>Random.Range(a,b);
    public Impact(Vector3 at, Vector3 dir,bool heavy,bool red,bool ground=false,int cutIndex=-1,Color dye=default,float density=0,bool lean=false){
        this.lean=lean;this.heavy=heavy;
        drops=new Drop[lean?(heavy?38:20):heavy?58:29];
        if(!shared)shared=new Material(Resources.Load<Shader>("Ink")){renderQueue=3005};
        if(!mineralMat){mineralMat=new Material(shared){renderQueue=2995};mineralMat.SetFloat("_Mask",32);}
        if(heavy){
            bloom=new Mesh();bloom.MarkDynamic();
            var blot=new GameObject("Wash");
            blot.transform.SetParent(root.transform);

            blot.AddComponent<MeshFilter>().sharedMesh=bloom;
            blotRenderer=blot.AddComponent<MeshRenderer>();
            stain=new Vector3[count*3];ink=new Color[count*3];contour=new Vector3[count];
            var idx=new int[count*12];
            for(int j=0;j<count;j++){

                for(int b=0;b<2;b++){
                    int k=j*12+b*6,n=j*3+b,m=(j+1)%count*3+b;
                    idx[k]=n;idx[k+1]=m;idx[k+2]=m+1;idx[k+3]=n;idx[k+4]=m+1;idx[k+5]=n+1;
                }
            }
            bloom.vertices=stain;bloom.triangles=idx;
            bloom.bounds=new Bounds(Vector3.zero,new Vector3(48,32,48));
        }
        mesh.MarkDynamic();
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        spray=root.AddComponent<MeshRenderer>();
        verts=new Vector3[(drops.Length+9)*8];colors=new Color[verts.Length];
        var indices=new int[verts.Length/8*18];
        for(int i=0;i<verts.Length/8;i++){
            int v=i*8,k=i*18;
            for(int j=1;j<7;j++){
                indices[k++]=v;indices[k++]=v+j;indices[k++]=v+j+1;
            }
        }
        mesh.vertices=verts;mesh.triangles=indices;
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(48,32,48));
        Reset(at,dir,red,cutIndex,dye,density,ground);
    }
    void Reset(Vector3 at,Vector3 dir,bool red,int cutIndex,Color dye,float density,bool ground=false){
        point=at;forward=dir;age=0;
        this.dye=dye;this.density=density;life=lean?(density>0?.76f:heavy?.85f:.58f):density>0?1.2f:heavy?2.35f:1.12f;
        spray.sharedMaterial=lean||density>0?mineralMat:shared;
        if(heavy){
            blotRenderer.sharedMaterial=spray.sharedMaterial;
            blotRenderer.transform.position=new Vector3(at.x,.015f,at.z)+dir*.46f;
            var side=Vector3.Cross(dir,Vector3.up);
            for(int j=0;j<count;j++){
                float a=j*2*PI/count;
                float r=.86f+.19f*Sin(a*5+at.x)+.08f*Sin(a*13)+.13f*Sin(a*23+at.z);
                contour[j]=(dir*(Cos(a)*1.22f)+side*Sin(a)*.65f)*r;
            }
        }
        for(int i=0;i<drops.Length;i++){
            float spread=i%4==0?156:47;
            float fan=cutIndex==0?27:cutIndex==1?48:spread;
            float bias=cutIndex==0?-71:cutIndex==1?52:0;
            var d=Quaternion.AngleAxis(bias+R(-fan,fan),Vector3.up)*dir;
            var p=at+d*R(.03f,.55f);
            var v=d*R(.7f,heavy?7:4.8f)+Vector3.up*R(-2,3.2f);
            if(cutIndex==1)v=Vector3.up*3.3f+v*.64f;
            if(cutIndex==0)v.y*=.36f;
            if(heavy&&density>0&&i%3!=0)v*=1.56f;
            float land=(v.y+Sqrt(v.y*v.y+44*p.y))/22;
            var heading=Vector3.ProjectOnPlane(v,Vector3.up);
            drops[i]=new Drop{heading=heading,unit=heading.normalized,v=v,origin=p,land=land,r=(density>0&&heavy&&i%3==1?(lean?1.30f:2.22f):1)*R(.015f,.057f)*(i%7==0?1.39f:.73f),
                c=red&&i%6==0?new Color(.47f,.018f,.006f):new Color(.012f,.008f,.013f)};
        }
        if(ground)age=.14f;
        Tick(0);
    }
    void Speck(int i,Vector3 p,Vector3 along,float w,Color c){
        int n=i*8;
        Vector3 side=Vector3.Cross(along,Vector3.up).normalized*w;
        float tail=i%3==1?.64f:.28f;
        verts[n]=p-along;
        verts[n+1]=p-along*.41f+side*tail;
        verts[n+2]=p+along*.23f+side;
        verts[n+3]=p+along*.68f+side*.71f;
        verts[n+4]=p+along*.88f;
        verts[n+5]=p+along*.63f-side*.74f;
        verts[n+6]=p+along*.15f-side*.93f;
        verts[n+7]=p-along*.49f-side*tail;
        for(int j=0;j<8;j++) colors[n+j]=c;
    }
    public bool Tick(float dt){
        age+=dt;
        if(age>life){Dispose();return true;}
        Commit();
        return false;
    }
    // Integrate at combat frequency but only submit the last visible spray.
    public bool Advance(float dt){
        age+=dt;
        if(age<=life)return false;
        Dispose();return true;
    }
    public void Commit(){
        if(bloom&&(density>0||age<.89f))Bleed();
        for(int i=0;i<drops.Length;i++){
            var d=drops[i];float t=Min(age,d.land);
            Vector3 p=d.origin+d.v*t-Vector3.up*(11*t*t);
            var col=density>0&&i%4!=0?Color.Lerp(d.c,dye,density):d.c;col.a=age>=d.land?(lean?.24f:.42f)*(1-age/life):.94f;
            var heading=d.heading;
            float wet=SmoothStep(0,1,InverseLerp(d.land,d.land+.12f,age));
            Speck(i,p,d.unit*d.r*(1.58f+.35f*wet)+heading*(density>0&&heavy?.079f:.047f)*Clamp01(1-age/.14f),d.r*(1+.42f*wet),col);
        }
        float f=Clamp01(1-age/.066f);
        for(int j=0;j<9;j++){
            var v=Quaternion.AngleAxis(j*41,Vector3.up)*forward;
            float len=(j==0?.63f:(j%2==0?.32f:.19f))*(heavy?1.45f:1);
            Color c=j<3?new Color(1,.88f,.58f,f):new Color(.014f,.009f,.006f,f);
            Speck(drops.Length+j,point+v*(.11f+len*(1-f)),v*len*f*(heavy&&density>0?2.1f:1),.019f*f,c);
        }
        mesh.SetVertices(verts,0,verts.Length,FastMesh);mesh.SetColors(colors,0,colors.Length,FastMesh);
    }
    public void Dispose(){
        var free=heavy?large:small;
        if(!reusable||free.Count>=52){Release();return;}
        root.SetActive(false);free.Push(this);
    }
    void Release(){if(bloom)Object.Destroy(bloom);Object.Destroy(mesh);Object.Destroy(root);}
}

// Shared planar wet-on-wet bloom. Radial bands and fibrous margins only, no sprites.
public sealed class WetBloom {
    readonly Mesh bloom=new Mesh();
    readonly Material ink=new Material(Resources.Load<Shader>("Ink")){renderQueue=2985};
    readonly MaterialPropertyBlock block=new();
    public WetBloom(Color tone){
        const int slices=112,bands=6;
        var v=new Vector3[slices*bands];var c=new Color[v.Length];var idx=new int[slices*(bands-1)*6];
        ink.SetFloat("_Mask",32);
        for(int i=0;i<slices;i++){
            float a=i*PI*2/slices;
            var dir=new Vector3(Cos(a),0,Sin(a));
            float r=1+.123f*Sin(3*a)+.086f*Sin(8*a)+.047f*Cos(19*a)+.034f*Sin(46*a);
            for(int b=0;b<bands;b++){
                int n=i*bands+b;
                float u=b==0?0:b==1?.27f:b==2?.58f:b==3?.78f:b==4?.91f:1;
                v[n]=dir*(u*r);
                c[n]=Color.Lerp(tone,new Color(.009f,.008f,.014f),SmoothStep(0,1,u*1.83f));
                c[n].a=(b==5?0:b==4?.24f:b==3?.43f:b==2?.68f:.96f)*(.85f+.12f*Sin(7*a+b)+.03f*Cos(41*a));
                if(b==bands-1)continue;
                int j=(i*5+b)*6,m=(n+bands)%v.Length;
                idx[j]=n;idx[j+1]=m;idx[j+2]=m+1;idx[j+3]=n;idx[j+4]=m+1;idx[j+5]=n+1;
            }
        }
        bloom.vertices=v;bloom.colors=c;bloom.triangles=idx;
    }
    public void Sheet(Camera camera,Vector3 p,float radius,float opacity,float angle,float squash=.93f){
        block.SetFloat("_Opacity",opacity);
        Graphics.DrawMesh(bloom,Matrix4x4.TRS(p,Quaternion.Euler(0,angle,0),new Vector3(radius,1,radius*squash)),ink,0,camera,0,block,false,false);
    }
    public void Dispose(){Object.Destroy(bloom);Object.Destroy(ink);}
}
