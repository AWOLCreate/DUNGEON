using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Casts the four equipped abilities of the local player and draws their HUD.
// Abilities resolve where the game is authoritative: solo or host. A guest's cast is an order the host carries out
// with that guest's pawn, which also carries an AbilityCaster (with no keys and no HUD).
[DefaultExecutionOrder(-140)]
public sealed partial class AbilityCaster : MonoBehaviour
{
    // Tests cast in the combat lab; in the game abilities work only in the dungeon.
    public static bool AnyScene;
    // Every sound an ability asks for, as decided by the game rules (the mixer may still drop a voice).
    public static event System.Action<string> Cued;
    void Cue(string key,Vector3 at,Bus bus,float gain){Cued?.Invoke(key);AudioCuePlayer.Play(key,at,bus,gain);}
    CombatController combat;
    Health health;
    Inventory bag;
    CharacterController body;
    NetworkTraveller pawn;
    CharacterStats stats;
    Transform hand;
    readonly Dictionary<string,float> readyAt=new();
    readonly Dictionary<MonsterBrain,float> wellHurt=new();
    Health pendingTarget;
    float dashLeft;
    Vector3 dash;
    
    // The last answer the caster gave, in words. For the spell menu, the host's word to a guest, trials and development
    // diagnostics: it is never drawn over the fight.
    public string LastResult {get;private set;}

    void Awake()
    {
        combat=GetComponent<CombatController>();
        health=GetComponent<Health>();
        bag=GetComponent<Inventory>();
        body=GetComponent<CharacterController>();
        pawn=GetComponent<NetworkTraveller>();
        stats=GetComponent<CharacterStats>();
        var visual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        if(visual && visual.TryGetComponent<Animator>(out var a) && a.isHuman)hand=a.GetBoneTransform(HumanBodyBones.RightHand);
    }
    Camera Eye=>pawn?null:Camera.main;
    Vector3 Chest=>transform.position+Vector3.up*1.35f;
    Vector3 Look=>pawn?Quaternion.Euler(pawn.pitch,pawn.yaw,0)*Vector3.forward:Eye?Eye.transform.forward:transform.forward;
    Vector3 Flat(Vector3 v){v.y=0;return v.sqrMagnitude<.0001f?transform.forward:v.normalized;}
    public void ResetCooldowns(){readyAt.Clear();waitOf.Clear();}
    public float Cooldown(AbilityDefinition a)=>a!=null && readyAt.TryGetValue(a.id,out var t)?Mathf.Max(0,t-Time.time):0;
    // No words over the fight: a refusal is a short sound (never a burst of them) and a flash on the slot that asked.
    void Tell(string text,bool denied=true,int slot=-1)
    {
        LastResult=text;
        // The dead are not told no: a cast cut short by death ends without the refusal sound.
        if(!denied || quiet || health && health.IsDead)return;
        if(slot>=0 && slot<deniedAt.Length)deniedAt[slot]=Time.unscaledTime;
        if(Time.unscaledTime<nextDeny)return;
        nextDeny=Time.unscaledTime+CastTuning.Live.denySoundEvery;
        AudioCuePlayer.UI("Denied");
    }
    // Word from the host about an order this guest sent.
    public void Report(string text,bool denied=true)=>Tell(text,denied);
    // What the last effect came to ("Missed", "Recalled", the ability's name). Kept for trials and the dev trace; it is
    // not put on screen (section 18: no floating combat text).
    public string Outcome {get;private set;}="";
    internal static int IndexOf(AbilityDefinition a)
    {
        var all=AbilityLibrary.All;
        for(int i=0;i<all.Count;i++)if(all[i]==a)return i;
        return -1;
    }

    // The first reason this ability cannot be cast now, or null. Hands, grip and conduit are asked of the casting
    // context (equipment's answer), never read from the gear slots here.
    public string Unusable(AbilityDefinition a)
    {
        if(a==null)return "Empty slot";
        if(a.unavailable!=null)return "Not available yet";
        if(a.resource==AbilityResource.Mana && StatusBearer.Silenced(this))return "Silenced";
        if(!pawn && !CharacterSkills.Knows(a.id))return "Not learned";
        if(!AnyScene && !CampHub.Sparring && SceneManager.GetActiveScene().name!="DungeonScene")return "Abilities are for the dungeon";
        var context=CastingContext.For(combat,a);
        if(!context.valid)return context.reason??"The hands do not fit this";
        float have=a.resource==AbilityResource.Mana?combat.Mana:combat.Stamina;
        if(have<Cost(a))return a.resource==AbilityResource.Mana?"Not enough mana":"Not enough stamina";
        if(Cooldown(a)>0)return "Recovering";
        return null;
    }


