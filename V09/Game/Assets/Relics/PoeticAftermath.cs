using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Two fixed dynamic meshes for dry strokes and washes.
public sealed partial class PoeticAftermath {
    public enum MoteKind : byte {
        MapleDab,
        ApricotDab,
        ReedFlick,
        GoldMote
    }

    struct Bird {
        public bool active;
        public Vector3 origin, dir;
        public float start, life, scale, seed, liftRate, phase;
    }

    struct Mote {
        public bool active;
        public MoteKind kind;
        public Vector3 origin, vel;
        public float start, life, scale, rot, spin, phase, gravity, drag, seed;
        public Color color, accent;
    }

    struct HaloWash {
        public bool active;
        public Vector3 origin;
        public float start, life, r0, r1, seed;
        public Color color;
    }

    sealed class StrokeBatch {
        const int MaxVerts = 8192;
        const int MaxIndices = 16384;
        const MeshUpdateFlags FastUpdate = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
        static readonly Bounds FixedBounds = new Bounds(Vector3.zero, new Vector3(56f, 40f, 56f));

        readonly Vector3[] verts = new Vector3[MaxVerts];
        readonly Vector2[] uv0 = new Vector2[MaxVerts];
        readonly Vector2[] uv1 = new Vector2[MaxVerts];
        readonly Color[] cols = new Color[MaxVerts];
        readonly int[] tris = new int[MaxIndices];
        int vCount, iCount, prevVCount;

        public readonly GameObject obj;
        readonly Mesh mesh;
        readonly Material mat;
        readonly MeshRenderer rend;

        public int VertexCount => vCount;
        public float Density(){
            float peak=0;
            for(int j=0;j<vCount;j++)peak=Max(peak,uv1[j].y);
            return peak;
        }

        public StrokeBatch(string name, int queue, float impasto) {
            obj = new GameObject(name);
            mesh = new Mesh { name = name + "Mesh" };
            mesh.MarkDynamic();
            verts[0] = verts[1] = verts[2] = Vector3.zero;
            uv0[0] = uv0[1] = uv0[2] = Vector2.zero;
            uv1[0] = uv1[1] = uv1[2] = Vector2.zero;
            cols[0] = cols[1] = cols[2] = Color.clear;
            tris[0] = 0; tris[1] = 1; tris[2] = 2;
            mesh.SetVertices(verts, 0, 3);
            mesh.SetUVs(0, uv0, 0, 3);
            mesh.SetUVs(1, uv1, 0, 3);
            mesh.SetColors(cols, 0, 3);
            mesh.SetIndices(tris, 0, 3, MeshTopology.Triangles, 0, false);
            mesh.bounds = FixedBounds;
            prevVCount = 3;

            mat = new Material(Resources.Load<Shader>("Stroke")) { renderQueue = queue };
            mat.SetFloat("_Mask", 32);
            mat.SetFloat("_Batch", 1);
            mat.SetFloat("_Impasto", impasto);
            mat.SetFloat("_Opacity", 1);
            mat.SetFloat("_Fade", 0);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            rend = obj.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.enabled = false;
        }

        public void Begin() { vCount = iCount = 0; }

        public void Hide() {
            vCount = iCount = 0;
            if (rend) rend.enabled = false;
        }

        public void Dispose() {
            if (obj) Object.Destroy(obj);
            if (mat) Object.Destroy(mat);
            if (mesh) Object.Destroy(mesh);
        }

        // Emit a real Stroke.cs-proportioned ribbon with (u,v), per-stroke seed & mineral weight.
        public void AddRibbon(Vector3[] pts, float[] prog, int count, float width, Color color, float alpha,
                              float seed, float mineralWeight, Vector3 fallbackAcross, bool branch=false) {
            if (count < 2) return;
            int needV = count * 2, needI = (count - 1) * 6;
            if (vCount + needV > MaxVerts || iCount + needI > MaxIndices) return;
            int baseV = vCount;
            var col = new Color(color.r, color.g, color.b, alpha);
            var meta = new Vector2(seed, mineralWeight);
            float lastU = prog[count - 1];
            for (int i = 0; i < count; i++) {
                float u = prog[i];
                Vector3 tangent = pts[Min(count - 1, i + 1)] - pts[Max(0, i - 1)];
                Vector3 across = Vector3.Cross(branch ? new Vector3(0,.79f,-.61f) : Vector3.up, tangent);
                across = across.sqrMagnitude > .00001f ? across.normalized : fallbackAcross;
                // Same organic brushstroke pressure envelope as Stroke.cs.
                float pressure = Pow(Max(0f, Sin(PI * u)), .68f) * (1.65f - 1.24f * u);
                float tip = SmoothStep(0f, 1f, (lastU - u) / .19f);
                float pulse = 1f + .13f * Sin(19f * u + seed) + .08f * Sin(39f * u + seed * .4f);
                Vector3 span = across * (width * (.018f + pressure * tip * pulse) * 1.17f);
                if(branch) span=across*width*(mineralWeight>1.5f?1f:(.63f+.36f*pulse))*(1-.52f*u);
                if(branch && mineralWeight<1.5f) span*=.77f+.25f*Sin(PI*u)+.18f*Cos(27*u+seed);
                int idx = vCount;
                verts[idx] = pts[i] - span; uv0[idx] = new Vector2(u, 0f); uv1[idx] = meta; cols[idx] = col;
                verts[idx + 1] = pts[i] + span; uv0[idx + 1] = new Vector2(u, 1f); uv1[idx + 1] = meta; cols[idx + 1] = col;
                vCount += 2;
                if (i > 0) {
                    int n = baseV + 2 * i;
                    tris[iCount++] = n - 2; tris[iCount++] = n; tris[iCount++] = n - 1;
                    tris[iCount++] = n - 1; tris[iCount++] = n; tris[iCount++] = n + 1;
                }
            }
        }

