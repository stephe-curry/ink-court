using UnityEngine;
using static UnityEngine.Mathf;

// Angular tracks are unwrapped so that the finishing turn never interpolates backwards.
public readonly struct Cut {
    public readonly float duration,wind,contact,exit,start,end,rise,width,stop,advance,reach;
    public Cut(float duration,float wind,float contact,float exit,float start,float end,float rise,float width,float stop,float advance,float reach){
        this.duration=duration;this.wind=wind;this.contact=contact;this.exit=exit;
        this.start=start;this.end=end;this.rise=rise;this.width=width;this.stop=stop;this.advance=advance;this.reach=reach;
    }
    public float Drive(float t)=>SmoothStep(0,1,InverseLerp(wind*.4f,contact,t));
    public float Blade(float t){
        if(t<=contact)return start*(1-Pow(InverseLerp(wind,contact,t),1.6f));
        float q=Clamp01((t-contact)/(exit-contact));
        return end*(1-(1-q)*(1-q));
    }
    // Match the angular derivative on both sides of contact. Keep the
    // original Blade for damage and outside this short visual splice.
    public float Sweep(float t){
        const float span=.018f;
        float x=t-contact;
        if(Abs(x)>=span)return Blade(t);
        float incoming=-1.6f*start/(contact-wind);
        float outgoing=2*end/(exit-contact);
        float u=1-Abs(x)/span;
        return Blade(t)+.5f*(x<0?outgoing-incoming:incoming-outgoing)*x*u*u;
    }
    public static readonly Cut[] All={
        // duration, load, centre, follow-through, initial and final angle, slope, ink width, pause, travel, reach
        new(.31f,.041f,.113f,.183f, 125,-64,-.18f,.32f,.042f,.48f,2.18f),
        new(.32f,.048f,.12f,.19f,-103,93,.48f,.36f,.05f,.56f,2.22f),
        new(.49f,.074f,.214f,.32f,192,-157,-.10f,.49f,.078f,.86f,2.52f),
        new(.41f,.07f,.154f,.23f,96,-64,-.68f,.43f,.079f,.6f,2.36f),
        new(.53f,.08f,.20f,.31f,154,-131,.15f,.55f,.09f,.75f,3),
        new(.49f,.046f,.137f,.23f,121,-79,-.18f,.31f,.092f,.84f,6),
        new(.51f,.04f,.115f,.19f,135,-66,.12f,.29f,.109f,2.5f,7)
    };
}