    internal Vector3 HandPoint
    {
        get
        {
            var eye=Eye;
            // Through the player's own eyes it leaves the hand they see.
            if(FirstPersonViewModel.Of(this) is FirstPersonViewModel own && own.Casting(out var seen))return seen;
            if(hand && eye && (hand.position-eye.transform.position).sqrMagnitude<1.44f)return hand.position+Look*.15f;
            // Seen through the caster's own eyes, the bolt leaves from just below the view.
            if(eye && (eye.transform.position-Chest).sqrMagnitude<1.44f)return eye.transform.position+eye.transform.forward*.5f+eye.transform.right*.18f-eye.transform.up*.16f;
            // Seen from behind the shoulder, it leaves the caster and not the camera.
            return hand?hand.position+transform.forward*.15f:Chest+transform.forward*.5f;
        }
    }
    // Where a missile leaves from: the casting hand, unless something solid stands between the eye and the hand (the
    // caster is pressed to a wall and the hand is in it or past it); then from just in front of the eye.
    Vector3 Muzzle()
    {
        var eye=Eye?Eye.transform.position:Chest;
        var at=HandPoint;
        return Clear(eye,at)?at:eye+Look*.3f;
    }
    // A missile spell, delivered the way the hands deliver it. What is aimed at is what the eye's line meets; the path
    // from the hand is checked against it, so nothing starts inside a wall, beyond one, or into a corner the eye clears.
    void Loose(AbilityDefinition a)
    {
        var eye=Eye?Eye.transform.position:Chest;
        var from=Muzzle();
        float reach=a.range*live.Range;
        bool aimed=Aim(reach,out var hit);
        var aimAt=aimed?hit.point:eye+Look*reach;
        var struck=aimed?hit.collider.GetComponentInParent<MonsterBrain>():null;
        switch(live.manifestation)
        {
            case Manifestation.Beam:
                // At once, along the aim; it ends where the aim ends.
                SpellEffect.Arc(a,new List<Vector3>{from,aimAt});
                if(aimed)ProjectileImpact(a,live,hit.point,hit.normal,struck,Look);
                else Cue(a.impactCue,aimAt,Bus.Attacks,.3f);
                return;
            case Manifestation.Area:
            {
                // Set down on the ground aimed at, with no flight.
                if(!GroundPoint(a,out var ground)){Fail("No ground there");return;}
                Blast(a,ground,Vector3.up,Mathf.Max(a.radius,1.5f)*live.Radius);
                return;
            }
            case Manifestation.Melee:
                // Let go at arm's length: a short burst in front of the fist.
            {
                // A wall nearer than arm's length: it bursts on this side of the wall, not beyond it.
                var ahead=Flat(Look);float arm=1.3f;
                if(Physics.Raycast(Chest,ahead,out var stop,arm+.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !Mine(stop.collider) && !stop.collider.GetComponentInParent<MonsterBrain>())arm=Mathf.Max(.2f,stop.distance-.25f);
                Blast(a,Chest+ahead*arm,-ahead,Mathf.Max(a.radius*.6f,1.3f)*live.Radius);
                return;
            }
            case Manifestation.Sustained:
            {
                // Set down as a standing patch: no burst, it burns what stays in it, a third of the spell each second.
                if(!GroundPoint(a,out var ground)){Fail("No ground there");return;}
                float wide=Mathf.Max(a.radius,1.5f)*live.Radius;
                LastBurst=(ground,wide);
                SpellVisual.Wave(ground+Vector3.up*.03f,a.tint,wide,.5f);
                Cue(a.impactCue,ground,Bus.Attacks,.45f);
                if(a.id=="fireball" || a.id=="meteor")StatusZone.Kindle(ground,wide,transform);
                StartCoroutine(Linger(a,live,ground+Vector3.up*.25f,wide,live.linger>0?live.linger:Mathf.Max(3,Lasting(a))));
                return;
            }
            case Manifestation.Self:
                Blast(a,transform.position+Vector3.up*.4f,Vector3.up,Mathf.Max(a.radius,2)*live.Radius);
                return;
        }
        // A wall or a body nearer than the hand: it bursts there at once.
        if(aimed && Vector3.Dot(hit.point-from,Look)<.3f){ProjectileImpact(a,live,hit.point,hit.normal,struck,Look);return;}
        var dir=aimAt-from;
        if(dir.sqrMagnitude<.01f)dir=Look;
        // Something solid in the hand's way that is not in the eye's way: it leaves along the eye's line instead.
        if(!Clear(from,from+dir.normalized*Mathf.Min(1.5f,dir.magnitude)))
        {
            from=eye+Look*.35f;
            dir=aimAt-from;
            if(dir.sqrMagnitude<.01f)dir=Look;
        }
        SpellEffect.Projectile(this,a,from,dir);
    }
    bool Mine(Collider c)=>c.transform.IsChildOf(transform);
    // Nearest solid thing along the view, ignoring the caster.
    bool Aim(float range,out RaycastHit hit)
    {
        hit=default;
        var eye=Eye;
        var from=eye?eye.transform.position:Chest;
        var all=Physics.RaycastAll(from,Look,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float best=float.MaxValue;bool found=false;
        foreach(var h in all)
        {
            // From behind the shoulder the view starts behind the caster: nothing back there is what is being aimed at.
            if(Mine(h.collider) || Vector3.Dot(h.point-Chest,Look)<0)continue;
            if(h.distance<best){best=h.distance;hit=h;found=true;}
        }
        return found;
    }
    // Line of sight that creatures and players do not block; walls, floors and doors do.
    public bool Clear(Vector3 a,Vector3 b,Transform target=null)
    {
        var d=b-a;
        foreach(var h in Physics.RaycastAll(a,d.normalized,d.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            if(Mine(h.collider) || target && h.collider.transform.IsChildOf(target))continue;
            if(h.collider.GetComponentInParent<Health>())continue;
            return false;
        }
        return true;
    }
    IEnumerable<MonsterBrain> Foes(Vector3 at,float radius,float rise=1.6f)
    {
        var list=new List<MonsterBrain>(MonsterBrain.Living);
        foreach(var m in list)
        {
            if(!m || m.Life.IsDead)continue;
            var gap=m.transform.position-at;
            if(Mathf.Abs(gap.y)>rise)continue;
            gap.y=0;
            if(gap.magnitude>radius+m.Size)continue;
            if(!Clear(at+Vector3.up*.6f,m.Center,m.transform))continue;
            yield return m;
        }
    }
    IEnumerable<Health> Allies(Vector3 at,float radius)
    {
        foreach(var c in FindObjectsByType<CombatController>())
        {
            if(!c.TryGetComponent<Health>(out var h) || h.IsDead)continue;
            if((c.transform.position-at).magnitude>radius)continue;
            if(h!=health && !Clear(Chest,c.transform.position+Vector3.up*1.2f,c.transform))continue;
            yield return h;
        }
    }
    // Resurrection: the fallen companion nearest the line of sight, within reach. The dead are not found by Allies().
    public int Raised {get;private set;}
    Health Fallen(AbilityDefinition a)
    {
        Health best=null;float score=float.MaxValue;
        var eye=Eye?Eye.transform.position:Chest;
        foreach(var c in FindObjectsByType<CombatController>())
        {
            if(c==combat || !c.TryGetComponent<Health>(out var h) || !h.IsDead)continue;
            float gap=(c.transform.position-transform.position).magnitude;
            if(gap>a.range)continue;
            float x=gap+Vector3.Angle(Look,c.transform.position+Vector3.up*.4f-eye)*.02f;
            if(x<score){score=x;best=h;}
        }
        return best;
    }
    void Raise(AbilityDefinition a,Health target)
    {
        if(!target || !target.IsDead || (target.transform.position-transform.position).magnitude>a.range+1.5f)
        {
            // Nothing happened: the cast fails as a whole (the cost comes back and the long wait does not start).
            Fail("Lost the target");return;
        }
        target.Revive(Mathf.Clamp01(a.amount/100f));
        Raised++;
        var at=target.transform.position+Vector3.up;
        Cue(a.impactCue,at,Bus.Combat,.6f);
        HuntCue.Burst(at,a.tint,26,Vector3.up);
        SpellEffect.Flash(a,at,4,.6f);
        Outcome="Raised a companion";
    }
    Health HealTarget(AbilityDefinition a)
    {
        Health best=health;float angle=10;
        var eye=Eye?Eye.transform.position:Chest;
        foreach(var h in Allies(transform.position,a.range))
        {
            if(h==health)continue;
            float x=Vector3.Angle(Look,h.transform.position+Vector3.up*1.1f-eye);
            if(x<angle){angle=x;best=h;}
        }
        return best;
    }
    void Hurt(MonsterBrain m,AbilityDefinition a,int amount,Vector3 point,Vector3 dir)
    {
        if(!m || m.Life.IsDead || amount<=0)return;
        amount=Mathf.RoundToInt(amount*Power(a.category)*GearEffects.School(this,a.discipline)*AbilityMastery.Damage(a)*live.charge);
        // Posture is given as a heavy blow's worth, whatever the weapon combo is doing.
        float pressure=Mathf.Max(.01f,a.posture)*AbilityMastery.Posture(a)*live.charge*(combat.ComboIndex<0?1:m.posture.heavy/Mathf.Max(1,m.posture.light));
        m.Life.ReceiveHit(new CombatImpact(transform,point,a.id,"Magic",amount,a.stagger,a.stagger*2.5f,null,dir,BodyPart.Body,pressure));
        if(AbilityMastery.Mine(this))AbilityMastery.Struck(a,m,amount);
        if(!m.Life.IsDead)StatusBearer.FromAbility(m,a.id);
        if(!FxCast.Hit(a,point,dir,m))HuntCue.Burst(point,a.tint,8,-dir);
        // Inside a burst the burst itself is the sound: one cue, not one more for every creature caught in it.
        if(!inBurst)Cue(a.impactCue,point,Bus.Attacks,.5f);
    }
    // Balance (teamwork): a healer mends a companion fully and themself at half. A lone priest leans on dressings and
    // caution; a party with a priest leans on the priest.
    public const float SelfMend=.5f;
    public static int Mended(int amount,bool self)=>self?Mathf.Max(1,Mathf.RoundToInt(amount*SelfMend)):amount;
    void Mend(Health h,AbilityDefinition a,int amount)
    {
        if(!h || h.IsDead || amount<=0)return;
        amount=Mathf.RoundToInt(amount*Power(a.category)*GearEffects.School(this,a.discipline)*AbilityMastery.Heal(a)*ThiefArts.Physician(h)*live.Heal);
        amount=Mended(amount,h==health);
        int given=Mathf.Min(amount,Mathf.CeilToInt(h.maxHealth-h.CurrentHealth));
        FxCast.Quiet();h.RestoreHealth(given);
        if(AbilityMastery.Mine(this))AbilityMastery.Restored(a,given);
        if(!FxCast.Mend(h,a,given))HuntCue.Burst(h.transform.position+Vector3.up*1.1f,a.tint,10,Vector3.up);
        SpellVisual.Pillar(h.transform.position,a.tint,.55f,2.4f,.8f);
    }
    bool Room(AbilityDefinition a,out Vector3 destination)
    {
        destination=transform.position;
        var dir=Flat(a.id=="phantom_step"?Moving():Look);
        if(a.id=="phantom_step")return true;
        float radius=body?body.radius:.35f, height=body?body.height:1.8f;
        var low=transform.position+Vector3.up*(radius+.15f);
        var high=transform.position+Vector3.up*(height-radius);
        float reach=a.range;
        foreach(var h in Physics.CapsuleCastAll(low,high,radius*.9f,dir,a.range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!Mine(h.collider))
            {
#if DEVELOPMENT_BUILD
                if(pawn && h.distance-.2f<1)Debug.Log($"CREW blink blocked by {h.collider.name} of {h.collider.transform.root.name} at {h.distance:F2} m, layer {LayerMask.LayerToName(h.collider.gameObject.layer)}, trigger {h.collider.isTrigger}");
#endif
                reach=Mathf.Min(reach,h.distance-.2f);
            }
        if(reach<1)return false;
        var spot=transform.position+dir*reach;
        // Ground under the destination, within a step of the current floor.
        if(!Physics.Raycast(spot+Vector3.up*1.2f,Vector3.down,out var ground,2.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
           || Mathf.Abs(ground.point.y-transform.position.y)>1.1f || ground.normal.y<.6f)return false;
        destination=ground.point+Vector3.up*.02f;
        return true;
    }
    Vector3 Moving()
    {
        // A guest's body on the host steps the way its owner is moving; this machine's keys belong to someone else.
        if(pawn){var going=Flat(pawn.velocity);return pawn.velocity.sqrMagnitude>.25f && going.sqrMagnitude>.01f?going:Flat(Look);}
        var eye=Eye?Eye.transform:transform;
        var input=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
        return input.sqrMagnitude<.01f?Flat(eye.forward):Flat(eye.right*input.x+Flat(eye.forward)*input.z);
    }

    void Release(AbilityDefinition a)
    {
        if(AbilityMastery.Mine(this))AbilityMastery.Used(a,transform.position);
        if(ReleaseAdvanced(a))return;
        var look=Flat(Look);
        switch(a.targeting)
        {
            case AbilityTargeting.Melee:
                if(a.id=="piercing_thrust" && body){body.Move(look*.8f);if(pawn)pawn.Moved();}
                // The blade's arc hangs in the air for a moment, as wide as the strike reaches.
                SpellVisual.Slash(Chest,look,a.tint,Mathf.Max(1.2f,a.range),Mathf.Clamp(a.radius,30,170),a.id=="piercing_thrust"?.24f:.32f);
                int struck=0;
                foreach(var m in Foes(transform.position,a.range))
                {
                    var to=Flat(m.transform.position-transform.position);
                    if(Vector3.Angle(look,to)>a.radius*.5f)continue;
                    int dmg=a.amount+(a.id=="power_strike" && bag?bag.DamageBonus:0);
                    Hurt(m,a,dmg,m.Center-to*m.Size,to);
                    struck++;
                }
                if(struck==0)Cue("Swipe",Chest,Bus.Combat,.35f);
                else if(a.id=="shield_bash" && bag)bag.Wear(GearSlot.OffHand,1);
                Outcome=struck>0?a.displayName:"Missed";
                break;
            case AbilityTargeting.AroundSelf:
                Around(a);
                break;
            case AbilityTargeting.Projectile:
                Loose(a);
                break;
            case AbilityTargeting.Chain:
                Chain(a);
                break;
            case AbilityTargeting.Ground:
            {
                Vector3 point;
                if(Aim(a.range,out var hit) && hit.normal.y>.6f)point=hit.point;
                else
                {
                    var probe=Aim(a.range,out hit)?hit.point-Look*.3f:(Eye?Eye.transform.position:Chest)+Look*a.range;
                    if(!Physics.Raycast(probe,Vector3.down,out var floor,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){Fail("No ground there");return;}
                    point=floor.point;
                }
                SpellEffect.Area(this,a,point);
                Cue(a.impactCue,point,Bus.Attacks,.5f);
                break;
            }
            case AbilityTargeting.Self:
                if(a.id=="iron_guard"){combat.Fortify(.33f,Lasting(a));StatusBearer.Apply(this,StatusKind.Fortified);}
                else if(a.id=="divine_barrier")combat.Shelter(a.amount,Lasting(a));
                else if(a.id=="mage_light")toggles[a.id]=ConjuredLight.Cast(transform,LightKind.MageLight);
                else if(a.id=="divine_light")ConjuredLight.Cast(transform,LightKind.DivineLight);
                Cue(a.impactCue,Chest,Bus.Combat,.45f);
                HuntCue.Burst(Chest,a.tint,12,Vector3.up);
                Outcome=a.displayName;
                break;
            case AbilityTargeting.Ally:
                if(a.id=="resurrection"){Raise(a,pendingTarget);break;}
                var target=pendingTarget?pendingTarget:health;
                if(target.IsDead || (target.transform.position-transform.position).magnitude>a.range+1){Fail("Lost the target");return;}
                Mend(target,a,a.amount);
                Cue(a.impactCue,target.transform.position+Vector3.up,Bus.Combat,.45f);
                Outcome=target==health?"Healed":"Healed companion";
                break;
            case AbilityTargeting.Movement:
                if(a.id=="phantom_step"){dash=Flat(Moving())*a.range/.15f;dashLeft=.15f;break;}
                if(!Room(a,out var spot)){Fail("No room");return;}
                SpellEffect.Flash(a,Chest,3,.3f);
                bool was=body && body.enabled;
                if(body)body.enabled=false;
                transform.position=spot;
                if(body)body.enabled=was;
                if(pawn){pawn.velocity=Vector3.zero;pawn.Moved();}
                SpellEffect.Flash(a,Chest,3,.3f);
                break;
        }
    }
    void Around(AbilityDefinition a)
    {
        var at=transform.position;
        // Strikes sound on each creature they reach (in Hurt). A swing that reaches nobody sounds like a miss, never a hit.
        int struck=-1;
        switch(a.id)
        {
            case "whirlwind":
                struck=0;
                SpellVisual.Slash(Chest,Flat(Look),a.tint,a.radius,340,.42f);
                SpellVisual.Wave(at,a.tint,a.radius,.45f);
                foreach(var m in Foes(at,a.radius)){Hurt(m,a,a.amount+(bag?bag.DamageBonus:0),m.Center,Flat(m.transform.position-at));struck++;}
                break;
            case "frost_nova":
                struck=0;
                foreach(var m in Foes(at,a.radius)){Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-at));m.Slow(.5f,Lasting(a));struck++;}
                SpellEffect.Flash(a,Chest,a.radius*1.5f,.4f);
                break;
            case "consecration":
                SpellEffect.Area(this,a,at);
                break;
            case "mass_heal":
                SpellVisual.Wave(at,a.tint,a.radius,.7f);
                foreach(var h in Allies(at,a.radius))Mend(h,a,a.amount);
                break;
            case "purification":
                SpellVisual.Wave(at,a.tint,a.radius,.7f);
                SpellVisual.Pillar(at,a.tint,.6f,2.6f,.8f);
                foreach(var h in Allies(at,a.radius))
                {
                    StatusBearer.Cleanse(h);
                    if(h.TryGetComponent<WeightMovement>(out var w))w.ResetEnvironmentalMoveMultiplier();
                }
                break;
        }
        if(struck<0)Cue(a.impactCue,Chest,Bus.Attacks,.45f);
        else if(struck==0 && a.id=="whirlwind")Cue("Swipe",Chest,Bus.Combat,.35f);
        Outcome=struck==0 && a.id=="whirlwind"?"Missed":a.displayName;
    }
    void Chain(AbilityDefinition a)
    {
        var eye=Eye?Eye.transform.position:Chest;
        MonsterBrain first=null;float angle=12;
        foreach(var m in Foes(transform.position,a.range,4))
        {
            float x=Vector3.Angle(Look,m.Center-eye);
            if(x<angle){angle=x;first=m;}
        }
        var points=new List<Vector3>{HandPoint};
        if(!first)
        {
            points.Add(Aim(a.range,out var miss)?miss.point:eye+Look*a.range);
            SpellEffect.Arc(a,points);
            Outcome="No target";
            return;
        }
        // Each creature is struck at most once per cast.
        var struck=new HashSet<MonsterBrain>();
        var current=first;float damage=a.amount;
        while(current && struck.Count<4)
        {
            struck.Add(current);
            points.Add(current.Center);
            Hurt(current,a,Mathf.RoundToInt(damage),current.Center,Flat(current.transform.position-transform.position));
            damage*=.8f;
            MonsterBrain next=null;float near=float.MaxValue;
            foreach(var m in Foes(current.transform.position,a.radius,2.5f))
            {
                if(struck.Contains(m))continue;
                float d=(m.transform.position-current.transform.position).sqrMagnitude;
                if(d<near){near=d;next=m;}
            }
            current=next;
        }
        SpellEffect.Arc(a,points);
    }
    // What a cast left in the world calls back with the power it was committed with.
    void With(CastPower power,System.Action act)
    {
        var keep=live;live=power;
        try{act();}
        finally{live=keep;}
    }
    // Lingering areas call back here: the well pulls every frame, consecration ticks every second.
    internal void AreaTick(AbilityDefinition a,CastPower power,Vector3 at)
    {
        var keep=live;live=power;
        try{AreaTick(a,at);}
        finally{live=keep;}
    }
    void AreaTick(AbilityDefinition a,Vector3 at)
    {
        if(TickAdvanced(a,at))return;
        if(a.id=="gravity_well")
        {
            foreach(var m in Foes(at,a.radius,1.2f))
            {
                m.Drag(at,4);
                if(!wellHurt.TryGetValue(m,out var next) || Time.time>=next){wellHurt[m]=Time.time+1;Hurt(m,a,a.amount,m.Center,Flat(at-m.transform.position));}
            }
            return;
        }
        if(a.id=="consecration")
        {
            foreach(var m in Foes(at,a.radius,1.2f))Hurt(m,a,a.amount,m.Center,Vector3.up);
            foreach(var h in Allies(at,a.radius))Mend(h,a,Mathf.Max(1,a.amount/2));
        }
    }
    internal void ProjectileImpact(AbilityDefinition a,CastPower power,Vector3 point,Vector3 normal,MonsterBrain direct,Vector3 dir)
    {
        var keep=live;live=power;
        try
        {
            if(a.radius<=0)
            {
                SpellEffect.Flash(a,point+normal*.2f,2.5f,.3f);
                if(direct)Hurt(direct,a,a.amount,point,dir);
                else{if(!FxCast.Hit(a,point,-normal))HuntCue.Burst(point,a.tint,6,normal);Cue(a.impactCue,point,Bus.Attacks,.35f);}
            }
            else Blast(a,point,normal,a.radius*live.Radius);
        }
        finally{live=keep;}
    }
    // A burst at a point: everything hostile within the radius that the point can see.
    void Blast(AbilityDefinition a,Vector3 point,Vector3 normal,float radius)
    {
        LastBurst=(point,radius);
        SpellEffect.Burst(a,point+normal*.2f,radius,live.manifestation,Flat(Look));
        if(a.id=="fireball" || a.id=="meteor")StatusZone.Kindle(point,radius,transform);
        var origin=point+normal*.25f;
        inBurst=true;
        try{foreach(var m in Foes(origin,radius,radius))Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-origin));}
        finally{inBurst=false;}
        if(!FxCast.Land(a,point+normal*.2f))HuntCue.Burst(point,a.tint,16,normal);
        Cue(a.impactCue,point,Bus.Attacks,.6f);
        if(live.linger>0)StartCoroutine(Linger(a,live,origin,radius,live.linger));
    }
    // A patch left where a blast landed (a conduit that makes the spell linger): each second, a third of the blast
    // again to what stands in it, with the power the cast was committed with.
    public int LingerTicks {get;private set;}
    public int LingerHarm {get;private set;}
    // Where the last burst was set off and how wide (for trials and the dev trace).
    public (Vector3 point,float radius) LastBurst {get;private set;}
    System.Collections.IEnumerator Linger(AbilityDefinition a,CastPower power,Vector3 at,float radius,float seconds)
    {
        power.linger=0;
        // The patch is there to be seen for as long as it burns, at the size it harms.
        var ground=Physics.Raycast(at+Vector3.up*.3f,Vector3.down,out var floor,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?floor.point+Vector3.up*.03f:at;
        var patch=SpellVisual.Zone(ground,a.tint,radius);
        if(patch)owned.Add(patch);
        // One tick at each whole second the patch has stood: a 3 s patch gives exactly three.
        float began=Time.time;
        for(int tick=1;tick<=Mathf.FloorToInt(seconds+.001f);tick++)
        {
            while(Time.time<began+tick)yield return null;
            SpellVisual.Wave(ground,a.tint,radius,.45f);
            LingerTicks++;
            var keep=live;live=power;inBurst=true;int caught=LingerHarm;
            try{foreach(var m in Foes(at,radius,radius)){int had=m.Life.CurrentHealth;Hurt(m,a,Mathf.Max(1,a.amount/3),m.Center,Flat(m.transform.position-at));LingerHarm+=had-m.Life.CurrentHealth;}}
            finally{live=keep;inBurst=false;}
            // One quiet cue for a tick that caught something.
            if(LingerHarm>caught)Cue(a.impactCue,at,Bus.Attacks,.3f);
        }
        if(patch){owned.Remove(patch);patch.End();}
    }
    bool inBurst;

    // What worn gear (robes, rings: never anything held) adds to one school, as a multiplier. Casting does not use
    // this: a cast's power is EquipmentStats.SpellPower, where a held conduit counts once, as conductivity. Kept for
    // callers that only want the worn share, and routed through the same EquipmentStats figure so the two cannot differ.
    public static float GearPower(Inventory pack,AbilityCategory c,ItemDefinition except=null)=>1+EquipmentStats.WornBonus(pack,c);
    // What this caster pays: mastery first, then any set that makes mana cheaper (EquipmentSets).
    // The price of the conduit is that of the one doing this spell's work (GearEffects.Mana for the spell); a spell that needs
    // none pays none, whatever is held. It is applied here and nowhere else.
    public float Cost(AbilityDefinition a)=>AbilityMastery.Cost(a)*(a.resource==AbilityResource.Mana?GearEffects.Mana(this,a):1);
    // EquipmentStats.SpellPower: 1 + what the attributes add x the conductivity the cast was committed with + what worn
    // (not held) gear adds, applied once. Outside a cast the conductivity reads 1.
    // A guest's pawn uses the attributes that guest reported.
    float Power(AbilityCategory c)
    {
        if(!stats)stats=GetComponent<CharacterStats>();
        float attributes=stats?stats.Power(c):pawn?1:CharacterStats.AbilityPower(c);
        if(c==AbilityCategory.Martial)return attributes;
        return EquipmentStats.SpellPower(attributes-1,live.conduct,EquipmentStats.WornBonus(bag,c));
    }
    public float PowerNow(AbilityCategory c)=>Power(c);

    static void Box(Rect r,Color c)=>HudPaint.Box(r,c);
    int hudFrame=-1;
    readonly string[] hudWhy=new string[CharacterSkills.Slots];
    // The ability bar. Everything a fight needs to know about a slot is drawn on the slot: no sentences.
    //   top-right mark     how the key works: none press, two bars hold, a ring toggle (filled while on), steps charge
    //   white rising fill  the wind-up, from the frame the cast is accepted
    //   arc over the slot  the charge, with a notch where the wind-up ends
    //   dark falling fill  the cooldown, with its seconds
    //   red pulse          the press was refused
    //   corner mark        why it cannot be cast now: bar = resource, square = hands or conduit, cross = silenced, dot = anything else
    void OnGUI()
    {
        if(pawn || Event.current.type!=EventType.Repaint)return;
        var saved=GUI.color;var unscaled=GUI.matrix;
        Bar(Screen.width,Screen.height);
        GUI.color=saved;GUI.matrix=unscaled;
    }
    static HudPaint.Ink small=new(){size=11,anchor=TextAnchor.LowerCenter,wrap=true,color=HudTheme.Parchment},
        key=new(){size=12,bold=true,color=new Color(.98f,.78f,.44f)},plain=new(){size=13,color=HudTheme.Parchment};
    // The bar itself, for a screen of this size. Also painted off screen by the trials (HudPaint) to be looked at.
    public void Bar(float sw,float sh)
    {
        if(!combat || combat.MenuOpen || DungeonParty.Menu || combat.Phase==CombatPhase.Disabled)return;
        // The bar is laid out for 1080 lines and grows from the bottom centre with the screen (as the canvas meters
        // under it do) and with the text size setting.
        HudPaint.Scale(GameSettings.HudScale,new Vector2(sw*.5f,sh));
        bool dungeon=AnyScene || CampHub.Sparring || SceneManager.GetActiveScene().name=="DungeonScene";
        // The slots sit above the mana, posture and stamina meters, so nothing covers their names.
        float x0=sw*.5f-(4*66-4)*.5f, y=sh-154;
        bool any=false;
        bool fresh=hudFrame!=Time.frameCount;hudFrame=Time.frameCount;
        var brass=UiGuild.Sun;
        for(int i=0;i<CharacterSkills.Slots;i++)
        {
            var a=AbilityLibrary.Get(CharacterSkills.Slot(i));
            if(a==null)continue;
            any=true;
            var r=new Rect(x0+i*66,y,62,54);
            if(fresh)hudWhy[i]=dungeon?Unusable(a):null;
            string why=hudWhy[i];
            var rule=CastRules.For(a);
            bool on=Sustaining(a),mine=current!=null && current.a==a;
            Box(r,UiGuild.A(UiGuild.Ink,.92f));
            Box(new Rect(r.x,r.y+3,3,r.height-3),mine?UiGuild.Sun:UiGuild.Lapis);
            Box(new Rect(r.x,r.y,r.width,3),why==null || on?a.tint:a.tint*.45f);
            float cd=Cooldown(a);
            float whole=waitOf.TryGetValue(a.id,out var w) && w>0?w:Mathf.Max(.01f,a.cooldown);
            float share=Mathf.Clamp01(cd/whole);
            // A toggle that is on is not "waiting": its second press is always allowed, so no cooldown shade or count.
            bool blocked=why!=null && why!=Recovering && dungeon && !on && !mine;
            if(cd>0 && !on)Box(new Rect(r.x,r.y+r.height*(1-share),r.width,r.height*share),new Color(0,0,0,.6f));
            if(mine)
            {
                // Accepted: the slot fills with the ability's colour as the wind-up runs, and stays lit while a channel is held.
                float span=Mathf.Max(.01f,current.windup>0?current.windup:a.castTime);
                float fill=stage==CastStage.Windup?Mathf.Clamp01(1-(current.windupEnds-Time.time)/span):1;
                Box(new Rect(r.x,r.y+r.height*(1-fill),r.width,r.height*fill),new Color(a.tint.r,a.tint.g,a.tint.b,.26f));
                if(fill<1)Box(new Rect(r.x,r.y+r.height*(1-fill)-1,r.width,2),new Color(1,1,1,.85f));
                if(stage==CastStage.Sustained)Box(new Rect(r.x,r.yMax-4,r.width,4),a.tint);
                if(rule.mode==CastMode.Charge)
                {
                    // An arc of twelve marks over the slot, inside its width: the first four are the wind-up, the rest
                    // the charge. Marks not yet reached are shown dark-backed so the length of the arc can be read.
                    float done=fill>=1?4+8*current.charge:4*fill;
                    var pivot=new Vector2(r.center.x,r.y+19);
                    var before=HudPaint.Matrix;
                    for(int k=0;k<12;k++)
                    {
                        HudPaint.Rotate(-60+120f/11*k,pivot);
                        Box(new Rect(pivot.x-3,pivot.y-39,6,10),new Color(0,0,0,.75f));
                        Box(new Rect(pivot.x-2,pivot.y-38,4,8),k<done?(k<4?Color.white:brass):new Color(1,1,1,.32f));
                        HudPaint.Matrix=before;
                    }
                }
            }
            if(buffered!=null && buffered.a==a)
            {
                // Kept for a moment: white corners and an underline.
                var held=new Color(1,1,1,.9f);
                Box(new Rect(r.x,r.yMax-2,r.width,2),held);
                Box(new Rect(r.x,r.y,10,2),held);Box(new Rect(r.x,r.y,2,10),held);Box(new Rect(r.xMax-10,r.y,10,2),held);Box(new Rect(r.xMax-2,r.y,2,10),held);
                Box(new Rect(r.x,r.yMax-10,2,10),held);Box(new Rect(r.xMax-2,r.yMax-10,2,10),held);
            }
            if(on)
            {
                // A toggle that is on: a lit frame.
                var lit=new Color(a.tint.r,a.tint.g,a.tint.b,.95f);
                Box(new Rect(r.x,r.y,2,r.height),lit);Box(new Rect(r.xMax-2,r.y,2,r.height),lit);Box(new Rect(r.x,r.yMax-2,r.width,2),lit);
            }
            // Cannot be cast now: the whole slot is veiled and its name dimmed, with a mark for the reason.
            if(blocked)Box(r,new Color(0,0,0,.38f));
            float denied=Time.unscaledTime-deniedAt[i];
            if(denied<.3f)Box(r,new Color(1,.25f,.2f,.45f*(1-denied/.3f)));
            var keyInk=key;var nameInk=small;
            if(blocked){keyInk.color.a=.5f;nameInk.color.a=.45f;}
            else if(mine){keyInk.color=Color.white;nameInk.color=Color.white;}
            HudPaint.Label(new Rect(r.x+3,r.y+2,44,18),AbilityBindings.Label(i),keyInk);
            HudPaint.Label(new Rect(r.x,r.y,r.width,r.height-1),cd>0 && !mine && !on?cd.ToString("0.0"):a.displayName,nameInk);
            // How the key works (drawn a little larger than its grid).
            float mx=r.xMax-11,my=r.y+17;
            var ink=new Color(.98f,.78f,.44f,blocked?.45f:.95f);
            var plainMatrix=HudPaint.Matrix;
            HudPaint.Scale(1.4f,new Vector2(mx+1,my+4));
            if(rule.mode==CastMode.Hold){Box(new Rect(mx-3,my,9,2),ink);Box(new Rect(mx-3,my+4,9,2),ink);}
            else if(rule.mode==CastMode.Toggle)
            {
                Box(new Rect(mx-3,my,8,1),ink);Box(new Rect(mx-3,my+7,8,1),ink);Box(new Rect(mx-3,my,1,8),ink);Box(new Rect(mx+4,my,1,8),ink);
                if(on)Box(new Rect(mx-1,my+2,4,4),ink);
            }
            else if(rule.mode==CastMode.Charge){Box(new Rect(mx-3,my+5,3,3),ink);Box(new Rect(mx,my+3,3,5),ink);Box(new Rect(mx+3,my,3,8),ink);}
            HudPaint.Matrix=plainMatrix;
            // Why it cannot be cast now (not shown for a cooldown, which has its own shade and count).
            if(blocked)
            {
                var red=new Color(1,.38f,.32f,1);
                float px=r.xMax-11,py=r.y+4;
                HudPaint.Scale(1.5f,new Vector2(px+3.5f,py+3.5f));
                if(why.StartsWith("Not enough"))
                {
                    // An empty meter in the colour of what is missing.
                    var lack=a.resource==AbilityResource.Mana?new Color(.5f,.66f,1):new Color(.95f,.8f,.3f);
                    Box(new Rect(px-2,py+1,10,1),lack);Box(new Rect(px-2,py+5,10,1),lack);Box(new Rect(px-2,py+1,1,5),lack);Box(new Rect(px+7,py+1,1,5),lack);Box(new Rect(px-1,py+2,2,3),lack);
                }
                else if(why=="Silenced")
                {
                    // A cross.
                    var m=HudPaint.Matrix;var mid=new Vector2(px+3.5f,py+3.5f);
                    HudPaint.Rotate(45,mid);Box(new Rect(px-1,py+3,9,1.4f),red);HudPaint.Matrix=m;
                    HudPaint.Rotate(-45,mid);Box(new Rect(px-1,py+3,9,1.4f),red);HudPaint.Matrix=m;
                }
                else if(!CastingContext.For(combat,a).valid)
                {
                    // The hands: an empty frame.
                    Box(new Rect(px,py,7,1),red);Box(new Rect(px,py+6,7,1),red);Box(new Rect(px,py,1,7),red);Box(new Rect(px+6,py,1,7),red);
                }
                else Box(new Rect(px+1,py+1,5,5),red);
                HudPaint.Matrix=plainMatrix;
            }
        }
        if(!GuildHud.Showing && (any || combat.Mana<combat.MaxMana))
        {
            float x=sw*.5f-98, yy=sh-95;
            Box(new Rect(x,yy,196,20),new Color(.09f,.075f,.06f,.88f));
            Box(new Rect(x+2,yy+16,192*combat.Mana/combat.MaxMana,3),new Color(.45f,.6f,1));
            HudPaint.Label(new Rect(x+8,yy-3,180,22),"Mana   "+Mathf.FloorToInt(combat.Mana)+(combat.Barrier>0?$"   Barrier {Mathf.CeilToInt(combat.Barrier)}":"")+(combat.Fortified?"   Fortified":""),plain);
        }
    }
}