        // Emit a soft-edged watercolor brush dab quad (uv2.y < 0 activates soft radial brush wash in Stroke.shader).
        public void AddDab(Vector3 center, Vector3 right, Vector3 up, float rx, float ry,
                           Color color, float alpha, float seed, float softness) {
            if (vCount + 4 > MaxVerts || iCount + 6 > MaxIndices) return;
            int i0 = vCount;
            var col = new Color(color.r, color.g, color.b, alpha);
            var meta = new Vector2(seed, -Clamp(softness, .15f, 1f));
            Vector3 dx = right * rx, dy = up * ry;
            verts[vCount] = center - dx - dy; uv0[vCount] = new Vector2(0f, 0f); uv1[vCount] = meta; cols[vCount++] = col;
            verts[vCount] = center + dx - dy; uv0[vCount] = new Vector2(1f, 0f); uv1[vCount] = meta; cols[vCount++] = col;
            verts[vCount] = center + dx + dy; uv0[vCount] = new Vector2(1f, 1f); uv1[vCount] = meta; cols[vCount++] = col;
            verts[vCount] = center - dx + dy; uv0[vCount] = new Vector2(0f, 1f); uv1[vCount] = meta; cols[vCount++] = col;
            tris[iCount++] = i0; tris[iCount++] = i0 + 1; tris[iCount++] = i0 + 2;
            tris[iCount++] = i0; tris[iCount++] = i0 + 2; tris[iCount++] = i0 + 3;
        }

        public void AddTaperedRibbon(Vector3[] pts,float[] prog,float[] widths,int count,Color color,float alpha,
                                     float seed,float mineralWeight,bool faceCamera,Vector3 fallbackAcross){
            if(alpha<=0||count<2||vCount+count*2>MaxVerts||iCount+(count-1)*6>MaxIndices)return;
            var meta=new Vector2(seed,mineralWeight);
            var normal=faceCamera?new Vector3(0,.78801f,-.61566f):Vector3.up;
            color.a=alpha;
            for(int j=0;j<count;j++){
                var tangent=pts[Min(count-1,j+1)]-pts[Max(0,j-1)];
                var cross=Vector3.Cross(normal,tangent);
                var span=(cross.sqrMagnitude>.000001f?cross.normalized:fallbackAcross)*widths[j];
                int n=vCount;
                verts[n]=pts[j]-span;verts[n+1]=pts[j]+span;
                uv0[n]=new Vector2(prog[j],0);uv0[n+1]=new Vector2(prog[j],1);
                uv1[n]=uv1[n+1]=meta;cols[n]=cols[n+1]=color;
                vCount+=2;
                if(j==0)continue;
                tris[iCount++]=n-2;tris[iCount++]=n;tris[iCount++]=n-1;
                tris[iCount++]=n-1;tris[iCount++]=n;tris[iCount++]=n+1;
            }
        }

        public float Top(Vector3 up,int start=0){
            float top=-1000;
            for(int i=start;i<vCount;i++)top=Max(top,Vector3.Dot(verts[i],up));
            return top;
        }
        public void Fit(int first,Vector3 up,float pivot,float compression,float shift){
            for(int i=first;i<vCount;i++)
                verts[i]-=up*(shift+compression*Max(0,Vector3.Dot(verts[i],up)-pivot));
        }

        public void Commit() {
            if (vCount == 0 || iCount == 0) {
                rend.enabled = false;
                return;
            }
            rend.enabled = true;
            if (vCount < prevVCount) {
                mesh.SetIndices(tris, 0, iCount, MeshTopology.Triangles, 0, false);
                mesh.SetVertices(verts, 0, vCount, FastUpdate);
                mesh.SetUVs(0, uv0, 0, vCount, FastUpdate);
                mesh.SetUVs(1, uv1, 0, vCount, FastUpdate);
                mesh.SetColors(cols, 0, vCount, FastUpdate);
            } else {
                mesh.SetVertices(verts, 0, vCount, FastUpdate);
                mesh.SetUVs(0, uv0, 0, vCount, FastUpdate);
                mesh.SetUVs(1, uv1, 0, vCount, FastUpdate);
                mesh.SetColors(cols, 0, vCount, FastUpdate);
                mesh.SetIndices(tris, 0, iCount, MeshTopology.Triangles, 0, false);
            }
            prevVCount = vCount;
        }
    }

    const int MaxBirds = 32;
    const int MaxMotes = 224;
    const int MaxHalos = 24;

    readonly Bird[] birds = new Bird[MaxBirds];
    readonly Mote[] motes = new Mote[MaxMotes];
    readonly HaloWash[] halos = new HaloWash[MaxHalos];
    int birdHead, moteHead, haloHead;

    // Reusable scratch arrays for stroke evaluation (zero per-frame GC).
    readonly Vector3[] tmpPts = new Vector3[40];
    readonly float[] tmpU = new float[40],tmpW=new float[40];

    readonly StrokeBatch inkBatch;   // DrawCall 1: dry-brush flying-white ink wings, bamboo leaves
    readonly StrokeBatch washBatch;  // DrawCall 2: azure wind tails, clouds, foam, mist, gold motes
    bool disposed;

    public bool IsDisposed => disposed;
    public int ActiveMeshCount => disposed ? 0 : 2;
    public int LastVertexCount => inkBatch.VertexCount + washBatch.VertexCount;
    public int ActiveElementCount {
        get {
            int n = (dragonLive?1:0)+(phoenixLive?1:0)+(vortexLive?1:0)+(waves[0].live?1:0)+(waves[1].live?1:0);
            for (int i = 0; i < MaxBirds; i++) if (birds[i].active) n++;
            for (int i = 0; i < MaxMotes; i++) if (motes[i].active) n++;
            for (int i = 0; i < MaxHalos; i++) if (halos[i].active) n++;
            return n;
        }
    }

