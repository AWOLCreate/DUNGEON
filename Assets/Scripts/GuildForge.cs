using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Phase X milestone 36 (spec section 158, campaign step 52): the guild forge. Hollowdeep minerals had no use but
// their sale price; here they become reinforced and infused weapons, tempered armour, the Hollowdeep set (crystal
// catalysts) and a few consumables. A recipe is a table entry. Every craft is one transaction: everything is checked
// first (place, inputs, gold, room, what the item can still take), then the inputs and gold go and the output comes in
// the same frame, so nothing can be made twice from one set of materials. Minerals spent here never reach the quota.
public enum RecipeKind { Work, Make }
[System.Serializable]
public class ForgeRecipe
{
    public string id,name,text;
    public RecipeKind kind;
    // Work: the enchantment it adds to a carried weapon (weapon) or piece of armour (!weapon).
    public string enchant;public bool weapon;
    // Make: the item it makes, by Resources path.
    public string product;
    // Mineral id (MineralDefinition.id, e.g. "iron") and how many, plus gold.
    public (string mineral,int count)[] inputs;
    public int gold;
}

public static class GuildForge
{
    static ForgeRecipe W(string id,string name,string enchant,bool weapon,int gold,string text,params (string,int)[] inputs)=>
        new(){id=id,name=name,kind=RecipeKind.Work,enchant=enchant,weapon=weapon,gold=gold,inputs=inputs,text=text};
    static ForgeRecipe M(string id,string name,string product,int gold,string text,params (string,int)[] inputs)=>
        new(){id=id,name=name,kind=RecipeKind.Make,product=product,gold=gold,inputs=inputs,text=text};
    public static readonly ForgeRecipe[] Recipes=
    {
        // Reinforced weapons and equipment upgrades.
        W("reinforce","Reinforce a weapon","keen",true,25,"Iron folded into the edge: strikes do 12% more damage.",("iron",3),("deepstone",1)),
        W("weight","Weight a weapon","crushing",true,25,"A deepstone core: strikes press posture harder.",("deepstone",2),("iron",1)),
        W("silver","Silver the edge","houndsbane",true,20,"Silver inlay that bites the uncanny: 30% more damage to hounds.",("silver",2)),
        // Crystal-infused equipment.
        W("embers","Ember infusion","embers",true,30,"Emberstone set in the steel: wounds may burn.",("ember",1),("copper",1)),
        W("rime","Rime infusion","rime",true,30,"Azure crystal in the fuller: wounds may frostbite.",("azure",2)),
        W("storms","Storm infusion","storms",true,40,"A resonant crystal at the guard: wounds may shock.",("resonant",1),("copper",1)),
        // Advanced armour.
        W("temper","Temper armour","plated",false,30,"Deepstone plates riveted over the piece: it turns more of a blow.",("deepstone",2),("iron",2)),
        W("line","Hollowsteel lining","porter",false,30,"Light hollowsteel straps: carry more.",("hollowsteel",1),("copper",1)),
        W("ward.fire","Ember lining","ward.fire",false,30,"Emberstone under the plates drinks the heat: resists fire.",("ember",1),("copper",1)),
        W("ward.frost","Azure lining","ward.frost",false,30,"Azure crystal at the seams: resists frost.",("azure",2)),
        W("ward.lightning","Grounding wire","ward.lightning",false,30,"Copper run down to the heel: resists lightning.",("copper",2)),
        W("ward.magic","Null studs","ward.magic",false,40,"Resonant crystal set in deepstone: resists magic.",("resonant",1),("deepstone",1)),
        // The Hollowdeep set: crystal catalysts on mine-forged iron.
        M("deep.head","Forge a Deepforged Cap","Loadout/Sets/HollowdeepHead",40,"Hollowdeep set: helm.",("hollowsteel",2),("azure",1)),
        M("deep.chest","Forge a Deepforged Harness","Loadout/Sets/HollowdeepChest",80,"Hollowdeep set: chest, with its catalyst.",("hollowsteel",3),("azure",2),("resonant",1)),
        M("deep.hands","Forge Deepforged Gloves","Loadout/Sets/HollowdeepHands",30,"Hollowdeep set: gloves.",("hollowsteel",1),("azure",1),("copper",1)),
        M("deep.feet","Forge Deepforged Boots","Loadout/Sets/HollowdeepFeet",30,"Hollowdeep set: boots.",("hollowsteel",2),("deepstone",1)),
        // The Tidewarden's harness, from what the Drowned Cathedral gives up.
        M("tide.head","Cast a Tidewarden Helm","Loadout/Sets/TidewardenHead",50,"Tidewarden set: helm.",("bronze",1),("roseglass",2)),
        M("tide.chest","Cast a Tidewarden Cuirass","Loadout/Sets/TidewardenChest",100,"Tidewarden set: chest, with its pearl.",("bronze",3),("roseglass",1),("pearl",1)),
        M("tide.hands","Cast Tidewarden Gauntlets","Loadout/Sets/TidewardenHands",40,"Tidewarden set: gauntlets.",("bronze",1),("roseglass",1)),
        M("tide.feet","Cast Tidewarden Sabatons","Loadout/Sets/TidewardenFeet",40,"Tidewarden set: boots.",("bronze",2)),
        W("knell","Bell-bronze guard","answering",true,40,"Drowned bronze at the hilt: strikes press posture harder after a perfect guard.",("bronze",1),("roseglass",1)),
        W("tideglass","Rose glass inlay","beacon",false,30,"A drowned window's glass over the heart: it lights when you are badly hurt.",("roseglass",2)),
        // Consumables.
        M("glowstone","Cut a glowstone","Loadout/Glowstone",5,"A crystal lamp that needs no oil.",("azure",1),("copper",1)),
        M("passage","Wake a Passage Stone","Loadout/PassageStone",60,"Ancient alloy tuned with a resonant crystal: a way home.",("resonant",1),("alloy",1),("gold",1)),
    };
    public static ForgeRecipe For(string id)=>System.Array.Find(Recipes,r=>r.id==id);
    public static int Crafted {get;private set;}
    static Dictionary<string,ItemDefinition> minerals;
    public static ItemDefinition Mineral(string id)
    {
        if(minerals==null)
        {
            minerals=MineralDefinition.Library.Where(m=>m.item).ToDictionary(m=>m.id,m=>m.item);
            // And what the cathedral gives up in their place.
            foreach(var (key,item) in new[]{("bronze","BellBronze"),("roseglass","RoseGlass"),("pearl","BlackPearl")})
                if(!minerals.ContainsKey(key) && Resources.Load<ItemDefinition>("World/Cathedral/Creatures/"+item) is ItemDefinition d0)minerals[key]=d0;
        }
        return minerals.TryGetValue(id,out var d)?d:null;
    }
    public static int Have(Inventory bag,ItemDefinition d)=>!bag || !d?0:bag.items.Where(i=>i.definition==d && !i.equipped).Sum(i=>i.quantity);
    public static string Cost(ForgeRecipe r)=>string.Join(", ",r.inputs.Select(x=>$"{x.count} {Mineral(x.mineral)?.displayName??x.mineral}"))+(r.gold>0?$", {r.gold} gold":"");
    // Whether this carried item can be worked by the recipe (and why not).
    public static string Unfit(ForgeRecipe r,LootItemData item)
    {
        if(r.kind!=RecipeKind.Work)return null;
        var d=item?.definition;
        if(!d || !GearForge.Takes(d))return "Choose a weapon or piece of armour";
        if(r.weapon!=(d.category==ItemKind.Weapon))return r.weapon?"Only a weapon takes this":"Only armour takes this";
        var e=EnchantTuning.Live.For(r.enchant);
        if(e==null || (r.weapon?!e.weapon:!e.armour))return "Unknown work";
        if(d.weapon==WeaponClass.Bow && e.kind==EnchantKind.Elemental)return "A bow's stave carries no infusion";
        if(item.grade>=(int)Rarity.Legendary)return "It can take no more work";
        var on=EnchantTuning.On(item).ToList();
        if(on.Any(x=>x.kind==e.kind))return "It already has that kind of work";
        return null;
    }
    public static string Why(Inventory bag,ForgeRecipe r,LootItemData item)
    {
        if(r==null)return "Unknown recipe";
        if(!bag)return "No pack";
        if(SceneManager.GetActiveScene().name!="GuildScene")return "The forge is at the guild";
        if(DungeonParty.Guest)return "The host's forge";
        var missing=r.inputs.Where(x=>Have(bag,Mineral(x.mineral))<x.count).Select(x=>$"{x.count-Have(bag,Mineral(x.mineral))} more {Mineral(x.mineral)?.displayName??x.mineral}").ToList();
        if(missing.Count>0)return "Needs "+string.Join(", ",missing);
        if(bag.gold<r.gold)return $"Needs {r.gold} gold";
        if(r.kind==RecipeKind.Work)return Unfit(r,item);
        var made=Resources.Load<ItemDefinition>(r.product);
        if(!made)return "Nothing to make";
        return null;
    }
    // Takes the inputs and gold and gives the output, all or nothing.
    public static bool Craft(Inventory bag,ForgeRecipe r,LootItemData item,out string message)
    {
        message=Why(bag,r,item);
        if(message!=null)return false;
        ItemDefinition made=null;LootItemData fresh=null;
        if(r.kind==RecipeKind.Make)
        {
            made=Resources.Load<ItemDefinition>(r.product);fresh=made.Create();
            // Room is judged as it will be once the materials have gone.
            float freed=r.inputs.Sum(x=>Mineral(x.mineral).weight*x.count);
            if(bag.currentWeight-freed+fresh.TotalWeight>bag.MaxWeight){message="Too heavy to carry";return false;}
        }
        // Work first, so that taking the inputs (which refreshes the pack) also counts what the item now does.
        if(r.kind==RecipeKind.Work)
        {
            var e=EnchantTuning.Live.For(r.enchant);
            var all=EnchantTuning.On(item).Append(e).ToList();
            var d=item.definition;
            item.enchant=string.Join(",",all.Select(x=>x.id));
            // One tier per piece of work, from Uncommon.
            item.grade=Mathf.Max(item.grade+1,(int)Rarity.Uncommon);
            var first=all.FirstOrDefault(x=>x.prefix);var last=all.FirstOrDefault(x=>!x.prefix);
            item.itemName=(first!=null?first.name+" ":"")+d.displayName+(last!=null?" "+last.name:"");
            item.value=Mathf.RoundToInt(d.value*EnchantTuning.Live.Tier((Rarity)item.grade).value*Professions.Precision);
            item.weight=d.weight+all.Sum(x=>x.weight);
            message=$"{item.itemName}: {e.description}";
        }
        // The inputs (all checked above, so this cannot stop half way).
        foreach(var (mineral,count) in r.inputs)
        {
            var d=Mineral(mineral);int left=Professions.Saved(count);   // Efficient Forging may spare one
            while(left>0)
            {
                int at=bag.items.FindIndex(i=>i.definition==d && !i.equipped);
                if(at<0){Debug.LogError("Forge: materials went missing mid-craft");break;}
                int take=Mathf.Min(left,bag.items[at].quantity);
                bag.Remove(at,take);left-=take;
            }
        }
        if(r.gold>0)bag.SpendGold(r.gold);
        if(r.kind==RecipeKind.Make)
        {
            bag.AddItem(fresh);
            message=$"Made: {made.displayName}.";
        }
        Crafted++;
        AudioCuePlayer.UI("Fitting",.34f);FxWorks.Forged(bag);
        Debug.Log($"Forge: {r.name} ({Cost(r)}). {message}");
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded-=Arrived;SceneManager.sceneLoaded+=Arrived;
        ForgeAnvil.Ensure();
    }
    static void Arrived(Scene s,LoadSceneMode mode)=>ForgeAnvil.Ensure();
}

