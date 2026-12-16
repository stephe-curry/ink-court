using UnityEngine;
using static UnityEngine.Mathf;
public partial class Court {
    class Shade {
        public Puppet body=new("D2");
        public Vector3 direction;
        public float time;
        public int k;
    }
    readonly Shade[] shadows=new Shade[3];
    Material shadeInk;
    bool funded;
    void Fund(){
        SetEchoes(0);
        if(bag[40]==0||bag.coins<10)return;
        int amount=Max(10,FloorToInt(bag.coins*.35f));Spend(amount);
        funded=true;SetEchoes(Min(3,(amount>=20?2:1)+bag[40]-1));
    }
    Vector3 WingPlace(int i){
        var f=me.dir;
        var side=Rot(f,90);
        return Bound(me.p+(i==2?-f*2.1f:side*(i==0?1.8f:-1.8f)-f*.42f));
    }
    void SetEchoes(int count){
        if(count==0)funded=false;
        echoCount=count;
        for(int i=0;i<3;i++){
            if(i<count&&shadows[i]==null){
                var sh=shadows[i]=new Shade();
                if(!shadeInk)shadeInk=new Material(Resources.Load<Shader>("ShadowInk"));
                foreach(var r in sh.body.root.GetComponentsInChildren<Renderer>())r.sharedMaterial=shadeInk;
            }
            if(shadows[i]==null)continue;
            var b=shadows[i];b.body.root.gameObject.SetActive(i<count);
            if(i<count){b.body.root.position=WingPlace(i);b.direction=me.dir;b.time=2;AnimateShade(i,0);}
        }
    }
    void Mimic(Cast a){
        int i=a.slot-1;
        if(i<0||i>=echoCount)return;
        var b=shadows[i];echoSwings++;
        a.p=b.body.root.position;
        a.d=Near(a.p) is Fighter target?Unit(target.p-a.p):me.dir;
        b.direction=a.d;b.k=Max(0,a.k);b.time=Cut.All[b.k].wind;
        a.pigment=1;
    }
    void AnimateShade(int i,float dt){
        var sh=shadows[i];var body=sh.body;
        var cut=Cut.All[sh.k];sh.time+=dt;
        bool striking=sh.time<cut.duration;
        float t=Min(sh.time,cut.exit);
        float follow=1-SmoothStep(0,1,InverseLerp(cut.exit,cut.duration,sh.time));
        float sweep=striking?Lerp(cut.Sweep(t),31,1-follow):31;
        float drive=striking?cut.Drive(t)*follow:0;
        body.root.position=Vector3.Lerp(body.root.position,WingPlace(i),1-Exp(-dt*(striking?5:17)));
        body.root.rotation=Quaternion.LookRotation(striking?sh.direction:me.dir);
        body.Hero(clock,me.step,Vector3.zero,sweep,.19f*Sin(t*13),.06f+.94f*follow,drive,0,sweep*.54f*follow,0,0);
        body.Flutter(dt,clock,.38f+drive);
    }
}
