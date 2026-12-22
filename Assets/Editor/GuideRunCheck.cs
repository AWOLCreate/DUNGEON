using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Three stops 6B: a fresh character's first loop, led by the marks alone. Whoever plays here knows nothing but
// FirstSteps.Target(): it goes to the thing marked, opens that stop and takes the row the glyph names, until the first
// turn-in. Between marks it only does what a new player would do unasked: walk in, fell a creature, pick up what falls.
//   -executeMethod GuideRunCheck.Run   prints "GUIDERUN results N checks, M failures"
[InitializeOnLoad]
public static class GuideRunCheck
{
    const string Key="Dungeon.GuideRunCheck";
    static int count,errors;static IEnumerator<object> job;static int guidance;
    static GuideRunCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("GUIDERUN FAIL "+what);}else Debug.Log("GUIDERUN ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",11);
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static readonly Dictionary<string,string> was=new();
    static void Keys(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){was[name]=get();set("Dungeon.GuideRunTest."+name);}else if(was.TryGetValue(name,out var v))set(v);}
        K("Skills",()=>CharacterSkills.StorageKey,v=>CharacterSkills.UseStore(v));
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>{ExpeditionJournal.StorageKey=v;ExpeditionJournal.ResetJournal();});
        K("Caravan",()=>CaravanWorks.StorageKey,v=>CaravanWorks.StorageKey=v);
        K("Bosses",()=>BossVariants.StorageKey,v=>BossVariants.StorageKey=v);
        K("Contracts",()=>GuildContracts.StorageKey,v=>{GuildContracts.StorageKey=v;GuildContracts.Reload();});
        K("Look",()=>Appearance.StorageKey,v=>Appearance.StorageKey=v);
        K("Difficulty",()=>ExpeditionDifficulty.StorageKey,v=>ExpeditionDifficulty.StorageKey=v);
    }
    static void Clean(){foreach(var (k,_) in SaveVault.Stores().ToList())PlayerPrefs.DeleteKey(k);GuildStanding.ResetStanding();ExpeditionJournal.ResetJournal();GuildContracts.Forget();CharacterSkills.ResetCharacter();StartingArmory.Forget();FirstSteps.Reset();}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){guidance=(int)GameSettings.Guidance;Keys(true);Clean();GameSettings.Guidance=GameSettings.Guide.Markers;StartingArmory.Enabled=true;}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        try{Clean();Keys(false);GameSettings.Guidance=(GameSettings.Guide)guidance;}catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");EditorApplication.update-=Tick;
        Debug.Log($"GUIDERUN results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    static string Scene=>SceneManager.GetActiveScene().name;
    static void Put(Vector3 at){var c=Me.GetComponent<CharacterController>();c.enabled=false;Me.transform.position=at;c.enabled=true;Physics.SyncTransforms();}
    // Beside the marked thing, on the side the player came from.
    static void Near(Vector3 at,float off=1.5f)
    {
        var from=Me.transform.position-at;from.y=0;if(from.sqrMagnitude<.01f)from=Vector3.back;
        var to=at+from.normalized*Mathf.Min(off,from.magnitude);to.y=Me.transform.position.y;Put(to);
    }
    static IEnumerable<object> Arrive(string scene)
    {
        foreach(var _ in TrialWait.RealUntil(()=>Scene==scene && Me,60f))yield return null;
        foreach(var _ in TrialWait.Seconds(1.5f))yield return null;
        ExpeditionJournal.Shut();
        if(Me)Me.GetComponent<Health>().Invulnerable=true;
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in Arrive("CampScene"))yield return null;
        var seen=new List<string>();float end=Time.realtimeSinceStartup+110;int boxes=FirstSteps.Boxes,waited=0;
        while(FirstSteps.Reached!=FirstSteps.Stage.Done && Time.realtimeSinceStartup<end)
        {
            var t=FirstSteps.Target();string scene=Scene;var bag=Me.GetComponent<Inventory>();var menu=HubMenu.For(Me);
            if(t.glyph!=null && (seen.Count==0 || seen[^1]!=scene+":"+t.glyph)){seen.Add(scene+":"+t.glyph);Debug.Log($"GUIDERUN mark {scene} {t.glyph}, day {RunManager.Instance.currentDay}");}
            switch(t.glyph)
            {
                case "glyph_journal":
                    Near(t.at);CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out _);StartingArmory.Claim(StartingArmory.Suggest(StartingPreset.Knight),bag,out _);break;
                case "glyph_expedition":
                    Near(t.at);foreach(var _ in Use(StopKind.Table,"dungeon"))yield return null;
                    if(ExpeditionTable.Reading){ExpeditionTable.Current.Confirm();foreach(var _ in Arrive("DungeonScene"))yield return null;}break;
                case "glyph_guild":
                    Near(t.at);foreach(var _ in Use(StopKind.Table,"guild"))yield return null;foreach(var _ in Arrive("GuildScene"))yield return null;break;
                case "glyph_carve":
                    Near(t.at,1);foreach(var c in UnityEngine.Object.FindObjectsByType<Carvable>(FindObjectsSortMode.None).Where(c=>c.CanCarve && Vector3.Distance(c.transform.position,t.at)<3))c.Carve();
                    foreach(var _ in TrialWait.Seconds(1f))yield return null;
                    foreach(var l in UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>Vector3.Distance(l.transform.position,Me.transform.position)<4))if(bag.AddItem(l.GetData()))l.Pickup();
                    break;
                case "glyph_leave":
                    Near(t.at,1);UnityEngine.Object.FindObjectsByType<DungeonDoorInteractable>(FindObjectsSortMode.None).OrderBy(d=>Vector3.Distance(d.transform.position,t.at)).First().Use(Me.gameObject);break;
                case "glyph_caravan":Put(new Vector3(t.at.x,Me.transform.position.y+.6f,t.at.z));break;
                case "glyph_bell":
                    foreach(var _ in Use(StopKind.Leave,"camp"))yield return null;foreach(var _ in Arrive("CampScene"))yield return null;break;
                case "glyph_deliver":
                    Put(new Vector3(t.at.x,Me.transform.position.y,t.at.z-1.2f));
                    for(int i=bag.items.Count-1;i>=0;i--)if(!bag.items[i].equipped && bag.items[i].value>0)bag.Drop(i,bag.items[i].quantity,new Vector3(t.at.x,Me.transform.position.y+.4f,t.at.z));
                    foreach(var _ in TrialWait.Seconds(1f))yield return null;break;
                case "glyph_pay":Near(t.at);foreach(var _ in Use(StopKind.Counter,"turnin"))yield return null;break;
                default:
                    // No mark: what a new player does unasked in the dungeon.
                    if(scene=="DungeonScene" && FirstSteps.Reached==FirstSteps.Stage.Carve)
                    {
                        if(!FirstSteps.Underground(Me.transform.position)){
                            // Out of the wagon on foot first: a body that is lifted out never tells it that it has left.
                            for(int i=0;i<60;i++){Me.GetComponent<CharacterController>().Move(new Vector3(0,-.02f,.15f));yield return null;}
                            UnityEngine.Object.FindObjectsByType<DungeonDoorInteractable>(FindObjectsSortMode.None).First(d=>!d.Out).Use(Me.gameObject);break;}
                        var beast=UnityEngine.Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,Me.transform.position+Me.transform.forward*3,Quaternion.identity).GetComponent<MonsterBrain>();
                        foreach(var _ in TrialWait.Seconds(.4f))yield return null;
                        beast.Life.ReceiveHit(new CombatImpact(Me.transform,beast.transform.position+Vector3.up,"check","slash",9999,0,0));
                        foreach(var _ in TrialWait.Seconds(3f))yield return null;
                    }
                    else if(scene=="DungeonScene" && FirstSteps.Astray>5 && FirstSteps.Astray<FirstSteps.AstrayFor){waited++;FirstSteps.Astray=FirstSteps.AstrayFor;} // the 45 seconds, not sat through
                    break;
            }
            foreach(var _ in TrialWait.Seconds(.4f))yield return null;
        }
        Ok(FirstSteps.Reached==FirstSteps.Stage.Done,$"the marks alone lead a fresh character to the first turn-in ({FirstSteps.Reached}, day {RunManager.Instance.currentDay}, {Scene})");
        string way=string.Join(" > ",seen);
        Ok(seen.Count>=8,"the way shown: "+way);
        Ok(waited<=1,"the way out was marked once it was needed");
        Ok(FirstSteps.Boxes==boxes,"and no box of words was drawn");
    }
    static IEnumerable<object> Use(StopKind kind,string row)
    {
        var menu=HubMenu.For(Me);
        foreach(var _ in TrialWait.RealUntil(()=>menu.IsOpen || menu.Open(HubStop.Of(kind)),6f))yield return null;
        foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        bool ok=menu.Choose(row);
        yield return null;
        if(menu && menu.Asking)menu.Answer(true);
        Debug.Log($"GUIDERUN {kind} {row}: {ok} {(menu?menu.Notice:"")}");
        foreach(var _ in TrialWait.Seconds(.4f))yield return null;
        if(menu && menu.IsOpen && Scene!="DungeonScene")menu.Leave();
    }
}
