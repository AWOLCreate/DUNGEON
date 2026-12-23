using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// The Starting Armory's catalogue (progression spec sections 31 to 35): twenty common starter weapons, a wooden shield,
// and six starter outfits made of separate pieces. Each weapon borrows the model and moveset of the existing weapon
// nearest to it and differs in its own numbers: damage, grades, weight, speed, recovery, reach, stamina, posture,
// stagger, durability, block and cost. Rebuilding keeps every asset's GUID so saved items stay valid.
//   Unity -batchmode -executeMethod StarterArmoryBuild.Build
public static class StarterArmoryBuild
{
    public const string Folder="Assets/Resources/Armory";
    const ScaleGrade S=ScaleGrade.S,A=ScaleGrade.A,B=ScaleGrade.B,C=ScaleGrade.C,D=ScaleGrade.D,E=ScaleGrade.E,N=ScaleGrade.None;

    public readonly struct Weapon
    {
        public readonly string key,name,from,text;public readonly int damage,durability,cost;
        public readonly ScaleGrade str,dex,intel,faith;
        public readonly float weight,speed,recovery,reach,stamina,posture,clash,block;
        public Weapon(string key,string name,string from,int damage,ScaleGrade str,ScaleGrade dex,ScaleGrade intel,ScaleGrade faith,
            float weight,float speed,float recovery,float reach,float stamina,float posture,float clash,int durability,int cost,float block,string text)
        {this.key=key;this.name=name;this.from=from;this.damage=damage;this.str=str;this.dex=dex;this.intel=intel;this.faith=faith;
         this.weight=weight;this.speed=speed;this.recovery=recovery;this.reach=reach;this.stamina=stamina;this.posture=posture;
         this.clash=clash;this.durability=durability;this.cost=cost;this.block=block;this.text=text;}
    }
    //                key            name                 model/moveset    dmg  STR DEX INT FTH  lb   speed recov reach stam  post  stagger dur  cost block
    public static readonly Weapon[] Weapons={
        new("IronSword","Iron Sword","Wayfarer",          22, A,D,N,N, 4f,  1f,   1f,   1.5f, 1f,   1f,   1f,   160, 20, 0,   "A dependable one-handed sword that favours Strength, with even handling."),
        new("IronBroadsword","Iron Broadsword","Wayfarer",25, A,E,N,N, 5f,  .92f, .92f, 1.5f, 1.12f,1.2f, 1.2f, 180, 25, .03f,"A broad blade: heavier, slower to recover, and it hits harder and shakes a guard."),
        new("IronLongsword","Iron Longsword","Wayfarer",  24, B,B,N,N, 4.5f,.97f, 1f,   1.7f, 1.05f,1.05f,1.1f, 170, 30, .02f,"Long reach for a sword; rewards Strength and Dexterity alike."),
        new("IronGreatsword","Iron Greatsword","Greatsword",34,S,N,N,N, 9f,  .78f, .85f, 2.1f, 1f,   1.15f,1.6f, 240, 40, .05f,"Two hands, wide sweeping cuts and heavy posture pressure. Pure Strength."),
        new("IronShortsword","Iron Shortsword","Wayfarer",18, C,A,N,N, 3f,  1.15f,1.15f,1.42f,.8f,  .8f,  .85f, 140, 20, 0,   "Short and quick: cheap strikes and a fast recovery, at the cost of reach."),
        new("IronKatana","Iron Katana","Wayfarer",        21, D,A,N,N, 3.5f,1.08f,1.3f, 1.6f, .9f,  .9f,  .95f, 130, 30, 0,   "A precise curved blade that recovers fastest of all swords. Favours Dexterity."),
        new("IronScimitar","Iron Scimitar","Wayfarer",    19, E,A,N,N, 3f,  1.15f,1.2f, 1.45f,.82f, .85f, .85f, 140, 25, 0,   "Light curved slashes that commit little and cost little stamina."),
        new("IronRapier","Iron Rapier","Wayfarer",        17, N,S,N,N, 2.5f,1.12f,1.25f,1.75f,.8f,  .6f,  .7f,  110, 25, 0,   "A thrusting blade of pure Dexterity: long reach and quick, but light on posture."),
        new("IronDagger","Iron Daggers","Dagger",         11, E,A,N,N, 1.6f,1.35f,1.3f, 1.32f,.7f,  .6f,  .55f, 110, 10, 0,   "A pair of short blades: the fastest strikes, the shortest reach, little posture damage."),
        new("IronSabre","Iron Sabre","Wayfarer",          20, D,A,N,N, 3.5f,1.1f, 1.15f,1.5f, .88f, .95f, .95f, 150, 25, 0,   "A cavalry blade between sword and scimitar: quick, with a fair edge."),
        new("IronBattleaxe","Iron Battleaxe","Battleaxe", 27, A,D,N,N, 7f,  .86f, .9f,  1.85f,1.1f, 1.2f, 1.4f, 210, 30, 0,   "A forceful two-handed axe: big blows, more commitment."),
        new("IronGreataxe","Iron Greataxe","Battleaxe",   33, S,N,N,N, 10f, .74f, .8f,  1.95f,1.3f, 1.35f,1.7f, 230, 40, 0,   "The heaviest axe: the strongest single blows and a long recovery. Pure Strength."),
        new("IronWarhammer","Iron Warhammer","Warhammer", 26, S,N,N,N, 10f, .7f,  .85f, 1.8f, 1.2f, 1.6f, 1.9f, 300, 40, 0,   "Built to break posture and stagger, not to cut."),
        new("IronMace","Iron Mace","Mace",                20, A,E,N,N, 5f,  .92f, 1f,   1.35f,1f,   1.25f,1.25f,200, 20, 0,   "A dependable one-handed impact weapon, good against guards."),
        new("IronSpear","Iron Spear","Spear",             19, C,A,N,N, 4.5f,1f,   1.05f,2.7f, .95f, .9f,  .9f,  150, 20, 0,   "Controlled thrusts from far out."),
        new("IronHalberd","Iron Halberd","Spear",         26, A,D,N,N, 7.5f,.82f, .85f, 2.8f, 1.25f,1.3f, 1.3f, 200, 35, .04f,"A heavy polearm with the longest reach, slow and hard-hitting."),
        new("IronGlaive","Iron Glaive","Spear",           22, B,B,N,N, 5.5f,.92f, 1f,   2.6f, 1.05f,1.05f,1.05f,170, 30, .03f,"A bladed polearm that rewards Strength and Dexterity together."),
        new("WoodenBow","Wooden Bow","Longbow",           20, E,A,N,N, 2f,  1f,   1f,   1.2f, 1f,   1f,   .4f,  120, 25, 0,   "A plain bow. Needs arrows."),
        new("ApprenticeStaff","Apprentice Staff","Staff", 12, N,N,A,N, 3f,  .95f, 1f,   1.9f, 1f,   .9f,  .8f,  120, 20, 0,   "A basic arcane catalyst: strengthens arcane abilities you have learned, and strikes harder with Intelligence."),
        new("PilgrimScepter","Pilgrim's Scepter","Mace",  14, N,N,N,A, 3f,  .95f, 1f,   1.3f, 1f,   1f,   1f,   150, 20, 0,   "A basic divine catalyst: strengthens divine abilities you have learned, and strikes harder with Faith."),
    };

