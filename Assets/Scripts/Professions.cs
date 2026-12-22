using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Professions (Art/PhaseX/CharacterProgressionSpec.md Part IV): the systems the profession talents improve.
//   Medicine: bandages and salves, made by anyone at the guild's workbench from hides and soft parts; used with H.
//   Alchemy: draughts, tonics, philters, antidotes and blade venom; brewing needs the Brew Potion skill.
//   Salvage: a carried weapon or piece of armour broken down into iron for the forge (Metal Recovery adds more).
//   Curses: some finds from chests carry one (dull, frail, leaden); hidden until identified well. Lifted with the
//   Curse Removal skill (Faith) or by the guild's chaplain at the bench for gold.
//   Deciphering: ancient tablets from chests; the Decipher skill reads one, which teaches of a talent and makes the
//   tablet worth more (ItemLore runs the study).
// Blacksmithing itself is the guild forge (GuildForge.cs); its talents act through Saved, Precision, RepairRate and Wear.
// Every craft checks everything first, then takes the inputs and gives the output in the same frame.
public sealed class CraftRecipe
{
    public string id,name,product,branch,skill,text;public int makes=1,gold;public (string group,int count)[] inputs;
}
public static class Professions
{
    public const string Bandage="dungeon.Bandage",Salve="dungeon.Salve",Draught="dungeon.HealingDraught",Tonic="dungeon.StaminaTonic",
        Philter="dungeon.ManaPhilter",Antidote="dungeon.Antidote",Venom="dungeon.BladeVenom",Tablet="dungeon.AncientTablet",Translated="dungeon.TranslatedTablet";
    public const int ChaplainFee=60,UncurseMana=25,VenomBlows=8;
    // Ingredients by kind: any of these will do. Every dungeon gives some of each but crystal (Hollowdeep).
    public static readonly Dictionary<string,string[]> Groups=new(){
        {"hide",new[]{"hunt.Tattered","hunt.Beast","hunt.Thick","hollowdeep.burrower.hide","cathedral.eel.skin","variant.ShadowPelt"}},
        {"bone",new[]{"hunt.Crude","hunt.Hollow","hunt.Claw","hunt.Bone","hunt.Horn","mimic.fang","hollowdeep.burrower.claw","hollowdeep.deepcrawler.mandible","cathedral.relicback.claw"}},
        {"humor",new[]{"hunt.Ear","mimic.bark","mimic.tongue","hollowdeep.burrower.frill","cathedral.penitent.candle","cathedral.votive.thread","variant.CursedMarrow"}},
        {"crystal",new[]{"hollowdeep.crystal.fragment","hollowdeep.crystalback.scale","hollowdeep.azure"}}};
    public static readonly Dictionary<string,string> GroupName=new(){{"hide","hide"},{"bone","bone, fang or claw"},{"humor","soft part (ear, tongue, frill, bark, tallow or thread)"},{"crystal","crystal"}};
    static CraftRecipe R(string id,string name,string product,string branch,string skill,int makes,int gold,string text,params (string,int)[] inputs)=>
        new(){id=id,name=name,product=product,branch=branch,skill=skill,makes=makes,gold=gold,text=text,inputs=inputs};
    public static readonly CraftRecipe[] Recipes={
        R("bandage","Roll bandages",Bandage,"Medicine",null,3,0,"Three bandages from one hide. Each stops bleeding and closes 20 health.",("hide",1)),
        R("salve","Mix a salve",Salve,"Medicine",null,1,5,"Stops bleeding and poison and closes 30 health.",("hide",1),("humor",1)),
        R("draught","Brew a healing draught",Draught,"Alchemy","brew",1,5,"Restores 45 health at once.",("humor",1),("bone",1)),
        R("tonic","Brew a stamina tonic",Tonic,"Alchemy","brew",1,5,"Restores 60 stamina at once.",("bone",2)),
        R("philter","Brew a mana philter",Philter,"Alchemy","brew",1,10,"Restores 50 mana at once.",("crystal",1),("humor",1)),
        R("antidote","Brew an antidote",Antidote,"Alchemy","brew",1,5,"Cures poison.",("humor",2)),
        R("venom","Brew blade venom",Venom,"Alchemy","brew",1,10,"Coats the weapon: the next 8 blows may poison.",("humor",2),("bone",1)),
        // Traps (R51D.3): a Trapper makes jaw traps (the iron bought with the fee, springs of sinew and bone).
        R("jawtrap","Make a jaw trap",BearTrap.JawTrapItem,"Traps","trapper",1,25,"Iron jaws on a chain, to set with Shift+Z. What it catches is yours.",("bone",2),("hide",1))};
    public static readonly string[] Remedies={Bandage,Salve,Draught,Tonic,Philter,Antidote,Venom};
    static int T(string id)=>ThiefArts.Rank(id);
    static float Roll()=>ThiefArts.Roll();

