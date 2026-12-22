using System;
using System.Collections.Generic;
using UnityEngine;

// What of a look shows, and in which cut, for what else is worn: other pieces of the look, and armour over it. WornArmor calls
// Settle when either changes, for the player's body and for the figure in the pack. Every piece is already on the body ("Look "
// and its name), each of its cuts too; this only shows and hides.
//   A helmet hides hair, hats and hoods, and the brows of the face (its rim sits where they are).
//   Armour on the chest, arms, legs or feet puts away the clothes under it. Breeches lose their sash and puffs under a chest piece, whose
//   skirts would not lie over them, and a long tunic its skirts over thick leg armour.
//   The rest changes its cut, so that nothing pokes through: a hood goes down into a collar instead of lying over it, a cloak hangs
//   from under a hood or between the shoulders of armour, a beard is tucked in, bags hang on the belt that is there already.
public static class LookLayers
{
    public const string Mark="Look ";
    // The endings the cuts carry in the model (Art/PhaseX/Appearance/cosmetics.py). No ending is the plain cut.
    public const string Tucked="_Hood",Inside="_In",Plate="_Plate",Hung="_Hung",Over="_Cloak",OverMantle="_Mantle",Robe="_Robe",Helm="_Helm",Slim="_Slim",Short="_Short";
    static readonly string[] none={},beard={Tucked},hood={Inside},cloak={Tucked,Plate},kerchief={Tucked,Helm},scarf={Plate},bag={Hung},guard={Over,OverMantle,Robe},slim={Slim},shorter={Short};
    // The cuts a piece comes in beside the plain one. (Hair is cut for the hat over it, one cut at a time: Appearance.HairFor.)
    public static string[] Cuts(string id)
    {
        if(id.StartsWith("Cloak_"))return cloak;
        if(id.StartsWith("Hood_"))return hood;
        if(id.StartsWith("Beard_") || id=="Face_Beard")return beard;
        return id switch{"Wear_Kerchief"=>kerchief,"Acc_Scarf"=>scarf,"Acc_Pouch"=>bag,"Acc_Satchel"=>bag,"Acc_Pauldron"=>guard,"Outfit_Doublet"=>slim,"Outfit_Wraps"=>slim,"Outfit_Tunic"=>shorter,_=>none};
    }
    // A piece's id without its ending: ids are two words, as in Cloak_Long and Cloak_Long_Plate.
    static string Plain(string id){int i=id.IndexOf('_',id.IndexOf('_')+1);return i<0?id:id.Substring(0,i);}

