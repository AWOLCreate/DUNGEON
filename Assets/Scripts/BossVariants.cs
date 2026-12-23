using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 27 (sections 129-132): boss variants and boss mastery records.
// A variant changes how a boss fights, not only how much it can take:
//   Kista, the Sovereign
//     Cursed     a corrupted look; his blows curse; pools of curse open under the party and linger; holy magic burns
//                him and purifying magic dissolves the pools.
//     Broken     cracked and rusted plate: the plate gives, his exposed chest is the new weak point, his posture breaks
//                sooner but recovers fast, and his committed physical blows come faster, hit harder and carry more armour.
//     Ascended   gilded and haloed: his magic reaches further and hurts more, he awakens earlier, and once awakened stars
//                fall on the party; his posture holds longer. Rare, with a rare endgame reward.
//   Hollowdeep, the Iron Colossus
//     Overheated its blows set the struck alight, the furnace breaches earlier, its bared core takes more, and its recovery
//                windows vent heat around it: punish from range or wait. More lingering fire.
//     Crystal    crystal growths armour it: plate takes little while they stand, lightning and frost shatter them,
//                fire barely marks them; each growth can be broken for its own burst and material. Rare.
// A variant is never met before the standard boss has been beaten. The uncommon ones come with guild rank and riskier
// expeditions; the rare ones need rank C and a hard expedition, or a contract that names them (Request).
public static class BossVariants
{
    public sealed class Variant
    {
        public string id,boss,name,title,text;
        public bool rare;
        public Color tint,light;
        public string reward;int rewardValue;
        public string Reward=>reward;
        public int Value=>rewardValue;
        public Variant(string id,string boss,string name,string title,bool rare,Color tint,Color light,string reward,int value,string text)
        {this.id=id;this.boss=boss;this.name=name;this.title=title;this.rare=rare;this.tint=tint;this.light=light;this.reward=reward;rewardValue=value;this.text=text;}
    }
    public static readonly Variant[] All=
    {
        new("cursed","kista","The Cursed Sovereign","Crowned in Rot",false,new Color(.42f,.3f,.5f),new Color(.55f,.2f,.75f),"BossVariants/BlackenedSeal",260,
            "Curses with every blow and leaves pools of curse behind. Holy magic burns him; purifying magic clears the pools."),
        new("broken","kista","The Broken Sovereign","The Shattered Plate",false,new Color(.62f,.45f,.33f),new Color(1,.55f,.3f),"BossVariants/SunderedCrest",240,
            "Cracked plate gives under blows and his chest lies open, but he strikes faster and harder and steadies quickly."),
        new("ascended","kista","The Ascended Sovereign","Beyond the Throne",true,new Color(1.25f,1.15f,.8f),new Color(1,.9f,.55f),"BossVariants/AscendantStar",600,
            "Wider, stronger magic; awakens early and calls down stars. Rare."),
        new("overheated","colossus","The Overheated Colossus","The Furnace Unbanked",false,new Color(1.2f,.62f,.45f),new Color(1,.45f,.15f),"BossVariants/MoltenHeartstone",320,
            "Sets the struck alight, breaches early and vents heat when it rests. Punish it from range."),
        new("crystal","colossus","The Crystal Colossus","Grown Through with Light",true,new Color(.6f,.85f,1.1f),new Color(.45f,.8f,1),"BossVariants/PrismHeart",380,
            "Crystal growths armour its plate. Lightning and frost shatter them; fire barely marks them. Rare."),
        new("undrained","cathedral","The Undrained Chapel","The Tide That Stays",false,new Color(.62f,.86f,.95f),new Color(.3f,.75f,1),SeaBishop.Folder+"UndrainedPearl",340,
            "Both wheels are grown shut and the hall never drains. The water itself goes for whoever stands still in it."),
        new("gilded","cathedral","The Gilded Bishop","Crowned in Drowned Gold",true,new Color(1.3f,1.1f,.66f),new Color(1,.85f,.45f),SeaBishop.Folder+"GildedMitre",620,
            "Molts early. His waves come in threes and carry lightning. Rare."),
    };
    public static Variant Get(string id)=>All.FirstOrDefault(v=>v.id==id);
    public const string Force="Dungeon.BossVariant.Force";
    public static string StorageKey="Dungeon.Bosses";

