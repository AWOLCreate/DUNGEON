using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase X milestone 23: how the character looks, chosen at the guild's mirror (AppearanceMirror, O).
// The pieces are modelled on the DUNGEON body itself (Art/PhaseX/Appearance/cosmetics.py) and ride the bone that
// region of skin is weighted to, or bend with it (WornLook), so every animation the body plays carries them. Purely cosmetic:
// nothing here changes damage, defence, weight or any other number. A new character starts with the drawn face and nothing else on (Fresh).
// New fields go at the end with a default that means "none", and new slots and colours at the end of their lists: looks are
// kept as JSON with the colours by number, so an older save then loads as it was.
public static class Appearance
{
    [System.Serializable] public sealed class Look
    {
        public string hair="",face="",head="",cloak="",extra="";
        public int skin,hairColour,dye,trim;
        // The drawn face only (EyeActor). All 0 is the drawing: round eyes, worried brows, black pupils.
        public int eyes,brows,pupil,eyeColour;
        // Halfway body: a beard of its own, clothes under the armour, something on the face, and a second dye for the clothes.
        public string beard="",outfit="",wear="";
        public int dye2;
        // What a character who has never kept a look has: the drawn face as it was drawn. The fields above stay empty by default,
        // so a look that was kept without a face still loads without one.
        public static Look Fresh()=>new(){face="Face_Drawn"};
        public Look Copy()=>(Look)MemberwiseClone();
        public bool Same(Look o)=>o!=null && JsonUtility.ToJson(this)==JsonUtility.ToJson(o);
    }
    public enum Slot{Hair,Face,Head,Cloak,Extra,Beard,Outfit,Wear}
    // unlock: "" free, "rank:D" guild rank, "contracts:3" guild contracts done, "boss" first to fell a boss,
    // "bestiary:8" beasts recorded in the journal, "gold:120" bought at the guild.
    public struct Piece{public string id,name,unlock;public Slot slot;public Piece(Slot s,string i,string n,string u=""){slot=s;id=i;name=n;unlock=u;}}
    public struct Swatch{public string name,unlock;public Color colour;public Swatch(string n,string hex,string u=""){name=n;unlock=u;ColorUtility.TryParseHtmlString("#"+hex,out colour);}}
    public static readonly Piece[] Pieces=
    {
        new(Slot.Hair,"Hair_Crop","Cropped"),new(Slot.Hair,"Hair_Swept","Swept back"),new(Slot.Hair,"Hair_Bob","Bob"),new(Slot.Hair,"Hair_Curls","Curls"),
        new(Slot.Hair,"Hair_Topknot","Topknot"),new(Slot.Hair,"Hair_Long","Long"),new(Slot.Hair,"Hair_Braid","Braid"),
        new(Slot.Hair,"Hair_Spikes","Spiked","bestiary:8"),new(Slot.Hair,"Hair_Crest","Crest","rank:E"),
        new(Slot.Beard,"Beard_Short","Short beard"),new(Slot.Beard,"Beard_Full","Full beard"),new(Slot.Beard,"Beard_Goatee","Goatee"),
        new(Slot.Beard,"Beard_Moustache","Moustache"),new(Slot.Beard,"Beard_Braided","Braided beard","rank:E"),
        new(Slot.Face,"Face_Drawn","Drawn face"),new(Slot.Face,"Face_Eyes","Plain eyes"),new(Slot.Face,"Face_Brows","Plain eyes and brows"),new(Slot.Face,"Face_Beard","Plain eyes and beard"),
        new(Slot.Wear,"Wear_Spectacles","Spectacles"),new(Slot.Wear,"Wear_Eyepatch","Eyepatch"),new(Slot.Wear,"Wear_Kerchief","Kerchief","gold:40"),
        new(Slot.Head,"Hood_Cowl","Cowl hood"),new(Slot.Head,"Hood_Peaked","Peaked hood","rank:E"),new(Slot.Head,"Hat_Bandana","Bandana"),
        new(Slot.Head,"Hat_Wide","Wide hat","gold:60"),new(Slot.Head,"Hat_Pointed","Pointed hat","contracts:2"),new(Slot.Head,"Helm_Kettle","Kettle helm","rank:D"),
        new(Slot.Head,"Helm_Nasal","Nasal helm","boss"),new(Slot.Head,"Helm_Crested","Crested helm","rank:B"),new(Slot.Head,"Hat_Crown","Crown","rank:A"),
        new(Slot.Outfit,"Outfit_Tunic","Belted tunic"),new(Slot.Outfit,"Outfit_Shirt","Shirt and waistcoat"),new(Slot.Outfit,"Outfit_Wraps","Fighter's wraps"),
        new(Slot.Outfit,"Outfit_Doublet","Slashed doublet","gold:200"),
        new(Slot.Cloak,"Cloak_Short","Short cloak"),new(Slot.Cloak,"Cloak_Ragged","Ragged cloak"),new(Slot.Cloak,"Cloak_Long","Long cloak","rank:C"),
        new(Slot.Cloak,"Cloak_Mantle","Collared mantle","contracts:3"),new(Slot.Cloak,"Cloak_Fur","Fur cloak","bestiary:5"),
        new(Slot.Extra,"Acc_Scarf","Scarf"),new(Slot.Extra,"Acc_Pouch","Belt and pouches"),new(Slot.Extra,"Acc_Satchel","Satchel","gold:90"),new(Slot.Extra,"Acc_Pauldron","Shoulder guard","gold:150"),
    };
    // Index 0 is the default tone. It used to be the body's own grey-blue clay, which read as an untextured mannequin on
    // the first-person hands (release review); the clay is still offered for anyone who wants that look.
    public static readonly Swatch[] Skins={new("Fair","e2bc9c"),new("Sand","d9b48f"),new("Umber","8a5a3c"),new("Rose","e3a99a"),new("Olive","a99a64"),new("Deep","5b3a29"),new("Clay","a6b3ba"),
        new("Porcelain","f0d5c2"),new("Honey","c68f62"),new("Russet","6f4230"),new("Ebony","3d271d")};
    public static readonly Swatch[] HairColours={new("Chestnut","5a3b28"),new("Black","1f1a1c"),new("Ash","b8b2a7"),new("Copper","a4512a"),new("Straw","d6b45c"),new("Frost","e9eef2","bestiary:8"),
        new("Dark brown","35241c"),new("Auburn","7a2f1d"),new("Blond","e0c48c"),new("Grey","86847f"),new("Plum","5a3560","gold:80")};
    public static readonly Swatch[] Dyes={new("Slate blue","5d6f8a"),new("Moss","5e6b3a"),new("Russet","8a4b2e"),new("Undyed","b9ad94"),new("Crimson","8e1f26","boss"),
        new("Hollow teal","2f8a86","bestiary:8"),new("Royal violet","5b3a86","gold:120"),new("Guild gold","b88a2a","rank:C"),
        new("Soot","2e2c30"),new("Bleached","e4ddcc"),new("Pine","2f4f3a"),new("Rose","b0606e")};
    public static readonly Swatch[] Trims={new("Brass","c9a45a"),new("Iron","7d828a"),new("Bone","e2d9c3"),new("Silver","d7dde4","gold:80"),new("Copper","b0683c"),new("Black iron","3a3b41")};

