using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 29: the journal records an expedition from play. One dungeon: walk through rooms, meet and fell a
// creature, pick something up, leave; then read the recap, the bestiary entry and the archive.
//   -executeMethod JournalCheck.Run   prints "JOURNAL results N checks, M failures"
[InitializeOnLoad]
public static class JournalCheck
{
    const string Key="Dungeon.JournalCheck";
    static int checks,fails;
    static IEnumerator job;
    static JournalCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("JOURNAL FAIL "+what);}else Debug.Log("JOURNAL ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"JOURNAL results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static void Put(Component who,Vector3 at)
    {
        var cc=who.GetComponent<CharacterController>();
        if(cc)cc.enabled=false;who.transform.position=at;if(cc)cc.enabled=true;
    }
    static System.Collections.Generic.IEnumerable<object> Wait(float seconds){for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        ExpeditionJournal.ResetJournal();
        foreach(var _ in Wait(1.5f))yield return null;
        var w=KistaWorld.Live;var me=DungeonParty.Local<PlayerAttack>();
        me.GetComponent<Health>().ConfigureState(9000,9000,false);
        Ok(ExpeditionJournal.Current!=null && ExpeditionJournal.Current.expedition==w.plan.expedition,"an expedition begins a fresh recap");
        // Walk the first rooms.
        var rooms=w.Rooms;
        for(int i=0;i<Mathf.Min(4,rooms.Length);i++){Put(me,rooms[i].position+Vector3.up*.3f);foreach(var _ in Wait(.6f))yield return null;}
        Ok(ExpeditionJournal.Current.rooms>=3,$"rooms entered are counted ({ExpeditionJournal.Current.rooms})");
        // Meet a creature and fell it.
        var spot=rooms[Mathf.Min(2,rooms.Length-1)].position;
        var den=HuntSpawner.Place(Tribe.Scavenger,spot+Vector3.right*2,w.transform);
        den.monster=Resources.LoadAll<MonsterDefinition>("Hunt").First(m=>m.tribe==Tribe.Scavenger);den.triggerDistance=40;
        Put(me,spot+Vector3.up*.3f);
        MonsterBrain brain=null;
        for(float end=Time.realtimeSinceStartup+8;Time.realtimeSinceStartup<end && !brain;)
        {brain=MonsterBrain.All.FirstOrDefault(b=>b && b.data && b.data.tribe==Tribe.Scavenger && (b.transform.position-spot).magnitude<12);yield return null;}
        Ok(brain,"a creature comes out of the den");
        if(brain)
        {
            foreach(var _ in Wait(1))yield return null;
            var entry=ExpeditionJournal.Beasts.FirstOrDefault(b=>b.id=="Scavenger");
            Ok(entry!=null && entry.seen>=1 && entry.habitat.Contains("Kista"),$"meeting it opens its bestiary entry with where it lives ({entry?.habitat})");
            Ok(entry!=null && entry.felled==0 && entry.materials.Count==0,"nothing more is known yet: not felled, nothing carved");
            brain.Life.ReceiveHit(99999,me.transform.position);
            foreach(var _ in Wait(.6f))yield return null;
            Ok(entry!=null && entry.felled==1 && ExpeditionJournal.Current.felled>=1,$"felling it is recorded in the entry and the recap ({ExpeditionJournal.Current.felled})");
        }
        // Pick up a find.
        var bag=me.GetComponent<Inventory>();
        var find=Resources.Load<ItemDefinition>("Kista/RoyalSignet");
        bag.AddItem(find.Create());
        foreach(var _ in Wait(.6f))yield return null;
        Ok(ExpeditionJournal.Current.carried>=1 && ExpeditionJournal.Archive.Any(a=>a.Contains(find.displayName)),$"a find goes into the recap and the archive ({string.Join(", ",ExpeditionJournal.Archive)})");
        // Leave: the recap is kept.
        UnityEngine.Object.Destroy(w.gameObject);
        foreach(var _ in Wait(1))yield return null;
        var last=ExpeditionJournal.Last;
        Ok(ExpeditionJournal.Current==null && last!=null && last.outcome=="Extracted" && last.rooms>=3 && last.felled>=1 && last.carried>=1,
            $"leaving closes the recap with real figures: {last?.outcome}, {last?.rooms} rooms, {last?.felled} felled, {last?.carried} carried worth {last?.carriedValue} g");
        Ok(ExpeditionJournal.Open,"the journal opens on the recap when the expedition ends");
        // Kept across sessions.
        var saved=PlayerPrefs.GetString(ExpeditionJournal.StorageKey,"");
        Ok(saved.Contains("Scavenger") && saved.Contains(find.displayName),"the bestiary and archive are saved");
        ExpeditionJournal.ResetJournal();
    }
}