    static float Ease(float a, float b, float x) => SmoothStep(0f, 1f, InverseLerp(a, b, x));
    static Color Lin(float r, float g, float b) => new Color(r, g, b, 1f).linear;
    static float Hash(float x) => Repeat(Sin(x * 127.1f + 311.7f) * 43758.5453f, 1f);

    // Traditional Song painting pigment palette (converted cleanly to linear).
    static readonly Color PineInk = Lin(.05f, .05f, .065f);
    static readonly Color CreamBody = new Color(1f, .93f, .76f, 1f);
    static readonly Color AzureWind = Lin(.353f, .651f, .812f);
    static readonly Color FoamCream = new Color(1f, .96f, .88f, 1f);
    static readonly Color FoamAzure = Lin(.32f, .64f, .77f);

    static readonly Color[] MapleCols = {
        Lin(.78f, .19f, .10f),
        Lin(.64f, .13f, .08f),
        Lin(.84f, .34f, .15f)
    };
    static readonly Color CyanMistCol = Lin(.42f, .56f, .59f);
    static readonly Color ReedInk = Lin(.06f,.055f,.06f);
    static readonly Color CursiveWash = Lin(.76f, .18f, .10f);
    static readonly Color GoldMoteCol = Lin(.91f, .68f, .22f);
    static readonly Color GoldHaloCol = Lin(.88f, .66f, .26f);

    public PoeticAftermath() {
        // Ink wings/calligraphy on top of soft washes/wind tails, both behind figures (_Mask = 32).
        washBatch = new StrokeBatch("PoeticAftermath", 2995, .28f);
        inkBatch = new StrokeBatch("PoeticAftermathInk", 2997, .22f);
    }

    public void Clear() {
        ResetLandscape();dragonLive=phoenixLive=vortexLive=waves[0].live=waves[1].live=false;brokenCount=0;
        for (int i = 0; i < MaxBirds; i++) birds[i].active = false;
        for (int i = 0; i < MaxMotes; i++) motes[i].active = false;
        for (int i = 0; i < MaxHalos; i++) halos[i].active = false;
        inkBatch.Hide();
        washBatch.Hide();
    }

    public void Dispose() {
        if (disposed) return;
        disposed = true;
        inkBatch.Dispose();
        washBatch.Dispose();
    }

    void AddHalo(Vector3 origin, float now, float life, float r0, float r1, Color col, float seed) {
        ref var h = ref halos[haloHead];
        haloHead = (haloHead + 1) % MaxHalos;
        h = new HaloWash { active = true, origin = origin, start = now, life = life, r0 = r0, r1 = r1, color = col, seed = seed };
    }

    void AddMote(MoteKind kind, Vector3 origin, Vector3 vel, float now, float life, float scale,
                 float rot, float spin, float phase, float gravity, float drag, Color color, Color accent, float seed) {
        ref var m = ref motes[moteHead];
        moteHead = (moteHead + 1) % MaxMotes;
        m = new Mote {
            active = true, kind = kind, origin = origin, vel = vel,
            start = now, life = life, scale = scale, rot = rot, spin = spin,
            phase = phase, gravity = gravity, drag = drag, color = color, accent = accent, seed = seed
        };
    }

    // ① 惊鸟破墨 (Exact S2.7 xieyi calligraphic dry-brush flying-white ink birds, batched into 2 Stroke meshes!)
    public void SpawnCranes(Vector3 origin, float now, int count = 8) {
        float dirSign = origin.x > 1f ? -1f : 1f;
        for (int j = 0; j < count; j++) {
            ref var b = ref birds[birdHead];
            birdHead = (birdHead + 1) % MaxBirds;
            float s = .48f + .28f * Cos(12.91f * j);
            var d = new Vector3(dirSign * (5f + 5f * Sin(j * 7.4f)), 0f, 3f + 5f * Cos(j * 2.3f));
            b = new Bird {
                active = true,
                origin = origin, dir = d,
                start = now + .013f * j,
                life = .88f,
                scale = s,
                seed = 11f + j * 13.7f + Repeat(origin.x * 7f, 40f),
                liftRate = 7f + j,
                phase = 4f * j
            };
        }
    }

