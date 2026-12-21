using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// RR-008: is the first Kista day survivable for a new player? A scripted novice with a starting kit (Iron Sword,
// leather jerkin and leggings, base attributes, 100 health) meets the day-one dens of a Kista expedition in turn
// (KistaWorld under NoviceGrace: the two Scavenger rooms, then three Hound dens, one at a time; no Brute) with no
// healing between them but three bandages, used between fights below 70 health. The novice walks in, swings when in reach, guards four blows in ten and dodges three in ten, each at a random
// moment of the wind-up (so most are late or early, never a practised parry), and lets the rest land.
// Three beginners, ten seeds each: careful on day one (target at least 7 survive), reckless on day one (swings only, no
// bandages; target at least 3 fewer than careful, so careful play pays off), and careful on day two with the grace over
// and the deep Brute back (measured, not checked). Pass -noviceonly careful|reckless to run one. On 2026-12-16: 9, 4 and 2 of 10.
//   Unity -batchmode -executeMethod PhaseIIITest.Novice     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Novice()=>Begin("novice",CombatLabBuild.Scene);
    static readonly string[][] DayOne={new[]{"Scavenger"},new[]{"Scavenger"},new[]{"Hound"},new[]{"Hound"},new[]{"Hound"}};
    // Day two of a first expedition: the grace is over and the Kista dens are as the game places them, the deep Brute included.
    static readonly string[][] DayTwo={new[]{"Scavenger"},new[]{"Scavenger"},new[]{"Hound"},new[]{"Hound"},new[]{"Hound"},new[]{"Hound"},new[]{"Brute"}};
    static IEnumerator NoviceRun()
    {
        string was=CharacterSkills.StorageKey;
        CharacterSkills.UseStore("Dungeon.NoviceCheck.Character");CharacterSkills.ResetCharacter();
        var args=System.Environment.GetCommandLineArgs();string only=args.SkipWhile(a=>a!="-noviceonly").Skip(1).FirstOrDefault();
        // Careful: guards, dodges and bandages. Reckless: swings and nothing else. Careful play should pay off.
        var profiles=new[]{("careful day one",DayOne,true,true),("reckless day one",DayOne,true,false),("careful day two",DayTwo,false,true)};
        // -noviceonly growth: the first campaigns measured (never checked), the grace over. One adventurer alone against single dens and
        // against pairs, with the attribute points of 0 to 3 campaigns won (half Strength, half Vitality) and the same starting kit.
        if(only=="growth")
        {
            try
            {
                foreach(var (name,route) in new[]{("alone, dens of day two",DayTwo),("alone, pairs",Pairs)})
                    for(int won=0;won<=3;won++)
                    {
                        // One case a process (-novicecase 0..7), so no case inherits another's wear, kit or wounds.
                        int id=(route==Pairs?4:0)+won;
                        if(args.Contains("-novicecase") && args.SkipWhile(a=>a!="-novicecase").Skip(1).First()!=id.ToString())continue;
                        CharacterSkills.ResetCharacter();
                        int points=CharacterProgress.StartPoints+won*CharacterProgress.CampaignReward; // with the points a new character starts with
                        if(points>0)
                        {
                            if(points>CharacterSkills.UnspentPoints)CharacterSkills.AwardCampaign("novice-growth-"+won,points-CharacterSkills.UnspentPoints,out _);
                            var add=new int[CharacterStats.Count];add[(int)CharacterStats.Attribute.Strength]=points-points/2;add[(int)CharacterStats.Attribute.Vitality]=points/2;
                            if(!CharacterSkills.Allocate(add,out var why))Debug.LogError(why);
                        }
                        foreach(var _ in Wait(.3f))yield return null;
                        noviceHealth=100+CharacterStats.HealthBonus(points/2);
                        var run=NoviceSteps($"growth {name}, {won} campaigns won ({points} points)",route,false,true);
                        while(run.MoveNext())yield return run.Current;
                    }
            }
            finally{noviceHealth=100;NoviceGrace.Forced=false;CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);}
            Check(NoviceSurvived.Count==(args.Contains("-novicecase")?1:8),"every measurement asked for was made");
            yield break;
        }
        try{foreach(var pr in profiles){if(only!=null && !pr.Item1.StartsWith(only))continue;var run=NoviceSteps(pr.Item1,pr.Item2,pr.Item3,pr.Item4);while(run.MoveNext())yield return run.Current;CharacterSkills.ResetCharacter();}}
        finally{NoviceGrace.Forced=false;CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);}
    }
    static readonly string[][] Pairs={new[]{"Scavenger","Scavenger"},new[]{"Hound","Hound"},new[]{"Scavenger","Hound"}};
    static int noviceHealth=100;
    static readonly Dictionary<string,int> NoviceSurvived=new();
    static IEnumerator NoviceSteps(string label,string[][] route,bool grace,bool careful)
    {
        // The kit: a sword in hand and light armor on.
        bag.bonusMaxWeight+=50;
        foreach(var n in new[]{"ArmoryIronSword","ArmoryLeatherChest","ArmoryLeatherLegs"})
        {
            var d=Resources.Load<ItemDefinition>("Armory/"+n);bag.AddItem(d.Create());
            int at=bag.items.FindIndex(i=>i.definition==d);
            for(float t=Time.time+3;!bag.items[at].equipped && Time.time<t;){bag.Equip(at,d.slot);yield return null;}
        }
        // The first day of a first expedition, as the game runs it (ExpeditionDifficulty and NoviceGrace).
        ExpeditionDifficulty.Guard(hp);NoviceGrace.Forced=grace;
        var motor=p.GetComponent<CharacterController>();
        int survived=0;var lines=new List<string>();
        int bandaged=0,dodges=0,blows=0,blowDamage=0,ticks=0,tickDamage=0,swings=0,landed=0;float fightTime=0;
        var hurt=new List<(int frame,int amount)>();var struck=new HashSet<int>();
        var bySource=new Dictionary<string,int>();
        System.Action<CombatImpact> onImpact=h=>{struck.Add(Time.frameCount);string k=h.kind+"/"+h.id+(c.Guarding?" guarded":"");bySource[k]=(bySource.TryGetValue(k,out var n)?n:0)+1;};
        System.Action<Health,int> onDamage=(who,a)=>
        {
            if(who==hp)hurt.Add((Time.frameCount,a));
            else if(who.GetComponent<MonsterBrain>())landed++;
        };
        hp.Impact+=onImpact;Health.AnyDamage+=onDamage;
        bool trace=System.Environment.GetCommandLineArgs().Contains("-novicetrace");float nextTrace=0;
        for(int seed=trace?1:0;seed<(trace?2:label.StartsWith("growth")?20:10);seed++)
        {
            // Every attempt starts with fresh gear.
            foreach(var i in bag.items)if(i!=null)i.wear=0;
            Random.InitState(1000+seed);
            hp.ConfigureState(noviceHealth,noviceHealth,false);
            // Three bandages, as the Armory sells them; a careful beginner binds wounds between fights below 70 health.
            for(int i=bag.items.Count-1;i>=0;i--)if(bag.items[i].definition && bag.items[i].definition.id==Professions.Bandage)bag.Remove(i,bag.items[i].quantity);
            if(careful){var roll=Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.id==Professions.Bandage);bag.AddItem(roll.Create(3));}
            if(StatusBearer.Of(hp,false) is StatusBearer clean)foreach(StatusKind k in System.Enum.GetValues(typeof(StatusKind)))clean.Clear(k);
            var arena=new Vector3(0,.12f,-12);
            PlacePlayer(arena,0);
            int fights=0;string fell="";
            var taken=new Dictionary<string,int>();
            foreach(var group in route)
            {
                if(hp.IsDead)break;
                var foes=new List<MonsterBrain>();
                for(int i=0;i<group.Length;i++)
                {
                    var d=Resources.Load<MonsterDefinition>("Hunt/"+group[i]);
                    var at=p.transform.position+p.transform.forward*(6+i*1.5f)+p.transform.right*(i==0?0:2.5f);
                    foes.Add(Object.Instantiate(d.prefab,at,Quaternion.LookRotation(-p.transform.forward)).GetComponent<MonsterBrain>());
                }
                for(int i=0;i<3;i++)yield return null;
                foreach(var m in foes){var at0=m.transform.position+Vector3.up*m.Size;m.Life.ReceiveHit(new CombatImpact(p.transform,at0,"Wake","trial",1,0,0,null,(at0-p.transform.position).normalized));}
                MonsterStrike last=null;float guardAt=-1,dodgeAt=-1,lastBegan=-1;
                int health0=hp.CurrentHealth;
                float until=Time.time+60;
                while(Time.time<until && !hp.IsDead && foes.Any(m=>m && !m.Life.IsDead))
                {
                    var m=foes.Where(x=>x && !x.Life.IsDead).OrderBy(x=>Vector3.Distance(x.transform.position,p.transform.position)).First();
                    var to=Vector3.ProjectOnPlane(m.transform.position-p.transform.position,Vector3.up);
                    if(to.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(to);
                    float reach=(c.Weapon?c.Weapon.reach:1.2f)+m.Size*.5f;
                    // Guard or dodge, at a random moment of the wind-up; a guard is held until the blow is past.
                    var threat=foes.FirstOrDefault(x=>x && !x.Life.IsDead && x.Strike!=null && x.State==HuntState.Prepare);
                    if(threat!=null && careful)
                    {
                        float began=Time.time-threat.AttackTime;
                        if(threat.Strike!=last || Mathf.Abs(began-lastBegan)>.05f)
                        {
                            last=threat.Strike;lastBegan=began;
                            // A novice reacts to most blows, badly timed: a guard to four in ten, a dodge (back or to a side) to three in ten, nothing to the rest.
                            float pick=Random.value,when=began+threat.Strike.startup*Random.Range(.3f,1.15f);
                            guardAt=pick<.4f && threat.Strike.blockable?when:-1;dodgeAt=pick>=.4f && pick<.7f?when:-1;
                        }
                        if(guardAt>0 && Time.time>=guardAt && !c.Guarding)c.Guard(true);
                        if(dodgeAt>0 && Time.time>=dodgeAt){dodgeAt=-1;if(c.Dodge(new Vector2(Random.value<.5f?-1:1,-1).normalized))dodges++;}
                    }
                    else if(c.Guarding && foes.All(x=>!x || x.Life.IsDead || x.State!=HuntState.Active)){c.Guard(false);guardAt=-1;}
                    if(!c.Guarding)
                    {
                        if(to.magnitude>reach*.7f)motor.Move(to.normalized*3.2f*Time.deltaTime+Vector3.down*.1f);
                        else if(c.Attack==null && c.Stamina>12 && c.Request(false))swings++;
                    }
                    if(trace && Time.time>=nextTrace){nextTrace=Time.time+.25f;Debug.Log($"III trace {m.data.tribe} d {to.magnitude:F2} reach {reach:F2} foe {m.State} {m.Strike?.id} me {c.Phase} atk {(c.Attack!=null)} guard {c.Guarding} st {c.Stamina:F0} hp {hp.CurrentHealth} foehp {m.Life.CurrentHealth}");}
                    yield return null;
                }
                c.Guard(false);
                fights++;fightTime+=60-(until-Time.time);
                for(int b=0;b<2 && !hp.IsDead && hp.CurrentHealth<70;b++){int at=bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Bandage);if(at<0 || !Professions.Use(c,bag,at,out _))break;bandaged++;yield return new WaitForSeconds(.5f);}
                taken[string.Join("+",group)]=health0-hp.CurrentHealth;
                foreach(var m in foes)if(m)Object.Destroy(m.gameObject);
                yield return null;
                if(hp.IsDead){fell=string.Join("+",group);break;}
            }
            bool alive=!hp.IsDead;
            if(alive)survived++;
            lines.Add($"seed {seed}: {(alive?"survived with "+hp.CurrentHealth:"fell to "+fell)} ({string.Join(", ",taken.Select(kv=>kv.Key+" -"+kv.Value))})");
            Debug.Log($"III novice {label} "+lines.Last());
            if(hp.IsDead){var death=p.GetComponent<PlayerDeathHandler>();if(death)death.RevivePlayer();}
            for(int i=0;i<10;i++)yield return null;
        }
        hp.Impact-=onImpact;Health.AnyDamage-=onDamage;
        foreach(var (frame,a) in hurt){if(struck.Contains(frame)){blows++;blowDamage+=a;}else{ticks++;tickDamage+=a;}}
        Debug.Log($"III novice {label} blows by source: "+string.Join(", ",bySource.OrderByDescending(kv=>kv.Value).Select(kv=>kv.Key+" "+kv.Value)));
        Debug.Log($"III novice {label} totals: {blows} blows for {blowDamage}, {ticks} status ticks for {tickDamage}, {swings} swings, {landed} landed, {dodges} dodges, {bandaged} bandages, {fightTime:F0} s fighting");
        NoviceSurvived[label]=survived;
        if(label.StartsWith("growth"))Debug.Log($"III GROWTH {label}: survived {survived} of 20; {(blows>0?blowDamage/(float)blows:0):F1} a blow, {(landed>0?swings/(float)landed:0):F2} swings a hit, {bandaged} bandages, {fightTime:F0} s fighting");
        if(label=="careful day one")Check(survived>=7,$"a careful novice survives day one in at least 7 of 10 seeds ({survived} of 10)");
        if(label=="reckless day one")Check(survived<=NoviceSurvived.GetValueOrDefault("careful day one",10)-3,$"careful play pays off: a reckless novice survives day one at least 3 seeds fewer ({survived} of 10)");
        if(label=="careful day two")Debug.Log($"III novice day two without the grace: {survived} of 10 (measured)");
    }
}
