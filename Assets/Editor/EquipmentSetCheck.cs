using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 22 (Part S, sections 100-104): equipment sets and build synergies.
//   EquipmentSetCheck.Make  builds the twelve set pieces (EquipmentSetBuild) and exits
//   EquipmentSetCheck.Run   in the guild hall, on the real player: pieces, counting, every bonus, mixing, caps, drops
[InitializeOnLoad]
public static class EquipmentSetCheck
{
    const string Key="EquipmentSetCheck.mode";
    static int checks,fails;
    static IEnumerator job;
    static EquipmentSetCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("SET FAIL "+what);}else Debug.Log("SET ok "+what);}
    public static void Make(){EquipmentSetBuild.Build();EditorApplication.Exit(0);}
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
        SetTuning.Live=new();
        SessionState.SetString(Key,"");
        EditorApplication.update-=Tick;
        Debug.Log($"SET results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Wait(float seconds){for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end;)yield return null;}
    const BindingFlags Any=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Defend(GearEffects g,bool guard)=>typeof(GearEffects).GetMethod("Defended",Any).Invoke(g,new object[]{guard});
    static void Set(GearEffects g,string field,float v)=>typeof(GearEffects).GetField(field,Any).SetValue(g,v);
    static ItemDefinition Piece(string set,GearSlot slot)=>EquipmentSets.Pieces(EquipmentSets.For(set)).FirstOrDefault(d=>d.slot==slot);
    // Strips the bag and puts on exactly these pieces.
    static void Dress(Inventory bag,params ItemDefinition[] wear)
    {
        bag.ClearItems();
        foreach(var d in wear)
        {
            bag.AddItem(d.Create());
            bag.Outfit(bag.items.FindIndex(i=>i.definition==d && !i.equipped));
        }
    }

    // The middle of a worn piece where its bones have it now (BakeMesh gave a place 3.5 m off in a running game on this body).
    static Vector3 Middle(SkinnedMeshRenderer s)
    {
        var m=s.sharedMesh;var v=m.vertices;var w=m.boneWeights;var at=s.bones.Select((b,i)=>b.localToWorldMatrix*m.bindposes[i]).ToArray();
        Vector3 On(int i)=>at[w[i].boneIndex0].MultiplyPoint3x4(v[i])*w[i].weight0+at[w[i].boneIndex1].MultiplyPoint3x4(v[i])*w[i].weight1+at[w[i].boneIndex2].MultiplyPoint3x4(v[i])*w[i].weight2+at[w[i].boneIndex3].MultiplyPoint3x4(v[i])*w[i].weight3;
        var b=new Bounds(On(0),Vector3.zero);for(int i=1;i<v.Length;i++)b.Encapsulate(On(i));return b.center;
    }
    static IEnumerator Body()
    {
        while(!DungeonParty.Local<PlayerAttack>() || !RunManager.Instance)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        var bag=me.GetComponent<Inventory>();var combat=me.GetComponent<CombatController>();var caster=me.GetComponent<AbilityCaster>();
        var kept=bag.items.Select(i=>i).ToList();

        // 100. The framework: four sets, each with an id, four pieces in four slots, bonuses at 2, 3 and 4, a description,
        // sources and a look. Every piece is real armour with a worn model, a pickup and an icon.
        var all=EquipmentSets.All;
        bool framework=all.Length==4 && all.All(s=>!string.IsNullOrEmpty(s.id) && !string.IsNullOrEmpty(s.description) && !string.IsNullOrEmpty(s.sources) && !string.IsNullOrEmpty(s.look)
            && s.bonuses.Select(b=>b.pieces).SequenceEqual(new[]{2,3,4}) && s.bonuses.All(b=>b.effect!=null && !string.IsNullOrEmpty(b.text)));
        Ok(framework,"four sets (Sovereign, Hollowdeep, Hollow Hunter, Tidewarden), each with an id, description, sources, look and bonuses at 2, 3 and 4 pieces");
        var pieces=all.SelectMany(EquipmentSets.Pieces).ToList();
        bool built=pieces.Count==16 && all.All(s=>EquipmentSets.Pieces(s).Select(d=>d.slot).OrderBy(x=>x).SequenceEqual(new[]{GearSlot.Head,GearSlot.Chest,GearSlot.Hands,GearSlot.Feet}))
            && pieces.All(d=>d.category==ItemKind.Armor && d.equippedModel && d.worldPrefab && d.icon && d.weight>0 && d.value>0 && d.defense>0 && d.durability>0 && d.worldPrefab.GetComponent<LootItem>());
        Ok(built,$"sixteen pieces, helm, chest, gloves and boots for each set, each armour with a worn model, pickup and icon ({string.Join(", ",pieces.Select(d=>d.displayName))})");
        // Each set has its own materials: the Sovereign's azure, the Hollowdeep's crystal, the hunter's bone and hide.
        string Mats(string set)=>string.Join(",",EquipmentSets.Pieces(EquipmentSets.For(set)).SelectMany(d=>d.equippedModel.GetComponentsInChildren<Renderer>()).SelectMany(r=>r.sharedMaterials).Select(m=>m.name).Distinct().OrderBy(n=>n));
        Ok(Mats("sovereign").Contains("SetAzure") && Mats("hollowdeep").Contains("SetCrystal") && Mats("hollowhunter").Contains("SetBone") && !Mats("hollowhunter").Contains("Steel") && Mats("tidewarden").Contains("SetVerdigris"),
            $"each set reads by its own materials: {Mats("sovereign")} / {Mats("hollowdeep")} / {Mats("hollowhunter")}");
        // Wearing a set is never required: its pieces protect no more than the ordinary armour of their weight.
        var hauberk=Resources.Load<ItemDefinition>("Loadout/Hauberk");
        var cuirass=Piece("sovereign",GearSlot.Chest);
        Ok(hauberk && cuirass && cuirass.defense<=hauberk.defense && pieces.All(d=>d.defense<=.12f),$"a set piece is no stronger than ordinary armour (cuirass {cuirass.defense:0.00}, hauberk {hauberk.defense:0.00})");

        // Counting: one piece gives nothing; two give the first bonus; a broken piece stops counting.
        var sov=all[0];
        Dress(bag,Piece("sovereign",GearSlot.Head));
        Ok(EquipmentSets.Worn(bag,sov)==1 && !EquipmentSets.Active(bag).Any(),"one Sovereign piece gives no bonus");
        Dress(bag,Piece("sovereign",GearSlot.Head),Piece("sovereign",GearSlot.Chest));
        var g=GearEffects.Of(bag);
        Ok(g && EquipmentSets.Worn(bag,sov)==2 && EquipmentSets.Active(bag).Select(e=>e.id).SequenceEqual(new[]{"set.sovereign.2"}),"two Sovereign pieces give the first bonus, and only it");
        string line=EquipmentSets.Line(bag,cuirass);
        Ok(line.Contains("Sovereign set, 2 of 4 worn") && line.Contains("perfect guard"),"the item text says the set, how much is worn and the bonus:"+line.Replace("\n"," "));
        bag.items.First(i=>i.definition==cuirass).wear=cuirass.durability;
        Ok(EquipmentSets.Worn(bag,sov)==1,"a broken piece stops counting toward its set");

        // 101. Sovereign: a perfect guard presses posture harder (2), makes stamina cheaper (3), and a posture break nearby fortifies (4).
        Dress(bag,Piece("sovereign",GearSlot.Head),Piece("sovereign",GearSlot.Chest));g=GearEffects.Of(bag);
        float before=GearEffects.Posture(combat);Defend(g,true);float after=GearEffects.Posture(combat);
        Ok(Mathf.Approximately(before,1) && Mathf.Approximately(after,1.25f),$"Sovereign 2: after a perfect guard, posture pressure {before:0.00} becomes {after:0.00}");
        Dress(bag,Piece("sovereign",GearSlot.Head),Piece("sovereign",GearSlot.Chest),Piece("sovereign",GearSlot.Hands));g=GearEffects.Of(bag);
        float calm=GearEffects.Effort(combat);Defend(g,true);float poised=GearEffects.Effort(combat);
        Ok(Mathf.Approximately(calm,1) && Mathf.Approximately(poised,.7f) && g.Poised,$"Sovereign 3: after a perfect guard, stamina costs {poised:0.00} of usual for a while");
        bool resolveBefore=g.Resolved==0;
        var near=new EnemyPosture(0);near.Add(1000,me.transform.position+me.transform.forward*3);
        Ok(resolveBefore && g.Resolved==0,"three pieces do not answer a posture break");
        Dress(bag,EquipmentSets.Pieces(sov).ToArray());g=GearEffects.Of(bag);

        near=new EnemyPosture(0);near.Add(1000,me.transform.position+me.transform.forward*3);
        var bearer=me.GetComponent<StatusBearer>();bool fort=bearer && bearer.Has(StatusKind.Fortified);
        var again=new EnemyPosture(0);again.Add(1000,me.transform.position+me.transform.forward*3);
        var far=new EnemyPosture(0);far.Add(1000,me.transform.position+Vector3.right*60);
        Ok(g.Resolved==1 && fort,$"Sovereign 4: a posture break close by fortifies the wearer, once; a second break at once and one far away do not (resolved {g.Resolved}, fortified {fort})");

        // 102. Hollowdeep: cheaper mana (2), stronger crystal disciplines (3), longer statuses and frost on wounds (4).
        var deep=all[1];
        Dress(bag,EquipmentSets.Pieces(deep).Take(2).ToArray());
        var bolt=AbilityLibrary.Get("arcane_bolt");var fire=AbilityLibrary.Get("fireball");
        Ok(Mathf.Approximately(GearEffects.Mana(me),.88f) && caster && Mathf.Abs(caster.Cost(bolt)-AbilityMastery.Cost(bolt)*.88f)<.01f,$"Hollowdeep 2: an arcane bolt costs {caster.Cost(bolt):0.0} mana instead of {AbilityMastery.Cost(bolt):0.0}");
        Dress(bag,EquipmentSets.Pieces(deep).Take(3).ToArray());
        Ok(Mathf.Approximately(GearEffects.School(me,AbilityDiscipline.Arcana),1.15f) && Mathf.Approximately(GearEffects.School(me,AbilityDiscipline.Cryomancy),1.15f)
            && Mathf.Approximately(GearEffects.School(me,AbilityDiscipline.GravityMagic),1.15f) && Mathf.Approximately(GearEffects.School(me,AbilityDiscipline.Pyromancy),1)
            && bolt.discipline==AbilityDiscipline.Arcana && fire.discipline==AbilityDiscipline.Pyromancy,"Hollowdeep 3: Arcana, Cryomancy and Gravity Magic 15% stronger; Pyromancy unchanged");
        Dress(bag,EquipmentSets.Pieces(deep).ToArray());
        var marks=(Dictionary<StatusKind,float>)typeof(GearEffects).GetField("marks",Any).GetValue(GearEffects.Of(bag));
        Ok(Mathf.Approximately(GearEffects.Linger(me),1.25f) && marks.TryGetValue(StatusKind.Frostbite,out var frost) && Mathf.Approximately(frost,.12f),"Hollowdeep 4: statuses last a quarter longer and weapon wounds may frostbite (12%)");

        // 103. Hollow Hunter: quieter steps (2), a stronger first blow after a perfect dodge (3), cheaper stamina after one (4).
        var hunt=all[2];
        Dress(bag);
        Dress(bag,EquipmentSets.Pieces(hunt).Take(2).ToArray());
        float step=GearEffects.Noise(me,NoiseKind.Footstep),usual=SenseTuning.Live.loudness[(int)NoiseKind.Footstep];
        Ok(step>0 && Mathf.Abs(step-usual*.8f)<.01f,$"Hollow Hunter 2: a step is {step:0.00} loud instead of {usual:0.00}");
        Dress(bag,EquipmentSets.Pieces(hunt).Take(3).ToArray());g=GearEffects.Of(bag);
        int plain=GearEffects.Strike(combat,null,100);Defend(g,false);
        int riposte=GearEffects.Strike(combat,null,100),next=GearEffects.Strike(combat,null,100);
        Ok(plain==100 && riposte==130 && next==100 && g.Riposted==1,$"Hollow Hunter 3: after a perfect dodge the first blow deals {riposte} of 100, the next {next}");
        Dress(bag,EquipmentSets.Pieces(hunt).ToArray());g=GearEffects.Of(bag);
        Defend(g,false);
        Ok(Mathf.Approximately(GearEffects.Effort(combat),.7f),$"Hollow Hunter 4: after a perfect dodge stamina costs {GearEffects.Effort(combat):0.00} of usual");

        // Tidewarden: water slows less (2), a perfect guard rings and drenches (3, tried on a creature in CathedralSeaTrial), more damage to the wet (4).
        var tide=EquipmentSets.For("tidewarden");
        Dress(bag);float bare=GearEffects.Wade(me,.5f);
        Dress(bag,EquipmentSets.Pieces(tide).Take(2).ToArray());
        Ok(Mathf.Approximately(bare,.5f) && Mathf.Abs(GearEffects.Wade(me,.5f)-.8f)<.001f,$"Tidewarden 2: water that would leave half a pace leaves {GearEffects.Wade(me,.5f):0.00}");
        Dress(bag,EquipmentSets.Pieces(tide).Take(3).ToArray());g=GearEffects.Of(bag);Defend(g,true);Defend(g,true);int rang=g.Knells;Defend(g,false);
        Ok(rang==1 && g.Knells==1,$"Tidewarden 3: a perfect guard rings once and must wait; a dodge does not ring ({g.Knells})");
        Dress(bag,EquipmentSets.Pieces(tide).ToArray());
        var soaked=new GameObject("Soaked").AddComponent<Health>();int dryBlow=GearEffects.Strike(combat,soaked,100);StatusBearer.Apply(soaked,StatusKind.Wet);int wetBlow=GearEffects.Strike(combat,soaked,100);
        Ok(dryBlow==100 && wetBlow==115,$"Tidewarden 4: {dryBlow} of 100 to a dry foe, {wetBlow} to a wet one");Object.DestroyImmediate(soaked.gameObject);
        // 100. Mixed builds: two of one set and two of another give both first bonuses, and nothing more.
        Dress(bag,Piece("sovereign",GearSlot.Head),Piece("sovereign",GearSlot.Chest),Piece("hollowhunter",GearSlot.Hands),Piece("hollowhunter",GearSlot.Feet));
        var mixed=EquipmentSets.Active(bag).Select(e=>e.id).ToList();
        Ok(mixed.SequenceEqual(new[]{"set.sovereign.2","set.hunter.2"}),"two Sovereign and two Hollow Hunter pieces give both two-piece bonuses: "+string.Join(", ",mixed));
        // Sets mix with enchantments: an enchanted piece's own enchantment adds to the set's, under the same cap.
        bag.ClearItems();
        var hushed=GearForge.With(Piece("hollowhunter",GearSlot.Chest),Rarity.Rare,EnchantTuning.Live.table.Where(e=>e.kind==EnchantKind.Hushed && e.armour).Select(e=>e.id).Take(1).ToArray());
        bag.AddItem(hushed);bag.Outfit(0);
        bag.AddItem(Piece("hollowhunter",GearSlot.Head).Create());bag.Outfit(1);
        g=GearEffects.Of(bag);
        Ok(g && g.Count==2 && g.Quiet<.8f && g.Quiet>=EnchantTuning.Live.quietFloor,$"an enchanted set piece adds its enchantment to the set bonus, within the same floor (quiet {g.Quiet:0.00})");

        // 104. Safeguards. Relief from flow and poise together never takes stamina below the floor; a ready riposte and every
        // other damage bonus share one capped pool; nothing restores a resource; the defensive answer cannot be kept up.
        Dress(bag,EquipmentSets.Pieces(hunt).ToArray());g=GearEffects.Of(bag);
        Set(g,"flow",.6f);Set(g,"poise",.5f);Set(g,"poiseSeconds",4);Defend(g,false);Defend(g,true);
        Ok(Mathf.Approximately(GearEffects.Effort(combat),SetTuning.Live.effortFloor),$"flow and poise together stop at the floor ({GearEffects.Effort(combat):0.00})");
        Set(g,"damage",5);Set(g,"riposte",5);Defend(g,false);
        int capped=GearEffects.Strike(combat,null,100);
        Ok(capped==Mathf.RoundToInt(100*(1+EnchantTuning.Live.damageCap+SetTuning.Live.riposteCap)),$"damage bonuses share one capped pool ({capped} of 100 at most)");
        bool restores=all.SelectMany(s=>s.bonuses).Any(b=>b.effect.kind==EnchantKind.Mending || b.effect.kind==EnchantKind.Beacon);
        float fortLasts=StatusTuning.Live.For(StatusKind.Fortified).seconds;
        Dress(bag,EquipmentSets.Pieces(sov).ToArray());g=GearEffects.Of(bag);
        float wait=(float)typeof(GearEffects).GetField("resolveWait",Any).GetValue(g);
        Ok(!restores && wait>fortLasts && !all.SelectMany(s=>s.bonuses).Any(b=>b.text.ToLower().Contains("speed")),$"no set bonus restores a resource or changes attack speed; Resolve waits {wait:0} s, longer than Fortified lasts ({fortLasts:0} s)");
        // A triggered bonus never starts another: Resolve's own Fortified is not a posture break, and fortifying twice in a frame is refused.
        int resolved=g.Resolved;
        Set(g,"resolveAt",0);
        typeof(GearEffects).GetField("busy",Any).SetValue(g,true);
        near=new EnemyPosture(0);near.Add(1000,me.transform.position);
        typeof(GearEffects).GetField("busy",Any).SetValue(g,false);
        Ok(g.Resolved==resolved,"a triggered bonus cannot fire from inside another");

        // The worn look: a helm sits on the head, the chest piece on the torso.
        Dress(bag,Piece("sovereign",GearSlot.Head),Piece("sovereign",GearSlot.Chest));
        foreach(var _ in Wait(.5f))yield return null;
        // Both are fitted to the body and skinned to its own bones; the helm sits round the head, above the head bone.
        var worn=me.GetComponent<WornArmor>();
        // The body that is seen: the player also carries the old scene figure, whose animator is found first.
        var headBone=worn && worn.Skin?worn.Skin.bones.First(b=>b.name=="Head"):null;
        var lift=worn && headBone && worn.Worn.TryGetValue(GearSlot.Head,out var helm) && helm?Middle(helm)-headBone.position:Vector3.one*99;
        Ok(worn && worn.Wearing(GearSlot.Head)==Piece("sovereign",GearSlot.Head) && worn.Wearing(GearSlot.Chest)==cuirass && lift.y>.1f && lift.magnitude<.5f,$"the Sovereign helm sits on the head (its middle {lift.y:0.000} m above the head bone, {lift.magnitude:0.000} m from it; worn: {worn?.Wearing(GearSlot.Head)?.name}, {worn?.Wearing(GearSlot.Chest)?.name}) and the cuirass on the torso");

        // Drops: secret caches hold Hollowdeep pieces in the mines and Hollow Hunter pieces elsewhere; the Sovereign of Kista
        // drops a Sovereign piece about half the time; no other boss drops one. Each source keeps its own dice.
        int cachesMines=0,cachesKista=0,boss=0,bossElse=0;bool rightSets=true;
        for(int i=0;i<400;i++)
        {
            var a=EquipmentSets.Cache(new System.Random(i),"hollowdeep");var b=EquipmentSets.Cache(new System.Random(i),"kista");
            var c=EquipmentSets.Boss(new System.Random(i),"kista");var d=EquipmentSets.Boss(new System.Random(i),"hollowdeep");
            if(a){cachesMines++;rightSets&=a.set=="hollowdeep";}
            if(b){cachesKista++;rightSets&=b.set=="hollowhunter";}
            if(c){boss++;rightSets&=c.set=="sovereign";}
            if(d)bossElse++;
        }
        Ok(rightSets && cachesMines>40 && cachesMines<140 && cachesKista>40 && cachesKista<140 && boss>140 && boss<260 && bossElse==0,
            $"drops over 400 rolls: Hollowdeep caches {cachesMines}, Kista caches {cachesKista}, Kista boss {boss}, other bosses {bossElse}; every piece from the right set");
        int cachesTide=0,bossTide=0;for(int i=0;i<400;i++){var a=EquipmentSets.Cache(new System.Random(i),CathedralPlan.Id);var b=EquipmentSets.Boss(new System.Random(i),CathedralPlan.Id);if(a && a.set=="tidewarden")cachesTide++;if(b && b.set=="tidewarden")bossTide++;}
        Ok(cachesTide>40 && cachesTide<140 && bossTide>140 && bossTide<260,$"the cathedral's caches and its bishop give the Tidewarden's ({cachesTide} and {bossTide} of 400)");
        bool same=Enumerable.Range(0,20).All(i=>EquipmentSets.Cache(new System.Random(i),"kista")==EquipmentSets.Cache(new System.Random(i),"kista"));
        Ok(same,"the same dice give the same piece");

        bag.ClearItems();
        foreach(var i in kept)bag.AddItem(i);
    }
}