    static readonly Vector3 lift=new Vector3(0,1,.488f);
    static readonly Color Fire=Lin(.76f,.11f,.06f), Indigo=Lin(.06f,.15f,.22f), Haze=Lin(.43f,.55f,.6f);
    bool phoenixLive,dragonLive,vortexLive;
    float phoenixTime,dragonTime,vortexTime;
    Vector3 phoenix,heading,dragon,vortex;
    struct Wave {public Vector3 origin,dir;public float start;public bool live;}
    readonly Wave[] waves=new Wave[2];
    struct Broken {public Vector3 p,q;public float age,phase;}
    readonly Broken[] broken=new Broken[12];
    int brokenCount;
    public float Highest(Camera cam){
        var up=cam.transform.up;
        return .5f+(Max(inkBatch.Top(up),washBatch.Top(up))-Vector3.Dot(up,cam.transform.position))/(2*cam.orthographicSize);
    }
    // Bound the complete figure, including horn tips and spray. Blend into compression
    // over the last half metre; near the border also lower the pivot to retain the silhouette.
    void Fit(Camera cam,Vector3 root,int firstInk,int firstWash){
        var up=cam.transform.up;
        float top=Max(inkBatch.Top(up,firstInk),washBatch.Top(up,firstWash));
        float cap=Vector3.Dot(up,cam.transform.position)+.84f*cam.orthographicSize;
        float d=top-cap;
        if(d<=-.5f)return;
        float excess=d>=.5f?d:.5f*(d+.5f)*(d+.5f);
        float pivot=Vector3.Dot(root,up),height=Max(0,top-pivot);
        float compress=Min(.52f,excess/Max(.01f,height));
        float shift=Max(0,excess-compress*height);
        inkBatch.Fit(firstInk,up,pivot,compress,shift);
        washBatch.Fit(firstWash,up,pivot,compress,shift);
    }
    void StrokePath(StrokeBatch batch,int count,Color col,float a,float seed,float wt=.62f,bool face=true){
        batch.AddTaperedRibbon(tmpPts,tmpU,tmpW,count,col,a,seed,wt,face,Vector3.right);
    }
    // Quadratic brush gesture. Keep the root loaded and snap off the tip.
    void Flick(StrokeBatch batch,Vector3 p,Vector3 control,Vector3 end,float w,Color c,float a,float seed,float wt=.62f){
        for(int i=0;i<=9;i++){
            float u=tmpU[i]=i/9f,v=1-u;
            tmpPts[i]=p*(v*v)+control*(2*u*v)+end*(u*u);
            tmpW[i]=w*(.6f+.76f*Sin(PI*u))*v;
        }
        StrokePath(batch,10,c,a,seed,wt);
    }
    public float WaveAdvance,WaveSpan,TailOffset,TailRoot,PhoenixAlpha,TailAlpha;
    public float MaxRibbon=>Max(inkBatch.Density(),washBatch.Density());
    public Vector3 PhoenixDirection => heading;
    public bool SpawnPhoenix(Vector3 p,Vector3 d,float now){
        if(phoenixLive&&now-phoenixTime<.25f)return false;
        phoenixLive=true;phoenix=p;heading=d.normalized;phoenixTime=now;
        return true;
    }
    void DrawPhoenix(float t,Camera cam){
        if(t<0||t>=.82f){PhoenixAlpha=TailAlpha=0;phoenixLive=false;return;}
        int ni=inkBatch.VertexCount,nw=washBatch.VertexCount;
        float a=1-Ease(.42f,.82f,t),trail=a;
        PhoenixAlpha=a;TailAlpha=trail;
        float sign=heading.x<0?-1:1;
        var x=Vector3.right*sign;
        var y=lift;
        var p=phoenix+heading*(7.1f*(t-.098f))+y*(.72f+4.62f*t+.47f*Ease(0,.15f,t));
        var root=p-heading*.09f-y*.04f;
        TailOffset=(root-p).magnitude;
        var ground=phoenix+heading*(7.1f*(t-.098f));
        washBatch.AddDab(ground,Vector3.right,Vector3.forward,1.9f,.66f,PineInk,.165f*a,41,.92f);
        for(int j=0;j<3;j++){
            for(int i=0;i<=32;i++){
                float u=tmpU[i]=i/32f;
                float drift=Sin(7*u-3*t+.75f*j)*u;
                float stream=4.32f*u+.18f*Sin(5.3f*u)+.29f*j*u;
                tmpPts[i]=root-heading*stream-x*(.41f*drift)
                    -y*((1.52f+.24f*j)*u+.72f*Sin(6.98f*u+.42f*j)*Sin(PI*u)+.46f*Sin(PI*u));
                tmpW[i]=Ease(0,.22f,u)*(.44f-.094f*j)*(1-u)*(.87f+.28f*Sin(15*u+j));
            }
            TailRoot=tmpW[0];
            StrokePath(washBatch,33,Fire,trail*(1-.18f*j),28+j,.57f);
            if(j==0&&a>.58f)for(int i=0;i<9;i++){
                int idx=2+i*3;
                float r=.29f+.41f*Hash(i);
                washBatch.AddDab(tmpPts[idx]+y*(.43f*Sin(i*5)),x,y,r*1.5f,r,Fire,.34f*trail*Ease(.58f,.9f,a),12+i,.94f);
            }
            if(j==1){
                for(int i=0;i<=32;i++)tmpW[i]*=.33f;
                StrokePath(inkBatch,33,PineInk,a*.9f,73);
            }
        }
        if(a>0){
            float open=.5f+.5f*Ease(0,.14f,t);
            for(int k=-1;k<=1;k+=2){
                var shoulder=p+x*.09f;
                var elbow=p+x*(k*1.39f*open-.17f)+y*(.33f+.52f*Sin(15*t+k*.49f));
                var wing=p+x*(k*2.825f*open-.56f)+y*(.19f-.81f*k+.93f*Sin(15*t-.7f+k*.42f));
                Flick(inkBatch,shoulder,elbow+y*.28f,wing,.48f,PineInk,a,65+k,.57f);
                for(int j=0;j<6;j++){
                    float f=j/5f;
                    float lag=.21f*Sin(15*t-f*2+k);
                    var tip=wing+x*(k<0?-.65f*Sin(PI*f)+.52f*f-.29f:.8f-1.32f*f)
                            +y*((k<0?1.15f:1.48f)-2.29f*f+lag);
                    var bend=elbow+x*(k*(.71f+.66f*(1-f)))+y*((k<0?.62f:.08f)-.77f*f);
                    Flick(inkBatch,Vector3.Lerp(shoulder,elbow,.73f-.37f*f),bend,tip,.19f-.071f*f,PineInk,a,54+j+10*k,.57f);
                }
                Flick(inkBatch,p,elbow-y*.25f,wing-y*.21f,.064f,Fire,.74f*a,84+k);
            }
            var head=p+x*1.17f+y*.79f;
            Flick(inkBatch,root-x*.39f,p+y*.03f,p+x*.63f+y*.32f,.42f,PineInk,a,30,.57f);
            Flick(inkBatch,p-x*.18f,head-x*.46f+y*.23f,head+x*.24f,.261f,PineInk,a,38,.57f);
            Flick(inkBatch,head-x*.18f,head+x*.32f+y*.06f,head+x*.53f-y*.14f,.123f,PineInk,a,32,.57f);
            for(int j=0;j<3;j++)
                Flick(inkBatch,head,head-x*.5f+y*.11f,head-x*(.61f+.15f*j)+y*(.21f+.21f*j),.076f,j==0?Fire:PineInk,a,41+j);
            inkBatch.AddDab(head+y*.094f,x,y,.21f,.116f,Fire,a,33,.16f);
            inkBatch.AddDab(head,x,y,.078f,.064f,Color.white,a,34,.16f);
        }
        Fit(cam,phoenix,ni,nw);
    }
    public void SpawnDragon(Vector3 p,float now){
        if(dragonLive&&now-dragonTime<.28f)return;
        dragonLive=true;dragon=p;dragonTime=now;
    }
    void DrawDragon(float t,Camera cam){
        if(t<0||t>=.96f){dragonLive=false;return;}
        int ni=inkBatch.VertexCount,nw=washBatch.VertexCount;
        float a=Ease(0,.085f,t)*(1-Ease(.52f,.88f,t)),rise=1.25f;
        float uMin=Ease(.32f,.88f,t),uMax=Ease(0,.38f,t);
        washBatch.AddDab(dragon,Vector3.right,Vector3.forward,2.6f,1.05f,PineInk,.21f*a,8,.91f);
        var x=Vector3.right*(dragon.x>1?-1:1);
        var y=lift;
        var o=dragon+y*(.16f+.51f*t);
        var head=o;
        if(a>0){
            for(int k=0;k<3;k++){
                for(int i=0;i<=34;i++){
                    float u=Lerp(uMin,uMax,tmpU[i]=i/34f);
                    float bend=Sin(7.13f*u+.14f*Sin(7*t));
                    float w=.03f+.71f*Ease(0,.53f,u)-.34f*Ease(.64f,.96f,u);
                    var center=o+x*(bend*(1.57f-.44f*u)+.24f*u)*rise+
                        y*((3.85f*u-.34f*Sin(12.56f*u))*rise)+Vector3.forward*(.28f*Sin(10*u));
                    tmpPts[i]=center+x*((k==0?-.16f:k==1?.08f:.51f)*w);
                    tmpW[i]=w*Ease(0,.18f,tmpU[i])*(k==0?1.09f:k==1?.83f:.19f)*(1+.09f*Sin(28*u));
                }
                StrokePath(k==0?washBatch:inkBatch,35,PineInk,a*(k==0?.43f:k==1?.94f:.74f),33+k,k==1?.56f:.38f);
                if(k==1)head=tmpPts[34];
            }
            for(int j=0;j<7;j++){
                var v=tmpPts[16+j*2];
                var dir=(tmpPts[17+j*2]-tmpPts[15+j*2]).normalized;
                var side=Vector3.Cross(new Vector3(0,.788f,-.616f),dir).normalized;
                Flick(inkBatch,v-side*.32f,v-side*(.86f+.25f*Hash(j)),v-side*(.87f+.31f*Hash(j))-dir*.64f,.148f,PineInk,a*.94f,50+j);
                Flick(washBatch,v-side*.68f,v+dir*.32f,v+side*.46f,.084f,PineInk,a*.41f,64+j);
            }
            for(int j=0;j<6;j++){
                var cheek=head-x*(.14f+.06f*j)-y*(j*.057f);
                Flick(inkBatch,cheek,cheek-x*.58f+y*(.29f-.126f*j),
                      cheek-x*(.76f+.57f*Hash(j))+y*(.74f-.234f*j),.177f,PineInk,a*.91f,101+j);
            }
            Flick(inkBatch,head-x*.63f+y*.19f,head-x*.07f-y*.63f,head+x*.56f-y*.36f,.32f,PineInk,a,83,.57f);
            // Open jaws, branching antlers and two independent whiskers.
            Flick(inkBatch,head-x*.56f-y*.14f,head+x*.28f+y*.41f,head+x*1.24f+y*.32f,.43f,PineInk,a,39,.57f);
            Flick(inkBatch,head-x*.29f-y*.12f,head+x*.3f-y*.46f,head+x*1.06f-y*.12f,.272f,PineInk,a,40,.57f);
            Flick(inkBatch,head+x*.66f+y*.29f,head+x*.92f+y*.58f,head+x*1.34f+y*.33f,.216f,PineInk,a,44,.57f);
            for(int j=0;j<2;j++){
                var horn=head-x*(.14f+.28f*j)+y*.19f;
                var fork=horn-x*(.39f+.22f*j)+y*(.53f-.15f*j);
                Flick(inkBatch,horn,fork,horn-x*(1.01f+.72f*j)+y*(1.15f-.38f*j),.132f,PineInk,a,45+j,.57f);
                Flick(inkBatch,fork-y*.12f,fork+y*.17f,fork+x*.02f+y*.54f,.082f,PineInk,a,52+j,.57f);
                Flick(inkBatch,fork+x*.09f,fork-x*.52f,fork-x*.76f+y*.14f,.072f,PineInk,a,75+j);
                for(int i=0;i<=22;i++){
                    float u=tmpU[i]=i/22f;
                    tmpPts[i]=head+x*(.57f+1.73f*u)+y*((j==0?.2f:-.24f)+.28f*Sin(8*u+t*8+j)*u-.58f*j*u);
                    tmpW[i]=.046f*(1-.87f*u);
                }
                StrokePath(inkBatch,23,PineInk,a,90+j,.57f);
            }
            for(int j=0;j<3;j++)Flick(inkBatch,head+x*.26f-y*.18f,head-y*.77f,head-x*(.6f+.3f*j)-y*(.74f-.23f*j),.14f,PineInk,a,28+j);
            var eye=head+x*.27f+y*.19f;
            inkBatch.AddDab(eye,x,y,.185f,.123f,new Color(1,.009f,0),a,34,.16f);
            inkBatch.AddDab(eye,x,y,.073f,.057f,Color.white,a,35,.16f);
        }
        float mist=Ease(.22f,.41f,t)*(1-Ease(.53f,.92f,t));
        for(int j=0;j<7;j++){
            var at=o+x*(1.26f*Sin(j*1.43f)+t*.84f)+y*(.29f*j+t);
            washBatch.AddDab(at,x,y,1.38f+.43f*Hash(j),.54f+.5f*Hash(j+5),PineInk,.186f*mist,51+j,.97f);
        }
        for(int k=-1;k<=1;k+=2){
            var at=o+y*(1.34f+t+.57f*k);
            Flick(washBatch,at-x*2,at+y*(.62f*k),at+x*(2.13f+t),.115f,PineInk,mist*.18f,41+k);
        }
        Fit(cam,dragon,ni,nw);
    }
    public void SpawnWaveWall(Vector3 origin,Vector3 dir,float now){
        int slot=0;
        for(int i=0;i<2;i++){
            if(waves[i].live&&now-waves[i].start<.10f&&(waves[i].origin-origin).sqrMagnitude<6.25f)return;
            if(!waves[i].live||waves[i].start<waves[slot].start)slot=i;
        }
        waves[slot]=new Wave{origin=origin,dir=dir.normalized,start=now,live=true};
    }
    void DrawWaveWall(ref Wave w,float t,Camera cam){
        if(t<0||t>=.64f){w.live=false;return;}
        int ni=inkBatch.VertexCount,nw=washBatch.VertexCount;
        var d=w.dir;
        var x=(d+Vector3.right*(d.x<0?-.35f:.35f)).normalized;
        var y=Vector3.up*1.53f;
        float a=1-Ease(.27f,.64f,t),rise=.17f+.83f*Ease(0,.145f,t)-.36f*Ease(.32f,.64f,t);
        var o=w.origin+d*(3.2f*t);
        WaveAdvance=Vector3.Dot(o-w.origin,d);
        washBatch.AddDab(o-d*.38f,d,Vector3.Cross(Vector3.up,d),3.7f,1.41f,Indigo,.32f*a,71,.95f);
        for(int j=-1;j<=1;j++)washBatch.AddDab(o+x*j,x,y,1.47f,.82f,Indigo,.36f*a,20+j,.91f);
        for(int row=1;row>=0;row--){
            var b=o-x*(1.26f*row)+Vector3.forward*(.29f*row);
            float h=rise*(1+.31f*row),alpha=a*(1-.29f*row);
            for(int k=0;k<7;k++){
                float r=k==0?1:k==6?.99f:.57f+.112f*k;
                for(int i=0;i<=30;i++){
                    float u=tmpU[i]=i/30f;
                    float theta=2.97f*u,rad=r*(1.43f-.40f*u);
                    float crest=Ease(.46f,.65f,u);
                    float chop=Sin(16*u+k)*.044f+Sin(23*u+k)*.013f;
                    tmpPts[i]=b+x*(.63f-rad*Cos(theta)-1.69f*(1-u)*(1-u)+chop*crest)
                              +y*h*(1.66f*Ease(0,.57f,u)+rad*Sin(theta)+.13f*Sin(6*u)+crest*chop);
                    tmpW[i]=(k==0?.94f:k==6?.46f:.26f)*(.22f+.87f*Sin(PI*u))*(1+chop*2.9f);
                    if(k==6)tmpW[i]*=crest*(.78f+.5f*Sin(52*u));
                }
                WaveSpan=Vector3.Dot(tmpPts[30]-tmpPts[0],d);
                Color c=k==6?FoamCream:k==0||k==2?Indigo:k==4?FoamAzure:AzureWind;
                StrokePath(k==6?inkBatch:washBatch,31,c,alpha,12+k+row*10,k==0?.63f:.72f);
            }
            for(int j=0;j<5;j++){
                float rand=Hash(j+row*9+1),u=.19f*j+.16f*rand;
                var tip=b+x*(.28f+u*1.5f)+y*(h*(2.57f-.32f*u+.26f*rand));
                var end=tip+x*(-.27f+rand*.89f+1.7f*t)+y*(.17f+rand*.66f-2.5f*t*t);
                Flick(inkBatch,tip-x*.33f,tip+y*(.12f+rand*.62f),end,.074f+.23f*rand,FoamCream,alpha,92+j);
                inkBatch.AddDab(tip,x,y,.24f+.31f*rand,.34f,FoamCream,alpha,62+j,.53f);
                inkBatch.AddDab(end+y*.08f,x,y,.058f+.09f*rand,.09f+.09f*rand,FoamCream,alpha,j+51,.24f);
            }
        }
        Fit(cam,w.origin,ni,nw);
    }
    public void SpawnVortexAftermath(Vector3 center,float now){
        vortexLive=true;vortex=center;vortexTime=now;
    }
    void DrawCloud(float t){
        if(t<0||t>=.47f){vortexLive=false;return;}
        for(int k=0;k<2;k++){
            for(int i=0;i<=22;i++){
                float u=tmpU[i]=i/22f,theta=PI*k+2.47f*u+1.8f*t;
                tmpPts[i]=vortex+new Vector3(Cos(theta),0,Sin(theta))*(2.46f-1.6f*u-t)+lift*.16f;
                tmpW[i]=.29f*Sin(PI*u);
            }
            StrokePath(washBatch,23,Haze,.34f*(1-Ease(.1f,.47f,t)),37+k,1,false);
        }
    }
    public void QueueBreak(Vector3 p,Vector3 q,float age,float phase){
        if(brokenCount<broken.Length)broken[brokenCount++]=new Broken{p=p,q=q,age=age,phase=phase};
    }
    void DrawBreak(in Broken b){
        var side=Vector3.Cross(b.q-b.p,Vector3.up).normalized;
        float t=b.age;
        for(int j=0;j<2;j++){
            for(int i=0;i<=20;i++){
                float f=tmpU[i]=i/20f,u=.48f*(1-.68f*t)*f;
                if(j==1)u=1-u;
                float curl=f*f*Sin(t*7+f*2)*(j==0?1:-1)*(.14f+.56f*t);
                tmpPts[i]=Vector3.Lerp(b.p,b.q,u)+side*(.43f*Sin(2*PI*u+.3f*Sin(b.phase*6))*Sin(PI*u)+curl);
                tmpW[i]=.139f*(.33f+Sin(PI*f))*(1-.55f*f);
            }
            StrokePath(washBatch,21,PineInk,1-t*t,39+j,1.1f,false);
            if(t<.55f){
                for(int i=0;i<=20;i++)tmpW[i]*=.24f;
                StrokePath(inkBatch,21,Fire,1-Ease(.24f,.55f,t),49+j,1.1f,false);
            }
        }
    }
    public void SpawnRendPetals(Vector3 origin, float now, int intensity = 3) {
        int total = Clamp(4 + intensity, 5, 8);
        now+=.31f;
        for (int i = 0; i < total; i++) {
            float a = i * (360f / total) * Deg2Rad + Hash(i * 3.3f + now) * .5f;
            float sp = 2.8f + 3.0f * Hash(i * 6.1f + origin.z);
            var v = new Vector3(Cos(a) * sp, 1.4f + 1.9f * Hash(i * 2.7f), Sin(a) * sp);
            bool maple = i % 3 != 0;
            AddMote(maple ? MoteKind.MapleDab : MoteKind.ApricotDab,
                origin + Vector3.up * (.80f + .50f * Hash(i * 1.9f)) + new Vector3(Cos(a), 0, Sin(a)) * .45f,
                v, now, .96f + .24f * Hash(i * 5f),
                maple ? .17f + .06f * Hash(i) : .15f + .05f * Hash(i * 3f),
                a, (i % 2 == 0 ? 1 : -1) * (3.0f + 1.6f * Hash(i)),
                i * 1.25f, 2.8f, 2.1f,
                maple ? MapleCols[i % MapleCols.Length] : Lin(.39f,.35f,.32f),
                PineInk, 71f + i * 5.9f);
        }
    }