    // A contract may name a variant: the next time that boss is met, it is that one.
    public static void Request(string variant){var v=Get(variant);if(v!=null){PlayerPrefs.SetString(StorageKey+".Request."+v.boss,v.id);PlayerPrefs.Save();}}
    public static string Requested(string boss)=>PlayerPrefs.GetString(StorageKey+".Request."+boss,"");

    // The odds, decided once from the expedition's own seed, so a reload meets the same boss.
    public static Variant Pick(string boss,System.Random rng,out string why)
    {
        why="";
        string forced=Cheats.BossVariant??UnityEditor_Force();
        if(forced!=null){why="forced";return forced=="standard"?null:Get(forced);}
        // Taken up again from a save: the one he was then.
        if(ExpeditionSave.Boss is BossSave.State met){why="saved";return met.variant==""?null:Get(met.variant);}
        if(Records.Defeats(boss)==0){why="the standard boss comes first";return null;}
        string asked=Requested(boss);
        if(asked!="" && Get(asked) is Variant named){PlayerPrefs.DeleteKey(StorageKey+".Request."+boss);why="contract";return named;}
        int rank=(int)GuildStanding.Current;
        var mods=ExpeditionModifiers.Active.Select(m=>m.id).ToList();
        bool hard=ExpeditionDifficulty.Live.tier>=ExpeditionDifficulty.Tier.Veteran || mods.Count>=2 || mods.Contains("royal") || mods.Contains("cursed") || mods.Contains("unstable");
        double roll=rng.NextDouble();
        var pool=All.Where(v=>v.boss==boss).ToList();
        var rare=pool.FirstOrDefault(v=>v.rare);
        double rareChance=rank>=(int)GuildRank.C?(hard?.3:.08):0;
        if(rare!=null && roll<rareChance){why=hard?"rank C and a hard expedition":"rank C";return rare;}
        var common=pool.Where(v=>!v.rare).ToList();
        if(common.Count==0 || rank<(int)GuildRank.E){why="rank too low";return null;}
        double commonChance=.25+(hard?.15:0);
        if(roll<rareChance+commonChance)
        {
            // The cursed expedition favours the Cursed Sovereign.
            var pick=mods.Contains("cursed") && common.Any(v=>v.id=="cursed")?Get("cursed"):common[rng.Next(common.Count)];
            why="uncommon";return pick;
        }
        why="standard";return null;
    }
    static string UnityEditor_Force()
    {
#if UNITY_EDITOR
        string f=UnityEditor.SessionState.GetString(Force,"");
        return f==""?null:f;
#else
        return null;
#endif
    }

    // Kista: the Sovereign's own copy of his moves, changed for the variant. Called from KistaSovereign.Bind.
    public static MonsterDefinition Prepare(MonsterDefinition d,KistaWorld w,out Variant v)
    {
        v=w?Pick("kista",w.plan.Stream(6200+w.plan.boss),out _):null;
        if(v==null)return d;
        var c=Object.Instantiate(d);c.name=d.name;
        foreach(var a in c.attacks)
        {
            if(v.id=="broken" && a.blockable && a.damage>0){a.startup*=.88f;a.recovery*=.8f;a.damage=Mathf.RoundToInt(a.damage*1.2f);a.armor=Mathf.Max(a.armor*1.5f,a.armor+10);}
            if(v.id=="ascended" && !a.blockable && a.damage>0){a.damage=Mathf.RoundToInt(a.damage*1.2f);a.reach*=1.15f;a.radius*=1.15f;}
        }
        return c;
    }
    // Attaches the variant's behaviour to a boss. Kista calls it from Bind; the Colossus from KistaWorld.CreateColossus.
    public static BossVariant Attach(GameObject boss,string key,KistaWorld w,Variant v,bool pick=false)
    {
        if(pick)v=w?Pick(key,w.plan.Stream(6200+w.plan.boss),out _):null;
        var b=boss.AddComponent<BossVariant>();
        b.Bind(key,w,v);
        return b;
    }