    static Dictionary<string,ItemDefinition> items;
    public static ItemDefinition Item(string id)
    {
        if(items==null || items.Values.Any(v=>!v))items=Resources.LoadAll<ItemDefinition>("").Where(d=>!string.IsNullOrEmpty(d.id)).GroupBy(d=>d.id).ToDictionary(g=>g.Key,g=>g.First());
        return items.TryGetValue(id,out var d)?d:null;
    }
    static bool InGroup(LootItemData i,string group)=>i!=null && !i.equipped && i.definition && (Groups.TryGetValue(group,out var ids)?ids.Contains(i.definition.id):i.definition.id==group);
    public static int Have(Inventory bag,string group)=>bag?bag.items.Where(i=>InGroup(i,group)).Sum(i=>i.quantity):0;
    public static string Cost(CraftRecipe r)=>string.Join(", ",r.inputs.Select(x=>$"{x.count} {(GroupName.TryGetValue(x.group,out var n)?n:x.group)}"))+(r.gold>0?$", {r.gold} gold":"");
    public static bool AtGuild=>SceneManager.GetActiveScene().name=="GuildScene";
    public static string Why(Inventory bag,CraftRecipe r)
    {
        if(r==null)return "Unknown recipe";
        if(!bag)return "No pack";
        if(!AtGuild)return "The workbench is at the guild";
        if(r.skill!=null && !ThiefLedger.Has(r.skill))return "Needs the "+ThiefLedger.Get(r.skill)?.name+" skill";
        var missing=r.inputs.Where(x=>Have(bag,x.group)<x.count).Select(x=>$"{x.count-Have(bag,x.group)} more {(GroupName.TryGetValue(x.group,out var n)?n:x.group)}").ToList();
        if(missing.Count>0)return "Needs "+string.Join(", ",missing);
        if(bag.gold<r.gold)return $"Needs {r.gold} gold";
        if(!Item(r.product))return "Nothing to make";
        return null;
    }
    static void Take(Inventory bag,string group,int count)
    {
        while(count>0)
        {
            int at=bag.items.FindIndex(i=>InGroup(i,group));
            if(at<0){Debug.LogError("Workbench: ingredients went missing mid-craft");return;}
            int take=Mathf.Min(count,bag.items[at].quantity);
            bag.Remove(at,take);count-=take;
        }
    }
    public static int Made {get;private set;}
    public static bool Craft(Inventory bag,CraftRecipe r,out string message)
    {
        message=Why(bag,r);
        if(message!=null)return false;
        int count=r.makes;
        // Resourceful Brewer: sometimes a brew yields two.
        if(r.branch=="Alchemy" && T("resourceful")>0 && Roll()<T("resourceful")*.2f)count*=2;
        var made=Item(r.product).Create(count);

        if(!bag.CanAddItem(made)){message="No room in the pack";return false;}
        foreach(var (group,n) in r.inputs)Take(bag,group,n);
        if(r.gold>0)bag.SpendGold(r.gold);
        bag.AddItem(made);
        Made++;
        AudioCuePlayer.UI("Fitting",.3f);
        message=$"Made {made.itemName}{(count>1?" x"+count:"")}.";
        return true;
    }