    // worn: the model name of the armour in a slot ("LeatherChestModel"), or null when nothing fitted is worn there.
    public static void Settle(Transform root,Func<GearSlot,string> worn)
    {
        if(!root)return;
        var all=root.GetComponentsInChildren<Transform>(true);
        var ids=new HashSet<string>();
        foreach(var t in all)if(t.name.StartsWith(Mark))ids.Add(Plain(t.name.Substring(Mark.Length)));
        string helm=worn(GearSlot.Head),chest=worn(GearSlot.Chest);
        bool capped=Any(helm),armoured=Any(chest);
        // What the cuts go by.
        bool hooded=!capped && (ids.Contains("Hood_Cowl") || ids.Contains("Hood_Peaked"));
        bool full=!armoured && ids.Contains("Outfit_Doublet");                                 // a high collar and full sleeves
        bool draped=hooded && !armoured && !full && !ids.Contains("Acc_Scarf");                 // the hood lies over the shoulders
        bool coif=Is(helm,"Chainmail"),covered=draped || coif;                                  // cloth or mail over the shoulders
        bool caped=false;foreach(var id in ids)caped|=id.StartsWith("Cloak_");
        bool belted=armoured || full || ids.Contains("Outfit_Tunic") || ids.Contains("Outfit_Wraps") && !Any(worn(GearSlot.Legs));
        string Cut(string id)       // the ending to show; null for none
        {
            if(id.StartsWith("Hair_") || id.StartsWith("Helm_") || id.StartsWith("Hat_"))return capped?null:"";
            if(id.StartsWith("Hood_"))return capped?null:draped?"":Inside;
            if(id.StartsWith("Cloak_"))return armoured?Plate:covered?Tucked:"";
            if(id.StartsWith("Beard_") || id=="Face_Beard")return hooded || Closed(helm)?Tucked:"";
            switch(id)
            {
                case "Wear_Kerchief":return hooded || Closed(helm)?Tucked:capped?Helm:"";
                case "Acc_Scarf":return coif || armoured && !Is(chest,"Traveler","Apprentice","Leather","Padded","Chainmail")?Plate:"";
                case "Acc_Pouch":return belted?Hung:"";
                case "Acc_Satchel":return armoured && !Is(chest,"Traveler","Padded","Chainmail")?Hung:"";
                case "Acc_Pauldron":return armoured?(Is(chest,"Traveler")?Over:Is(chest,"Apprentice","Robe","Vestment")?Robe:null):ids.Contains("Cloak_Mantle")?OverMantle:caped || full || covered?Over:"";
            }
            return "";
        }
        bool Clothes(string id,string part)
        {
            string legs=worn(GearSlot.Legs);bool thick=Any(legs) && !Is(legs,"Traveler","Apprentice","Leather");
            return part switch
            {
                "_Top"=>!armoured && !(thick && Has(id,Short)),Short=>!armoured && thick,
                "_Legs"=>!Any(legs) && !(armoured && Has(id,Slim)),Slim=>!Any(legs) && armoured,
                "_Arms"=>!Any(worn(GearSlot.Hands)),_=>!Any(worn(GearSlot.Feet))
            };
        }
        foreach(var t in all)
        {
            if(!t.name.StartsWith(Mark))continue;
            string id=t.name.Substring(Mark.Length),plain=Plain(id),ending=id.Substring(plain.Length);
            string cut=Cut(plain);
            t.gameObject.SetActive(
                plain.StartsWith("Outfit_")?Clothes(plain,ending):
                plain.StartsWith("Hair_")?cut!=null:cut==ending);
            if(id=="Face_Drawn" || id=="Face_Brows")Brows(t.GetComponentInChildren<Renderer>(true),!capped || Is(helm,"HollowHunter"));     // the cowl leaves the brow free
        }
    }
    static bool Any(string s)=>!string.IsNullOrEmpty(s);
    static bool Has(string id,string cut)=>Array.IndexOf(Cuts(id),cut)>=0;
    // Armour is known by the name of its set or item, which its models begin with. A chest piece not named here is taken for plate, and a
    // helm for one that covers the brow and leaves the chin free: right for new pieces until someone looks at them.
    static bool Is(string model,params string[] sets){if(Any(model))foreach(var s in sets)if(model.StartsWith(s))return true;return false;}
    static bool Closed(string helm)=>Is(helm,"Padded","Chainmail","Sovereign","HollowHunter");       // closes round the chin

    // The brows are the last material of the face, and a mesh draws only as many of its parts as its renderer has materials.
    static readonly Dictionary<Renderer,Material[]> whole=new();
    static void Brows(Renderer face,bool show)
    {
        if(!face)return;
        if(whole.TryGetValue(face,out var all))
        {
            if(!show)return;
            face.sharedMaterials=all;whole.Remove(face);
            return;
        }
        if(show)return;
        var now=face.sharedMaterials;
        if(now.Length<2 || !now[^1] || !now[^1].name.StartsWith("Hair"))return;
        var gone=new List<Renderer>();foreach(var r in whole.Keys)if(!r)gone.Add(r);
        foreach(var r in gone)whole.Remove(r);
        whole[face]=now;
        var rest=new Material[now.Length-1];Array.Copy(now,rest,rest.Length);
        face.sharedMaterials=rest;
    }
    // A copy of a body knows nothing of brows that were put away on the original: its faces get the whole set back.
    public static void Copied(Transform from,Transform to)
    {
        var a=from.GetComponentsInChildren<Renderer>(true);var b=to.GetComponentsInChildren<Renderer>(true);
        for(int i=0;i<a.Length && i<b.Length;i++)if(whole.TryGetValue(a[i],out var all))b[i].sharedMaterials=all;
    }
}