    // ---- 132. Boss mastery records -----------------------------------------------------------------------------------
    [System.Serializable] public sealed class Record{public string boss;public int defeats,bestGuards,armorBroken;public List<string> variants=new(),weakPoints=new();}
    [System.Serializable] sealed class Book{public List<Record> records=new();}
    public static class Records
    {
        static Book book;
        static Book Load(){if(book==null){book=JsonUtility.FromJson<Book>(PlayerPrefs.GetString(StorageKey+".Records","{}"))??new Book();}return book;}
        static void Save(){PlayerPrefs.SetString(StorageKey+".Records",JsonUtility.ToJson(Load()));PlayerPrefs.Save();}
        public static Record Of(string boss){var r=Load().records.FirstOrDefault(x=>x.boss==boss);if(r==null){r=new Record{boss=boss};Load().records.Add(r);}return r;}
        public static IEnumerable<Record> AllRecords=>Load().records.Where(r=>r.defeats>0 || r.weakPoints.Count>0);
        public static int Defeats(string boss)=>Load().records.FirstOrDefault(x=>x.boss==boss)?.defeats??0;
        public static void WeakPoint(string boss,string part){var r=Of(boss);if(!r.weakPoints.Contains(part)){r.weakPoints.Add(part);Save();}}
        public static void Defeated(string boss,Variant v,int guards,int broken)
        {
            var r=Of(boss);r.defeats++;r.bestGuards=Mathf.Max(r.bestGuards,guards);r.armorBroken+=broken;
            if(v!=null && !r.variants.Contains(v.id))r.variants.Add(v.id);
            Save();
            if(v!=null)GuildStanding.Award("variant:"+v.id,v.rare?120:60,"Defeated "+v.name);
        }
        public static void Forget(){book=new Book();PlayerPrefs.DeleteKey(StorageKey+".Records");foreach(var k in new[]{"kista","colossus","cathedral"})PlayerPrefs.DeleteKey(StorageKey+".Request."+k);}
    }
    public static string Describe(Record r)
    {
        string name=r.boss switch{"kista"=>"The Sovereign of Kista","cathedral"=>"The Sea Bishop",_=>"The Iron Colossus"};
        var lines=new List<string>{$"{name}: felled {r.defeats} time(s), best fight {r.bestGuards} perfect guard(s), armour broken {r.armorBroken} time(s)"};
        if(r.weakPoints.Count>0)lines.Add("   Weak points found: "+string.Join(", ",r.weakPoints));
        if(r.variants.Count>0)lines.Add("   Variants defeated: "+string.Join(", ",r.variants.Select(id=>Get(id)?.name??id)));
        return string.Join("\n",lines);
    }
}

// One boss's variant at work: its look, its added dangers, how it takes blows, its reward and its record.
public sealed class BossVariant:MonoBehaviour
{
    public BossVariants.Variant Variant {get;private set;}
    public string Boss {get;private set;}
    public int Cursed {get;private set;}
    public int Pools {get;private set;}
    public int Purified {get;private set;}
    public int Stars {get;private set;}
    public int Vents {get;private set;}
    public int Ignited {get;private set;}
    public int HazardHits {get;private set;}
    public int Growths=>growths.Count(g=>g.h && !g.h.IsDead);
    public int Shattered {get;private set;}
    // Fallen before the game was closed: counted already, and paid if it was.
    internal void Lay(bool paid){recorded=true;Rewarded=paid;deadAt=Time.time;}
    public bool Rewarded {get;private set;}
    public Health Life {get;private set;}
    KistaWorld world;
    KistaSovereign king;
    IronColossus colossus;
    SeaBishop bishop;
    readonly List<Health> watched=new();
    sealed class Zone{public GameObject go;public Vector3 at;public float radius,from,until,damage,tick;public StatusKind? status;public bool once,fired;public string kind;}
    readonly List<Zone> zones=new();
    sealed class Growth{public Health h;public string bone;public GameObject go;}
    readonly List<Growth> growths=new();
    int guardsAtStart=-1,breaksAtStart;
    float nextHazard,deadAt=-1;
    bool recorded;
    static Material unlit;

    public void Bind(string key,KistaWorld w,BossVariants.Variant v)
    {
        Boss=key;world=w;Variant=v;
        king=GetComponent<KistaSovereign>();colossus=GetComponent<IronColossus>();bishop=GetComponent<SeaBishop>();
        Life=king?king.Life:colossus&&colossus.Brain?colossus.Brain.Life:GetComponent<Health>();
        if(v!=null)
        {
            Look();
            if(king)
            {
                if(v.id=="broken"){king.posture.maximum*=.75f;king.posture.duration*=.7f;king.posture.respite*=.5f;}
                if(v.id=="ascended"){king.awakeningThreshold=.7f;king.posture.maximum*=1.2f;}
            }
            if(colossus)
            {
                if(v.id=="overheated"){colossus.breachAt=.65f;colossus.coreBonus=.8f;}
            }
            if(bishop && v.id=="gilded")bishop.moltAt=.62f;
            if(v.id=="crystal")Grow();
            if(w)w.HallFoe=v.name;
            AbilityMastery.Cast+=Cast;
        }
        nextHazard=Time.time+8;
    }
    void OnDestroy(){AbilityMastery.Cast-=Cast;foreach(var h in watched)if(h)h.Impact-=Struck;foreach(var z in zones)if(z.go)Destroy(z.go);}

