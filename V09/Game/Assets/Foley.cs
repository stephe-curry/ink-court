using UnityEngine;
using static UnityEngine.Mathf;

public partial class Court {
    readonly AudioClip[,] fx = new AudioClip[4, 7];
    AudioClip phoenixFx, craneFx, coinFx, swordRingFx, impactBoomFx;
    AudioSource[] voices;
    int voiceCursor, pitchStep;

    AudioClip breathFx;
    AudioSource windBed,waterBed;
    float[] windNoise,waterNoise;
    AudioSource Bed(bool water,out float[] data){
        var rng=new System.Random(water?78:77);
        data=new float[44100*6];
        float low=0,high=0,power=0;
        for(int i=0;i<data.Length;i++){
            float n=(float)rng.NextDouble()*2-1;
            low+=(n-low)*(water?.22f:.085f);
            high+=(n-high)*(water?.034f:.014f);
            float phase=i*2*PI/data.Length;
            float pulse=water?.62f+.34f*Sin(phase*7+Sin(phase*3)):.76f+.19f*Sin(phase*2);
            data[i]=(low-high)*pulse*Clamp01(Min(i,data.Length-1-i)/780f);
            power+=data[i]*data[i];
        }
        float gain=(water?.012f:.016f)*Sqrt(data.Length/power);
        for(int i=0;i<data.Length;i++)data[i]*=gain;
        var bed=cam.gameObject.AddComponent<AudioSource>();
        bed.loop=true;bed.volume=0;bed.clip=MakeClip(water?"Ripples":"Breeze",data);
        if(!Auto)bed.Play();
        return bed;
    }
    void Ambience(){
        windBed.mute=waterBed.mute=source.mute||!OnScroll;
        windBed.volume=1;
        waterBed.volume=MoveTowards(waterBed.volume,sailing?1:0,Time.unscaledDeltaTime*3);
    }
    void RecordBed(){
        for(int i=sampleStart;i<sampleStart+735;i++){
            int k=i%windNoise.Length;
            mixdown[i]+=windNoise[k]+waterNoise[k]*waterBed.volume;
        }
    }
    void InitFoley() {
        if(!review&&!plum){
            windBed=Bed(false,out windNoise);waterBed=Bed(true,out waterNoise);
            var data=new float[8379];var rng=new System.Random(49);
            for(int i=0;i<data.Length;i++){
                float t=i/44100f;
                data[i]=Clamp01(i/75f)*Exp(-42*t)*(.25f*Sin(6350*t)+.12f*Sin(11113*t)+.27f*((float)rng.NextDouble()-.5f));
            }
            breathFx=MakeClip("Catch",data);
        }
        voices = new AudioSource[6];
        voices[0] = source;
        for (int i = 1; i < voices.Length; i++) voices[i] = cam.gameObject.AddComponent<AudioSource>();
        for (int i = 0; i < 7; i++) for (int j = 0; j < 4; j++) fx[j, i] = Synthesize(j, i);
        phoenixFx=SynthesizePhoenix();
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
        if(Enhanced && kind==0 && attackIndex==6) PlaySwordRing(.45f);
    }

    double nextRing, nextWing, nextPhoenix;
    double SoundTime => recording ? sampleStart/44100.0 : Time.unscaledTimeAsDouble;
    bool Ready(ref double deadline,double gap){
        if((source.mute&&!recording)||SoundTime<deadline)return false;
        deadline=SoundTime+gap;
        return true;
    }
    void PlaySwordRing(float gain){
        if(Ready(ref nextRing,.36))EmitClip(swordRingFx,Min(.46f,gain),NextPitch(.04f));
    }
    void PlayPhoenix(){
        if(Ready(ref nextPhoenix,.25))EmitClip(phoenixFx,.74f,NextPitch(.025f));
    }

    void PlayImpactBoom() {
        if (!impactBoomFx) impactBoomFx = SynthesizeImpactBoom();
        if (recording) DuckMixdown(.035f, .18f);
        EmitClip(impactBoomFx, .98f, NextPitch(.04f));
    }

    void PlayCrane() {
        if(Ready(ref nextWing,1.85))EmitClip(craneFx,.20f,NextPitch(.03f));
    }

