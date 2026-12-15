using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 26, directional guarding for every starting style: bare hands, sword, mace, staff, and any of them behind
// a shield. The guard itself is the real one; blows are fed to it from measured angles and along measured lines so that the
// edges of each guard can be found. Solo play. Perfect-guard timing is measured in the defence and Clash suites.
public static partial class PhaseIIITest
{
    public static void Guards()=>Begin("ixguards",CombatLabBuild.Scene);

    static IEnumerator GuardsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=false;
        PlacePlayer(arena,0);
        yield return null;
        var sword=c.Weapon;
        var mace=Resources.Load<ItemDefinition>("Loadout/Mace");
        var staff=Resources.Load<ItemDefinition>("Loadout/Staff");
        var ward=Resources.Load<ItemDefinition>("Loadout/Ward");
        var symbol=Resources.Load<ItemDefinition>("Loadout/Symbol");
        var tune=CombatTuning.Live;

        IEnumerable Hold(ItemDefinition d,GearSlot slot)
        {
            while(c.Attack!=null)yield return null;
            c.SetGuardInput(false);
            foreach(var _ in Wait(.25f))yield return null;
            if(d==null)
            {
                int at=bag.items.FindIndex(i=>i.equipped && bag.Gear(slot)==i);
                if(at>=0)bag.Unequip(at);
            }
            else
            {
                if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
                int at=bag.items.FindIndex(i=>i.definition==d);
                if(bag.Gear(slot)==null || bag.Gear(slot).definition!=d)bag.Equip(at,slot);
            }
            float until=Time.time+3;
            while(Time.time<until && !(c.CanInteract && (slot!=GearSlot.MainHand || c.Weapon==d)))yield return null;
            foreach(var _ in Wait(.3f))yield return null;
        }
        // One blow of 20 against a raised guard: from `angle` degrees off the front, travelling along `line` in the player's
        // own frame (zero means no particular line). Answers what got through.
        int through=0;bool caught=false;
        IEnumerable Blow(GuardSector sector,float angle,Vector3 line)
        {
            c.SetGuardInput(false);
            c.RefillReserves();
            foreach(var _ in Wait(.12f))yield return null;
            c.SetGuardInput(true,sector);
            foreach(var _ in Wait(.45f,()=>c.Guarding && c.Sector==sector && !c.Deflecting))yield return null;
            foreach(var _ in Wait(.2f))yield return null;
            var from=p.transform.position+Quaternion.Euler(0,angle,0)*p.transform.forward*1.5f;
            through=c.Guarding?c.ResolveIncoming(20,from,0,0,true,p.transform.TransformDirection(line)):-1;
            // A blow that is not caught knocks the guard down.
            caught=through>=0 && c.Guarding;
            yield return null;
            c.SetGuardInput(false);
        }
        // The widest angle, in steps of five degrees, at which a front guard still catches the blow.
        float edge=0;
        IEnumerable Edge()
        {
            edge=0;
            for(float a=45;a<=95;a+=5)
            {
                foreach(var _ in Blow(GuardSector.Front,a,Vector3.zero))yield return null;
                if(!caught)break;
                edge=a;
            }
        }

        // --- Four styles, four guards ---------------------------------------------------------------------------------
        var rows=new List<(string name,float arc,float edge,int taken,float window)>();
        foreach(var style in new[]{("bare hands",(ItemDefinition)null),("sword",sword),("mace",mace),("staff",staff)})
        {
            foreach(var _ in Hold(style.Item2,GearSlot.MainHand))yield return null;
            foreach(var _ in Blow(GuardSector.Front,0,Vector3.zero))yield return null;
            int taken=through;
            foreach(var _ in Edge())yield return null;
            rows.Add((style.Item1,c.GuardArc,edge,taken,c.Style.allowParry?c.Style.parryWindow:0));
        }
        bool measured=rows.All(r=>r.taken>0 && r.taken<20 && Mathf.Abs(r.edge-Mathf.Floor(r.arc*.5f/5)*5)<=5);
        bool distinct=rows.Select(r=>(r.arc,r.taken)).Distinct().Count()==rows.Count;
        var st=rows.First(r=>r.name=="staff");var sw=rows.First(r=>r.name=="sword");
        Check(measured && distinct && st.edge>sw.edge && st.taken>sw.taken,
            "each style guards in its own way; of a blow of 20 from the front, and out to this many degrees off it: "+
            string.Join("; ",rows.Select(r=>$"{r.name} lets {r.taken} through, guards to {r.edge:F0} (arc {r.arc:F0}), perfect guard window {r.window:F2} s")));

        // --- The shield -------------------------------------------------------------------------------------------------
        foreach(var _ in Hold(sword,GearSlot.MainHand))yield return null;
        foreach(var _ in Hold(symbol,GearSlot.OffHand))yield return null;
        bool symbolNot=!c.Shielded;
        foreach(var _ in Hold(ward,GearSlot.OffHand))yield return null;
        bool shielded=c.Shielded;
        foreach(var _ in Blow(GuardSector.Front,0,Vector3.zero))yield return null;
        int behind=through;
        foreach(var _ in Edge())yield return null;
        float shieldEdge=edge;
        Check(shielded && symbolNot && behind>0 && behind<sw.taken && shieldEdge>=sw.edge+15,
            $"behind a shield the sword's guard lets {behind} through instead of {sw.taken} and reaches {shieldEdge:F0} degrees off the front instead of {sw.edge:F0}; a holy symbol on the arm is not a shield");

