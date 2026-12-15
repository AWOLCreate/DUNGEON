using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 36 (section 158, campaign step 52): the guild forge turns Hollowdeep minerals into equipment.
//   ForgeCheck.Run   in the guild hall, on the real player
[InitializeOnLoad]
public static class ForgeCheck
{
    const string Key="ForgeCheck.mode";
    static int checks,fails;
    static IEnumerator job;
    static ForgeCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("FORGE FAIL "+what);}else Debug.Log("FORGE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetString(Key,"run");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying)return;
        try{job??=Body();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetString(Key,"");
        EditorApplication.update-=Tick;
        Debug.Log($"FORGE results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Wait(float seconds){for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end;)yield return null;}
    static void Give(Inventory bag,string mineral,int n){var d=GuildForge.Mineral(mineral);for(int i=0;i<n;i++)bag.AddItem(d.Create());}
    static int Have(Inventory bag,string mineral)=>GuildForge.Have(bag,GuildForge.Mineral(mineral));

    static IEnumerator Body()
    {
        while(!DungeonParty.Local<PlayerAttack>() || !RunManager.Instance)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        var bag=me.GetComponent<Inventory>();var combat=me.GetComponent<CombatController>();
        var kept=bag.items.ToList();int purse=bag.gold;int quota=RunManager.Instance.CurrentQuotaValue;
        bag.ClearItems();bag.AddGold(2000);

        // The forge stands in the guild hall, clear of everything solid, within reach of the floor.
        var anvil=Object.FindAnyObjectByType<ForgeAnvil>();
        var col=anvil?anvil.GetComponent<BoxCollider>():null;
        var crowd=col?Physics.OverlapBox(col.bounds.center,col.bounds.extents*.95f,anvil.transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            .Where(c=>c!=col && !c.transform.IsChildOf(anvil.transform) && c.bounds.max.y>col.bounds.min.y+.15f).Select(c=>c.name).ToList():null;
        bool grounded=anvil && Physics.Raycast(anvil.transform.position+Vector3.up*.05f,Vector3.down,out var under,.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !under.collider.transform.IsChildOf(anvil.transform) && Mathf.Abs(anvil.transform.position.y-me.transform.position.y)<.4f;
        Ok(grounded && anvil && col && crowd.Count==0 && anvil.transform.Find("Header"),$"a forge stands in the guild hall at {(anvil?anvil.transform.position.ToString("F1"):"nowhere")}, on the floor the player stands on ({grounded}), overlapping {(crowd==null?"?":crowd.Count==0?"nothing":string.Join(", ",crowd))}");

        // Every recipe is real, and every Hollowdeep mineral has a use here, so there is a reason to keep it.
        bool real=GuildForge.Recipes.All(r=>r.inputs.All(x=>GuildForge.Mineral(x.mineral)) && (r.kind==RecipeKind.Work?EnchantTuning.Live.For(r.enchant)!=null:Resources.Load<ItemDefinition>(r.product)));
        var unused=MineralDefinition.Library.Where(m=>!GuildForge.Recipes.Any(r=>r.inputs.Any(x=>x.mineral==m.id))).Select(m=>m.id).ToList();
        Ok(real && unused.Count==0 && GuildForge.Recipes.Length>=12,$"{GuildForge.Recipes.Length} recipes, all of real minerals, enchantments and items; minerals with no use: {(unused.Count==0?"none":string.Join(", ",unused))}");
        var kinds=new[]{"reinforce","embers","rime","storms","temper","deep.chest","glowstone"};
        Ok(kinds.All(k=>GuildForge.For(k)!=null),"recipes cover reinforced weapons, crystal infusions, advanced armour, the Hollowdeep set and consumables");

        // Refused without the materials, and nothing is taken.
        var sword=Resources.Load<ItemDefinition>("Loadout/Wayfarer");var plate=Resources.Load<ItemDefinition>("Loadout/Hauberk");
        bag.AddItem(sword.Create());var blade=bag.items.Last();
        Give(bag,"iron",2);int gold=bag.gold;
        bool refused=!GuildForge.Craft(bag,GuildForge.For("reinforce"),blade,out var why);
        Ok(refused && why.Contains("Iron") && Have(bag,"iron")==2 && bag.gold==gold && blade.grade==0,$"without enough materials the work is refused and nothing is taken ({why})");

        // Reinforcing a sword: the materials and gold go, the sword becomes Keen and Uncommon, and hits harder when held.
        Give(bag,"iron",1);Give(bag,"deepstone",1);
        bool done=GuildForge.Craft(bag,GuildForge.For("reinforce"),blade,out var said);
        Ok(done && Have(bag,"iron")==0 && Have(bag,"deepstone")==0 && bag.gold==gold-25 && blade.enchant=="keen" && blade.grade==(int)Rarity.Uncommon && blade.itemName.StartsWith("Keen"),
            $"Reinforce: 3 iron, 1 deepstone and 25 gold make \"{blade.itemName}\" ({said})");
        bag.Outfit(bag.items.IndexOf(blade));
        int hit=GearEffects.Strike(combat,null,100);
        Ok(hit==112,$"the reinforced sword strikes for {hit} of 100");
        // The same work twice is refused; another kind adds on and raises the tier again.
        Give(bag,"iron",3);Give(bag,"deepstone",1);
        Ok(!GuildForge.Craft(bag,GuildForge.For("reinforce"),blade,out why) && Have(bag,"iron")==3,$"the same work twice is refused ({why})");
        Give(bag,"ember",1);Give(bag,"copper",1);
        done=GuildForge.Craft(bag,GuildForge.For("embers"),blade,out said);
        Ok(done && blade.enchant=="keen,embers" && blade.grade==(int)Rarity.Rare && blade.itemName.EndsWith("of Embers"),$"Ember infusion adds on: \"{blade.itemName}\", {(Rarity)blade.grade}");
        // Weapon work on armour, and armour work on a weapon, are refused.
        bag.AddItem(plate.Create());var hauberk=bag.items.Last();
        Give(bag,"azure",2);
        Ok(!GuildForge.Craft(bag,GuildForge.For("rime"),hauberk,out why) && Have(bag,"azure")==2,$"an infusion is refused on armour ({why})");
        Give(bag,"deepstone",2);Give(bag,"iron",2);
        Ok(!GuildForge.Craft(bag,GuildForge.For("temper"),blade,out why),$"tempering is refused on a weapon ({why})");
        // Tempering armour: worn, it turns more of a blow.
        bag.Outfit(bag.items.IndexOf(hauberk));
        float guard=bag.Defense;
        done=GuildForge.Craft(bag,GuildForge.For("temper"),hauberk,out said);
        Ok(done && hauberk.enchant=="plated" && bag.Defense>guard+.05f,$"Temper: the worn hauberk now turns {bag.Defense:0.00} of a blow instead of {guard:0.00}");

        // Making a piece of the Hollowdeep set.
        Give(bag,"hollowsteel",3);Give(bag,"azure",0);Give(bag,"resonant",1);
        int before=bag.items.Count(i=>i.definition && i.definition.set=="hollowdeep");
        done=GuildForge.Craft(bag,GuildForge.For("deep.chest"),null,out said);
        var harness=bag.items.LastOrDefault(i=>i.definition && i.definition.set=="hollowdeep");
        Ok(done && harness!=null && bag.items.Count(i=>i.definition && i.definition.set=="hollowdeep")==before+1 && Have(bag,"hollowsteel")==0 && Have(bag,"azure")==0 && Have(bag,"resonant")==0,
            $"a Deepforged Harness is made from 3 hollowsteel, 2 azure and a resonant crystal ({said})");
        // One set of materials makes one thing: a second press with nothing left is refused.
        Ok(!GuildForge.Craft(bag,GuildForge.For("deep.chest"),null,out why) && bag.items.Count(i=>i.definition && i.definition.set=="hollowdeep")==before+1,$"pressing again makes nothing more ({why})");
        // A consumable.
        Give(bag,"azure",1);Give(bag,"copper",1);
        done=GuildForge.Craft(bag,GuildForge.For("glowstone"),null,out said);
        Ok(done && bag.items.Any(i=>i.definition && i.definition.id==Resources.Load<ItemDefinition>("Loadout/Glowstone").id),$"a glowstone is cut ({said})");
        // Spending minerals here never counts toward the quota.
        Ok(RunManager.Instance.CurrentQuotaValue==quota,$"the quota is untouched by crafting ({RunManager.Instance.CurrentQuotaValue})");

        // The panel opens at the anvil and lists every recipe.
        var panel=me.GetComponent<ForgePanel>()??me.gameObject.AddComponent<ForgePanel>();
        foreach(var _ in Wait(2))yield return null;
        Ok(panel.Open() && panel.IsOpen,$"the forge panel opens (can interact {combat.CanInteract})");
        foreach(var _ in Wait(.3f))yield return null;
        panel.Close();

        bag.ClearItems();foreach(var i in kept)bag.AddItem(i);
        bag.gold=purse;
    }
}
