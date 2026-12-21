using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 30 (sections 151-155): expedition difficulty.
//   -executeMethod DifficultyCheck.Run   prints "DIFFICULTY results N checks, M failures"
[InitializeOnLoad]
public static class DifficultyCheck
{
    const string Key="Dungeon.DifficultyCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static DifficultyCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("DIFFICULTY FAIL "+what);}else Debug.Log("DIFFICULTY ok "+what);}
    static void Keys()
    {
        GuildStanding.StorageKey="Dungeon.Guild.Test";BossVariants.StorageKey="Dungeon.Bosses.Test";ExpeditionDifficulty.StorageKey="Dungeon.Difficulty.Test";
    }
    static void Rep(int r)=>PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",r);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        Keys();
        GuildStanding.ResetStanding();BossVariants.Records.Forget();PlayerPrefs.DeleteKey(ExpeditionDifficulty.StorageKey+".Chosen");
        var T=typeof(ExpeditionDifficulty.Tier);
        bool Open(ExpeditionDifficulty.Tier t)=>ExpeditionDifficulty.Unlocked(t,out _);
        // ---- The table of section 153, and what else each tier changes. ----
        var r=ExpeditionDifficulty.Rules;
        Ok(r.Length==5 && r.Select(x=>x.name).SequenceEqual(new[]{"Novice","Adventurer","Veteran","Elite","Nightmare"}),"five tiers, Novice to Nightmare");
        Ok(r.Select(x=>(x.damage,x.health,x.reward)).SequenceEqual(new[]{(1f,1f,1f),(1.15f,1.1f,1.2f),(1.35f,1.25f,1.5f),(1.6f,1.45f,2f),(1.9f,1.65f,2.75f)}),"damage, health and reward follow the provisional table");
        bool conditions=true;for(int i=1;i<r.Length;i++){var a=r[i-1].effects;var b=r[i].effects;conditions&=b.creatures>a.creatures && b.nightDanger>a.nightDanger && b.lights<a.lights && b.supernatural>a.supernatural && b.royal>a.royal;}
        Ok(conditions,"each tier changes the expedition itself: more dens and night danger, fewer fires, more rare and supernatural encounters");
        // ---- Unlocking. ----
        Ok(Open(ExpeditionDifficulty.Tier.Novice) && !Open(ExpeditionDifficulty.Tier.Adventurer),"a new character has Novice only");
        Rep(40);
        Ok(Open(ExpeditionDifficulty.Tier.Adventurer) && !Open(ExpeditionDifficulty.Tier.Veteran),"rank E opens Adventurer");
        Rep(100);
        ExpeditionDifficulty.Unlocked(ExpeditionDifficulty.Tier.Veteran,out var why);
        Ok(!Open(ExpeditionDifficulty.Tier.Veteran) && why.Contains("boss"),$"Veteran also needs a boss felled ({why})");
        BossVariants.Records.Defeated("kista",null,0,0);
        Ok(Open(ExpeditionDifficulty.Tier.Veteran),"and opens with one");
        Rep(400);
        ExpeditionDifficulty.Unlocked(ExpeditionDifficulty.Tier.Elite,out why);
        Ok(!Open(ExpeditionDifficulty.Tier.Elite) && why.Contains("campaigns"),$"Elite needs campaigns won as well as rank ({why})");
        PlayerPrefs.SetString(GuildStanding.StorageKey+".Done","campaign:a|campaign:b");
        Ok(Open(ExpeditionDifficulty.Tier.Elite) && !Open(ExpeditionDifficulty.Tier.Nightmare),"two campaigns open Elite; Nightmare waits");
        // ---- Choosing. ----
        ExpeditionDifficulty.Chosen=ExpeditionDifficulty.Tier.Novice;
        ExpeditionDifficulty.Cycle(1);ExpeditionDifficulty.Cycle(1);ExpeditionDifficulty.Cycle(1);
        var third=ExpeditionDifficulty.Chosen;
        ExpeditionDifficulty.Cycle(1);
        Ok(third==ExpeditionDifficulty.Tier.Elite && ExpeditionDifficulty.Chosen==ExpeditionDifficulty.Tier.Novice,"choosing steps through the open tiers only, round to Novice");
        ExpeditionDifficulty.Chosen=ExpeditionDifficulty.Tier.Nightmare;
        Ok(ExpeditionDifficulty.Chosen==ExpeditionDifficulty.Tier.Novice,"a locked tier cannot be chosen");
        Ok(ExpeditionDifficulty.Describe(r[3]).Contains("rewards x2"),$"the table says what the rewards are ({ExpeditionDifficulty.Describe(r[3])})");
        // ---- An expedition keeps its tier. ----
        ExpeditionDifficulty.Chosen=ExpeditionDifficulty.Tier.Elite;
        var e=ExpeditionDifficulty.Begin("kista","trial-exp",ExpeditionModifiers.Effects.Neutral);
        ExpeditionDifficulty.Chosen=ExpeditionDifficulty.Tier.Novice;
        var again=ExpeditionDifficulty.Begin("kista","trial-exp",ExpeditionModifiers.Effects.Neutral);
        Ok(ExpeditionDifficulty.Live.tier==ExpeditionDifficulty.Tier.Elite && Mathf.Approximately(e.reward,2) && Mathf.Approximately(again.creatures,1.4f),"an expedition keeps the tier it set out with, across nights");
        PlayerPrefs.DeleteKey(ExpeditionDifficulty.StorageKey+".kista.trial-exp");
        ExpeditionDifficulty.End();
        SessionState.SetInt("Dungeon.Difficulty.Force",(int)ExpeditionDifficulty.Tier.Elite);
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        SessionState.SetInt("DifficultyCheck.Count",count);SessionState.SetInt("DifficultyCheck.Errors",errors);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){Keys();count=SessionState.GetInt("DifficultyCheck.Count",0);errors=SessionState.GetInt("DifficultyCheck.Errors",0);}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        GuildStanding.ResetStanding();BossVariants.Records.Forget();
        SessionState.EraseInt("Dungeon.Difficulty.Force");SessionState.EraseString("Dungeon.Modifiers.Force");
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"DIFFICULTY results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>!(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        Ok(ExpeditionDifficulty.Live.tier==ExpeditionDifficulty.Tier.Elite && Mathf.Approximately(ExpeditionModifiers.Live.creatures,1.4f) && Mathf.Approximately(ExpeditionModifiers.Live.lights,.7f),
            $"an Elite expedition is set out with its conditions (dens x{ExpeditionModifiers.Live.creatures}, fires x{ExpeditionModifiers.Live.lights})");
        var me=DungeonParty.Local<PlayerAttack>();var life=me.GetComponent<Health>();
        var w=KistaWorld.Live;
        MonsterBrain foe=null;
        for(int t=0;t<40 && !foe;t++)
        {
            foe=Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).FirstOrDefault(m=>m.Life && !m.Life.IsDead);
            if(!foe){var room=w.Rooms[1+t%(w.Rooms.Length-1)];var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=room.position+Vector3.up*.1f;cc.enabled=true;foreach(var _ in Wait(.5f))yield return null;}
        }
        if(foe)
        {
            float expected=foe.Life.BaseMaxHealth*RunManager.Instance.GetCombatDifficultyMultiplier()*1.45f;
            Ok(Mathf.Abs(foe.Life.maxHealth-expected)<=1.01f,$"creatures last longer by the tier's share ({foe.Life.BaseMaxHealth} base, {foe.Life.maxHealth} now)");
            life.Invulnerable=false;life.ConfigureState(1000,1000,false);
            int before=life.CurrentHealth;
            life.ReceiveHit(new CombatImpact(foe.transform,me.transform.position,"Bite","Strike",20,0,0,null,Vector3.forward,BodyPart.Body,0));
            int bitten=before-life.CurrentHealth;
            life.ConfigureState(1000,1000,false);before=life.CurrentHealth;
            life.ReceiveHit(new CombatImpact(w.transform,me.transform.position,"Fall","Strike",20,0,0,null,Vector3.forward,BodyPart.Body,0));
            int other=before-life.CurrentHealth;
            Ok(other>0 && Mathf.Abs(bitten-other*1.6f)<=1.01f,$"and hit harder by the tier's share, only when it is a creature ({bitten} from a creature, {other} otherwise)");
        }
        else Ok(false,"a creature to measure");
    }
}
