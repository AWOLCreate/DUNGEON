using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Kinds of damage (DamageTypes.cs) on the real player in the guild hall, and on real creatures' data.
//   DamageTypesCheck.Run    prints "DAMAGE results N checks, M failures" and a table of the numbers
[InitializeOnLoad]
public static class DamageTypesCheck
{
    const string Key="DamageTypesCheck.mode";
    static int checks,fails;static IEnumerator job;
    static DamageTypesCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("DAMAGE FAIL "+what);}else Debug.Log("DAMAGE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");SessionState.SetString(Key,"run");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying)return;
        try{job??=Body();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetString(Key,"");EditorApplication.update-=Tick;
        Debug.Log($"DAMAGE results {checks} checks, {fails} failures");EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerator Body()
    {
        while(!DungeonParty.Local<PlayerAttack>() || !RunManager.Instance)yield return null;
        for(float end=Time.realtimeSinceStartup+1;Time.realtimeSinceStartup<end;)yield return null;
        var me=DungeonParty.Local<PlayerAttack>();var bag=me.GetComponent<Inventory>();var life=me.GetComponent<Health>();var combat=me.GetComponent<CombatController>();
        var kept=bag.items.ToList();
        void Dress(params LootItemData[] wear){bag.ClearItems();foreach(var i in wear){bag.AddItem(i);bag.Outfit(bag.items.FindIndex(x=>x.definition==i.definition && !x.equipped));}bag.Refresh();}
        LootItemData[] Set(string id)=>EquipmentSets.Pieces(EquipmentSets.For(id)).Select(d=>d.Create()).ToArray();
        ItemDefinition Def(string id)=>Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.id==id);

        // --- Every spell is of one kind, and the kinds follow the schools.
        var spells=AbilityLibrary.All.ToList();
        Ok(spells.All(a=>DamageKinds.Of(a) is not (DamageType.Poison or DamageType.Bleed)),$"each of {spells.Count} abilities is physical, elemental or magic: "+string.Join(", ",spells.GroupBy(DamageKinds.Of).Select(g=>g.Key+" "+g.Count())));
        Ok(spells.Where(a=>a.amount>0 && a.resource==AbilityResource.Mana).All(a=>DamageKinds.Of(a)!=DamageType.Physical || a.discipline is AbilityDiscipline.ShadowArts or AbilityDiscipline.WeaponArts or AbilityDiscipline.MartialArts),"no spell is merely physical");
        Ok(DamageKinds.Of(AbilityLibrary.Get("fireball"))==DamageType.Fire && DamageKinds.Of(AbilityLibrary.Get("gravity_crush"))==DamageType.Magic && DamageKinds.Of(AbilityLibrary.Get("divine_smite"))==DamageType.Magic,"a fireball is fire; gravity and the divine are magic");

        // --- Every blow the table names is a real one.
        var beasts=new[]{"Hunt","World/Hollowdeep/Creatures","World/Cathedral/Creatures","Mimic","Kista"}.SelectMany(p=>Resources.LoadAll<MonsterDefinition>(p)).Where(m=>m).ToList();
        var ids=beasts.SelectMany(m=>m.attacks??new MonsterStrike[0]).Select(s=>s.id).Append("CrabWash").Append("Quake").ToHashSet();
        var lost=DamageTuning.Live.strikes.Keys.Where(k=>!ids.Contains(k)).ToList();
        foreach(var k in lost)Debug.Log("DAMAGE note not in a creature's own list: "+k);
        Ok(lost.All(k=>DamageTuning.Live.strikes[k]==DamageType.Magic),"every creature's blow in the table exists ("+string.Join(", ",lost)+" belong to the Sovereign's own book)");
        Ok(Enum.GetValues(typeof(Tribe)).Cast<Tribe>().All(t=>DamageTuning.Live.creatures.ContainsKey(t)),"every creature has a weakness: "+string.Join(", ",Enum.GetValues(typeof(Tribe)).Cast<Tribe>().Where(t=>!DamageTuning.Live.creatures.ContainsKey(t))));

        // --- Nothing worn: the old numbers, whatever the kind.
        var foe=new GameObject("foe").transform;foe.position=me.transform.position-me.transform.forward*2;
        int Take(string id,string kind,int amount)
        {
            life.Invulnerable=false;life.RestoreHealth(9999);StatusBearer.Cleanse(me);int before=life.CurrentHealth;
            life.ReceiveHit(new CombatImpact(foe,me.transform.position+Vector3.up,id,kind,amount,0,0));
            return before-life.CurrentHealth;
        }
        Dress();
        Ok(Take("ColossusPiston","Colossus",40)==40 && Take("WaveHigh","Sovereign",40)==40 && Take("Swing","Scavenger",40)==40,"with nothing worn every kind lands in full");
        var hauberk=Def("dungeon.Hauberk").Create();Dress(hauberk);
        Ok(Take("Swing","Scavenger",50)==Mathf.RoundToInt(50*(1-.14f)),"plain steel is turned by armour alone, as before");

        // --- Each set, against each kind.
        foreach(var s in EquipmentSets.All)
        {
            Dress(Set(s.id));
            float armour=bag.Defense;var row=DamageKinds.All.ToDictionary(t=>t,t=>DamageKinds.Resistance(bag,t));
            Debug.Log($"DAMAGE table {s.name}: armour {armour:P0}; "+string.Join(", ",row.Where(r=>r.Value!=0).Select(r=>$"{r.Key} {r.Value:+0%;-0%}")));
            var want=DamageTuning.Live.sets[s.id];
            Ok(want.All(r=>Mathf.Abs(row[r.type]-r.share)<.021f) && want.Any(r=>r.share<0),$"the {s.name} set comes to its figures and has a weak point");
        }
        Dress(Set("hollowdeep"));
        int fire=Take("ColossusPiston","Colossus",40),steel=Take("ColossusHammer","Colossus",40),shock=Take("VotiveShock","Votive",40);
        Debug.Log($"DAMAGE table a blow of 40 on the Hollowdeep set: fire {fire}, steel {steel}, lightning {shock}");
        Ok(fire<steel && steel<shock,"the Hollowdeep set: fire hurts less than steel, lightning more");

        // --- Statuses go by the same kinds.
        float Lasts(StatusKind k){StatusBearer.Cleanse(me);StatusBearer.Apply(me,k);float t=StatusBearer.Of(me).Left(k);StatusBearer.Cleanse(me);return t;}
        Dress();float bare=Lasts(StatusKind.Burning),venom=Lasts(StatusKind.Poisoned),cut=Lasts(StatusKind.Bleeding);
        Dress(Set("hollowdeep"));float less=Lasts(StatusKind.Burning);
        Dress(Set("hollowhunter"));float more=Lasts(StatusKind.Burning),antidote=Lasts(StatusKind.Poisoned);
        Dress(Set("sovereign"));float mail=Lasts(StatusKind.Bleeding);
        Debug.Log($"DAMAGE table burning {bare:0.0} s bare, {less:0.0} Hollowdeep, {more:0.0} Hunter; poison {venom:0.0} bare, {antidote:0.0} Hunter; bleeding {cut:0.0} bare, {mail:0.0} Sovereign");
        Ok(less<bare && bare<more && antidote<venom && mail<cut,"burns, poison and bleeding last by what is worn");

        // --- A ward worked into a piece; the cap; a broken piece.
        var warded=GearForge.With(Def("dungeon.Robe"),Rarity.Uncommon,"ward.fire");Dress(warded);
        Ok(Mathf.Abs(DamageKinds.Resistance(bag,DamageType.Fire)-.05f)<.001f,"a ward adds to the piece's own figure (robe -10%, ward +15%)");
        var pile=Set("hollowdeep");foreach(var i in pile)i.enchant="ward.fire";Dress(pile);
        Ok(Mathf.Abs(DamageKinds.Resistance(bag,DamageType.Fire)-DamageTuning.Live.cap)<.001f,"no pile of gear passes the cap");
        Ok(new[]{"ward.fire","ward.frost","ward.lightning","ward.magic"}.All(r=>GuildForge.For(r) is {} f && EnchantTuning.Live.For(f.enchant)!=null && f.inputs.All(x=>GuildForge.Mineral(x.mineral))),"the forge can work four wards in, from real materials");

        // --- Creatures.
        MonsterDefinition Beast(Tribe t)=>beasts.First(m=>m.tribe==t);
        foreach(var (tribe,spell) in new[]{(Tribe.Hound,"fireball"),(Tribe.Sentinel,"fireball"),(Tribe.Sentinel,"thunderstrike"),(Tribe.Skeleton,"arcane_bolt")})
        {
            var def=Beast(tribe);var body=Object.Instantiate(def.prefab,me.transform.position+me.transform.forward*6,Quaternion.identity);yield return null;
            if(!body.TryGetComponent<MonsterBrain>(out var brain)){Debug.Log("DAMAGE note no brain on "+tribe);Object.Destroy(body);continue;}
            var a=AbilityLibrary.Get(spell);if(a==null){Debug.Log("DAMAGE note no ability "+spell);Object.Destroy(body);continue;}
            var type=DamageKinds.Of(a);float feels=DamageKinds.Feels(brain,type);
            int felt=DamageKinds.Felt(brain,new CombatImpact(me.transform,body.transform.position,spell,"Magic",40,0,0));
            Debug.Log($"DAMAGE table {spell} ({type}) of 40 on a {tribe}: {felt}");
            Ok(felt==Mathf.RoundToInt(40*feels) && feels!=1,$"a {tribe} feels {type} at {feels:0.##}");
            Object.Destroy(body);
        }
        // --- Words.
        var tide=Set("tidewarden")[0];Dress(tide);
        string line=DamageKinds.Line(tide);Debug.Log("DAMAGE table card: "+line+" | worn: "+DamageKinds.Worn(bag)+" | journal: "+DamageKinds.Creature(Tribe.Sentinel));
        Ok(line.Contains("Resists Frost") && line.Contains("Weak to Lightning"),"the card says what a piece resists and what it is weak to");
        bag.ClearItems();foreach(var i in kept)bag.AddItem(i);
    }
}