    public readonly struct Outfit
    {
        public readonly string key,name,from;public readonly ArmorClass kind;public readonly float weight,defense,effort;public readonly int durability,cost;public readonly string text;
        public Outfit(string key,string name,string from,ArmorClass kind,float weight,float defense,float effort,int durability,int cost,string text)
        {this.key=key;this.name=name;this.from=from;this.kind=kind;this.weight=weight;this.defense=defense;this.effort=effort;this.durability=durability;this.cost=cost;this.text=text;}
    }
    // Whole-outfit numbers; each piece takes its share. Weights from section 33.
    public static readonly Outfit[] Outfits={
        new("Traveler","Traveler's","Vestment",ArmorClass.Unarmored,3, .03f,0,    60, 0, "Plain travelling clothes: almost no protection and almost no weight."),
        new("Apprentice","Apprentice","Robe",  ArmorClass.Unarmored,4, .04f,0,    70, 5, "Light robes. They do not help or hinder casting."),
        new("Leather","Leather","ThiefLeathers",ArmorClass.Light,    8, .10f,.03f,110,20,"Light protection that barely gets in the way."),
        new("Padded","Padded","Vestment",       ArmorClass.Light,    12,.13f,.04f,120,15,"Thick quilted cloth: more protection than leather, more weight, a low price."),
        new("Chainmail","Chainmail","Hauberk",  ArmorClass.Medium,   20,.22f,.08f,180,35,"Medium protection at a moderate weight."),
        new("IronPlate","Iron Plate","Hauberk", ArmorClass.Heavy,    30,.34f,.14f,240,50,"High protection. Heavy, and every action costs a little more stamina. Never stops abilities."),
    };
    // Each piece's share of the outfit's weight, protection, effort and price.
    public static readonly (GearSlot slot,string part,string word,float share)[] Pieces={
        (GearSlot.Head,"Head","Hood",.15f),(GearSlot.Chest,"Chest","Coat",.40f),(GearSlot.Hands,"Hands","Gloves",.12f),
        (GearSlot.Legs,"Legs","Leggings",.23f),(GearSlot.Feet,"Feet","Boots",.10f)};
    static readonly Dictionary<string,string[]> Words=new(){
        ["Traveler"]=new[]{"Hood","Clothes","Gloves","Trousers","Boots"},["Apprentice"]=new[]{"Hood","Robe","Wraps","Skirts","Sandals"},
        ["Leather"]=new[]{"Cap","Jerkin","Gloves","Leggings","Boots"},["Padded"]=new[]{"Coif","Gambeson","Gloves","Chausses","Boots"},
        ["Chainmail"]=new[]{"Coif","Hauberk","Gauntlets","Leggings","Boots"},["IronPlate"]=new[]{"Helm","Cuirass","Gauntlets","Greaves","Sabatons"}};

