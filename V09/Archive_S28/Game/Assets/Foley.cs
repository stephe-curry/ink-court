using UnityEngine;
using static UnityEngine.Mathf;

// Purely procedural offline-synthesized martial & poetic foley:
// - Combo-progressive blade whooshes (light snap -> bright whip -> deep silk tear)
// - Dynamic ±7% pitch variation on multi-voice pool (no pitch-bending active sounds)
// - Sub-bass 88Hz->36Hz chest thump on heavy/crit/kill impacts
// - Longquan metallic sword overtones (2680/4120/5890Hz)
// - 35ms vacuum suck-in -> booming impact-frame detonation
// - Soaring Song crane cry + soft wing wind-brush & ancient bronze coin chime
public partial class Court {
    readonly AudioClip[,] fx = new AudioClip[4, 7];
    AudioClip craneFx, coinFx, swordRingFx, impactBoomFx;
    AudioSource[] voices;
    int voiceCursor, pitchStep;

    void InitFoley() {
        voices = new AudioSource[6];
        voices[0] = source;
        for (int i = 1; i < voices.Length; i++) voices[i] = cam.gameObject.AddComponent<AudioSource>();
        for (int i = 0; i < 7; i++) for (int j = 0; j < 4; j++) fx[j, i] = Synthesize(j, i);
        craneFx = SynthesizeCrane();
        coinFx = SynthesizeCoin();
        swordRingFx = SynthesizeSwordRing();
        impactBoomFx = SynthesizeImpactBoom();
    }

    float NextPitch(float spread = .07f) {
        pitchStep++;
        float h = Repeat(Sin(pitchStep * 12.9898f + 78.233f) * 43758.5453f, 1f);
        return 1f + (h * 2f - 1f) * spread;
    }

    void EmitClip(AudioClip clip, float gain, float pitch = 1f) {
        if (!clip) return;
        if (!source.mute && voices != null && voices.Length > 0) {
            var v = voices[voiceCursor];
            voiceCursor = (voiceCursor + 1) % voices.Length;
            v.mute = false;
            v.pitch = pitch;
            v.PlayOneShot(clip, gain);
        }
        if (recording) RecordEffect(clip, gain, pitch);
    }

    void Play(int kind, int attackIndex) {
        if (!fx[kind, attackIndex]) fx[kind, attackIndex] = Synthesize(kind, attackIndex);
        var clip = fx[kind, attackIndex];
        float gain = kind == 0 ? .66f : kind == 2 ? .96f : kind == 3 ? .78f : .88f;
        float pitch = kind == 3 ? NextPitch(.03f) : NextPitch(.07f);
        EmitClip(clip, gain, pitch);
        // Layer singing Longquan sword ring on draw cuts, crits, and lethal heavy impacts.
        if (Enhanced && (kind == 2 || (kind == 1 && (attackIndex >= 4 || fullPower)) || (kind == 0 && attackIndex >= 5))) {
            EmitClip(swordRingFx, kind == 2 ? .46f : .34f, NextPitch(.05f));
        }
    }

    void PlaySwordRing(float gain = .75f) {
        if (!swordRingFx) swordRingFx = SynthesizeSwordRing();
        EmitClip(swordRingFx, gain, NextPitch(.05f));
    }

    void PlayImpactBoom() {
        if (!impactBoomFx) impactBoomFx = SynthesizeImpactBoom();
        if (recording) DuckMixdown(.035f, .18f);
        EmitClip(impactBoomFx, .98f, NextPitch(.04f));
    }

    void PlayCrane() {
        if (!craneFx) craneFx = SynthesizeCrane();
        EmitClip(craneFx, .58f, NextPitch(.05f));
    }

    void PlayCoinChime() {
        if (!coinFx) coinFx = SynthesizeCoin();
        EmitClip(coinFx, .74f, NextPitch(.04f));
    }

