using UnityEditor;
using UnityEditor.Build.Reporting;
public static class StudyBuild {
    public static void Mac(){
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/SampleScene.unity"},
            locationPathName="../Builds/D2Flow.app",target=BuildTarget.StandaloneOSX,
            extraScriptingDefines=new[]{"D2_STUDY"}
        });
        if(r.summary.result!=BuildResult.Succeeded)throw new System.Exception("Study build failed");
    }
}
