using UnityEngine;
using System.Collections.Generic;
public partial class Court {
    static readonly string[] motto="空白 开门 三生 无终 藏锋 风卷 破竹 踏雪 掠影 拆招 二鸟 生有 单行 还魂 逍遥 添足 余韵 醉草 消灾 散尽 排山 飞鸿 为牢 蝶劫 孤注 折返 移花 牵羊 化盾 惊雷 五色 生莲 借风 替死 点睛 涟漪 穷寇 暗度 还珠 牵丝 分身 凝墨 泼墨".Split(' ');
    readonly RenderTexture[] impressions=new RenderTexture[43];
    readonly Dictionary<string,RenderTexture> prints=new();
    Font stampFont;
    Material engraver,mountInk;
    int missingLetters;
    RenderTexture Printed(string name){
        if(prints.TryGetValue(name,out var ready))return ready;
        if(!mountInk)mountInk=new Material(Resources.Load<Shader>("PaperPrint"));
        var src=paintings[name];
        var rt=new RenderTexture(src.width,src.height,0);
        Graphics.Blit(src,rt,mountInk);
        prints.Add(name,rt);return rt;
    }
    void Glyph(char letter,string key){
        if(!stampFont.GetCharacterInfo(letter,out var info,112,FontStyle.Bold)){
            missingLetters++;Debug.LogError("Missing stamp "+letter);
        }
        var a=info.uvBottomLeft;var b=info.uvBottomRight;var c=info.uvTopLeft;var d=info.uvTopRight;
        engraver.SetVector(key+"0",new Vector4(a.x,a.y,b.x,b.y));
        engraver.SetVector(key+"1",new Vector4(c.x,c.y,d.x,d.y));
    }
    RenderTexture Stamp(int id){
        if(impressions[id])return impressions[id];
        if(!engraver){
            engraver=new Material(Resources.Load<Shader>("StoneSeal"));
            stampFont=Font.CreateDynamicFontFromOSFont(new[]{"Songti SC","STSong","PingFang SC"},112);
        }
        var word=motto[id];
        stampFont.RequestCharactersInTexture(word,112,FontStyle.Bold);
        Glyph(word[0],"_A");Glyph(word[1],"_B");
        engraver.SetFloat("_Seed",id*.731f);
        engraver.SetFloat("_Style",RelicCatalog.All[id].rarity switch{"凡品"=>0,"珍品"=>1,"奇物"=>2,_=>3});
        var rt=impressions[id]=new RenderTexture(320,320,0){useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
        Graphics.Blit(stampFont.material.mainTexture,rt,engraver);
        return rt;
    }
    void StampAt(int id,float x,float y,float size){
        float angle=1.7f*Mathf.Sin(id*73);
        var old=GUI.matrix;
        GUIUtility.RotateAroundPivot(angle,new Vector2(x,y));
        GUI.DrawTexture(new Rect(x-size/2,y-size/2,size,size),Stamp(id));
        GUI.matrix=old;
    }
    void Fold(float left){
        for(int i=0;i<5;i++)Sheet(left-14+i*3,14,36,694,new Color(.16f,.12f,.07f,.033f));
        Sheet(left,10,392,700,rice);Sheet(left+6,10,388,700,new Color(1,.979f,.925f,.81f));
        Rule(left+10,36,1,648,new Color(.42f,.32f,.16f,.27f));
        var shaft=paintings["ui_scroll_roller"];
        float h=312f*shaft.height/shaft.width;
        foreach(float y in new[]{42f,678f}){
            GUI.DrawTextureWithTexCoords(new Rect(left-3,y-h*.5f,39,h),shaft,new Rect(0,0,.125f,1));
        }
    }
}
