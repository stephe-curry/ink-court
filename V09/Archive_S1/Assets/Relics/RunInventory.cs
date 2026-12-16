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
    public void Clear(){items.Clear();maxHp=5;coins=coinsSpent=maxChainDepth=0;maxSingleBurstDamage=0;}
}
