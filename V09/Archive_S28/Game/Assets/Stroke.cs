using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using System.Collections.Generic;

// Each cross section follows the projected tip as the animation advances.
public sealed class Stroke {
    const int MaxPath = 160;
    const MeshUpdateFlags FastMesh = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
    static readonly int[] RibbonTris = BuildTris();
    static int[] BuildTris() {
        var t = new int[(MaxPath - 1) * 6];
        for (int i = 1; i < MaxPath; i++) {
            int n = 2 * i, k = (i - 1) * 6;
            t[k] = n - 2; t[k + 1] = n; t[k + 2] = n - 1;
            t[k + 3] = n - 1; t[k + 4] = n; t[k + 5] = n + 1;
        }
        return t;
    }

    readonly Vector3[] path = new Vector3[MaxPath];
    readonly float[] progress = new float[MaxPath];
    readonly Vector3[] pts = new Vector3[MaxPath * 2];
    readonly Vector2[] uvs = new Vector2[MaxPath * 2];
    readonly Mesh mesh = new Mesh();
    readonly GameObject obj = new GameObject("Brush | laid ink");
    readonly MeshRenderer rend;
    static Shader inkShader;
    readonly Material mat;
    float width, life, seed; bool vertical;
    int cut, prevVc;
    static readonly Stack<Stroke> dry = new();
    bool pooled;

    public static Stroke Rent(float width, float life, int cut = -1) {
        var s = dry.Count == 0 ? new Stroke(width, life, cut) : dry.Pop();
        if (s.pooled) {
            s.width = width; s.life = life; s.cut = cut; s.age = 0; s.count = 0; s.sealedEnd = false;
            s.seed = Random.Range(.5f, 90f);
            s.mat.SetFloat("_Seed", s.seed); s.mat.SetFloat("_Cut", cut); s.mat.SetFloat("_Fade", 0);
            s.mat.SetFloat("_Mask", 32); s.mat.SetFloat("_Impasto", .15f);
            s.mat.SetVector("_Mineral", Vector4.zero); s.mat.SetFloat("_MineralWeight", 0);
            s.obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            s.obj.transform.localScale = Vector3.one;
            s.rend.enabled = false;
            s.obj.SetActive(true);
        }
        s.mat.renderQueue = 2996; s.mat.SetFloat("_Mask", 32); s.pooled = true;
        return s;
    }
    public static void Warm() {
        var loaded = new Stroke[48];
        for (int j = 0; j < loaded.Length; j++) {
            loaded[j] = Rent(.34f, .32f);
            for (int i = 0; i < 64; i++) loaded[j].Add(new Vector3(i * .03f, 0, 0), i / 63f);
            loaded[j].Redraw();
        }
        foreach (var s in loaded) s.Dispose();
    }
    public static void ClearCache() {
        while (dry.Count > 0) dry.Pop().Release();
    }
    int count;
    float age;
    public bool sealedEnd;
    public Stroke(float width, float life, int cut = -1) {
        this.cut = cut;
        this.width = width; this.life = life;
        mesh.MarkDynamic();
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(48f, 32f, 48f));
        if (!inkShader) inkShader = Resources.Load<Shader>("Stroke");
        mat = new Material(inkShader);
        seed = Random.Range(.5f, 90f); mat.SetFloat("_Seed", seed); mat.SetFloat("_Cut", cut);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        rend = obj.AddComponent<MeshRenderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }
    public float Relief => mat.GetFloat("_Impasto");
    public void Mineral(Color color, float density) {
        mat.SetFloat("_Impasto", .95f); mat.renderQueue = 2996; mat.SetFloat("_Mask", 32);
        mat.SetVector("_Mineral", color); mat.SetFloat("_MineralWeight", density);
    }
    public void Hide() => obj.SetActive(false);
    int lastQueue = -1;
    float lastDensity = -1, lastOpacity = -1;
    Color lastPigment;
    public void Reserve(float span, Color color, float tint, float opacity, int queue, bool screen) {
        if (!obj.activeSelf) obj.SetActive(true);
        width = span; count = 0; vertical = screen;
        if (lastQueue < 0) { mat.SetFloat("_Mask", 32); mat.SetFloat("_Impasto", .95f); }
        if (lastQueue != queue) {
            mat.SetFloat("_Warning", queue >= 3008 ? 1 : 0);
            mat.renderQueue = lastQueue = queue;
        }
        if (lastPigment != color) mat.SetVector("_Mineral", lastPigment = color);
        if (lastDensity != tint) mat.SetFloat("_MineralWeight", lastDensity = tint);
        if (lastOpacity != opacity) mat.SetFloat("_Opacity", lastOpacity = opacity);
    }
    public void Project(Vector3 tip, Vector3 direction, float length) {
        obj.transform.SetPositionAndRotation(tip, Quaternion.LookRotation(direction));
        obj.transform.localScale = new Vector3(1, 1, length);
    }
    public void Add(Vector3 point, float phase) {
        if (count >= MaxPath || sealedEnd) return;
        if (count > 0 && (path[count - 1] - point).sqrMagnitude < .0001f) return;
        progress[count] = phase;
        path[count++] = point;
    }
    public void Redraw() {
        if (count < 2) { rend.enabled = false; return; }
        rend.enabled = true;
        int vc = count * 2;
        int ic = (count - 1) * 6;
        float lastProg = progress[count - 1];
        for (int i = 0; i < count; i++) {
            float u = progress[i];
            Vector3 tangent = path[Min(count - 1, i + 1)] - path[Max(0, i - 1)];
            Vector3 across = vertical ? Vector3.right : Vector3.Cross(Vector3.up, tangent).normalized;
            float pressure = Pow(Max(0, Sin(PI * u)), .68f) * (1.65f - 1.24f * u);
            if (cut == 0) pressure *= .46f + .32f * u;
            if (cut == 1) pressure *= .50f + 2.24f * u;
            if (cut == 2) pressure *= .94f + .24f * Sin(PI * 3 * u);
            float tip = SmoothStep(0, 1, (lastProg - u) / .19f);
            float pulse = 1 + .13f * Sin(19 * u + seed) + .08f * Sin(39 * u + seed * .4f);
            Vector3 span = across * (width * (.018f + pressure * tip * pulse) * 1.17f);
            int n = 2 * i;
            pts[n] = path[i] - span;
            pts[n + 1] = path[i] + span;
            uvs[n] = new Vector2(u, 0);
            uvs[n + 1] = new Vector2(u, 1);
        }
        if (vc < prevVc) {
            mesh.SetIndices(RibbonTris, 0, ic, MeshTopology.Triangles, 0, false);
            mesh.SetVertices(pts, 0, vc, FastMesh);
            mesh.SetUVs(0, uvs, 0, vc, FastMesh);
        } else {
            mesh.SetVertices(pts, 0, vc, FastMesh);
            mesh.SetUVs(0, uvs, 0, vc, FastMesh);
            if (vc != prevVc) mesh.SetIndices(RibbonTris, 0, ic, MeshTopology.Triangles, 0, false);
        }
        prevVc = vc;
    }
    public bool Tick(float dt) {
        if (!sealedEnd) return false;
        if (age == 0) Redraw();
        age += dt;
        if (age >= life) { Dispose(); return true; }
        mat.SetFloat("_Fade", age / life);
        return false;
    }
    public void Dispose() {
        if (!pooled || dry.Count >= 56) { Release(); return; }
        Hide(); count = 0; dry.Push(this);
    }
    void Release() { Object.Destroy(mesh); Object.Destroy(mat); Object.Destroy(obj); }
}
