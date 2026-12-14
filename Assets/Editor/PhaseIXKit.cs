using UnityEngine;
using System.Collections;
using System.Linq;

// Phase IX, light as equipment: the torch and lantern in the off hand, the lantern set down, the glowstone thrown.
public static partial class PhaseIIITest
{
    public static void Kit()=>Begin("kit",CombatLabBuild.Scene);
    public static void KitBlade()=>Begin("kitblade",CombatLabBuild.Scene);
    static IEnumerator KitRun(bool blade)
    {
        foreach(var _ in Run(Arm(blade)))yield return null;
        hp.ConfigureState(900,900,false);
        var torch=Resources.Load<ItemDefinition>("Loadout/Torch");var lantern=Resources.Load<ItemDefinition>("Loadout/Lantern");var stone=Resources.Load<ItemDefinition>("Loadout/Glowstone");
        Check(torch && lantern && stone && torch.light==LightKind.Torch && lantern.light==LightKind.Lantern && stone.light==LightKind.Glowstone &&
            torch.slot==GearSlot.OffHand && lantern.slot==GearSlot.OffHand && stone.slot==GearSlot.None && stone.thrown && stone.stackLimit>1 &&
            torch.icon && lantern.icon && stone.icon && torch.equippedModel && lantern.equippedModel && !stone.equippedModel &&
            new[]{torch,lantern,stone}.All(d=>d.worldPrefab && d.worldPrefab.GetComponent<LootItem>() && d.worldPrefab.GetComponent<LightSource>() && d.worldPrefab.GetComponentInChildren<MeshRenderer>()) &&
            lantern.weight>torch.weight && torch.weight>stone.weight,
            "torch, lantern and glowstone exist as items with a model, an icon, a thing to pick up and a light; torch and lantern go in the off hand, the stone is thrown");
        foreach(var _ in Run(Rest()))yield return null;
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        var sky=RenderSettings.ambientLight;float skyGain=RenderSettings.ambientIntensity;
        var suns=Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l=>l.type==LightType.Directional).ToArray();
        foreach(var sun in suns)sun.enabled=false;
        RenderSettings.ambientLight=Color.black;RenderSettings.ambientIntensity=0;
        LightProbe.Refresh();
        PlacePlayer(arena);
        yield return null;
        int Find(ItemDefinition d)=>bag.items.FindIndex(i=>i.definition==d);
        LootItem Lay(ItemDefinition d,int count=1)
        {
            var o=Object.Instantiate(d.worldPrefab,p.transform.position+p.transform.forward*1.2f+Vector3.up*.5f,Quaternion.identity).GetComponent<LootItem>();
            o.quantity=count;
            return o;
        }
        // --- Torch in the off hand --------------------------------------------------------------------
        var lying=Lay(torch);
        yield return null;
        bool cold=!lying.GetComponent<LightSource>().Lit;
        float dark=LightProbe.At(p.transform.position+Vector3.up);
        bool got=bag.Collect(lying);
        yield return null;
        bool worn=bag.Equip(Find(torch),GearSlot.OffHand);
        yield return null;yield return null;
        var held=c.Contact.OffModel;
        var flame=held?held.GetComponent<LightSource>():null;
        float lit=LightProbe.At(p.transform.position+p.transform.forward*2+Vector3.up);
        bool armed=blade?c.Weapon && c.Contact.Model:!c.Weapon;
        float hand=held?Vector3.Distance(held.position,p.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftHand).position):9;
        Check(cold && dark<.05f && got && worn && held && flame && flame.Lit && lit>.3f && armed && hand<.25f,
            $"a torch lying unlit is picked up and equipped to the off hand: its model sits {hand:F2} m from the left hand, burning, and the dark ({dark:F2}) two metres ahead becomes {lit:F2}; the {(blade?"sword stays in the other hand":"fists are unchanged")}");
        foreach(var _ in Hold(.6f))yield return null;
        var fire=held.GetComponentInChildren<ParticleSystem>();
        var motes=new ParticleSystem.Particle[64];
        int alive=fire?fire.GetParticles(motes):-1;
        float stray=0;for(int i=0;i<alive;i++)stray=Mathf.Max(stray,Vector3.Distance(motes[i].position,flame.Point));
        Debug.Log($"III flame playing {fire && fire.isPlaying} emitting {fire && fire.isEmitting} alive {alive} furthest {stray:F2} point {flame.Point} first {(alive>0?motes[0].position:Vector3.zero)} size {(alive>0?motes[0].GetCurrentSize(fire):0):F2} player {p.transform.position} scale {fire.transform.lossyScale} emitter {fire.transform.position} lamp {flame.Lamp.transform.position} held {held.position} up {held.up} flameLocal {flame.flamePoint.localPosition} parent {fire.transform.parent.parent.name}");
        Check(alive>3 && stray<.6f,$"the torch flame is {alive} live particles within {stray:F2} m of its head");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_Torch"+(blade?"Blade":""),p.transform.position+Vector3.up*1.2f,60,2.4f);
        Check(c.Contact.Held>.99f && held.parent.position.y-p.transform.position.y>.8f,$"the off arm is raised into its carrying pose (weight {c.Contact.Held:F2}, hand {held.parent.position.y-p.transform.position.y:F2} m up)");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_TorchClose"+(blade?"Blade":""),held.position,200,.55f);
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_TorchSide"+(blade?"Blade":""),held.position,100,.55f);
        var tester=p.GetComponent<ThirdPersonAnimationTest>();
        bool third=tester && tester.IsThirdPerson;
        if(tester)tester.SetThirdPerson(false);
        foreach(var _ in Hold(.4f))yield return null;
        var own=p.playerCamera.GetComponentInChildren<FirstPersonViewModel>();
        var copy=own?own.GetComponentInChildren<LightSource>():null;
        var onScreen=copy?p.playerCamera.WorldToViewportPoint(copy.Point):Vector3.zero;
        Check(copy && copy.Lit && LightSource.Active.Contains(flame) && !LightSource.Active.Contains(copy) && onScreen.z>0 && onScreen.x>0 && onScreen.x<1 && onScreen.y>0 && onScreen.y<1,
            $"in first person the bearer sees their own torch, flame on screen at ({onScreen.x:F2}, {onScreen.y:F2}), and it is not a second light");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_TorchEyes"+(blade?"Blade":""),held.position,999);
        float usual=p.playerCamera.fieldOfView;
        p.playerCamera.fieldOfView=40;
        foreach(var _ in Hold(.3f))yield return null;
        onScreen=copy?p.playerCamera.WorldToViewportPoint(copy.Point):Vector3.zero;
        var sparks=copy?copy.GetComponentInChildren<ParticleSystem>():null;
        Check(copy && sparks && sparks.particleCount>3 && onScreen.x>0 && onScreen.x<1 && onScreen.y>0 && onScreen.y<1,$"at a 40 degree field of view the flame is still on screen at ({onScreen.x:F2}, {onScreen.y:F2}) with {(sparks?sparks.particleCount:0)} live particles");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_TorchEyesNarrow"+(blade?"Blade":""),held.position,999);
        p.playerCamera.fieldOfView=usual;
        if(tester)tester.SetThirdPerson(third);
        foreach(var _ in Hold(.2f))yield return null;
        // It moves with the hand through a strike and never hits anything itself.
        int strikes=c.Sequence;
        c.Request(false);
        float moved=0;var start=held.position;
        float until=Time.time+1.2f;
        while(Time.time<until){moved=Mathf.Max(moved,Vector3.Distance(held.position,start));yield return null;}
        Check(flame && flame.Lit && c.Contact.OffModel==held,$"striking does not put it out or drop it (the hand carried it {moved:F2} m through the strike)");
        foreach(var _ in Run(Rest()))yield return null;
        // Off again.
        bool off=bag.Unequip(Find(torch));
        yield return null;yield return null;
        Check(off && !c.Contact.OffModel && LightProbe.At(p.transform.position+p.transform.forward*2+Vector3.up)<.05f && Find(torch)>=0,"unequipped, the model leaves the hand, the light goes with it, and the torch is still in the pack");
        foreach(var _ in Hold(.5f))yield return null;
        Check(c.Contact.Held<.01f,$"put away, the arm sinks back out of the pose (weight {c.Contact.Held:F2})");
        // --- Lantern: one off-hand thing at a time; set down, it keeps burning ---------------------------
        bag.Equip(Find(torch),GearSlot.OffHand);
        yield return null;
        bag.Collect(Lay(lantern));
        yield return null;
        bool swapped=bag.Equip(Find(lantern),GearSlot.OffHand);
        yield return null;yield return null;
        var lamp=c.Contact.OffModel?c.Contact.OffModel.GetComponent<LightSource>():null;
        bool one=swapped && lamp && lamp.kind==LightKind.Lantern && !bag.items[Find(torch)].equipped && Object.FindObjectsByType<LightSource>(FindObjectsInactive.Exclude).Count(s=>s.Lit)==1;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_Lantern"+(blade?"Blade":""),p.transform.position+Vector3.up*1.2f,60,2.4f);
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_LanternClose"+(blade?"Blade":""),c.Contact.OffModel.position,200,.55f);
        if(tester)tester.SetThirdPerson(false);
        foreach(var _ in Hold(.4f))yield return null;
        own=p.playerCamera.GetComponentInChildren<FirstPersonViewModel>();
        copy=own?own.GetComponentInChildren<LightSource>():null;
        onScreen=copy?p.playerCamera.WorldToViewportPoint(copy.transform.position+Vector3.down*.08f):Vector3.zero;
        Check(copy && onScreen.z>0 && onScreen.x>.02f && onScreen.x<.98f && onScreen.y>.05f && onScreen.y<.95f,$"in first person the lantern's body is inside the view, at ({onScreen.x:F2}, {onScreen.y:F2})");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_LanternEyes"+(blade?"Blade":""),p.transform.position,999);
        float wide=p.playerCamera.fieldOfView;
        p.playerCamera.fieldOfView=40;
        foreach(var _ in Hold(.3f))yield return null;
        onScreen=copy?p.playerCamera.WorldToViewportPoint(copy.transform.position+Vector3.down*.08f):Vector3.zero;
        Check(copy && onScreen.x>.02f && onScreen.x<.98f && onScreen.y>.05f && onScreen.y<.95f,$"and at a 40 degree field of view (usual {wide:F0}), at ({onScreen.x:F2}, {onScreen.y:F2})");
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_LanternEyesNarrow"+(blade?"Blade":""),p.transform.position,999);
        p.playerCamera.fieldOfView=wide;
        if(tester)tester.SetThirdPerson(third);
        foreach(var _ in Hold(.2f))yield return null;
        bag.Unequip(Find(lantern));
        yield return null;
        var place=p.transform.position+p.transform.forward*1.3f+Vector3.up*.6f;
        bool dropped=bag.Drop(Find(lantern),1,place);
        foreach(var _ in Hold(1))yield return null;
        var set=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).FirstOrDefault(i=>i.definition==lantern);
        bool burns=set && set.Loose && set.GetComponent<LightSource>().Lit && Find(lantern)<0 && LightProbe.At(set.transform.position+Vector3.up*.5f)>.5f;
        PlacePlayer(arena+Vector3.back*14);
        yield return null;
        bool stays=set && set.GetComponent<LightSource>().Lit && LightProbe.At(set.transform.position+Vector3.up*.5f)>.5f && LightProbe.At(p.transform.position+Vector3.up)<.05f;
        Check(one && dropped && burns && stays,"the lantern takes the torch's place in the off hand (one light at a time); set down it is a real object that keeps lighting its spot after the player has walked 14 m away into the dark");
        PlacePlayer(arena);
        yield return null;
        bool again=set && bag.Collect(set);
        yield return null;
        Check(again && Find(lantern)>=0 && Object.FindObjectsByType<LightSource>(FindObjectsInactive.Exclude).Count(s=>s.Lit && s.kind==LightKind.Lantern)==0,"picked up again it is one lantern in the pack and no light is left behind");
        // --- Glowstone: thrown, timed --------------------------------------------------------------------
        bag.Collect(Lay(stone,3));
        yield return null;
        int had=bag.items[Find(stone)].quantity;
        var rule=LightTuning.Live.For(LightKind.Glowstone);float keep=rule.seconds;rule.seconds=4;
        bool thrown=bag.Drop(Find(stone),1,p.transform.position+p.transform.forward*1.1f+Vector3.up*1.3f);
        foreach(var _ in Hold(1.5f))yield return null;
        var rock=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).FirstOrDefault(i=>i.definition==stone);
        float flew=rock?Vector3.ProjectOnPlane(rock.transform.position-p.transform.position,Vector3.up).magnitude:0;
        bool shining=rock && rock.GetComponent<LightSource>().Lit && LightProbe.At(rock.transform.position+Vector3.up*.4f)>.3f;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kit_Glowstone",rock?rock.transform.position+Vector3.up*.3f:p.transform.position,70,3.5f);
        foreach(var _ in Hold(3.5f))yield return null;
        bool spent=rock && !rock.GetComponent<LightSource>().Lit;
        rule.seconds=keep;
        Check(had==3 && thrown && bag.items[Find(stone)].quantity==2 && flew>3 && shining && spent,
            $"one of three glowstones is thrown {flew:F1} m, lights where it lands and goes out when its time is up; two remain in the pack");
        foreach(var sun in suns)sun.enabled=true;
        RenderSettings.ambientLight=sky;RenderSettings.ambientIntensity=skyGain;
        LightProbe.Refresh();
        hp.ConfigureState(100,100,false);
    }
}