    // Using a remedy (H). Returns false, with why, if it would do nothing.
    public static float Potency=>1+T("potent")*.15f;
    static float Treatment(Health h)=>(1+T("herbal")*.2f)*(h && h.CurrentHealth<h.maxHealth/3f?1+T("emergency")*.3f:1)*ThiefArts.Physician(h);
    public static int Coated {get;private set;}
    public static bool Use(CombatController me,Inventory bag,int index,out string message)
    {
        message="";
        if(!me || !bag || index<0 || index>=bag.items.Count){message="Nothing to use.";return false;}
        var item=bag.items[index];var id=item.definition?item.definition.id:"";
        var life=me.GetComponent<Health>();var status=StatusBearer.Of(me);
        bool hurt=life && life.CurrentHealth<life.maxHealth;
        int Heal(float amount){if(!life)return 0;int n=Mathf.Min(Mathf.RoundToInt(amount),Mathf.CeilToInt(life.maxHealth-life.CurrentHealth));if(n>0)life.RestoreHealth(n);return n;}
        bool medicine=id is Bandage or Salve;
        switch(id)
        {
            case Bandage:
                if(!hurt && !status.Has(StatusKind.Bleeding)){message="Nothing to bind.";return false;}
                status.Clear(StatusKind.Bleeding);message=$"Bandaged: {Mending.Begin(life,20*Treatment(life),MendSeconds)} health over {MendSeconds:0} s. A blow stops it.";break;
            case Salve:
                if(!hurt && !status.Has(StatusKind.Bleeding) && !status.Has(StatusKind.Poisoned)){message="Nothing to treat.";return false;}
                status.Clear(StatusKind.Bleeding);status.Clear(StatusKind.Poisoned);message=$"Salved: {Mending.Begin(life,30*Treatment(life),MendSeconds)} health over {MendSeconds:0} s. A blow stops it.";break;
            case Draught:
                if(!hurt){message="Already whole.";return false;}
                message=$"Drank a healing draught: {Heal(45*Potency*ThiefArts.Physician(life))} health.";break;
            case Tonic:
                if(me.Stamina>=me.MaxStamina){message="Not winded.";return false;}
                me.RestoreStamina(60*Potency);message="Drank a stamina tonic.";break;
            case Philter:
                if(me.Mana>=me.MaxMana){message="Mana is full.";return false;}
                me.RestoreMana(50*Potency);message="Drank a mana philter.";break;
            case Antidote:
                if(!status.Has(StatusKind.Poisoned) && !(T("antidotespec")>0 && hurt)){message="Not poisoned.";return false;}
                status.Clear(StatusKind.Poisoned);message="The poison is gone."+(T("antidotespec")>0?$" {Heal(25*Potency)} health.":"");break;
            case Venom:
                if(!me.Weapon){message="No weapon to coat.";return false;}
                Coated=VenomBlows+T("toxicologist")*4;message=$"Venom on the {me.Weapon.displayName}: {Coated} blows.";break;
            default:message="That is not a remedy.";return false;
        }
        // Efficient Treatment: a bandage or salve is sometimes not used up.
        if(!(medicine && T("efficienttreat")>0 && Roll()<T("efficienttreat")*.2f))bag.Remove(index,1);
        else message+=" (nothing used)";
        AudioCuePlayer.UI("Fitting",.2f);
        // Seen through the player's own eyes: a remedy that is drunk is brought to the mouth.
        if(id is Draught or Tonic or Philter or Antidote)FirstPersonViewModel.Of(me)?.Act("Drink");
        return true;
    }
    // Blade venom: called for each of the local player's weapon blows.
    // Balance (early campaigns, play safe): field dressings close wounds slowly, and a blow taken undoes the rest, so they
    // are used after a fight or behind a friend, not in the middle of one. Draughts stay instant and dear.
    public const float MendSeconds=6;
    public static void Venomed(Health target)
    {
        if(Coated<=0 || !target)return;
        Coated--;
        if(Roll()<.5f+T("toxicologist")*.1f)StatusBearer.Apply(target,StatusKind.Poisoned,1+T("toxicologist")*.25f);
    }
    public static void ResetCoat()=>Coated=0;

