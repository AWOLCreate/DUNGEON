#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public sealed partial class DungeonParty
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void TestBoot()
    {
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-crewTest");
        if(i<0 || !live)return;
        Application.runInBackground=true;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=40;
        int delay=Array.IndexOf(args,"-crewLatency");
        if(delay>=0)PartyLink.simulatedHalfTrip=Mathf.Clamp(int.Parse(args[delay+1]),0,500)/2000f;
        Debug.Log("CREW added round trip ms="+(PartyLink.simulatedHalfTrip*2000));
        live.StartCoroutine(live.TimeoutTest());
        live.StartCoroutine(live.Rehearse(int.Parse(args[i+1]),int.Parse(args[i+2])));
    }
    internal static bool ForceThrone;
    IEnumerator TimeoutTest()
    {
        yield return new WaitForSecondsRealtime(140);
        Debug.LogError($"CREW timeout {status} {scene} epoch {epoch} freeze {frozen} id {own} {roster}");
        Application.Quit(2);
    }
    void LogState(string stage)
    {
        var w=KistaWorld.Live;
        int hash=0;
        if(w)foreach(var r in w.plan.rooms)hash=unchecked(hash*31+Mathf.RoundToInt(Vector3.Dot(r.center,new Vector3(31,17,13))*100));
        Debug.Log($"CREW {stage} {scene} count={FindObjectsByType<PlayerAttack>().Length} listeners={FindObjectsByType<AudioListener>().Count(a=>a.enabled)} id={own} tick={serial} seed={w?.plan.seed} rooms={w?.Rooms.Length} hash={hash} day={RunManager.Instance.currentDay} quota={RunManager.Instance.CurrentQuotaValue} items={local.GetComponent<Inventory>().items.Count} hp={local.GetComponent<Health>().CurrentHealth} echo={rtt:0}");
        StartCoroutine(CaptureView(stage));
    }
    IEnumerator CaptureView(string stage)
    {
        var cam=local.playerCamera;
        if((stage=="joined" || stage=="spar") && Host)
        {
            cam=new GameObject("Party review").AddComponent<Camera>();cam.enabled=false;
            cam.transform.position=local.transform.position+new Vector3(.7f,1.35f,3.6f);
            cam.transform.LookAt(local.transform.position+new Vector3(.7f,.88f,0));
            if(stage=="spar")
            {
                var center=KistaWorld.Live.Rooms[0].position+Vector3.up*.84f;
                cam.transform.position=center+new Vector3(2.7f,.62f,-1.7f);
                cam.transform.LookAt(center);
            }
        }
        if(!cam)yield break;
        var texture=RenderTexture.GetTemporary(760,480,24);
        var prev=cam.targetTexture;
        cam.targetTexture=texture;
        cam.Render();
        // Read back in the same frame. The host's "returned" stage starts a scene load straight after this,
        // and a frame later the temporary texture came back black (QA-006).
        if(cam)cam.targetTexture=prev;
        var old=RenderTexture.active;
        RenderTexture.active=texture;
        var snap=new Texture2D(760,480,TextureFormat.RGB24,false);
        snap.ReadPixels(new Rect(0,0,760,480),0,0);
        System.IO.File.WriteAllBytes(Application.dataPath+"/../crew-"+display+"-"+stage+".png",snap.EncodeToPNG());
        RenderTexture.active=old;
        Destroy(snap);
        if(cam && cam!=local.playerCamera)Destroy(cam.gameObject);
        RenderTexture.ReleaseTemporary(texture);
    }
    IEnumerator Rehearse(int index,int count)
    {
        display="P"+index;
        // Rehearsals never touch a real character.
        CharacterSkills.StorageKey="Dungeon.Character.Skills.Crew"+index;
        CharacterSkills.ResetCharacter();
        while(!local)yield return null;
        if(index!=0)
        {
            yield return new WaitForSecondsRealtime(2);
            Join();
            while(!ack || replicas.Count<count-1)yield return null;
            ready=true;
            LogState("joined");
            // Readiness: changing the preset after readying withdraws it here, and the host must see that before anyone leaves.
            {
                CharacterSkills.StorageKey="Dungeon.Character.Skills.Crew"+index;
                CharacterSkills.ResetCharacter();
                yield return new WaitForSecondsRealtime(1.2f);
                bool was=ready;
                var pack=local.GetComponent<Inventory>();
                int owned=pack.items.Count;
                CharacterSkills.ChoosePreset(StartingPreset.Mage,pack,out var chose);
                CharacterSkills.Learn("blink",out _);CharacterSkills.Equip(1,"blink",out _);
                CharacterSkills.Learn("phantom_step",out _);CharacterSkills.Equip(2,"phantom_step",out _);
                yield return new WaitForSecondsRealtime(1.2f);
                Debug.Log($"CREW guest starting gear: {chose} pack {owned} -> {pack.items.Count} items [{string.Join(", ",pack.items.Skip(owned).Select(i=>i.itemName+(i.equipped?" (worn)":"")))}] heard={LastHeardResult}");
                Debug.Log($"CREW guest readiness before={was} after changing preset={ready}");
                Debug.Log($"CREW guest muster menu: {string.Join(" | ",MusterRows().Select(r=>r.name+(r.host?" host":"")+" "+r.preset+" "+(r.ready?"ready":"waiting")+(r.you?" (you)":"")))} :: {DepartBlock()} :: guest may depart={DepartFromMuster()}");
                ready=true;
            }
            var cc=local.GetComponent<CharacterController>();
            var keys=local.GetComponent<StarterAssets.StarterAssetsInputs>();
            var combat=local.GetComponent<CombatController>();
            // Run along a line with nothing standing in it; camp furniture otherwise decides how far the run-up gets.
            foreach(float turn in new[]{180f,135,225,90,270,45,315,0})
            {
                var line=Quaternion.Euler(0,turn,0)*local.transform.forward;
                var foot=local.transform.position;
                if(Physics.CapsuleCast(foot+Vector3.up*.3f,foot+Vector3.up*1.6f,.3f,line,4.8f,~0,QueryTriggerInteraction.Ignore))continue;
                local.transform.Rotate(0,turn,0);
                Debug.Log("CREW guest run-up heading "+turn);
                break;
            }
            // Let both processes settle before the timed run-up, so the sprint is the same length every rehearsal.
            yield return new WaitForSecondsRealtime(1.5f);
            keys.MoveInput(Vector2.up);
            keys.SprintInput(true);
            var began=local.transform.position;
            yield return new WaitForSecondsRealtime(.77f);
            Debug.Log($"CREW guest sprinted {Vector3.Distance(began,local.transform.position):F2} m in 0.77 s, airborne={combat.Airborne}");
            Order("down");Order("up");
            yield return new WaitForSecondsRealtime(.34f);
            Debug.Log($"CREW predicted view id={own} authoritative move={combat.Attack?.clip} rushing={combat.Rushing}");
            keys.MoveInput(Vector2.zero);
            keys.SprintInput(false);
            // The rush carries the guest off the camp platform. The host puts the pawn back and the guest follows.
            float lowest=local.transform.position.y,fallUntil=Time.realtimeSinceStartup+7;
            yield return new WaitForSecondsRealtime(.6f);
            while(Time.realtimeSinceStartup<fallUntil && local.transform.position.y<-.5f)
            {
                lowest=Mathf.Min(lowest,local.transform.position.y);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.5f);
            Debug.Log($"CREW guest left the floor, lowest {lowest:F1}, now at {local.transform.position} grounded={local.GetComponent<CharacterController>().isGrounded}");
            local.transform.Rotate(0,180,0);
            // Footwork and commitment: ordered by the guest, decided by the host, read back from the snapshots.
            yield return new WaitForSecondsRealtime(.6f);
            var stood=local.transform.position;
            bool predicted=combat.PredictDodge(Vector2.left);
            if(predicted)Order("dodge",270);
            yield return new WaitForSecondsRealtime(.2f);
            var mid=combat.Phase;
            string stepPose=combat.ExtraPose;
            yield return new WaitForSecondsRealtime(.7f);
            Debug.Log($"CREW guest step predicted={predicted} phase={mid} pose={stepPose} moved={Vector3.Distance(stood,local.transform.position):F2} of {CombatTuning.Live.dodgeDistance} stamina={combat.Stamina:F0}");
            Order("down");
            yield return new WaitForSecondsRealtime(.7f);
            var gathering=combat.Phase;
            Order("feint");
            yield return new WaitForSecondsRealtime(.22f);
            Debug.Log($"CREW guest feint before={gathering} phase={combat.Phase} pose={combat.ExtraPose} strike={combat.Attack?.clip}");
            Order("up");
            yield return new WaitForSecondsRealtime(.8f);
            Order("down");
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log($"CREW guest charge phase={combat.Phase} move={combat.Attack?.clip} shown={combat.ChargeShown:F2}");
            Order("up");
            // Camp hub: the guest builds the same camp, and sees the sparring partner the host calls.
            int sparSeen=0;bool hubSeen=false;
            while(scene!=Dungeon || !ack || frozen || !local)
            {
                if(scene==Camp){hubSeen|=CampHub.Current;sparSeen=Mathf.Max(sparSeen,objects.Values.Count(x=>!string.IsNullOrEmpty(x.state.monster)));}
                yield return null;
            }
            Debug.Log($"CREW guest camp hub={hubSeen} partners seen={sparSeen}");
            cc=local.GetComponent<CharacterController>();
            LogState("entered");
            // Resurrection: the host strikes this player down and raises them. Controls must come back, and the fall is remembered.
            {
                var myLife=local.GetComponent<Health>();bool died=false;
                for(float until=Time.realtimeSinceStartup+14;Time.realtimeSinceStartup<until && !(died && !myLife.IsDead);){died|=myLife.IsDead;yield return null;}
                yield return new WaitForSecondsRealtime(.6f);
                Debug.Log($"CREW guest fell={died} standing={!myLife.IsDead} hp={myLife.CurrentHealth} controls={local.enabled && local.GetComponent<CharacterController>().enabled} fall remembered={RunManager.Instance.FellThisExpedition}");
            }
            // A guest's ability goes to the host as an order; the mana the host spends comes back in the snapshot.
            {
                CharacterSkills.StorageKey="Dungeon.Character.Skills.Crew"+index;
                CharacterSkills.ResetCharacter();
                CharacterSkills.ChoosePreset(StartingPreset.Mage,null,out _);
                var caster=local.GetComponent<AbilityCaster>();
                var mage=local.GetComponent<CombatController>();
                // Attributes live on the guest's machine and travel with its input; the host's pawn takes them up.
                CharacterSkills.AwardCampaign("crew",5,out _);
                var intellect=new int[CharacterStats.Count];intellect[(int)CharacterStats.Attribute.Intelligence]=5;
                CharacterSkills.Allocate(intellect,out _);
                for(float until=Time.realtimeSinceStartup+1.5f;Time.realtimeSinceStartup<until;)yield return null;
                Debug.Log($"CREW guest attributes INT+5 max mana {mage.MaxMana:0} (expected {AbilityLibrary.ManaMaximum+CharacterStats.ManaBonus(5):0})");
                float before=mage.Mana;
                bool asked=caster && caster.TryCast(0);
                float spentBy=Time.realtimeSinceStartup+3;
                while(mage.Mana>=before-1 && Time.realtimeSinceStartup<spentBy)yield return null;
                Debug.Log($"CREW guest cast asked={asked} said={caster?.LastResult} mana {before:0} -> {mage.Mana:0} of {mage.MaxMana:0}");
                // An order for an ability this player did not carry in: the host refuses and says so.
                {
                    yield return new WaitForSecondsRealtime(1.5f);
                    float had=mage.Mana;
                    Order("cast",AbilityCaster.IndexOf(AbilityLibrary.Get("fireball")));
                    for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && LastHeard!="Not in your loadout";)yield return null;
                    Debug.Log($"CREW guest forged cast heard={LastHeard} mana {had:0} -> {mage.Mana:0}");
                }
                // Blink was in the loadout carried in: the host moves this player and the player goes with it.
                {
                    yield return new WaitForSecondsRealtime(1);
                    // Try each heading until one has room; a wall ahead is a fair refusal, not a failure.
                    float went=0,after=0,had=mage.Mana;int tries=0;
                    for(int k=0;k<8 && went<1;k++)
                    {
                        tries++;
                        local.transform.rotation=Quaternion.Euler(0,k*45,0);
                        yield return new WaitForSecondsRealtime(.4f);
                        var blinkFrom=local.transform.position;had=mage.Mana;
                        Order("cast",AbilityCaster.IndexOf(AbilityLibrary.Get("blink")));
                        yield return new WaitForSecondsRealtime(1.6f);
                        went=Vector3.Distance(blinkFrom,local.transform.position);
                        yield return new WaitForSecondsRealtime(1);
                        after=Vector3.Distance(blinkFrom,local.transform.position);
                    }
                    Debug.Log($"CREW guest blink moved={went:F2} m, still there a second later={after:F2} m, mana {had:0} -> {mage.Mana:0}, headings tried={tries}, heard={LastHeardResult}");
                    yield return new WaitForSecondsRealtime(.5f);
                    var stepFrom=local.transform.position;had=mage.Mana;
                    local.transform.rotation=Quaternion.Euler(0,local.transform.eulerAngles.y+180,0);
                    yield return new WaitForSecondsRealtime(.4f);
                    Order("cast",AbilityCaster.IndexOf(AbilityLibrary.Get("phantom_step")));
                    yield return new WaitForSecondsRealtime(1.2f);
                    float stepWent=Vector3.Distance(stepFrom,local.transform.position);
                    var way=local.transform.position-stepFrom;way.y=0;
                    yield return new WaitForSecondsRealtime(1);
                    Debug.Log($"CREW guest phantom step moved={stepWent:F2} m, a second later={Vector3.Distance(stepFrom,local.transform.position):F2} m, along the guest's facing={(stepWent>.3f?Vector3.Dot(way.normalized,local.transform.forward):0):F2}, mana {had:0} -> {mage.Mana:0}");
                }
                CharacterSkills.ResetCharacter();
            }
            float nextPunch=0,nextFinish=0;
            int seenHP=-1;
            while(!KistaWorld.Live || KistaWorld.Live.plan.day<2 || frozen)
            {
                var foe=objects.Values.FirstOrDefault(x=>x.motion!=null && x.obj && Vector3.Distance(x.obj.transform.position,local.transform.position)<3);
                if(foe!=null && seenHP!=foe.state.hp)
                {
                    seenHP=foe.state.hp;
                    Debug.Log($"CREW replica hp={seenHP} posture={foe.state.posture}");
                }
                // The finishing strike is only ever asked for; the host decides whether anything can be finished.
                if(foe!=null && Time.unscaledTime>nextFinish){nextFinish=Time.unscaledTime+.15f;Order("finish");}
                // A staggered creature is left alone so the hands are free for the finishing strike.
                if(foe!=null && own==1 && Now>nextPunch && foe.state.state!="Stagger" && Vector3.Distance(foe.obj.transform.position,local.transform.position)<2)
                {
                    var toward=Vector3.ProjectOnPlane(foe.obj.transform.position-local.transform.position,Vector3.up);
                    local.transform.rotation=Quaternion.LookRotation(toward);
                    if(toward.magnitude>.78f)cc.Move(toward.normalized*.1f);
                    Order("down");Order("up");nextPunch=Now+.26f;
                }
                yield return null;
            }
            LogState("grew");
            while(KistaWorld.Live && !KistaWorld.Live.plan.awake && !KistaWorld.Live.plan.defeated)yield return null;
            if(KistaWorld.Live)LogState("challenge");
            int guestBlades=0;bool barsSeen=false;
            int stageSeen=0;bool hudSeen=false,glowSeen=false,armoredSeen=false;string hints="";
            string attempted=null;
            while(KistaWorld.Live && !KistaWorld.Live.plan.defeated)
            {
                int seen=RoyalHazard.Live.Count(h=>h is FallenBlade);
                if(!barsSeen && KistaWorld.Live.SealBars>0){barsSeen=true;Debug.Log("CREW guest sees bars="+KistaWorld.Live.SealBars+" king="+(KistaWorld.Live.King!=null));}
                if(seen>guestBlades){guestBlades=seen;Debug.Log("CREW guest sees blades="+seen+" replayed="+RoyalHazard.Replayed);}
                var boss=objects.Values.FirstOrDefault(x=>x.state.monster=="@king")?.state;
                {
                    var view=GuestBoss();
                    hudSeen|=view.shown && KistaWorld.Live.BannerShown;stageSeen=Mathf.Max(stageSeen,view.stage);glowSeen|=GuestGlow;armoredSeen|=view.armored;
                    if(!string.IsNullOrEmpty(view.hint) && !hints.Contains(view.hint.Split(' ')[0]))hints+=view.hint.Split(' ')[0]+" ";
                }
                if(own==1 && boss!=null)
                {
                    var delta=Vector3.ProjectOnPlane(boss.pos-local.transform.position,Vector3.up);
                    if(delta.sqrMagnitude>.01f)local.transform.rotation=Quaternion.LookRotation(delta);
                    if(delta.magnitude>2.42f && delta.magnitude<3.4f)
                        cc.Move(delta.normalized*Mathf.Min(delta.magnitude-2.42f,Time.deltaTime*3));
                    var book=SovereignMoves.Live;
                    float length=book==null?0:book.Clip(boss.clip)?.length??0;
                    if(boss.clip!=attempted)attempted=null;
                    // React to the received animation, not the server clock or its hit events.
                    if(length>0 && attempted==null && boss.progress*length>=book.Clip(boss.clip).startup-.02f-rtt*.001f)
                    {
                        testGuardUntil=Now+.34f;attempted=boss.clip;
                        Debug.Log($"CREW requested parry {attempted} progress={boss.progress} echo={rtt}");
                    }
                }
                yield return null;
            }
            Debug.Log($"CREW observed parries={parried}");
            Debug.Log($"CREW guest boss banner={hudSeen} stage={stageSeen} glow={glowSeen} armored={armoredSeen} hints={hints}");
            yield return new WaitForSecondsRealtime(2.55f);
            Debug.Log("CREW synced royal drops="+objects.Values.Count(x=>x.obj && x.obj.TryGetComponent<LootItem>(out var loot) && loot.definition && loot.definition.id.StartsWith("kista.")));
            bool requested=false;
            while(scene==Dungeon && local)
            {
                var gem=objects.Values.FirstOrDefault(x=>x.state.item?.key=="RoyalHeart")?.state;
                if(!requested && gem!=null && (gem.pos-local.transform.position).sqrMagnitude<5)
                {
                    requested=Order("take",gem.id);
                    Debug.Log($"CREW request heart={gem.id} queued={requested}");
                }
                yield return null;
            }
            while(scene!=Camp || !ack || frozen || !local)yield return null;
            LogState("returned");
            while(scene!=Guild || !ack || frozen || !local)yield return null;
            LogState("guild");
            int earnedAtGuild=CharacterSkills.EarnedPoints;
            // Buying gear as a guest: first with too little gold, then with the gold the host hands over.
            {
                var purse=local.GetComponent<Inventory>();
                var torch=GearShop.Stock.First(d=>d.category==ItemKind.Light);
                int price=GearShop.Price(torch),had=purse.items.Where(i=>i.definition==torch).Sum(i=>i.quantity);
                for(float until=Time.realtimeSinceStartup+6;Time.realtimeSinceStartup<until && purse.gold<price;)yield return null;
                bool asked=GearShop.Buy(purse,torch,out var told);
                for(float until=Time.realtimeSinceStartup+4;Time.realtimeSinceStartup<until && !LastHeard.StartsWith("Bought");)yield return null;
                yield return new WaitForSecondsRealtime(.5f);
                Debug.Log($"CREW guest buy {torch.displayName} price={price} asked={asked} told={told} heard={LastHeard} have {had} -> {purse.items.Where(i=>i.definition==torch).Sum(i=>i.quantity)} gold={purse.gold}");
                // Learning costs the gold the host holds; the ability arrives with the receipt.
                {
                    var nova=AbilityLibrary.Get("frost_nova");int gold=purse.gold;
                    bool asked2=CharacterSkills.Purchase(nova.id,purse,out var told2);
                    bool atOnce=CharacterSkills.Knows(nova.id);
                    for(float until=Time.realtimeSinceStartup+4;Time.realtimeSinceStartup<until && !CharacterSkills.Knows(nova.id);)yield return null;
                    yield return new WaitForSecondsRealtime(.6f);
                    Debug.Log($"CREW guest learn {nova.displayName} price={nova.price} asked={asked2} known at once={atOnce} known after receipt={CharacterSkills.Knows(nova.id)} gold {gold} -> {purse.gold} said={LastHeardResult}");
                    int shard=purse.items.FindIndex(SkillShards.IsShard);int shards=purse.items.Count(SkillShards.IsShard);
                    bool asked3=shard>=0 && SkillShards.Redeem(purse,shard,out _);
                    for(float until=Time.realtimeSinceStartup+4;Time.realtimeSinceStartup<until && !CharacterSkills.Knows("fireball");)yield return null;
                    yield return new WaitForSecondsRealtime(.6f);
                    Debug.Log($"CREW guest redeem asked={asked3} knows fireball={CharacterSkills.Knows("fireball")} shards {shards} -> {purse.items.Count(SkillShards.IsShard)} said={LastHeardResult}");
                    CharacterSkills.AwardCampaign("crew-respec",2,out _);
                    var two=new int[CharacterStats.Count];two[0]=2;CharacterSkills.Allocate(two,out _);
                    gold=purse.gold;int unspent=CharacterProgress.Unspent;
                    bool asked4=CharacterSkills.Respec(purse,out _);
                    for(float until=Time.realtimeSinceStartup+4;Time.realtimeSinceStartup<until && CharacterProgress.Unspent==unspent;)yield return null;
                    yield return new WaitForSecondsRealtime(.6f);
                    Debug.Log($"CREW guest respec asked={asked4} unspent {unspent} -> {CharacterProgress.Unspent} gold {gold} -> {purse.gold} (price {CharacterProgress.RespecPrice})");
                    CharacterSkills.ResetCharacter();
                }
            }
            while(RunManager.Instance.CurrentQuotaValue==0)yield return null;
            LogState("sale");
            {
                int had=earnedAtGuild;
                for(float until=Time.realtimeSinceStartup+5;Time.realtimeSinceStartup<until && CharacterSkills.EarnedPoints==had;)yield return null;
                int once=CharacterSkills.EarnedPoints;
                yield return new WaitForSecondsRealtime(1);
                Debug.Log($"CREW guest campaign earned {had}->{once} then {CharacterSkills.EarnedPoints} notice={RewardNotice}");
            }
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
            yield break;
        }
        ForceThrone=true;
        StartHost();ready=true;
        while(peers.Count!=count-1 || !CanDepart())yield return null;
        LogState("joined");
        foreach(var link in peers)
        {
            var pawn=link.pawn;
            pawn.fight.Started+=attack=>Debug.Log($"CREW server opener id={pawn.slot} move={attack.clip} speed={pawn.velocity.magnitude} context={attack.context} airborne={pawn.fight.Airborne} floor={pawn.grounded}");
        }
        float watchUntil=Time.realtimeSinceStartup+19;
        int withdrawals=0;string musterThen="";bool guestWas=true,blockedThen=false;
        var walker=peers.First(p=>p.id==1).pawn;
        int level=0;
        bool held=false,stepping=false,withdrawn=false;
        var from=walker.transform.position;
        float stepped=0;
        while(Time.realtimeSinceStartup<watchUntil)
        {
            level=Mathf.Max(level,walker.fight.ChargeLevel);
            held|=walker.fight.Phase==CombatPhase.Charging;
            withdrawn|=walker.fight.Phase==CombatPhase.Feint;
            if(walker.fight.Phase==CombatPhase.Dodge && !stepping){stepping=true;from=walker.transform.position;}
            if(stepping && walker.fight.Phase==CombatPhase.Dodge)stepped=Vector3.Distance(from,walker.transform.position);
            {
                bool guestReady=peers.First(p=>p.id==1).ready;
                if(guestWas && !guestReady){withdrawals++;blockedThen=!CanDepart();musterThen=string.Join(" | ",MusterRows().Select(r=>r.name+(r.host?" host":"")+" "+r.preset+" "+(r.ready?"ready":"waiting")))+" :: "+DepartBlock();}
                guestWas=guestReady;
            }
            yield return null;
        }
        Debug.Log($"CREW server footwork id=1 steps={walker.fight.Dodges} moved={stepped:F2} feints={walker.fight.Feints} sawFeint={withdrawn} charging={held} level={level} stamina={walker.fight.Stamina:F0}");
        Debug.Log($"CREW host muster menu when the guest withdrew: {musterThen}  ||  now: {string.Join(" | ",MusterRows().Select(r=>r.name+" "+r.preset+" "+(r.ready?"ready":"waiting")))} :: block=\"{DepartBlock()}\"");
        Debug.Log($"CREW host readiness: guest withdrew {withdrawals} time(s), departure blocked meanwhile={blockedThen}, guest ready now={guestWas}, can depart={CanDepart()}");
        foreach(var p in peers)Debug.Log($"CREW traveller {p.id} pos={p.pawn.transform.position} attack={p.pawn.fight.Sequence} camera={p.pawn.GetComponentInChildren<Camera>()!=null}");
        // Camp hub: the host rings the sparring bell, lets the guest see the partner, and ends the bout.
        {
            var hub=CampHub.Current;
            bool rang=hub && hub.Ring();
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log($"CREW camp hub={hub!=null} stations={(hub?hub.Stations.Count:0)} bout={rang} partners={(hub?hub.Pack.Count:0)} roster={RosterText.Replace("\n"," | ")}");
            if(hub && hub.BoutActive)hub.Ring();
            yield return new WaitForSecondsRealtime(.5f);
        }
        ExpeditionTable.Current.Open();
        yield return null;
        ExpeditionTable.Current.Confirm();
        while(scene!=Dungeon || !local || frozen || !KistaWorld.Live)yield return null;
        yield return new WaitForSecondsRealtime(2);
        LogState("entered");
        // Resurrection across the party: the guest's body falls and the host raises it.
        {
            var fallen=peers.First(p=>p.id==1).pawn;
            CharacterSkills.Learn("resurrection",out _);
            var mine=local.GetComponent<AbilityCaster>();
            fallen.life.TakeDamage(999999);
            yield return new WaitForSecondsRealtime(1.5f);
            var legs=local.GetComponent<CharacterController>();var back=local.transform.position;
            legs.enabled=false;local.transform.position=fallen.transform.position+Vector3.right*1.2f;legs.enabled=true;
            yield return null;
            bool wasDead=fallen.life.IsDead;
            bool began=mine.CastFor(AbilityLibrary.Get("resurrection"));
            for(float until=Time.realtimeSinceStartup+6;Time.realtimeSinceStartup<until && fallen.life.IsDead;)yield return null;
            Debug.Log($"CREW resurrection fallen={wasDead} began={began} raised={!fallen.life.IsDead} hp={fallen.life.CurrentHealth}/{fallen.life.maxHealth} result={mine.LastResult}");
            yield return new WaitForSecondsRealtime(1.2f);
            fallen.life.RestoreFullHealth();local.GetComponent<CombatController>().RefillReserves();
            legs.enabled=false;local.transform.position=back;legs.enabled=true;
            yield return new WaitForSecondsRealtime(.5f);
            // The guest now tries its own abilities where it stands; it is not moved until it has finished.
            for(float until=Time.realtimeSinceStartup+45;Time.realtimeSinceStartup<until && rehearsalCasts<3;)yield return null;
            yield return new WaitForSecondsRealtime(3);
        }
        var run=RunManager.Instance;
        var at=KistaWorld.Live.Rooms[0].position;
        var specimen=Instantiate(KistaWorld.Live.biomeResidents[0].prefab,at,Quaternion.identity).GetComponent<MonsterBrain>();
        var guest=peers.First(p=>p.id==1).pawn;
        var fighter=local.GetComponent<CombatController>();
        void Stage(CharacterController c,float side)
        {
            c.enabled=false;
            c.transform.SetPositionAndRotation(at+new Vector3(side,.10f,-.72f),Quaternion.LookRotation(new Vector3(-side,0,.72f)));
            c.enabled=true;
        }
        Stage(local.GetComponent<CharacterController>(),-.38f);Stage(guest.motor,.24f);guest.teleport++;
        fighter.Hit+=(hp,dmg)=>Debug.Log("CREW host confirmed "+dmg);
        guest.fight.Hit+=(hp,dmg)=>Debug.Log("CREW guest confirmed "+dmg);
        specimen.Life.Impact+=hit=>Debug.Log($"CREW contact from={hit.source.name} hp={specimen.Life.CurrentHealth} posture={specimen.posture.Value}");
        yield return new WaitForSecondsRealtime(.42f);
        LogState("spar");
        // Nearly dead and one touch from breaking: the host's next hit opens it, and only the guest's order may end it.
        int refused=guest.fight.Executions;
        specimen.Life.ConfigureState(specimen.Life.maxHealth,Mathf.FloorToInt(specimen.Life.maxHealth*CombatTuning.Live.executeHealth)+30,false);
        specimen.posture.Add(specimen.posture.maximum-specimen.posture.Value-1,specimen.transform.position);
        for(int i=0;i<16 && !specimen.Life.IsDead;i++)
        {
            if(specimen.posture.Broken)
            {
                // Far more health than any ordinary blow removes, and still under the finishing share: only a finishing strike can end it here.
                specimen.Life.ConfigureState(50000,10000,false);
                // The rig stands the staggered specimen where a fist finisher is on offer to the guest (a 0.45 m gap, straight ahead).
                // The guest's own position is the guest's to decide, so it is the host's creature that is placed. The strike still has to reach.
                var ahead=Vector3.ProjectOnPlane(guest.transform.forward,Vector3.up).normalized;
                var perch=guest.transform.position+ahead*(specimen.Size+.45f);
                perch.y=specimen.transform.position.y;
                if(specimen.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var legs) && legs.enabled && legs.isOnNavMesh)legs.Warp(perch);
                else specimen.transform.position=perch;
                specimen.transform.rotation=Quaternion.LookRotation(-ahead);
                Physics.SyncTransforms();
                float wait=Time.unscaledTime+5;
                bool claimed=false,told=false;
                while(Time.unscaledTime<wait && !specimen.Life.IsDead && specimen.posture.Broken)
                {
                    claimed|=guest.fight.Victim==specimen;
                    if(!told && Time.unscaledTime>wait-4)
                    {
                        told=true;
                        var gap=Vector3.ProjectOnPlane(specimen.transform.position-guest.transform.position,Vector3.up);
                        Debug.Log($"CREW finish state can={guest.fight.CanExecute} offered={guest.fight.Finishable()==specimen} mine={specimen.Finishable(guest.fight)} gap={gap.magnitude-specimen.Size:F2} of {guest.fight.ExecuteReach:F2} angle={Vector3.Angle(guest.transform.forward,gap):F0} stamina={guest.fight.Stamina:F0} busy={guest.fight.Attack?.clip} phase={guest.fight.Phase} dy={specimen.transform.position.y-guest.transform.position.y:F2}");
                    }
                    yield return null;
                }
                Debug.Log($"CREW finish claimed={claimed} dead={specimen.Life.IsDead} hp={specimen.Life.CurrentHealth} guest executions={guest.fight.Executions-refused} move={guest.fight.Attack?.clip} reason={guest.fight.Contact.Reason} host executions={fighter.Executions}");
                if(!specimen.Life.IsDead)specimen.Life.ConfigureState(specimen.Life.maxHealth,1,false);
                continue;
            }
            if(i%3==0)Debug.Log($"CREW distance={Vector3.Distance(guest.transform.position,specimen.transform.position)} angle={guest.yaw} pitch={guest.pitch} guest result={guest.fight.Contact.Reason} hp={guest.life.CurrentHealth}");
            var delta=Vector3.ProjectOnPlane(specimen.transform.position-local.transform.position,Vector3.up);
            if(delta.sqrMagnitude>.01f)local.transform.rotation=Quaternion.LookRotation(delta);
            if(delta.magnitude>.79f)local.GetComponent<CharacterController>().Move(delta.normalized*.14f);
            fighter.Request(false);
            yield return new WaitForSecondsRealtime(.26f);
        }
        Debug.Log($"CREW spar hp={specimen.Life.CurrentHealth} posture={specimen.posture.Value} guest sequence={guest.fight.Sequence}");
        if(specimen.Life.IsDead)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            var corpse=specimen.GetComponent<Carvable>();
            Debug.Log($"CREW carve first={corpse.Begin(local)} second={corpse.Begin(guest.GetComponent<PlayerAttack>())}");
            yield return new WaitForSecondsRealtime(3);
            Debug.Log("CREW harvested="+!specimen);
        }
        var zone=FindAnyObjectByType<CaravanZone>().GetComponent<Collider>().bounds.center;
        void Gather()
        {
            foreach(var a in FindObjectsByType<PlayerAttack>())
            {
                var c=a.GetComponent<CharacterController>();
                c.enabled=false;a.transform.position=zone;
                c.enabled=true;
                if(a.TryGetComponent<NetworkTraveller>(out var n))n.teleport++;
            }
            Physics.SyncTransforms();
        }
        Gather();
        yield return new WaitForSecondsRealtime(.5f);
        run.SelectCaravanDecision(CaravanDecisionAction.StayOvernight);
        if(!run.ExecuteSelectedCaravanDecision(out var issue))Debug.LogError("CREW "+issue);
        yield return new WaitForSecondsRealtime(3);
        LogState("grew");
        var world=KistaWorld.Live;
        var king=world.King;
        if(king)
        {
            var hall=world.Rooms[world.plan.boss];
            var c=guest.motor;
            c.enabled=false;
            guest.transform.SetPositionAndRotation(hall.TransformPoint(0,.18f,8),Quaternion.LookRotation(hall.forward));
            c.enabled=true;
            guest.teleport++;
            yield return new WaitForSecondsRealtime(.45f);
            king.Invite(guest.GetComponent<PlayerAttack>());
            LogState("challenge");
            float stop=Time.time+13;
            string phase="";
            while(Time.time<stop)
            {
                if(king.Phase!=phase)
                {
                    phase=king.Phase;
                    Debug.Log($"CREW boss phase {phase} distance={Vector3.Distance(guest.transform.position,king.transform.position)} hp={guest.life.CurrentHealth}");
                }
                yield return null;
            }
            Debug.Log($"CREW seal sealed={king.Sealed} bars={king.Veils} guestBound={king.Bound(guest.life)} hostBound={king.Bound(local.GetComponent<Health>())}");
            Debug.Log($"CREW boss active={world.plan.awake} guest parries={guest.fight.Deflections} posture={king.posture.Value}");
            // Phase II for everyone: wound him past the threshold and let the awakening run, so the guest sees the banner change and the light.
            king.Life.TakeDamage(Mathf.Max(0,king.Life.CurrentHealth-Mathf.FloorToInt(king.Life.maxHealth*.45f)));
            for(float until=Time.time+14;Time.time<until && (king.Stage<2 || king.Awakening);)yield return null;
            yield return new WaitForSecondsRealtime(1);
            Debug.Log($"CREW awakened stage={king.Stage} unbound={king.Unbound} banner={world.BannerShown}");
            // Phase II hazards are drawn on guests: the host casts Blades of the Fallen and Thronebreaker's mark.
            king.Unleash("Blades");
            yield return new WaitForSecondsRealtime(2.2f);
            Debug.Log("CREW host blades="+RoyalHazard.Live.Count(h=>h is FallenBlade));
            yield return new WaitForSecondsRealtime(3.5f);
            king.Life.TakeDamage(2000);
            yield return new WaitForSecondsRealtime(3.4f);
            Debug.Log($"CREW seal after sealed={king.Sealed} bars={king.Veils}");
            Debug.Log("CREW royal drops="+FindObjectsByType<LootItem>().Count(x=>x.definition && x.definition.id.StartsWith("kista.")));
        }
        var reward=FindObjectsByType<LootItem>().OrderByDescending(l=>l.value).First();
        var bag=local.GetComponent<Inventory>();
        bool first=bag.Collect(reward),second=peers[0].pawn.bag.Collect(reward);
        Debug.Log($"CREW same frame claim {first} then {second}");
        // Put one real reward at eye level for all clients to claim from the same snapshot.
        var heart=FindObjectsByType<LootItem>().First(x=>x.definition && x.definition.id=="kista.Heart");
        var stand=world.Rooms[world.plan.boss].TransformPoint(0,.1f,6);
        foreach(var peer in peers)
        {
            var pawn=peer.pawn;
            pawn.motor.enabled=false;
            pawn.transform.SetPositionAndRotation(stand,Quaternion.identity);
            pawn.motor.enabled=true;
            pawn.teleport++;
        }
        if(heart.TryGetComponent<Rigidbody>(out var body))body.isKinematic=true;
        heart.transform.rotation=Quaternion.identity;
        heart.transform.position=stand+Vector3.up*eyeHeight+Vector3.forward*1.2f
            -heart.transform.TransformVector(heart.GetComponent<BoxCollider>().center);
        Physics.SyncTransforms();
        yield return new WaitForSecondsRealtime(2);
        Debug.Log("CREW network heart owners="+peers.Count(p=>p.pawn.bag.items.Any(x=>x.definition && x.definition.id=="kista.Heart")));
        Gather();
        yield return new WaitForSecondsRealtime(.5f);
        run.SelectCaravanDecision(CaravanDecisionAction.ReturnToCamp);
        if(!run.ExecuteSelectedCaravanDecision(out issue))Debug.LogError("CREW "+issue);
        while(scene!=Camp || !local || frozen)yield return null;
        yield return new WaitForSecondsRealtime(2);
        LogState("returned");
        run.GoToGuild();
        while(scene!=Guild || !local || frozen)yield return null;
        yield return new WaitForSecondsRealtime(2);
        LogState("guild");
        foreach(var q in peers){q.pawn.bag.AddGold(1000);q.pawn.bag.AddItem(SkillShards.For("fireball").Create());}
        yield return new WaitForSecondsRealtime(12);
        var tray=FindAnyObjectByType<SellZone>().GetComponent<Collider>().bounds.center;
        bag=local.GetComponent<Inventory>();
        var motor=local.GetComponent<CharacterController>();
        motor.enabled=false;local.transform.position=tray-Vector3.forward*1.4f-Vector3.up*.47f;motor.enabled=true;
        Physics.SyncTransforms();
        Debug.Log("CREW drop "+bag.Drop(0,1,tray+Vector3.up*.34f));
        yield return new WaitForSecondsRealtime(1);
        Debug.Log("CREW sell "+FindAnyObjectByType<SellButton>().Press(bag));
        LogState("sale");
        // The campaign ends the ordinary way, at the guild door. Each machine rewards its own character once.
        {
            int had=CharacterSkills.EarnedPoints;
            run.ResolveCycleAtGuildExit();
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log($"CREW campaign success={run.LastCycleSucceeded} quota={run.CurrentQuotaValue}/{run.quotaTarget} host earned {had}->{CharacterSkills.EarnedPoints} token={(run.RewardToken.Length>0)}");
        }
        foreach(var stream in peers)Debug.Log($"CREW sent={stream.Bytes} clock={Now} ticks={serial}");
        yield return new WaitForSecondsRealtime(4);
        Debug.Log("CREW left="+peers.Count);
        Application.Quit();
    }
}
#endif