    [MenuItem("Dungeon/Build Starting Armory")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        foreach(var w in Weapons)Weapon1(w);
        Shield();
        foreach(var o in Outfits)
        {
            int spent=0;
            for(int i=0;i<Pieces.Length;i++)
            {
                var (slot,part,_,share)=Pieces[i];
                // The chest takes what rounding leaves, so the pieces add up to the outfit's price.
                int cost=slot==GearSlot.Chest || slot==GearSlot.Head && Hatless(o)?0:Mathf.RoundToInt(o.cost*share);
                if(slot!=GearSlot.Chest)spent+=cost;
                Piece(o,i,cost);
            }
            var chest=AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Folder}/Armory{o.key}Chest.asset");
            chest.starterCost=Mathf.Max(0,o.cost-spent);EditorUtility.SetDirty(chest);
        }
        // Existing supplies offered as they are, in bundles (StartingArmory.Bundle): twenty arrows, three of each tool.
        Offer("Loadout/Arrow",5);Offer("Loadout/Torch",2);Offer("Loadout/Lockpicks",5);Offer("Loadout/SmokeBomb",5);Offer("Loadout/Caltrops",5);
        // Three bandages: each stops bleeding and closes 20 health (RR-008: a careful beginner can bind wounds between fights).
        Offer("Loadout/Professions/Bandage",5);
        AssetDatabase.SaveAssets();
        Debug.Log($"ARMORY built {Weapons.Length} weapons, a shield and {Outfits.Length*Pieces.Length} armor pieces");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    static ItemDefinition Make(string name,ItemDefinition from)
    {
        string path=$"{Folder}/{name}.asset";
        var def=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if(!def){def=Object.Instantiate(from);AssetDatabase.CreateAsset(def,path);}
        else EditorUtility.CopySerialized(from,def);
        def.name=name;
        return def;
    }
    // Attribute values (base 4) a weapon asks for. A new character has 4 in each and 3 points to spend, so every one of
    // these can be met at the start, but only by putting points where the weapon wants them (spec 38: nothing undisclosed).
    static readonly Dictionary<string,(int str,int dex)> Needs=new(){
        ["IronGreatsword"]=(6,0),["IronGreataxe"]=(7,0),["IronWarhammer"]=(7,0),["IronHalberd"]=(6,0),["IronBattleaxe"]=(5,0),
        ["IronLongsword"]=(5,0),["IronGlaive"]=(5,5),["IronRapier"]=(0,6),["IronKatana"]=(0,6),["IronScimitar"]=(0,5)};
    static void Weapon1(Weapon w)
    {
        var from=Resources.Load<ItemDefinition>("Loadout/"+w.from);
        var d=Make("Armory"+w.key,from);
        d.id="dungeon.armory."+w.key.ToLowerInvariant();d.displayName=w.name;d.description=w.text;d.rarity="Common";
        d.damage=w.damage;d.bonusDamage=0;d.scaled=true;d.strScale=w.str;d.dexScale=w.dex;d.intScale=w.intel;d.faithScale=w.faith;
        d.weight=w.weight;d.speed=w.speed;d.recovery=w.recovery;d.reach=w.reach;d.stamina=w.stamina;d.posture=w.posture;d.clash=w.clash;
        d.durability=w.durability;d.blockBonus=w.block;d.defense=0;d.starterCost=w.cost;d.value=Mathf.Max(10,w.cost*3);
        (d.needStrength,d.needDexterity)=Needs.TryGetValue(w.key,out var need)?need:(0,0);d.set="";d.outfit="";d.armorClass=ArmorClass.Unarmored;d.effort=0;
        // Catalysts strengthen learned abilities; that is never added as flat weapon damage.
        d.arcane=w.intel!=ScaleGrade.None?.2f:0;d.divine=w.faith!=ScaleGrade.None?.2f:0;
        d.inflictChance=0;
        Dress(d,w.key=="PilgrimScepter"?"PilgrimsScepter":w.key);
        EditorUtility.SetDirty(d);
    }
    static void Shield()
    {
        var d=Make("ArmoryWoodenShield",Resources.Load<ItemDefinition>("Loadout/Ward"));
        d.id="dungeon.armory.woodenshield";d.displayName="Wooden Shield";d.rarity="Common";
        d.description="A plain round shield for the off hand. Steadies the guard and makes shield abilities usable.";
        d.weight=3;d.defense=.03f;d.blockBonus=.09f;d.durability=120;d.starterCost=15;d.value=40;d.set="";d.outfit="";
        d.needStrength=d.needDexterity=0;d.armorClass=ArmorClass.Unarmored;d.effort=0;
        Dress(d,"WoodenShield");
        EditorUtility.SetDirty(d);
    }
    // Agent 3's worn armour (Assets/Resources/Starter/<Set><Slot>Model): the hands piece is the "Arms" model.
    static string ModelPart(GearSlot slot)=>slot==GearSlot.Hands?"Arms":slot.ToString();
    static GameObject ArmourModel(string key,GearSlot slot)=>AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/Starter/{key}{ModelPart(slot)}Model.prefab");
    // Traveler's and Apprentice's clothes have no head piece: their chest carries the head's share instead.
    static bool Hatless(Outfit o)=>!ArmourModel(o.key,GearSlot.Head) && ArmourModel(o.key,GearSlot.Chest);
    static void Piece(Outfit o,int i,int cost)
    {
        var (slot,part,_,share)=Pieces[i];
        string path=$"{Folder}/Armory{o.key}{part}";
        if(slot==GearSlot.Head && Hatless(o)){AssetDatabase.DeleteAsset(path+".asset");AssetDatabase.DeleteAsset(path+"Pickup.prefab");return;}
        if(slot==GearSlot.Chest && Hatless(o))share+=Pieces[0].share;
        var from=Resources.Load<ItemDefinition>("Loadout/"+o.from);
        var d=Make($"Armory{o.key}{part}",from);
        d.id=$"dungeon.armory.{o.key.ToLowerInvariant()}.{part.ToLowerInvariant()}";
        d.displayName=$"{o.name} {Words[o.key][i]}";d.rarity="Common";d.description=o.text;
        d.category=ItemKind.Armor;d.slot=slot;d.weapon=WeaponClass.None;d.moveset=null;d.damage=0;d.bonusDamage=0;d.scaled=false;
        d.weight=Mathf.Round(o.weight*share*100)/100f;d.defense=Mathf.Round(o.defense*share*1000)/1000f;d.effort=Mathf.Round(o.effort*share*1000)/1000f;
        d.durability=o.durability;d.armorClass=o.kind;d.outfit=o.key;d.starterCost=cost;d.value=Mathf.Max(2,cost*3);
        d.blockBonus=0;d.arcane=d.divine=0;d.set="";d.needStrength=d.needDexterity=0;d.stamina=d.posture=d.recovery=1;
        var worn=ArmourModel(o.key,slot);
        if(worn)
        {
            d.equippedModel=worn;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Starter/{o.key}{ModelPart(slot)}Icon.asset");
            if(icon)d.icon=icon;
            d.worldPrefab=Pickup(d,worn,Quaternion.identity);
        }
        else{Debug.LogWarning($"ARMORY no worn model for {o.key} {slot}");if(slot!=GearSlot.Chest){d.equippedModel=null;d.worldPrefab=null;}}
        EditorUtility.SetDirty(d);
    }
    // Grip numbers for the starter models (Art/PhaseXII/Grips.md): roll, and where along the blade the hit sweep runs.
    static readonly Dictionary<string,(float roll,float start,float end)> Grips=new(){
        ["IronSword"]=(90,.08f,.79f),["IronBroadsword"]=(90,.08f,.83f),["IronLongsword"]=(90,.13f,1.02f),["IronShortsword"]=(90,.07f,.69f),
        ["IronGreatsword"]=(90,.19f,1.39f),["IronKatana"]=(90,.15f,.85f),["IronScimitar"]=(90,.08f,.77f),["IronSabre"]=(90,.08f,.84f),
        ["IronRapier"]=(90,.07f,1.04f),["IronDagger"]=(90,.06f,.46f),["IronBattleaxe"]=(270,.76f,1f),["IronGreataxe"]=(270,.88f,1.17f),
        ["IronWarhammer"]=(270,.9f,1.12f),["IronMace"]=(90,.46f,.72f),["IronSpear"]=(90,1.3f,1.58f),["IronHalberd"]=(90,1.3f,1.7f),
        ["IronGlaive"]=(90,1.24f,1.78f),["WoodenBow"]=(270,.1f,.8f),["ApprenticeStaff"]=(90,.45f,1.08f),["PilgrimsScepter"]=(90,.42f,.65f)};
    // The starter model, icon and pickup (Agent 3's Assets/Resources/Starter); the borrowed ones stay until it exists.
    static void Dress(ItemDefinition d,string model)
    {
        var held=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/Starter/{model}Model.prefab");
        if(!held){Debug.LogWarning("ARMORY no starter model for "+model+"; keeping the borrowed one");return;}
        d.equippedModel=held;
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Starter/{model}Icon.asset");
        if(icon)d.icon=icon;
        if(model=="WoodenShield"){d.gripOffset=new Vector3(-.01f,.05f,.06f);d.gripEuler=new Vector3(308,-312,-44);d.gripRoll=0;}
        else if(Grips.TryGetValue(model,out var g)){d.gripOffset=new Vector3(-.029f,.082f,.003f);d.gripEuler=new Vector3(77,180,0);d.gripRoll=g.roll;d.sweepStart=g.start;d.sweepEnd=g.end;}
        d.worldPrefab=Pickup(d,held,Quaternion.Euler(0,0,-90));
    }
    // A pickup that shows the model, sized to it.
    static GameObject Pickup(ItemDefinition d,GameObject held,Quaternion turn)
    {
        var pick=new GameObject(d.name+"Pickup");
        var show=(GameObject)PrefabUtility.InstantiatePrefab(held);show.transform.SetParent(pick.transform,false);show.name="Model";
        show.transform.localRotation=turn;
        var parts=show.GetComponentsInChildren<Renderer>();
        var rb=parts.Length>0?parts[0].bounds:new Bounds(show.transform.position,Vector3.one*.2f);
        foreach(var r in parts)rb.Encapsulate(r.bounds);
        show.transform.localPosition=-rb.center;
        var box=pick.AddComponent<BoxCollider>();box.size=Vector3.Max(rb.size,new Vector3(.08f,.05f,.08f));
        pick.AddComponent<Rigidbody>().mass=Mathf.Max(.5f,d.weight);
        pick.AddComponent<LootItem>().SetData(d.Create());
        var saved=PrefabUtility.SaveAsPrefabAsset(pick,$"{Folder}/{d.name}Pickup.prefab");
        Object.DestroyImmediate(pick);
        return saved;
    }
    static void Offer(string path,int cost)
    {
        var d=Resources.Load<ItemDefinition>(path);
        if(!d || d.starterCost==cost)return;
        d.starterCost=cost;EditorUtility.SetDirty(d);
    }
}