    public void SpawnCursiveReeds(Vector3 p, Vector3 q, float now) {
        var axis=(q-p).normalized;
        for(int i=0;i<5;i++){
            float sign=i%2==0?1:-1;
            var d=Quaternion.AngleAxis((18+5*i)*(i<2?1:-1),Vector3.up)*axis*sign;
            var pos=(p+q)*.5f+axis*.09f*sign+Vector3.up;
            float angle=Atan2(.788f*d.z,d.x);
            AddMote(MoteKind.ReedFlick,pos,d*(4.7f+.77f*i),now,.68f,.54f+.12f*Hash(i),
                angle,sign*(.5f+.1f*i),i,1.3f,2.8f,ReedInk,CursiveWash,109+i*8.1f);
        }
    }

    // ⑧ 18 破财消灾 (零浮字！柔边赤金点笔微芒 + 淡金水墨晕染)
    public void SpawnGoldWard(Vector3 origin, float now) {
        AddHalo(origin + Vector3.up * .05f, now, .78f, .60f, 2.95f, GoldHaloCol, origin.z * 6.1f + now);
        for (int i = 0; i < 18; i++) {
            float a = i * 20f * Deg2Rad + Hash(i + now) * .28f;
            float sp = 2.9f + 2.4f * Hash(i * 4.7f + now);
            var pos = origin + Vector3.up * (.85f + .32f * Sin(i * 1.9f)) + new Vector3(Cos(a), 0, Sin(a)) * .60f;
            var vel = new Vector3(Cos(a) * sp, 2.3f + 1.3f * Hash(i * 2.9f), Sin(a) * sp);
            AddMote(MoteKind.GoldMote, pos, vel, now, .76f + .16f * Hash(i), .14f + .07f * Hash(i * 3f),
                a, 0f, i * 1.1f, 2.9f, 1.8f, GoldMoteCol, GoldHaloCol, 127f + i * 5.3f);
        }
    }

