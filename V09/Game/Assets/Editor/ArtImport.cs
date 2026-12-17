using UnityEditor;
using UnityEngine;
public sealed class ArtImport : AssetPostprocessor {
    void OnPreprocessTexture(){
        bool tile=assetPath.StartsWith("Assets/Resources/Scroll/tile_")&&assetPath.EndsWith(".png");
        if(!tile&&!assetPath.StartsWith("Assets/Resources/ArtPack/"))return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;
        t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=!tile;
        if(tile)t.maxTextureSize=2048;
        t.filterMode=FilterMode.Bilinear;t.mipmapEnabled=!tile;t.sRGBTexture=true;
        t.wrapMode=TextureWrapMode.Clamp;t.isReadable=false;
        t.npotScale=TextureImporterNPOTScale.None;
        t.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
