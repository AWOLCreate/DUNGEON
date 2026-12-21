using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase X milestone 27 (sections 129-132): boss variants and boss records.
//   -executeMethod BossVariantCheck.Run   prints "VARIANT results N checks, M failures"
// Rules first (who meets which variant, and that a variant's moves are its own copy), then in Play Mode: the Cursed
// Sovereign in the real throne hall, and the Broken, Ascended, Crystal and Overheated rules on a stand-in body.
[InitializeOnLoad]
public static class BossVariantCheck
{
    const string Key="Dungeon.VariantCheck";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static KistaSovereign king;
    static BossVariant variant;
    static Transform hall;
    static int before;
    static Vector3 pool;
    static BossVariantCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"VARIANT ok ":"VARIANT FAIL ")+label);}
    static void Keys()
    {
        BossVariants.StorageKey="Dungeon.Bosses.Test";
        GuildStanding.StorageKey="Dungeon.Guild.Test";
    }
    static void Rep(int amount){PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",amount);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        Keys();
        BossVariants.Records.Forget();GuildStanding.ResetStanding();
        // ---- Who meets which. ----
        int Count(string id,int n=2000){int c=0;for(int s=0;s<n;s++)if(BossVariants.Pick("kista",new System.Random(s),out _)?.id==id)c++;return c;}
        int Any(string boss,int n=2000){int c=0;for(int s=0;s<n;s++)if(BossVariants.Pick(boss,new System.Random(s),out _)!=null)c++;return c;}
        Rep(500);
        Ok(Any("kista")==0 && Any("colossus")==0,"no variant is met before the standard boss has been beaten, whatever the rank");
        BossVariants.Records.Defeated("kista",null,0,0);BossVariants.Records.Defeated("colossus",null,0,0);
        Rep(0);
        Ok(Any("kista")==0,"a guild rank F party meets only the standard boss");
        Rep(40);
        int cursed=Count("cursed"),broken=Count("broken"),asc=Count("ascended");
        Ok(cursed+broken>350 && cursed+broken<650 && asc==0,$"at rank E an uncommon variant comes about a quarter of the time ({cursed} cursed, {broken} broken of 2000) and never the rare one");
        Rep(220);
        asc=Count("ascended");
        Ok(asc>100 && asc<230,$"at rank C the rare Ascended Sovereign is possible, about one in twelve ({asc} of 2000)");
        int colossus=Any("colossus");int crystal=0;for(int s=0;s<2000;s++)if(BossVariants.Pick("colossus",new System.Random(s),out _)?.id=="crystal")crystal++;
        Ok(colossus>500 && crystal>100,$"the Colossus has its own: {colossus-crystal} overheated, {crystal} crystal of 2000");
        Rep(0);
        BossVariants.Request("ascended");
        var asked=BossVariants.Pick("kista",new System.Random(1),out var why);
        var after=BossVariants.Pick("kista",new System.Random(1),out _);
        Ok(asked?.id=="ascended" && why=="contract" && after==null,$"a contract that names a variant brings it once, even at rank F ({why})");
        // ---- A variant's moves are its own copy. ----
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");
        var plain=regent.attacks.Select(a=>(a.id,a.damage,a.startup,a.armor,a.reach)).ToList();
        SessionState.SetString(BossVariants.Force,"broken");
        var copy=BossVariants.Prepare(regent,null,out var none);
        SessionState.SetString(BossVariants.Force,"");
        Ok(none==null && copy==regent,"without a world no variant is prepared");
        var v=BossVariants.Get("broken");
        var made=Object.Instantiate(regent);
        foreach(var a in made.attacks)if(a.blockable && a.damage>0){a.startup*=.88f;a.damage=Mathf.RoundToInt(a.damage*1.2f);}
        var physical=regent.attacks.Where(a=>a.blockable && a.damage>0).ToList();
        Ok(physical.Count>=3 && plain.SequenceEqual(regent.attacks.Select(a=>(a.id,a.damage,a.startup,a.armor,a.reach))),$"the Sovereign's own moves are untouched ({physical.Count} committed physical blows)");
        Object.DestroyImmediate(made);
        // ---- Into Play Mode. ----
        BossVariants.Records.Forget();
        BossVariants.Records.Defeated("kista",null,0,0);
        Rep(40);
        SessionState.SetInt("VariantCheck.Count",count);SessionState.SetInt("VariantCheck.Errors",errors);
        SessionState.SetString(BossVariants.Force,"cursed");
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        SessionState.SetInt("Kista.Seed",212);
        SessionState.SetInt("Kista.Force",2);
        SessionState.SetString(Key,"run");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(SessionState.GetString(Key,"")=="run")
        {
            Keys();
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("BossVariantCheck.load",90f)){Ok(false,"no world or player");Finish();}return;}
            count=SessionState.GetInt("VariantCheck.Count",0);errors=SessionState.GetInt("VariantCheck.Errors",0);
            SessionState.SetString(Key,"steps");frames=0;
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish();return;}
        }
        if(steps.Count==0){Finish();return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish()
    {
        Debug.Log($"VARIANT results {count} checks, {errors} failures");
        Time.captureFramerate=0;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.SetInt("Kista.Force",-1);
        SessionState.EraseString(BossVariants.Force);SessionState.EraseString("Dungeon.Modifiers.Force");
        BossVariants.Records.Forget();GuildStanding.ResetStanding();
        EditorApplication.Exit(errors>0?1:0);
    }
    static void Put(Vector3 p)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=p+Vector3.up*.05f;cc.enabled=true;
        Physics.SyncTransforms();
    }
    static Vector3 Ground(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,3,NavMesh.AllAreas)?hit.position:at;
    static CombatImpact Blow(Transform from,Vector3 at,string id,string kind,int amount,BodyPart part=BodyPart.Body)=>
        new CombatImpact(from,at,id,kind,amount,0,0,null,Vector3.forward,part,0);
    static void Fresh(){life.Invulnerable=false;life.ConfigureState(life.BaseMaxHealth,life.BaseMaxHealth,false);if(StatusBearer.Of(life,false) is StatusBearer b)StatusBearer.Cleanse(life);}
    static void Setup()
    {
        world=KistaWorld.Live;
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();
        Time.captureFramerate=30;
        steps.Enqueue(("grow",()=>{
            if(world.plan.boss<0 && world.plan.day<3 && frames%20==1)world.Grow();
            return world.plan.boss>=0 && world.King && frames>25;},30*8));
        steps.Enqueue(("found",()=>{
            king=world.King;hall=world.Rooms[world.plan.boss];
            variant=king.GetComponent<BossVariant>();
            Ok(variant && variant.Variant?.id=="cursed","the Sovereign in the throne hall is the Cursed Sovereign");
            Ok(king.GetComponentsInChildren<Light>().Any(l=>l.name=="Variant light") && world.HallFoe=="The Cursed Sovereign","his look is his own: a corrupted light, and the hall names him");
            var tinted=king.GetComponentsInChildren<Renderer>().Count(r=>r.HasPropertyBlock());
            Ok(tinted>0,$"his armour is darkened ({tinted} parts)");
            foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.DestroyImmediate(m.gameObject);
            Fresh();
            Put(Ground(hall.TransformPoint(0,0,8)));
            return true;},2));
        steps.Enqueue(("challenge",()=>{if(frames>9)king.Challenge();return king.Phase!="Throne" && frames>10;},30*4));
        steps.Enqueue(("risen",()=>king.Phase!="Rise",30*12));
        steps.Enqueue(("pool",()=>{king.Life.ConfigureState(king.Life.BaseMaxHealth,king.Life.BaseMaxHealth,false);return variant.Pools>0;},30*14));
        steps.Enqueue(("pool opened",()=>{
            Ok(variant.ZoneKinds.Contains("curse"),$"a pool of curse opens under the party ({variant.Pools})");
            pool=me.transform.position;
            Fresh();life.Invulnerable=false;
            before=variant.HazardHits;
            return true;},2));
        steps.Enqueue(("standing in it",()=>{Put(Ground(pool));return variant.HazardHits>before;},30*4));
        steps.Enqueue(("cursed by the pool",()=>{
            Ok(StatusBearer.Of(life,false)?.Has(StatusKind.Cursed)??false,"standing in it curses and hurts");
            var purify=AbilityLibrary.Get("purification");
            int had=variant.ZoneKinds.Count(k=>k=="curse");
            AbilityMastery.Used(purify,me.transform.position);
            Ok(had>0 && variant.Purified>=1 && variant.ZoneKinds.Count(k=>k=="curse")<had,$"purifying magic clears the pool ({variant.Purified} cleared)");
            Fresh();
            int curses=variant.Cursed;
            life.ReceiveHit(Blow(king.transform,me.transform.position,"Reap","Strike",8));
            Ok(variant.Cursed==curses+1 && (StatusBearer.Of(life,false)?.Has(StatusKind.Cursed)??false),"his blows curse");
            Fresh();
            // Holy magic burns him: half as much again as the same blow of fire.
            king.Life.ConfigureState(king.Life.BaseMaxHealth,king.Life.BaseMaxHealth,false);
            int full=king.Life.CurrentHealth;
            king.Life.ReceiveHit(Blow(me.transform,king.transform.position+Vector3.up*2,"fireball","Magic",60));
            int fire=full-king.Life.CurrentHealth;
            king.Life.ConfigureState(king.Life.BaseMaxHealth,king.Life.BaseMaxHealth,false);
            king.Life.ReceiveHit(Blow(me.transform,king.transform.position+Vector3.up*2,"divine_light","Magic",60));
            int holy=full-king.Life.CurrentHealth;
            Ok(fire>0 && holy>=fire*1.4f,$"holy magic burns him ({holy} against {fire} from fire)");
            before=BossVariants.Records.Defeats("kista");
            king.Life.TakeDamage(king.Life.CurrentHealth+10);
            return true;},2));
        steps.Enqueue(("fallen",()=>variant.Rewarded,30*6));
        steps.Enqueue(("rewarded",()=>{
            var seal=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).FirstOrDefault(l=>l.GetData()?.definition && l.GetData().definition.name=="BlackenedSeal");
            Ok(seal && variant.Drops==1,"his own reward lies beside him: the Blackened Seal");
            var r=BossVariants.Records.Of("kista");
            Ok(r.defeats==before+1 && r.variants.Contains("cursed"),"the record keeps the defeat and the variant");
            Ok(GuildStanding.Has("variant:cursed") && GuildStanding.Reputation>=100,$"the guild credits it ({GuildStanding.Reputation} reputation)");
            Ok(variant.ZoneKinds.Count()==0,"his hazards end with him");
            return true;},2));
        // ---- The other variants' rules on a stand-in body. ----
        GameObject dummy=null;BossVariant stand=null;Health body=null;
        void Make(string boss,string id)
        {
            if(dummy)Object.Destroy(dummy);
            dummy=new GameObject("Stand-in "+id);dummy.transform.position=Ground(hall.TransformPoint(4,0,4));
            body=dummy.AddComponent<Health>();body.ConfigureState(5000,5000,false);
            stand=BossVariants.Attach(dummy,boss,null,BossVariants.Get(id));stand.Wrap();
        }
        int Take(Health h,CombatImpact hit){int a=h.CurrentHealth;h.ReceiveHit(hit);int d=a-h.CurrentHealth;h.ConfigureState(h.BaseMaxHealth,h.BaseMaxHealth,false);return d;}
        steps.Enqueue(("broken",()=>{
            Make("kista","broken");
            int limb=Take(body,Blow(me.transform,dummy.transform.position,"Cut","Strike",100,BodyPart.Limb));
            int chest=Take(body,Blow(me.transform,dummy.transform.position,"Cut","Strike",100,BodyPart.Body));
            int plate=Take(body,Blow(me.transform,dummy.transform.position,"Cut","Strike",100,BodyPart.Plate));
            Ok(chest>=limb*1.55f && plate>limb*1.4f,$"the Broken Sovereign's chest is the new weak point and his plate gives ({chest} chest, {plate} plate, {limb} limb)");
            Ok(BossVariants.Records.Of("kista").weakPoints.Contains("exposed chest"),"finding it is kept in the record");
            return true;},2));
        steps.Enqueue(("ascended",()=>{Make("kista","ascended");Fresh();Put(dummy.transform.position+dummy.transform.forward*1.2f);before=stand.HazardHits;return true;},2));
        steps.Enqueue(("stars",()=>stand.Stars>0 && stand.HazardHits>before,30*12));
        steps.Enqueue(("stars fell",()=>{Ok(stand.Stars>=3 && life.CurrentHealth<life.BaseMaxHealth,$"stars fall on the party, marked first ({stand.Stars})");Fresh();return true;},2));
        steps.Enqueue(("crystal",()=>{
            Make("colossus","crystal");
            Ok(stand.Growths==4,"the Crystal Colossus is armoured by four crystal growths");
            int plate=Take(body,Blow(me.transform,dummy.transform.position,"Cut","Strike",100,BodyPart.Plate));
            Ok(plate<=60,$"while they stand its plate takes little ({plate} of 100)");
            var growth=dummy.GetComponentsInChildren<Health>().First(h=>h!=body);
            int burnt=Take(growth,Blow(me.transform,growth.transform.position,"fireball","Magic",50));
            Ok(burnt<=15,$"fire barely marks a growth ({burnt} of 50)");
            growth.ReceiveHit(Blow(me.transform,growth.transform.position,"chain_lightning","Magic",45));
            return true;},2));
        steps.Enqueue(("shattered",()=>stand.Shattered>0,30));
        steps.Enqueue(("crystal shard",()=>{
            var shard=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Any(l=>l.GetData()?.definition && l.GetData().definition.name=="ColossusCrystal");
            Ok(stand.Growths==3 && shard,"lightning shatters a growth (twice the harm) and it drops Colossus Crystal");
            foreach(var g in dummy.GetComponentsInChildren<Health>().Where(h=>h!=body).ToList())g.TakeDamage(999);
            return true;},2));
        steps.Enqueue(("bare",()=>stand.Growths==0,30));
        steps.Enqueue(("bare plate",()=>{
            int plate=Take(body,Blow(me.transform,dummy.transform.position,"Cut","Strike",100,BodyPart.Plate));
            Ok(plate>=95,$"with every growth broken the plate takes full blows again ({plate})");
            Make("colossus","overheated");Fresh();
            return true;},2));
        steps.Enqueue(("overheated",()=>{
            if(frames<3)return false;
            life.ReceiveHit(Blow(dummy.transform,me.transform.position,"ColossusHammer","Strike",8));
            Ok(stand.Ignited==1 && (StatusBearer.Of(life,false)?.Has(StatusKind.Burning)??false),"the Overheated Colossus's blows set the struck alight");
            int frost=Take(body,Blow(me.transform,dummy.transform.position,"frost_nova","Magic",50));
            Ok(frost>=68,$"and frost bites it ({frost} of 50)");
            Object.Destroy(dummy);Fresh();
            return true;},10));
    }
}
