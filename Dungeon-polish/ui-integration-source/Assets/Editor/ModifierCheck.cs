using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 17, expedition modifiers.
//   -executeMethod ModifierCheck.Rules   prints "MOD results": the library and selection, arithmetic over many expeditions
//   -executeMethod ModifierCheck.World   prints "MOD results": builds one dungeon twice, plain and with Abundant, Infested,
//                                        Forsaken and Lost Expedition forced, and compares what the world holds
[InitializeOnLoad]
public static class ModifierCheck
{
    const string Key="Dungeon.ModifierCheck";
    static int checks,fails;
    static IEnumerator job;
    static ModifierCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("MOD FAIL "+what);}else Debug.Log("MOD ok "+what);}

    public static void Rules()
    {
        checks=fails=0;
        try{Library();}catch(Exception e){Debug.LogException(e);fails++;}
        Debug.Log($"MOD results {checks} checks, {fails} failures");
        if(Application.isBatchMode)EditorApplication.Exit(fails>0?1:0);
    }
    static void Library()
    {
        var all=ExpeditionModifiers.All;
        Ok(all.Length==12 && all.Select(m=>m.id).Distinct().Count()==12,$"the library holds the twelve named modifiers ({string.Join(", ",all.Select(m=>m.name))})");
        Ok(all.All(m=>!string.IsNullOrEmpty(m.name) && !string.IsNullOrEmpty(m.description) && m.weight>0 && m.maxStack>=1 && m.apply!=null && m.conflicts!=null),
            "every modifier has a name, description, weight, stacking limit, effects and conflict list");
        Ok(all.All(m=>m.known || !string.IsNullOrEmpty(m.discovery)),"every hidden modifier says what reveals it");
        Ok(all.Count(m=>m.known)>=3 && all.Count(m=>!m.known)>=3,$"some are announced at the expedition table ({all.Count(m=>m.known)}), others found in the dungeon ({all.Count(m=>!m.known)})");
        // Each changes something.
        var neutral=ExpeditionModifiers.Effects.Neutral;
        Ok(all.All(m=>!ExpeditionModifiers.Combine(new[]{m}).Equals(neutral)),"every modifier changes the expedition");

        int[] counts=new int[3];int conflicts=0,veinsWithout=0,repeats=0,differ=0;
        var seen=new System.Collections.Generic.Dictionary<string,int>();
        for(int i=0;i<4000;i++)
        {
            bool mine=i%2==0;
            string dest=mine?"hollowdeep":"kista";
            var a=ExpeditionModifiers.Roll(dest,"exp"+i,i,mine);
            var b=ExpeditionModifiers.Roll(dest,"exp"+i,i,mine);
            if(!a.Select(m=>m.id).SequenceEqual(b.Select(m=>m.id)))repeats++;
            var c=ExpeditionModifiers.Roll(dest,"exp"+(i+1),i,mine);
            if(!a.Select(m=>m.id).SequenceEqual(c.Select(m=>m.id)))differ++;
            if(a.Count<3)counts[a.Count]++;else counts[2]+=1000;
            foreach(var m in a){seen[m.id]=seen.TryGetValue(m.id,out int n)?n+1:1;if(m.needsMinerals && !mine)veinsWithout++;}
            if(a.Any(x=>a.Any(y=>x!=y && (x.conflicts.Contains(y.id))))|| a.GroupBy(m=>m.id).Any(g=>g.Count()>g.First().maxStack))conflicts++;
        }
        Debug.Log($"MOD rolled over 4000 expeditions: none {counts[0]}, one {counts[1]}, two {counts[2]}; "+string.Join(", ",seen.OrderByDescending(s=>s.Value).Select(s=>s.Key+" "+s.Value)));
        Ok(counts[2]<4000 && counts[0]>0 && counts[1]>0 && counts[2]>0,"an ordinary expedition has zero, one or two modifiers, never more");
        Ok(seen.Count==12,"every modifier turns up");
        Ok(conflicts==0,"no expedition holds two modifiers that conflict, or one more often than it may stack");
        Ok(veinsWithout==0,"Rich Veins only where the destination has deposits");
        Ok(repeats==0,"the same expedition always has the same modifiers, so a reload or a second player sees the same");
        Ok(differ>1000,$"different expeditions differ ({differ} of 4000 differ from the next)");
        // Risk and reward: dangerous ones mostly pay more, but not all of them pay enough to make danger free.
        var risky=all.Where(m=>m.risk>=.4f).ToList();
        Ok(risky.All(m=>ExpeditionModifiers.Combine(new[]{m}).reward>=1),"no dangerous modifier pays less than an ordinary expedition");
        Ok(risky.Any(m=>ExpeditionModifiers.Combine(new[]{m}).reward-1<m.risk*.25f),"some dangerous ones pay back little: danger is not always profitable");
        Ok(all.Any(m=>ExpeditionModifiers.Combine(new[]{m}).reputation>0),"the gravest add reputation");
        // The table's word and the dungeon agree, and an expedition keeps its set across nights and reloads.
        bool agree=true;
        for(int t=0;t<40;t++)
        {
            var offer=ExpeditionModifiers.Offered("kista",false).Select(m=>m.id).ToList();
            string exp="trial"+Guid.NewGuid().ToString("N");
            ExpeditionModifiers.Begin("kista",exp,t,false);
            var first=ExpeditionModifiers.Active.Select(m=>m.id).ToList();
            ExpeditionModifiers.Begin("kista",exp,t+999,false);
            agree&=first.SequenceEqual(offer) && ExpeditionModifiers.Active.Select(m=>m.id).SequenceEqual(first);
            PlayerPrefs.DeleteKey("Dungeon.Modifiers.kista."+exp+".set");
        }
        ExpeditionModifiers.End();
        Ok(agree,"what the expedition table announces is what the expedition holds, and the second night keeps the first night's set");
    }

    public static void World()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-mods");
        SessionState.SetString("Dungeon.Modifiers.Force",at>=0?args[at+1]:"none");
        SessionState.SetInt("Kista.Seed",212);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetString(Key,"world");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetString(Key,"");SessionState.EraseString("Dungeon.Modifiers.Force");SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"MOD results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null; // settle after the load on game time (Art/QA/FRAME_WAITS.md)
        var w=KistaWorld.Live;
        string forced=SessionState.GetString("Dungeon.Modifiers.Force","none");
        int loot=w.GetComponentsInChildren<LootItem>(true).Count(l=>l.name.Contains(".loot"));
        int dens=UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Length;
        int fires=w.Flames.Count(),cold=w.Cold,lost=w.LostCaches,rooms=w.plan.rooms.Count;
        string line=$"{forced};{rooms};{loot};{dens};{fires};{cold};{lost}";
        Debug.Log("MOD world "+line);
        Ok(ExpeditionModifiers.Active.Select(m=>m.id).SequenceEqual(forced=="none"?new string[0]:forced.Split(',')),$"the expedition carries the modifiers asked for ({(forced=="none"?"none":forced)})");
        Ok(w.Unreachable==0,"every room is still reachable");
        var file=Path.Combine(Application.dataPath,"../Logs/ModifierWorld.txt");
        if(forced=="none"){File.WriteAllText(file,line);Ok(lost==0 && fires>0 && cold>0 && cold<(fires+cold)*.8f,$"a plain expedition has no lost caches, and only some fires burn (WorldMood.FireShare): {fires} lit, {cold} cold");yield break;}
        if(!File.Exists(file)){Ok(false,"run the plain world first (-mods none)");yield break;}
        var plain=File.ReadAllText(file).Split(';');
        int pRooms=int.Parse(plain[1]),pLoot=int.Parse(plain[2]),pDens=int.Parse(plain[3]),pFires=int.Parse(plain[4]);
        Ok(rooms==pRooms,$"the same rooms are built ({rooms} and {pRooms}): modifiers never change the layout");
        if(forced.Contains("abundant"))Ok(loot>pLoot*1.25f,$"Abundant: {loot} spoils against {pLoot}");
        if(forced.Contains("infested"))Ok(dens>pDens*1.25f,$"Infested: {dens} dens against {pDens}");
        if(forced.Contains("forsaken"))Ok(cold>0 && fires<pFires*.75f,$"Forsaken: {fires} fires burn against {pFires}, {cold} are cold; royal azure fires never go out");
        if(forced.Contains("lost"))Ok(lost>=1,$"Lost Expedition: {lost} caches of another party's supplies");
        if(forced.Contains("arcane"))
        {
            foreach(var _ in TrialWait.Until(()=>ModifierSigns.Motes>0,2f))yield return null;
            var mote=w.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.StartsWith("Arcane Mote"));
            Ok(ModifierSigns.Motes>0 && mote,$"Arcane Disturbance: {ModifierSigns.Motes} drifting motes in the rooms");
            if(mote)
            {
                var me=DungeonParty.Local<PlayerAttack>();
                var cc=me.GetComponent<CombatController>();
                me.GetComponent<CharacterController>().enabled=false;
                me.transform.position=mote.position-Vector3.up*1.2f;
                me.GetComponent<CharacterController>().enabled=true;
                cc.SpendMana(cc.Mana*.8f);float before=cc.Mana;
                for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && mote.gameObject.activeSelf;){me.transform.position=mote.position-Vector3.up*1.2f;yield return null;}
                Ok(!mote.gameObject.activeSelf && ExpeditionModifiers.Discovered("arcane") && cc.Mana>before+cc.MaxMana*.15f,$"walking into a mote takes it and reveals Arcane Disturbance (mana {before:F0} to {cc.Mana:F0} of {cc.MaxMana:F0})");
            }
        }
        if(forced.Contains("long_night"))Ok(NightProwlers.Cap(22)>4 && NightProwlers.Cap(10)==0,$"The Long Night: up to {NightProwlers.Cap(22)} creatures come up at night (4 ordinarily), none by day");
        if(forced.Contains("cursed"))Ok(ExpeditionModifiers.VariantScale("cursed")>=2,"Cursed: cursed creatures twice as likely");
        if(forced.Contains("haunted"))Ok(ExpeditionModifiers.VariantScale("shadow")>=2 && ExpeditionModifiers.VariantScale("ancient")>=2,"Haunted: shadow and ancient creatures twice as likely");
        ExpeditionModifiers.ForgetDiscoveries();
        if(forced.Contains("forsaken"))Ok(!string.IsNullOrEmpty(ExpeditionModifiers.Banner) && !ExpeditionModifiers.Banner.Contains("Forsaken"),$"the announced ones are shown and the hidden one is not, until found ({ExpeditionModifiers.Banner})");
        if(forced.Contains("forsaken"))Ok(ExpeditionModifiers.Discover("forsaken") && ExpeditionModifiers.Banner.Contains("Forsaken") && !ExpeditionModifiers.Discover("forsaken"),"finding Forsaken reveals it, once");
    }
}
