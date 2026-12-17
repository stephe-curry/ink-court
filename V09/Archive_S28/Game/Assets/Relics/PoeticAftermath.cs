using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Two-mesh batched calligraphic Stroke.shader renderer for all living poetic aftermath:
// - Batch 0 (PoeticStrokeInk,  Court/Stroke _Batch=1): dry-brush flying-white ink bird wings,
//   sunset-cinnabar/gold xieyi birds, calligraphic pine needles, and withered reed flicks.
// - Batch 1 (PoeticStrokeWash, Court/Stroke _Batch=1): pale azure bird wind trails, soft
//   watercolor apricot petals, crimson maple dabs, creamy sea-foam brush arcs, rising pale
//   cyan-ink mist, sunset wet washes, and burnished-gold motes.
// Zero hard-edged origami polygons, zero per-frame GC, fixed bounds, strictly 2 DrawCalls max.
public sealed class PoeticAftermath {
    public enum MoteKind : byte {
        MapleDab,
        ApricotDab,
        SeaFoamArc,
        PineFlick,
        ReedFlick,
        CyanMist,
        GoldMote
    }

    struct Bird {
        public bool active, sunset;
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
                              float seed, float mineralWeight, Vector3 fallbackAcross) {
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
                Vector3 across = Vector3.Cross(Vector3.up, tangent);
                across = across.sqrMagnitude > .00001f ? across.normalized : fallbackAcross;
                // Same organic brushstroke pressure envelope as Stroke.cs.
                float pressure = Pow(Max(0f, Sin(PI * u)), .68f) * (1.65f - 1.24f * u);
                float tip = SmoothStep(0f, 1f, (lastU - u) / .19f);
                float pulse = 1f + .13f * Sin(19f * u + seed) + .08f * Sin(39f * u + seed * .4f);
                Vector3 span = across * (width * (.018f + pressure * tip * pulse) * 1.17f);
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

    readonly StrokeBatch inkBatch;   // DrawCall 1: dry-brush flying-white ink wings, pine needles, reed flicks
    readonly StrokeBatch washBatch;  // DrawCall 2: azure wind tails, soft petals/maple dabs, foam, mist, gold motes
    bool disposed;

    public bool IsDisposed => disposed;
    public int ActiveMeshCount => disposed ? 0 : 2;
    public int LastVertexCount => inkBatch.VertexCount + washBatch.VertexCount;
    public int ActiveElementCount {
        get {
            int n = 0;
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
    static readonly Color SunsetWing = Lin(.68f, .14f, .07f);
    static readonly Color SunsetTrail = Lin(.93f, .52f, .24f);
    static readonly Color SunsetWash = Lin(.94f, .54f, .26f);

    static readonly Color FoamCream = new Color(1f, .96f, .88f, 1f);
    static readonly Color FoamAzure = Lin(.32f, .64f, .77f);
    static readonly Color WaveMist = Lin(.44f, .68f, .74f);

    static readonly Color[] MapleCols = {
        Lin(.78f, .19f, .10f),
        Lin(.64f, .13f, .08f),
        Lin(.84f, .34f, .15f)
    };
    static readonly Color[] ApricotCols = {
        Lin(.93f, .68f, .60f),
        Lin(.96f, .79f, .72f),
        Lin(.87f, .56f, .49f)
    };
    static readonly Color CyanMistCol = Lin(.42f, .56f, .59f);
    static readonly Color PineNeedleCol = Lin(.11f, .14f, .14f);
    static readonly Color ReedInk = Lin(.14f, .11f, .09f);
    static readonly Color ReedOchre = Lin(.42f, .26f, .15f);
    static readonly Color CursiveWash = Lin(.76f, .18f, .10f);
    static readonly Color GoldMoteCol = Lin(.91f, .68f, .22f);
    static readonly Color GoldHaloCol = Lin(.88f, .66f, .26f);

    public PoeticAftermath() {
        // Ink wings/calligraphy on top of soft washes/wind tails, both behind figures (_Mask = 32).
        washBatch = new StrokeBatch("PoeticAftermath", 2995, .28f);
        inkBatch = new StrokeBatch("PoeticAftermathInk", 2997, .22f);
    }

    public void Clear() {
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
                active = true, sunset = false,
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

    // ② 34 画龙点睛 (零文字！落霞橘红淡彩晕染 + 大写意赤霞飞白游鸟 + 轻落杏瓣)
    public void SpawnSunsetCranes(Vector3 origin, float now) {
        AddHalo(origin + Vector3.up * .04f, now, .80f, .7f, 3.8f, SunsetWash, origin.x * 7.1f + now);
        float dirSign = origin.x > 1f ? -1f : 1f;
        for (int j = 0; j < 3; j++) {
            ref var b = ref birds[birdHead];
            birdHead = (birdHead + 1) % MaxBirds;
            float spread = j - 1f;
            var d = new Vector3(dirSign * (5.8f + 1.8f * j), 0f, 3.2f + spread * 3.4f);
            b = new Bird {
                active = true, sunset = true,
                origin = origin + new Vector3(0f, .12f * j, spread * .55f),
                dir = d,
                start = now + .022f * j,
                life = .94f,
                scale = .68f + .16f * (j % 2),
                seed = 34f + j * 17.3f + Repeat(origin.z * 5f, 40f),
                liftRate = 7.4f + j * 1.1f,
                phase = 2.4f * j
            };
        }
        for (int i = 0; i < 8; i++) {
            float a = i * 45f * Deg2Rad + now;
            float sp = 2.6f + 2.2f * Hash(i * 3.1f + now);
            var v = new Vector3(Cos(a) * sp, 1.9f + 1.1f * Hash(i + now), Sin(a) * sp);
            AddMote(MoteKind.ApricotDab, origin + Vector3.up * .6f + new Vector3(Cos(a), 0, Sin(a)) * .45f,
                v, now, .84f, .14f + .06f * Hash(i * 5f), a, 2.8f, i * 1.3f, 1.0f, 2.2f,
                ApricotCols[i % 3], SunsetTrail, 10f + i * 7.3f);
        }
    }

    // ③ 05 风卷残云 (柔润奶油浪沫笔触 + 8-10 片写意朱红枫叶点笔)
    public void SpawnVortexAftermath(Vector3 center, float now) {
        AddHalo(center + Vector3.up * .04f, now, .74f, .8f, 3.4f, WaveMist, center.z * 5.3f + now);
        for (int i = 0; i < 10; i++) {
            float a = i * 36f * Deg2Rad + Hash(i + now) * .35f;
            float sp = 3.8f + 2.8f * Hash(i * 2.1f + now);
            var v = new Vector3(Cos(a) * sp, 3.2f + 1.6f * Hash(i * 4.3f), Sin(a) * sp);
            AddMote(MoteKind.SeaFoamArc, center + Vector3.up * .5f + new Vector3(Cos(a), 0, Sin(a)) * .85f,
                v, now, .68f + .16f * Hash(i), .20f + .10f * Hash(i * 7f), a, 2.2f, i * .9f, 4.2f, 2.1f,
                FoamCream, FoamAzure, 21f + i * 9.1f);
        }
        for (int i = 0; i < 10; i++) {
            float a = i * 36f * Deg2Rad + .24f;
            float sp = 4.2f + 3.4f * Hash(i * 5.1f + now);
            var v = new Vector3(Cos(a) * sp, 3.2f + 1.6f * Hash(i * 3.7f), Sin(a) * sp);
            AddMote(MoteKind.MapleDab, center + Vector3.up * .70f + new Vector3(Cos(a), 0, Sin(a)) * 1.15f,
                v, now, .96f + .22f * Hash(i * 2f), .24f + .08f * Hash(i * 9f), a, 3.6f * (i % 2 == 0 ? 1 : -1),
                i * 1.4f, 1.25f, 2.0f, MapleCols[i % MapleCols.Length], PineInk, 41f + i * 6.7f);
        }
    }

    // ④ 20 排山倒海 (奶油白浪花写意弧 + 淡墨水雾)
    public void SpawnWaveSplash(Vector3 origin, Vector3 dir, float now) {
        var side = Vector3.Cross(Vector3.up, dir).normalized;
        AddHalo(origin + dir * .6f + Vector3.up * .04f, now + .04f, .76f, .85f, 3.6f, WaveMist, origin.x * 3.7f);
        for (int i = 0; i < 12; i++) {
            float u = (i / 11f) * 2f - 1f;
            float h = Hash(i * 4.7f + origin.x + now);
            var pos = origin + side * (u * 2.0f) + dir * (.45f + .55f * (1f - u * u)) + Vector3.up * (.38f + .40f * h);
            var vel = dir * (3.0f + 2.5f * h) + side * (u * 2.5f) + Vector3.up * (3.0f + 1.8f * (1f - Abs(u)));
            AddMote(MoteKind.SeaFoamArc, pos, vel, now, .66f + .16f * h, .22f + .10f * h, u * 1.2f, 2.0f * Sign(u + .01f),
                i * .8f, 5.0f, 1.9f, FoamCream, FoamAzure, 53f + i * 8.3f);
        }
        for (int i = 0; i < 5; i++) {
            float u = (i / 4f) * 2f - 1f;
            var pos = origin + side * (u * 1.6f) + dir * .8f + Vector3.up * .48f;
            var vel = dir * 1.6f + side * (u * 1.4f) + Vector3.up * (1.2f + .5f * Hash(i + now));
            AddMote(MoteKind.CyanMist, pos, vel, now + .03f, .76f, .90f + .34f * Hash(i * 3f), u, .3f, i * 1.1f, -.25f, 1.7f,
                WaveMist, WaveMist, 61f + i * 11.1f);
        }
    }

    // ⑤ 41 刃后凝墨 (齐爆后漫天软边写意落杏 + 朱红小点叶)
    public void SpawnRendPetals(Vector3 origin, float now, int intensity = 3) {
        int total = Clamp(8 + intensity * 2, 9, 14);
        for (int i = 0; i < total; i++) {
            float a = i * (360f / total) * Deg2Rad + Hash(i * 3.3f + now) * .5f;
            float sp = 2.8f + 3.0f * Hash(i * 6.1f + origin.z);
            var v = new Vector3(Cos(a) * sp, 2.6f + 1.9f * Hash(i * 2.7f), Sin(a) * sp);
            bool maple = i % 3 == 0;
            AddMote(maple ? MoteKind.MapleDab : MoteKind.ApricotDab,
                origin + Vector3.up * (.80f + .50f * Hash(i * 1.9f)) + new Vector3(Cos(a), 0, Sin(a)) * .45f,
                v, now, .96f + .24f * Hash(i * 5f),
                maple ? .17f + .06f * Hash(i) : .15f + .05f * Hash(i * 3f),
                a, (i % 2 == 0 ? 1 : -1) * (3.0f + 1.6f * Hash(i)),
                i * 1.25f, .95f, 2.1f,
                maple ? MapleCols[i % MapleCols.Length] : ApricotCols[i % ApricotCols.Length],
                PineInk, 71f + i * 5.9f);
        }
    }

    // ⑥ 29 破墨惊雷 (淡墨青烟缓缓升起 + 写意墨色松针细笔)
    public void SpawnThunderMist(Vector3 origin, float now) {
        AddHalo(origin + Vector3.up * .04f, now, .86f, .65f, 3.2f, CyanMistCol, origin.x * 9.3f + now);
        for (int i = 0; i < 7; i++) {
            float a = i * 51.4f * Deg2Rad + Hash(i + now);
            float r = .40f + 1.1f * Hash(i * 4.1f);
            var pos = origin + new Vector3(Cos(a) * r, .40f + .48f * i, Sin(a) * r);
            var vel = new Vector3(Cos(a) * .80f, 1.50f + .75f * Hash(i * 2f), Sin(a) * .65f);
            AddMote(MoteKind.CyanMist, pos, vel, now, .94f + .2f * Hash(i),
                .96f + .44f * Hash(i * 5f), a, .3f, i * 1.7f, -.25f, 1.3f,
                CyanMistCol, CyanMistCol, 83f + i * 7.7f);
        }
        for (int i = 0; i < 12; i++) {
            float a = i * 30f * Deg2Rad + Hash(i * 7.3f + now);
            float sp = 2.6f + 2.6f * Hash(i * 3.1f);
            var pos = origin + Vector3.up * (1.1f + 2.0f * Hash(i * 5.7f)) + new Vector3(Cos(a), 0, Sin(a)) * .60f;
            var vel = new Vector3(Cos(a) * sp, 1.15f + 1.1f * Hash(i * 2.3f), Sin(a) * sp);
            AddMote(MoteKind.PineFlick, pos, vel, now, .96f + .18f * Hash(i),
                .34f + .14f * Hash(i * 4f), a, (i % 2 == 0 ? 1 : -1) * 2.2f, i * 1.1f, 1.3f, 1.9f,
                PineNeedleCol, CyanMistCol, 97f + i * 6.3f);
        }
    }

    // ⑦ 39 笔走龙蛇 (朱砂淡墨光晕 + 轻盈枯苇墨叶写意撇笔)
    public void SpawnCursiveReeds(Vector3 p, Vector3 q, float now) {
        var mid = (p + q) * .5f;
        AddHalo(mid + Vector3.up * .04f, now, .70f, .55f, 2.75f, CursiveWash, mid.x * 4.7f + now);
        for (int i = 0; i < 11; i++) {
            float u = i / 10f;
            float h = Hash(i * 5.3f + now);
            var pos = Vector3.Lerp(p, q, u) + Vector3.up * (.85f + .35f * h);
            float a = i * 137.5f * Deg2Rad + now;
            var vel = new Vector3(Cos(a) * (2.3f + 2.2f * h), 2.0f + 1.4f * h, Sin(a) * (2.3f + 2.2f * h));
            AddMote(MoteKind.ReedFlick, pos, vel, now, .84f + .2f * h, .36f + .15f * h,
                a, (i % 2 == 0 ? 1 : -1) * 3.8f, i * 1.6f, 1.5f, 2.1f,
                i % 3 == 0 ? ReedOchre : ReedInk, CursiveWash, 109f + i * 8.1f);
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

        Color wingCol = b.sunset ? SunsetWing : PineInk;
        float wingWt = b.sunset ? .92f : .18f;
        Color bodyCol = b.sunset ? SunsetTrail : CreamBody;
        Color windCol = b.sunset ? SunsetTrail : AzureWind;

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

        // One delicate trailing pale azure / sunset-apricot wind tail.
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
        if (m.kind == MoteKind.MapleDab || m.kind == MoteKind.ApricotDab || m.kind == MoteKind.PineFlick) {
            pos += camR * (Sin(age * 5.6f + m.phase) * .30f * u);
        }
        float ang = m.rot + m.spin * age;
        float cs = Cos(ang), sn = Sin(ang);
        Vector3 r = camR * cs + camU * sn;
        Vector3 up = -camR * sn + camU * cs;
        float s = m.scale;

        switch (m.kind) {
            case MoteKind.MapleDab: {
                // Xieyi red maple: two crossed soft watercolor brush dabs (authentic Chinese foliage dot-work).
                float tumble = .55f + .45f * Abs(Cos(age * 4.4f + m.phase));
                washBatch.AddDab(pos, r, up * tumble, s * 1.05f, s * .68f, m.color, fade * .88f, m.seed, .34f);
                washBatch.AddDab(pos + up * (.18f * s), (r + up).normalized, (up - r).normalized * tumble,
                    s * .78f, s * .55f, m.color, fade * .76f, m.seed + 2.3f, .38f);
                break;
            }
            case MoteKind.ApricotDab: {
                // Soft-edged pale pink Song apricot blossom dab (zero polygonal outline).
                float tumble = .60f + .40f * Abs(Sin(age * 4.0f + m.phase));
                washBatch.AddDab(pos, r, up * tumble, s * .95f, s * .72f, m.color, fade * .86f, m.seed, .42f);
                break;
            }
            case MoteKind.SeaFoamArc: {
                // Creamy Hu-fen brush-stroked foam wisp + pale azure mist dab.
                float grow = .82f + .35f * Sin(u * PI);
                washBatch.AddDab(pos - up * (.06f * s), r, up, s * 1.25f * grow, s * .78f * grow, m.accent, fade * .52f, m.seed + 1.1f, .72f);
                EmitWisp(washBatch, pos - r * (s * 1.1f), pos + r * (s * 1.1f), .11f * s * grow, m.color, fade * .92f, .12f * s, m.seed, .96f);
                break;
            }
            case MoteKind.PineFlick: {
                // Calligraphic 2-flick pine needle brush marks in dry pine-soot ink.
                for (int k = -1; k <= 1; k += 2) {
                    float a = k * .26f;
                    Vector3 d = r * Cos(a) + up * Sin(a);
                    EmitWisp(inkBatch, pos - d * (.2f * s), pos + d * (1.25f * s), .036f * s, m.color, fade * .88f, .025f * k * s, m.seed + k, .22f);
                }
                break;
            }
            case MoteKind.ReedFlick: {
                // Expressive calligraphic withered-reed ink flick (写意撇笔).
                EmitWisp(inkBatch, pos - r * (.95f * s), pos + r * (1.15f * s) + up * (.18f * s),
                    .068f * s, m.color, fade * .86f, .08f * s, m.seed, .62f);
                break;
            }
            case MoteKind.CyanMist: {
                // Ultra-soft wet-on-wet rising pale cyan-ink smoke wash.
                float swell = 1f + .92f * u;
                washBatch.AddDab(pos, camR, camU, s * 1.35f * swell, s * .92f * swell, m.color, fade * .42f, m.seed, .98f);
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

    public void Render(float now, Camera cam) {
        if (disposed || !cam) return;
        inkBatch.Begin();
        washBatch.Begin();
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