    static AudioClip MakeClip(string name, float[] data, int hz = 44100) {
        var clip = AudioClip.Create(name, data.Length, 1, hz, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Synthesize(int kind, int k) {
        const int hz = 44100;
        var c = Cut.All[k];
        var rng = new System.Random(123 + kind * 77 + k * 13);
        float len = kind == 0 ? c.contact + .20f : kind == 2 ? .52f : kind == 3 ? .46f : .42f;
        var s = new float[(int)(hz * len)];
        float body = 0, air = 0, wood = 0, subPhase = 0, sweepPhase = 0;

        for (int i = 0; i < s.Length; i++) {
            float t = (float)i / hz;
            float n = (float)rng.NextDouble() * 2f - 1f;
            body += .038f * (n - body);
            air += .56f * (n - air);
            wood += .17f * (n - wood);
            float high = n - wood;

            float mix;
            if (kind == 0) {
                // Combo-progressive whoosh:
                // k=0: light crisp air snap | k=1: brighter faster whip | k=2: deep silk-tearing cleave | k>=3: heavy resonant draw
                float peak = (t - c.contact * .76f) / (.028f + c.wind * .24f);
                float env = Exp(-(k == 0 ? 2.5f : k == 1 ? 1.8f : .85f) * peak * peak);
                float freq = k == 0 ? 920f + 2200f * t : k == 1 ? 1280f + 4200f * t : k == 2 ? 420f + 1250f * t : 540f + 2400f * t;
                sweepPhase += 2f * PI * freq / hz;
                if (k == 0) {
                    mix = (.62f * (air - body) + .54f * wood + .14f * high) * env;
                } else if (k == 1) {
                    mix = (.58f * wood + .46f * air + .16f * Sin(sweepPhase) + .18f * high) * env * 1.08f;
                } else if (k == 2) {
                    // Deep tearing silk + chest weight on 3rd strike.
                    float tear = (wood - body * .5f) * Exp(-Abs(t - c.contact * .82f) * 26f);
                    mix = (1.72f * body + .68f * tear + .22f * air + .12f * Sin(sweepPhase)) * env * 1.18f;
                } else {
                    float sheen = (.10f * Sin(2f * PI * 2680f * t) + .06f * Sin(2f * PI * 4120f * t)) * Exp(-t * 14f);
                    mix = (1.68f * body + .74f * (wood - body) + .24f * air + sheen) * env * 1.38f;
                }
            } else if (kind == 3) {
                // Charge-ready / parry glint: crisp Longquan steel shimmer.
                float ring = .42f * Sin(2f * PI * 2680f * t) * Exp(-8.5f * t)
                           + .30f * Sin(2f * PI * 4120f * t) * Exp(-11.5f * t)
                           + .18f * Sin(2f * PI * 5890f * t) * Exp(-15.0f * t);
                float ping = (air - wood) * .55f * Exp(-38f * t);
                mix = (ring + ping) * (1f - Exp(-t * 420f));
            } else {
                // Impact (kind==1) & Lethal Kill (kind==2):
                // Sub-bass 88Hz -> 36Hz chest thump + sharp flesh/paper crack + silk rip + metallic sword harmonics.
                float subFreq = 36f + (k >= 2 || kind == 2 ? 52f : 38f) * Exp(-t * 15f);
                subPhase += 2f * PI * subFreq / hz;
                float subAmp = (kind == 2 ? .95f : k >= 2 ? .76f : k == 1 ? .46f : .34f) * Exp(-t * (kind == 2 ? 7.5f : 11.5f));
                float thump = Sin(subPhase) * subAmp;

                float midPunch = Sin((k == 0 ? 740f : k == 1 ? 580f : 360f) * t + 3.4f * (1f - Exp(-90f * t))) * Exp(-26f * t) * .42f;
                float crack = high * .78f * Exp(-95f * t);
                float rip = (wood + body * .85f) * .88f * Exp(-17f * t);
                float steel = (.22f * Sin(2f * PI * 2680f * t) * Exp(-9f * t)
                             + .15f * Sin(2f * PI * 4120f * t) * Exp(-12f * t)
                             + .09f * Sin(2f * PI * 5890f * t) * Exp(-16f * t))
                             * (kind == 2 ? 1.15f : k >= 2 ? .85f : k == 1 ? .55f : .32f);

                mix = thump + midPunch + crack + rip + steel;
                if (kind == 2) {
                    // Secondary resonant snap & deep ink burst tail on kill.
                    mix += .54f * body * Exp(-7.5f * t) + .42f * (air - wood) * Exp(-Abs(t - .048f) * 62f);
                }
            }
            s[i] = Clamp(Tanh(mix * 1.12f), -.97f, .97f);
        }
        return MakeClip("Court foley", s, hz);
    }

    // Singing Longquan sword ring (2680Hz + 4120Hz + 5890Hz non-integer steel partials).
    static AudioClip SynthesizeSwordRing() {
        const int hz = 44100;
        var s = new float[(int)(hz * .68f)];
        var rng = new System.Random(901);
        float air = 0;
        for (int i = 0; i < s.Length; i++) {
            float t = (float)i / hz;
            float n = (float)rng.NextDouble() * 2f - 1f;
            air += .62f * (n - air);
            float env = 1f - Exp(-t * 520f);
            float shimmer = 1f + .16f * Sin(2f * PI * 14f * t);
            float ring = .38f * Sin(2f * PI * 2680f * t) * Exp(-5.2f * t)
                       + .28f * Sin(2f * PI * 4120f * t) * Exp(-7.4f * t)
                       + .19f * Sin(2f * PI * 5890f * t) * Exp(-10.5f * t)
                       + .14f * Sin(2f * PI * 1790f * t) * Exp(-4.6f * t);
            float scrape = (n - air) * .48f * Exp(-55f * t);
            s[i] = Clamp((ring * shimmer + scrape) * env, -.96f, .96f);
        }
        return MakeClip("Longquan ring", s, hz);
    }

    // Impact Frame: 35ms vacuum suck-in -> explosive 88Hz->36Hz chest drum + steel detonation.
    static AudioClip SynthesizeImpactBoom() {
        const int hz = 44100;
        var s = new float[(int)(hz * .62f)];
        var rng = new System.Random(773);
        float low = 0, band = 0, subPhase = 0;
        const float vac = .035f;
        for (int i = 0; i < s.Length; i++) {
            float t = (float)i / hz;
            float n = (float)rng.NextDouble() * 2f - 1f;
            low += .032f * (n - low);
            band += .24f * (n - band);
            float mix;
            if (t < vac) {
                // Reverse vacuum intake breath rising tightly into silence cut at 35ms.
                float u = t / vac;
                float suck = Pow(u, 2.2f) * (1f - SmoothStep(0f, 1f, InverseLerp(.86f, 1f, u)));
                mix = (low * 1.15f + (band - low) * .45f) * suck * .55f;
            } else {
                float u = t - vac;
                float subFreq = 36f + 52f * Exp(-u * 13f);
                subPhase += 2f * PI * subFreq / hz;
                float drum = 1.05f * Sin(subPhase) * Exp(-u * 6.4f);
                float snap = (n - band) * .85f * Exp(-u * 85f);
                float bodyBoom = low * 1.45f * Exp(-u * 8.5f);
                float ring = (.34f * Sin(2f * PI * 2680f * u) * Exp(-u * 6.5f)
                            + .24f * Sin(2f * PI * 4120f * u) * Exp(-u * 9.0f)
                            + .16f * Sin(2f * PI * 5890f * u) * Exp(-u * 12.5f));
                mix = drum + snap + bodyBoom + ring;
            }
            s[i] = Clamp(Tanh(mix * 1.15f), -.98f, .98f);
        }
        return MakeClip("Impact boom", s, hz);
    }

    // Poetic aftermath: distant resonant crane cry + soft silk wing wind-brush.
    static AudioClip SynthesizeCrane() {
        const int hz = 44100;
        var s = new float[(int)(hz * .86f)];
        var rng = new System.Random(517);
        float lp1 = 0, lp2 = 0, phase = 0;
        for (int i = 0; i < s.Length; i++) {
            float t = (float)i / hz;
            float n = (float)rng.NextDouble() * 2f - 1f;
            lp1 += .18f * (n - lp1);
            lp2 += .045f * (n - lp2);
            float breeze = lp1 - lp2;

            // Gentle fluttering wing-wind bursts (2-3 soft beats).
            float wingEnv = (.55f + .45f * Sin(2f * PI * 5.2f * t)) * SmoothStep(0f, 1f, InverseLerp(0f, .07f, t)) * (1f - SmoothStep(0f, 1f, InverseLerp(.42f, .86f, t)));
            float wings = breeze * 1.45f * wingEnv;

            // Clear distant Song crane cry: rising grace note then graceful downward glide with subtle vibrato.
            float callEnv = SmoothStep(0f, 1f, InverseLerp(.04f, .11f, t)) * (1f - SmoothStep(0f, 1f, InverseLerp(.28f, .74f, t)));
            float pitchCurve = 1240f + 340f * Exp(-Pow((t - .15f) / .085f, 2f)) - 220f * SmoothStep(0f, 1f, InverseLerp(.18f, .68f, t));
            float vib = 1f + .018f * Sin(2f * PI * 19f * t);
            phase += 2f * PI * (pitchCurve * vib) / hz;
            float call = (.52f * Sin(phase) + .24f * Sin(phase * 2.01f) * Exp(-t * 2.8f) + .09f * Sin(phase * 3.03f) * Exp(-t * 4.5f))
                       * callEnv * .58f;

            s[i] = Clamp(wings + call, -.95f, .95f);
        }
        return MakeClip("Crane cry", s, hz);
    }

    // Ancient bronze coin chime for 18 破财消灾 (zero floating text).
    static AudioClip SynthesizeCoin() {
        const int hz = 44100;
        var s = new float[(int)(hz * .52f)];
        var rng = new System.Random(818);
        for (int i = 0; i < s.Length; i++) {
            float t = (float)i / hz;
            float n = (float)rng.NextDouble() * 2f - 1f;
            float Strike(float u, float amp) {
                if (u < 0f) return 0f;
                float env = 1f - Exp(-u * 900f);
                return amp * env * (
                    .48f * Sin(2f * PI * 3340f * u) * Exp(-u * 10.5f)
                  + .34f * Sin(2f * PI * 5180f * u) * Exp(-u * 13.5f)
                  + .22f * Sin(2f * PI * 7620f * u) * Exp(-u * 18.0f)
                  + .14f * n * Exp(-u * 120f)
                );
            }
            float mix = Strike(t, 1.0f) + Strike(t - .044f, .62f) + Strike(t - .095f, .30f);
            s[i] = Clamp(mix, -.95f, .95f);
        }
        return MakeClip("Bronze coin", s, hz);
    }

    static float Tanh(float x) {
        float e = Exp(Clamp(2f * x, -12f, 12f));
        return (e - 1f) / (e + 1f);
    }
}