        // --- Direction ------------------------------------------------------------------------------------------------
        // Lines are the blow's travel in the player's frame: one travelling to the right comes from the left.
        var lines=new (string name,GuardSector sector,Vector3 line)[]{("left",GuardSector.Left,Vector3.right),("right",GuardSector.Right,Vector3.left),
            ("high",GuardSector.High,Vector3.down),("low",GuardSector.Low,Vector3.up)};
        var results=new Dictionary<string,string>();
        bool shieldRight=true,bareRight=true;
        for(int pass=0;pass<2;pass++)
        {
            bool withShield=pass==0;
            if(!withShield){foreach(var _ in Hold(null,GearSlot.OffHand))yield return null;}
            int matched=0,aslant=0,across=0,against=0;
            foreach(var l in lines)
            {
                // The line it is held on.
                foreach(var _ in Blow(l.sector,0,l.line))yield return null;
                if(caught)matched++;
                // A blow leaning 40 degrees off that line.
                var other=l.sector==GuardSector.Left || l.sector==GuardSector.Right?Vector3.down:Vector3.right;
                foreach(var _ in Blow(l.sector,0,Quaternion.AngleAxis(40,Vector3.forward)*l.line))yield return null;
                if(caught)aslant++;
                // A blow straight across it.
                foreach(var _ in Blow(l.sector,0,other))yield return null;
                if(caught)across++;
                // A blow from the opposite side.
                foreach(var _ in Blow(l.sector,0,-l.line))yield return null;
                if(caught)against++;
            }
            results[withShield?"shield":"bare"]=$"{matched} of 4 on the line, {aslant} of 4 leaning 40 degrees off it, {across} of 4 straight across it, {against} of 4 from the opposite side";
            if(withShield)shieldRight=matched==4 && aslant==4 && across==4 && against==0;
            else bareRight=matched==4 && aslant==4 && across==0 && against==0;
        }
        Check(shieldRight && bareRight,
            $"a guard held left, right, high or low catches what comes along its line and forgives a lean, and nothing from the opposite side. Sword alone: {results["bare"]}. With a shield: {results["shield"]}");
        foreach(var _ in Hold(sword,GearSlot.MainHand))yield return null;

        // --- Item 29: the player's own posture break --------------------------------------------------------------------
        c.SetGuardInput(false);
        c.RefillReserves();
        hp.ConfigureState(9000,9000,false);
        foreach(var _ in Wait(.3f))yield return null;
        c.SetGuardInput(true);
        foreach(var _ in Wait(.5f,()=>c.Guarding && !c.Deflecting))yield return null;
        foreach(var _ in Wait(.2f))yield return null;
        var front=p.transform.position+p.transform.forward*1.5f;
        int held=0;float peak=0;
        // Blows of 12, a third of a second apart: the guard holds until posture is full, and stamina never runs out first.
        for(;held<30 && !c.Broken;held++)
        {
            peak=Mathf.Max(peak,c.Posture);
            c.ResolveIncoming(12,front,0,0);
            foreach(var _ in Wait(.33f,()=>c.Broken))yield return null;
        }
        float brokeAt=Time.time;
        bool broke=c.Broken && !c.Guarding && c.Phase==CombatPhase.Stagger && c.LastSignal=="Posture broken" && c.LastBreak=="Fracture" && c.Stamina>0;
        yield return null;
        // While it lasts: no strike, no guard, and a blow lands in full without starting the break again.
        bool struck=c.Request(false);
        c.SetGuardInput(true);
        yield return null;
        bool guarded=c.Guarding;
        int life0=hp.CurrentHealth;
        int got=c.ResolveIncoming(12,front,0,0);
        while(c.Broken)yield return null;
        float lasted=Time.time-brokeAt;
        c.SetGuardInput(false);
        foreach(var _ in Wait(1.5f,()=>c.CanInteract))yield return null;
        bool free=c.CanInteract && c.Posture<1;
        c.SetGuardInput(true);
        foreach(var _ in Wait(.5f,()=>c.Guarding))yield return null;
        bool again=c.Guarding;
        c.SetGuardInput(false);
        Check(broke && !struck && !guarded && got>=12*(1-Mathf.Clamp(bag.Defense,0,.8f))-1 && lasted>.8f && lasted<1.25f && free && again && peak>50,
            $"the player's guard breaks when posture fills, after {held} guarded blows of 12 with stamina to spare ({c.LastSignal}, its own sound): the guard drops into a stagger, "+
            $"no strike or guard is accepted, a blow in that time lands for {got} of 12 and does not restart it, and it is over in {lasted:F2} s with posture cleared and the guard free to raise again");
        // Running out of breath behind a guard is a different, shorter thing.
        c.RefillReserves();
        foreach(var _ in Wait(.4f))yield return null;
        // Spend the breath on steps and strikes, then guard something heavy.
        float spendUntil=Time.time+9;
        while(Time.time<spendUntil && c.Stamina>6){if(c.Attack==null)c.Request(true);yield return null;}
        while(c.Attack!=null)yield return null;
        float breath=c.Stamina;
        c.SetGuardInput(true);
        foreach(var _ in Wait(.5f,()=>c.Guarding && !c.Deflecting))yield return null;
        foreach(var _ in Wait(.15f))yield return null;
        float had=c.Posture;
        c.ResolveIncoming(30,front,0,0);
        float winded=Time.time;bool out1=c.Broken && c.LastSignal=="Exhausted" && c.LastBreak=="Break" && !c.Guarding;
        while(c.Broken)yield return null;
        float short1=Time.time-winded;
        c.SetGuardInput(false);
        Check(breath<18 && out1 && short1<lasted-.2f && short1>.4f,
            $"out of breath is not the same as broken: with {breath:F0} stamina left a guarded blow of 30 reads \"Exhausted\", has a different sound, and costs {short1:F2} s against {lasted:F2} s for a posture break");
        c.RefillReserves();
        StatusTuning.Live.enabled=true;
    }
}
