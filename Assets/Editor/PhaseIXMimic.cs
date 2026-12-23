using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase IX M12: the Mimic. Two runs, because a lab run is ninety-five seconds long.
//   Unity -batchmode -executeMethod PhaseIIITest.Mimics     what it is, the disguise and its signs, the three ways it wakes
//   Unity -batchmode -executeMethod PhaseIIITest.Mimics2    how it fights, where it is soft, settling again, death and spoils
public static partial class PhaseIIITest
{
    static Mimic Mim(Vector3 at,string id,float yaw=180)=>Mimic.Place(null,id,at,Quaternion.Euler(0,yaw,0));
    static MonsterBrain Mind(Mimic m)=>m.GetComponent<MonsterBrain>();
    // The box its skin fills as it is posed this frame.
    static Bounds Measure(Mimic m)
    {
        var skin=m.GetComponentInChildren<SkinnedMeshRenderer>();
        var baked=new Mesh();skin.BakeMesh(baked);
        var pts=baked.vertices.Select(v=>skin.transform.position+skin.transform.rotation*v).ToArray();
        Object.Destroy(baked);
        var b=new Bounds(pts[0],Vector3.zero);
        foreach(var q in pts)b.Encapsulate(q);
        // What it wears over that to pass for a chest (Mimic.Dress).
        foreach(var r in m.GetComponentsInChildren<MeshRenderer>())if(r.name!="MimicLock" && r.enabled)b.Encapsulate(r.bounds);
        return b;
    }
    static Bounds Measure(TreasureChest c)
    {
        var rs=c.GetComponentsInChildren<Renderer>();
        var b=rs[0].bounds;
        foreach(var r in rs)b.Encapsulate(r.bounds);
        return b;
    }
    static IEnumerator MimicsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(5000,5000,false);
        SenseTuning.Live.hearing=false;
        var rules=MimicTuning.Live;
        // The court is 48 m square about the origin: this is its far side, well out of sight.
        var far=new Vector3(-6,.12f,20);
        PlacePlayer(far);
        yield return null;

        // --- What it is -----------------------------------------------------------------------------------------------
        var d=Resources.Load<MonsterDefinition>(Mimic.Asset);
        bool data=d && d.prefab && d.tribe==Tribe.Mimic && d.title=="Mimic" && d.attacks.Select(a=>a.id).SequenceEqual(new[]{"Chomp","Lash","Gulp","Crash"}) &&
            d.harvest.Length==4 && d.harvest.All(h=>h.item && h.item.worldPrefab && h.item.icon) && d.harvest[0].guaranteed && d.clips.Length==24;
        bool rulesOk=d.Rule(BodyPart.Gap).health>1.5f && d.Rule(BodyPart.Plate).health<.6f && d.Rule(BodyPart.Joint).health>1;
        var res=StatusTuning.Live.resist.Where(r=>r.tribe==Tribe.Mimic).ToDictionary(r=>r.kind,r=>r.keep);
        bool resist=res.Count==3 && res[StatusKind.Burning]>1 && res[StatusKind.Bleeding]<1 && res[StatusKind.Poisoned]<1;
        float shallow=Mimic.Odds(.1f),mid=Mimic.Odds(.5f),deep=Mimic.Odds(1);
        rules.enabled=false;float off=Mimic.Odds(1);rules.enabled=true;
        Check(data && rulesOk && resist && shallow==0 && mid>0 && deep>mid && deep<=.35f && off==0,
            $"the Mimic is a creature of its own: {d.hp} health, four attacks ({string.Join(", ",d.attacks.Select(a=>a.id))}), four things to carve, soft in the mouth and hard in the shell, quick to burn; no chest near the gate is one, {mid:P0} of chests halfway down and {deep:P0} at the bottom are, and none when the rule is switched off");

