using System.Linq;
using UnityEngine;

// The Starting Armory screen (progression spec section 42), drawn inside the Skills & Magic menu once a new character
// has chosen how to start and before they set out. Every number shown comes from the same calculation the game uses.
public static class ArmoryPanel
{
    static StartingArmory.Kit kit;
    static int tab;
    static ItemDefinition inspected;
    static Vector2 scroll;
    static string said="";
    static GUIStyle head,text,note,bad,dim;
    static readonly Color Brass=new(.98f,.78f,.44f),Slate=new(.12f,.105f,.09f),Chosen=new(.3f,.235f,.13f);
    static readonly string[] Tabs={"Weapons","Off hand","Armor","Supplies"};
    public static StartingArmory.Kit Kit=>kit;
    // A character who already knows an ability (from the preset) picks no second one here.
    static bool KnowsAny=>AbilityLibrary.All.Any(a=>CharacterSkills.Knows(a.id));
    // Fills the kit with a preset's suggestion; the player changes anything before confirming.
    public static void Open(StartingPreset preset){kit=StartingArmory.Suggest(preset);if(KnowsAny)kit.skill=null;inspected=kit.MainHand;said="";}
    static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    static bool Button(Rect r,string label,bool on=false,bool enabled=true)
    {
        Fill(r,!enabled?new Color(.07f,.064f,.058f):on?Chosen:r.Contains(Event.current.mousePosition)?new Color(.2f,.165f,.12f):Slate);
        GUI.Label(new Rect(r.x+6,r.center.y-10,r.width-8,22),label,enabled?text:dim);
        bool hit=GUI.Button(r,"",GUIStyle.none) && enabled;
        if(hit)AudioCuePlayer.UI("Select",.18f);
        return hit;
    }
    static bool In(ItemDefinition d)=>kit.items.Contains(d.name);
    static void Toggle(ItemDefinition d)
    {
        if(In(d)){kit.items.Remove(d.name);return;}
        // Choosing a piece for a slot already filled swaps it, so the kit stays valid as the player browses.
        if(d.category==ItemKind.Armor && d.slot!=GearSlot.OffHand)kit.items.RemoveAll(n=>StartingArmory.Find(n) is var o && o && o.category==ItemKind.Armor && o.slot==d.slot);
        if(d.slot==GearSlot.OffHand)kit.items.RemoveAll(n=>StartingArmory.Find(n) is var o && o && o.slot==GearSlot.OffHand);
        kit.items.Add(d.name);
    }

    // Drawn on the Skills & Magic canvas (884 by 564).
    public static void Draw(Inventory bag,System.Action<bool,string> say)
    {
        head??=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold,normal={textColor=Brass}};
        text??=new GUIStyle(GUI.skin.label){fontSize=13,wordWrap=true,normal={textColor=Color.white}};
        note??=new GUIStyle(text){fontSize=12,normal={textColor=Brass}};
        bad??=new GUIStyle(text){fontSize=12,normal={textColor=new Color(1,.5f,.42f)}};
        dim??=new GUIStyle(text){normal={textColor=new Color(.55f,.58f,.6f)}};
        if(kit==null)Open(CharacterSkills.Preset);
        float capacity=bag?bag.MaxWeight-bag.currentWeight:50;
        GUI.Label(new Rect(24,58,840,22),$"Starting Armory: choose your own kit. {StartingArmory.Budget} credits; they are not gold and are not kept. Gear teaches nothing.",note);
        for(int i=0;i<Tabs.Length;i++)if(Button(new Rect(24+i*112,84,108,28),Tabs[i],tab==i)){tab=i;scroll=Vector2.zero;}

