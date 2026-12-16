#if UNITY_EDITOR || D2_STUDY
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// Separate animation study. All times are in seconds; stage coordinates in metres.
public partial class D2Study:MonoBehaviour{
    static V U=V.up,X=V.right,Z=V.forward;
    static Q Y(float a)=>Q.AngleAxis(a,U);
    static V F(float a)=>Y(a)*Z;
    static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    // Time, pelvis x, facing, waist twist, forward pitch, compression, reach, global arm heading, elevation, blade offset, off arm heading/elevation/reach, bank, gaze, stage z
    static readonly float[][] poses={
      new float[]{0f,-1.63f,144f,3f,1f,0f,.07f,205f,-76f,18f,88f,-74f,.08f,-2f,133f,0f},
      new float[]{.34f,-1.64f,144f,5f,0f,.004f,.06f,208f,-77f,18f,88f,-73f,.08f,-1f,111f,0f},
      new float[]{.52f,-1.70f,122f,32f,15f,.141f,.22f,226f,-50f,22f,70f,-39f,.22f,-6f,96f,-.02f},
      new float[]{.66f,-1.44f,104f,16f,23f,.09f,.42f,243f,-39f,22f,59f,-25f,.36f,-3f,94f,-.03f},
      new float[]{.83f,-1.03f,100f,1f,16f,-.018f,.35f,209f,-43f,39f,33f,-48f,.18f,5f,97f,-.05f},
      new float[]{1.01f,-.61f,101f,30f,17f,.155f,.65f,238f,-25f,20f,79f,-13f,.59f,-4f,97f,0f},
      new float[]{1.16f,-.45f,110f,54f,12f,.177f,.9f,240f,3f,14f,100f,-16f,.86f,-9f,96f,.025f},
      new float[]{1.29f,-.38f,111f,55f,15f,.226f,.96f,245f,11f,21f,103f,-14f,.95f,-10f,95f,.04f},
      new float[]{1.355f,-.22f,104f,37f,22f,.284f,.92f,210f,12f,39f,63f,-13f,.72f,-9f,95f,.02f},
      new float[]{1.43f,.16f,99f,-26f,35f,.342f,1f,98f,5f,3f,-63f,-12f,.99f,5f,94f,-.04f},
      new float[]{1.48f,.175f,99f,-28f,35f,.346f,1f,96f,5f,0f,-63f,-12f,1f,6f,94f,-.04f},
      new float[]{1.59f,.235f,102f,-58f,27f,.312f,.94f,30f,-8f,-28f,-60f,2f,.96f,11f,98f,-.04f},
      new float[]{1.8f,.265f,111f,-59f,18f,.225f,.55f,19f,-19f,-31f,-39f,-16f,.42f,13f,104f,-.03f},
      new float[]{1.89f,.32f,112f,-38f,17f,.232f,.62f,42f,-27f,-32f,5f,-24f,.3f,8f,107f,-.01f},
      new float[]{1.98f,.54f,114f,5f,18f,.177f,1f,120f,12f,-9f,27f,-32f,.37f,-6f,112f,.015f},
      new float[]{2.065f,.61f,117f,41f,6f,.114f,.93f,196f,42f,29f,58f,-12f,.74f,-13f,119f,.04f},
      new float[]{2.22f,.65f,128f,56f,0f,.073f,.77f,233f,38f,35f,94f,1f,.86f,-10f,147f,.06f},
      new float[]{2.38f,.69f,148f,57f,12f,.196f,.48f,259f,14f,37f,134f,-12f,.49f,-5f,202f,.06f},
      new float[]{2.54f,.84f,213f,31f,7f,-.04f,.48f,298f,25f,38f,157f,-9f,.46f,8f,247f,.03f},
      new float[]{2.66f,.93f,253f,22f,13f,.07f,.71f,346f,39f,31f,202f,-22f,.52f,12f,260f,0f},
      new float[]{2.75f,.85f,257f,20f,21f,.19f,.91f,355f,33f,22f,197f,-22f,.76f,14f,260f,-.03f},
      new float[]{2.855f,.58f,258f,-35f,32f,.316f,1f,255f,2f,3f,113f,15f,1f,-6f,259f,-.07f},
      new float[]{2.905f,.574f,258f,-37f,32f,.32f,1f,253f,1f,1f,111f,16f,1f,-6f,258f,-.07f},
      new float[]{3.04f,.51f,252f,-58f,26f,.321f,.94f,198f,-23f,-24f,89f,6f,.92f,-14f,255f,-.07f},
      new float[]{3.32f,.55f,247f,-46f,15f,.193f,.45f,189f,-45f,-31f,114f,-31f,.56f,-8f,255f,-.05f},
      new float[]{3.57f,.69f,255f,-18f,20f,.262f,.39f,173f,-27f,-37f,137f,-20f,.6f,6f,264f,-.02f},
      new float[]{3.74f,.78f,258f,-7f,28f,.364f,.55f,149f,-15f,-31f,175f,-32f,.44f,11f,267f,0f},
      new float[]{3.835f,-.18f,265f,-19f,44f,.315f,.78f,207f,-13f,-26f,134f,13f,.95f,6f,269f,0f},
      new float[]{3.915f,-1.35f,264f,-34f,41f,.369f,1f,268f,13f,-3f,111f,7f,1f,-8f,269f,-.03f},
      new float[]{3.98f,-1.42f,264f,-37f,40f,.37f,1f,268f,13f,-2f,107f,8f,1f,-9f,268f,-.03f},
      new float[]{4.14f,-1.53f,259f,-33f,34f,.31f,.98f,267f,11f,0f,105f,5f,1f,-8f,263f,-.03f},
      new float[]{4.37f,-1.54f,252f,-24f,24f,.217f,.88f,253f,5f,-5f,112f,-2f,.91f,-7f,258f,-.01f},
      new float[]{4.66f,-1.45f,234f,-16f,9f,.094f,.61f,250f,-16f,3f,117f,-33f,.52f,-3f,240f,.02f},
      new float[]{4.95f,-1.47f,202f,-11f,3f,.03f,.49f,238f,-28f,30f,120f,-62f,.21f,1f,210f,.015f},
      new float[]{5.08f,-1.49f,189f,8f,1f,.046f,.65f,271f,-10f,4f,113f,-55f,.19f,4f,199f,0f},
      new float[]{5.21f,-1.5f,182f,13f,2f,.034f,.48f,281f,-23f,9f,111f,-54f,.18f,4f,193f,0f},
      new float[]{5.56f,-1.52f,177f,1f,1f,0f,.09f,249f,-77f,17f,109f,-74f,.09f,-2f,185f,0f},
      new float[]{6f,-1.52f,177f,0f,0f,0f,.07f,248f,-77f,19f,107f,-75f,.09f,-1f,165f,0f},
    };
    static float Track(float t,int c){
        t=Clamp(t,0,6);int i=0;while(i<poses.Length-2&&poses[i+1][0]<t)i++;
        var a=poses[i];var b=poses[i+1];
        float u=InverseLerp(a[0],b[0],t),d=b[c]-a[c];
        float slope(int j){
            if(j==0||j==poses.Length-1)return 0;
            float l=(poses[j][c]-poses[j-1][c])/(poses[j][0]-poses[j-1][0]);
            float r=(poses[j+1][c]-poses[j][c])/(poses[j+1][0]-poses[j][0]);
            return l*r<=0?0:2*l*r*(b[0]-a[0])/(l+r);
        }
        return a[c]+u*u*(3-2*u)*d+u*(1-u)*((1-u)*slope(i)-u*slope(i+1));
    }
    // Each step is a separate swing interval with a world-space landing.
    struct Step{
        public float a,b,x,z,yaw,h;
        public Step(float a,float b,float x,float z,float yaw,float h=.15f){
            this.a=a;this.b=b;this.x=x;this.z=z;this.yaw=yaw;this.h=h;
        }
    }
    static Step[][] feet={
        new Step[]{new(0f,0f,-1.46f,.028f,115f),new(.5f,.818f,-.93f,.1f,100f,.18f),new(1.282f,1.441f,-.449f,.158f,102f,.096f),new(1.605f,2.024f,.34f,.165f,117f,.132f),new(2.37f,2.78f,1.123f,-.155f,222f,.325f),new(3.74f,3.995f,-1.04f,-.148f,232f,.275f),new(4.38f,4.91f,-1.32f,-.09f,171f,.12f)},
        new Step[]{new(0f,0f,-1.8f,-.04f,154f),new(.636f,1.185f,.065f,-.171f,101f,.174f),new(1.296f,1.449f,.68f,-.172f,97f,.104f),new(2.295f,2.846f,.092f,.064f,256f,.39f),new(3.73f,3.932f,-1.985f,.095f,265f,.215f),new(4.23f,4.73f,-1.69f,.134f,221f,.122f),new(4.965f,5.35f,-1.71f,-.024f,198f,.061f)}
    };
    V Foot(int side,float t,out float yaw){
        var steps=feet[side];var a=steps[0];
        for(int i=1;i<steps.Length;i++){
            var b=steps[i];if(t>=b.b){a=b;continue;}
            float u=Ease(b.a,b.b,t);
            yaw=LerpAngle(a.yaw,b.yaw,u);
            return new V(Lerp(a.x,b.x,u),.071f+b.h*Sin(PI*u),Lerp(a.z,b.z,u));
        }
        yaw=a.yaw;return new V(a.x,.071f,a.z);
    }
    Camera cam;Transform plane;
    Brush shade;
    Brush[] sole=new Brush[2];
    float t;bool wide,paused,slow,capture;
    string output;
    void Start(){
        cam=Camera.main;cam.orthographic=true;
        plane=GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
        var bg=new Material(Resources.Load<Shader>("Backdrop"));
        bg.mainTexture=Resources.Load<Texture2D>("Court");
        plane.GetComponent<Renderer>().sharedMaterial=bg;
        shade=new Brush(-1);
        for(int i=0;i<32;i++)shade.Dot(new V(.012f*i,0,-.008f*i),.13f+.005f*i,.013f,2.46f);
        shade.Apply();
        for(int i=0;i<2;i++){sole[i]=new Brush(-1);sole[i].Dot(V.zero,.081f,.32f,1.92f);sole[i].Apply();}
        Bake();InitMesh();Application.targetFrameRate=60;
        capture=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-d2Film")>=0;
        if(capture){
            Application.runInBackground=true;
            Measure();
            output=Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"Logs/E3");
            Directory.CreateDirectory(output);StartCoroutine(Film());
        }else Show(0);
    }
    void Show(float time){
        t=time;
        float x=Track(t,1);
        // Give the run-up and the dash room to travel across the frame.
        float dashView=Ease(3.11f,3.695f,t)*(1-Ease(4.15f,4.92f,t));
        float cameraX=Lerp(x*.86f,-.56f,dashView);
        cameraX=Lerp(-.756f,cameraX,Ease(.58f,1.53f,t));
        cam.orthographicSize=wide?3.23f:1.62f+.455f*dashView+.26f*(1-Ease(.63f,1.37f,t))+.15f*Ease(1.89f,2.12f,t)*(1-Ease(2.69f,2.92f,t));
        cam.transform.rotation=Q.Euler(wide?52:10,0,0);
        cam.transform.position=new V(wide?0:cameraX,.93f,0)-cam.transform.forward*14;
        plane.rotation=cam.transform.rotation;plane.position=cam.transform.forward*10;
        plane.localScale=new V(16,9,1);
        shade.Move(X*x+Z*Track(t,15));DrawActor();
    }
    void Update(){
        if(capture)return;
        if(Input.GetKeyDown(KeyCode.Space))paused=!paused;
        if(Input.GetKeyDown(KeyCode.C))wide=!wide;
        if(Input.GetKeyDown(KeyCode.S))slow=!slow;
        if(Input.GetKeyDown(KeyCode.R))t=0;
        if(paused)t+=(Input.GetKeyDown(KeyCode.RightArrow)?1:Input.GetKeyDown(KeyCode.LeftArrow)?-1:0)/60f;
        else t+=Min(.05f,Time.deltaTime)*(slow?.25f:1);
        Show(Repeat(t,6));
    }
    float minMargin=1;
    IEnumerator Film(){
        var wait=new WaitForEndOfFrame();
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        for(int i=0;i<720;i++){
            wide=i>=360;Show(wide?(i-360)/60f:i/60f);yield return wait;
            foreach(var vertex in v){
                var screen=cam.WorldToViewportPoint(vertex);
                minMargin=Min(minMargin,Min(Min(screen.x,1-screen.x),Min(screen.y,1-screen.y)));
            }
            tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            File.WriteAllBytes(Path.Combine(output,"f"+i.ToString("D3")+".jpg"),tex.EncodeToJPG(96));
        }
        Debug.Log("D2 frames=720 max reach error="+maxError+" key count="+poses.Length+" min screen margin="+minMargin);
        Application.Quit();
    }
}
#endif
