using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Skills & Magic suite. Rules run in edit mode; casting runs in Play Mode in the combat lab.
// Uses its own PlayerPrefs key, so the real character is never touched.
//   Unity -batchmode -executeMethod SkillsCheck.Rules     (edit mode)
//   Unity -batchmode -executeMethod SkillsCheck.Casting   (Play Mode)
[InitializeOnLoad]
public static partial class SkillsCheck
{
    const string Key="Skills.batch", Store="Dungeon.Character.Skills.Test";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static SkillsCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"SK PASS ":"SK FAIL ")+label);}
    static void Finish()
    {
        Debug.Log($"SK results {count} checks, {errors} failures");
        CharacterSkills.ResetCharacter();
        CharacterSkills.StorageKey="Dungeon.Character.Skills";
        AbilityCaster.AnyScene=false;
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }

    public static void Rules()
    {
        count=errors=0;
        bool armory=StartingArmory.Enabled;StartingArmory.Enabled=false; // the rule checks cover presets that teach (the Armory has its own checks)
        try{RuleChecks();}
        catch(Exception e){Debug.LogException(e);errors++;}
        finally{StartingArmory.Enabled=armory;}
        Finish();
    }
    static void RuleChecks()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        var all=AbilityLibrary.All;
        Ok(all.Count==57,$"library holds 57 abilities, the first twenty, thirty of Phase X, six of Earth and Wind and Arcane Halo ({all.Count})");
        var poseless=all.Where(a=>!string.IsNullOrEmpty(a.pose) && !DungeonGait.HasPose(a.pose)).Select(a=>a.id+" ("+a.pose+")").ToList();
        Ok(poseless.Count==0,"every ability that names a body pose names one the animation banks hold"+(poseless.Count>0?": missing "+string.Join(", ",poseless):""));
        Ok(all.Select(a=>a.id).Distinct().Count()==all.Count,"ability ids are unique");
        var firstTwenty=all.Take(20).ToList();
        Ok(firstTwenty.Count(a=>a.category==AbilityCategory.Martial)==6 && firstTwenty.Count(a=>a.category==AbilityCategory.Arcane)==7 && firstTwenty.Count(a=>a.category==AbilityCategory.Divine)==7,"the first twenty: six martial, seven arcane, seven divine");
        Ok(all.All(a=>a.cost>0 && a.cooldown>0 && !string.IsNullOrEmpty(a.description)),"every ability has a cost, cooldown and description");
        Ok(all.Where(a=>a.category==AbilityCategory.Martial).All(a=>a.resource==AbilityResource.Stamina),"martial abilities cost stamina");
        Ok(all.Where(a=>a.category!=AbilityCategory.Martial).All(a=>a.resource==AbilityResource.Mana),"arcane and divine abilities cost mana");
        foreach(StartingPreset p in new[]{StartingPreset.Knight,StartingPreset.Mage,StartingPreset.Priest})
            Ok(AbilityLibrary.Get(AbilityLibrary.StartingAbility(p))!=null,$"{p} has a starting ability");
        Ok(AbilityLibrary.All.All(a=>a.unavailable==null) && AbilityLibrary.Get("resurrection").castTime>=2 && AbilityLibrary.Get("resurrection").cooldown>=120,"all 20 abilities are available; Resurrection is a long cast on a long cooldown");

        Ok(CharacterSkills.Preset==StartingPreset.None && !CharacterSkills.Knows("arcane_bolt"),"a new character has no preset and no abilities");
        Ok(CharacterSkills.Name=="Delver" && !CharacterSkills.Named && !CharacterSkills.Rename(" x ",out _) && CharacterSkills.Rename("  Ser <Aldric> the-Bold of Kista!! ",out var named) && CharacterSkills.Name=="Ser Aldric the-Bol" && CharacterSkills.Named,$"a character can be named; the name is cleaned and limited to {CharacterSkills.NameLimit} letters ({CharacterSkills.Name})");
        CharacterSkills.StorageKey=Store;
        Ok(CharacterSkills.Name=="Ser Aldric the-Bol","the name is kept with the character");
        Ok(CharacterSkills.Learn("resurrection",out _) && CharacterSkills.Knows("resurrection"),"Resurrection can be learned");
        CharacterSkills.ResetCharacter();
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Mage,null,out var m) && CharacterSkills.Knows("arcane_bolt") && CharacterSkills.Slot(0)=="arcane_bolt",$"Mage starts with Arcane Bolt in slot 1 ({m})");
        Ok(!CharacterSkills.ChoosePreset(StartingPreset.Knight,null,out _) && CharacterSkills.Preset==StartingPreset.Mage && !CharacterSkills.Knows("shield_bash"),"a second preset choice is refused");
        // A Mage can become a hybrid: martial and divine abilities are open to every preset.
        Ok(CharacterSkills.Learn("shield_bash",out _) && CharacterSkills.Learn("healing_light",out _) && CharacterSkills.Learn("gravity_well",out _),"a Mage learns Shield Bash, Healing Light and Gravity Well");
        Ok(CharacterSkills.Slot(1)=="shield_bash" && CharacterSkills.Slot(2)=="healing_light" && CharacterSkills.Slot(3)=="gravity_well","newly learned abilities fill empty slots");
        Ok(!CharacterSkills.Learn("shield_bash",out _),"the same ability cannot be learned twice");
        Ok(CharacterSkills.Equip(0,"healing_light",out _) && CharacterSkills.Slot(0)=="healing_light" && CharacterSkills.Slot(2)=="arcane_bolt","equipping a slotted ability swaps the two slots");
        Ok(!CharacterSkills.Equip(0,"fireball",out _),"an unlearned ability cannot be equipped");
        Ok(CharacterSkills.Equip(3,null,out _) && CharacterSkills.Slot(3)==null && CharacterSkills.Knows("gravity_well"),"emptying a slot keeps the ability learned");
        var bag=new GameObject("Purse").AddComponent<Inventory>();
        bag.gold=1000;
        Ok(!CharacterSkills.Purchase("fireball",bag,out var why) && bag.gold==1000,$"abilities are not sold outside the guild ({why})");
        Object.DestroyImmediate(bag.gameObject);
        // Learned abilities survive reloading the record.
        CharacterSkills.StorageKey=Store;
        Ok(CharacterSkills.Preset==StartingPreset.Mage && CharacterSkills.Knows("gravity_well") && CharacterSkills.Slot(0)=="healing_light","the character is saved and loads back");
        CharacterSkills.ResetCharacter();
        Ok(CharacterSkills.Preset==StartingPreset.None && !CharacterSkills.Knows("arcane_bolt"),"reset gives a fresh character");

        // Skill Shards and the guild.
        var shards=SkillShards.All;
        int bought=AbilityLibrary.All.Count(a=>a.unavailable==null && a.price>0);
        Ok(shards.Count==bought,$"one shard for each of the {bought} bought abilities ({shards.Count})");
        Ok(shards.All(d=>d.worldPrefab && d.icon && d.weight>0 && d.value>0 && (d.rarity=="Rare" || d.rarity=="Epic") && d.stackLimit==1),"every shard has a pickup, icon, weight, value and rarity (Epic for those found only as shards)");
        Ok(SkillShards.For("arcane_bolt")==null && SkillShards.For("resurrection")!=null,"no shard for a starting ability; Resurrection has one");
        {
            var crystal=shards[0].worldPrefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            var box=shards[0].worldPrefab.GetComponent<BoxCollider>();
            var view=shards[0].worldPrefab.GetComponentInChildren<MeshFilter>().transform;
            var size=Vector3.Scale(crystal.bounds.size,view.localScale);
            Ok(crystal.name=="Shard" && crystal.vertexCount>100 && AssetDatabase.GetAssetPath(crystal).EndsWith("Shard.fbx"),$"the pickup uses the modelled crystal ({crystal.vertexCount} vertices from {System.IO.Path.GetFileName(AssetDatabase.GetAssetPath(crystal))})");
            Ok(size.y>.3f && size.y<.42f && size.x<.34f && size.z<.34f && shards[0].worldPrefab.GetComponentInChildren<Light>(),$"it is hand sized and gives off light ({size.x:0.00} x {size.y:0.00} x {size.z:0.00} m, collider {box.size.y:0.00} m tall)");
            int brute=0,scav=0;var dice=new System.Random(11);
            for(int k=0;k<20000;k++){if(SkillShards.FromCreature(Tribe.Brute,(float)dice.NextDouble(),dice)!=null)brute++;if(SkillShards.FromCreature(Tribe.Scavenger,(float)dice.NextDouble(),dice)!=null)scav++;}
            Ok(brute>1300 && brute<1900 && scav>200 && scav<420 && SkillShards.CarveChance(Tribe.Hound)>SkillShards.CarveChance(Tribe.Scavenger),$"creatures rarely carry one, stronger ones more often (Brute {brute/200f:0.0}%, Scavenger {scav/200f:0.0}% of 20000 carves)");
        }
        var rng=new System.Random(3);
        Ok(Enumerable.Range(0,50).All(_=>SkillShards.Pick(rng) is ItemDefinition d && AbilityLibrary.Get(d.teaches).price>0),"the dungeon only places learnable, non-starting shards");
        var purse=new GameObject("Purse").AddComponent<Inventory>();
        purse.AddItem(SkillShards.For("fireball").Create());
        Ok(!SkillShards.Redeem(purse,0,out var w) && purse.items.Count==1 && !CharacterSkills.Knows("fireball"),$"away from the guild a shard teaches nothing ({w})");
        // Opening a scene destroys the purse, so a new one is made in the guild.
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        purse=new GameObject("Purse").AddComponent<Inventory>();
        purse.AddItem(SkillShards.For("fireball").Create());
        Ok(SkillShards.Redeem(purse,0,out w) && purse.items.Count==0 && CharacterSkills.Knows("fireball"),$"redeemed at the guild it teaches Fireball ({w})");
        purse.AddItem(SkillShards.For("fireball").Create());
        Ok(!SkillShards.Redeem(purse,0,out w) && purse.items.Count==1,$"a duplicate is not consumed ({w})");
        int gold=purse.gold;
        Ok(SkillShards.SellDuplicate(purse,0,out w) && purse.items.Count==0 && purse.gold==gold+SkillShards.For("fireball").value,$"a duplicate sells for gold ({w})");
        purse.gold=500;
        Ok(CharacterSkills.Purchase("blink",purse,out w) && purse.gold==300 && CharacterSkills.Knows("blink"),$"Blink bought at the guild for 200 gold ({w})");
        Ok(!CharacterSkills.Purchase("blink",purse,out w) && purse.gold==300,"the same ability cannot be bought twice");
        purse.gold=10;
        Ok(!CharacterSkills.Purchase("chain_lightning",purse,out w) && purse.gold==10 && !CharacterSkills.Knows("chain_lightning"),$"too little gold buys nothing ({w})");
        // The controls page reads the live bindings.
        AbilityBindings.ResetDefaults();
        var rows=SkillsPanel.ControlRows();
        string Row(string name){for(int i=0;i<rows.GetLength(0);i++)if(rows[i,0].StartsWith(name))return rows[i,1];return null;}
        Ok(Row("Dodge")=="Left Alt" && Row("Finishing strike")==CombatTuning.Live.executeKey.ToString() && Row("Abilities").StartsWith("1  2  3  4") && Row("Abilities").Contains("LB  RB  X  Y") && Row("Skills & Magic")=="K",
            $"the control reference matches the bindings (dodge {Row("Dodge")}, finish {Row("Finishing strike")})");
        // Ability keys: rebindable, refused when taken, swapped between slots, kept between sessions.
        {
            string said;
            Ok(AbilityBindings.Key(0)==KeyCode.Alpha1 && AbilityBindings.Label(3)=="4","abilities default to 1 2 3 4");
            Ok(!AbilityBindings.Rebind(0,KeyCode.W,out said) && said.Contains("movement") && !AbilityBindings.Rebind(0,KeyCode.Mouse0,out _) && !AbilityBindings.Rebind(1,KeyCode.K,out _) &&
               !AbilityBindings.Rebind(2,CombatTuning.Live.dodgeKey,out _) && !AbilityBindings.Rebind(2,KeyCode.Escape,out _) && AbilityBindings.Key(0)==KeyCode.Alpha1,$"a key another control uses is refused, not taken ({said})");
            Ok(!AbilityBindings.Rebind(0,KeyCode.R,out said) && !AbilityBindings.Rebind(0,KeyCode.N,out _) && !AbilityBindings.Rebind(0,KeyCode.Tab,out _) && !AbilityBindings.Rebind(0,KeyCode.V,out _) && AbilityBindings.Key(0)==KeyCode.Alpha1,$"keys that still drive developer shortcuts, the view toggle and the old ready-up are refused ({said})");
            Ok(!AbilityBindings.Rebind(0,KeyCode.J,out said) && !AbilityBindings.Rebind(0,KeyCode.O,out _) && AbilityBindings.Key(0)==KeyCode.Alpha1,$"the journal (J) and mirror (O) keys are refused ({said})");
            Ok(AbilityBindings.Rebind(0,KeyCode.P,out said) && AbilityBindings.Key(0)==KeyCode.P && AbilityBindings.Label(0)=="P",$"a free key is accepted ({said})");
            Ok(AbilityBindings.Rebind(1,KeyCode.P,out said) && AbilityBindings.Key(1)==KeyCode.P && AbilityBindings.Key(0)==KeyCode.Alpha2,$"two slots asking for one key swap ({said})");
            AbilityBindings.Reload();
            Ok(AbilityBindings.Key(1)==KeyCode.P && AbilityBindings.Key(0)==KeyCode.Alpha2,"the bindings are kept between sessions");
            Ok(SkillsPanel.ControlRows().Cast<string>().Any(t=>t.StartsWith("2  P  3  4")),"the control reference shows the new keys");
            AbilityBindings.ResetDefaults();AbilityBindings.Reload();
            Ok(AbilityBindings.Key(0)==KeyCode.Alpha1 && AbilityBindings.Key(1)==KeyCode.Alpha2,"reset returns to 1 2 3 4");
        }
        // Attributes and campaign rewards (still in the guild scene).
        CharacterSkills.ResetCharacter();
        Ok(CharacterProgress.Unspent==0 && CharacterProgress.Earned==0,"a new character has no attribute points");
        Ok(CharacterSkills.AwardCampaign("campaign-A",CharacterProgress.CampaignReward,out w) && CharacterProgress.Unspent==CharacterProgress.CampaignReward,$"a completed campaign grants {CharacterProgress.CampaignReward} points ({w})");
        Ok(!CharacterSkills.AwardCampaign("campaign-A",CharacterProgress.CampaignReward,out w) && CharacterProgress.Unspent==CharacterProgress.CampaignReward,$"the same campaign cannot be rewarded twice ({w})");
        var plan=new int[CharacterStats.Count];
        plan[(int)CharacterStats.Attribute.Vitality]=6;
        Ok(!CharacterSkills.Allocate(plan,out w) && CharacterProgress.Unspent==CharacterProgress.CampaignReward,$"more points than owned are refused ({w})");
        plan[(int)CharacterStats.Attribute.Vitality]=-1;
        Ok(!CharacterSkills.Allocate(plan,out w),"negative allocation is refused");
        int most=CharacterProgress.CampaignReward-1;plan[(int)CharacterStats.Attribute.Vitality]=most;plan[(int)CharacterStats.Attribute.Intelligence]=1;
        Ok(CharacterSkills.Allocate(plan,out w) && CharacterProgress.Unspent==0 && CharacterProgress.Allocated((int)CharacterStats.Attribute.Vitality)==most,"points allocate once and leave the pool");
        Ok(!CharacterSkills.Allocate(plan,out w) && CharacterProgress.Allocated((int)CharacterStats.Attribute.Vitality)==most,"the same plan cannot be spent twice");
        purse.gold=CharacterProgress.RespecPrice-1;
        Ok(!CharacterSkills.Respec(purse,out w) && purse.gold==CharacterProgress.RespecPrice-1,$"redistribution costs {CharacterProgress.RespecPrice} gold ({w})");
        purse.gold=400;
        Ok(CharacterSkills.Respec(purse,out w) && purse.gold==400-CharacterProgress.RespecPrice && CharacterProgress.Unspent==CharacterProgress.CampaignReward && CharacterProgress.Earned==CharacterProgress.CampaignReward && CharacterProgress.Allocated((int)CharacterStats.Attribute.Vitality)==0,$"redistribution returns exactly the points earned ({w})");
        Ok(!CharacterSkills.Respec(purse,out w),"nothing to redistribute twice");
        CharacterSkills.StorageKey=Store;
        Ok(CharacterProgress.Unspent==CharacterProgress.CampaignReward && CharacterProgress.Earned==CharacterProgress.CampaignReward && !CharacterSkills.AwardCampaign("campaign-A",5,out _),"points and the reward ledger are saved");
        Ok(CharacterStats.HealthBonus(1)>0 && CharacterStats.HealthBonus(10)>CharacterStats.HealthBonus(5) && CharacterStats.HealthBonus(500)<=80,$"vitality has diminishing returns and a cap (1:{CharacterStats.HealthBonus(1)} 5:{CharacterStats.HealthBonus(5)} 10:{CharacterStats.HealthBonus(10)} 500:{CharacterStats.HealthBonus(500)})");
        Ok(CharacterStats.HealthBonus(5)-CharacterStats.HealthBonus(0)>CharacterStats.HealthBonus(50)-CharacterStats.HealthBonus(45),"early points count more than late ones");
        Ok(CharacterStats.PhysicalDamage(1000)<=12 && CharacterStats.ArcanePower(1000)<=.6f && CharacterStats.DivinePower(1000)<=.6f && CharacterStats.CarryBonus(1000)<=30,"no attribute gives unbounded power");
        Object.DestroyImmediate(purse.gameObject);
        CharacterSkills.ResetCharacter();

        // The guild's own campaign resolution grants the points: on success only, once per campaign.
        var run=new GameObject("Run").AddComponent<RunManager>();
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        void Set(string field,object value)=>typeof(RunManager).GetField(field,flags).SetValue(run,value);
        void Resolve()=>typeof(RunManager).GetMethod("RecordCycleResolution",flags).Invoke(run,null);
        run.quotaTarget=100;
        Set("currentQuotaValue",40);Set("cycleResolved",false);Set("cycleToken","failed-run");
        Resolve();
        Ok(CharacterProgress.Unspent==0,"a failed campaign grants no points");
        Set("currentQuotaValue",120);Set("cycleResolved",false);Set("cycleToken","won-run");
        Resolve();
        Ok(CharacterProgress.Unspent==CharacterProgress.CampaignReward && run.CycleSummary.Contains("attribute points"),$"a successful campaign grants {CharacterProgress.CampaignReward} points ({run.CycleSummary})");
        Resolve();
        Set("cycleResolved",false);
        Resolve();
        Ok(CharacterProgress.Unspent==CharacterProgress.CampaignReward,"resolving or replaying the same campaign grants nothing more");
        Object.DestroyImmediate(run.gameObject);
        CharacterSkills.ResetCharacter();
    }

    public static void Dungeon()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetString(Key,"dungeon");
        EditorApplication.EnterPlaymode();
    }
    // Shards appear only in deep treasuries, are rare, and are real pickups that teach a learnable ability.
    static IEnumerator Placement()
    {
        while(!KistaWorld.Live)yield return null;
        var live=KistaWorld.Live;
        var root=live.transform.parent;var at=live.transform.position;
        var dest=DestinationDefinition.Active;
        Object.Destroy(live.gameObject);
        yield return null;
        int worlds=0,shards=0,treasuries=0,misplaced=0,invalid=0,hidden=0,galleries=0,blocked=0,high=0;
        for(int seed=1;seed<=40;seed++)
        {
            SessionState.SetInt("Kista.Seed",seed);
            var world=KistaWorld.Create(root,at,dest);
            for(int day=0;day<3;day++)
            {
                if(day>0 && !world.Grow())break;
                worlds++;
                treasuries+=world.plan.rooms.Count(r=>r.theme=="Treasury" && r.depth>.45f);
                galleries+=world.plan.rooms.Count(r=>r.theme=="Gallery" && r.depth>.3f && !r.azure);
                Physics.SyncTransforms();
                foreach(var loot in world.GetComponentsInChildren<LootItem>())
                {
                    if(!loot.definition || string.IsNullOrEmpty(loot.definition.teaches))continue;
                    if(loot.name.Contains(".hidden.shard"))
                    {
                        hidden++;
                        // Hidden means below the gallery floor, and it must rest on the undercroft floor clear of the masonry.
                        var box=loot.GetComponent<BoxCollider>();
                        var inWay=Physics.OverlapBox(loot.transform.position,box.size*.5f,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).FirstOrDefault(c=>!c.transform.IsChildOf(loot.transform) && !c.GetComponentInParent<LootItem>());
                        if(inWay){if(blocked++==0)Debug.Log($"SK hidden shard blocked by {inWay.name} ({inWay.GetType().Name}) at local {loot.transform.localPosition}");}
                        if(!Physics.Raycast(loot.transform.position,Vector3.down,out var floor,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || loot.transform.localPosition.y-world.transform.InverseTransformPoint(floor.point).y>1.1f)high++;
                        continue;
                    }
                    shards++;
                    var a=AbilityLibrary.Get(loot.definition.teaches);
                    if(a==null || a.unavailable!=null || a.price<=0)invalid++;
                    if(!loot.name.Contains(".shard"))misplaced++;
                }
            }
            Object.DestroyImmediate(world.gameObject);
            yield return null;
        }
        SessionState.EraseInt("Kista.Seed");
        Debug.Log($"SK shards {shards} across {worlds} dungeon days, {treasuries} deep treasuries");
        Ok(shards>0,$"shards are found in generated dungeons ({shards} in {worlds} days)");
        Ok(shards<=treasuries,$"never more shards than deep treasuries ({shards} <= {treasuries})");
        Ok(invalid==0,"every placed shard teaches a learnable, non-starting ability");
        Ok(misplaced==0,"treasury shards come only from the treasury roll");
        Debug.Log($"SK hidden shards {hidden} under {galleries} galleries");
        Ok(hidden>0 && hidden<galleries,$"some gallery undercrofts hide a shard, most do not ({hidden} of {galleries})");
        Ok(blocked==0 && high==0,$"a hidden shard rests on the undercroft floor, clear of the masonry (blocked {blocked}, unsupported {high})");
    }
    public static void Guild()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetString(Key,"guild");
        EditorApplication.EnterPlaymode();
    }
    // The Spellwright's Lectern stands in the guild and opens the trading menu; the K menu alone does not trade.
    static IEnumerator Lectern()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        SkillMerchantStation station=null;
        for(int i=0;i<600 && !(station=Object.FindAnyObjectByType<SkillMerchantStation>());i++)yield return null;
        Ok(station,"the Spellwright's Lectern is built in the guild");
        if(!station)yield break;
        var others=Object.FindObjectsByType<GuildUpgradeStation>();
        Ok(others.Length>0 && others.Min(o=>Vector3.Distance(o.transform.position,station.transform.position))<6,"it stands with the other guild stations");
        Ok(station.GetPromptText().Contains("Learn abilities"),"it has an interaction prompt");
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var panel=p.GetComponent<SkillsPanel>();
        for(int i=0;i<60 && !p.GetComponent<CombatController>().CanInteract;i++)yield return null;
        station.Press(p);
        yield return null;
        Ok(panel.IsOpen && panel.AtMerchant,"pressing it opens the menu in trading mode");
        panel.Close();
        yield return null;
        panel.Toggle();
        yield return null;
        Ok(panel.IsOpen && !panel.AtMerchant,"the K menu on its own does not trade");
        panel.Close();
        yield return null;

        // The Armourer's Rack sells real gear for real gold.
        var rack=Object.FindAnyObjectByType<ArmourerStation>();
        Ok(rack && Vector3.Distance(rack.transform.position,station.transform.position)>1.5f,"the Armourer's Rack stands in the guild, clear of the lectern");
        if(!rack)yield break;
        var names=string.Join(", ",GearShop.Stock.Select(d=>d.displayName));
        Ok(GearShop.Stock.Any(d=>d.category==ItemKind.Weapon) && GearShop.Stock.Any(d=>d.category==ItemKind.Armor),$"stock comes from the item data ({names})");
        rack.Press(p);
        yield return null;
        var shop=p.GetComponent<GearShopPanel>();
        Ok(shop && shop.IsOpen,"pressing it opens the shop");
        var bag=p.GetComponent<Inventory>();
        var torch=GearShop.Stock.First(d=>d.category==ItemKind.Light);
        int price=GearShop.Price(torch);
        bag.gold=price-1;
        Ok(!GearShop.Buy(bag,torch,out var said) && bag.gold==price-1,$"too little gold is refused ({said})");
        bag.gold=price+5;
        int had=bag.items.Count(i=>i.definition==torch);
        Ok(GearShop.Buy(bag,torch,out said) && bag.gold==5 && bag.items.Count(i=>i.definition==torch)==had+1,$"a purchase takes the gold and gives the item ({said})");
        Ok(price==Mathf.RoundToInt(torch.value*GearShop.Markup),$"price is twice the guild's buying value ({price} for value {torch.value})");
        if(shop)shop.Close();
        yield return null;
        Ok(!shop.IsOpen && !p.GetComponent<CombatController>().MenuOpen,"closing the shop frees the controls");
    }
    public static void Camp()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetString(Key,"camp");
        EditorApplication.EnterPlaymode();
    }
    // Readying up, then changing the prepared loadout, withdraws readiness.
    static IEnumerator Readiness()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        CharacterSkills.ChoosePreset(StartingPreset.Mage,null,out _);
        CharacterSkills.Learn("frost_nova",out _);
        var party=Object.FindAnyObjectByType<DungeonParty>();
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var ready=typeof(DungeonParty).GetField("ready",flags);
        for(int i=0;i<30;i++)yield return null;
        ready.SetValue(party,true);
        for(int i=0;i<10;i++)yield return null;
        Ok(DungeonParty.LocalReady,"ready holds while nothing changes");
        var bag=p.GetComponent<Inventory>();
        bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Torch").Create());
        for(int i=0;i<5;i++)yield return null;
        Ok(DungeonParty.LocalReady,"picking up an item does not withdraw readiness");
        CharacterSkills.Equip(3,"arcane_bolt",out var said);
        for(int i=0;i<5;i++)yield return null;
        Ok(!DungeonParty.LocalReady,$"changing the ability loadout withdraws readiness ({said})");
        ready.SetValue(party,true);
        for(int i=0;i<5;i++)yield return null;
        int sword=bag.items.FindIndex(i=>i.definition && i.definition.slot==GearSlot.MainHand);
        if(sword<0){bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Wayfarer").Create());sword=bag.items.FindIndex(i=>i.definition && i.definition.slot==GearSlot.MainHand);}
        if(bag.items[sword].equipped)bag.Unequip(sword);else bag.Equip(sword,GearSlot.MainHand);
        for(int i=0;i<5;i++)yield return null;
        Ok(!DungeonParty.LocalReady,"changing the equipped weapon withdraws readiness");
        ready.SetValue(party,false);
        // Item 149: the camp ready-up menu reads the live party.
        {
            var rows=DungeonParty.MusterRows();
            Ok(rows.Count==1 && rows[0].you && rows[0].preset=="Mage" && rows[0].ready && DungeonParty.DepartBlock()=="",$"alone, the muster lists you with your preset and nothing blocks departure ({rows.Count} row, {(rows.Count>0?rows[0].preset:"")})");
            var read=(System.Collections.Generic.List<DungeonParty.MusterRow>)typeof(DungeonParty).GetMethod("ReadRoster",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
                .Invoke(null,new object[]{"Delver   /   host   /   Knight   /   ready\nDelver   /   Mage   /   waiting\nConnecting   /   no preset   /   waiting",new[]{0,4,7},4});
            Ok(read.Count==3 && read[0].host && read[0].ready && read[0].preset=="Knight" && !read[1].host && !read[1].ready && read[1].preset=="Mage" && read[1].you && !read[0].you && read[2].preset=="no preset",
                "a guest reads every member's preset and readiness from the host's roster, and finds itself by id when names match");
            Ok(read.Count(r=>r.you)==1,$"two players with the same name are not both marked as you ({read.Count(r=>r.you)})");
            DungeonParty.OpenMuster();
            for(int i=0;i<3;i++)yield return null;
            Ok(DungeonParty.MusterOpen && Cursor.visible,"the muster opens as a menu at camp");
            bool left=false;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded+=(_,_)=>left=true;
            Ok(DungeonParty.DepartFromMuster() && !DungeonParty.MusterOpen,"the lone player can give the order to depart from the menu");
            for(float until=Time.realtimeSinceStartup+20;Time.realtimeSinceStartup<until && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="DungeonScene";)yield return null;
            Ok(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="DungeonScene",$"departing from the menu travels to the dungeon ({UnityEngine.SceneManagement.SceneManager.GetActiveScene().name})");
        }
    }
    public static void Library()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,"library");
        EditorApplication.EnterPlaymode();
    }
    // Every castable ability not covered by Cast(), each on a fresh Scavenger: it starts, pays, goes on cooldown and does what it says.
    // Then attribute scaling, and the F6 developer tools.
    static IEnumerator Every()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var caster=p.GetComponent<AbilityCaster>();
        var combat=p.GetComponent<CombatController>();
        var hp=p.GetComponent<Health>();
        var bag=p.GetComponent<Inventory>();
        var motor=p.GetComponent<CharacterController>();
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        void Face(Vector3 at){var d=at-look.position;float flat=new Vector2(d.x,d.z).magnitude;look.localRotation=Quaternion.Euler(Mathf.Atan2(-d.y,flat)*Mathf.Rad2Deg,0,0);}
        Vector3 home=new Vector3(0,.14f,-10);
        void Home(){motor.enabled=false;p.transform.SetPositionAndRotation(home,Quaternion.identity);motor.enabled=true;Physics.SyncTransforms();}
        Home();
        yield return null;
        StartingArmory.Enabled=false; // these checks cover the presets' own kits (the Armory has ArmoryCheck)
        CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out _);
        foreach(var a in AbilityLibrary.All)if(a.unavailable==null)CharacterSkills.Learn(a.id,out _);
        int sword=bag.items.FindIndex(i=>i.definition && i.definition.slot==GearSlot.MainHand);
        if(sword>=0 && !bag.items[sword].equipped)bag.Equip(sword,GearSlot.MainHand);
        for(float end=Time.time+.5f;Time.time<end;)yield return null;
        if(!combat.Weapon)bag.ToggleDraw();
        for(float end=Time.time+1f;Time.time<end && !combat.Weapon;)yield return null;
        // The Knight now starts with a shield. Spells need a free hand, so it comes off for this trial.
        {
            int ward=bag.items.FindIndex(i=>i.definition && i.equipped && i.definition.slot==GearSlot.OffHand);
            for(float end=Time.time+3;Time.time<end && ward>=0 && !bag.Unequip(ward);)yield return null;
            for(float end=Time.time+.6f;Time.time<end;)yield return null;
        }
        Ok(combat.Weapon && bag.Gear(GearSlot.OffHand)==null,"a one-handed sword is drawn for the weapon abilities, the off hand is free");
        var scavenger=Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab;
        // Super-prompt section 12: most magic is cast through a Magic Conduit in hand. The trial carries a staff in
        // the off hand for arcane spells and the holy symbol for divine ones; spells that need none are cast with it empty.
        IEnumerable Conduit(string path)
        {
            for(float end=Time.time+3;Time.time<end && !combat.CanInteract;)yield return null;
            var want=path==null?null:Resources.Load<ItemDefinition>(path);
            int held=bag.items.FindIndex(i=>i.definition && i.equipped && Inventory.SlotOf(i)==GearSlot.OffHand);
            if(held>=0 && bag.items[held].definition==want)yield break;
            if(held<0 && !want)yield break;
            if(held>=0)for(float end=Time.time+3;Time.time<end && !bag.Unequip(held);)yield return null;
            if(want)
            {
                if(!bag.items.Any(i=>i.definition==want))bag.AddItem(want.Create());
                for(float end=Time.time+3;Time.time<end && !bag.Equip(bag.items.FindIndex(i=>i.definition==want),GearSlot.OffHand);)yield return null;
            }
            for(float end=Time.time+.7f;Time.time<end;)yield return null;
        }
        string ConduitFor(AbilityDefinition x)=>SpellConduits.Need(x)==ConduitNeed.None?null:x.category==AbilityCategory.Divine?"Loadout/Symbol":"Loadout/Staff";
        // Every sound an ability asks for is written down, and any the sound bank does not hold.
        var sounds=new System.Collections.Generic.List<string>();var unknown=new System.Collections.Generic.List<string>();
        void Hear(string key)=>sounds.Add(key);
        void Complaint(string text,string trace,LogType kind){if(text.StartsWith("Unknown sound"))unknown.Add(text);}
        AbilityCaster.Cued+=Hear;Application.logMessageReceived+=Complaint;
        int voiced=0,landed=0,strikes=0,tried=0;

        foreach(var id in new[]{"whirlwind","power_strike","piercing_thrust","fireball","chain_lightning","gravity_well","consecration","iron_guard","divine_barrier","mass_heal","purification","phantom_step","blink","healing_light"})
        {
            var a=AbilityLibrary.Get(id);
            foreach(var _ in Conduit(ConduitFor(a)))yield return null;
            Home();
            hp.RestoreFullHealth();combat.RefillReserves();caster.ResetCooldowns();
            bool moves=a.targeting==AbilityTargeting.Movement;
            float distance=a.targeting==AbilityTargeting.Melee?1.5f:a.targeting==AbilityTargeting.AroundSelf?1.7f:5;
            var mob=Object.Instantiate(scavenger,moves?new Vector3(8,0,-10):home+new Vector3(0,-.14f,distance),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
            yield return null;
            Face(moves?home+Vector3.forward*5+Vector3.up*1.4f:a.targeting==AbilityTargeting.Ground?mob.transform.position:mob.Center);
            CharacterSkills.Equip(0,id,out _);
            if(id=="mass_heal" || id=="healing_light")hp.TakeDamage(30);
            yield return null;
            int mobBefore=mob.Life.CurrentHealth,hpBefore=hp.CurrentHealth,done=caster.Casts;
            sounds.Clear();tried++;
            // The cost is debited at commitment (section 17), so what was paid is read when the cast has gone off.
            float paid=0,had=0;var start=p.transform.position;
            for(float end=Time.time+10;Time.time<end && caster.Casts==done;)
            {
                if(caster.Pending==null)
                {
                    float have=a.resource==AbilityResource.Mana?combat.Mana:combat.Stamina;
                    if(caster.TryCast(0))had=have;
                }
                if(hp.CurrentHealth<40)hp.RestoreFullHealth();
                yield return null;
            }
            bool cast=caster.Casts>done;
            if(cast)paid=had-(a.resource==AbilityResource.Mana?combat.Mana:combat.Stamina);
            // The price is the listed cost as this bearer pays it: through the Magic Conduit doing the work (section 13, its
            // mana price, EquipmentCasting.ManaPrice); this fresh character has no mastery or worn catalyst to change it.
            float owed=caster.Cost(a);float conduitPrice=a.resource==AbilityResource.Mana?EquipmentCasting.ManaPrice(caster,a):1;
            float throughPrice=a.cost*conduitPrice;
            Ok(cast && Mathf.Abs(paid-throughPrice)<.5f && Mathf.Abs(owed-throughPrice)<.05f,$"{a.displayName} casts and costs {a.cost} {a.resource} listed, {throughPrice:0.#} through {(conduitPrice!=1?"its conduit (x"+conduitPrice.ToString("0.00")+")":"no conduit throughPrice")} (paid {paid:0.#}; {caster.LastResult})");
            Ok(caster.Cooldown(a)>0 && caster.Unusable(a)=="Recovering",$"{a.displayName} goes on cooldown");
            if(cast)switch(id)
            {
                case "iron_guard":Ok(combat.Fortified,"Iron Guard sets the guard");break;
                case "divine_barrier":Ok(combat.Barrier>=a.amount-1,$"Divine Barrier raises a shell ({combat.Barrier:0})");break;
                case "mass_heal":Ok(hp.CurrentHealth>hpBefore,$"Mass Heal heals ({hpBefore} -> {hp.CurrentHealth})");break;
                case "healing_light":Ok(hp.CurrentHealth>hpBefore && hp.CurrentHealth-hpBefore<=Mathf.CeilToInt(a.amount*AbilityCaster.SelfMend*1.6f) && AbilityCaster.Mended(32,false)==32 && AbilityCaster.Mended(32,true)==16,$"Healing Light on oneself mends at half strength ({hpBefore} -> {hp.CurrentHealth}); a companion gets it all");break;
                case "purification":break;
                case "phantom_step":
                case "blink":
                    for(float end=Time.time+.5f;Time.time<end;)yield return null;
                    float moved=Vector3.ProjectOnPlane(p.transform.position-start,Vector3.up).magnitude;
                    Ok(moved>1.5f,$"{a.displayName} moves the caster ({moved:0.0} m)");break;
                default:
                    for(float end=Time.time+(a.duration>0?a.duration*.6f:1.5f);Time.time<end && mob.Life.CurrentHealth>=mobBefore;)yield return null;
                    Ok(mob.Life.CurrentHealth<mobBefore,$"{a.displayName} hurts the creature ({mobBefore} -> {mob.Life.CurrentHealth})");strikes++;if(sounds.Contains(a.impactCue))landed++;else Debug.Log("SK note "+a.displayName+" landed without its impact sound "+a.impactCue+" ("+string.Join(",",sounds)+")");break;
            }
            if(sounds.Contains(a.castCue))voiced++;else Debug.Log("SK note "+a.displayName+" cast without its sound "+a.castCue+" ("+string.Join(",",sounds)+")");
            Object.Destroy(mob.gameObject);
            for(float end=Time.time+.4f;Time.time<end;)yield return null;
        }
        AbilityCaster.Cued-=Hear;
        Ok(voiced==tried,$"{voiced} of {tried} abilities sound their own cast cue");
        Ok(landed==strikes,$"{landed} of {strikes} damaging abilities sound their impact when they land");
        var grown=AbilityLibrary.All.Where(x=>x.unavailable==null && AbilityMastery.KindOf(x)==AbilityMastery.Kind.Damage && AbilityMastery.Points(x.id)>0).Select(x=>x.displayName).ToList();
        Ok(grown.Count>=strikes-1 && strikes>0,$"mastery grows from real hits on creatures: {grown.Count} damaging abilities gained ({string.Join(", ",grown)})");

        foreach(var _ in Conduit(null))yield return null;
        // What an ability needs in the hands: a shield, a drawn weapon, or a hand free to cast.
        {
            Home();hp.RestoreFullHealth();combat.RefillReserves();caster.ResetCooldowns();
            var bash=AbilityLibrary.Get("shield_bash");var strike=AbilityLibrary.Get("power_strike");var fire=AbilityLibrary.Get("fireball");
            float stamina=combat.Stamina,mana=combat.Mana;
            CharacterSkills.Equip(0,"shield_bash",out _);
            bool refused=!caster.TryCast(0);
            Ok(caster.Unusable(bash)=="Needs a shield" && refused && combat.Stamina>=stamina-.01f,$"Shield Bash without a shield is refused and costs nothing ({caster.Unusable(bash)})");
            // Section 12: a free hand is enough for a spell that needs no conduit (Arcane Bolt); Fireball needs one in hand.
            Ok(caster.Unusable(strike)==null && caster.Unusable(AbilityLibrary.Get("arcane_bolt"))==null && caster.Unusable(fire)=="Needs a Magic Conduit in hand",$"with a sword drawn and the off hand free, a weapon ability and a spell that needs no conduit are allowed; Fireball is refused ({caster.Unusable(fire)})");
            int ward=bag.items.FindIndex(i=>i.definition && i.definition.slot==GearSlot.OffHand);
            if(ward>=0)bag.Equip(ward,GearSlot.OffHand);
            for(float end=Time.time+.8f;Time.time<end;)yield return null;
            Ok(ward>=0 && caster.Unusable(bash)==null,$"with the shield on the arm Shield Bash is allowed ({caster.Unusable(bash)??"ready"})");
            CharacterSkills.Equip(0,"fireball",out _);
            refused=!caster.TryCast(0);
            Ok(caster.Unusable(fire)=="Both hands are full" && refused && combat.Mana>=mana-.01f,$"sword and shield leave no hand to cast with: Fireball is refused and costs nothing ({caster.Unusable(fire)})");
            if(ward>=0)for(float end=Time.time+3;Time.time<end && !bag.Unequip(ward);)yield return null;
            for(float end=Time.time+.6f;Time.time<end;)yield return null;
            bag.ToggleDraw();
            for(float end=Time.time+1.5f;Time.time<end && combat.Weapon;)yield return null;
            CharacterSkills.Equip(0,"power_strike",out _);
            refused=!caster.TryCast(0);
            Ok(!combat.Weapon && caster.Unusable(strike)=="Draw a weapon" && refused,$"with the sword sheathed a weapon ability is refused ({caster.Unusable(strike)})");
            for(float end=Time.time+1f;Time.time<end;)yield return null;
            for(int attempt=0;attempt<3 && !combat.Weapon;attempt++)
            {
                bag.ToggleDraw();
                for(float end=Time.time+2f;Time.time<end && !combat.Weapon;)yield return null;
            }
            for(float end=Time.time+.6f;Time.time<end;)yield return null;
            caster.ResetCooldowns();
            Ok(combat.Weapon && caster.Unusable(strike)==null,$"drawn again, it is allowed ({caster.Unusable(strike)??"ready"})");
        }
        Application.logMessageReceived-=Complaint;
        Ok(unknown.Count==0,$"every sound the abilities asked for is in the sound bank ({(unknown.Count==0?"none missing":string.Join("; ",unknown.Distinct()))})");

        // A whirlwind that reaches nobody sounds like a miss, never like a hit; one that connects sounds once per creature.
        var heard=new System.Collections.Generic.List<string>();
        void Listen(string key)=>heard.Add(key);
        AbilityCaster.Cued+=Listen;
        var whirl=AbilityLibrary.Get("whirlwind");
        CharacterSkills.Equip(0,"whirlwind",out _);
        for(int round=0;round<2;round++)
        {
            Home();combat.RefillReserves();caster.ResetCooldowns();
            MonsterBrain near=round==1?Object.Instantiate(scavenger,home+new Vector3(0,-.14f,1.6f),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>():null;
            yield return null;
            heard.Clear();
            int done=caster.Casts;
            for(float end=Time.time+6;Time.time<end && caster.Casts==done;){if(caster.Pending==null)caster.TryCast(0);yield return null;}
            for(float end=Time.time+.3f;Time.time<end;)yield return null;
            int hitSounds=heard.Count(k=>k==whirl.impactCue),swipes=heard.Count(k=>k=="Swipe");
            if(round==0)Ok(caster.Casts>done && hitSounds==0 && swipes==1,$"a whirlwind into empty air sounds like a miss ({string.Join(",",heard)})");
            else Ok(caster.Casts>done && hitSounds==1 && swipes==0,$"a whirlwind that connects sounds one hit ({string.Join(",",heard)})");
            if(near)Object.Destroy(near.gameObject);
        }
        AbilityCaster.Cued-=Listen;

        // Resurrection: a fallen companion is raised at a third of their health; nothing else qualifies.
        {
            var res=AbilityLibrary.Get("resurrection");
            Home();hp.RestoreFullHealth();combat.RefillReserves();caster.ResetCooldowns();
            foreach(var _ in Conduit("Loadout/Symbol"))yield return null;
            CharacterSkills.Equip(0,"resurrection",out _);
            yield return null;
            Ok(!caster.TryCast(0) && caster.LastResult.Contains("No fallen companion") && Mathf.Approximately(combat.Mana,combat.MaxMana),$"with nobody fallen, Resurrection is refused and costs nothing ({caster.LastResult})");
            // A second delver: the same body the host gives a guest in a party.
            var traveller=(NetworkTraveller)typeof(NetworkTraveller).GetMethod("Spawn",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)
                .Invoke(null,new object[]{7,p,home+new Vector3(.4f,0,1.6f)});
            var mate=traveller.gameObject;
            var mateLife=traveller.life;var mateFight=traveller.fight;
            for(int i=0;i<5;i++)yield return null;
            Ok(!caster.TryCast(0) && caster.LastResult.Contains("No fallen companion"),"a living companion cannot be the target");
            mateLife.Invulnerable=false;
            mateLife.TakeDamage(999999);
            for(int i=0;i<5;i++)yield return null;
            Ok(mateLife.IsDead && mateFight.Phase==CombatPhase.Disabled,"the companion falls");
            // Too far.
            motor.enabled=false;p.transform.position=home+new Vector3(0,0,-8);motor.enabled=true;
            yield return null;
            Ok(!caster.TryCast(0),"out of reach it is refused");
            Home();Face(mate.transform.position+Vector3.up*.4f);
            yield return null;
            float mana=combat.Mana,t0=Time.time;int raised=caster.Raised;
            bool began=caster.TryCast(0);
            // Section 17: the cost is debited at commitment, so the long wind-up itself has cost nothing yet.
            Ok(began && Mathf.Abs(mana-combat.Mana)<.5f,$"the cast begins and nothing is paid before it is released ({caster.LastResult})");
            for(int i=0;i<10;i++)yield return null;
            Ok(mateLife.IsDead && caster.Pending==res,"the companion is still down during the long cast");
            for(float end=Time.time+5;Time.time<end && caster.Raised==raised;)yield return null;
            float took=Time.time-t0;
            for(int i=0;i<5;i++)yield return null;
            int third=Mathf.RoundToInt(mateLife.maxHealth*res.amount/100f);
            Ok(caster.Raised==raised+1 && !mateLife.IsDead && Mathf.Abs(mateLife.CurrentHealth-third)<=1 && Mathf.Abs(mana-combat.Mana-res.cost*EquipmentCasting.ManaPrice(caster,res))<1.5f,$"after {took:F1}s the companion stands at {mateLife.CurrentHealth} of {mateLife.maxHealth} health, for {mana-combat.Mana:0} mana ({res.cost} listed x{EquipmentCasting.ManaPrice(caster,res):0.00} through the {EquipmentCasting.Focus(combat).item?.displayName})");
            Ok(mateFight.Phase!=CombatPhase.Disabled,"and can fight again");
            Ok(caster.Cooldown(res)>100 && caster.Unusable(res)!=null,$"Resurrection then waits {caster.Cooldown(res):0}s");
            // An interrupted cast raises nobody.
            mateLife.TakeDamage(999999);caster.ResetCooldowns();combat.RefillReserves();
            for(int i=0;i<45;i++)yield return null;
            raised=caster.Raised;
            bool again=caster.TryCast(0);
            if(again)
            {
                for(int i=0;i<12;i++)yield return null;
                hp.TakeDamage(15);
                for(float end=Time.time+4;Time.time<end && caster.Pending!=null;)yield return null;
            }
            for(int i=0;i<10;i++)yield return null;
            Ok(again && caster.Raised==raised && mateLife.IsDead && caster.LastResult.Contains("interrupted"),$"being hit during the cast breaks it and nobody is raised ({caster.LastResult})");
            Object.Destroy(mate);
            yield return null;
        }

        // Walls: Blink stops short of one, and a Gravity Well does not reach through one.
        {
            Home();hp.RestoreFullHealth();combat.RefillReserves();caster.ResetCooldowns();
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Trial wall";
            wall.transform.position=home+new Vector3(0,1.5f,3.2f);wall.transform.localScale=new Vector3(18,4,.5f);
            Physics.SyncTransforms();
            var blink=AbilityLibrary.Get("blink");
            CharacterSkills.Equip(0,"blink",out _);
            Face(home+Vector3.forward*6+Vector3.up*1.4f);
            for(int i=0;i<5;i++)yield return null;
            int done=caster.Casts;
            for(float end=Time.time+5;Time.time<end && caster.Casts==done;){if(caster.Pending==null)caster.TryCast(0);yield return null;}
            for(int i=0;i<8;i++)yield return null;
            float z=p.transform.position.z-home.z,near=3.2f-.25f-motor.radius;
            Ok(caster.Casts>done && z>1 && z<=near+.02f && blink.range>near,$"Blink toward a wall {3.2f-.25f:F2} m away stops in front of it ({z:F2} m of {blink.range} m)");
            Ok(Physics.OverlapCapsule(p.transform.position+Vector3.up*(motor.radius+.1f),p.transform.position+Vector3.up*(motor.height-motor.radius),motor.radius*.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).All(c=>c.transform.IsChildOf(p.transform) || c.gameObject!=wall),"and the caster is not inside the wall");
            // Standing against the wall there is no room at all.
            motor.enabled=false;p.transform.position=home+new Vector3(0,0,3.2f-.25f-motor.radius-.3f);motor.enabled=true;Physics.SyncTransforms();
            caster.ResetCooldowns();combat.RefillReserves();
            for(int i=0;i<30;i++)yield return null;
            float mana=combat.Mana;
            Ok(!caster.TryCast(0) && caster.LastResult=="No room" && Mathf.Approximately(mana,combat.Mana),$"against the wall Blink is refused and costs nothing ({caster.LastResult})");
            // Gravity Well: the creature behind the wall is neither dragged nor hurt; the one on this side is.
            Home();caster.ResetCooldowns();combat.RefillReserves();
            var well=AbilityLibrary.Get("gravity_well");
            foreach(var _ in Conduit("Loadout/Staff"))yield return null;
            CharacterSkills.Equip(0,"gravity_well",out _);
            var behind=Object.Instantiate(scavenger,home+new Vector3(0,-.14f,4.6f),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
            var front=Object.Instantiate(scavenger,home+new Vector3(1.6f,-.14f,2.0f),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
            for(int i=0;i<3;i++)yield return null;
            // Both stay awake (a sleeping creature is not a target); the wall is wide enough that neither gets round it in time.
            Vector3 behindAt=behind.transform.position;int behindHp=behind.Life.CurrentHealth,frontHp=front.Life.CurrentHealth;
            Face(home+new Vector3(0,0,2.6f));
            for(int i=0;i<5;i++)yield return null;
            done=caster.Casts;
            for(float end=Time.time+5;Time.time<end && caster.Casts==done;){if(caster.Pending==null)caster.TryCast(0);yield return null;}
            for(float end=Time.time+2.5f;Time.time<end;)yield return null;
            Ok(caster.Casts>done && front.Life.CurrentHealth<frontHp,$"a Gravity Well at the foot of the wall hurts the creature on this side ({frontHp} -> {front.Life.CurrentHealth})");
            Ok(behind.Life.CurrentHealth==behindHp && behind.transform.position.z>home.z+3.45f && (behindAt-(home+new Vector3(0,0,2.6f))).magnitude<well.radius,$"the creature {(behind.transform.position-(home+new Vector3(0,0,2.6f))).magnitude:F1} m away behind the wall (radius {well.radius}) is neither dragged through nor hurt");
            Object.Destroy(behind.gameObject);Object.Destroy(front.gameObject);Object.Destroy(wall);
            yield return null;
        }

        // Attribute scaling: the same Arcane Bolt hits harder with Intelligence.
        int Bolt(out MonsterBrain m)
        {
            m=Object.Instantiate(scavenger,home+new Vector3(0,-.14f,5),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
            return m.Life.CurrentHealth;
        }
        int[] dealt=new int[2];
        bag.ToggleDraw();
        for(int round=0;round<2;round++)
        {
            if(round==1)
            {
                CharacterSkills.AwardCampaign("scaling",10,out _);
                var plan=new int[CharacterStats.Count];plan[(int)CharacterStats.Attribute.Intelligence]=10;
                CharacterSkills.Allocate(plan,out _);
            }
            Home();combat.RefillReserves();caster.ResetCooldowns();
            CharacterSkills.Equip(0,"arcane_bolt",out _);
            Bolt(out var m);
            yield return null;
            int full=m.Life.CurrentHealth;
            Face(m.Center);yield return null;
            int done=caster.Casts;
            for(float end=Time.time+5;Time.time<end && caster.Casts==done;){if(caster.Pending==null)caster.TryCast(0);yield return null;}
            for(float end=Time.time+1.2f;Time.time<end && m.Life.CurrentHealth==full;)yield return null;
            dealt[round]=full-m.Life.CurrentHealth;
            Object.Destroy(m.gameObject);
            for(float end=Time.time+.3f;Time.time<end;)yield return null;
        }
        float expected=1+CharacterStats.ArcanePower(10);
        Ok(dealt[0]>0 && dealt[1]>dealt[0] && Mathf.Abs(dealt[1]-dealt[0]*expected)<=2,$"Intelligence scales arcane damage ({dealt[0]} -> {dealt[1]}, expected x{expected:0.00})");

        // F6 developer tools work only on the sandbox character.
        var tools=p.GetComponent<SkillDebugPanel>();
        Ok(tools,"the developer panel is on the player in the editor");
        if(tools)
        {
            int held=CharacterProgress.Unspent;
            tools.GrantPoints(5);
            Ok(CharacterProgress.Unspent==held,"outside the sandbox nothing is granted");
            tools.EnterSandbox();
            tools.ClearSandbox();
            Ok(CharacterSkills.Sandbox && CharacterSkills.StorageKey==CharacterSkills.SandboxKey,"the sandbox uses its own save slot");
            tools.GrantPoints(5);
            Ok(CharacterProgress.Unspent==5,"+5 test points");
            tools.SimulateCampaign();
            Ok(CharacterProgress.Unspent==5+CharacterProgress.CampaignReward,$"a simulated campaign grants its reward ({tools.Said})");
            Ok(!tools.RepeatCampaign() && CharacterProgress.Unspent==5+CharacterProgress.CampaignReward,$"repeating it is refused ({tools.Said})");
            tools.LearnAll();
            Ok(CharacterSkills.Knows("chain_lightning") && CharacterSkills.Knows("resurrection"),"learn every available ability");
            combat.SpendMana(40);caster.ResetCooldowns();
            CharacterSkills.Equip(0,"arcane_bolt",out _);
            tools.Refill();
            Ok(Mathf.Approximately(combat.Mana,combat.MaxMana) && Mathf.Approximately(combat.Stamina,combat.MaxStamina),"refill restores stamina and mana");
            var shard=tools.SpawnShard();
            Ok(shard && SkillShards.IsShard(shard.GetComponent<LootItem>().GetData()),$"a Skill Shard is spawned ({tools.Said})");
            if(shard)Object.Destroy(shard);
            tools.ClearSandbox();
            CharacterSkills.StorageKey=Store;
            Ok(!CharacterSkills.Sandbox,"back on the test character");
        }
        CharacterSkills.ResetCharacter();
    }
    public static void Casting()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,"cast");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=30;
            if(Time.time>(SessionState.GetString(Key,"")=="presets"?300:SessionState.GetString(Key,"")=="library"?160:80))throw new TimeoutException();
            job??=SessionState.GetString(Key,"") switch {"dungeon"=>Placement(),"guild"=>Lectern(),"library"=>Every(),"camp"=>Readiness(),"hub"=>Hub(),"gear"=>Gear(),"presets"=>PresetRun(),"campaign"=>CampaignRun(),_=>Cast()};
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        Finish();
    }
    static IEnumerator Cast()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var caster=p.GetComponent<AbilityCaster>();
        var combat=p.GetComponent<CombatController>();
        var hp=p.GetComponent<Health>();
        var bag=p.GetComponent<Inventory>();
        var motor=p.GetComponent<CharacterController>();
        Ok(caster && p.GetComponent<SkillsPanel>(),"the player has the ability caster and the Skills & Magic menu");
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        motor.enabled=false;
        p.transform.SetPositionAndRotation(new Vector3(0,.14f,-10),Quaternion.identity);
        motor.enabled=true;
        var look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        void Face(Vector3 at){var d=at-look.position;float flat=new Vector2(d.x,d.z).magnitude;look.localRotation=Quaternion.Euler(Mathf.Atan2(-d.y,flat)*Mathf.Rad2Deg,0,0);}
        yield return null;

        StartingArmory.Enabled=false; // these checks cover the presets' own kits (the Armory has ArmoryCheck)
        Ok(!caster.TryCast(0),$"an empty slot does nothing ({caster.LastResult})");
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out var granted),$"Knight preset: {granted}");
        foreach(var id in new[]{"arcane_bolt","healing_light","frost_nova"})CharacterSkills.Learn(id,out _);
        int ward=bag.items.FindIndex(i=>i.definition && i.definition.slot==GearSlot.OffHand);
        Ok(ward>=0 && (bag.items[ward].equipped || bag.Equip(ward,GearSlot.OffHand)),"the Knight's shield goes on the off hand");

        // Shield Bash on a Scavenger standing in front.
        var mob=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,new Vector3(0,0,-8.6f),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        yield return null;
        Face(mob.Center);yield return null;
        int before=mob.Life.CurrentHealth;float stamina=combat.Stamina;
        bool cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(0);if(!cast)yield return null;}
        Ok(cast,$"Shield Bash starts ({caster.LastResult})");
        for(float end=Time.time+.5f;Time.time<end;)yield return null;
        Ok(mob.Life.CurrentHealth<before,$"Shield Bash hurts ({before} -> {mob.Life.CurrentHealth})");
        Ok(mob.posture.Value>0 || mob.posture.Broken,$"Shield Bash adds posture pressure ({mob.posture.Value:0})");
        Ok(combat.Stamina<stamina,"Shield Bash costs stamina");
        Ok(!caster.TryCast(0) && caster.LastResult=="Recovering","Shield Bash is on cooldown");

        // Arcane Bolt needs a free hand: with sword drawn and shield held it is refused.
        bag.Unequip(bag.items.FindIndex(i=>i.equipped && i.definition && i.definition.slot==GearSlot.OffHand));
        for(float end=Time.time+.6f;Time.time<end;)yield return null;
        mob.transform.position=new Vector3(0,0,-2);
        yield return null;
        Face(mob.Center);yield return null;
        before=mob.Life.CurrentHealth;float mana=combat.Mana;
        CharacterSkills.Equip(1,"arcane_bolt",out _);
        cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(1);if(!cast)yield return null;}
        Ok(cast,$"Arcane Bolt starts ({caster.LastResult})");
        for(float end=Time.time+1.2f;Time.time<end;)yield return null;
        // Section 17: the cost is debited at commitment, so it is read after the bolt has gone.
        Ok(combat.Mana<mana,$"Arcane Bolt costs mana ({mana:0} -> {combat.Mana:0})");
        Ok(mob.Life.CurrentHealth<before,$"the bolt flies and hits ({before} -> {mob.Life.CurrentHealth})");

        // A wall stops a bolt: one placed between the caster and the creature.
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=new Vector3(0,1,-6);wall.transform.localScale=new Vector3(6,4,.4f);
        Physics.SyncTransforms();
        for(float end=Time.time+1.4f;Time.time<end;)yield return null;
        before=mob.Life.CurrentHealth;
        cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(1);if(!cast)yield return null;}
        for(float end=Time.time+1.3f;Time.time<end;)yield return null;
        Ok(cast && mob.Life.CurrentHealth==before,$"a wall stops the bolt ({before} -> {mob.Life.CurrentHealth})");
        Object.Destroy(wall);

        // Frost Nova slows creatures around the caster.
        mob.transform.position=new Vector3(0,0,-8.3f);
        CharacterSkills.Equip(2,"frost_nova",out _);
        // Super-prompt section 12: Frost Nova and Fireball are cast through a Magic Conduit. A staff is carried beside the sword.
        {var staff=Resources.Load<ItemDefinition>("Loadout/Staff");bag.AddItem(staff.Create());for(float end=Time.time+3;Time.time<end && !combat.CanInteract;)yield return null;bag.Equip(bag.items.FindIndex(i=>i.definition==staff),GearSlot.OffHand);}
        for(float end=Time.time+.6f;Time.time<end;)yield return null;
        // The Scavenger fights back; a hit interrupts a cast, so try again until one goes off.
        int done=caster.Casts;cast=false;
        for(float end=Time.time+15;Time.time<end && caster.Casts==done;)
        {
            if(caster.Pending==null && caster.TryCast(2))cast=true;
            yield return null;
        }
        for(float end=Time.time+.3f;Time.time<end;)yield return null;
        Ok(cast && mob.Chilled && mob.Chill<1,$"Frost Nova slows ({mob.Chill:0.00}, {caster.LastResult})");

        // Healing Light: refused at full health, heals when hurt, never above maximum.
        Object.Destroy(mob.gameObject);
        for(float end=Time.time+.6f;Time.time<end;)yield return null;
        CharacterSkills.Equip(3,"healing_light",out _);
        hp.RestoreFullHealth();
        Ok(!caster.TryCast(3) && caster.LastResult=="Already at full health","Healing Light is refused at full health");
        hp.TakeDamage(15);
        int hurt=hp.CurrentHealth;
        cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(3);if(!cast)yield return null;}
        for(float end=Time.time+.6f;Time.time<end;)yield return null;
        Ok(cast && hp.CurrentHealth>hurt && hp.CurrentHealth<=hp.maxHealth,$"Healing Light heals without overhealing ({hurt} -> {hp.CurrentHealth}/{hp.maxHealth})");

        // Interrupted: a hit during the wind-up cancels it. Section 17: the cost is debited at commitment, so nothing was paid.
        CharacterSkills.Learn("fireball",out _);
        CharacterSkills.Equip(3,"fireball",out _);
        combat.RestoreMana(100);
        for(float end=Time.time+.3f;Time.time<end;)yield return null;
        mana=combat.Mana;
        cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(3);if(!cast)yield return null;}
        hp.ReceiveHit(5,p.transform.position+p.transform.forward);
        for(float end=Time.time+.8f;Time.time<end;)yield return null;
        Ok(cast && caster.LastResult=="Cast interrupted" && Mathf.Abs(combat.Mana-mana)<.5f && caster.Cooldown(AbilityLibrary.Get("fireball"))>0,$"a hit interrupts the cast: nothing was paid and the spell waits ({mana:0} -> {combat.Mana:0}, {caster.LastResult})");
        // (The interrupted cast used to leave the mana low for the next check; now mana is spent here for it.)
        combat.SpendMana(15);

        // Mana recovers slowly, and only after a pause.
        float low=combat.Mana;
        for(float end=Time.time+2;Time.time<end;)yield return null;
        float early=combat.Mana;
        for(float end=Time.time+3;Time.time<end;)yield return null;
        Ok(Mathf.Abs(early-low)<.5f && combat.Mana>early && combat.Mana-early<5,$"mana waits, then recovers slowly ({low:0.0} -> {early:0.0} -> {combat.Mana:0.0})");
        hp.RestoreFullHealth();

        // Allocated attributes reach the live character at once.
        int maxHp=hp.maxHealth;float maxSt=combat.MaxStamina,maxMp=combat.MaxMana,carry=bag.MaxWeight;
        CharacterSkills.AwardCampaign("test-campaign",5,out _);
        var add=new int[CharacterStats.Count];
        add[(int)CharacterStats.Attribute.Vitality]=2;add[(int)CharacterStats.Attribute.Endurance]=1;
        add[(int)CharacterStats.Attribute.Intelligence]=1;add[(int)CharacterStats.Attribute.Constitution]=1;
        Ok(CharacterSkills.Allocate(add,out _),"five points allocated in play");
        yield return null;
        Ok(hp.maxHealth==maxHp+CharacterStats.HealthBonus(2),$"Vitality raises maximum health ({maxHp} -> {hp.maxHealth})");
        Ok(Mathf.Approximately(combat.MaxStamina,maxSt+CharacterStats.StaminaBonus(1)),$"Endurance raises maximum stamina ({maxSt} -> {combat.MaxStamina})");
        Ok(Mathf.Approximately(combat.MaxMana,maxMp+CharacterStats.ManaBonus(1)),$"Intelligence raises maximum mana ({maxMp} -> {combat.MaxMana})");
        Ok(Mathf.Approximately(bag.MaxWeight,carry+CharacterStats.CarryBonus(1)),$"Constitution raises carrying capacity ({carry} -> {bag.MaxWeight})");
        CharacterSkills.ResetCharacter();
        yield return null;
        Ok(hp.maxHealth==maxHp && Mathf.Approximately(bag.MaxWeight,carry),"a reset removes the bonuses");
    }
}
