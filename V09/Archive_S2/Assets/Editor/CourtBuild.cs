using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class CourtBuild {
    public static void Mac(){
        PlayerSettings.enableFrameTimingStats=true;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.inkcourt.v09s2");
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/SampleScene.unity"},"../Builds/InkCourt09_S2.app",BuildTarget.StandaloneOSX,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}
