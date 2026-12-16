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
    AbilityDefinition pending;
    Health pendingTarget;
    float releaseAt, dashLeft;
    Vector3 dash;
    string notice;
    float noticeUntil;
    GUIStyle small,key;
    public AbilityDefinition Pending=>pending;
    public int Casts {get;private set;}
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
    public void ResetCooldowns()=>readyAt.Clear();
    public float Cooldown(AbilityDefinition a)=>a!=null && readyAt.TryGetValue(a.id,out var t)?Mathf.Max(0,t-Time.time):0;
    void Tell(string text,bool denied=true)
    {
        notice=text;noticeUntil=Time.time+1.8f;LastResult=text;
        if(denied)AudioCuePlayer.UI("Denied");
    }
    // Word from the host about an order this guest sent.
    public void Report(string text,bool denied=true)=>Tell(text,denied);

    void Update()
    {
        if(!combat || !combat.isActiveAndEnabled)return;
        combat.RecoverMana(Time.deltaTime);
        if(dashLeft>0)
        {
            float dt=Mathf.Min(dashLeft,Time.deltaTime);
            dashLeft-=dt;
            if(body && body.enabled)body.Move(dash*dt);
            if(pawn)pawn.Moved();
#if DEVELOPMENT_BUILD
            if(pawn && dashLeft<=0)Debug.Log($"CREW dash ended at {transform.position} body={body && body.enabled} dash={dash}");
#endif
        }
        if(pending!=null && Time.time>=releaseAt)Resolve();
        if(pawn || combat.MenuOpen || DungeonParty.Menu || ExpeditionTable.Reading)return;
        for(int i=0;i<CharacterSkills.Slots;i++)
            if(AbilityBindings.Down(i))TryCast(i);
    }

    public string Unusable(AbilityDefinition a)
    {
        if(a==null)return "Empty slot";
        if(a.unavailable!=null)return "Not available yet";
        if(a.resource==AbilityResource.Mana && StatusBearer.Silenced(this))return "Silenced";
        if(!pawn && !CharacterSkills.Knows(a.id))return "Not learned";
        if(!AnyScene && !CampHub.Sparring && SceneManager.GetActiveScene().name!="DungeonScene")return "Abilities are for the dungeon";
        switch(a.requirement)
        {
            case AbilityRequirement.Shield:
                var shield=bag?bag.Gear(GearSlot.OffHand):null;
                if(shield==null || !shield.definition || shield.definition.category!=ItemKind.Armor)return "Needs a shield";
                if(bag.Broken(GearSlot.OffHand))return "Shield is broken";
                break;
            case AbilityRequirement.MeleeWeapon:
                if(!combat.Weapon)return "Draw a weapon";
                break;
            case AbilityRequirement.Unarmed:
                if(combat.Weapon)return "Put the weapon away";
                break;
            case AbilityRequirement.FreeHand:
                // A catalyst is a casting hand: a staff or blessed weapon, or a holy symbol in the off hand.
                var carried=bag?bag.Gear(GearSlot.OffHand):null;
                if(!CastPose.HandFree(combat.Weapon,carried!=null?carried.definition:null))return "Both hands are full";
                break;
        }
        float have=a.resource==AbilityResource.Mana?combat.Mana:combat.Stamina;
        if(have<Cost(a))return a.resource==AbilityResource.Mana?"Not enough mana":"Not enough stamina";
        if(Cooldown(a)>0)return "Recovering";
        return null;
    }

    public bool TryCast(int slot)
    {
        var a=AbilityLibrary.Get(CharacterSkills.Slot(slot));
        return DungeonParty.Guest?Request(a):CastFor(a);
    }
    // A guest asks the host to cast. Checks that need the host (targets, room) happen there.
    bool Request(AbilityDefinition a)
    {
        string why=Unusable(a);
        if(why==null && !combat.ReadyToCast)why="Busy";
        int index=a==null?-1:IndexOf(a);
        if(why==null && (index<0 || !DungeonParty.Order("cast",index)))why="Busy";
        if(why!=null){Tell(why);return false;}
        readyAt[a.id]=Time.time+a.castTime+AbilityMastery.Cooldown(a);
        Requests++;
        Tell("Casting "+a.displayName,false);
        return true;
    }
    internal static int IndexOf(AbilityDefinition a)
    {
        var all=AbilityLibrary.All;
        for(int i=0;i<all.Count;i++)if(all[i]==a)return i;
        return -1;
    }
    public int Requests {get;private set;}
    // Solo, host, or the host acting for a guest's pawn.
    public bool CastFor(AbilityDefinition a)
    {
        if(DungeonParty.Guest)return false;
        string why=Unusable(a);
        if(why==null && pending!=null)why="Already casting";
        if(why==null && !combat.CanCast)why="Busy";
        Health target=null;
        if(why==null && a.id=="healing_light")
        {
            target=HealTarget(a);
            if(target.CurrentHealth>=target.maxHealth)why=target==health?"Already at full health":"They are at full health";
        }
        if(why==null && a.id=="resurrection")
        {
            target=Fallen(a);
            if(!target)why="No fallen companion within reach";
        }
        if(why==null)why=Refuse(a);
        if(why==null && a.targeting==AbilityTargeting.Movement && !Room(a,out _))why="No room";
        if(why!=null){Tell(why);return false;}
        if(!combat.BeginCast(a.castTime,a.pose)){Tell("Busy");return false;}
        bool paid=a.resource==AbilityResource.Mana?combat.SpendMana(Cost(a)):combat.SpendStamina(Cost(a));
        if(!paid){combat.ClearCast();Tell("Not enough "+a.resource.ToString().ToLower());return false;}
        pending=a;pendingTarget=target;releaseAt=Time.time+a.castTime;
        Cue(a.castCue,Chest,Bus.Combat,.4f);
        if(a.category!=AbilityCategory.Martial)SpellEffect.Flash(a,HandPoint,2.5f,a.castTime+.1f);
        return true;
    }

    void Resolve()
    {
        var a=pending;pending=null;
        if(!combat.Casting || health.IsDead)
        {
            combat.ClearCast();
            // Half of the cost comes back: an interrupted cast is a loss, not a free retry.
            if(a.resource==AbilityResource.Mana)combat.RestoreMana(Cost(a)*.5f);
            readyAt[a.id]=Time.time+1;
            Tell("Cast interrupted");
            return;
        }
        combat.EndCast(a.recovery,a.pose);
        readyAt[a.id]=Time.time+AbilityMastery.Cooldown(a);
        Casts++;
        LastResult="Cast "+a.displayName;
        Release(a);
    }

    Vector3 HandPoint
    {
        get
        {
            var eye=Eye;
            if(hand && eye && (hand.position-eye.transform.position).sqrMagnitude<1.44f)return hand.position+Look*.15f;
            // Seen through the caster's own eyes, the bolt leaves from just below the view.
            if(eye && (eye.transform.position-Chest).sqrMagnitude<1.44f)return eye.transform.position+eye.transform.forward*.5f+eye.transform.right*.18f-eye.transform.up*.16f;
            // Seen from behind the shoulder, it leaves the caster and not the camera.
            return hand?hand.position+transform.forward*.15f:Chest+transform.forward*.5f;
        }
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
            // Nothing happened: the mana comes back and the long wait does not start.
            combat.RestoreMana(Cost(a));readyAt[a.id]=Time.time+2;
            Tell("Lost the target");return;
        }
        target.Revive(Mathf.Clamp01(a.amount/100f));
        Raised++;
        var at=target.transform.position+Vector3.up;
        Cue(a.impactCue,at,Bus.Combat,.6f);
        HuntCue.Burst(at,a.tint,26,Vector3.up);
        SpellEffect.Flash(a,at,4,.6f);
        combat.Announce("Raised a companion");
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
        amount=Mathf.RoundToInt(amount*Power(a.category)*GearEffects.School(this,a.discipline)*AbilityMastery.Damage(a));
        // Posture is given as a heavy blow's worth, whatever the weapon combo is doing.
        float pressure=Mathf.Max(.01f,a.posture)*AbilityMastery.Posture(a)*(combat.ComboIndex<0?1:m.posture.heavy/Mathf.Max(1,m.posture.light));
        m.Life.ReceiveHit(new CombatImpact(transform,point,a.id,"Magic",amount,a.stagger,a.stagger*2.5f,null,dir,BodyPart.Body,pressure));
        if(AbilityMastery.Mine(this))AbilityMastery.Struck(a,m,amount);
        if(!m.Life.IsDead)StatusBearer.FromAbility(m,a.id);
        HuntCue.Burst(point,a.tint,8,-dir);
        Cue(a.impactCue,point,Bus.Attacks,.5f);
    }
    // Balance (teamwork): a healer mends a companion fully and themself at half. A lone priest leans on dressings and
    // caution; a party with a priest leans on the priest.
    public const float SelfMend=.5f;
    public static int Mended(int amount,bool self)=>self?Mathf.Max(1,Mathf.RoundToInt(amount*SelfMend)):amount;
    void Mend(Health h,AbilityDefinition a,int amount)
    {
        if(!h || h.IsDead || amount<=0)return;
        amount=Mathf.RoundToInt(amount*Power(a.category)*GearEffects.School(this,a.discipline)*AbilityMastery.Heal(a)*ThiefArts.Physician(h));
        amount=Mended(amount,h==health);
        int given=Mathf.Min(amount,Mathf.CeilToInt(h.maxHealth-h.CurrentHealth));
        h.RestoreHealth(given);
        if(AbilityMastery.Mine(this))AbilityMastery.Restored(a,given);
        HuntCue.Burst(h.transform.position+Vector3.up*1.1f,a.tint,10,Vector3.up);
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
                combat.Announce(struck>0?a.displayName:"Missed");
                break;
            case AbilityTargeting.AroundSelf:
                Around(a);
                break;
            case AbilityTargeting.Projectile:
            {
                var from=HandPoint;
                var aimAt=Aim(a.range,out var hit)?hit.point:(Eye?Eye.transform.position:Chest)+Look*a.range;
                var dir=aimAt-from;
                if(dir.sqrMagnitude<.01f)dir=Look;
                SpellEffect.Projectile(this,a,from,dir);
                break;
            }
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
                    if(!Physics.Raycast(probe,Vector3.down,out var floor,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){Tell("No ground there");return;}
                    point=floor.point;
                }
                SpellEffect.Area(this,a,point);
                Cue(a.impactCue,point,Bus.Attacks,.5f);
                break;
            }
            case AbilityTargeting.Self:
                if(a.id=="iron_guard"){combat.Fortify(.33f,a.duration);StatusBearer.Apply(this,StatusKind.Fortified);}
                else if(a.id=="divine_barrier")combat.Shelter(a.amount,a.duration);
                else if(a.id=="mage_light")ConjuredLight.Cast(transform,LightKind.MageLight);
                else if(a.id=="divine_light")ConjuredLight.Cast(transform,LightKind.DivineLight);
                Cue(a.impactCue,Chest,Bus.Combat,.45f);
                HuntCue.Burst(Chest,a.tint,12,Vector3.up);
                combat.Announce(a.displayName);
                break;
            case AbilityTargeting.Ally:
                if(a.id=="resurrection"){Raise(a,pendingTarget);break;}
                var target=pendingTarget?pendingTarget:health;
                if(target.IsDead || (target.transform.position-transform.position).magnitude>a.range+1){Tell("Lost the target");return;}
                Mend(target,a,a.amount);
                Cue(a.impactCue,target.transform.position+Vector3.up,Bus.Combat,.45f);
                combat.Announce(target==health?"Healed":"Healed companion");
                break;
            case AbilityTargeting.Movement:
                if(a.id=="phantom_step"){dash=Flat(Moving())*a.range/.15f;dashLeft=.15f;break;}
                if(!Room(a,out var spot)){Tell("No room");return;}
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
                foreach(var m in Foes(at,a.radius)){Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-at));m.Slow(.5f,a.duration);struck++;}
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
        combat.Announce(struck==0 && a.id=="whirlwind"?"Missed":a.displayName);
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
            combat.Announce("No target");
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
    // Lingering areas call back here: the well pulls every frame, consecration ticks every second.
    internal void AreaTick(AbilityDefinition a,Vector3 at)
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
    internal void ProjectileImpact(AbilityDefinition a,Vector3 point,Vector3 normal,MonsterBrain direct,Vector3 dir)
    {
        SpellEffect.Flash(a,point+normal*.2f,a.radius>0?a.radius*2:2.5f,.3f);
        if(a.id=="fireball" || a.id=="meteor")StatusZone.Kindle(point,a.radius);
        if(a.radius<=0)
        {
            if(direct)Hurt(direct,a,a.amount,point,dir);
            else{HuntCue.Burst(point,a.tint,6,normal);Cue(a.impactCue,point,Bus.Attacks,.35f);}
            return;
        }
        var origin=point+normal*.25f;
        foreach(var m in Foes(origin,a.radius,a.radius))Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-origin));
        HuntCue.Burst(point,a.tint,16,normal);
        Cue(a.impactCue,point,Bus.Attacks,.6f);
    }

    // A guest's pawn uses the attributes that guest reported; until then, none.
    // A staff, a holy symbol, robes: equipped gear that strengthens one school.
    public static float GearPower(Inventory pack,AbilityCategory c)
    {
        float bonus=0;
        if(pack)foreach(var i in pack.items)
            if(i.equipped && i.definition)bonus+=c==AbilityCategory.Arcane?i.definition.arcane:c==AbilityCategory.Divine?i.definition.divine:0;
        return 1+bonus;
    }
    // What this caster pays: mastery first, then any set that makes mana cheaper (EquipmentSets).
    public float Cost(AbilityDefinition a)=>AbilityMastery.Cost(a)*(a.resource==AbilityResource.Mana?GearEffects.Mana(this):1);
    float Power(AbilityCategory c)
    {
        if(!stats)stats=GetComponent<CharacterStats>();
        return (stats?stats.Power(c):pawn?1:CharacterStats.AbilityPower(c))*GearPower(bag,c);
    }
    void OnGUI()
    {
        if(pawn)return;
        if(!combat || combat.MenuOpen || DungeonParty.Menu || combat.Phase==CombatPhase.Disabled)return;
        small??=new GUIStyle(GUI.skin.label){fontSize=11,alignment=TextAnchor.LowerCenter,wordWrap=true,normal={textColor=HudTheme.Parchment}};
        key??=new GUIStyle(GUI.skin.label){fontSize=12,fontStyle=FontStyle.Bold,normal={textColor=new Color(.98f,.78f,.44f)}};
        var saved=GUI.color;var unscaled=GUI.matrix;
        // The bar is laid out for 1080 lines and grows from the bottom centre with the screen (as the canvas meters
        // under it do) and with the text size setting.
        GUIUtility.ScaleAroundPivot(Vector2.one*GameSettings.HudScale,new Vector2(Screen.width*.5f,Screen.height));
        bool dungeon=AnyScene || CampHub.Sparring || SceneManager.GetActiveScene().name=="DungeonScene";
        if(CharacterSkills.Preset==StartingPreset.None && !FirstSteps.Showing)
            GUI.Label(new Rect(Screen.width*.5f-160,Screen.height-150,320,22),"Press K to choose a starting kit",key);
        // The slots sit above the mana, posture and stamina meters, so nothing covers their names.
        float x0=Screen.width*.5f-(4*66-4)*.5f, y=Screen.height-154;
        bool any=false;
        for(int i=0;i<CharacterSkills.Slots;i++)
        {
            var a=AbilityLibrary.Get(CharacterSkills.Slot(i));
            if(a==null)continue;
            any=true;
            var r=new Rect(x0+i*66,y,62,54);
            string why=dungeon?Unusable(a):null;
            GUI.color=new Color(.06f,.09f,.11f,.9f);GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=why==null?a.tint:a.tint*.45f;GUI.DrawTexture(new Rect(r.x,r.y,r.width,3),Texture2D.whiteTexture);
            float cd=Cooldown(a);
            if(cd>0){GUI.color=new Color(0,0,0,.6f);GUI.DrawTexture(new Rect(r.x,r.y+r.height*(1-cd/a.cooldown),r.width,r.height*cd/a.cooldown),Texture2D.whiteTexture);}
            if(pending==a){GUI.color=new Color(1,1,1,.25f);GUI.DrawTexture(r,Texture2D.whiteTexture);}
            GUI.color=Color.white;
            GUI.Label(new Rect(r.x+3,r.y+2,44,18),AbilityBindings.Label(i),key);
            GUI.Label(new Rect(r.x,r.y,r.width,r.height-1),cd>0?cd.ToString("0.0"):a.displayName,small);
            if(why!=null && why!="Recovering" && dungeon){GUI.color=new Color(1,.35f,.3f,.9f);GUI.DrawTexture(new Rect(r.x+r.width-8,r.y+5,5,5),Texture2D.whiteTexture);}
        }
        if(any || combat.Mana<combat.MaxMana)
        {
            float x=Screen.width*.5f-98, yy=Screen.height-95;
            GUI.color=new Color(.09f,.075f,.06f,.88f);GUI.DrawTexture(new Rect(x,yy,196,20),Texture2D.whiteTexture);
            GUI.color=new Color(.45f,.6f,1);GUI.DrawTexture(new Rect(x+2,yy+16,192*combat.Mana/combat.MaxMana,3),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(x+8,yy-3,180,22),"Mana   "+Mathf.FloorToInt(combat.Mana)+(combat.Barrier>0?$"     Barrier {Mathf.CeilToInt(combat.Barrier)}":"")+(combat.Fortified?"     Iron Guard":""));
        }
        if(Time.time<noticeUntil)GUI.Label(new Rect(Screen.width*.5f-160,y-24,320,22),notice,key);
        GUI.color=saved;GUI.matrix=unscaled;
    }
}
