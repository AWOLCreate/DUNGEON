using UnityEngine;
using System.Collections;
using System.Linq;

// Phase IX M5: conjured light (Mage's Light, Divine Light) and braziers that stand cold until kindled.
//   Unity -batchmode -executeMethod PhaseIIITest.Dark
public static partial class PhaseIIITest
{
    static IEnumerator DarkRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        CharacterSkills.StorageKey="IXDark.test";
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        var caster=p.GetComponent<AbilityCaster>();
        var mage=AbilityLibrary.Get("mage_light");var divine=AbilityLibrary.Get("divine_light");
        var all=AbilityLibrary.All;
        Check(mage!=null && divine!=null && mage.category==AbilityCategory.Arcane && divine.category==AbilityCategory.Divine && mage.resource==AbilityResource.Mana && divine.resource==AbilityResource.Mana &&
            mage.requirement==AbilityRequirement.None && divine.requirement==AbilityRequirement.None && all[18]==mage && all[19]==divine && all[0].id=="shield_bash" && all[17].id=="resurrection",
            $"Mage's Light ({mage?.cost} mana) and Divine Light ({divine?.cost} mana) are in the one library, need no particular hand or class, and were added after the first eighteen (at 18 and 19: {all[18].id}, {all[19].id}; {all.Count-20} Phase X abilities follow)");
        Check(SkillShards.For("mage_light") && SkillShards.For("divine_light") && SkillShards.For("mage_light").worldPrefab,"each has its shard to be found and redeemed");
        var rules=LightTuning.Live;
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        // Lights out.
        var sky=RenderSettings.ambientLight;float skyGain=RenderSettings.ambientIntensity;
        var suns=Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l=>l.type==LightType.Directional).ToArray();
        foreach(var sun in suns)sun.enabled=false;
        RenderSettings.ambientLight=Color.black;RenderSettings.ambientIntensity=0;
        LightProbe.Refresh();
        PlacePlayer(arena);
        yield return null;
        Vector3 Chest()=>p.transform.position+Vector3.up*1.2f;
        float before=LightProbe.At(Chest());
        bool refused=!caster.CastFor(mage);
        CharacterSkills.Learn("mage_light",out _);CharacterSkills.Learn("divine_light",out _);
        float mana=c.Mana;
        bool cast=caster.CastFor(mage);
        foreach(var _ in Hold(mage.castTime+.4f))yield return null;
        var orb=ConjuredLight.Of(p.transform,LightKind.MageLight);
        foreach(var _ in Hold(1))yield return null;
        float lit=LightProbe.At(Chest());
        Check(refused && cast && orb && orb.Source.Lit && LightSource.Active.Contains(orb.Source) && before<.05f && lit>.5f && mana-c.Mana>mage.cost-3,
            $"unlearned it cannot be cast; learned, it costs {mage.cost} mana and an orb appears: the dark at the caster ({before:F2}) becomes {lit:F2}");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Dark_MageLight",p.transform.position+Vector3.up*1.5f,70,3.2f);
        // It follows.
        float apart=orb?Vector3.Distance(orb.transform.position,p.transform.position):99;
        PlacePlayer(arena+new Vector3(4,0,3));
        foreach(var _ in Hold(1.5f))yield return null;
        float followed=orb?Vector3.Distance(orb.transform.position,p.transform.position):99;
        PlacePlayer(arena+new Vector3(-14,0,6));
        yield return null;yield return null;
        float jumped=orb?Vector3.Distance(orb.transform.position,p.transform.position):99;
        Check(apart<2.6f && followed<2.6f && jumped<2.6f && orb.transform.position.y>p.transform.position.y+1.5f,
            $"the orb rides over the shoulder ({apart:F1} m off), drifts after a walk ({followed:F1} m) and comes straight back after a long jump ({jumped:F1} m)");
        // Super-prompt section 16: Mage's Light is a toggle. Fed, it does not run down; a second press lets it go and
        // never makes a second orb; and with no mana left to feed on it goes out by itself.
        caster.ResetCooldowns();
        float fed=orb.Source.Left,whole=rules.For(LightKind.MageLight).seconds;
        int orbs=ConjuredLight.All.Count(o=>o && o.bearer==p.transform && o.Kind==LightKind.MageLight);
        bool sustained=caster.Sustaining(mage) && fed>whole-1;
        bool again=caster.CastFor(mage);
        yield return null;yield return null;
        bool letGo=again && !caster.Sustaining(mage) && !ConjuredLight.Of(p.transform,LightKind.MageLight) && LightProbe.At(Chest())<.05f;
        caster.ResetCooldowns();c.RestoreMana(999);
        bool relit=caster.CastFor(mage);
        foreach(var _ in Hold(mage.castTime+.4f))yield return null;
        var second=ConjuredLight.Of(p.transform,LightKind.MageLight);
        bool burning=second && caster.Sustaining(mage);
        c.SpendMana(c.Mana);
        foreach(var _ in Hold(.3f))yield return null;
        Check(sustained && orbs==1 && letGo && relit && burning && !ConjuredLight.Of(p.transform,LightKind.MageLight) && !caster.Sustaining(mage) && caster.LastToggleEnd=="Depleted" && LightProbe.At(Chest())<.05f,
            $"fed, the orb does not run down ({fed:F0} of {whole:F0} s left after several seconds); pressed again it is let go and the dark is back, never a second orb ({orbs}); lit again and starved of mana it goes out by itself ({caster.LastToggleEnd})");
        c.RestoreMana(999);

        // --- Divine Light ------------------------------------------------------------------------------------
        caster.ResetCooldowns();
        bool blessed=caster.CastFor(divine);
        foreach(var _ in Hold(divine.castTime+.5f))yield return null;
        var halo=ConjuredLight.Of(p.transform,LightKind.DivineLight);
        float bright=LightProbe.At(Chest());
        var dRule=rules.For(LightKind.DivineLight);
        Check(blessed && halo && halo.Source.Lit && halo.Source.Range>rules.For(LightKind.Lantern).range && dRule.seconds<rules.For(LightKind.MageLight).seconds && bright>.6f &&
            !LightTuning.ReadsAsBoss(halo.Source.Lamp.color) && halo.Source.Lamp.color.r>halo.Source.Lamp.color.b,
            $"Divine Light stands over the caster, warm and never the boss halls' blue, reaching {halo?.Source.Range} m (further than a lantern) for {dRule.seconds} s: {bright:F2} at the caster");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Dark_DivineLight",p.transform.position+Vector3.up*1.5f,70,3.6f);
        if(halo)Object.Destroy(halo.gameObject);
        yield return null;
        // The Hound holds off in it for as long as it lasts; a lantern only delays it to the end of its patience.
        SenseTuning.Live.hearing=false;
        var hound=Resources.Load<MonsterDefinition>("Hunt/Hound");
        float[] commit=new float[2];float deterred=0;
        for(int pass=0;pass<2;pass++)
        {
            hp.ConfigureState(900,900,false);
            PlacePlayer(arena);
            LightSource carried=null;
            if(pass==0){carried=Lamp(LightKind.Lantern,p.transform.position+Vector3.up*1.5f);carried.transform.SetParent(p.transform,true);}
            else ConjuredLight.Cast(p.transform,LightKind.DivineLight);
            mob=Spawn("Hound",arena+Vector3.forward*9,true);
            yield return null;
            bool began=false;float start=0;commit[pass]=-1;
            float until=Time.time+hound.stalkSeconds+7;
            while(Time.time<until && commit[pass]<0)
            {
                var to=mob.transform.position-p.transform.position;
                if(mob.State==HuntState.Stalk){if(!began){began=true;start=Time.time;}}
                else if(began)commit[pass]=Time.time-start;
                p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(to,Vector3.up));
                yield return null;
            }
            if(pass==1){deterred=mob.Deterred;if(commit[1]<0)commit[1]=99;}
            if(carried)Object.Destroy(carried.gameObject);
            var mine=ConjuredLight.Of(p.transform,LightKind.DivineLight);if(mine)Object.Destroy(mine.gameObject);
            Object.Destroy(mob.gameObject);
            yield return null;
        }
        Check(commit[0]>0 && commit[0]<hound.stalkSeconds+1.5f && commit[1]>hound.stalkSeconds+5 && deterred>hound.stalkSeconds,
            $"watched by someone holding a lantern the Hound still comes when its patience ends ({commit[0]:F1}s); in a Divine Light it was still holding off {hound.stalkSeconds+7:F0}s in ({deterred:F1}s deterred)");
        // The Brute does not care what kind of light it is.
        hp.ConfigureState(900,900,false);
        PlacePlayer(arena);
        ConjuredLight.Cast(p.transform,LightKind.DivineLight);
        mob=Spawn("Brute",arena+Vector3.forward*7,true);
        foreach(var _ in Hold(6))yield return null;
        Check(mob.Deterred==0 && (mob.Target || mob.State!=HuntState.Idle),$"a Brute is not among the creatures a Divine Light holds back (it is {mob.State})");
        Object.Destroy(mob.gameObject);
        var last=ConjuredLight.Of(p.transform,LightKind.DivineLight);if(last)Object.Destroy(last.gameObject);
        yield return null;

        // --- A cold brazier ----------------------------------------------------------------------------------
        hp.ConfigureState(900,900,false);
        var at=arena+new Vector3(12,0,-4);
        var cup=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cup.transform.position=at+Vector3.up*.7f;cup.transform.localScale=new Vector3(.9f,.7f,.9f);
        var embers=new GameObject("Embers");embers.transform.SetParent(cup.transform,false);embers.transform.position=at+Vector3.up*1.6f;
        var fire=embers.AddComponent<Light>();fire.type=LightType.Point;fire.range=10;fire.intensity=5;fire.color=LightTuning.Ruin;
        embers.SetActive(false);
        var cold=cup.AddComponent<ColdBrazier>();cold.id="lab.brazier";cold.embers=embers;cold.range=2.6f;cold.holdSeconds=.4f;
        PlacePlayer(at+Vector3.back*1.6f);
        Physics.SyncTransforms();LightProbe.Refresh();
        yield return null;
        float coldLight=LightProbe.At(at+new Vector3(2,1,0));
        bool bare=!cold.Usable(p,out string why) && why.Contains("torch") && !cold.Use(p);
        // A glowstone or a lantern is not a flame.
        var lantern=Lamp(LightKind.Lantern,p.transform.position+Vector3.up*1.4f);lantern.transform.SetParent(p.transform,true);
        yield return null;
        bool lanternNo=!cold.Usable(p,out _);
        Object.Destroy(lantern.gameObject);
        var torch=Resources.Load<ItemDefinition>("Loadout/Torch");
        bag.AddItem(torch.Create());
        yield return null;
        bool worn=bag.Equip(bag.items.FindIndex(i=>i!=null && i.definition==torch),GearSlot.OffHand);
        yield return null;yield return null;
        bool ready=cold.Usable(p,out _);
        // Looked at and held, the way a player does it.
        var tpv=p.GetComponent<ThirdPersonAnimationTest>();bool wasThird=tpv && tpv.IsThirdPerson;if(wasThird)tpv.SetThirdPerson(false);
        yield return null;
        var view=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        var d=cold.GetComponent<Collider>().bounds.center-view.position;
        p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(d,Vector3.up));
        view.localRotation=Quaternion.Euler(Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,0,0);
        foreach(var _ in Hold(.3f))yield return null;
        bool focused=InteractionHands.Live.Focus==cold;
        InteractionHands.Live.Pressed=true;
        foreach(var _ in Hold(.8f))yield return null;
        InteractionHands.Live.Pressed=false;
        bool kindled=cold.Kindled && cold.Uses==1;
        if(wasThird)tpv.SetThirdPerson(true);
        if(!kindled)cold.Use(p);
        yield return null;
        float warm=LightProbe.At(at+new Vector3(2,1,0));
        Check(bare && lanternNo && worn && ready && cold.Kindled && coldLight<.05f && warm>.4f && !cold.Usable(p,out _),
            $"a cold brazier gives no light ({coldLight:F2}); bare hands and a lantern cannot light it, a burning torch in the hand can, and then it lights the room ({warm:F2}) and needs nothing more");
        Check(focused && kindled,"looked at and E held, the hand kindles it");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Dark_Brazier",at+Vector3.up,60,4f);
        // Remembered for the expedition.
        int state=cold.State;cold.Restore(0);bool put=!cold.Kindled;cold.Restore(state);
        Check(state==1 && put && cold.Kindled,"its state is kept and restored like any other fixture's");
        Object.Destroy(cup);
        foreach(var sun in suns)sun.enabled=true;
        RenderSettings.ambientLight=sky;RenderSettings.ambientIntensity=skyGain;
        LightProbe.Refresh();
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }
}