    public static readonly Swatch[] EyeColours={new("Ink","14121a"),new("Chestnut","6b3d1e"),new("Sea","2f6f9e"),new("Moss","4f7a35"),new("Slate","66758a"),
        new("Amber","d08a1e","rank:D"),new("Violet","7b4bc4","gold:120"),new("Frost","8fd3ea","bestiary:8"),new("Ember","c8321e","boss")};
    public static readonly string[] EyeTypes={"Round","Tall","Sleepy","Sharp","Wide","Dots"},BrowTypes={"Worried","Straight","Angry","Raised","Thin","Bushy","None"},Pupils={"Medium","Small","Large"};   // EyeStyle, in order

    public static string StorageKey="Dungeon.Look";
    public const int PresetCount=3;
    static Look saved,shown;
    public static int Version {get;private set;}
    // What is kept, and what the body shows now (the mirror shows a look before it is kept).
    public static Look Saved=>saved??=Sanitise(Load(StorageKey));
    public static Look Shown=>shown??Saved;
    public static void Preview(Look l){shown=l?.Copy();Version++;}
    public static void EndPreview(){shown=null;Version++;}
    public static bool Keep(Look l,out string message)
    {
        var locked=Locked(l).ToList();
        if(locked.Count>0){message="Not yet yours: "+string.Join(", ",locked);return false;}
        saved=l.Copy();PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(saved));PlayerPrefs.Save();
        shown=null;Version++;message="Appearance saved.";return true;
    }
    public static Look Preset(int i)=>i>=0 && i<PresetCount && Load(StorageKey+".Preset"+i) is Look l?Sanitise(l):null;
    public static void StorePreset(int i,Look l){if(i<0 || i>=PresetCount || l==null)return;PlayerPrefs.SetString(StorageKey+".Preset"+i,JsonUtility.ToJson(l));PlayerPrefs.Save();}
    public static void ResetAppearance()
    {
        PlayerPrefs.DeleteKey(StorageKey);PlayerPrefs.DeleteKey(StorageKey+".Bought");
        for(int i=0;i<PresetCount;i++)PlayerPrefs.DeleteKey(StorageKey+".Preset"+i);
        saved=null;shown=null;bought=null;Version++;
    }
    static Look Load(string key)
    {
        var json=PlayerPrefs.GetString(key,"");
        if(json=="")return key==StorageKey?Look.Fresh():null;
        try{return JsonUtility.FromJson<Look>(json)??new Look();}catch{return new Look();}
    }
    // A saved look keeps only pieces the game still has; colours are clamped to the palettes.
    static Look Sanitise(Look l)
    {
        l??=new Look();
        string Fix(string id,Slot s)=>Pieces.Any(p=>p.id==id && p.slot==s)?id:"";
        l.hair=Fix(l.hair,Slot.Hair);l.face=Fix(l.face,Slot.Face);l.head=Fix(l.head,Slot.Head);l.cloak=Fix(l.cloak,Slot.Cloak);l.extra=Fix(l.extra,Slot.Extra);
        l.beard=Fix(l.beard,Slot.Beard);l.outfit=Fix(l.outfit,Slot.Outfit);l.wear=Fix(l.wear,Slot.Wear);
        l.skin=Mathf.Clamp(l.skin,0,Skins.Length-1);l.hairColour=Mathf.Clamp(l.hairColour,0,HairColours.Length-1);
        l.dye=Mathf.Clamp(l.dye,0,Dyes.Length-1);l.dye2=Mathf.Clamp(l.dye2,0,Dyes.Length-1);l.trim=Mathf.Clamp(l.trim,0,Trims.Length-1);
        l.eyes=Mathf.Clamp(l.eyes,0,EyeTypes.Length-1);l.brows=Mathf.Clamp(l.brows,0,BrowTypes.Length-1);
        l.pupil=Mathf.Clamp(l.pupil,0,Pupils.Length-1);l.eyeColour=Mathf.Clamp(l.eyeColour,0,EyeColours.Length-1);
        return l;
    }
    public static string Get(Look l,Slot s)=>s switch{Slot.Hair=>l.hair,Slot.Face=>l.face,Slot.Head=>l.head,Slot.Cloak=>l.cloak,Slot.Beard=>l.beard,Slot.Outfit=>l.outfit,Slot.Wear=>l.wear,_=>l.extra};
    public static void Set(Look l,Slot s,string id){switch(s){case Slot.Hair:l.hair=id;break;case Slot.Face:l.face=id;break;case Slot.Head:l.head=id;break;case Slot.Cloak:l.cloak=id;break;case Slot.Beard:l.beard=id;break;case Slot.Outfit:l.outfit=id;break;case Slot.Wear:l.wear=id;break;default:l.extra=id;break;}}
    public static Piece? Find(string id)=>Pieces.Any(p=>p.id==id)?Pieces.First(p=>p.id==id):null;
    // The built model holds some pieces more than once. Each hairstyle is there again as it looks under a brim, under the kettle
    // helm and under the bandana, cut where the hat covers it, so nothing pokes through and nobody is bald beneath a hat. Null: it
    // does not show at all (a hood, or a helm that closes round the neck).
    public static string HairFor(Look l)
    {
        if(l.hair=="")return null;
        switch(l.head)
        {
            case "":case "Hat_Crown":return l.hair;
            case "Hat_Pointed":case "Hat_Wide":return l.hair+"_Brim";
            case "Helm_Kettle":return l.hair+"_Kettle";
            case "Hat_Bandana":return l.hair+"_Band";
            default:return null;
        }
    }
    public static bool HairHidden(Look l)=>l.head!="" && HairFor(l)==null;
    // An outfit comes in parts, so that armour worn on one part of the body puts away only the clothes under it, and other pieces
    // come in several cuts for what is worn with them (LookLayers.Cuts). All of them are put on; LookLayers shows the one that suits.
    public static readonly string[] OutfitParts={"_Top","_Arms","_Legs","_Feet"};
    // What the model is asked for; a name it does not hold is skipped (not every outfit has every part).
    public static IEnumerable<string> WornIds(Look l)
    {
        bool masked=l.wear=="Wear_Kerchief";
        if(HairFor(l) is string hair)yield return hair;
        // A kerchief is tied over the beard.
        string face=masked && l.face=="Face_Beard"?"Face_Eyes":l.face;
        foreach(var id in new[]{face,l.head,l.cloak,l.extra,l.wear,masked?"":l.beard})
        {
            if(id=="")continue;
            yield return id;
            foreach(var cut in LookLayers.Cuts(id))yield return id+cut;
        }
        if(l.outfit=="")yield break;
        foreach(var part in OutfitParts)yield return l.outfit+part;
        foreach(var cut in LookLayers.Cuts(l.outfit))yield return l.outfit+cut;
    }

    // --- Ownership --------------------------------------------------------------------------------------------------
    static HashSet<string> bought;
    static HashSet<string> Bought=>bought??=new HashSet<string>(PlayerPrefs.GetString(StorageKey+".Bought","").Split('|').Where(s=>s!=""));
    public static string Key(Piece p)=>p.id;
    public static string Key(string palette,Swatch s)=>palette+":"+s.name;
    public static int Contracts=>PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","").Split('|').Count(s=>s.StartsWith("contract:"));
    public static bool BossFelled=>PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","").Split('|').Any(s=>s.StartsWith("first:"));
    public static int Beasts=>ExpeditionJournal.Beasts?.Count(b=>b.seen>0 || b.felled>0)??0;
    public static int Price(string unlock)=>unlock.StartsWith("gold:") && int.TryParse(unlock.Substring(5),out int g)?g:0;
    public static bool Owns(string unlock,string key)
    {
        if(string.IsNullOrEmpty(unlock))return true;
        var parts=unlock.Split(':');
        int n=parts.Length>1 && int.TryParse(parts[1],out int v)?v:0;
        switch(parts[0])
        {
            case "rank":return System.Enum.TryParse<GuildRank>(parts[1],out var r) && GuildStanding.Current>=r;
            case "contracts":return Contracts>=n;
            case "boss":return BossFelled;
            case "bestiary":return Beasts>=n;
            case "gold":return Bought.Contains(key);
            default:return false;
        }
    }
    public static string Describe(string unlock)
    {
        var parts=(unlock??"").Split(':');
        switch(parts[0])
        {
            case "rank":return "Guild rank "+parts[1];
            case "contracts":return parts[1]+" guild contracts";
            case "boss":return "Be first to fell a boss";
            case "bestiary":return parts[1]+" beasts in the bestiary";
            case "gold":return parts[1]+" gold at the guild";
            default:return "";
        }
    }
    public static bool Buy(Inventory bag,string unlock,string key,out string message)
    {
        int price=Price(unlock);
        if(price<=0 || Owns(unlock,key)){message="Nothing to buy.";return false;}
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="GuildScene"){message="Sold at the guild.";return false;}
        if(!bag || bag.gold<price){message=$"Needs {price} gold.";return false;}
        if(!bag.SpendGold(price)){message=$"Needs {price} gold.";return false;}
        Bought.Add(key);
        PlayerPrefs.SetString(StorageKey+".Bought",string.Join("|",Bought));PlayerPrefs.Save();
        message="Bought for "+price+" gold.";return true;
    }
    public static IEnumerable<string> Locked(Look l)
    {
        foreach(var id in new[]{l.hair,l.face,l.head,l.cloak,l.extra,l.beard,l.outfit,l.wear})
            if(Find(id) is Piece p && !Owns(p.unlock,Key(p)))yield return p.name;
        if(!Owns(Skins[l.skin].unlock,Key("skin",Skins[l.skin])))yield return Skins[l.skin].name;
        if(!Owns(HairColours[l.hairColour].unlock,Key("hair",HairColours[l.hairColour])))yield return HairColours[l.hairColour].name+" hair";
        if(!Owns(Dyes[l.dye].unlock,Key("dye",Dyes[l.dye])))yield return Dyes[l.dye].name+" dye";
        if(l.outfit!="" && l.dye2!=l.dye && !Owns(Dyes[l.dye2].unlock,Key("dye",Dyes[l.dye2])))yield return Dyes[l.dye2].name+" dye";
        if(!Owns(Trims[l.trim].unlock,Key("trim",Trims[l.trim])))yield return Trims[l.trim].name+" trim";
        if(l.face==EyeActor.Piece && !Owns(EyeColours[l.eyeColour].unlock,Key("eyes",EyeColours[l.eyeColour])))yield return EyeColours[l.eyeColour].name+" eyes";
    }

    // The local player's body wears the look; installed on any player body that does not yet have it.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Object.FindAnyObjectByType<AppearanceMirror>())return;
        var go=new GameObject("Appearance Mirror");Object.DontDestroyOnLoad(go);go.AddComponent<AppearanceMirror>();
    }
}