    void PlayCoinChime() {
        if (!coinFx) coinFx = SynthesizeCoin();
        EmitClip(coinFx, .31f, NextPitch(.04f));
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
                    mix = (.58f * wood + .46f * air + .025f * Sin(sweepPhase) + .18f * high) * env * 1.08f;
                } else if (k == 2) {
                    // Deep tearing silk + chest weight on 3rd strike.
                    float tear = (wood - body * .5f) * Exp(-Abs(t - c.contact * .82f) * 26f);
                    mix = (1.72f * body + .68f * tear + .22f * air + .02f * Sin(sweepPhase)) * env * 1.18f;
                } else {
                    mix = (1.68f*body+.74f*(wood-body)+.24f*air)*env*1.38f;
                }
            } else if(kind==3){
                mix=(air-wood)*.75f*Exp(-24*t);
            } else {
                float subFreq=38+42*Exp(-t*16);
                subPhase += 2f * PI * subFreq / hz;
                float subAmp = (kind == 2 ? .95f : k >= 2 ? .76f : k == 1 ? .46f : .34f) * Exp(-t * (kind == 2 ? 7.5f : 11.5f));
                float thump = Sin(subPhase) * subAmp;

                float midPunch = Sin((k == 0 ? 740f : k == 1 ? 580f : 360f) * t + 3.4f * (1f - Exp(-90f * t))) * Exp(-26f * t) * .42f;
                float crack = high * .78f * Exp(-95f * t);
                float rip = (wood + body * .85f) * .88f * Exp(-17f * t);
                float tear=(air-wood)*(.45f+.32f*Sin(373*t+wood))*Exp(-24*t);
                mix=thump+midPunch+crack+rip+tear;
                if (kind == 2) {
                    // Secondary resonant snap & deep ink burst tail on kill.
                    mix += .54f * body * Exp(-7.5f * t) + .42f * (air - wood) * Exp(-Abs(t - .048f) * 62f);
                }
            }
            s[i] = Clamp(Tanh(mix * 1.12f), -.97f, .97f);
        }
        return MakeClip("Court foley", s, hz);
    }

    static AudioClip SynthesizeSwordRing(){
        var s=new float[13230];
        float low=0;
        for(int i=0;i<s.Length;i++){
            float t=i/44100f;
            float steel=.52f*Sin(2*PI*1743*t)+.26f*Sin(2*PI*3089*t)*Exp(-8*t);
            low+=.29f*(steel-low);
            s[i]=low*(1-Exp(-550*t))*Exp(-12*t)*Clamp01((.30f-t)*32);
        }
        return MakeClip("Longquan",s);
    }
    static AudioClip SynthesizePhoenix(){
        const int hz=44100;
        var s=new float[hz/2];
        var rng=new System.Random(29);
        float low=0,band=0,warm=0,phase=0,voice=0;
        for(int i=0;i<s.Length;i++){
            float t=i/(float)hz,n=(float)rng.NextDouble()*2-1;
            float gust=Exp(-58*(t-.15f)*(t-.15f));
            low+=.024f*(n-low);
            band+=(.06f+.11f*gust)*(n-band);
            warm+=.23f*(band-low-warm);
            phase+=2*PI*(620+315*Exp(-72*(t-.19f)*(t-.19f))+low*48)/hz;
            voice+=.115f*(Sin(phase)-voice);
            float far=.078f*voice*Exp(-95*(t-.24f)*(t-.24f));
            float silk=.32f*(n-band)*Exp(-54*t);
            s[i]=Tanh(silk+2.3f*warm*gust+far)*Clamp01((.5f-t)*19);
        }
        return MakeClip("Phoenix wind",s);
    }

    // Impact Frame: 35ms vacuum suck-in -> explosive 88Hz->36Hz chest drum + paper snap.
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
                mix=drum+snap+bodyBoom;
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
            float wingEnv = (.55f + .45f * Sin(2f * PI * 3.6f * t)) * SmoothStep(0f, 1f, InverseLerp(0f, .07f, t)) * (1f - SmoothStep(0f, 1f, InverseLerp(.42f, .86f, t)));
            float wings = breeze * 1.45f * wingEnv;

            phase+=2*PI*(732-98*t+21*lp2)/hz;
            float call=.032f*Sin(phase)*Exp(-39*(t-.37f)*(t-.37f));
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
