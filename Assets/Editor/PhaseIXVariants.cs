using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase IX M11: creature variants. Two runs, because a lab run is ninety-five seconds long.
//   Unity -batchmode -executeMethod PhaseIIITest.Variants     data, bodies, the scavengers, the alpha, where they are met
//   Unity -batchmode -executeMethod PhaseIIITest.Variants2    the shadow hound, the two brutes, carving
public static partial class PhaseIIITest
{
    sealed class Fixed : System.Random
    {
        readonly double v;
        public Fixed(double value){v=value;}
        public override double NextDouble()=>v;
    }
    static MonsterBrain Var(Tribe tribe,string id,Vector3 at,float yaw=180)
    {
        var d=id==""?Resources.Load<MonsterDefinition>("Hunt/"+tribe):CreatureVariants.Make(tribe,id);
        return CreatureVariants.Spawn(d,at,Quaternion.Euler(0,yaw,0));
    }
    static IEnumerable Wait(float seconds,System.Func<bool> until=null){float end=Time.time+seconds;while(Time.time<end && (until==null || !until()))yield return null;}
    static CombatImpact Blow(Transform from,MonsterBrain at,int damage)=>new CombatImpact(from,at.transform.position+Vector3.up*.8f,"test","Blow",damage,0,0);

    static IEnumerator VariantsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(5000,5000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=true;
        var rules=VariantTuning.Live;
        // The court is 48 m square about the origin and the arena stands near its south edge: this is the far side.
        var far=new Vector3(-6,.12f,20);
        PlacePlayer(far);
        yield return null;

        // --- The table ------------------------------------------------------------------------------------------------
        var plain=new Dictionary<Tribe,MonsterDefinition>();
        foreach(var t in new[]{Tribe.Scavenger,Tribe.Hound,Tribe.Brute,Tribe.Penitent,Tribe.SluiceEel})plain[t]=CreatureVariants.Base(t);
        int hp0=plain[Tribe.Scavenger].hp;float caution0=plain[Tribe.Scavenger].caution;int rows0=plain[Tribe.Brute].harvest.Length,blow0=plain[Tribe.Hound].attacks[0].damage;
        var defs=rules.table.ToDictionary(v=>v.id,v=>CreatureVariants.Make(plain[v.tribe],v.id));
        // More than health and colour: each must change how it is fought (a trick or its mind) and what it wears and yields.
        bool Tricks(VariantDefinition v)=>v.guard>0 || v.feint>0 || v.slip>0 || v.rally>0 || v.fade>0 || v.quake>0 || v.inflict || v.armor>0;
        bool table=rules.table.Length==8 && rules.table.GroupBy(v=>v.tribe).All(g=>g.Count()==(g.Key is Tribe.Penitent or Tribe.SluiceEel?1:2)) && rules.table.All(v=>v.title!="" && v.role.Length>30 && Tricks(v) && v.pieces.Length>0 && v.spoils.Length>0 && v.chance>0) &&
            rules.table.All(v=>v.pieces.All(k=>Resources.Load<GameObject>("Variants/"+k)) && v.spoils.All(s=>{var i=CreatureVariants.Spoil(s.item);return i && i.worldPrefab && i.icon && i.displayName!="";}));
        bool laid=defs.All(kv=>kv.Value!=plain[rules.For(kv.Key).tribe] && kv.Value.title==rules.For(kv.Key).title && CreatureVariants.Of(kv.Value)==rules.For(kv.Key) && kv.Value.harvest.Length==plain[kv.Value.tribe].harvest.Length+rules.For(kv.Key).spoils.Length) &&
            CreatureVariants.Make(plain[Tribe.Hound],"alpha")==defs["alpha"] && CreatureVariants.Make(plain[Tribe.Hound],"armored")==plain[Tribe.Hound] && CreatureVariants.Of(plain[Tribe.Hound])==null;
        bool untouched=plain[Tribe.Scavenger].hp==hp0 && plain[Tribe.Scavenger].caution==caution0 && plain[Tribe.Brute].harvest.Length==rows0 && plain[Tribe.Hound].attacks[0].damage==blow0;
        var a=defs["armored"];var an=defs["ancient"];var al=defs["alpha"];
        bool numbers=a.hp==Mathf.RoundToInt(hp0*1.35f) && a.Rule(BodyPart.Limb).health>1 && a.Rule(BodyPart.Body).health<.6f && plain[Tribe.Scavenger].Rule(BodyPart.Limb).health<1 && plain[Tribe.Scavenger].Rule(BodyPart.Head).health>a.Rule(BodyPart.Head).health &&
            an.attacks.All(s=>s.armor>=26) && plain[Tribe.Brute].attacks.Count(s=>s.armor>0)<an.attacks.Length && an.attacks.Zip(plain[Tribe.Brute].attacks,(x,y)=>Mathf.Approximately(x.turn,y.turn*.55f) && Mathf.Approximately(x.recovery,y.recovery*1.25f)).All(x=>x) &&
            al.attacks[0].damage==Mathf.RoundToInt(blow0*1.25f) && Mathf.Approximately(al.radius,plain[Tribe.Hound].radius*1.32f) && Mathf.Approximately(al.attacks[1].reach,plain[Tribe.Hound].attacks[1].reach*1.32f) && al.callRange==26 && defs["shadow"].lightShy==1 && defs["trickster"].caution>caution0;
        Check(table && laid && untouched && numbers,
            $"eight variants are rows of data, two for each of Scavenger, Hound and Brute and one each for the cathedral's Penitent and eel; each has a role, something worn, something carved, and at least one trick beyond health and colour; each is the base creature with the row laid over it and the base is left as it was ({string.Join(", ",rules.table.Select(v=>v.title+" "+defs[v.id].hp+" hp"))})");

        // --- Bodies ---------------------------------------------------------------------------------------------------
        var row=new List<MonsterBrain>();
        var ids=new[]{"","armored","trickster","","alpha","shadow","","ancient","cursed"};
        var tribes=new[]{Tribe.Scavenger,Tribe.Scavenger,Tribe.Scavenger,Tribe.Hound,Tribe.Hound,Tribe.Hound,Tribe.Brute,Tribe.Brute,Tribe.Brute};
        float[] xs={-9,-7.4f,-5.8f,-3.6f,-1.4f,1,3.6f,6.6f,9.8f};
        float glare0=rules.For("shadow").glare;rules.For("shadow").glare=-1;
        for(int i=0;i<ids.Length;i++){var m=Var(tribes[i],ids[i],arena+new Vector3(xs[i],0,0));m.enabled=false;row.Add(m);}
        yield return null;yield return null;
        bool bodies=true;string seen="";
        for(int i=0;i<ids.Length;i++)
        {
            var m=row[i];var v=m.GetComponent<CreatureVariant>();
            if(ids[i]==""){bodies&=!v && m.Life.maxHealth==plain[tribes[i]].hp && Mathf.Approximately(m.transform.localScale.x,1);continue;}
            var rule=rules.For(ids[i]);
            bodies&=v && v.rule==rule && (v.Own?v.Pieces==0:v.Pieces==rule.pieces.Length) && m.Life.maxHealth==defs[ids[i]].hp && m.Life.CurrentHealth==defs[ids[i]].hp && Mathf.Approximately(m.transform.localScale.x,rule.scale) && m.data==defs[ids[i]] && m.name==rule.title;
            seen+=$"{rule.title} {m.Life.maxHealth} hp {(v.Own?"in a body of its own":$"wearing {v.Pieces}")}; ";
        }
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Variants_Scavengers",arena+new Vector3(-7.4f,.8f,0),-20,2.6f);
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Variants_Hounds",arena+new Vector3(-1.3f,.7f,0),-20,3.2f);
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Variants_Brutes",arena+new Vector3(6.6f,1.5f,0),-20,5.2f);
        bool glowing=row[8].GetComponentInChildren<Light>() && !row[7].GetComponentInChildren<Light>();
        Check(bodies && glowing,"each variant wakes as itself beside its plain kin: "+seen+"a plain creature carries nothing extra; only the cursed one gives light");
        foreach(var m in row)Object.Destroy(m.gameObject);
        rules.For("shadow").glare=glare0;
        yield return null;

        // --- Armored Scavenger: plate from the front ------------------------------------------------------------------
        var post=new GameObject("Variant striker").transform;
        var guard=Var(Tribe.Scavenger,"armored",arena);
        var gv=guard.GetComponent<CreatureVariant>();
        yield return null;yield return null;
        int Hit(MonsterBrain m,Vector3 from,int damage){post.position=m.transform.position+from;int before=m.Life.CurrentHealth;m.Life.ReceiveHit(Blow(post,m,damage));return before-m.Life.CurrentHealth;}
        bool standing=gv.Guarding(guard.transform.position+guard.transform.forward*2) && !gv.Guarding(guard.transform.position-guard.transform.forward*2);
        int front=Hit(guard,guard.transform.forward*2,10);
        foreach(var _ in Wait(2.2f))yield return null;
        int back=Hit(guard,-guard.transform.forward*2,10);
        foreach(var _ in Wait(2.2f))yield return null;
        int flank=Hit(guard,guard.transform.right*2,10);
        foreach(var _ in Wait(2.2f))yield return null;
        int heavy=Hit(guard,guard.transform.forward*2,30);
        yield return null;
        bool reeling=guard.State==HuntState.Flinch || guard.State==HuntState.Stagger;
        int open=Hit(guard,guard.transform.forward*2,10);
        var bare=Var(Tribe.Scavenger,"",arena+Vector3.right*4);
        yield return null;
        int usual=Hit(bare,bare.transform.forward*2,10);
        Check(standing && front==4 && back==10 && flank==10 && heavy==12 && reeling && open==10 && usual==10 && gv.Turned==2,
            $"an Armored Scavenger standing its ground turns a blow of 10 from the front into {front}, takes {back} from behind and {flank} from the flank; a blow heavy enough to rock it (30 becomes {heavy}) leaves it open, and the next from the front lands for {open}. A plain Scavenger takes {usual}");
        Object.Destroy(guard.gameObject);Object.Destroy(bare.gameObject);
        yield return null;

        // --- Scavenger Trickster: feints, then away -------------------------------------------------------------------
        PlacePlayer(arena);
        var trick=Var(Tribe.Scavenger,"trickster",arena+Vector3.forward*4);
        var tv=trick.GetComponent<CreatureVariant>();
        tv.dice=new Fixed(0);
        int life=hp.CurrentHealth;int wound=0;
        float began=Time.time;
        while(Time.time<began+16 && tv.Feints<2){if(trick.State==HuntState.Prepare)wound++;yield return null;}
        int feints=tv.Feints;bool unhurt=hp.CurrentHealth==life;float feintTime=Time.time-began;
        // Now every strike is real and none is followed by a retreat.
        tv.dice=new Fixed(.999);
        foreach(var _ in Wait(12,()=>hp.CurrentHealth<life))yield return null;
        bool struck=hp.CurrentHealth<life;int slipsNone=tv.Slips;
        // Real strikes, and away after each.
        float feint0=tv.rule.feint;tv.rule.feint=0;tv.dice=new Fixed(0);
        foreach(var _ in Wait(12,()=>tv.Slips>0))yield return null;
        bool away=tv.Slips>0 && (trick.State==HuntState.Retreat || trick.State==HuntState.Position || trick.State==HuntState.Flee);
        tv.rule.feint=feint0;
        Check(feints>=2 && unhurt && struck && slipsNone==0 && away && Mathf.Approximately(trick.voicePitch,1.22f),
            $"a Trickster made to feint winds up and abandons {feints} strikes in {feintTime:F1}s without landing one; left to strike it lands one; made to slip it breaks away after its strike ({tv.Slips}). It is smaller, quicker ({trick.data.speed:F1} against {plain[Tribe.Scavenger].speed:F1}), frailer ({trick.Life.maxHealth} hp), and speaks higher");
        Object.Destroy(trick.gameObject);
        hp.ConfigureState(5000,5000,false);
        yield return null;

        // --- Alpha Hollow Hound: the pack comes, and breaks --------------------------------------------------------------
        // East of the benches and dummies, where there is open floor to run across.
        var packAt=arena+new Vector3(16,0,12);
        var one=Var(Tribe.Hound,"",packAt+Vector3.right*2,0);var two=Var(Tribe.Hound,"",packAt+Vector3.left*2,0);
        yield return null;yield return null;
        bool idle=!one.Target && !two.Target && one.State!=HuntState.Investigate;
        PlacePlayer(arena+Vector3.back*7.5f,0);
        var alpha=Var(Tribe.Hound,"alpha",arena+Vector3.back+Vector3.right*2,200);
        var av=alpha.GetComponent<CreatureVariant>();
        foreach(var _ in Wait(5,()=>av.Rallied>=2))yield return null;
        yield return null;
        float apart=(one.transform.position-alpha.transform.position).magnitude;
        bool came=av.Rallied>=2 && alpha.Target==hp && (one.State==HuntState.Investigate || one.Target) && (two.State==HuntState.Investigate || two.Target) && (one.HeardAt-p.transform.position).magnitude<3;
        // The player walks into the pack as it comes.
        foreach(var _ in Wait(1.5f))yield return null;
        PlacePlayer((one.transform.position+two.transform.position)*.5f+(one.transform.forward+two.transform.forward).normalized*5,0);
        foreach(var _ in Wait(6,()=>one.Target && two.Target))yield return null;
        bool joined=one.Target==hp && two.Target==hp;
        float near1=(one.transform.position-p.transform.position).magnitude,near2=(two.transform.position-p.transform.position).magnitude;
        alpha.Life.TakeDamage(99999);
        yield return null;
        bool broke=joined && av.Routed==2 && one.State==HuntState.Flee && two.State==HuntState.Flee;
        foreach(var _ in Wait(1.5f))yield return null;
        float ran1=(one.transform.position-p.transform.position).magnitude-near1,ran2=(two.transform.position-p.transform.position).magnitude-near2;
        broke&=ran1>3 && ran2>3 && one.State==HuntState.Flee && two.State==HuntState.Flee;
        Check(idle && came && broke && apart>plain[Tribe.Hound].callRange && Mathf.Approximately(alpha.voicePitch,.7f),
            $"an Alpha sights the player and two hounds {apart:F0} m off, further than a hound's own call carries ({plain[Tribe.Hound].callRange:F0} m), come at its howl and join the hunt; when it falls both break and run: {ran1:F0} and {ran2:F0} m further from the player a second and a half later. It stands {alpha.transform.localScale.x:F2} times a hound's size with a mane of bone and speaks lower");
        Object.Destroy(alpha.gameObject);Object.Destroy(one.gameObject);Object.Destroy(two.gameObject);
        PlacePlayer(far);
        yield return null;

        // --- Where they are met ---------------------------------------------------------------------------------------
        float Odd(string id,float depth,int day,bool dark=false,bool night=false)=>CreatureVariants.Odds(rules.For(id),depth,day,dark,night);
        bool gates=Odd("armored",.1f,1)==0 && Mathf.Approximately(Odd("armored",.2f,1),.22f) && Odd("armored",.2f,4)>Odd("armored",.2f,1) && Odd("armored",.2f,1,false,true)>Odd("armored",.2f,1) && Odd("armored",.2f,60)<=rules.chanceCap &&
            Odd("shadow",.9f,3)==0 && Odd("shadow",.9f,3,true)>0 && Odd("cursed",.9f,1)==0 && Odd("cursed",.9f,2)>0 && Odd("ancient",.5f,5)==0 && Odd("alpha",.3f,5)==0 && Odd("alpha",.5f,1)>0;
        var tally=new Dictionary<string,int>();int leaders=0,plainDens=0,shallow=0;
        for(int k=0;k<3000;k++)
        {
            var t=(Tribe)(k%3);
            var got=CreatureVariants.Pick(plain[t],.9f,3,new System.Random(k*7+1),k%2==0,false,out var lead);
            if(lead){leaders++;if(got!=plain[t] || CreatureVariants.Of(lead).id!="alpha")leaders=-99999;}
            var v=CreatureVariants.Of(got);
            if(v!=null){tally.TryGetValue(v.id,out int n);tally[v.id]=n+1;if(v.tribe!=t)leaders=-99999;}
            else if(!lead)plainDens++;
            if(CreatureVariants.Pick(plain[t],.05f,1,new System.Random(k*7+1),true,false,out var none)!=plain[t] || none)shallow++;
        }
        var again=CreatureVariants.Pick(plain[Tribe.Brute],.9f,3,new System.Random(41),false,false,out _);var same=CreatureVariants.Pick(plain[Tribe.Brute],.9f,3,new System.Random(41),false,false,out _);
        rules.enabled=false;
        int off=Enumerable.Range(0,300).Count(k=>CreatureVariants.Pick(plain[(Tribe)(k%3)],.9f,5,new System.Random(k),true,true,out var l)!=plain[(Tribe)(k%3)] || l);
        rules.enabled=true;
        var crystal=Resources.Load<MonsterDefinition>("Hunt/Crystalback");
        bool others=!crystal || Enumerable.Range(0,100).All(k=>CreatureVariants.Pick(crystal,.9f,5,new System.Random(k),true,true,out var l)==crystal && !l);
        Check(gates && leaders>100 && shallow==0 && again==same && off==0 && others && plainDens>1000 && new[]{"armored","trickster","shadow","ancient","cursed"}.All(id=>tally.ContainsKey(id) && tally[id]>60),
            $"each variant has a least depth and day, the odds grow with the days and with night arrivals and stop at {rules.chanceCap:P0}; a Shadow Hound only in a dark room, a Cursed Brute never on the first day. Of 3000 deep dens on day 3: {plainDens} plain, {leaders} led by an Alpha, {string.Join(", ",tally.OrderBy(kv=>kv.Key).Select(kv=>kv.Key+" "+kv.Value))}; none of 3000 at the gate; the same seed chooses the same; other tribes and the switch leave dens as they were");

        // --- A den with a leader --------------------------------------------------------------------------------------
        var den=HuntSpawner.Place(Tribe.Hound,arena+Vector3.forward*3,null);
        den.count=3;den.maximum=3;den.delay=.15f;den.triggerDistance=0;
        den.leader=defs["alpha"];
        foreach(var _ in Wait(4,()=>den.GetComponentsInChildren<MonsterBrain>().Length>=3))yield return null;
        yield return null;
        var pack=den.GetComponentsInChildren<MonsterBrain>();
        Check(pack.Length==3 && pack.Count(m=>m.GetComponent<CreatureVariant>())==1 && pack.Count(m=>m.data==plain[Tribe.Hound])==2 && pack[0].GetComponent<CreatureVariant>(),
            $"a den given a leader sends the Alpha first and then its ordinary pack: {string.Join(", ",pack.Select(m=>m.data.title))}");
        Object.Destroy(den.gameObject);Object.Destroy(post.gameObject);
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }

    static IEnumerator Variants2Run()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(5000,5000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=true;
        var rules=VariantTuning.Live;
        // The court is 48 m square about the origin and the arena stands near its south edge: this is the far side.
        var far=new Vector3(-6,.12f,20);
        var post=new GameObject("Variant striker").transform;
        int Hit(MonsterBrain m,Vector3 from,int damage){post.position=m.transform.position+from;int before=m.Life.CurrentHealth;m.Life.ReceiveHit(Blow(post,m,damage));return before-m.Life.CurrentHealth;}
        PlacePlayer(far);
        yield return null;

        // --- Shadow Hound ---------------------------------------------------------------------------------------------
        // The lab is lit. The light that counts as "seen" is raised out of reach to stand for a dark room, and dropped to stand for a lamp.
        var sr=rules.For("shadow");float glare0=sr.glare;
        var shade=Var(Tribe.Hound,"shadow",arena);
        var sv=shade.GetComponent<CreatureVariant>();
        float level=LightProbe.At(arena+Vector3.up*.6f);
        sr.glare=99;
        foreach(var _ in Wait(1.6f))yield return null;
        float unseen=sv.Shown;bool darkNow=!sv.Lit;
        var eyes=shade.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name.StartsWith("ShadowEyes"));
        var hide=shade.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault();
        float hideAlpha=hide?hide.sharedMaterial.GetColor("_BaseColor").a:-1;
        bool eyesStay=sv.Own?shade.GetComponent<BeastFire>() is BeastFire burn && burn.Stays>0:eyes && eyes.sharedMaterial.color.a>.99f && eyes.sharedMaterial.IsKeywordEnabled("_EMISSION");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Variants_ShadowDark",shade.transform.position+Vector3.up*.6f,150,1.6f);
        int inDark=Hit(shade,Vector3.back*2,20);
        yield return null;
        sr.glare=-1;
        foreach(var _ in Wait(.6f))yield return null;
        float whole=sv.Shown;bool litNow=sv.Lit;int noDazzle=sv.Dazzled;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Variants_ShadowLit",shade.transform.position+Vector3.up*.6f,150,1.6f);
        int inLight=Hit(shade,Vector3.back*2,20);
        // Stalking the player in the dark, and a light thrown on it.
        sr.glare=99;
        shade.Life.RestoreHealth(999);
        PlacePlayer(shade.transform.position+Vector3.back*7.5f,0);
        bool stalked=false;
        foreach(var _ in Wait(6,()=>stalked)){stalked|=shade.Stalking;yield return null;}
        float duringStalk=sv.Shown;
        sr.glare=-1;
        yield return null;yield return null;
        bool dazzled=sv.Dazzled==1 && shade.State==HuntState.Retreat;
        foreach(var _ in Wait(.5f))yield return null;
        sr.glare=99;
        yield return null;
        sr.glare=-1;
        yield return null;yield return null;
        bool notTwice=sv.Dazzled==1;
        sr.glare=glare0;
        Check(darkNow && unseen<.16f && unseen>.1f && Mathf.Abs(hideAlpha-unseen)<.02f && eyesStay && inDark==20 && litNow && whole>.99f && noDazzle==0 && inLight==27 && stalked && duringStalk<.2f && dazzled && notTwice,
            $"a Shadow Hound in the dark fades to {unseen:P0} of itself while its eyes stay lit; in light it shows whole; a blow of 20 is worth {inDark} in the dark and {inLight} in the light; it stalked the player unseen, and a light thrown on it made it break away, once and not again inside {sr.dazzleSeconds:F0} seconds (lab light level {level:F2}; dark and light were set by moving its threshold)");
        Object.Destroy(shade.gameObject);
        PlacePlayer(far);
        yield return null;