    void EmitWisp(StrokeBatch batch, Vector3 a, Vector3 b, float width, Color col, float alpha, float bend, float seed, float mineralWt) {
        var delta = b - a;
        var side = Vector3.Cross(delta, Vector3.up);
        side = side.sqrMagnitude > .00001f ? side.normalized : Vector3.right;
        const int steps = 10;
        for (int i = 0; i <= steps; i++) {
            float u = i / (float)steps;
            tmpU[i] = u;
            tmpPts[i] = Vector3.Lerp(a, b, u) + side * (Sin(PI * u) * bend + .016f * Sin(14f * u));
        }
        batch.AddRibbon(tmpPts, tmpU, steps + 1, width, col, alpha, seed, mineralWt, side);
    }

    // Faithful restoration of S2.7 DrawBirds() calligraphic xieyi soul, batched into Stroke.shader!
    void DrawBird(in Bird b, float now) {
        float u = now - b.start;
        if (u <= 0f || u >= b.life) return;
        float s = b.scale;
        var p = b.origin + b.dir * u + Vector3.up * (.74f + u * b.liftRate);
        float beat = Sin(21f * u + b.phase);
        float a = Clamp01((b.life - u) * 5f) * Ease(0f, .05f, u / b.life);

        Color wingCol = PineInk;
        float wingWt = .18f;
        Color bodyCol = CreamBody;
        Color windCol = AzureWind;

        // Two calligraphic sweeping dry-brush flying-white wings (exact S2.7 wing curve!).
        for (int k = -1; k <= 1; k += 2) {
            const int segs = 16;
            for (int n = 0; n <= segs; n++) {
                float v = n / (float)segs;
                tmpU[n] = v;
                tmpPts[n] = p
                    + new Vector3(k * v * s, v * beat * s * .46f, (.52f * Sin(PI * v) + beat * v - .23f * v * v) * s);
            }
            inkBatch.AddRibbon(tmpPts, tmpU, segs + 1, .148f * s, wingCol, a, b.seed + (k > 0 ? 3.1f : 0f), wingWt, Vector3.forward);
        }

        // One minimalist negative-space / cream-white brush touch for the body.
        EmitWisp(washBatch, p - new Vector3(.17f, 0f, .26f) * s, p + new Vector3(.15f, 0f, .29f) * s,
            .13f * s, bodyCol, a * .92f, .02f, b.seed + 5.7f, .95f);

        // One delicate trailing pale azure /  wind tail.
        EmitWisp(washBatch, p, p - (b.dir.normalized + Vector3.up) * (s * 1.65f),
            .062f, windCol, a * .78f, .073f, b.seed + 9.3f, .92f);
    }

