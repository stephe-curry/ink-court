// song_patina.c — Deterministic Southern Song antique paper-scroll aging & value-separation processor.
// Reads raw RGB24 (W x H), writes raw RGB24 (W x H).
// All procedural paper/patina fields depend strictly on global (x, y) so future 6- or 12-segment
// master scrolls share one continuous, seamless 800-year-old Xuan paper substrate.

#include <stdio.h>
#include <stdlib.h>
#include <stdint.h>
#include <string.h>
#include <math.h>

static inline float clampf(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
static inline float lerpf(float a, float b, float t) { return a + (b - a) * t; }
static inline float smoothstep(float a, float b, float x) {
    float t = clampf((x - a) / (b - a), 0.0f, 1.0f);
    return t * t * (3.0f - 2.0f * t);
}

static inline uint32_t hash2u(int x, int y, uint32_t seed) {
    uint32_t h = (uint32_t)x * 374761393u + (uint32_t)y * 668265263u + seed * 1442695041u;
    h = (h ^ (h >> 13)) * 1274126177u;
    return h ^ (h >> 16);
}
static inline float hash2f(int x, int y, uint32_t seed) {
    return (hash2u(x, y, seed) & 0xFFFFFFu) / 16777216.0f;
}
static float vnoise(float x, float y, uint32_t seed) {
    int ix = (int)floorf(x), iy = (int)floorf(y);
    float fx = x - ix, fy = y - iy;
    float ux = fx * fx * (3.0f - 2.0f * fx);
    float uy = fy * fy * (3.0f - 2.0f * fy);
    float a = hash2f(ix, iy, seed);
    float b = hash2f(ix + 1, iy, seed);
    float c = hash2f(ix, iy + 1, seed);
    float d = hash2f(ix + 1, iy + 1, seed);
    return lerpf(lerpf(a, b, ux), lerpf(c, d, ux), uy);
}
static float fbm(float x, float y, int oct, uint32_t seed) {
    float sum = 0.0f, amp = 0.5f, norm = 0.0f;
    for (int i = 0; i < oct; i++) {
        sum += amp * vnoise(x, y, seed + (uint32_t)i * 31u);
        norm += amp;
        x *= 2.03f; y *= 2.01f; amp *= 0.5f;
    }
    return sum / norm;
}

static void box_blur_sep(const float *src, float *dst, float *tmp, int w, int h, int rad) {
    if (rad <= 0) { memcpy(dst, src, (size_t)w * h * sizeof(float)); return; }
    float inv = 1.0f / (float)(2 * rad + 1);
    for (int y = 0; y < h; y++) {
        const float *row = src + y * w;
        float *trow = tmp + y * w;
        float acc = 0.0f;
        for (int k = -rad; k <= rad; k++) {
            int cx = k < 0 ? 0 : (k >= w ? w - 1 : k);
            acc += row[cx];
        }
        trow[0] = acc * inv;
        for (int x = 1; x < w; x++) {
            int rem = x - rad - 1; if (rem < 0) rem = 0;
            int add = x + rad;     if (add >= w) add = w - 1;
            acc += row[add] - row[rem];
            trow[x] = acc * inv;
        }
    }
    for (int x = 0; x < w; x++) {
        float acc = 0.0f;
        for (int k = -rad; k <= rad; k++) {
            int cy = k < 0 ? 0 : (k >= h ? h - 1 : k);
            acc += tmp[cy * w + x];
        }
        dst[x] = acc * inv;
        for (int y = 1; y < h; y++) {
            int rem = y - rad - 1; if (rem < 0) rem = 0;
            int add = y + rad;     if (add >= h) add = h - 1;
            acc += tmp[add * w + x] - tmp[rem * w + x];
            dst[y * w + x] = acc * inv;
        }
    }
}

int main(int argc, char **argv) {
    if (argc < 5) {
        fprintf(stderr, "Usage: %s in.rgb out.rgb W H [static_mist=0.30] [age=1.0]\n", argv[0]);
        return 1;
    }
    const char *in_path = argv[1];
    const char *out_path = argv[2];
    int W = atoi(argv[3]);
    int H = atoi(argv[4]);
    float static_mist = argc >= 6 ? (float)atof(argv[5]) : 0.30f;
    float age = argc >= 7 ? (float)atof(argv[6]) : 1.0f;
    size_t N = (size_t)W * H;

    uint8_t *in = (uint8_t *)malloc(N * 3);
    uint8_t *out = (uint8_t *)malloc(N * 3);
    FILE *fi = fopen(in_path, "rb");
    if (!fi || fread(in, 1, N * 3, fi) != N * 3) { fprintf(stderr, "read err\n"); return 2; }
    fclose(fi);

    // 1. Extract optical ink density (0 = blank paper, 1 = deepest black) & preserve subtle chroma (e.g. future sunset).
    float *ink = (float *)malloc(N * sizeof(float));
    float *ink_soft1 = (float *)malloc(N * sizeof(float));
    float *ink_soft2 = (float *)malloc(N * sizeof(float));
    float *tmp = (float *)malloc(N * sizeof(float));
    float *warm_tint = (float *)malloc(N * sizeof(float)); // extra red-amber tint if future Seg 4 has sunset wash

    for (size_t i = 0; i < N; i++) {
        float r = in[i*3] / 255.0f;
        float g = in[i*3+1] / 255.0f;
        float b = in[i*3+2] / 255.0f;
        // Relative to raw Seg1 Xuan paper (~0.965, 0.940, 0.888)
        float nr = clampf(r / 0.965f, 0.0f, 1.05f);
        float ng = clampf(g / 0.940f, 0.0f, 1.05f);
        float nb = clampf(b / 0.888f, 0.0f, 1.05f);
        float lum = 0.299f * nr + 0.587f * ng + 0.114f * nb;
        float d = clampf(1.0f - lum, 0.0f, 1.0f);
        ink[i] = d;
        // Detect any deliberate mineral warm pigment (like sunset vermilion/ochre, where nr >> nb)
        warm_tint[i] = clampf((nr - nb) * 1.4f, 0.0f, 1.0f);
    }

    // Two gentle Gaussian-like blurs (2 passes of box blur) to simulate wet-ink capillary absorption & remove AI over-sharpening
    box_blur_sep(ink, ink_soft1, tmp, W, H, 1);
    box_blur_sep(ink_soft1, ink_soft2, tmp, W, H, 1);
    box_blur_sep(ink_soft2, ink_soft1, tmp, W, H, 3);
    box_blur_sep(ink_soft1, ink_soft2, tmp, W, H, 3);

    // Subtle 1px de-sharpened copy
    box_blur_sep(ink, ink_soft1, tmp, W, H, 1);

    // 2. Build antique Song laid Xuan paper substrate + organic mulberry fibers (global (x,y) seeded)
    float *fiber = (float *)calloc(N, sizeof(float));
    int num_cells_x = (W / 64) + 2;
    int num_cells_y = (H / 64) + 2;
    for (int cy = 0; cy < num_cells_y; cy++) {
        for (int cx = 0; cx < num_cells_x; cx++) {
            uint32_t base = hash2u(cx, cy, 9001u);
            // 1 to 2 faint tiny curved bast/mulberry fibers per 64x64 cell
            int count = (base & 3u) == 0 ? 2 : ((base & 1u) ? 1 : 0);
            for (int k = 0; k < count; k++) {
                uint32_t s = hash2u(cx * 7 + k, cy * 13 + k, 4242u);
                float x0 = cx * 64.0f + (s & 255u) * 0.25f;
                float y0 = cy * 64.0f + ((s >> 8) & 255u) * 0.25f;
                float ang = ((s >> 16) & 1023u) * (6.283185f / 1024.0f);
                float len = 7.0f + (((s >> 26) & 63u) / 63.0f) * 20.0f;
                float bend = (hash2f(cx + k*3, cy - k*5, 777u) - 0.5f) * 5.5f;
                float str = (0.022f + 0.038f * hash2f(cx, cy, 888u + k)) * age;
                int steps = (int)(len * 2.0f);
                float dx = cosf(ang), dy = sinf(ang);
                float nx = -dy, ny = dx;
                for (int st = 0; st <= steps; st++) {
                    float u = (float)st / (float)steps;
                    float env = sinf(u * 3.1415926f);
                    float px = x0 + dx * (u * len) + nx * (bend * env);
                    float py = y0 + dy * (u * len) + ny * (bend * env);
                    int ix = (int)floorf(px), iy = (int)floorf(py);
                    if (ix >= 0 && ix < W && iy >= 0 && iy < H) {
                        float val = str * env;
                        if (val > fiber[iy * W + ix]) fiber[iy * W + ix] = val;
                    }
                }
            }
            // Occasional microscopic warm foxing speck (extremely subtle)
            if ((base % 11u) == 0) {
                float fx = cx * 64.0f + hash2f(cx, cy, 131u) * 64.0f;
                float fy = cy * 64.0f + hash2f(cx, cy, 137u) * 64.0f;
                float fr = 1.0f + hash2f(cx, cy, 139u) * 2.2f;
                float fs = (0.016f + 0.022f * hash2f(cx, cy, 149u)) * age;
                int x_lo = (int)floorf(fx - fr - 1), x_hi = (int)ceilf(fx + fr + 1);
                int y_lo = (int)floorf(fy - fr - 1), y_hi = (int)ceilf(fy + fr + 1);
                for (int iy = y_lo; iy <= y_hi; iy++) {
                    if (iy < 0 || iy >= H) continue;
                    for (int ix = x_lo; ix <= x_hi; ix++) {
                        if (ix < 0 || ix >= W) continue;
                        float d2 = (ix - fx)*(ix - fx) + (iy - fy)*(iy - fy);
                        float w = expf(-d2 / (fr * fr * 0.8f));
                        fiber[iy * W + ix] = clampf(fiber[iy * W + ix] + fs * w, 0.0f, 0.14f);
                    }
                }
            }
        }
    }

    // 3. Precompute very subtle irregular 700-year vertical scroll-roll micro-creases (global x seeded)
    float *crease = (float *)calloc((size_t)W, sizeof(float));
    int num_cblocks = (W / 180) + 2;
    for (int cb = 0; cb < num_cblocks; cb++) {
        uint32_t s = hash2u(cb, 19, 31337u);
        if ((s % 3u) == 2u) continue; // irregular spacing ~250-450px
        float cx = cb * 180.0f + 25.0f + (s & 1023u) * (130.0f / 1024.0f);
        float cstr = ((s & 4096u) ? 1.0f : -0.8f) * (0.018f + 0.018f * hash2f(cb, 7, 555u)) * age;
        float cw = 1.1f + 1.0f * hash2f(cb, 11, 556u);
        int lo = (int)floorf(cx - 5), hi = (int)ceilf(cx + 5);
        for (int ix = lo; ix <= hi; ix++) {
            if (ix < 0 || ix >= W) continue;
            float dx = ix - cx;
            // Delicate light/dark paired hair-crease (classic scroll roller micro-fold)
            float profile = expf(-(dx*dx)/(cw*cw)) - 0.55f * expf(-((dx-1.6f)*(dx-1.6f))/(cw*cw*1.4f));
            crease[ix] += cstr * profile;
        }
    }

    // 4. Composite every pixel: aged Song paper + mellow oxidized pine-soot ink + granulation + gentle combat-band atmospheric mist
    // Bright, luminous light-antique Song paper (matches Court.png's airy readability while keeping authentic laid-paper warmth):
    // #f4ebde -> (0.956, 0.922, 0.870)
    const float base_r = 0.956f, base_g = 0.922f, base_b = 0.870f;

    for (int y = 0; y < H; y++) {
        float vy = (float)y / (float)H;
        // Subtle centuries-old top/bottom silk-mounting moisture warmth (keeps left/right seamless!)
        float tb_edge = smoothstep(0.16f, 0.0f, vy) + smoothstep(0.84f, 1.0f, vy);
        // Gentle static value-separation band across lower-mid playable ground (y = 0.44 .. 0.92),
        // keeping upper horizon mountains/pavilion crisp & bottommost rim lightly anchored.
        float band = smoothstep(0.38f, 0.58f, vy) * (1.0f - 0.35f * smoothstep(0.88f, 1.0f, vy));
        // Subtle horizontal bamboo laid-screen rib (帘纹, ~4.6px spacing)
        for (int x = 0; x < W; x++) {
            size_t i = (size_t)y * W + x;
            float gx = (float)x, gy = (float)y;

            // Low-frequency organic oxidation & tea patina clouds
            float patina_macro = fbm(gx * 0.0022f, gy * 0.0031f, 4, 101u) - 0.5f;
            float patina_mid   = fbm(gx * 0.011f,  gy * 0.012f,  3, 202u) - 0.5f;
            float paper_fine   = vnoise(gx * 0.31f, gy * 0.35f, 303u) - 0.5f;
            float paper_grain  = vnoise(gx * 0.95f, gy * 0.88f, 404u) - 0.5f;

            // Bamboo laid screen lines (slightly undulating)
            float wobble = (fbm(gx * 0.008f, gy * 0.008f, 2, 505u) - 0.5f) * 2.2f;
            float laid = sinf((gy + wobble) * (6.283185f / 4.8f));
            // Faint vertical chain lines every ~74px
            float chain_phase = fmodf(gx + wobble * 1.4f, 74.0f);
            float chain = (chain_phase < 1.8f) ? (1.0f - chain_phase / 1.8f) : 0.0f;

            // Paper color modulation (gentle luminous warm-ivory patina drift, never dingy brown)
            float tone_shift = (patina_macro * 0.056f + patina_mid * 0.024f - tb_edge * 0.026f) * age;
            float tex_shift  = (paper_fine * 0.017f + paper_grain * 0.012f + laid * 0.0055f - chain * 0.006f) * age;
            float cr_mod = crease[x] * (0.45f + 0.55f * fbm(gx * 0.02f, gy * 0.009f, 2, 606u));
            float fib = fiber[i];

            float pr = base_r + tone_shift * 0.78f + tex_shift + cr_mod - fib * 0.95f;
            float pg = base_g + tone_shift * 0.96f + tex_shift + cr_mod * 0.95f - fib * 1.15f;
            float pb = base_b + tone_shift * 1.28f + tex_shift * 0.92f + cr_mod * 0.85f - fib * 1.38f;

            // Subtle organic ink-mist cloud for static value separation (preserves all terrain silhouettes,
            // only softens & lifts overly dark/sharp AI grass/rocks inside the playable lower band)
            float mist_cloud = 0.72f + 0.28f * fbm(gx * 0.0038f, gy * 0.0065f, 3, 707u);
            float mist = clampf(static_mist * band * mist_cloud, 0.0f, 0.58f);

            // Wet-ink capillary softening: blend crisp AI ink slightly into 1px blurred ink & broader wet bleed
            float d_raw = ink[i];
            float d_s1  = ink_soft1[i];
            float d_s2  = ink_soft2[i];
            // Stronger de-sharpening on very crisp high-frequency strokes & inside the combat band
            float hf = fabsf(d_raw - d_s1);
            float bleed_w = clampf(0.28f + hf * 0.95f + mist * 0.45f, 0.0f, 0.72f);
            float d = lerpf(d_raw, d_s1, bleed_w);
            // Tiny wet-wash halo on medium/dark strokes so ink feels absorbed into raw Xuan paper
            d = clampf(d + fmaxf(0.0f, d_s2 - d) * 0.14f, 0.0f, 1.0f);

            // Pigment granulation in paper valleys (only where ink is present)
            float gran = 1.0f + (paper_fine * 0.22f + laid * 0.045f) * smoothstep(0.04f, 0.28f, d) * age;
            d = clampf(d * gran, 0.0f, 1.0f);

            // Apply gentle static combat-band mist veil (compresses dark ink contrast smoothly toward aged paper)
            d = d * (1.0f - mist);
            // Extra mild cap specifically on harsh foreground charcoal rocks inside combat band so 3D fighters always pop
            float max_ink = lerpf(0.74f, 0.34f, band);
            // Slope-1.0 tanh soft shoulder: keeps delicate misty highlights luminous while gracefully capping dark ground ink.
            d = max_ink * tanhf((d * 0.96f) / max_ink);
            d = clampf(d, 0.0f, max_ink);

            // Aged Song pine-soot ink attenuation (slightly warm-sepia in midtones, mellow charcoal-umber in darks;
            // multiplied directly onto the aged Xuan paper substrate so ink & paper are physically ONE surface!)
            float tr = 1.0f - d * 0.92f;
            float tg = 1.0f - d * 0.95f;
            float tb = 1.0f - d * 1.01f;

            // Preserve any warm mineral sunset wash (for future Seg 4) gently muted by age
            float wt = warm_tint[i];
            if (wt > 0.02f) {
                float ir = in[i*3] / 255.0f, ig = in[i*3+1] / 255.0f, ib = in[i*3+2] / 255.0f;
                float m = clampf(wt * 0.72f, 0.0f, 0.75f);
                tr = lerpf(tr, clampf(ir / 0.95f, 0.2f, 1.02f), m);
                tg = lerpf(tg, clampf(ig / 0.93f, 0.2f, 1.00f), m);
                tb = lerpf(tb, clampf(ib / 0.89f, 0.2f, 0.98f), m);
            }

            float fr = clampf(pr * tr, 0.0f, 1.0f);
            float fg = clampf(pg * tg, 0.0f, 1.0f);
            float fb = clampf(pb * tb, 0.0f, 1.0f);

            out[i*3]   = (uint8_t)(fr * 255.0f + 0.5f);
            out[i*3+1] = (uint8_t)(fg * 255.0f + 0.5f);
            out[i*3+2] = (uint8_t)(fb * 255.0f + 0.5f);
        }
    }

    FILE *fo = fopen(out_path, "wb");
    if (!fo || fwrite(out, 1, N * 3, fo) != N * 3) { fprintf(stderr, "write err\n"); return 3; }
    fclose(fo);
    free(in); free(out); free(ink); free(ink_soft1); free(ink_soft2); free(tmp); free(warm_tint); free(fiber); free(crease);
    return 0;
}