        // --- The disguise ---------------------------------------------------------------------------------------------
        var chest=DungeonFixtures.Chest(null,"lab.chest",arena+new Vector3(-1.2f,0,6),Quaternion.Euler(0,180,0));
        var m=Mim(arena+new Vector3(1.2f,0,6),"lab.mimic");
        for(int i=0;i<4;i++)yield return null;
        yield return null;
        var mb=Mind(m);
        Bounds real=Measure(chest),fake=Measure(m);
        Vector3 diff=real.size-fake.size;
        bool measure=Mathf.Abs(diff.x)<.03f && Mathf.Abs(diff.y)<.03f && Mathf.Abs(diff.z)<.03f && Mathf.Abs(fake.min.y-real.min.y)<.03f;
        var paint=m.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).ToArray();
        var realPaint=chest.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
        // Its skin is its own copy of each material (a creature flashes when hurt), so they are compared by what they are.
        bool same=realPaint.Length==3 && realPaint.All(r=>paint.Any(q=>q.name.Replace(" (Instance)","")==r.name && q.color==r.color && q.shader==r.shader));
        bool why1=chest.Usable(p,out string a1),why2=m.lure.Usable(p,out string a2);
        bool prompt=m.lure.Verb(p)==chest.Verb(p) && m.lure.Clue==chest.Clue && m.lure.holdSeconds==chest.holdSeconds && m.lure.range==chest.range && !why1 && !why2 && a1==a2 && Interactable.All.Contains(m.lure);
        bool still=m.Disguised && !mb.isActiveAndEnabled && m.shell.enabled && m.Reveals==0 && mb.State==HuntState.Idle;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Mimic_Disguise",arena+new Vector3(0,.5f,6),-20,2.4f);
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Mimic_DisguiseClose",arena+new Vector3(1.2f,.5f,6),-12,1.1f);
        Check(measure && same && prompt && still,
            $"beside a real chest it has the same measure (chest {real.size.x:F2} x {real.size.y:F2} x {real.size.z:F2}, Mimic {fake.size.x:F2} x {fake.size.y:F2} x {fake.size.z:F2}), the same wood, bronze and brass, and the same prompt, reach and time to open (\"{m.lure.Verb(p)}\"); nothing marks it as a creature while it waits");

        // --- Its signs ------------------------------------------------------------------------------------------------
        var shiver0=rules.shiver;var creak0=rules.creak;float loiter0=rules.loiterSeconds;
        rules.shiver=new Vector2(2,3);rules.creak=new Vector2(1.5f,2.5f);
        PlacePlayer(m.transform.position+Vector3.forward*14);
        float low=float.MaxValue,high=float.MinValue,lift=0;
        var tip=mb.Bone("LidTip");
        int breaths0=m.Breaths,shivers0=m.Shivers;
        float end=Time.time+10;
        while(Time.time<end)
        {
            yield return null;
            if(m.LidLift<=rules.breath+.01f){low=Mathf.Min(low,tip.position.y);high=Mathf.Max(high,tip.position.y);}
            lift=Mathf.Max(lift,m.LidLift);
        }
        int breaths=m.Breaths-breaths0,shivers=m.Shivers-shivers0,farCreaks=m.Creaks;
        float rise=high-low;
        PlacePlayer(m.transform.position+Vector3.back*6);
        foreach(var _ in Wait(6,()=>m.Creaks>0))yield return null;
        int creaks=m.Creaks,stir0=m.Stirred;
        PlacePlayer(m.transform.position+Vector3.back*3.5f);
        foreach(var _ in Wait(.8f))yield return null;
        int stir1=m.Stirred;
        foreach(var _ in Wait(1.5f))yield return null;
        int stir2=m.Stirred;
        PlacePlayer(m.transform.position+Vector3.forward*12);
        foreach(var _ in Wait(.6f))yield return null;
        PlacePlayer(m.transform.position+Vector3.back*3.5f);
        foreach(var _ in Wait(.8f))yield return null;
        int stir3=m.Stirred;
        Check(breaths>=2 && rise>.004f && rise<.03f && shivers>=2 && lift>=3.9f && farCreaks==0 && creaks>=1 && stir0==0 && stir1==1 && stir2==1 && stir3==2 && m.Reveals==0 && m.Disguised,
            $"watched for ten seconds it breathes ({breaths} breaths, the lid's lip rising {rise*100:F1} cm) and shifts ({shivers} times, the lid lifting {lift:F0} degrees); it creaks only with someone in earshot ({farCreaks} at 14 m, {creaks} at 6 m); it stirs once as someone comes within {rules.notice} m and again only after they have gone and come back ({stir0}, {stir1}, {stir2}, {stir3}); none of this wakes it");

        // --- Crowded ---------------------------------------------------------------------------------------------------
        rules.loiterSeconds=2;
        PlacePlayer(m.transform.position+Vector3.back*1.2f);
        float stood=Time.time;
        foreach(var _ in Wait(5,()=>m.Reveals>0))yield return null;
        float waited=Time.time-stood;
        foreach(var _ in Wait(3,()=>!m.Disguised && mb.Target))yield return null;
        bool crowded=m.Reveals==1 && m.LastCause=="Lingered" && m.Ambushes==0 && waited>=1.8f && !m.Disguised && mb.isActiveAndEnabled && mb.Target==hp && !m.shell.enabled && !m.lure.Usable(p,out _);
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Mimic_Awake",m.transform.position+Vector3.up*.7f,-20,2.6f);
        Check(crowded,$"stood over for {waited:F1}s it gives itself away: up on its legs and after whoever crowded it (woken by: {m.LastCause}); it is solid as a chest no longer and offers nothing to open");
        Object.Destroy(m.gameObject);Object.Destroy(chest.gameObject);
        rules.loiterSeconds=loiter0;
        yield return null;

        // --- Opened ----------------------------------------------------------------------------------------------------
        var m2=Mim(arena+new Vector3(-6,0,2),"lab.mimic2");
        PlacePlayer(m2.transform.position+Vector3.back*1.7f);
        for(int i=0;i<4;i++)yield return null;
        var mb2=Mind(m2);
        int before=hp.CurrentHealth;
        bool could=m2.lure.Usable(p,out _);
        float opened=Time.time;
        bool used=m2.lure.Use(p);
        foreach(var _ in Wait(2,()=>!m2.Disguised))yield return null;
        float sprung=Time.time-opened;
        var seen=new HashSet<string>();
        foreach(var _ in Wait(3,()=>hp.CurrentHealth<before)){if(mb2.Strike!=null)seen.Add(mb2.Strike.id);yield return null;}
        int bitten=before-hp.CurrentHealth;
        Check(could && used && m2.Reveals==1 && m2.Ambushes==1 && m2.LastCause=="Opened" && sprung<.6f && seen.Contains("Gulp") && bitten>0 && m2.lure.State==1 && m2.lure.Uses==1,
            $"the hand that tries to open it springs it: awake in {sprung:F2}s and its first act is to bite ({string.Join(", ",seen)}), costing the opener {bitten} health");
        Object.Destroy(m2.gameObject);
        yield return null;

        // --- Struck ----------------------------------------------------------------------------------------------------
        hp.ConfigureState(5000,5000,false);
        var m3=Mim(arena+new Vector3(6,0,2),"lab.mimic3");
        PlacePlayer(m3.transform.position+Vector3.back*5);
        for(int i=0;i<4;i++)yield return null;
        var mb3=Mind(m3);
        int full=mb3.Life.CurrentHealth;
        float struck=Time.time;
        mb3.Life.ReceiveHit(Blow(p.transform,mb3,20));
        yield return null;
        bool told=m3.Reveals==1 && m3.LastCause=="Struck" && m3.Ambushes==0 && m3.Waking;
        mb3.Life.ReceiveHit(Blow(p.transform,mb3,20));
        foreach(var _ in Wait(3,()=>!m3.Disguised))yield return null;
        float slow=Time.time-struck;
        foreach(var _ in Wait(2,()=>mb3.Target))yield return null;
        Check(told && slow>=rules.wakeSeconds-.05f && slow>sprung+.4f && mb3.Life.CurrentHealth<=full-40 && mb3.Target==hp,
            $"struck first it is caught out: it takes {slow:F2}s to get up, against {sprung:F2}s when it springs its own trap, and a second blow lands before it can turn (health {full} to {mb3.Life.CurrentHealth}); then it goes for whoever hit it");
        Object.Destroy(m3.gameObject);
        rules.shiver=shiver0;rules.creak=creak0;
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }

    static IEnumerator Mimics2Run()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(5000,5000,false);
        SenseTuning.Live.hearing=false;
        var rules=MimicTuning.Live;
        // The court is 48 m square about the origin: this is its far side, well out of sight.
        var far=new Vector3(-6,.12f,20);
        float rest0=rules.restAfter;
        rules.restAfter=3;

        // --- The fight -------------------------------------------------------------------------------------------------
        var m=Mim(arena+new Vector3(0,0,6),"lab.mimic");
        PlacePlayer(m.transform.position+Vector3.back*3.6f);
        for(int i=0;i<4;i++)yield return null;
        var mb=Mind(m);var vol=m.GetComponent<MonsterVolumes>();
        var post=m.Post;var facing=m.transform.rotation;
        m.loot.Add(Resources.Load<ItemDefinition>("Mimic/MimicFang"));m.loot.Add(Resources.Load<ItemDefinition>("Loadout/AncientKey"));
        m.Reveal("Test",hp);
        var used=new Dictionary<string,int>();string last="";
        bool open=false,shut=false;float reach=0;int before=hp.CurrentHealth;
        float end=Time.time+20;
        while(Time.time<end && !(used.Count>=3 && used.ContainsKey("Lash") && hp.CurrentHealth<before))
        {
            // The player backs off whenever it closes, so it has both long and short work to do.
            float gap=Vector3.Distance(p.transform.position,m.transform.position);
            if(mb.Strike==null && gap<1.3f && used.ContainsKey("Chomp"))PlacePlayer(m.transform.position-m.transform.forward*3.4f,p.transform.eulerAngles.y);
            string now=mb.Strike!=null?mb.Strike.id:"";
            if(now!="" && now!=last){used[now]=used.TryGetValue(now,out int n)?n+1:1;if(now=="Lash")reach=Mathf.Max(reach,gap);}
            last=now;
            if(!m.Disguised){if(vol.GapsOpen)open=true;else shut=true;}
            yield return null;
        }
        int lost=before-hp.CurrentHealth;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Mimic_Fight",m.transform.position+Vector3.up*.7f,-20,3f);
        Check(used.Count>=3 && used.ContainsKey("Lash") && reach>2.2f && lost>0 && mb.contacts>0 && open && shut,
            $"awake it fights with its own attacks ({string.Join(", ",used.Select(kv=>kv.Key+" x"+kv.Value))}): the tongue from {reach:F1} m off, the jaws up close; {mb.contacts} blows landed for {lost} health; its mouth is open to a blow only while it attacks or reels");

        // --- Where it is soft -----------------------------------------------------------------------------------------
        foreach(var _ in Wait(3,()=>mb.Strike==null))yield return null;
        var body=mb.Bone("Body");
        Vector3 lid=Vector3.Lerp(mb.Bone("Lid").position,mb.Bone("LidTip").position,.5f);
        Vector3 maw=Vector3.Lerp(mb.Bone("Body").position+body.up*.6f,mb.Bone("LidTip").position,.35f);
        Vector3 knee=mb.Bone("ShinL").position;
        vol.GapsOpen=true;
        bool hitMaw=vol.Touch(maw+m.transform.forward*.5f,maw,.05f,out _,out BodyPart softPart);
        bool hitLid=vol.Touch(lid+Vector3.up*.6f,lid+Vector3.up*.3f,.05f,out _,out BodyPart lidPart);
        bool hitKnee=vol.Touch(knee+m.transform.right*-.4f,knee,.03f,out _,out BodyPart kneePart);
        vol.GapsOpen=false;
        bool closed=vol.Touch(maw+m.transform.forward*.5f,maw,.05f,out _,out BodyPart shutPart);
        var rule=mb.data;
        Check(hitMaw && softPart==BodyPart.Gap && hitLid && lidPart==BodyPart.Plate && hitKnee && kneePart==BodyPart.Joint && (!closed || shutPart!=BodyPart.Gap),
            $"a blow into the open mouth counts {rule.Rule(BodyPart.Gap).health:F1} times, one on the lid or shell {rule.Rule(BodyPart.Plate).health:F2}, one on a knee {rule.Rule(BodyPart.Joint).health:F1}; with the mouth shut the same thrust finds {(closed?shutPart.ToString():"nothing")}");

        // --- Left alone -----------------------------------------------------------------------------------------------
        PlacePlayer(far);
        float left=Time.time;
        foreach(var _ in Wait(34,()=>m.Disguised && m.Rests==1))yield return null;
        float took=Time.time-left;
        yield return null;
        bool back=m.Disguised && m.Rests==1 && !mb.isActiveAndEnabled && m.shell.enabled && (m.transform.position-post).magnitude<.05f && Quaternion.Angle(m.transform.rotation,facing)<1;
        PlacePlayer(m.transform.position+Vector3.back*2.2f);
        yield return null;
        var again=Measure(m);
        bool offers=m.lure.Usable(p,out _) && m.lure.State==1 && again.size.y<.95f && again.size.x<1.33f;
        Check(back && offers,$"with nobody left to eat it walks back to where it sat and folds itself away again ({took:F0}s after the room emptied): a chest once more, in the same place, with the same prompt");

        // --- Killed ---------------------------------------------------------------------------------------------------
        m.lure.Use(p);
        foreach(var _ in Wait(2,()=>!m.Disguised))yield return null;
        Health.Dealer=p.transform;mb.Life.TakeDamage(99999);Health.Dealer=null;
        yield return null;
        bool spilled=m.Spilled.Count==2 && m.Spilled.All(l=>l && (l.transform.position-m.transform.position).magnitude<3) && m.loot.Count==0 && m.lure.State==2 && !m.lure.Usable(p,out _) && m.Slain;
        string held=string.Join(" and ",m.Spilled.Where(l=>l).Select(l=>l.itemName));
        var carcass=m.GetComponent<Carvable>();
        foreach(var _ in Wait(4,()=>carcass.CanCarve))yield return null;
        PlacePlayer(m.transform.position+Vector3.back*(mb.data.radius+1),0);
        yield return null;
        bool begun=carcass.Begin(p);
        LootItem bark=null;
        foreach(var _ in Wait(12,()=>bark)){bark=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).FirstOrDefault(l=>l.itemName=="Living Bark");yield return null;}
        int slots=bag.items.Count;
        bool kept=bark && bag.Collect(bark);
        var mine=bag.items.LastOrDefault();
        Check(spilled && begun && kept && bag.items.Count==slots+1 && mine.definition.id=="mimic.bark",
            $"killed, what it had swallowed lies on the floor to be picked up ({held}); carved, it yields {(mine!=null?mine.itemName+" x"+mine.quantity+", "+mine.value+" gold each":"nothing")}");

        // --- Remembered -----------------------------------------------------------------------------------------------
        var m2=Mim(arena+new Vector3(6,0,2),"lab.mimic2");
        var m3=Mim(arena+new Vector3(-6,0,2),"lab.mimic3");
        for(int i=0;i<4;i++)yield return null;
        m2.lure.Restore(2);m3.lure.Restore(1);
        yield return null;yield return null;
        Check(!m2 && m3 && m3.Disguised && m3.Reveals==0,"a Mimic killed earlier in an expedition is gone when its room is built again; one that was only seen is back in its place, waiting");
        if(m3)Object.Destroy(m3.gameObject);
        rules.restAfter=rest0;
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }
}
