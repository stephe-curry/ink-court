using UnityEditor;
using UnityEngine;
public sealed class ArtImport : AssetPostprocessor {
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/ArtPack/"))return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;
        t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=true;
        t.filterMode=FilterMode.Bilinear;t.mipmapEnabled=true;t.sRGBTexture=true;
        t.wrapMode=TextureWrapMode.Clamp;t.isReadable=false;
        t.npotScale=TextureImporterNPOTScale.None;
        t.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
