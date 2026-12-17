using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Two fixed dynamic meshes for dry strokes and washes.
public sealed class PoeticAftermath {
    public enum MoteKind : byte {
        Breaker,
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
    readonly Vector3[] tmpPts = new Vector3[20];
    readonly float[] tmpU = new float[20];

    readonly StrokeBatch inkBatch;   // DrawCall 1: dry-brush flying-white ink wings, bamboo leaves
    readonly StrokeBatch washBatch;  // DrawCall 2: azure wind tails, clouds, foam, mist, gold motes
    bool disposed;

    public bool IsDisposed => disposed;
    public int ActiveMeshCount => disposed ? 0 : 2;
    public int LastVertexCount => inkBatch.VertexCount + washBatch.VertexCount;
    public int ActiveElementCount {
        get {
            int n = (dragonLive?1:0)+(boltLive?1:0);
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
    static readonly Color ReedInk = Lin(.14f, .11f, .09f);
    static readonly Color CursiveWash = Lin(.76f, .18f, .10f);
    static readonly Color GoldMoteCol = Lin(.91f, .68f, .22f);
    static readonly Color GoldHaloCol = Lin(.88f, .66f, .26f);

    public PoeticAftermath() {
        // Ink wings/calligraphy on top of soft washes/wind tails, both behind figures (_Mask = 32).
        washBatch = new StrokeBatch("PoeticAftermath", 2995, .28f);
        inkBatch = new StrokeBatch("PoeticAftermathInk", 2997, .22f);
    }

    public void Clear() {
        dragonLive=boltLive=false;splashUntil=0;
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

    bool boltLive,dragonLive;
    float boltTime,dragonTime;
    Vector3 bolt,dragon;
    static readonly Vector3 lift=new Vector3(0,1,.50f);
    static readonly Vector2[][] forks={
        new Vector2[]{new(-3.6f,9),new(-2.1f,6.4f),new(-2.43f,6.05f),new(-1.71f,5.41f),new(-1.82f,5.09f),new(-.83f,4.29f),new(-1.49f,4.15f),new(-.82f,3.25f),new(-.99f,3.15f),new(-.31f,2.52f),new(-.69f,2.45f),new(-.38f,1.75f),new(.15f,1.11f),new(0,0)},
        new Vector2[]{new(-1.71f,5.41f),new(-1.04f,5.14f),new(-.55f,5.3f),new(.62f,4.64f),new(.52f,4.17f),new(1.07f,3.68f)},
        new Vector2[]{new(-1.49f,4.15f),new(-2.8f,3.46f),new(-2.62f,3.22f),new(-3.57f,2.93f),new(-3.92f,2.36f)},
        new Vector2[]{new(-.31f,2.52f),new(.92f,2.11f),new(1.16f,1.58f),new(1.98f,1.32f),new(2.37f,.57f)},
        new Vector2[]{new(-2.8f,3.46f),new(-3.77f,3.67f),new(-4.43f,3.32f),new(-4.93f,3.42f)}
    };
    public void SpawnThunder(Vector3 p,float now){
        if(boltLive&&now-boltTime<.15f)return;
        boltLive=true;bolt=p;boltTime=now;
    }
    void DrawBolt(float t){
        if(t>=.65f||t<0){boltLive=false;return;}
        float core=1-Ease(.092f,.15f,t),ash=1-Ease(.10f,.32f,t);
        if(ash>0){
            for(int j=0;j<forks.Length;j++){
                var path=forks[j];
                // Each turn has its own nib. Overlap the joins so a reversal cannot fold the strip.
                Vector3 start=bolt+Vector3.right*path[0].x+lift*path[0].y;
                for(int i=1;i<path.Length;i++){
                    Vector3 end=bolt+Vector3.right*path[i].x+lift*path[i].y;
                    float load=1-.53f*i/path.Length;
                    Vector3 overlap=(end-start).normalized*(j==0?.046f:.024f);
                    tmpPts[0]=start-overlap;
                    tmpPts[1]=(start+end)*.5f;
                    tmpPts[2]=end+overlap;
                    tmpU[0]=0;tmpU[1]=.35f;tmpU[2]=1;
                    float seed=29+j+i*3.7f;
                    washBatch.AddRibbon(tmpPts,tmpU,3,(j==0?.29f:.125f)*load,PineInk,ash,seed,1.2f,Vector3.right,true);
                    if(core>0)inkBatch.AddRibbon(tmpPts,tmpU,3,(j==0?.056f:.029f)*load,Color.white,core,seed,2,Vector3.right,true);
                    start=end;
                }
            }
            for(int j=0;j<10;j++){
                float a=j*2.4f;
                Vector3 d=new Vector3(Cos(a),0,Sin(a));
                var end=bolt+d*(.94f+1.21f*Hash(j));
                EmitWisp(inkBatch,bolt,end,.098f,PineInk,ash,.09f,51+j,.9f);
                if(j%3==0)EmitWisp(inkBatch,end*.62f+bolt*.38f,end+Vector3.up*(.18f+4*t),.05f,GoldMoteCol,core,.06f,10+j,1);
            }
        }
        float smoke=Ease(.13f,.24f,t)*(1-Ease(.28f,.65f,t));
        if(smoke>0)EmitWisp(washBatch,bolt+lift*t,bolt+lift*(1.7f+3*t)+Vector3.right*.59f,.21f,CyanMistCol,.23f*smoke,.39f,17,.85f);
    }

    public void SpawnDragon(Vector3 p,float now){
        if(dragonLive&&now-dragonTime<.28f)return;
        dragon=p;dragonTime=now;dragonLive=true;
    }
    void DrawDragon(float t){
        if(t>=.84f){dragonLive=false;return;}
        var side=Vector3.right*(dragon.x>1?-1:1);
        float rise=.4f+.6f*Ease(0,.16f,t),a=1-Ease(.23f,.5f,t);
        var baseP=dragon+lift*(t*1.3f);
        if(a>0){
            for(int k=0;k<3;k++){
                for(int i=0;i<20;i++){
                    float u=tmpU[i]=i/19f;
                    tmpPts[i]=baseP+lift*(4.15f*u*rise)+side*(((1.03f+.47f*u)*Sin(6.89f*u)+.72f*u+.088f*Sin(19*u))*rise+.14f*k*Sin(PI*u));
                }
                inkBatch.AddRibbon(tmpPts,tmpU,20,k==0?.54f:k==1?.105f:.058f,k==1?GoldMoteCol:PineInk,a,34+k,.95f,side,true);
            }
            var head=tmpPts[19];
            EmitWisp(inkBatch,head-side*.63f-lift*.21f,head+side*.81f+lift*.13f,.32f,PineInk,a,.14f,43,1);
            for(int k=-1;k<=1;k+=2){
                EmitWisp(inkBatch,head-side*.15f,head-side*1.06f+lift*(.8f+.26f*k),.092f,PineInk,a,.26f*k,35+k,1);
                EmitWisp(inkBatch,head+side*.4f,head+side*(1.6f+.45f*k)-lift*(.72f+.64f*k),.057f,PineInk,a,.52f*k,41+k,1);
            }
            inkBatch.AddDab(head+side*.11f+lift*.066f,side,lift,.168f,.124f,new Color(1,.012f,.001f),a,34,.16f);
        }
        float cloud=Ease(.15f,.36f,t)*(1-Ease(.44f,.84f,t));
        for(int k=-1;k<=1;k+=2){
            for(int i=0;i<20;i++){
                float u=tmpU[i]=i/19f,r=(1-u)*(1.53f+.2f*k+.18f*Sin(18*u));
                tmpPts[i]=baseP+side*k*(1.55f*t+r*Cos(8*u+t)+.55f*u)+lift*(2+.95f*k+.42f*r*Sin(8*u+t)+.23f*Sin(5*u));
            }
            washBatch.AddRibbon(tmpPts,tmpU,20,.24f,PineInk,.37f*cloud,80+k,.65f,side);
        }
    }

    public void SpawnVortexAftermath(Vector3 center,float now)=>Surf(center,Vector3.zero,now);
    public void SpawnWaveSplash(Vector3 origin,Vector3 dir,float now)=>Surf(origin,dir,now);
    float splashUntil;
    void Surf(Vector3 p,Vector3 dir,float now){
        bool whirl=dir==Vector3.zero;
        if(!whirl&&now<splashUntil)return;
        if(!whirl)splashUntil=now+.10f;
        for(int j=0;j<7;j++){
            float a=j*2*PI/7+.22f*Hash(j);
            var d=whirl?new Vector3(Cos(a),0,Sin(a)):dir;
            var side=Vector3.Cross(Vector3.up,d);
            var start=p+(whirl?d*(1.3f+.75f*Hash(j)):side*((j-3)*.68f))+lift*.43f;
            var velocity=d*(2+Hash(j)*3)+lift*(2+Hash(j+1)*2)+(whirl?side*5:side*(j-3)*.47f);
            AddMote(MoteKind.Breaker,start,velocity,now,.64f,.55f+.31f*Hash(j),a,0,j,8,2,FoamCream,FoamAzure,43+j);
        }
    }
    void Breaker(in Mote m,Vector3 p,float u,float fade){
        var d=m.vel;d.y=0;d.Normalize();
        for(int j=0;j<3;j++){
            for(int i=0;i<17;i++){
                float v=tmpU[i]=i/16f;
                float a=(3.6f+Hash(m.seed))*v-1.6f,r=(1.36f-1.12f*v)*m.scale;
                tmpPts[i]=p+d*(r*Cos(a)-.088f*j-1.65f*(1-v)*(1-v))+lift*(.68f*r*Sin(a)+.059f*j)+Vector3.Cross(d,Vector3.up)*(.35f*v);
            }
            washBatch.AddRibbon(tmpPts,tmpU,17,j==0?.105f:.053f,j==0?m.accent:m.color,fade,m.seed+j,1,d,true);
            var dot=p+d*(.39f+j*.13f)+lift*(.26f+u*(1+j*.35f)+.24f*Hash(j+m.seed));
            washBatch.AddDab(dot,Vector3.right,lift,.048f,.078f,m.color,fade,m.seed+j,.18f);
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
        for (int i = 0; i < 7; i++) {
            float u = i / 6f;
            float h = Hash(i * 5.3f + now);
            var pos = Vector3.Lerp(p, q, u) + Vector3.up * (.85f + .35f * h);
            float a = i * 137.5f * Deg2Rad + now;
            var vel = new Vector3(Cos(a) * (2.3f + 2.2f * h), 2.0f + 1.4f * h, Sin(a) * (2.3f + 2.2f * h));
            AddMote(MoteKind.ReedFlick, pos, vel, now, .84f + .2f * h, .57f + .22f * h,
                a, (i % 2 == 0 ? 1 : -1) * 3.8f, i * 1.6f, 1.5f, 2.1f,
                ReedInk, CursiveWash, 109f + i * 8.1f);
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
            case MoteKind.Breaker: Breaker(m,pos,u,fade);break;
            case MoteKind.MapleDab:
            case MoteKind.ApricotDab:
                EmitWisp(inkBatch,pos-r*s,pos+r*s,.46f*s,m.color,fade,.065f,m.seed,.96f);
                break;
            case MoteKind.ReedFlick: {
                // Expressive calligraphic withered-reed ink flick (写意撇笔).
                EmitWisp(inkBatch, pos - r * (.95f * s), pos + r * (1.15f * s) + up * (.18f * s),
                    .19f * s, m.color, fade * .86f, .08f * s, m.seed, .62f);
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
        if(boltLive) DrawBolt(real-boltTime);
        if(dragonLive) DrawDragon(now-dragonTime);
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

        washBatch.Commit();
        inkBatch.Commit();
    }
}