        // --- Ancient Grave Brute: the ring ----------------------------------------------------------------------------
        var ancient=CreatureVariants.Make(Tribe.Brute,"ancient");
        var all=ancient.attacks;ancient.attacks=all.Where(s=>s.id=="Smash").ToArray();
        PlacePlayer(arena,0);
        var old=CreatureVariants.Spawn(ancient,arena+Vector3.forward*5,Quaternion.Euler(0,180,0));
        var ov=old.GetComponent<CreatureVariant>();
        int rings0=QuakeRing.Shown;
        // First smash: step out of the blow but stay in the ring.
        foreach(var _ in Wait(14,()=>old.State==HuntState.Prepare))yield return null;
        bool armored=false;
        var mark=old.transform.position+old.transform.forward*old.Strike.reach;
        PlacePlayer(mark+old.transform.right*3,0);
        int life=hp.CurrentHealth;
        foreach(var _ in Wait(5,()=>ov.Quakes>=1)){armored|=old.Armored;yield return null;}
        yield return null;
        int shaken=ov.Shaken,ringHurt=life-hp.CurrentHealth;float gap=(p.transform.position-mark).magnitude;
        // Second smash: stand clear of the ring.
        foreach(var _ in Wait(3,()=>old.State!=HuntState.Recovery && old.State!=HuntState.Active))yield return null;
        foreach(var _ in Wait(14,()=>old.State==HuntState.Prepare))yield return null;
        mark=old.transform.position+old.transform.forward*old.Strike.reach;
        PlacePlayer(mark+old.transform.right*7,0);
        life=hp.CurrentHealth;
        foreach(var _ in Wait(5,()=>ov.Quakes>=2))yield return null;
        yield return null;
        bool clear=ov.Quakes==2 && ov.Shaken==shaken && hp.CurrentHealth==life;
        ancient.attacks=all;
        int bleed=StatusBearer.Apply(old.Life,StatusKind.Bleeding)?1:0;
        Check(armored && shaken==1 && ringHurt>0 && ringHurt<=18 && clear && QuakeRing.Shown==rings0+2 && bleed==0,
            $"an Ancient Brute's smash throws a ring along the floor: standing {gap:F1} m from where it fell, out of the blow itself, the player took {ringHurt}; standing 7 m off, nothing. Its blows are armoured while it swings, and it does not bleed");
        Object.Destroy(old.gameObject);
        PlacePlayer(far);
        hp.ConfigureState(5000,5000,false);
        yield return null;