    void DrawHalo(in HaloWash h, float now) {
        float u = (now - h.start) / h.life;
        if (u < 0f || u >= 1f) return;
        float alpha = Ease(0f, .16f, u) * (1f - Ease(.36f, 1f, u)) * .46f;
        float r = Lerp(h.r0, h.r1, Sqrt(u));
        // Soft flat wet-on-wet Xuan-paper wash dab on the floor.
        washBatch.AddDab(h.origin, Vector3.right, Vector3.forward, r * 1.12f, r * .92f, h.color, alpha, h.seed, .95f);
    }

    void DrawMote(in Mote m, float now, Vector3 camR, Vector3 camU) {
        float age = now - m.start;
        if (age <= 0f || age >= m.life) return;
        float u = age / m.life;
        float fade = Ease(0f, .08f, u) * (1f - Ease(.62f, 1f, u));
        float damp = (1f - Exp(-m.drag * age)) / Max(.01f, m.drag);
        Vector3 pos = m.origin + m.vel * damp;
        pos.y = Max(.06f, pos.y - .5f * m.gravity * age * age);
        if (m.kind == MoteKind.MapleDab || m.kind == MoteKind.ApricotDab) {
            pos += camR * (Sin(age * 5.6f + m.phase) * .30f * u);
        }
        float ang = m.rot + m.spin * age;
        float cs = Cos(ang), sn = Sin(ang);
        Vector3 r = camR * cs + camU * sn;
        Vector3 up = -camR * sn + camU * cs;
        float s = m.scale;

        switch (m.kind) {
            case MoteKind.MapleDab:
            case MoteKind.ApricotDab:
                EmitWisp(inkBatch,pos-r*s,pos+r*s,.46f*s,m.color,fade,.065f,m.seed,.96f);
                break;
            case MoteKind.ReedFlick: {
                // Expressive calligraphic withered-reed ink flick (写意撇笔).
                EmitWisp(inkBatch, pos - r * (.95f * s), pos + r * (1.15f * s) + up * (.18f * s),
                    .114f * s, m.color, fade, .08f * s, m.seed, .62f);
                break;
            }
            case MoteKind.GoldMote: {
                // Soft luminous burnished-gold brush glint (zero hard octagon).
                float twinkle = .78f + .22f * Sin(age * 16f + m.phase);
                washBatch.AddDab(pos, camR, camU, s * 1.45f, s * 1.45f, m.accent, fade * .52f * twinkle, m.seed, .85f);
                washBatch.AddDab(pos, camR, camU, s * .68f, s * .68f, m.color, fade * .92f * twinkle, m.seed + 3.1f, .45f);
                break;
            }
        }
    }