        // The catalogue.
        var list=StartingArmory.Offered.Where(d=>tab switch {
            0=>d.slot==GearSlot.MainHand,1=>d.slot==GearSlot.OffHand,2=>d.category==ItemKind.Armor && d.slot!=GearSlot.OffHand,_=>d.slot!=GearSlot.MainHand && d.category!=ItemKind.Armor && d.slot!=GearSlot.OffHand || d.category==ItemKind.Light}).ToList();
        var view=new Rect(24,118,476,396);
        float rowH=30;
        int extra=tab==2?StartingArmory.Outfits.Count():0;
        scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,456,(list.Count+extra)*rowH));
        float y=0;string outfit=null;
        foreach(var d in list)
        {
            if(tab==2 && d.outfit!=outfit)
            {
                outfit=d.outfit;var whole=StartingArmory.Outfit(outfit).ToList();
                bool all=whole.All(In);
                GUI.Label(new Rect(4,y+5,260,22),$"{whole.First(p=>p.slot==GearSlot.Chest).displayName.Split(' ')[0]} {(whole[0].armorClass)} outfit: {whole.Sum(p=>p.weight):0.#} lb, {whole.Sum(p=>p.starterCost)} cr",head);
                if(Button(new Rect(300,y+2,150,26),all?"Remove outfit":"Take whole outfit",all)){foreach(var p in whole)if(In(p)==all)Toggle(p);inspected=whole.First(p=>p.slot==GearSlot.Chest);}
                y+=rowH;
            }
            var row=new Rect(0,y,456,rowH-3);
            Fill(row,In(d)?Chosen:inspected==d?new Color(.17f,.145f,.115f):Slate);
            if(d.icon)GUI.DrawTexture(new Rect(4,y+1,25,25),d.icon,ScaleMode.ScaleToFit);
            int n=StartingArmory.Bundle(d);
            GUI.Label(new Rect(34,y+4,250,22),d.displayName+(n>1?$" x{n}":""),text);
            GUI.Label(new Rect(282,y+4,110,22),$"{d.weight*n:0.#} lb  {d.starterCost} cr",dim);
            if(GUI.Button(new Rect(0,y,392,rowH-3),"",GUIStyle.none)){inspected=d;AudioCuePlayer.UI("Select",.15f);}
            if(Button(new Rect(396,y+1,58,rowH-5),In(d)?"Drop":"Take",In(d)))Toggle(d);
            y+=rowH;
        }
        GUI.EndScrollView();

        // The item in view: the same numbers combat uses (WeaponScaling).
        var panel=new Rect(516,118,344,172);Fill(panel,new Color(.06f,.052f,.045f));
        if(inspected)
        {
            var d=inspected;
            GUI.Label(new Rect(526,122,330,22),d.displayName.ToUpperInvariant(),head);
            string body=Describe(d);
            GUI.Label(new Rect(526,144,330,146),body,text);
        }

        // The kit as it stands.
        var problems=StartingArmory.Problems(kit,capacity);var notes=StartingArmory.Notes(kit,capacity);
        Fill(new Rect(516,296,344,218),new Color(.06f,.052f,.045f));
        GUI.Label(new Rect(526,300,330,22),$"Credits left {kit.Left} of {StartingArmory.Budget}      Weight {kit.Weight:0.#} / {capacity:0.#} lb",kit.Left<0 || kit.Weight>capacity?bad:head);
        GUI.Label(new Rect(526,322,330,20),$"Free to carry after setting out: {Mathf.Max(0,capacity-kit.Weight):0.#} lb",dim);
        float sy=344;
        if(!KnowsAny)
        {
            GUI.Label(new Rect(526,sy,330,20),"Starting skill (optional):",note);sy+=20;
            var skills=StartingArmory.Skills.ToList();float sx=526;
            if(Button(new Rect(sx,sy,60,24),"None",string.IsNullOrEmpty(kit.skill))){kit.skill=null;}
            sx+=64;
            foreach(var a in skills){float w=Mathf.Min(120,10+a.displayName.Length*7.2f);if(sx+w>856){sx=526;sy+=26;}if(Button(new Rect(sx,sy,w,24),a.displayName,kit.skill==a.id))kit.skill=a.id;sx+=w+4;}
            sy+=28;
        }
        foreach(var p in problems.Take(3)){GUI.Label(new Rect(526,sy,330,34),p,bad);sy+=bad.CalcHeight(new GUIContent(p),330);}
        foreach(var nt in notes.Take(Mathf.Max(0,4-problems.Count))){if(sy>470)break;GUI.Label(new Rect(526,sy,330,34),nt,note);sy+=note.CalcHeight(new GUIContent(nt),330);}
        if(Button(new Rect(516,482,120,30),"Suggested kit"))Open(CharacterSkills.Preset);
        if(Button(new Rect(640,482,64,30),"Clear")){kit=new StartingArmory.Kit();}
        if(Button(new Rect(708,482,152,30),"Set out with this kit",problems.Count==0,problems.Count==0))
        {
            bool ok=StartingArmory.Claim(kit,bag,out said);
            say?.Invoke(ok,said);
            if(ok)kit=null;
        }
    }
    // The inspection text (section 43), computed from the gameplay calculation.
    public static string Describe(ItemDefinition d)
    {
        var s=new System.Text.StringBuilder();
        s.Append($"{d.rarity} {(d.category==ItemKind.Weapon?"Weapon":d.category==ItemKind.Armor?(d.slot==GearSlot.OffHand?"Shield":d.armorClass+" Armor"):"Supply")}");
        if(d.category==ItemKind.Weapon)
        {
            var rule=Grips.Rule(d);
            s.Append(d.paired?", a pair":rule==HandRule.TwoHanded?", two hands":rule==HandRule.Versatile?", one or two hands":", one hand").Append('\n');
            s.Append(WeaponScaling.Describe(d)).Append('\n');
            s.Append($"Speed x{d.speed:0.00}  Recovery x{d.recovery:0.00}  Reach {d.reach:0.0} m\nStamina x{d.stamina:0.00}  Posture x{d.posture:0.00}  Stagger {d.clash:0.0}\n");
        }
        else s.Append('\n');
        if(d.defense>0)s.Append($"Protection {d.defense:P0}  ");
        if(d.blockBonus>0)s.Append($"Guard +{d.blockBonus:P0}  ");
        if(d.effort>0)s.Append($"Stamina +{d.effort:P0}");
        if(d.defense>0 || d.blockBonus>0 || d.effort>0)s.Append('\n');
        // A Magic Conduit says how well it channels in each grip (section 13); worn pieces keep their flat bonus.
        if(Grips.IsConduit(d))
        {
            float one=Grips.Profile(d,false).supported?Grips.Profile(d,false).conductivity:0,two=Grips.Profile(d,true).supported?Grips.Profile(d,true).conductivity:0;
            var aff=Grips.Affinity(d);
            s.Append($"Magic Conduit ({Grips.Conduit(d)}{(aff==ConduitAffinity.Any?"":", "+aff.ToString().ToLower())})  conductivity {(one>0?$"{one:P0} one hand":"")}{(one>0 && two>0?", ":"")}{(two>0?$"{two:P0} two hands":"")}\n");
        }
        else
        {
            if(d.arcane>0)s.Append($"Arcane abilities +{d.arcane:P0}\n");
            if(d.divine>0)s.Append($"Divine abilities +{d.divine:P0}\n");
        }
        s.Append($"Weight {d.weight:0.##} lb   Durability {(d.durability>0?$"{d.durability}/{d.durability}":"unbreakable")}   Cost {d.starterCost} cr");
        if(d.needStrength>0 || d.needDexterity>0)s.Append($"\nNeeds {d.needStrength} STR {d.needDexterity} DEX");
        return s.ToString();
    }
}