    static Material Unlit(Color c){unlit??=Resources.Load<Material>("ExpeditionUnlit");var m=unlit?new Material(unlit):new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.color=c;return m;}
    // The look of it on a body: the one it was bound to, and any it changes into (the Sea Bishop's second).
    public void Dress(GameObject body)
    {
        if(Variant==null || !body)return;
        var block=new MaterialPropertyBlock();
        foreach(var r in body.GetComponentsInChildren<Renderer>(true))
        {
            if(r is ParticleSystemRenderer || r.name is "Gaze" or "Ember" or "Edge" || !r.sharedMaterial)continue;
            // Each surface of the body keeps its own colour under the tint.
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                var m=mats[i];
                string prop=!m?null:m.HasProperty("_BaseColor")?"_BaseColor":m.HasProperty("_Color")?"_Color":null;
                if(prop==null)continue;
                r.GetPropertyBlock(block,i);
                block.SetColor(prop,m.GetColor(prop)*Variant.tint);
                r.SetPropertyBlock(block,i);
            }
        }
    }
    void Look()
    {
        Dress(gameObject);
        var l=new GameObject("Variant light").AddComponent<Light>();l.transform.SetParent(transform,false);
        l.transform.localPosition=Vector3.up*2.6f;l.type=LightType.Point;l.color=Variant.light;l.range=6;l.intensity=1.6f;l.shadows=LightShadows.None;
    }

    // How a blow lands on the variant. Wraps whatever the boss already does.
    public void Wrap()
    {
        if(!Life)return;
        var inner=Life.Scale;
        Life.Scale=(hit,amount)=>Weigh(hit,inner!=null?inner(hit,amount):amount);
    }
    static bool Holy(string id)=>id=="consecration" || id=="divine_light" || id=="healing_light";
    static bool Shatters(string id)=>id=="chain_lightning" || id=="frost_nova";
    int Weigh(CombatImpact hit,int amount)
    {
        float s=1;string found=null;
        bool magic=hit.kind=="Magic";
        if(Variant!=null)switch(Variant.id)
        {
            // The Sovereign shrugs off part of all magic (DamageKinds.Feels), but not of this: it is his curse that it burns.
            case "cursed": if(magic && Holy(hit.id)){s*=1.5f/Mathf.Max(.1f,DamageKinds.Feels(this,DamageKinds.Of(hit)));found="holy magic";} break;
            case "broken":
                if(hit.part==BodyPart.Plate)s*=1.3f/.85f;
                if(hit.part==BodyPart.Body){s*=1.6f;found="exposed chest";}
                break;
            case "crystal":
                if(Growths>0 && hit.part==BodyPart.Plate && !magic)s*=.55f;
                if(magic && Shatters(hit.id)){s*=1.4f;found="lightning and frost";}
                if(magic && hit.id=="fireball")s*=.5f;
                break;
            case "overheated": if(magic && hit.id=="frost_nova"){s*=1.4f;found="frost";} break;
        }
        if(found==null && (hit.part==BodyPart.Joint || hit.part==BodyPart.Gap || hit.part==BodyPart.Head) && hit.source && hit.source.GetComponent<CombatController>())
            found=hit.part==BodyPart.Gap?"the seams of light":hit.part==BodyPart.Joint?"the joints":"the head";
        if(found!=null)BossVariants.Records.WeakPoint(Boss,found);
        return Mathf.RoundToInt(amount*s);
    }

    void Update()
    {
        if(!Life)return;
        bool fighting=Fighting;
        foreach(var h in RoyalHazard.Party())if(h && !watched.Contains(h)){watched.Add(h);h.Impact+=Struck;}
        var me=DungeonParty.Local<CombatController>();
        if(fighting && me && guardsAtStart<0){guardsAtStart=me.Deflections;breaksAtStart=Broken();}
        if(Life.IsDead)
        {
            if(deadAt<0){deadAt=Time.time;foreach(var z in zones)if(z.go)Destroy(z.go);zones.Clear();}
            if(!recorded){recorded=true;BossVariants.Records.Defeated(Boss,Variant,me&&guardsAtStart>=0?me.Deflections-guardsAtStart:0,Broken()-breaksAtStart);}
            if(!Rewarded && Time.time>deadAt+2.3f)Reward();
            return;
        }
        Zones();
        if(Variant==null || !fighting || DungeonParty.Guest || Time.time<nextHazard)return;
        var target=RoyalHazard.Party().Where(h=>h && !h.IsDead).OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
        if(!target)return;
        switch(Variant.id)
        {
            case "cursed":
                nextHazard=Time.time+9;Pools++;
                Mark(target.transform.position,2.2f,1.2f,7,4,StatusKind.Cursed,false,new Color(.4f,.1f,.55f),"curse");
                break;
            case "ascended":
                if(king && king.Stage<2){nextHazard=Time.time+1;break;}
                nextHazard=Time.time+7;
                for(int i=0;i<3;i++){Stars++;Mark(target.transform.position+Quaternion.Euler(0,120*i+Random.Range(-20,20),0)*Vector3.forward*(i==0?0:2.4f),1.6f,1.4f,.2f,22,null,true,new Color(1,.9f,.5f),"star");}
                break;
            case "overheated":
                nextHazard=Time.time+.5f;
                if(colossus && colossus.Now==IronColossus.Phase.Uncontained && (colossus.Exhausted || colossus.ChargeSpent || colossus.Brain.State==HuntState.Recovery))
                {
                    nextHazard=Time.time+3;Vents++;
                    Mark(transform.position,4.2f,.6f,.5f,18,StatusKind.Burning,true,new Color(1,.4f,.1f),"vent");
                }
                break;
            case "crystal":
                nextHazard=Time.time+11;
                if(Growths>0){Mark(target.transform.position,1.8f,1.1f,.2f,16,StatusKind.Frostbite,true,new Color(.5f,.85f,1),"shard");}
                break;
            case "undrained":
                nextHazard=Time.time+7;if(bishop)Pools+=bishop.Upwell();
                break;
        }
    }
    bool Fighting=>king?(king.Phase!="Throne" && king.Phase!="Rise" && !king.Fallen && !Life.IsDead):colossus?(colossus.Now==IronColossus.Phase.Fighting || colossus.Now==IronColossus.Phase.Uncontained):bishop?(bishop.Now==SeaBishop.Phase.Chapel || bishop.Now==SeaBishop.Phase.Bishop):!Life.IsDead;
    int Broken()=>king?king.posture.Breaks:colossus?colossus.Broken+Shattered:bishop?bishop.Fells+bishop.Strands:0;

    // A blow from the boss itself.
    void Struck(CombatImpact hit)
    {
        if(Variant==null || !hit.source || hit.damage<=0 || !(hit.source==transform || hit.source.IsChildOf(transform)))return;
        foreach(var p in watched)
        {
            if(!p || p.IsDead || (p.transform.position-hit.point).sqrMagnitude>9)continue;
            if(Variant.id=="cursed" && StatusBearer.Apply(p,StatusKind.Cursed))Cursed++;
            if(Variant.id=="overheated" && StatusBearer.Apply(p,StatusKind.Burning))Ignited++;
            break;
        }
    }

    void Mark(Vector3 at,float radius,float delay,float last,float damage,StatusKind? status,bool once,Color c,string kind)
    {
        NavMesh_Sample(ref at);
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);ColliderStrip.Strip(go);
        go.name="Variant "+kind;go.transform.position=at+Vector3.up*.03f;go.transform.localScale=new Vector3(radius*2,.01f,radius*2);
        var r=go.GetComponent<Renderer>();r.sharedMaterial=Unlit(c*.6f);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        zones.Add(new Zone{go=go,at=at,radius=radius,from=Time.time+delay,until=Time.time+delay+last,damage=damage,status=status,once=once,kind=kind,tick=Time.time+delay});
        AudioCuePlayer.Play(kind=="star"?"Decree":"Brace",at,Bus.Attacks,.55f);
    }
    static bool NavMesh_Sample(ref Vector3 at){if(UnityEngine.AI.NavMesh.SamplePosition(at,out var hit,2,UnityEngine.AI.NavMesh.AllAreas)){at=hit.position;return true;}return false;}
    void Zones()
    {
        for(int i=zones.Count-1;i>=0;i--)
        {
            var z=zones[i];
            if(!z.go || Time.time>=z.until){if(z.go)Destroy(z.go);zones.RemoveAt(i);continue;}
            if(Time.time<z.from)continue;
            if(!z.fired){z.fired=true;z.go.GetComponent<Renderer>().sharedMaterial.color*=1.8f;HuntCue.Burst(z.at+Vector3.up*.3f,Variant.light,12,Vector3.up);}
            if(Time.time<z.tick)continue;
            z.tick=Time.time+(z.once?999:1);
            foreach(var p in RoyalHazard.Party())
            {
                if(!p || p.IsDead)continue;
                var d=p.transform.position-z.at;d.y=0;
                if(d.sqrMagnitude>z.radius*z.radius)continue;
                HazardHits++;
                p.ReceiveHit(DamageKinds.Felt(p,z.status is StatusKind s?DamageKinds.Of(s):DamageType.Magic,Mathf.RoundToInt(z.damage)),z.at,z.once?.5f:0,z.once?2:0);
                if(z.status is StatusKind k)StatusBearer.Apply(p,k);
            }
            if(z.once){Destroy(z.go);zones.RemoveAt(i);}
        }
    }
    // Purifying magic clears curse pools it reaches.
    void Cast(AbilityDefinition a,Vector3 at)
    {
        if(Variant==null || Variant.id!="cursed" || a==null || !(a.id=="purification" || a.id=="consecration" || a.id=="divine_light"))return;
        for(int i=zones.Count-1;i>=0;i--)
        {
            var z=zones[i];
            if(z.kind!="curse" || (z.at-at).sqrMagnitude>(z.radius+(a.radius>0?a.radius:4))*(z.radius+(a.radius>0?a.radius:4)))continue;
            if(z.go){HuntCue.Burst(z.at+Vector3.up*.3f,new Color(1,.95f,.7f),14,Vector3.up);Destroy(z.go);}
            zones.RemoveAt(i);Purified++;
        }
    }
    public IEnumerable<string> ZoneKinds=>zones.Where(z=>z.go).Select(z=>z.kind);

    // ---- The Crystal Colossus's growths: four, on its shoulders and back, each with its own strength. ----
    void Grow()
    {
        string[] bones={"PlateL","PlateR","PlateB","PlateC"};
        foreach(var bone in bones)
        {
            var at=transform.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name==bone);
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name="Crystal growth "+bone;
            go.transform.SetParent(at?at:transform,false);
            go.transform.localPosition=at?Vector3.up*.25f:new Vector3(Random.Range(-.8f,.8f),2.6f,-.4f);
            go.transform.localRotation=Quaternion.Euler(35,45,20);go.transform.localScale=Vector3.one*.55f;
            go.GetComponent<Renderer>().sharedMaterial=Unlit(new Color(.55f,.85f,1)*1.4f);
            go.layer=gameObject.layer;
            var col=go.GetComponent<BoxCollider>();col.isTrigger=false;
            var h=go.AddComponent<Health>();h.ConfigureState(90,90,false);
            var g=new Growth{h=h,bone=bone,go=go};
            h.Scale=(hit,amount)=>Mathf.RoundToInt(amount*(hit.kind=="Magic" && Shatters(hit.id)?2:hit.kind=="Magic" && hit.id=="fireball"?.3f:1));
            h.Died+=()=>Shatter(g);
            growths.Add(g);
        }
    }
    void Shatter(Growth g)
    {
        Shattered++;
        var at=g.go?g.go.transform.position:transform.position;
        HuntCue.Burst(at,new Color(.55f,.85f,1),24);
        AudioCuePlayer.Play("Break",at,Bus.Attacks,.8f);
        foreach(var p in RoyalHazard.Party())if(p && !p.IsDead && (p.transform.position-at).sqrMagnitude<4){p.ReceiveHit(10,at,.4f,2);HazardHits++;}
        if(!DungeonParty.Guest)Drop("BossVariants/ColossusCrystal",at+Vector3.up*.4f);
        if(g.go)Destroy(g.go);
    }

    void Reward()
    {
        Rewarded=true;
        if(Variant==null || DungeonParty.Guest)return;
        Drop(Variant.Reward,transform.position+Vector3.up+transform.forward*1.6f);
    }
    public int Drops {get;private set;}
    void Drop(string path,Vector3 at)
    {
        var item=Resources.Load<ItemDefinition>(path);
        if(!item || !item.worldPrefab)return;
        var loot=Instantiate(item.worldPrefab,at,Quaternion.identity);
        loot.GetComponent<LootItem>().SetData(item.Create());
        Drops++;
    }
}
