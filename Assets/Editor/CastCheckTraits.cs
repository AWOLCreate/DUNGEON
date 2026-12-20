using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// CastCheck.Traits: the section 13 per-conduit casting traits (price, pace, channel efficiency, healing, duration) shown in
// real casts through every Magic Conduit item in each grip it allows (the casting side of equipment's R13.14).
// CastCheck.Exotic: Arcane Halo (section 51D), the spell whose delivery is none of the others.
// Layout(): the spell page and the controls page hold their text (called from CastCheck.Evidence, which pictures them).
public static partial class CastCheck
{
    public static void Traits()=>Begin("traits");
    public static void Exotic()=>Begin("exotic");

    static readonly Dictionary<string,float> stageAt=new();
    static void Staged(AbilityCaster c,AbilityDefinition a,CastStage s){if(c==caster && a!=null)stageAt[a.id+" "+s]=Time.time;}

    static IEnumerator TraitsRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        CharacterSkills.AwardCampaign("cast-traits",20,out _);
        var plan=new int[CharacterStats.Count];plan[(int)CharacterStats.Attribute.Intelligence]=10;
        CharacterSkills.Allocate(plan,out _);
        yield return null;
        var fire=AbilityLibrary.Get("fireball");var drain=AbilityLibrary.Get("soul_drain");var heal=AbilityLibrary.Get("healing_light");var halo=AbilityLibrary.Get("arcane_halo");
        var ids=new[]{"fireball","soul_drain","healing_light","arcane_halo"};
        for(int i=0;i<4;i++)CharacterSkills.Equip(i,ids[i],out _);
        var rule=CastRules.For(drain);
        var sword=Item("Armory/ArmoryIronSword");
        var grip=HandGrip.Of(combat);
        var items=Resources.LoadAll<ItemDefinition>("").Where(i=>i && Grips.Conduit(i)!=ConduitKind.None && (i.slot==GearSlot.MainHand || i.slot==GearSlot.OffHand))
            .GroupBy(i=>i.id).Select(g=>g.First()).OrderBy(i=>Grips.Conduit(i)).ThenBy(i=>i.displayName).ToList();
        AbilityCaster.StageEntered-=Staged;AbilityCaster.StageEntered+=Staged;
        int tried=0;var wrong=new List<string>();
        var paces=new HashSet<string>();var prices=new HashSet<string>();var upkeeps=new HashSet<string>();var heals=new HashSet<string>();var spans=new HashSet<string>();
        float healLow=99,healHigh=0;
        int priced=0,freePlain=0,carried=0;var freeNote=new List<string>();
        foreach(var item in items)
        {
            bool main=item.slot==GearSlot.MainHand,onlyTwo=false;
            foreach(bool two in new[]{false,true})
            {
                if(two && (!main || !Grips.TwoHandOk(item)))continue;
                foreach(var _ in KitItems(main?item:sword,main?null:item))yield return null;
                if(two)
                {
                    grip.Request(HandGrip.Hand.Main);
                    foreach(var _ in Seconds(.5f))yield return null;foreach(var _ in Free())yield return null;
                }
                var ctx=CastingContext.For(combat,fire);
                if(two && !ctx.twoHanded)continue;
                if(!two && ctx.twoHanded)onlyTwo=true;
                else if(two && onlyTwo)continue;
                if(!ctx.valid || ctx.conduit!=item){wrong.Add($"{item.displayName}: Fireball is not cast through it ({ctx.reason})");continue;}
                tried++;
                string who=$"{Grips.Conduit(item)} {item.displayName} ({(ctx.twoHanded?"two hands":main?"one hand":"off hand beside a sword")})";
                var problems=new List<string>();
                Unpin();foreach(var _ in Frames(3))yield return null;

                // --- Price and pace: one Fireball let go into the open hall.
                var t=EquipmentCasting.Traits(combat,fire);
                Home();Face(home+new Vector3(0,3,30));Fresh();foreach(var _ in Ready())yield return null;
                stageAt.Clear();
                float mana=combat.Mana;var before=Counts();
                foreach(var _ in Tap(0))yield return null;
                for(float end=Time.time+fire.castTime*3+2;Time.time<end && !stageAt.ContainsKey("fireball "+CastStage.Executing);)yield return null;
                float paid=mana-combat.Mana;
                float wound=stageAt.TryGetValue("fireball "+CastStage.Executing,out var done) && stageAt.TryGetValue("fireball "+CastStage.Windup,out var began)?done-began:-1;
                // What is worn may change a price too; it is the same for every spell and is divided out of the held conduit's price here.
                float worn=GearEffects.Mana(caster)/Mathf.Max(.01f,EquipmentCasting.ManaPrice(caster));
                float wantWound=fire.castTime/t.cast,wantPaid=AbilityMastery.Cost(fire)*worn*t.mana;
                foreach(var _ in Settle())yield return null;
                var d=Since(before);
                if(Mathf.Abs(wound-wantWound)>.036f)problems.Add($"wind-up {wound:F3} s, not {wantWound:F3}");
                if(Mathf.Abs(paid-wantPaid)>.05f || d[4]!=1)problems.Add($"paid {paid:F2} in {d[4]} debits, not {wantPaid:F2} once");
                if(Mathf.Abs(EquipmentCasting.ManaPrice(caster,fire)-t.mana)>.001f || Mathf.Abs(caster.Cost(fire)-wantPaid)>.001f)problems.Add($"the caster asks {caster.Cost(fire):F2}, not the spell's cost times the conduit's price {t.mana:0.##} once ({wantPaid:F2})");
                if(Mathf.Abs(t.mana-1)>.001f)priced++;
                paces.Add(wound.ToString("F2"));prices.Add(paid.ToString("F1"));

                // --- Channel efficiency: Soul Drain held on a foe, each pull of mana measured as it is taken.
                var foe=PinnedAt(new Vector3(0,0,6));foreach(var _ in Frames(4))yield return null;
                var tc=EquipmentCasting.Traits(combat,drain);
                Home();Face(foe.Center);Fresh();foreach(var _ in Ready())yield return null;
                Face(foe.Center);yield return null;
                AbilityBindings.SimPress(1);
                for(float end=Time.time+3;Time.time<end && caster.Stage!=CastStage.Sustained;)yield return null;
                bool held=caster.Stage==CastStage.Sustained;
                var pulls=new List<float>();float last=combat.Mana;
                for(float end=Time.time+rule.tick*2.6f;Time.time<end;){yield return null;if(last-combat.Mana>.05f)pulls.Add(last-combat.Mana);last=combat.Mana;}
                AbilityBindings.SimRelease(1);
                foreach(var _ in Settle())yield return null;
                float wantPull=rule.drain*rule.tick*caster.Cost(drain)/Mathf.Max(.01f,drain.cost)/tc.channel;
                if(!held || pulls.Count<2 || pulls.Any(x=>Mathf.Abs(x-wantPull)>.03f))problems.Add($"upkeep pulls {string.Join("/",pulls.Select(x=>x.ToString("F2")))} (held {held}), not {wantPull:F2} each");
                upkeeps.Add((pulls.Count>0?pulls[0]:0).ToString("F2"));
                Unpin();foreach(var _ in Frames(3))yield return null;

                // --- Healing: Healing Light on the caster, wounded to the same health each time.
                var hc=CastingContext.For(combat,heal);var th=EquipmentCasting.Traits(combat,heal);
                hp.ConfigureState(9000,4000,false);
                Home();Face(home+new Vector3(0,1,30));Fresh();foreach(var _ in Ready())yield return null;
                float life=hp.CurrentHealth;
                float healMana=combat.Mana;var healBefore=Counts();
                foreach(var _ in Tap(2))yield return null;
                for(float end=Time.time+3;Time.time<end && hp.CurrentHealth<=life;)yield return null;
                float healed=hp.CurrentHealth-life;
                float healPaid=healMana-combat.Mana;int healBills=Since(healBefore)[4];
                // A spell that needs no conduit and is cast by the free hand pays no conduit price, whatever is held; one that the
                // held conduit carries (it conducts better than the bare hand) pays that conduit's price, once.
                float heldPrice=EquipmentCasting.Traits(item,ctx.twoHanded).mana;
                float wantHeal=AbilityMastery.Cost(heal)*worn*(hc.conduit?heldPrice:1);
                if(Mathf.Abs(healPaid-wantHeal)>.05f || healBills!=1 || Mathf.Abs(caster.Cost(heal)-wantHeal)>.001f)problems.Add($"Healing Light {(hc.conduit?"through it":"by the free hand")} paid {healPaid:F2} in {healBills} debits, not {wantHeal:F2} once");
                else if(!hc.conduit && Mathf.Abs(heldPrice-1)>.001f)freePlain++;
                else if(hc.conduit)carried++;
                freeNote.Add($"{item.displayName}{(ctx.twoHanded?" 2H":"")} x{heldPrice:0.##}: {healPaid:F1}");
                foreach(var _ in Settle())yield return null;
                // What is left when the power of the cast and the conduit's healing are divided out must be the same for all.
                float plainHeal=healed/Expected(heal,hc)/th.heal;
                if(healed<=0)problems.Add("Healing Light mended nothing");
                else{healLow=Mathf.Min(healLow,plainHeal);healHigh=Mathf.Max(healHigh,plainHeal);}
                heals.Add(th.heal.ToString("0.##")+"="+healed.ToString("0"));
                hp.ConfigureState(9000,9000,false);

                // --- Duration: Arcane Halo with no foe near; how long it says it has left as it appears.
                var tl=EquipmentCasting.Traits(combat,halo);
                Home();Fresh();foreach(var _ in Ready())yield return null;
                foreach(var _ in Tap(3))yield return null;
                for(float end=Time.time+3;Time.time<end && !caster.Halo;)yield return null;
                float left=caster.Halo?caster.Halo.Left:-1,wantLeft=halo.duration*tl.duration;
                if(Mathf.Abs(left-wantLeft)>.05f)problems.Add($"the halo has {left:F2} s, not {wantLeft:F2}");
                spans.Add(left.ToString("F1"));
                foreach(var _ in Settle())yield return null;
                // The halo is put out before the next conduit is taken up.
                caster.enabled=false;yield return null;caster.enabled=true;
                foreach(var _ in Seconds(1.1f))yield return null;

                Debug.Log($"CAST data traits {who}: price x{t.mana:0.##} pace x{t.cast:0.##} channel x{tc.channel:0.##} healing x{th.heal:0.##} duration x{tl.duration:0.##} | Fireball paid {paid:F2} mana, wound up {wound:F3} s (spell {fire.castTime:0.##} s); Soul Drain pulls {string.Join("/",pulls.Select(x=>x.ToString("F2")))} mana (plain {rule.drain*rule.tick:0.##}); Healing Light {(hc.conduit?"through it":"by the free hand")} mended {healed:0} (x{Expected(heal,hc):F2} power); Arcane Halo lasts {left:F2} s (spell {halo.duration:0.#} s){(problems.Count>0?"  WRONG: "+string.Join("; ",problems):"")}");
                if(problems.Count>0)wrong.Add(who+": "+string.Join("; ",problems));
            }
        }
        AbilityCaster.StageEntered-=Staged;
        Unpin();
        Ok(tried>0 && wrong.Count==0,
            $"every Magic Conduit item in each grip it allows ({tried} of them), in real casts: Fireball's wind-up is the spell's divided by the conduit's pace and is paid once at the conduit's price; each pull of a held Soul Drain is the plain pull divided by its channel efficiency; Arcane Halo lasts the spell's time multiplied by its duration{(wrong.Count>0?". Wrong: "+string.Join(" | ",wrong):"")}");
        Ok(wrong.Count==0 && priced>0 && freePlain>0,
            $"the conduit's price is applied once and only by the conduit doing the spell's work: Fireball (needs a conduit) paid its cost times the conduit's price, in one debit, through all {tried} ({priced} of them with a price other than x1); Healing Light (needs none, listed {heal.cost:0}) cast by the free hand paid the plain cost while a conduit with a price other than x1 was held in {freePlain} of them, and paid the conduit's price once in the {carried} where the conduit carried it. Held conduit price: paid = {string.Join(", ",freeNote)}");
        Ok(healHigh>0 && healHigh/healLow<1.1f,
            $"Healing Light: what it mends, divided by the power of the cast and by the conduit's healing trait, is the same through all of them ({healLow:F2} to {healHigh:F2}; whole points of health), so the trait is applied once");
        Ok(paces.Count>1 && prices.Count>1 && upkeeps.Count>1 && heals.Count>1 && spans.Count>1,
            $"the conduits differ in what was measured: {paces.Count} wind-up times ({string.Join(", ",paces.OrderBy(x=>x))} s), {prices.Count} prices ({string.Join(", ",prices.OrderBy(x=>x))}), {upkeeps.Count} upkeep pulls ({string.Join(", ",upkeeps.OrderBy(x=>x))}), {heals.Count} healing results (trait=health: {string.Join(", ",heals.OrderBy(x=>x))}), {spans.Count} halo times ({string.Join(", ",spans.OrderBy(x=>x))} s)");