        // --- Cursed Grave Brute ---------------------------------------------------------------------------------------
        var me=StatusBearer.Of(p);me.Cleanse();
        PlacePlayer(arena,0);
        var cursed=Var(Tribe.Brute,"cursed",arena+Vector3.forward*4);
        var cv=cursed.GetComponent<CreatureVariant>();
        var bare=Var(Tribe.Brute,"",far+Vector3.back*5,0);bare.enabled=false;
        life=hp.CurrentHealth;
        foreach(var _ in Wait(16,()=>hp.CurrentHealth<life))yield return null;
        yield return null;
        bool marked=hp.CurrentHealth<life && me.Has(StatusKind.Cursed) && cv.Inflicted>=1;
        PlacePlayer(far);
        bool refuses=!StatusBearer.Apply(cursed.Life,StatusKind.Cursed);
        StatusBearer.Apply(cursed.Life,StatusKind.Burning);StatusBearer.Apply(bare.Life,StatusKind.Burning);
        float burnCursed=StatusBearer.Of(cursed.Life).Left(StatusKind.Burning),burnPlain=StatusBearer.Of(bare.Life).Left(StatusKind.Burning);
        var lamp=cursed.GetComponentInChildren<Light>();
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Variants_Cursed",cursed.transform.position+Vector3.up*1.5f,150,4.6f);
        Check(marked && refuses && burnPlain>0 && Mathf.Abs(burnCursed/burnPlain-.4f)<.05f && lamp && lamp.color.b>lamp.color.g && Mathf.Approximately(cursed.voicePitch,.6f),
            $"a Cursed Brute's blow that lands leaves the player cursed; it cannot itself be cursed, and burns for {burnCursed:F1}s where a plain Brute burns for {burnPlain:F1}s; it gives off a violet light and speaks lowest of all");
        me.Cleanse();
        Object.Destroy(bare.gameObject);

