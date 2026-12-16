using UnityEngine;
using System.Collections.Generic;
public partial class Court {
    enum Signal { OnSheathe,OnSwing,OnHit,OnCrit,OnKill,OnDash,OnDashThrough,OnPerfectEvade,OnHurt,OnMoveStep,OnSpendCoin,OnCast }
    enum Shape { Slash,Line,Blade,Seek,Butterfly,Field,Sweep,Contact,Parry,Lotus,Decoy,Return,Thunder,Vortex,Collision,Relay,Rend,Soak }
    sealed class Chain {
        static long serial;
        public readonly long chainId=++serial;
        public int count;
        public bool accent;
        public readonly HashSet<(int,long,Shape,int)> seen=new();
        public readonly HashSet<long> thrown=new();
    }
    sealed class Cast {
        static long serial;
        public long attackId=++serial;
        public Chain chain;
        public int depth,id,k=-1;
        public Shape shape;
        public Vector3 p,d;
        public Fighter target,other;public Stroke ribbon;
        public float power,width,due,age,next,burst;
        public float range=5.5f;public int slot;public long exclude;public bool fixedPower;public int pigment;public bool spin,back,rolled;
        public bool poolBlast,echo,critical,paid,autoSwing;
        public void Pulse(){attackId=++serial;hits.Clear();burst=0;}
        public HashSet<long> hits=new();
        public Cast Copy(){
            var a=(Cast)MemberwiseClone();
            a.back=a.rolled=false;a.attackId=++serial;a.hits=new();a.age=a.burst=0;a.ribbon=null;
            return a;
        }
    }
    readonly struct Notice {
        public readonly Signal kind;
        public readonly Cast a;
        public readonly Fighter e;
        public readonly float value;
        public Notice(Signal kind,Cast a,Fighter e,float value){
            this.kind=kind;this.a=a;this.e=e;this.value=value;
        }
    }
    sealed class TriggerTrace {
        readonly (long chain,int depth,int relic,long target,float damage,string reason,long attack)[] ring=new (long,int,int,long,float,string,long)[4096];
        int head;
        public void Log(Cast a,Fighter e,float damage,string why){
            ring[head++%ring.Length]=(a.chain.chainId,a.depth,a.id,e?.uid??0,damage,why,a.attackId);
        }
        public void Write(System.IO.TextWriter w){
            for(int i=System.Math.Max(0,head-ring.Length);i<head;i++){
                var r=ring[i%ring.Length];
                w.WriteLine($"{r.chain},{r.depth},{r.relic},{r.target},{r.damage:F3},{r.reason},{r.attack}");
            }
            head=0;
        }
    }
    readonly TriggerTrace trace=new();
    readonly Queue<Notice> events=new();
    readonly List<Cast> pending=new();
    readonly RunInventory bag=new();
    Cast swing,evade;
    bool draining;
    int derived,peak,reentries,capped;
    void Emit(Signal kind,Cast a,Fighter e=null,float value=0){
        events.Enqueue(new Notice(kind,a,e,value));
        if(draining)return;
        draining=true;
        while(events.Count>0)Dispatch(events.Dequeue());
        draining=false;
    }
    // One admission per causal target and shape. Siblings share admission, each has its own hit set.
    void Spawn(Cast parent,int id,Fighter key,Cast form,float delay=0,int copies=1){
        var chain=parent.chain;
        form.id=id;form.chain=chain;form.depth=parent.depth+1;
        if(!chain.seen.Add((id,key?.uid??0,form.shape,form.slot))){
            reentries++;trace.Log(form,key,0,"reentry");return;
        }
        form.due=elapsed+delay;
        long count=(long)copies+bag[24];
        for(long i=0;i<count;i++){
            if(chain.count>=48){capped++;trace.Log(form,key,0,"limit");break;}
            var a=i==0?form:form.Copy();
            peak=Mathf.Max(peak,++chain.count);derived++;
            bag.maxChainDepth=Mathf.Max(bag.maxChainDepth,a.depth);
            pending.Add(a);trace.Log(a,key,0,"spawn");
            Emit(Signal.OnCast,a,key);
        }
    }
    void Drain(float dt){
        // Process a stable prefix. New reactions wait at most one integration step.
        int n=pending.Count,keep=0;
        for(int i=0;i<n;i++){
            var a=pending[i];
            if(a.due>elapsed||Advance(a,dt))pending[keep++]=a;
        }
        pending.RemoveRange(keep,n-keep);
    }
}
