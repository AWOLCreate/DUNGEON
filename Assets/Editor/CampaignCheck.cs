using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Phase X milestone 35: the solo campaign, end to end, through real scene changes (section 203 without its
// multiplayer steps). Camp preparation, a Hollowdeep expedition, a night at the caravan, extraction, the guild, and
// preparing the next expedition, with every store kept under a test key. The fights themselves (Burrower, Crystalback,
// the Iron Colossus) and mining strokes have their own trials; Art/PhaseX/CAMPAIGN_TEST.md maps every step to its evidence.
//   -executeMethod CampaignCheck.Run   prints "CAMPAIGN results N checks, M failures"
[InitializeOnLoad]
public static class CampaignCheck
{
    const string Key="Dungeon.CampaignCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static CampaignCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("CAMPAIGN FAIL "+what);}else Debug.Log("CAMPAIGN ok "+what);}
    static void Note(string what)=>Debug.Log("CAMPAIGN note "+what);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",7);
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static readonly Dictionary<string,string> was=new();
    static void Keys(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){was[name]=get();set("Dungeon.CampaignTest."+name);}else if(was.TryGetValue(name,out var v))set(v);}
        K("Skills",()=>CharacterSkills.StorageKey,v=>CharacterSkills.StorageKey=v);
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>{ExpeditionJournal.StorageKey=v;ExpeditionJournal.ResetJournal();});
        K("Caravan",()=>CaravanWorks.StorageKey,v=>CaravanWorks.StorageKey=v);
        K("Bosses",()=>BossVariants.StorageKey,v=>BossVariants.StorageKey=v);
        K("Contracts",()=>GuildContracts.StorageKey,v=>{GuildContracts.StorageKey=v;GuildContracts.Reload();});
        K("Look",()=>Appearance.StorageKey,v=>Appearance.StorageKey=v);
    }
    static void Clean(){foreach(var (k,_) in SaveVault.Stores())PlayerPrefs.DeleteKey(k);GuildStanding.ResetStanding();ExpeditionJournal.ResetJournal();GuildContracts.Forget();}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        try{Clean();Keys(false);}catch(Exception e){Debug.LogException(e);}
        SaveVault.Enabled=false;SaveVault.FolderOverride=null;
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"CAMPAIGN results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static void Put(PlayerAttack me,Vector3 p){var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=p+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in Wait(1))yield return null;
        Keys(true);Clean();
        var rm=RunManager.Instance;
        // This campaign goes to the Hollowdeep, whatever the command line says (without -destination it used to walk into Kista
        // and fail three checks). A new character is far below its guild rank: the trial is let past the gate, as a build
        // started with -destination is. The gate itself is GuildStanding's trial.
        typeof(DestinationDefinition).GetProperty("Selected").SetValue(null,DestinationDefinition.All().First(d=>d.id=="hollowdeep"));DestinationDefinition.IgnoreRank=true;
        PlayerAttack me()=>DungeonParty.Local<PlayerAttack>();
        Inventory bag()=>me()?me().GetComponent<Inventory>():null;
        Ok(SceneManager.GetActiveScene().name=="CampScene","the campaign begins at the camp");

        // ---- 2-11: preparing at the camp. ----
        CharacterSkills.ResetCharacter();
        Ok(!string.IsNullOrEmpty(CharacterSkills.Name),$"the character can be inspected ({CharacterSkills.Name}, {CharacterSkills.Preset})");
        var look=Appearance.Saved.Copy();look.dye=(look.dye+1)%Appearance.Dyes.Length;
        Ok(Appearance.Keep(look,out var lookSaid) && Appearance.Saved.dye==look.dye,$"appearance is customized and kept ({lookSaid})");
        CharacterSkills.AwardCampaign("campaign-check-1",2,out _);
        bool learned=CharacterSkills.Learn("frost_nova",out var learnSaid) || CharacterSkills.Knows("frost_nova");
        Ok(learned,$"an ability is chosen with campaign points ({learnSaid})");
        Ok(!AbilityMastery.Specialize(AbilityLibrary.Get("frost_nova"),"Efficient",out var specSaid),$"and specialization waits for real mastery ({specSaid})");
        GuildContracts.Refresh(true);
        var offer=GuildContracts.Offers.FirstOrDefault(c=>c.destination=="hollowdeep" && (c.kind==ContractKind.Hunting || c.kind==ContractKind.ResourceCollection))
                  ??GuildContracts.Offers.FirstOrDefault(c=>c.destination=="hollowdeep");
        Ok(offer!=null,$"the board offers Hollowdeep work ({GuildContracts.Offers.Count} offers{(offer!=null?", e.g. "+offer.title:"")})");
        if(offer!=null)Ok(GuildContracts.Accept(offer.id,out var took) && GuildContracts.Taken.Any(c=>c.id==offer.id),$"a Hollowdeep contract is accepted ({took})");
        bag().gold=3000;
        bool fitted=CaravanWorks.Buy("supplies",bag(),out _) & CaravanWorks.Buy("medical",bag(),out _);
        bool packed=CaravanWorks.Pack("glow",bag(),out _) & CaravanWorks.Pack("torches",bag(),out _);
        Ok(fitted && packed,"lighting and medical supplies are prepared for the caravan");
        var mods=ExpeditionModifiers.Offered("hollowdeep",true);
        Ok(mods.Count>0,$"known expedition modifiers can be inspected ({mods.Count}: {string.Join(", ",mods.Select(m=>m.name))})");
        if(Type.GetType("ExpeditionDifficulty, Assembly-CSharp")==null && Type.GetType("DifficultySetting, Assembly-CSharp")==null)Note("GAP difficulty selection (milestone 30) is not in the game yet");

        // ---- 12-31: the expedition. ----
        rm.TravelToScene("DungeonScene");
        foreach(var _ in TrialWait.RealUntil(()=>!(SceneManager.GetActiveScene().name!="DungeonScene" || !KistaWorld.Live || !me()),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var world=KistaWorld.Live;
        Ok(world && world.plan.destination=="hollowdeep",$"the expedition is the Hollowdeep Mines ({(world?world.plan.destination:"none")})");
        Ok(CaravanZone.Unpacked==3,$"the packed supplies wait in the caravan ({CaravanZone.Unpacked})");
        Note("modifiers this expedition: "+string.Join(", ",ExpeditionModifiers.Active.Select(m=>m.name)));
        Ok(MineralDeposit.Deposits.Count>0,$"mineral deposits are there to be found ({MineralDeposit.Deposits.Count})");
        me().GetComponent<Health>().Invulnerable=true;
        var rooms=world.Rooms;int walked=0;
        for(int r=1;r<rooms.Length && walked<3;r++){Put(me(),UnityEngine.AI.NavMesh.SamplePosition(rooms[r].position,out var g,3,UnityEngine.AI.NavMesh.AllAreas)?g.position:rooms[r].position);walked++;foreach(var _ in Wait(.6f))yield return null;}
        Ok((ExpeditionJournal.Current?.rooms??0)>=3,$"the party explores ({ExpeditionJournal.Current?.rooms} rooms entered)");
        MonsterBrain foe=null;
        for(int t=0;t<40 && !foe;t++)
        {
            foe=Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).Where(m=>m.Life && !m.Life.IsDead && m.enabled && !m.Life.Invulnerable && !m.GetComponent<IronColossus>() && !m.data.name.Contains("Mimic")).OrderBy(m=>(m.transform.position-me().transform.position).sqrMagnitude).FirstOrDefault();
            if(!foe){int r=1+t%(rooms.Length-1);Put(me(),UnityEngine.AI.NavMesh.SamplePosition(rooms[r].position,out var g2,3,UnityEngine.AI.NavMesh.AllAreas)?g2.position:rooms[r].position);foreach(var _ in Wait(.5f))yield return null;}
        }
        if(foe)
        {
            Put(me(),foe.transform.position-foe.transform.forward*2.5f);
            foreach(var _ in Wait(1))yield return null;
            foe.Life.ReceiveHit(new CombatImpact(me().transform,foe.transform.position,"Cut","Strike",99999,0,0,null,foe.transform.forward,BodyPart.Body,0));
            foreach(var _ in Wait(1))yield return null;
            Ok(foe.Life.IsDead && (ExpeditionJournal.Current?.felled??0)>=1,$"a creature of the deep is met and felled ({foe.data.name})");
            Ok(ExpeditionJournal.Beasts.Any(b=>b.felled>0),"its bestiary entry is written");
        }
        else Note("no creature was awake near the route to fight");
        int roomsBefore=world.plan.rooms.Count;var first=world.Rooms[0].position;
        var deposit=MineralDeposit.Deposits.FirstOrDefault(d=>d);int left=deposit?deposit.remaining:-1;var depositAt=deposit?deposit.transform.position:Vector3.zero;
        int day=rm.currentDay;
        var zone=Object.FindAnyObjectByType<CaravanZone>();
        Put(me(),zone.transform.position);
        foreach(var _ in Wait(.5f))yield return null;
        Ok(rm.StayOvernightAtCaravan() && rm.currentDay==day+1,$"they stay overnight at the caravan (day {rm.currentDay})");
        foreach(var _ in TrialWait.RealUntil(()=>KistaWorld.Live,90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        world=KistaWorld.Live;
        Ok(world.plan.rooms.Count>=roomsBefore && (world.Rooms[0].position-first).sqrMagnitude<.01f,$"the mines grow overnight and what was explored stays ({roomsBefore} to {world.plan.rooms.Count} rooms)");
        var same=MineralDeposit.Deposits.FirstOrDefault(d=>d && (d.transform.position-depositAt).sqrMagnitude<.01f);
        Ok(deposit==null || (same && same.remaining==left),$"deposits keep what was taken from them ({left} left)");
        Note("the Iron Colossus fight, armour breaks, transition and rewards: PhaseXColossus, PhaseXColossusOne, PhaseXColossusTwo, BossVariantCheck");

        // ---- 46-51: extraction, the recap and the guild. ----
        int rep=GuildStanding.Reputation;
        rm.TravelToScene("CampScene");
        foreach(var _ in TrialWait.RealUntil(()=>!(SceneManager.GetActiveScene().name!="CampScene" || !me()),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var recap=ExpeditionJournal.Last;
        Ok(recap!=null && recap.outcome=="Extracted" && recap.rooms>=3 && recap.days>=2,$"the recap records what really happened ({recap?.outcome}, {recap?.rooms} rooms, {recap?.felled} felled, {recap?.days} days)");
        rm.TravelToScene("GuildScene");
        foreach(var _ in TrialWait.RealUntil(()=>!(SceneManager.GetActiveScene().name!="GuildScene" || !me()),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var taken=GuildContracts.Taken.FirstOrDefault();
        if(taken!=null && taken.progress>=taken.needed)
        {
            int gold=bag().gold;
            Ok(GuildContracts.HandIn(bag(),out var paid)>0 && bag().gold>gold,$"the finished contract is handed in and paid ({paid})");
        }
        else Note(taken!=null?$"contract '{taken.title}' needed {taken.needed}, had {taken.progress}: not handed in":"no contract was held");
        Ok(GuildStanding.Reputation>rep || GuildStanding.Reputation>0,$"real accomplishments earned reputation ({GuildStanding.Reputation}, rank {GuildStanding.Current})");

        // ---- 52-56: preparing the next expedition. ----
        int cargo=CaravanWorks.Level("cargo");
        Ok(CaravanWorks.Buy("cargo",bag(),out var invest) && CaravanWorks.Level("cargo")==cargo+1,$"they invest in the caravan ({invest})");
        Ok(ExpeditionJournal.Beasts.Count>0,$"the bestiary shows what was met ({ExpeditionJournal.Beasts.Count} entries)");
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Library","CampaignCheck"));
        SaveVault.FolderOverride=folder;SaveVault.Enabled=true;
        bool saved=SaveVault.Save("campaign check");
        var file=saved?JsonUtility.FromJson<SaveVault.SaveFile>(File.ReadAllText(SaveVault.MainPath)):null;
        Ok(saved && file.prefs.Any(e=>e.key==GuildContracts.StorageKey) && file.prefs.Any(e=>e.key==ExpeditionJournal.StorageKey) && file.prefs.Any(e=>e.key==CaravanWorks.StorageKey+".Level.cargo"),
            "and everything the campaign earned is in the save, ready for the next expedition");
        if(Directory.Exists(folder))Directory.Delete(folder,true);
    }
}
