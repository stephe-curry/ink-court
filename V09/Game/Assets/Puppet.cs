using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public class Puppet {
    [System.Serializable] class Body {public Part[] parts; public string[] palette;}
    [System.Serializable] class Part {public string name,parent;public float[] p,v;public int[] tri,colors;}
    static readonly Dictionary<string,Mesh> meshes=new();
    static readonly Dictionary<string,Body> bodies=new();
    static Material paper;
    readonly List<Renderer> skins=new();
    readonly MaterialPropertyBlock tint=new();
    Vector3 shoulder,forearmOffset,gripOffset;
    float edgeLength;
    float lastLight=-1,lastFade=-1;
    public void Master(){
        joints["Head"].localScale=new Vector3(1.18f,1,1.18f);
        edge.localScale=new Vector3(2.35f,1.52f,2);
        Variant(4);
    }
    public void CommitSash(){left.Commit();right.Commit();}
    public void Variant(int kind){
        tint.SetFloat("_Kind",kind);lastFade=-1;
        foreach(var skin in skins)skin.SetPropertyBlock(tint);
    }
    public void Tint(float light,float fade=0){
        if(light==lastLight&&fade==lastFade)return;
        lastLight=light;lastFade=fade;
        tint.SetFloat("_Hit",light);tint.SetFloat("_Gone",fade);
        foreach(var skin in skins)skin.SetPropertyBlock(tint);
    }
    readonly Dictionary<string,Transform> joints=new();
    public Transform root,edge;
    Silk left,right;
    static CourtHand leftHand,rightHand;
    CourtArm.Pose freePose,gripPose;
    public void CommitMeshes(){
        leftHand.Shape(Quaternion.Inverse(freePose.lower)*freePose.wrist,freePose.curl);
        rightHand.Shape(Quaternion.Inverse(gripPose.lower)*gripPose.wrist,gripPose.curl);
        left.Commit();right.Commit();
    }
    public void Flutter(float dt,float time,float energy){
        left?.Step(dt,time,energy);right?.Step(dt,time,energy);
    }
    public void Release(){left?.Dispose();right?.Dispose();if(root)Object.Destroy(root.gameObject);}
    public Puppet(string model){
        if(!paper) paper=new Material(Resources.Load<Shader>("Paper"));
        if(!bodies.TryGetValue(model,out var body))
            bodies[model]=body=JsonUtility.FromJson<Body>(Resources.Load<TextAsset>(model).text);
        var cols=System.Array.ConvertAll(body.palette, s=>{ColorUtility.TryParseHtmlString("#"+s,out Color c);return c.linear;});
        foreach(var q in body.parts){
            var obj=new GameObject(q.name);
            var t=joints[q.name]=obj.transform;
            if(q.parent!="")t.SetParent(joints[q.parent],false);
            t.localPosition=new Vector3(q.p[0],q.p[1],q.p[2]);
            if(q.v.Length==0)continue;
            var key=model+q.name;
            if(!meshes.TryGetValue(key,out var m)){
                var v=new Vector3[q.colors.Length];
                for(int i=0;i<v.Length;i++)v[i]=new Vector3(q.v[3*i],q.v[3*i+1],q.v[3*i+2]);
                meshes[key]=m=new Mesh{vertices=v,triangles=q.tri,colors=System.Array.ConvertAll(q.colors,k=>cols[k])};
                m.RecalculateNormals();
                if(model=="D2"&&(q.name=="ElbowL"||q.name=="ElbowR")){
                    bool lhs=q.name=="ElbowL";
                    var hand=new CourtHand(m,lhs?-1:1,System.Array.IndexOf(q.colors,7));
                    if(lhs)leftHand=hand;else rightHand=hand;
                }
            }
            obj.AddComponent<MeshFilter>().sharedMesh=m;
            var skin=obj.AddComponent<MeshRenderer>();skin.sharedMaterial=paper;skins.Add(skin);
        }
        root=joints["Base"];edge=joints["Blade"];
        if(model=="D2"){
            left=new Silk(joints["SashL"],-1);right=new Silk(joints["SashR"],1);
            edge.localScale=new Vector3(1.41f,1.1f,1.7f);
            shoulder=joints["ArmR"].localPosition;
            forearmOffset=joints["ElbowR"].localPosition;
            gripOffset=edge.localPosition;
            edgeLength=edge.GetComponent<MeshFilter>().sharedMesh.bounds.max.y*edge.localScale.y;
        }else{
            joints["Hair"].localScale=new Vector3(.78f,.7f,.5f);
            joints["Robe"].localScale=new Vector3(.79f,1.04f,.85f);
        }
    }
    void Turn(string name,float x,float y=0,float z=0)=>joints[name].localRotation=Quaternion.Euler(x,y,z);
    public void Pose(float step, float run, float angle, float reach, float crouch, float sway, float recoil){
        float push=Sin(step)*run;
        joints["Waist"].localPosition=new Vector3(0,.94f-.12f*crouch-.044f*Abs(push)+.009f*Sin(step),0);
        float twist=angle*.31f;
        Turn("Waist",7*run+10*crouch-30*recoil,twist+6*push,6*recoil);
        Turn("Head",-6*run-8*crouch,-twist*.68f);
        Turn("LegL",-push*34-30*crouch-10,0,-8);
        Turn("KneeL",Max(0,Sin(step+1.6f))*run*36+8+25*crouch);
        Turn("LegR",push*34+8*crouch-8,0,11);
        Turn("KneeR",Max(0,-Sin(step+1.6f))*run*36+6);
        Turn("Robe",6*run+9*crouch, -twist*.5f+sway*5);
        Turn("Hair",6+run*13+crouch*11,sway*14,8*sway);
        Turn("SashL",1+10*run+6*crouch+sway*7,-sway*22);
        Turn("SashR",4+14*run+9*crouch+sway*6,-sway*27);
        Turn("ArmL",push*23+reach*59,0,-18-21*reach);
        Turn("ElbowL",-25-20*run);
        Vector3 dir=Quaternion.Euler(0,angle-twist,0)*Vector3.forward;
        Vector3 arm=Vector3.Lerp(new Vector3(.38f,-.95f,.2f+push*.25f),dir+Vector3.down*.19f,reach);
        joints["ArmR"].localRotation=Quaternion.FromToRotation(Vector3.down,arm);
        Turn("ElbowR",-26*(1-reach));
        edge.rotation=Quaternion.FromToRotation(Vector3.up,root.rotation*(dir+Vector3.up*Lerp(-.43f,.1f,reach)));
    }

    static Quaternion Q(float x,float y=0,float z=0)=>Quaternion.Euler(x,y,z);
    // Solve the two-segment leg in actor space. Front knee flexes, rear leg extends.
    void Foot(string side,float s,Vector3 goal,float turn){
        Transform hip=joints["Leg"+side],knee=joints["Knee"+side];
        Vector3 start=root.InverseTransformPoint(hip.position);
        Vector3 d=goal-start;float len=Clamp(d.magnitude,.15f,.868f);
        float along=(.45f*.45f-.424f*.424f+len*len)/(2*len);
        Vector3 pole=Vector3.ProjectOnPlane(Q(0,turn)*new Vector3(.38f*s,0,1),d).normalized;
        Vector3 upper=d.normalized*along+pole*Sqrt(Max(0,.45f*.45f-along*along));
        hip.rotation=root.rotation*Quaternion.FromToRotation(Vector3.down,upper);
        knee.rotation=root.rotation*Quaternion.FromToRotation(Vector3.down,d.normalized*len-upper);
    }
    float clothYaw,hairYaw,flare;
    bool flowing;
    // Integrate once per simulation step, never during subframe blade sampling.
    public void FollowThrough(float dt,float facing,float twist,float drive,float run){
        float shoulders=facing+twist;
        if(!flowing){clothYaw=shoulders;hairYaw=facing;flowing=true;}
        float spin=DeltaAngle(clothYaw,shoulders);
        clothYaw+=spin*(1-Exp(-dt*16));
        hairYaw=LerpAngle(hairYaw,facing+Sin(twist*Deg2Rad)*23,1-Exp(-dt*11));
        float target=Clamp01(Abs(spin)/125+drive*.58f+run*.28f);
        flare=Lerp(flare,target,1-Exp(-dt*(target>flare?23:8)));
        var robe=joints["Robe"];var hair=joints["Hair"];
        robe.rotation=Q(0,clothYaw)*Q(11+flare*51+run*10,0,Clamp(-spin*.19f,-25,25));
        hair.rotation=Q(0,hairYaw)*Q(23+flare*43+run*8,0,Clamp(-spin*.17f,-23,23));
    }
    public void Hero(float time,float stride,Vector3 localWalk,float angle,float lift,float reach,float lunge,float load,float turn,float recoil,float drift,float drama=0){
        float run=localWalk.magnitude,cycle=Sin(stride);
        float depth=Torso(time,cycle,run,reach,lunge,load,turn,recoil,out var center,out var rotation,drama);
        joints["Waist"].SetLocalPositionAndRotation(center,rotation);
        // Enhanced martial pose dips the bamboo hat forward during heavy load and strike whip.
        // Combat holds lunge and load together through the heavy recovery plateau.
        float hatPitch=6+3*run-5*lunge+drama*(15*lunge+13*load);
        joints["Head"].rotation=root.rotation*Q(hatPitch,20*Sin(turn*Deg2Rad),-5*reach-4*drama*lunge);
        float stance=.145f+.097f*depth+.035f*drama*load;
        Vector3 gait=localWalk*(cycle*.33f);
        Foot("R",1,new Vector3(stance,.074f+.137f*Max(0,Cos(stride))*run,.13f+.51f*lunge-.08f*load)+gait,0);
        Foot("L",-1,new Vector3(-stance,.075f+.137f*Max(0,-Cos(stride))*run,-.16f-.388f*lunge-.12f*load)-gait,-32*depth);
        float flow=run*.67f+depth+drama*(.35f*lunge);
        float wave=Sin(time*6.1f);
        float whipSash=drift*(1+.48f*drama);
        joints["SashL"].rotation=root.rotation*Q(15+34*flow+7*wave,11*wave+whipSash*.67f,8+14*drama*lunge);
        joints["SashR"].rotation=root.rotation*Q(10+30*flow+10*Cos(time*6),12+whipSash*.76f,-8-14*drama*lunge);
        float rhythm=cycle*run;
        var balance=Q(0,turn-28*Sin(turn*Deg2Rad))*new Vector3(
            -.44f-.48f*reach,-.94f+.78f*reach,-.14f-.74f*reach+.32f*rhythm+.27f*load);
        var free=CourtArm.Solve(balance,-1,39+29*load-19*lunge+6*rhythm,
            -19+21*reach,.24f+.43f*load+.12f*run-.13f*lunge);
        ApplyArm(joints["ArmL"],joints["ElbowL"],free);
        freePose=free;
        var grip=SwordArm(cycle,run,angle,lift,reach,lunge,load);
        ApplyArm(joints["ArmR"],joints["ElbowR"],grip);
        edge.rotation=root.rotation*grip.wrist;
        gripPose=grip;
    }
    void ApplyArm(Transform upper,Transform lower,CourtArm.Pose pose){
        upper.rotation=root.rotation*pose.upper;
        lower.rotation=root.rotation*pose.lower;
    }
    // Pure actor-space chain, including the mesh scale. No scene writes
    // during high-frequency sampling and no integration of clothing here.
    public Vector3 SampleTip(float time,float angle,float lift,float lunge,float turn,float recoil){
        Torso(time,0,0,1,lunge,1-lunge,turn,recoil,out var center,out var waist);
        var grip=SwordArm(0,0,angle,lift,1,lunge,1-lunge);
        return center+waist*shoulder+grip.upper*forearmOffset+grip.lower*gripOffset
            +grip.wrist*(Vector3.up*edgeLength);
    }
    static float Torso(float time,float cycle,float run,float reach,float lunge,float load,float turn,float recoil,
                       out Vector3 center,out Quaternion rotation,float drama=0){
        float depth=Clamp01(lunge+.48f*load+.22f*drama*load);
        float lean=9*run+32*lunge+13*load+drama*(14*load+6*lunge)-32*recoil;
        center=new Vector3(-.078f*lunge+.079f*Sin(turn*Deg2Rad)*reach,.907f-.28f*depth-.08f*drama*load-.044f*run*Abs(cycle)+.008f*Sin(time*3),.125f*lunge-.07f*load);
        rotation=Q(lean,0,2*cycle*run-8*Sin(turn*Deg2Rad)*reach)*Q(0,turn);
        return depth;
    }
    static CourtArm.Pose SwordArm(float cycle,float run,float angle,float lift,float reach,float drive,float load){
        Vector3 swing=Q(0,angle)*Vector3.forward;
        Vector3 extended=(swing+Vector3.up*(lift-.14f)).normalized;
        Vector3 relaxed=new Vector3(.31f,-.98f,.15f-.29f*cycle*run);
        Vector3 arm=reach>=1?extended:Vector3.Slerp(relaxed,extended,reach);
        var grip=CourtArm.Solve(arm,1,38+28*load-23*drive+6*run*cycle,
            -22+18*drive+13*lift,.72f+.18f*drive+.09f*load);
        // Align the knuckle axis with the hilt. The pivot stays on the wrist.
        var aim=swing+Vector3.up*Lerp(-.38f,lift,reach);
        grip.wrist=Q(0,angle)*Q(90-Atan(aim.y)*Rad2Deg,0)*Q(0,10*load-8*drive);
        return grip;
    }
}