        // The pace must not change what a blow in the wind-up does, nor what the bar shows: the slot fills over the real wind-up.
        {
            var staff=items.FirstOrDefault(i=>Grips.Conduit(i)==ConduitKind.Wand)??items[0];
            bool main=staff.slot==GearSlot.MainHand;
            foreach(var _ in KitItems(main?staff:sword,main?null:staff))yield return null;
            float pace=EquipmentCasting.Traits(combat,fire).cast;
            Home();Face(home+new Vector3(0,3,30));Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Frames(3))yield return null;
            bool winding=caster.Stage==CastStage.Windup;
            caster.enabled=false;yield return null;caster.enabled=true;
            foreach(var _ in Seconds(1.1f))yield return null;
            var d=Since(before);
            Ok(winding && d[10]==1 && d[4]==0 && Mathf.Approximately(mana,combat.Mana) && Mathf.Abs(caster.Windup(fire)-fire.castTime/pace)<.001f,
                $"a faster or slower wind-up is still one wind-up: through {staff.displayName} (pace x{pace:0.##}, {caster.Windup(fire):F3} s) a cast ended in it by the caster being switched off is interrupted once and unpaid (interrupted {d[10]}, billed {d[4]})");
        }
        hp.Invulnerable=false;
    }

    static IEnumerator ExoticRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        var halo=AbilityLibrary.Get("arcane_halo");
        CharacterSkills.Equip(0,"arcane_halo",out _);
        foreach(var _ in Kit("Armory/ArmoryIronSword",null))yield return null;
        var staff=Resources.LoadAll<ItemDefinition>("").Where(i=>i && Grips.Conduit(i)==ConduitKind.Staff && i.slot==GearSlot.MainHand).OrderBy(i=>i.displayName).First();
        Ok(halo!=null && halo.unavailable==null && CharacterSkills.Knows("arcane_halo") && CastRules.Mode(halo)==CastMode.Press && SpellConduits.Default(halo)==Manifestation.Self && halo.discipline==AbilityDiscipline.Arcana,
            $"Arcane Halo is in the library: {halo?.School}, {CastRules.Mode(halo)}, {halo?.cost:0} mana, {halo?.cooldown:0} s, {SkillsPanel.SpellStats(halo).Replace("\n"," | ")}");
        // Needs a conduit: with a sword alone it is refused and nothing is paid.
        {
            Home();Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(d[7]==1 && d[4]==0 && Mathf.Approximately(mana,combat.Mana) && !caster.Halo,$"with a sword and no Magic Conduit it is refused unpaid: '{Why}'");
        }
        foreach(var _ in KitItems(staff,null))yield return null;
        var hits=new List<(float at,string id,int damage)>();
        // --- Alone: three motes circle, nothing is struck.
        {
            Unpin();Home();Face(home+new Vector3(0,1.2f,30));Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            for(float end=Time.time+3;Time.time<end && !caster.Halo;)yield return null;
            foreach(var _ in Settle())yield return null;
            var h=caster.Halo;
            var d=Since(before);
            int motes=h?h.Motes:0;
            // The motes are at chest height around the caster, about a metre out.
            var spots=h?h.Spots.Select(s=>s-p.transform.position).ToList():new List<Vector3>();
            bool ring=spots.Count==3 && spots.All(s=>Mathf.Abs(new Vector2(s.x,s.z).magnitude-ArcaneHalo.Ring)<.05f && s.y>.8f && s.y<1.25f);
            var first=spots.Count>0?spots[0]:Vector3.zero;
            foreach(var _ in Seconds(.5f))yield return null;
            var later=h?h.Spots.Select(s=>s-p.transform.position).FirstOrDefault():Vector3.zero;
            // Looked at from the caster's own eyes, turned down a little so the ring is in view.
            look.localRotation=Quaternion.Euler(22,0,0);yield return null;
            Shot("Exotic_Halo_Circling",true,true);
            foreach(var _ in Seconds(1))yield return null;
            Ok(h && motes==ArcaneHalo_Motes && ring && Vector3.Distance(first,later)>.3f && h.Strikes==0 && d[2]==1 && d[4]==1 && Mathf.Abs(mana-combat.Mana-caster.Cost(halo))<.05f,
                $"cast through {staff.displayName}: {motes} motes circle the caster {ArcaneHalo.Ring} m out at chest height and move ({Vector3.Distance(first,later):F2} m in half a second); committed {d[2]}, paid once ({mana-combat.Mana:F1} mana); with no foe in reach nothing leaps");
        }
        // --- A foe out of reach is left alone; walking into reach it is struck by one mote at a time until none are left.
        {
            var foe=PinnedAt(new Vector3(0,0,7));foreach(var _ in Frames(4))yield return null;
            foe.Life.Impact+=hit=>hits.Add((Time.time,hit.id,hit.damage));
            Home();Face(foe.Center);
            foreach(var _ in Seconds(1))yield return null;
            int far=caster.Halo?caster.Halo.Strikes:-1;
            int life=Mathf.RoundToInt(foe.Life.CurrentHealth);
            MoveTo(foe,home+new Vector3(0,-.14f,2.2f));Physics.SyncTransforms();
            Face(foe.Center);
            bool shot=false;float lit=0;
            var world0=View(false,WorldPart);
            for(float end=Time.time+3;Time.time<end && caster.Halo;)
            {
                yield return null;
                if(!shot && hits.Count>0){Shot("Exotic_Halo_Strike",true,true);lit=Changed(world0,View(false,WorldPart));shot=true;}
            }
            foreach(var _ in Seconds(.4f))yield return null;
            var mine=hits.Where(x=>x.id=="arcane_halo").ToList();
            float gap=mine.Count>1?Enumerable.Range(1,mine.Count-1).Min(i=>mine[i].at-mine[i-1].at):0;
            int lost=life-Mathf.RoundToInt(foe.Life.CurrentHealth);
            Ok(far==0 && mine.Count==AbilityCaster.HaloMotes && hits.Count==mine.Count && gap>=ArcaneHalo.Gap-.02f && lost==mine.Sum(x=>x.damage) && mine.All(x=>x.damage>0) && !caster.Halo && lit>.002f,
                $"a foe 7 m off is left alone ({far} strikes in a second); brought to 2.2 m, {mine.Count} motes leap at it one after another (hits of {string.Join(", ",mine.Select(x=>x.damage))}, never closer together than {gap:F2} s), the foe loses exactly their sum ({lost}), the halo is spent and gone, and the strike shows ({lit:P1} of the view changes)");
            hits.Clear();
            Unpin();foreach(var _ in Frames(3))yield return null;
        }
        // --- A wall between: nothing leaps. Cast again while one is up: it is replaced, not doubled.
        {
            Home();Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(0))yield return null;
            for(float end=Time.time+3;Time.time<end && !caster.Halo;)yield return null;
            foreach(var _ in Settle())yield return null;
            var wall=Wall(new Vector3(0,1.2f,1.3f),new Vector3(4,3,.3f));
            var foe=PinnedAt(new Vector3(0,0,2.3f));foreach(var _ in Frames(4))yield return null;
            foe.Life.Impact+=hit=>hits.Add((Time.time,hit.id,hit.damage));
            foreach(var _ in Seconds(1.5f))yield return null;
            int behind=caster.Halo?caster.Halo.Strikes:-1;bool inReach=Vector3.Distance(foe.transform.position,p.transform.position)<halo.radius+foe.Size;
            Unpin();Object.Destroy(wall);foreach(var _ in Frames(3))yield return null;
            var one=caster.Halo;
            caster.ResetCooldowns();combat.RefillReserves();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(0))yield return null;
            for(float end=Time.time+3;Time.time<end && (caster.Halo==one || !caster.Halo);)yield return null;
            foreach(var _ in Frames(3))yield return null;
            int halos=Object.FindObjectsByType<ArcaneHalo>(FindObjectsSortMode.None).Length;
            Ok(behind==0 && inReach && hits.Count==0 && halos==1 && caster.Halo && caster.Halo!=one && caster.Halo.Motes==AbilityCaster.HaloMotes,
                $"a foe within reach but behind a wall is not struck ({behind} strikes, {hits.Count} hits in 1.5 s); cast again while one is up, there is {halos} halo with {(caster.Halo?caster.Halo.Motes:0)} motes, not two");
        }
        // --- Left alone it fades when its time is up, and nothing is left in the world.
        {
            foreach(var _ in Settle())yield return null;
            float left=caster.Halo?caster.Halo.Left:0;
            float want=halo.duration*EquipmentCasting.Traits(combat,halo).duration;
            foreach(var _ in Seconds(left+.3f))yield return null;
            bool gone=!caster.Halo && Object.FindObjectsByType<ArcaneHalo>(FindObjectsSortMode.None).Length==0;
            Ok(gone && left>want-1.5f && left<=want+.01f,$"left alone it lasts its time ({want:0.#} s through {staff.displayName}; {left:F1} s were left a moment after the cast) and then is gone with nothing left behind");
        }
        // --- The caster switched off (as on death or leaving): the halo goes with them.
        {
            Home();Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(0))yield return null;
            for(float end=Time.time+3;Time.time<end && !caster.Halo;)yield return null;
            foreach(var _ in Settle())yield return null;
            bool up=caster.Halo;
            caster.enabled=false;yield return null;yield return null;
            bool gone=!caster.Halo && Object.FindObjectsByType<ArcaneHalo>(FindObjectsSortMode.None).Length==0;
            caster.enabled=true;
            foreach(var _ in Seconds(1.1f))yield return null;
            Ok(up && gone,"the caster switched off with a halo up: the halo is cleared with everything else they sustain");
        }
        hp.Invulnerable=false;
    }
    const int ArcaneHalo_Motes=AbilityCaster.HaloMotes;

    // The spell page and the controls page hold their text: measured with the off-screen font the pictures are set in.
    // (The game's own skin font is not loaded in a batch run; the columns are checked with a tenth to spare for it.)
    static void Layout()
    {
        HudPaint.Ink label=new(){size=14,wrap=true},small=new(){size=12,wrap=true};
        float L(HudPaint.Ink ink)=>ink.size*1.18f;
        var sr=SkillsPanel.StatsRect;var br=SkillsPanel.BoundRect;
        string worstStats="",worstBound="",worstText="";float stats=0,bound=0,text=0;
        foreach(var a in AbilityLibrary.All)
        {
            float s=HudPaint.Lines(SkillsPanel.SpellStats(a),label,sr.width*.9f)*L(label);
            if(s>stats){stats=s;worstStats=a.displayName;}
            // The longest thing the "Now:" part says is a refusal such as the conduit sentence.
            float b=HudPaint.Lines(SkillsPanel.SpellBound(a,true,"Needs staff or greatstaff or orb in hand"),small,br.width*.9f)*L(small);
            if(b>bound){bound=b;worstBound=a.displayName;}
            float t=HudPaint.Lines(CastRules.Describe(a),label,456*.9f)*L(label);
            if(t>text){text=t;worstText=a.displayName;}
        }
        Ok(stats<=sr.height && bound<=br.height && sr.yMax<=br.y && br.yMax<=SkillsPanel.EquipY && text<=sr.y-196+4,
            $"the spell page holds every spell's text: the statistics need at most {stats:0} of {sr.height:0} px ({worstStats}), the key and mode lines {bound:0} of {br.height:0} px ({worstBound}), the description {text:0} of {sr.y-196:0} px ({worstText}); the statistics end at {sr.yMax:0}, the key line starts at {br.y:0} and ends at {br.yMax:0}, the slot buttons start at {SkillsPanel.EquipY:0}");
        var rows=SkillsPanel.ControlRows();
        HudPaint.Ink one=new(){size=12},name=new(){size=14};
        float widest=0,widestName=0;string which="";
        for(int i=0;i<rows.GetLength(0);i++)
        {
            float w=HudPaint.Measure(rows[i,1],one,9999).widest;
            if(w>widest){widest=w;which=rows[i,0]+": "+rows[i,1];}
            widestName=Mathf.Max(widestName,HudPaint.Measure(rows[i,0],name,9999).widest);
        }
        string attack="";
        for(int i=0;i<rows.GetLength(0);i++)if(rows[i,0]=="Attack direction")attack=rows[i,1];
        Ok(widest<=476*.9f && widestName<=326*.9f && attack.Length>0,
            $"every row of the controls page fits its one line: the widest value is {widest:0} of 476 px ('{which}'), the widest name {widestName:0} of 326 px; Attack direction reads '{attack}'");
    }
}