    // Salvage: an unequipped weapon or piece of armour becomes iron. Worth less than the iron bought new, so it cannot
    // be farmed for gold.
    public static int SalvageYield(LootItemData item)=>item==null || !item.definition || item.definition.category is not (ItemKind.Weapon or ItemKind.Armor)?0:
        Mathf.Max(1,Mathf.RoundToInt(item.definition.weight/3f))+T("metalrecovery");
    public static bool Salvage(Inventory bag,int index,out string message)
    {
        message="";
        if(!AtGuild){message="Salvage at the guild's workbench.";return false;}
        if(!bag || index<0 || index>=bag.items.Count){message="Nothing to salvage.";return false;}
        var item=bag.items[index];int yield=SalvageYield(item);
        var iron=GuildForge.Mineral("iron");
        if(yield<=0 || !iron){message="Only weapons and armour can be salvaged.";return false;}
        if(item.equipped){message="Take it off first.";return false;}
        string name=item.itemName;
        bag.Remove(index,1);
        bag.AddItem(iron.Create(yield));
        message=$"{name} broken down: {yield} {iron.displayName}.";
        return true;
    }

    // Blacksmithing talents, for the forge and the pack.
    public static int Saved(int count)=>count>1 && T("efficientforge")>0 && Roll()<T("efficientforge")*.15f?count-1:count;
    public static float Precision=>1+T("precisionforge")*.15f;
    public static float RepairRate(Inventory bag)=>Mine(bag)?1-T("masterrepair")*.15f:1;
    public static float Wear(Inventory bag)=>Mine(bag)?1-T("reinforced")*.15f:1;
    static bool Mine(Component c)=>c && DungeonParty.Local<Inventory>() is Inventory me && me.gameObject==c.gameObject;

    // Curses, worn: only equipped pieces weigh on the wearer, known or not.
    static IEnumerable<string> Worn(Component who)=>who && who.TryGetComponent<Inventory>(out var bag)?bag.items.Where(i=>i.equipped && !string.IsNullOrEmpty(i.curse)).Select(i=>i.curse):Enumerable.Empty<string>();
    public static float CurseDealt(Component who)=>Worn(who).Count(c=>c=="dull") is int n && n>0?Mathf.Pow(.85f,n):1;
    public static float CurseTaken(Component who)=>Worn(who).Count(c=>c=="frail") is int n && n>0?Mathf.Pow(1.15f,n):1;
    public static readonly string[] Curses={"dull","frail","leaden"};
    public static string CurseText(string c)=>c switch{"dull"=>"Dull: its wearer's blows land 15% lighter",
        "frail"=>"Frail: blows that reach its wearer land 15% harder","leaden"=>"Leaden: 4 lb heavier than it looks",_=>""};
    public static void Curse(LootItemData item,string kind)
    {
        if(item==null || string.IsNullOrEmpty(kind))return;
        item.curse=kind;item.curseKnown=false;
        if(kind=="leaden")item.weight+=4;
    }
    public static void Lift(LootItemData item)
    {
        if(item==null || string.IsNullOrEmpty(item.curse))return;
        if(item.curse=="leaden")item.weight=Mathf.Max(0,item.weight-4);
        item.curse="";item.curseKnown=false;
        item.itemName=item.itemName.Replace(" (cursed)","");
    }
    public static void Reveal(LootItemData item)
    {
        if(item==null || string.IsNullOrEmpty(item.curse) || item.curseKnown)return;
        item.curseKnown=true;
        if(!item.itemName.EndsWith(" (cursed)"))item.itemName+=" (cursed)";
    }
    public static bool Uncurse(CombatController me,Inventory bag,LootItemData item,out string message)
    {
        message="";
        if(item==null || string.IsNullOrEmpty(item.curse) || !item.curseKnown){message="No known curse on it.";return false;}
        if(!ThiefLedger.Has("uncurse")){message="Lifting a curse takes the Curse Removal skill. The guild's chaplain does it for gold.";return false;}
        if(!me || !me.SpendMana(UncurseMana)){message=$"Curse Removal needs {UncurseMana} mana.";return false;}
        Lift(item);if(bag)bag.Refresh();
        message="The curse lifts from "+item.itemName+".";
        return true;
    }
    public static bool Chaplain(Inventory bag,LootItemData item,out string message)
    {
        message="";
        if(!AtGuild){message="The chaplain is at the guild.";return false;}
        if(!bag || item==null || string.IsNullOrEmpty(item.curse) || !item.curseKnown){message="No known curse on it.";return false;}
        if(!bag.SpendGold(ChaplainFee)){message=$"The chaplain asks {ChaplainFee} gold.";return false;}
        Lift(item);bag.Refresh();
        message=$"The chaplain lifts the curse for {ChaplainFee} gold.";
        return true;
    }

