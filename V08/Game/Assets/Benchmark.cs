using UnityEngine;
using System.Collections;
using System.IO;
using Watch=System.Diagnostics.Stopwatch;
public partial class Court {
    IEnumerator Benchmark(){
        source.mute=true;shakeEnabled=true;
        var rows=new System.Text.StringBuilder("pass,control,index,us,gpu\n");
        var ft=new FrameTiming[1];
        for(int pass=0;pass<=4;pass++){
            control=pass%4==2||pass%4==3;
            ResetRoom();elapsed=6;Random.InitState(27);clock=0;
            for(int i=0;i<600&&!ended;i++){
                Fighter nearest=null;
                foreach(var e in mob)if(e.hp>0&&(nearest==null||(e.p-me.p).sqrMagnitude<(nearest.p-me.p).sqrMagnitude))nearest=e;
                if(nearest!=null)aim=Unit(nearest.p-me.p);
                bool close=nearest!=null&&(nearest.p-me.p).magnitude<2.25f;
                long a=Watch.GetTimestamp();
                Simulate(1/30f,close||nearest==null?Vector3.zero:aim,close);
                double us=(Watch.GetTimestamp()-a)*1e6/Watch.Frequency;
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if(pass>0&&i>=6){
                    double gpu=FrameTimingManager.GetLatestTimings(1,ft)>0?ft[0].gpuFrameTime:0;
                    rows.AppendLine($"{pass},{control},{i},{us:F3},{gpu:F5}");
                }
            }
            Debug.Log($"BENCH {pass} {control} {kills} {me.hp} {Random.state.GetHashCode()}");
        }
        File.WriteAllText(Path.Combine(output,"bench.csv"),rows.ToString());
        control=false;paintSeed=27;
        for(int i=0;i<135;i++){Settle(1/60f);yield return null;}
        ScreenCapture.CaptureScreenshot(Path.Combine(output,"playback.png"));
        yield return new WaitForSeconds(.4f);
        SaveArt();yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(output,"saved.png"));
        yield return new WaitForSeconds(.3f);
        int old=paintSeed;ResetRoom();yield return null;
        Debug.Log($"RESET new={paintSeed!=old} strokes={log.n} contacts={log.h} cleared={art==null}");
        ScreenCapture.CaptureScreenshot(Path.Combine(output,"reset.png"));
        yield return new WaitForSeconds(.4f);
        Application.Quit();
    }
}
