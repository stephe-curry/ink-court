using System.Collections.Generic;
public sealed class RunInventory {
    readonly Dictionary<int,int> items=new();
    public int coins,coinsSpent,maxHp=5,maxChainDepth;
    public float maxSingleBurstDamage;
    public int this[int id]=>items.TryGetValue(id,out int n)?n:0;
    public bool Active=>items.Count!=0;
    public void Take(int id){
        items[id]=this[id]+1;
        if(id==24)maxHp=1;
    }
    public int Total {get {int n=0;foreach(int v in items.Values)n+=v;return n;}}
    public void Lose(int index){
        for(int i=1;i<RelicCatalog.All.Length;i++){
            if(index<this[i]){if(--items[i]==0)items.Remove(i);return;}
            index-=this[i];
        }
    }
    public void Clear(){items.Clear();maxHp=5;coins=coinsSpent=maxChainDepth=0;maxSingleBurstDamage=0;}
}
