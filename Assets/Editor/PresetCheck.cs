using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase VIII+ items 160 and 162: preset validation and campaign progression validation, in Play Mode at camp.
//   Unity -batchmode -executeMethod SkillsCheck.Presets
//   Unity -batchmode -executeMethod SkillsCheck.Campaign
public static partial class SkillsCheck
{
    public static void Presets()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetString(Key,"presets");
        EditorApplication.EnterPlaymode();
    }
    public static void Campaign()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetString(Key,"campaign");
        EditorApplication.EnterPlaymode();
    }
    static IEnumerator PresetRun()
    {
        // The bouts here measure a kit and an ability to the point; a Scavenger's poison ticking through a heal is the status suite's business.
        StatusTuning.Live.enabled=false;
        CharacterSkills.StorageKey=Store;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var cc=p.GetComponent<CharacterController>();
        var fight=p.GetComponent<CombatController>();
        var bag=p.GetComponent<Inventory>();
        var life=p.GetComponent<Health>();
        var caster=p.GetComponent<AbilityCaster>();
        var look=p.GetComponentInChildren<Camera>().transform;
        foreach(var _ in TrialWait.Seconds(1f))yield return null; // settle; game-time waits throughout (Art/QA/FRAME_WAITS.md), old frame count / 30 at the trial's 30 fps
        var hub=CampHub.Current;
        var round=typeof(CampHub).GetField("round",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        Ok(hub && round!=null,"the camp hub is present");
        var expected=new (StartingPreset preset,string[] gear,string ability,AbilityCategory school,string[] others)[]{
            (StartingPreset.Knight,new[]{"Wayfarer","Ward","Hauberk"},"shield_bash",AbilityCategory.Martial,new[]{"arcane_bolt","healing_light"}),
            (StartingPreset.Mage,new[]{"Staff","Robe"},"arcane_bolt",AbilityCategory.Arcane,new[]{"shield_bash","healing_light"}),
            (StartingPreset.Priest,new[]{"Mace","Symbol","Vestment"},"healing_light",AbilityCategory.Divine,new[]{"shield_bash","arcane_bolt"})};
        foreach(var e in expected)
        {
            CharacterSkills.ResetCharacter();
            bag.ClearItems();
            life.RestoreFullHealth();fight.RefillReserves();
            for(int i=0;i<3;i++)yield return null;
            Ok(CharacterSkills.Preset==StartingPreset.None && bag.items.Count(i=>i!=null && i.definition)==0,$"{e.preset}: a new character starts with nothing");
            StartingArmory.Enabled=false; // these checks cover the presets' own kits (the Armory has ArmoryCheck)
            Ok(CharacterSkills.ChoosePreset(e.preset,bag,out var said),$"{e.preset}: {said}");
            for(int i=0;i<6;i++)yield return null;
            // Correct starting equipment, and nothing else.
            var have=e.gear.Select(g=>Resources.Load<ItemDefinition>("Loadout/"+g)).ToList();
            var held=bag.items.Where(i=>i!=null && i.definition).ToList();
            Ok(held.Count==have.Count && have.All(d=>held.Count(i=>i.definition==d)==1 && held.First(i=>i.definition==d).equipped),$"{e.preset}: exactly {string.Join(", ",have.Select(d=>d.displayName))}, each once and equipped");
            // Correct initial ability: one, in the first slot.
            var start=AbilityLibrary.Get(e.ability);
            Ok(CharacterSkills.Knows(e.ability) && CharacterSkills.Slot(0)==e.ability && Enumerable.Range(1,CharacterSkills.Slots-1).All(s=>CharacterSkills.Slot(s)==null) &&
               AbilityLibrary.All.Count(a=>CharacterSkills.Knows(a.id))==1 && start.category==e.school,$"{e.preset}: one starting ability, {start.displayName} ({start.category}), in slot 1");
            // Initial attributes: every preset starts level, at the base, with no points; the difference is gear and ability.
            Ok(Enumerable.Range(0,CharacterStats.Count).All(a=>CharacterProgress.Allocated(a)==0) && CharacterProgress.Unspent==CharacterProgress.StartPoints && CharacterProgress.Earned==CharacterProgress.StartPoints,$"{e.preset}: attributes at the base of {CharacterStats.Base}, {CharacterProgress.StartPoints} points to spend");
            Ok(life.maxHealth==life.BaseMaxHealth && Mathf.Approximately(fight.MaxMana,AbilityLibrary.ManaMaximum),$"{e.preset}: base health {life.maxHealth} and mana {fight.MaxMana:0}");
            // No duplicate preset rewards.
            int items=held.Count;
            bool again=CharacterSkills.ChoosePreset(e.preset,bag,out var refused),other=CharacterSkills.ChoosePreset(e.preset==StartingPreset.Knight?StartingPreset.Mage:StartingPreset.Knight,bag,out _);
            Ok(!again && !other && bag.items.Count(i=>i!=null && i.definition)==items && AbilityLibrary.All.Count(a=>CharacterSkills.Knows(a.id))==1,$"{e.preset}: choosing again gives nothing ({refused})");
            // Model and equipment work.
            var worn=p.GetComponent<WornArmor>();
            Ok(worn && worn.Wearing(GearSlot.Chest)==have[^1],$"{e.preset}: the {have[^1].displayName} is on the body");
            if(!fight.Weapon)bag.ToggleDraw();
            foreach(var _ in TrialWait.Seconds(40/30f))yield return null; // the draw
            var weapon=bag.Gear(GearSlot.MainHand).definition;
            Ok(fight.Weapon==weapon && p.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.enabled),$"{e.preset}: body visible, {weapon.displayName} in hand");

            // Solo viability: alone against a Scavenger, with the starting ability and the starting weapon, without guarding.
            round.SetValue(hub,0);
            cc.enabled=false;p.transform.position=CampHub.YardCentre+new Vector3(3,.2f,0);cc.enabled=true;
            for(int i=0;i<5;i++)yield return null;
            bool rang=hub.Ring();
            for(int i=0;i<4;i++)yield return null;
            var foe=hub.Pack.FirstOrDefault();
            Ok(rang && foe && foe.data.tribe==Tribe.Scavenger,$"{e.preset}: a Scavenger answers the Sparring Bell");
            if(foe)
            {
                int foeHp=foe.Life.CurrentHealth,hp0=life.CurrentHealth,casts=caster.Casts,abilityHurt=0;float t0=Time.time;bool used=false;
                float stamina0=fight.Stamina,mana0=fight.Mana;
                void Aim()
                {
                    var d=foe.transform.position+Vector3.up*.7f-look.position;float flat=new Vector2(d.x,d.z).magnitude;
                    p.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);
                    look.localRotation=Quaternion.Euler(-Mathf.Atan2(d.y,flat)*Mathf.Rad2Deg,0,0);
                }
                // The starting ability first, from where it is meant to be used.
                for(int i=0;i<240 && foe && !used;i++)
                {
                    Aim();
                    float gap=Vector3.Distance(foe.transform.position,p.transform.position);
                    bool inRange=e.ability=="arcane_bolt"?gap<14:e.ability=="shield_bash"?gap<2.2f:true;
                    if(e.ability=="healing_light" && life.CurrentHealth>=life.maxHealth)life.TakeDamage(30);
                    if(inRange && fight.ReadyToCast && caster.Unusable(start)==null)
                    {
                        int before=foe.Life.CurrentHealth,mine=life.CurrentHealth;
                        if(caster.TryCast(0))
                        {
                            for(int k=0;k<45;k++){Aim();yield return null;}
                            used=caster.Casts>casts;
                            abilityHurt=e.ability=="healing_light"?life.CurrentHealth-mine:before-(foe?foe.Life.CurrentHealth:0);
                        }
                    }
                    yield return null;
                }
                Ok(used && (e.school==AbilityCategory.Martial?fight.Stamina<stamina0:fight.Mana<mana0),$"{e.preset}: {start.displayName} can be used in a fight and spends {(e.school==AbilityCategory.Martial?"stamina":"mana")} ({caster.Unusable(start)})");
                Ok(abilityHurt>0 || (e.ability=="shield_bash" && foe && foe.posture.Value>0),$"{e.preset}: {start.displayName} has its effect ({(e.ability=="healing_light"?"healed ":"dealt ")}{abilityHurt})");
                // Then the weapon until the partner is beaten or the player has to yield.
                int swings=0,guards=0;var foeLife=foe.Life;
                for(int i=0;i<2400 && foe && !foeLife.IsDead && hub.BoutActive;i++)
                {
                    Aim();
                    float gap=Vector3.Distance(foe.transform.position,p.transform.position);
                    bool threat=(foe.State==HuntState.Prepare || foe.State==HuntState.Active) && gap<4;
                    if(threat && fight.Attack==null){if(!fight.Guarding && fight.Guard(true))guards++;}
                    else
                    {
                        if(fight.Guarding)fight.Guard(false);
                        if(gap<=weapon.reach*.9f && fight.Attack==null && fight.Request(false))swings++;
                    }
                    if(e.ability=="arcane_bolt" && gap>3 && !threat && fight.ReadyToCast && caster.Unusable(start)==null)caster.TryCast(0);
                    yield return null;
                }
                if(fight.Guarding)fight.Guard(false);
                bool won=foeLife.IsDead;
                foreach(var _ in TrialWait.Until(()=>!hub.BoutActive,200/30f))yield return null;
                Debug.Log($"SK preset {e.preset} bout: scavenger {foeHp} hp, won {won} in {Time.time-t0:F1}s, swings {swings}, guards {guards}, casts {caster.Casts-casts}, player hp {hp0}->{life.CurrentHealth}, result '{hub.LastBout}'");
                Ok(won && !life.IsDead && hub.LastBout.StartsWith("Bout won"),$"{e.preset}: beats a Scavenger alone in {Time.time-t0:F1}s with the starting kit ({swings} swings, {guards} guards, {caster.Casts-casts} casts; {hub.LastBout})");
                foreach(var _ in TrialWait.Until(()=>!hub.BoutActive,200/30f))yield return null;
                if(hub.BoutActive)hub.Ring();
                for(int i=0;i<10;i++)yield return null;
            }
            // Later growth: any preset learns and equips the other schools.
            foreach(var id in e.others)Ok(CharacterSkills.Learn(id,out _) && CharacterSkills.Knows(id),$"{e.preset}: learns {AbilityLibrary.Get(id).displayName} ({AbilityLibrary.Get(id).category})");
            Ok(CharacterSkills.Equip(0,e.others[0],out _) && CharacterSkills.Slot(0)==e.others[0] && Enumerable.Range(0,CharacterSkills.Slots).Count(s=>CharacterSkills.Slot(s)!=null)==3,$"{e.preset}: equips them alongside the first");
        }
        // Independent inventory ownership: a second body's pack is its own.
        {
            var second=new GameObject("Second delver");
            var pack=second.AddComponent<Inventory>();pack.capacity=bag.capacity;pack.baseMaxWeight=bag.baseMaxWeight;
            for(int i=0;i<2;i++)yield return null;
            int mine=bag.items.Count(i=>i!=null && i.definition),theirs=pack.items.Count(i=>i!=null && i.definition);
            var staff=Resources.Load<ItemDefinition>("Loadout/Staff");
            bool gave=pack.AddItem(staff.Create());
            Ok(gave && pack.items.Count(i=>i!=null && i.definition)==theirs+1 && bag.items.Count(i=>i!=null && i.definition)==mine && !ReferenceEquals(pack.items,bag.items),$"another delver's pack is separate: what one receives the other does not (gave {gave}, theirs {pack.items.Count(i=>i!=null && i.definition)}, mine {mine}->{bag.items.Count(i=>i!=null && i.definition)})");
            Object.Destroy(second);
        }
        CharacterSkills.ResetCharacter();
    }

    static IEnumerator CampaignRun()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var fight=p.GetComponent<CombatController>();
        var bag=p.GetComponent<Inventory>();
        var life=p.GetComponent<Health>();
        var run=RunManager.Instance;
        foreach(var _ in TrialWait.Seconds(1f))yield return null;
        StartingArmory.Enabled=false; // these checks cover the presets' own kits (the Armory has ArmoryCheck)
        bag.ClearItems();
        CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out _);
        for(int i=0;i<5;i++)yield return null;
        int hp0=life.maxHealth;float mana0=fight.MaxMana,stamina0=fight.MaxStamina;
        // A failed campaign first: recognised as failed, no reward.
        var quota=typeof(RunManager).GetField("currentQuotaValue",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var resolved=typeof(RunManager).GetField("cycleResolved",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var fresh=typeof(RunManager).GetMethod("PrepareFreshCycleState",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        Ok(quota!=null && resolved!=null && fresh!=null,"the run manager's campaign state is reachable");
        fresh.Invoke(run,null);
        quota.SetValue(run,run.quotaTarget-1);
        run.ResolveCycleAtGuildExit();
        Ok(run.CycleResolved && !run.LastCycleSucceeded && CharacterProgress.Earned==CharacterProgress.StartPoints && CharacterProgress.Unspent==CharacterProgress.StartPoints,$"one short of the quota is a failure with no points ({run.CycleSummary})");
        // A legitimate success: the quota is met at the guild door.
        fresh.Invoke(run,null);
        quota.SetValue(run,run.quotaTarget);
        run.ResolveCycleAtGuildExit();
        Ok(run.CycleResolved && run.LastCycleSucceeded && run.CycleSummary.Contains("Quota met"),$"meeting the quota is recognised ({run.CycleSummary})");
        Ok(CharacterProgress.Earned==CharacterProgress.StartPoints+CharacterProgress.CampaignReward && CharacterProgress.Unspent==CharacterProgress.StartPoints+CharacterProgress.CampaignReward,$"it grants {CharacterProgress.CampaignReward} attribute points");
        // One-time issuance.
        run.ResolveCycleAtGuildExit();
        resolved.SetValue(run,false);
        run.ResolveCycleAtGuildExit();
        Ok(CharacterProgress.Earned==CharacterProgress.StartPoints+CharacterProgress.CampaignReward && !CharacterSkills.AwardCampaign(run.RewardToken,CharacterProgress.CampaignReward,out _),"resolving the same campaign again grants nothing");
        // Individual eligibility: another character on another machine claims the same campaign once for itself.
        string token=run.RewardToken;
        CharacterSkills.StorageKey=Store+".Second";
        CharacterSkills.ResetCharacter();
        bool second=CharacterSkills.AwardCampaign(token,CharacterProgress.CampaignReward,out _),twice=CharacterSkills.AwardCampaign(token,CharacterProgress.CampaignReward,out _);
        Ok(second && !twice && CharacterProgress.Earned==CharacterProgress.CampaignReward,"a second character is rewarded for the same campaign, once, on its own record");
        CharacterSkills.ResetCharacter();
        CharacterSkills.StorageKey=Store;
        Ok(CharacterProgress.Earned==CharacterProgress.StartPoints+CharacterProgress.CampaignReward && CharacterSkills.Preset==StartingPreset.Knight,"and the first character's record is untouched by it");
        // Allocation and derived statistics.
        var add=new int[CharacterStats.Count];
        add[(int)CharacterStats.Attribute.Vitality]=2;add[(int)CharacterStats.Attribute.Intelligence]=2;add[(int)CharacterStats.Attribute.Endurance]=1;
        var over=new int[CharacterStats.Count];over[0]=CharacterProgress.StartPoints+CharacterProgress.CampaignReward+1;
        Ok(!CharacterSkills.Allocate(over,out _) && CharacterProgress.Unspent==CharacterProgress.StartPoints+CharacterProgress.CampaignReward,"more points than earned cannot be spent");
        Ok(CharacterSkills.Allocate(add,out _) && CharacterProgress.Unspent==CharacterProgress.StartPoints+CharacterProgress.CampaignReward-5 && CharacterProgress.Allocated((int)CharacterStats.Attribute.Vitality)==2,"five points are allocated as planned");
        for(int i=0;i<8;i++)yield return null;
        Debug.Log($"SK campaign derived hp {hp0}->{life.maxHealth} mana {mana0:0}->{fight.MaxMana:0} stamina {stamina0:0}->{fight.MaxStamina:0}");
        Ok(life.maxHealth>hp0 && fight.MaxMana>mana0 && fight.MaxStamina>stamina0,$"health, mana and stamina rise with them ({hp0}->{life.maxHealth}, {mana0:0}->{fight.MaxMana:0}, {stamina0:0}->{fight.MaxStamina:0})");
        int hp1=life.maxHealth;
        // Persistence: the record is read back from storage.
        CharacterSkills.StorageKey=Store;
        Ok(CharacterProgress.Earned==CharacterProgress.StartPoints+CharacterProgress.CampaignReward && CharacterProgress.Allocated((int)CharacterStats.Attribute.Intelligence)==2 && CharacterSkills.Knows("shield_bash") && CharacterSkills.Preset==StartingPreset.Knight,"after a reload from storage the character is the same");
        // Death: the body dies, the character keeps what it earned.
        life.Invulnerable=false;
        life.TakeDamage(999999);
        for(int i=0;i<10;i++)yield return null;
        Ok(life.IsDead && CharacterProgress.Earned==CharacterProgress.StartPoints+CharacterProgress.CampaignReward && CharacterProgress.Allocated((int)CharacterStats.Attribute.Vitality)==2 && CharacterSkills.Knows("shield_bash"),"death takes no points, attributes or abilities");
        // What a dead return to camp does: guild stat bonuses are lost (the existing rule), the character is not.
        typeof(RunManager).GetMethod("ResetPersistentStatBonuses",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(run,null);
        life.Revive(1);life.RestoreFullHealth();
        for(int i=0;i<8;i++)yield return null;
        Ok(life.maxHealth==hp1,"and the derived health is the same after returning");
        // Respecialisation: only at the guild, for a price, never creating points.
        bag.AddGold(CharacterProgress.RespecPrice);
        Ok(!CharacterSkills.Respec(bag,out var where) && CharacterProgress.Unspent==CharacterProgress.StartPoints+CharacterProgress.CampaignReward-5,$"attributes are not redistributed at camp ({where})");
        // A new campaign rewards again; a failed one does not.
        fresh.Invoke(run,null);
        quota.SetValue(run,run.quotaTarget+50);
        run.ResolveCycleAtGuildExit();
        Ok(CharacterProgress.Earned==CharacterProgress.StartPoints+2*CharacterProgress.CampaignReward && CharacterProgress.Unspent==CharacterProgress.StartPoints+2*CharacterProgress.CampaignReward-5 && run.RewardToken!=token,"the next campaign has its own reward");
        fresh.Invoke(run,null);
        CharacterSkills.ResetCharacter();
    }
}