    // Deciphering an ancient tablet (the study itself is ItemLore's).
    public static float DecipherChance=>Mathf.Clamp(.4f+.05f*(ThiefLedger.Attribute(CharacterStats.Attribute.Intelligence)-6)+T("scholar")*.15f,.05f,.95f);
    public static string Deciphered(Inventory bag,LootItemData tablet,float roll)
    {
        if(roll>=DecipherChance)return "The script defeats you this time. Study it again.";
        var done=Item(Translated);
        int index=bag?bag.items.IndexOf(tablet):-1;
        if(index>=0)bag.Remove(index,1);
        if(done && bag){var t=done.Create();t.value=Mathf.RoundToInt(done.value*(1+T("historian")*.25f));bag.AddItem(t);}
        int seed=Mathf.RoundToInt(roll*100000)+Time.frameCount;
        string learned=ThiefLedger.DiscoverFrom(seed,"The tablet",out var m)?" "+m:" It tells of nothing you do not know.";
        return "Deciphered: a translated tablet, worth more to the guild."+learned;
    }
}

// The guild's workbench: medicine, alchemy, salvage and the chaplain.
public sealed class Workbench : Interactable
{
    public const string Title="Guild Workbench";
    public override string Verb(PlayerAttack who)=>"Work at the bench";
    protected override void Act(PlayerAttack who)
    {
        if(!who)return;
        if(!who.TryGetComponent<WorkbenchPanel>(out var panel))panel=who.gameObject.AddComponent<WorkbenchPanel>();
        panel.Open();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook(){SceneManager.sceneLoaded-=Arrived;SceneManager.sceneLoaded+=Arrived;Ensure();RemedyBelt.Boot();}
    static void Arrived(Scene s,LoadSceneMode mode){Ensure();Professions.ResetCoat();}
    public static Workbench Ensure()
    {
        if(SceneManager.GetActiveScene().name!="GuildScene")return null;
        var found=Object.FindAnyObjectByType<Workbench>();
        if(found)return found;
        var sell=Object.FindAnyObjectByType<SellZone>();
        var anchor=sell?sell.transform.position:new Vector3(-.5f,0,4.5f);anchor.y=0;
        var spot=anchor+new Vector3(3.6f,0,3.4f);
        foreach(var offset in new[]{new Vector3(3.6f,0,3.4f),new Vector3(-3.6f,0,-3.4f),new Vector3(3.6f,0,-3.4f),new Vector3(5.5f,0,0),new Vector3(-5.5f,0,0),new Vector3(0,0,-4.5f),new Vector3(2,0,-6),new Vector3(-2,0,-6)})
        {
            var at=anchor+offset;
            if(!Physics.Raycast(at+Vector3.up*2,Vector3.down,out var ground,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || Mathf.Abs(ground.point.y-anchor.y)>.3f)continue;
            at.y=ground.point.y;
            if(!Physics.OverlapBox(at+Vector3.up*.75f,new Vector3(1.1f,.6f,.8f),Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any()){spot=at;break;}
        }
        var root=new GameObject(Title,typeof(BoxCollider));
        root.transform.SetPositionAndRotation(spot,Quaternion.identity);
        var box=root.GetComponent<BoxCollider>();box.size=new Vector3(1.6f,1f,.8f);box.center=new Vector3(0,.5f,0);
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        Material Mat(Color c,Color glow=default){var m=new Material(shader){color=c};if(glow!=default){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",glow);}return m;}
        void Part(string name,PrimitiveType shape,Vector3 at,Vector3 size,Material m)
        {
            var p=GameObject.CreatePrimitive(shape);p.name=name;ColliderStrip.Strip(p);
            p.transform.SetParent(root.transform,false);p.transform.localPosition=at;p.transform.localScale=size;
            p.GetComponent<Renderer>().sharedMaterial=m;
        }
        var oak=Mat(new Color(.34f,.23f,.14f));var glass=Mat(new Color(.4f,.75f,.5f),new Color(.2f,.6f,.3f));var cloth=Mat(new Color(.8f,.76f,.66f));var brass=Mat(new Color(.7f,.55f,.3f));
        Part("Top",PrimitiveType.Cube,new Vector3(0,.8f,0),new Vector3(1.5f,.08f,.7f),oak);
        foreach(var x in new[]{-.65f,.65f})foreach(var z in new[]{-.28f,.28f})Part("Leg",PrimitiveType.Cube,new Vector3(x,.38f,z),new Vector3(.08f,.76f,.08f),oak);
        Part("Flask",PrimitiveType.Sphere,new Vector3(-.45f,.95f,0),new Vector3(.2f,.2f,.2f),glass);
        Part("Neck",PrimitiveType.Cylinder,new Vector3(-.45f,1.1f,0),new Vector3(.06f,.08f,.06f),glass);
        Part("Mortar",PrimitiveType.Cylinder,new Vector3(.05f,.89f,.1f),new Vector3(.2f,.06f,.2f),brass);
        Part("Rolls",PrimitiveType.Cylinder,new Vector3(.45f,.9f,-.05f),new Vector3(.12f,.12f,.12f),cloth);
        var light=new GameObject("Bench glow").AddComponent<Light>();
        light.transform.SetParent(root.transform,false);light.transform.localPosition=new Vector3(-.45f,1.3f,0);
        light.type=LightType.Point;light.range=3;light.intensity=.8f;light.color=new Color(.5f,1,.6f);light.shadows=LightShadows.None;
        var label=new GameObject("Header").AddComponent<TextMesh>();
        label.transform.SetParent(root.transform,false);label.transform.localPosition=new Vector3(0,1.5f,0);
        label.text=Title;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.fontSize=40;label.characterSize=.05f;label.color=new Color(.85f,.95f,.85f);label.fontStyle=FontStyle.Bold;
        var bench=root.AddComponent<Workbench>();bench.title=Title;bench.range=3.2f;bench.holdSeconds=.25f;
        return bench;
    }
}

public sealed class WorkbenchPanel : MonoBehaviour
{
    bool open,savedVisible;CursorLockMode savedLock;
    CombatController combat;Inventory bag;string notice="";Vector2 scroll;int tab;
    static readonly string[] Tabs={"Medicine","Alchemy","Salvage","Chaplain"};
    public bool IsOpen=>open;
    void Awake(){combat=GetComponent<CombatController>();bag=GetComponent<Inventory>();}
    void OnDisable()=>Close();
    public bool Open()
    {
        if(open)return true;
        if(!combat || combat.MenuOpen || !combat.TryOpenMenu())return false;
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        open=true;combat.MenuOpen=true;notice="";
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        AudioCuePlayer.UI("PackOpen");
        return true;
    }
    public void Close()
    {
        if(!open)return;
        open=false;if(combat)combat.MenuOpen=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        AudioCuePlayer.UI("PackClose");
    }
    void Update(){if(open && (GameKeys.Down(KeyCode.Escape) || !Professions.AtGuild))Close();}
    void OnGUI()
    {
        if(!open || !bag)return;
        var r=new Rect((Screen.width-780)/2,(Screen.height-560)/2,780,560);
        GUI.Box(r,"");GUI.Box(r,"");
        GUILayout.BeginArea(new Rect(r.x+16,r.y+12,r.width-32,r.height-24));
        GUILayout.BeginHorizontal();
        GUILayout.Label($"<size=20><b>{Workbench.Title}</b></size>");GUILayout.FlexibleSpace();GUILayout.Label($"{bag.gold} gold");
        GUILayout.EndHorizontal();
        tab=GUILayout.Toolbar(tab,Tabs);
        scroll=GUILayout.BeginScrollView(scroll);
        if(tab<2)
        {
            GUILayout.Label(tab==0?"Anyone can make these. Use a remedy in the field with H (Shift+H picks which).":"Brewing needs the Brew Potion skill (Talents, U).");
            foreach(var rec in Professions.Recipes.Where(x=>x.branch==Tabs[tab]))
            {
                string why=Professions.Why(bag,rec);
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label($"<b>{rec.name}</b>  {rec.text}\n<i>{Professions.Cost(rec)}</i>{(why!=null?"   ("+why+")":"")}");
                GUI.enabled=why==null;
                if(GUILayout.Button("Make",GUILayout.Width(90)))Professions.Craft(bag,rec,out notice);
                GUI.enabled=true;
                GUILayout.EndHorizontal();
            }
        }
        else if(tab==2)
        {
            GUILayout.Label("Break a weapon or piece of armour you are not wearing down into iron for the forge.");
            for(int i=0;i<bag.items.Count;i++)
            {
                var it=bag.items[i];int yield=Professions.SalvageYield(it);
                if(yield<=0 || it.equipped)continue;
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label($"<b>{it.itemName}</b>   gives {yield} iron");
                if(GUILayout.Button("Salvage",GUILayout.Width(90))){Professions.Salvage(bag,i,out notice);break;}
                GUILayout.EndHorizontal();
            }
        }
        else
        {
            GUILayout.Label($"The guild's chaplain lifts a known curse for {Professions.ChaplainFee} gold. A curse you have not found yet stays hidden: identify the piece well first.");
            foreach(var it in bag.items.Where(i=>!string.IsNullOrEmpty(i.curse) && i.curseKnown).ToList())
            {
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label($"<b>{it.itemName}</b>   {Professions.CurseText(it.curse)}");
                GUI.enabled=bag.gold>=Professions.ChaplainFee;
                if(GUILayout.Button("Lift it",GUILayout.Width(90)))Professions.Chaplain(bag,it,out notice);
                GUI.enabled=true;
                GUILayout.EndHorizontal();
            }
        }
        GUILayout.EndScrollView();
        GUILayout.Label(notice);
        if(GUILayout.Button("Close   [Esc]"))Close();
        GUILayout.EndArea();
    }
}

// H uses the chosen remedy from the pack; Shift+H chooses the next one carried. Shown small, bottom right, while any is carried.
public sealed class RemedyBelt : MonoBehaviour
{
    static RemedyBelt live;
    public static int Choice {get;private set;}
    public static string Said {get;private set;}="";
    float saidAt;
    public static void Boot(){if(live)return;var go=new GameObject("RemedyBelt");DontDestroyOnLoad(go);live=go.AddComponent<RemedyBelt>();}
    public static List<string> Carried(Inventory bag)=>bag?Professions.Remedies.Where(id=>bag.items.Any(i=>i.definition && i.definition.id==id)).ToList():new();
    void Update()
    {
        if(DungeonParty.Menu)return;
        var me=DungeonParty.Local<CombatController>();var bag=me?me.GetComponent<Inventory>():null;
        if(!me || !bag || me.MenuOpen || !GameKeys.Down(KeyCode.H))return;
        var carried=Carried(bag);
        if(carried.Count==0){Tell(me,"No remedies in the pack.");return;}
        if(GameKeys.Held(KeyCode.LeftShift) || GameKeys.Held(KeyCode.RightShift)){Choice=(Choice+1)%carried.Count;Tell(me,"Remedy: "+Professions.Item(carried[Choice])?.displayName);return;}
        Choice%=carried.Count;
        // Section 31: a bandage or salve is a short deliberate action (BandageAction uses it on completion); the rest are instant.
        if(BandageAction.Deliberate(carried[Choice])){BandageAction.Of(me).Begin(carried[Choice],out var why);Tell(me,why);return;}
        int at=bag.items.FindIndex(i=>i.definition && i.definition.id==carried[Choice]);
        Professions.Use(me,bag,at,out var message);
        Tell(me,message);
    }
    void Tell(CombatController me,string text){Said=text;saidAt=Time.time;me.Announce(text);}
    void OnGUI()
    {
        var bag=DungeonParty.Local<Inventory>();
        var carried=Carried(bag);
        if(bag && bag.TryGetComponent<InventoryPanel>(out var pack) && pack.IsOpen)return;
        if(carried.Count==0 || SettingsMenu.Live && SettingsMenu.Live.Open)return;
        var id=carried[Choice%carried.Count];
        int n=bag.items.Where(i=>i.definition && i.definition.id==id).Sum(i=>i.quantity);
        string coat=Professions.Coated>0?$"   venom {Professions.Coated}":"";
        var r=new Rect(Screen.width-300,Screen.height-120,280,26);
        GUI.Box(r,"");
        GUI.Label(new Rect(r.x+8,r.y+3,r.width-12,22),$"H  {Professions.Item(id)?.displayName} x{n}{coat}");
    }
}

// A wound closing over time (bandages, salves). Stopped by the next blow taken; a new dressing replaces the old.
public sealed class Mending : MonoBehaviour
{
    Health life;float left,perSecond;
    public static bool Active(Health h)=>h && h.TryGetComponent<Mending>(out var m) && m.enabled && m.left>0;
    // Returns the health it will close (at most what is missing).
    public static int Begin(Health h,float amount,float seconds)
    {
        if(!h)return 0;
        int total=Mathf.Min(Mathf.RoundToInt(amount),Mathf.CeilToInt(h.maxHealth-h.CurrentHealth));
        if(total<=0)return 0;
        var m=h.GetComponent<Mending>();
        if(!m)m=h.gameObject.AddComponent<Mending>();
        if(m.life!=h){if(m.life)m.life.DamageTaken-=m.Hit;m.life=h;h.DamageTaken+=m.Hit;}
        // A second dressing adds to what the first has still to close (never past what is missing).
        float still=m.enabled && m.left>0?m.left:0;
        int added=Mathf.Max(0,Mathf.Min(total,Mathf.CeilToInt(h.maxHealth-h.CurrentHealth-still)));
        m.left=still+added;m.perSecond=m.left/Mathf.Max(.5f,seconds);if(still<=0)m.owed=0;m.enabled=true;
        return added;
    }
    float owed;
    void Hit(int amount){if(amount>0 && left>0){left=0;enabled=false;}}
    void Update()
    {
        if(!life || life.IsDead || left<=0){enabled=false;return;}
        owed+=perSecond*Time.deltaTime;
        int n=Mathf.Min(Mathf.FloorToInt(owed),Mathf.CeilToInt(left));
        if(n<=0)return;
        owed-=n;left-=n;
        life.RestoreHealth(n);
        if(life.CurrentHealth>=life.maxHealth)left=0;
    }
    void OnDestroy(){if(life)life.DamageTaken-=Hit;}
}
