using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    readonly AudioClip[,] fx=new AudioClip[4,7];
    void Play(int kind,int attackIndex){
        if(!fx[kind,attackIndex])fx[kind,attackIndex]=Synthesize(kind,attackIndex);
        var clip=fx[kind,attackIndex];
        source.PlayOneShot(clip,kind==0?.62f:.85f);
        if(recording)RecordEffect(clip,kind==0?.62f:.85f);
    }
    static AudioClip Synthesize(int kind,int k){
        const int hz=44100;
        var c=Cut.All[k];
        var rng=new System.Random(123+kind*77+k);
        var s=new float[(int)(hz*(kind==0?c.contact+.18f:.38f))];
        float body=0,air=0,wood=0;
        for(int i=0;i<s.Length;i++){
            float t=(float)i/hz,n=(float)rng.NextDouble()*2-1;
            body+=.042f*(n-body);air+=.52f*(n-air);wood+=.16f*(n-wood);
            float peak=(t-c.contact*.77f)/(.033f+c.wind*.28f);
            float mix;
            if(kind==0){
                // Narrow snap, rising whistle, then a broad low rush.
                if(k==0)mix=(.52f*air+.69f*wood)*Exp(-2.1f*peak*peak);
                else if(k==1)mix=(.7f*wood+.34f*air+.105f*Sin(t*(1350+9800*t)))*Exp(-peak*peak);
                else if(k==2)mix=(1.88f*body+.25f*wood+.09f*air)*Exp(-.67f*peak*peak);
                else mix=(1.55f*body+.68f*(wood-body)+.17f*air)*Exp(-peak*peak)*1.52f;
            }
            else if(kind==3)mix=(air-wood)*.8f*Exp(-21*t);
            else {
                float bass=Sin((k==0?815:k==1?620:k==2?389:484)*t+3.8f*(1-Exp(-82*t)))*Exp(-29*t);
                float crack=(n-wood)*Exp(-88*t);
                float rip=(wood+body)*Exp(-18*t);
                mix=.53f*bass+.62f*crack+.84f*rip+.12f*(air-wood)*Exp(-18*t);
                if(k==1)mix+=.14f*Sin(4670*t)*Exp(-20*t);
                if(k==2)mix+=.16f*Sin(328*t)*Exp(-16*t);
                if(kind==2)mix+=.48f*body*Exp(-9*t)+.4f*(air-wood)*Exp(-Abs(t-.055f)*67);
            }
            s[i]=Clamp(mix,-.97f,.97f);
        }
        var clip=AudioClip.Create("Court foley",s.Length,1,hz,false);clip.SetData(s,0);return clip;
    }
}