    public void Render(float now, Camera cam,float real=0) {
        if (disposed || !cam) return;
        inkBatch.Begin();
        washBatch.Begin();
        if(vortexLive)DrawCloud(now-vortexTime);
        for(int i=0;i<2;i++)if(waves[i].live)DrawWaveWall(ref waves[i],now-waves[i].start,cam);
        for(int i=0;i<brokenCount;i++)DrawBreak(broken[i]);
        brokenCount=0;
        if(phoenixLive)DrawPhoenix(real-phoenixTime,cam);
        if(dragonLive)DrawDragon(now-dragonTime,cam);
        Vector3 camR = cam.transform.right;
        Vector3 camU = cam.transform.up;

        for (int i = 0; i < MaxHalos; i++) {
            if (!halos[i].active) continue;
            if (now - halos[i].start >= halos[i].life) { halos[i].active = false; continue; }
            DrawHalo(halos[i], now);
        }
        for (int i = 0; i < MaxMotes; i++) {
            if (!motes[i].active) continue;
            if (now - motes[i].start >= motes[i].life) { motes[i].active = false; continue; }
            DrawMote(motes[i], now, camR, camU);
        }
        for (int i = 0; i < MaxBirds; i++) {
            if (!birds[i].active) continue;
            if (now - birds[i].start >= birds[i].life) { birds[i].active = false; continue; }
            DrawBird(birds[i], now);
        }

        DrawLandscape(now,cam);
        washBatch.Commit();
        inkBatch.Commit();
    }
}
