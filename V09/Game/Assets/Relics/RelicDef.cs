public enum Mineral { 素墨,朱砂,赤金,石青,青绿,胭脂 }
public sealed class RelicDef {
    public readonly int id;
    public readonly string name,category,rarity,summary;
    public readonly Mineral mineral;
    public RelicDef(int id,string name,string category,string rarity,Mineral mineral,string summary){
        this.id=id;this.name=name;this.category=category;this.rarity=rarity;
        this.mineral=mineral;this.summary=summary;
    }
}
