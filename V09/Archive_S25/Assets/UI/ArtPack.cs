using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
public partial class Court {
    readonly Dictionary<string,Texture2D> paintings=new();
    readonly Dictionary<string,Material> pigmentsByName=new();
    Mesh leafMesh;
    MaterialPropertyBlock wash;
    static readonly string[] seals={"sword_wind","heavy_blade","swallow","butterfly","coins","jade_disc","thunder","scroll","plum","lantern","enso","seal"};
    static readonly int[] imageIndex={
        -1,0,8,0,1,1,1,2,2,2,0,7,3,7,2,0,6,5,4,4,4,
        0,10,3,11,0,2,4,5,6,7,10,2,3,8,10,8,2,4,0,9
    };
    long artBytes;
    void LoadArt(){
        
        foreach(var tex in Resources.LoadAll<Texture2D>("ArtPack")){
            for(int i=0;i<tex.mipmapCount;i++)
                artBytes+=GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1,tex.width>>i),Mathf.Max(1,tex.height>>i),tex.graphicsFormat);
            Debug.Log($"ART {tex.name} {tex.width}x{tex.height} mips={tex.mipmapCount} {tex.graphicsFormat}");
            paintings.Add(tex.name,tex);
        }
        Debug.Log($"ART textures={paintings.Count} bytes={artBytes}");
        leafMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        wash=new MaterialPropertyBlock();
    }
    Texture2D Emblem(int id)=>paintings["emblem_"+seals[id<0?-1-id:imageIndex[id]]];
    void Illustrate(string name,Vector3 p,float w,float h,float tilt=0,float alpha=1,bool flat=false){
        if(!pigmentsByName.TryGetValue(name,out var material)){
            material=new Material(Resources.Load<Shader>("AlbumInk")){mainTexture=paintings[name]};
            pigmentsByName.Add(name,material);
        }
        var facing=flat?Quaternion.Euler(90,0,0):cam.transform.rotation;
        var matrix=Matrix4x4.TRS(p,facing*Quaternion.Euler(0,0,tilt),new Vector3(w,h,1));
        wash.SetVector("_Wash",new Vector4(1,1,1,alpha));
        Graphics.DrawMesh(leafMesh,matrix,material,0,cam,0,wash,UnityEngine.Rendering.ShadowCastingMode.Off,false);
    }
}