public sealed class ForgeAnvil : Interactable
{
    public const string Title="Guild Forge";
    public override string Verb(PlayerAttack who)=>"Work at the forge";
    protected override void Act(PlayerAttack who)
    {
        if(!who)return;
        if(!who.TryGetComponent<ForgePanel>(out var panel))panel=who.gameObject.AddComponent<ForgePanel>();
        panel.Open();
    }
    public static ForgeAnvil Ensure()
    {
        if(SceneManager.GetActiveScene().name!="GuildScene")return null;
        var found=Object.FindAnyObjectByType<ForgeAnvil>();
        if(found)return found;
        var sell=Object.FindAnyObjectByType<SellZone>();
        var anchor=sell?sell.transform.position:new Vector3(-.5f,0,4.5f);anchor.y=0;
        // The first open patch of floor near the counter: nothing solid stands in a hearth-sized box there.
        var spot=anchor+new Vector3(-3.6f,0,3.4f);
        foreach(var offset in new[]{new Vector3(-3.6f,0,3.4f),new Vector3(-3.6f,0,-3.4f),new Vector3(3.6f,0,-3.4f),new Vector3(-5.5f,0,0),new Vector3(5.5f,0,0),new Vector3(0,0,-4.5f),new Vector3(-2,0,5.5f),new Vector3(2,0,-5.5f)})
        {
            var at=anchor+offset;
            bool floor=Physics.Raycast(at+Vector3.up*2,Vector3.down,out var ground,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            // The hall floor itself, not the top of a table or a rack.
            if(!floor || Mathf.Abs(ground.point.y-anchor.y)>.3f)continue;
            at.y=ground.point.y;
            bool clear=!Physics.OverlapBox(at+Vector3.up*.75f,new Vector3(1.1f,.6f,.8f),Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any();
            if(clear){spot=at;break;}
        }
        var root=new GameObject(Title,typeof(BoxCollider));
        root.transform.SetPositionAndRotation(spot,Quaternion.identity);
        var box=root.GetComponent<BoxCollider>();box.size=new Vector3(1.6f,1.1f,.9f);box.center=new Vector3(0,.55f,0);
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        Material Mat(Color c,float metal=0,Color glow=default)
        {
            var m=new Material(shader){color=c};m.SetFloat("_Metallic",metal);
            if(glow!=default){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",glow);}
            return m;
        }
        void Part(string name,PrimitiveType shape,Vector3 at,Vector3 size,Material m)
        {
            var p=GameObject.CreatePrimitive(shape);
            p.name=name;ColliderStrip.Strip(p);
            p.transform.SetParent(root.transform,false);p.transform.localPosition=at;p.transform.localScale=size;
            p.GetComponent<Renderer>().sharedMaterial=m;
        }
        var stone=Mat(new Color(.28f,.27f,.26f));var iron=Mat(new Color(.2f,.2f,.22f),.8f);var coal=Mat(new Color(.08f,.06f,.05f),0,new Color(1.6f,.5f,.1f));
        var oak=Mat(new Color(.3f,.2f,.12f));
        Part("Hearth",PrimitiveType.Cube,new Vector3(-.45f,.35f,0),new Vector3(.6f,.7f,.8f),stone);
        Part("Coals",PrimitiveType.Cube,new Vector3(-.45f,.72f,0),new Vector3(.46f,.06f,.6f),coal);
        Part("Stump",PrimitiveType.Cylinder,new Vector3(.45f,.25f,0),new Vector3(.4f,.25f,.4f),oak);
        Part("Anvil",PrimitiveType.Cube,new Vector3(.45f,.62f,0),new Vector3(.5f,.16f,.2f),iron);
        Part("Horn",PrimitiveType.Cube,new Vector3(.76f,.64f,0),new Vector3(.14f,.08f,.12f),iron);
        var light=new GameObject("Forge glow").AddComponent<Light>();
        light.transform.SetParent(root.transform,false);light.transform.localPosition=new Vector3(-.45f,1.1f,0);
        light.type=LightType.Point;light.range=4;light.intensity=1.2f;light.color=new Color(1,.55f,.25f);light.shadows=LightShadows.None;
        var label=new GameObject("Header").AddComponent<TextMesh>();
        label.transform.SetParent(root.transform,false);label.transform.localPosition=new Vector3(0,1.5f,0);
        label.text=Title;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.fontSize=40;label.characterSize=.05f;label.color=new Color(.95f,.9f,.8f);label.fontStyle=FontStyle.Bold;
        var anvil=root.AddComponent<ForgeAnvil>();anvil.title=Title;anvil.range=3.2f;anvil.holdSeconds=.25f;
        return anvil;
    }
}

public sealed class ForgePanel : MonoBehaviour
{
    bool open,savedVisible;CursorLockMode savedLock;
    CombatController combat;Inventory bag;string notice="";Vector2 scroll;LootItemData chosen;
    public bool IsOpen=>open;
    void Awake(){combat=GetComponent<CombatController>();bag=GetComponent<Inventory>();}
    void OnDisable()=>Close();
    public bool Open()
    {
        if(open)return true;
        if(!combat || combat.MenuOpen || !combat.TryOpenMenu())return false;
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        open=true;combat.MenuOpen=true;notice="";chosen=null;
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
    void Update(){if(open && (GameKeys.Down(KeyCode.Escape) || SceneManager.GetActiveScene().name!="GuildScene"))Close();}
    void OnGUI()
    {
        if(!open || !bag)return;
        var r=new Rect((Screen.width-760)/2,(Screen.height-560)/2,760,560);
        using var sheet=new GuildSheet.Scale(r.width,r.height,GameSettings.Scale);
        GuildSheet.Header(r,ForgeAnvil.Title,$"{bag.gold} gold");
        GUILayout.BeginArea(new Rect(r.x+18,r.y+50,r.width-36,r.height-62));
        GUILayout.Label("Hollowdeep minerals and the cathedral's bronze, glass and pearl are worth more here than at the counter. Work adds to a carried weapon or piece of armour.");
        // The item work is done on.
        var gear=bag.items.Where(i=>GearForge.Takes(i.definition)).ToList();
        GUILayout.BeginHorizontal();
        GUILayout.Label("Work on",GUILayout.Width(70));
        int index=gear.IndexOf(chosen);
        GUI.enabled=gear.Count>0;
        if(GUILayout.Button("Previous",GUILayout.Width(94)))index=index<=0?gear.Count-1:index-1;
        GUILayout.Label(index<0?(gear.Count>0?"Choose an item":"No gear available"):gear[index].itemName);
        GUILayout.FlexibleSpace();
        GUILayout.Label($"{index+1} / {gear.Count}",GUILayout.Width(64));
        if(GUILayout.Button("Next",GUILayout.Width(94)) && gear.Count>0)index=(index+1)%gear.Count;
        GUI.enabled=true;
        chosen=index>=0?gear[index]:null;
        GUILayout.EndHorizontal();
        var item=chosen;
        scroll=GUILayout.BeginScrollView(scroll);
        foreach(var rec in GuildForge.Recipes)
        {
            string why=GuildForge.Why(bag,rec,item);
            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label($"<b>{rec.name}</b>  {rec.text}\n<i>{GuildForge.Cost(rec)}</i>{(why!=null?"   ("+why+")":"")}");
            GUI.enabled=why==null;
            if(GUILayout.Button(rec.kind==RecipeKind.Work?"Work":"Make",GUILayout.Width(90)))GuildForge.Craft(bag,rec,item,out notice);
            GUI.enabled=true;
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        GUILayout.Label(notice);
        if(GUILayout.Button("Close   [Esc]"))Close();
        GUILayout.EndArea();
    }
}
