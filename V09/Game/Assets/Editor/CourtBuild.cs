using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class CourtBuild {
    public static void Mac(){
        PlayerSettings.productName="入画录";
        int count=0;
        foreach(var file in System.IO.Directory.GetFiles("Assets/Resources/ArtPack","*.png")){
            var t=AssetImporter.GetAtPath(file) as TextureImporter;
            if(!t||!t.alphaIsTransparency||!t.mipmapEnabled||!t.sRGBTexture||t.filterMode!=FilterMode.Bilinear||(!file.EndsWith("ui_scroll_brocade.png")&&!t.DoesSourceTextureHaveAlpha()))
                throw new System.Exception("Check transparency/import: "+file);
            count++;
        }
        if(count!=16)throw new System.Exception("ArtPack count "+count);
        Debug.Log("ArtPack verified 16");
        foreach(var file in System.IO.Directory.GetFiles("Assets/Resources/Scroll","tile_*.png")){
            var t=(TextureImporter)AssetImporter.GetAtPath(file);
            if(!t.sRGBTexture||t.mipmapEnabled||t.wrapMode!=TextureWrapMode.Clamp||t.filterMode!=FilterMode.Bilinear||
               t.maxTextureSize!=2048||t.textureCompression!=TextureImporterCompression.Uncompressed||t.npotScale!=TextureImporterNPOTScale.None)
                throw new System.Exception("Scroll import "+file);
        }
        PlayerSettings.enableFrameTimingStats=true;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.inkcourt.v09s3a");
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/SampleScene.unity"},"../Builds/InkCourt09_S3a.app",BuildTarget.StandaloneOSX,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}