        // --- Carving --------------------------------------------------------------------------------------------------
        // By the player's hand: nothing is owed on a body nobody hurt (KillCredit).
        Health.Dealer=p.transform;cursed.Life.TakeDamage(99999);Health.Dealer=null;
        bool dimmed=!lamp.enabled;
        var body=cursed.GetComponent<Carvable>();
        foreach(var _ in Wait(4,()=>body.CanCarve))yield return null;
        PlacePlayer(cursed.transform.position+Vector3.back*(cursed.data.radius+1),0);
        yield return null;
        bool begun=body.Begin(p);
        LootItem marrow=null;
        foreach(var _ in Wait(12,()=>marrow)){marrow=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).FirstOrDefault(l=>l.itemName=="Cursed Marrow");yield return null;}
        int slots=bag.items.Count;
        bool kept=marrow && bag.Collect(marrow);
        var mine=bag.items.LastOrDefault();
        Check(begun && kept && bag.items.Count==slots+1 && mine.definition.category==ItemKind.Material && mine.value==180 && dimmed,
            $"carved, the Cursed Brute yields Cursed Marrow besides a Brute's usual materials ({(mine!=null?mine.itemName+" x"+mine.quantity+", "+mine.value+" gold each":"nothing")}); its light goes out when it dies");
        Object.Destroy(post.gameObject);
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }
}
