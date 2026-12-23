using UnityEngine;
using School=CastSchoolArms.School;

// The player's own view, the second half: everything the hands do besides swinging. A parry, a step aside, a blow taken, a spell,
// a bow drawn, a door, a bandage, a ladder. Each reads the clock that already runs it and only says what it looks like.
public sealed partial class FirstPersonViewModel
{
    float[] mainShape=FirstPersonArms.Loose,offShape=FirstPersonArms.Loose;
    // The second hand is doing something of its own and is not on the weapon.
    bool OffFree;
    int borrowed;
    // ---- What has just happened -------------------------------------------------------------------------------------------------
    float blockedAt=-1,hurtAt=float.NegativeInfinity;int deflected=-1,loosed=-1,missed;CombatPhase was;float phaseAt;
    float reached=-9,reachFor=.45f;string reaching="";
    static readonly System.Collections.Generic.HashSet<string> Low=new(){"Pickup","Drop","DepositLoot","Carve","Kneel"};
    // Named by LiveCharacterAnimation.PlayAction and by whatever has no clip on the body (a draught, a trap set down).
    public void Act(string what)
    {
        if(what is "Jump" or "Land" or "HitReact")return;
        reaching=what;reached=Time.time;reachFor=what=="Drink"?.85f:what=="Carve"?1.2f:what is "Throw"?.4f:.5f;
    }
    float Weigh=>main.shown?Held.weight:.05f;
    void Landed(Health who,int amount)
    {
        // The weapon meets something: it is stopped by it, and the hands feel that before they follow through.
        bool heavy=combat.ComboIndex<0 || combat.Attack!=null && combat.Attack.heavy;float f=(heavy?1.35f:.8f)*(combat.LastSignal=="Glanced"?1.5f:1);
        var way=move.kind==FirstPersonMove.Kind.Cut?new Vector3(Mathf.Cos(move.way*Mathf.Deg2Rad),Mathf.Sin(move.way*Mathf.Deg2Rad),0):Vector3.forward;
        motion.Jar(-way*.62f*f+Vector3.back*.16f*f,new Vector3(way.y*130,-way.x*115,Mathf.Sin(Time.time*37)*24)*f);
    }
    void Struck(Collider what,Vector3 at)
    {
        if(what && what.GetComponentInParent<Health>())return;
        var way=move.kind==FirstPersonMove.Kind.Cut?new Vector3(Mathf.Cos(move.way*Mathf.Deg2Rad),Mathf.Sin(move.way*Mathf.Deg2Rad),0):Vector3.forward;
        motion.Jar(-way*1.1f+Vector3.back*.35f,new Vector3(way.y*260,-way.x*230,Mathf.Sin(Time.time*37)*60));
    }
    MeleeContact heard;
    void Feel()
    {
        if(heard!=combat.Contact){if(heard!=null)heard.Ground-=Struck;heard=combat.Contact;if(heard!=null)heard.Ground+=Struck;}
        if(combat.Phase!=was){was=combat.Phase;phaseAt=Time.time;}
        if(deflected<0)deflected=combat.Deflections;
        if(combat.Deflections!=deflected){deflected=combat.Deflections;motion.Jar(new Vector3(-.35f,.40f,-1.1f),new Vector3(-300,120,270));}
        else if(combat.BlockedAt!=blockedAt && blockedAt>-2)
        {
            // A blow on the guard drives it back at the face, more on a light one.
            if(combat.BlockedAt>0)motion.Jar(new Vector3(.30f,-.55f,-2.6f),new Vector3(-340,130,210));
        }
        blockedAt=combat.BlockedAt;
        var react=HitReaction.Of(combat);
        if(react && react.LastAt!=hurtAt)
        {
            if(hurtAt>0 || react.LastAt>0)
            {
                float f=react.Last switch{HitOutcome.Absorbed=>.6f,HitOutcome.Glancing=>.9f,HitOutcome.Moderate=>1.9f,HitOutcome.Heavy=>2.4f,HitOutcome.Devastating=>2.8f,_=>0};
                var from=react.LastLocal;
                if(f>0)motion.Jar(new Vector3(-from.x*.75f,-.55f,-from.z*.60f)*f,new Vector3(150,from.x*150,-from.x*190)*f);
            }
            hurtAt=react.LastAt;
        }
        var arts=Arts;
        if(arts)
        {
            if(loosed<0)loosed=arts.Loosed;
            if(arts.Loosed!=loosed){loosed=arts.Loosed;motion.Jar(Held.joined?new Vector3(0,.16f,-.75f):new Vector3(-.05f,.06f,.32f),Held.joined?new Vector3(-90,0,20):new Vector3(28,-20,-40));}
        }
    }
    static float Hump(float t,float up,float down)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t/up))*Mathf.SmoothStep(0,1,Mathf.Clamp01((1-t)/down));

    // ---- Laid over the hold ----------------------------------------------------------------------------------------------------------
    void Actions(ref FirstPersonPose p,float dt)
    {
        Feel();
        OffFree=false;var h=Held;
        bool fight=combat.Ready && h.fists && combat.Blend>.35f;
        mainShape=offShape=fight?FirstPersonArms.Fist:FirstPersonArms.Loose;
        float t=combat.ExtraPose!=null?combat.ExtraTime:1;
        switch(combat.Phase)
        {
            case CombatPhase.Parry:
            {
                // Out to meet the blow and turned across it, then back.
                float k=Hump(t,.22f,.6f);
                p=FirstPersonPose.Mix(p,h.guard,k);
                p.grip+=new Vector3(-.035f,.03f,.075f)*k;p.turn=Quaternion.AngleAxis(-22*k,Vector3.forward)*p.turn;
                if(off.shown && combat.Contact.Shielding){p.off=Vector3.Lerp(p.off,ViewHandlings.ShieldGuard.off+new Vector3(-.03f,.02f,.10f),k);p.offTurn=Quaternion.Slerp(p.offTurn,ViewHandlings.ShieldGuard.offTurn,k);}
                break;
            }
            case CombatPhase.Dodge:
            {
                // The body goes and the hands are left a little behind it, drawn in.
                float k=Hump(t,.18f,.65f);var way=combat.DodgeLine;
                var d=new Vector3(-way.x*.055f,-.045f,-.05f-way.y*.03f)*k;
                p.grip+=d;p.off+=d;p.turn=Quaternion.Euler(6*k,-way.x*5*k,way.x*13*k)*p.turn;p.offTurn=Quaternion.Euler(6*k,0,way.x*9*k)*p.offTurn;
                break;
            }
            case CombatPhase.Feint:
            {
                float k=Hump(t,.12f,.8f);
                p.grip+=new Vector3(.035f,.03f,-.075f)*k;p.turn=Quaternion.Euler(-16*k,14*k,-10*k)*p.turn;
                break;
            }
            case CombatPhase.Stagger:
            {
                // Knocked open: the weapon hangs wide, then is gathered in again.
                float k=Hump(t,.10f,.55f),roll=Mathf.Sin(t*9)*(1-t);
                p.grip+=new Vector3(h.joined?.05f:.09f,-.12f,-.03f)*k+new Vector3(.012f*roll,0,0);p.turn=Quaternion.Euler(30*k,16*k,-34*k+6*roll)*p.turn;
                p.off+=new Vector3(-.05f,-.10f,-.02f)*k;
                break;
            }
            case CombatPhase.Recoil:
            {
                // Two blades met: thrown back the way it came.
                float k=Hump(t,.08f,.8f)*(combat.LastClash==ClashResult.Lost?1.5f:1);
                p.grip+=new Vector3(.06f,.07f,-.07f)*k;p.turn=Quaternion.Euler(-30*k,24*k,-26*k)*p.turn;
                break;
            }
            case CombatPhase.Landing:
            {
                float k=Hump(t,.12f,.8f);p.grip+=new Vector3(0,-.07f,-.02f)*k;p.off+=new Vector3(0,-.07f,-.02f)*k;p.turn=Quaternion.Euler(14*k,0,0)*p.turn;
                break;
            }
        }
        // Taken up: it comes from the hip into the hand's place.
        if(put>0 || stow>0)
        {
            put=Mathf.MoveTowards(put,0,dt/Mathf.Lerp(.30f,.40f,h.weight));float k=Mathf.Max(put,stow);k*=k*(3-2*k);
            p.grip+=new Vector3(.05f,-.36f,-.10f)*k;p.turn=Quaternion.Euler(-34*k,0,-30*k)*p.turn;
            if(h.joined)OffFree|=put>.45f && stow<=0;
        }
        if(putOff>0){putOff=Mathf.MoveTowards(putOff,0,dt/.30f);float k=putOff*putOff*(3-2*putOff);p.off+=new Vector3(-.05f,-.34f,-.10f)*k;p.offTurn=Quaternion.Euler(-30*k,0,26*k)*p.offTurn;}
        Shoot(ref p,dt);Cast(ref p,dt);Reach(ref p,dt);Climb(ref p);
        if(Hauling.Busy(combat)){p=FromBody(p);mainShape=offShape=FirstPersonArms.Hook;}
    }
    // A bow is pushed out toward the mark while the other hand brings the string back; a crossbow comes up to the eye.
    float stringed,putOff;Vector3 letGo;
    void Shoot(ref FirstPersonPose p,float dt)
    {
        var arts=Held.bow?Arts:null;
        aimed=arts?arts.AimShown:0;
        float want=arts && arts.Drawing?1:0;
        drawn=Mathf.MoveTowards(drawn,want,dt*(want>0?6:4.5f));
        stringed=Mathf.MoveTowards(stringed,want,dt*(want>0?9:10));
        if(!arts)return;
        float k=Mathf.SmoothStep(0,1,Mathf.Max(drawn,aimed));
        if(Held.joined)
        {
            p.grip=Vector3.Lerp(p.grip,new Vector3(.012f,-.118f,.35f),k);
            p.turn=Quaternion.Slerp(p.turn,FirstPersonPose.Turn(new Vector3(-.008f,.050f,1),Vector3.down),k);
            return;
        }
        float pull=arts.Charge*drawn;
        p.grip=Vector3.Lerp(p.grip,new Vector3(-.066f,-.215f,.58f+.02f*pull),k);
        p.turn=Quaternion.Slerp(p.turn,FirstPersonPose.Turn(new Vector3(-.26f,.96f,0),new Vector3(.036f,.030f,1)),k);
        // On the way to and from the string the free hand waits below it.
        p.off=Vector3.Lerp(p.off,new Vector3(-.15f,-.27f,.30f),k);p.offTurn=Quaternion.Slerp(p.offTurn,FirstPersonPose.Turn(new Vector3(.05f,.95f,.2f),new Vector3(.45f,0,.9f)),k);
        offShape=FirstPersonArms.Hook;
        // A tremble at full draw: it is a heavy thing to hold.
        if(arts.Charge>.9f){float s=Time.time*31;p.grip+=new Vector3(Mathf.Sin(s),Mathf.Sin(s*1.3f+1),0)*.0009f;}
    }
    // An arrow is nocked level with the top of the bow hand, where it rests, not at the middle of the string.
    // It is also drawn further here than the body's short arm draws it: back past the edge of the picture, clear of the mark.
    Vector3 Pulled(LineRenderer cord)
    {
        var at=cord.GetPosition(1);var back=at-(cord.GetPosition(0)+cord.GetPosition(cord.positionCount-1))*.5f;back.y=0;
        return at+back*(stringed*.28f)+Vector3.up*(stringed*.050f/Mathf.Max(.01f,main.shown.localScale.y));
    }
    // The string hand's place on the bow as it is drawn now.
    bool OnString(out Vector3 at)
    {
        at=default;
        if(stringed<=0 || !main.shown || !main.source || !main.source.TryGetComponent<LineRenderer>(out var cord) || cord.positionCount<3)return false;
        at=main.shown.localPosition+main.shown.localRotation*Vector3.Scale(Pulled(cord),main.shown.localScale);
        // The string leaves the fingers; the hand stays back where it let go, and comes down from there.
        if(Arts is WeaponArts w && w.Drawing)letGo=at;else at=letGo+new Vector3(.02f,-.03f,-.02f)*(1-stringed);
        return true;
    }

    // The arrow on the string: its nock where the fingers are, its shaft across the bow hand. It is gone the frame it is loosed, when the
    // real one is in the air. A crossbow shows its bolt lying in the groove as long as there is one to shoot.
    Transform nocked;string nockedFor;float nockEnd,nockTip;
    void Nock()
    {
        var arts=Held.bow && main.shown?Arts:null;var item=combat.Weapon;
        bool on=arts && item && !string.IsNullOrEmpty(item.ammo) && (Held.joined?arts.Arrows>0:arts.Drawing && stringed>.55f);
        if(!on){if(nocked)nocked.gameObject.SetActive(false);return;}
        if(nockedFor!=item.ammo)
        {
            if(nocked)Destroy(nocked.gameObject);nocked=null;nockedFor=item.ammo;
            ItemDefinition kind=null;
            foreach(var d in Resources.LoadAll<ItemDefinition>("Loadout"))if(d.id==item.ammo && d.equippedModel){kind=d;nocked=Instantiate(d.equippedModel,transform,false).transform;break;}
            if(!nocked)return;
            nocked.name="Arrow (own view)";
            foreach(var c in nocked.GetComponentsInChildren<Collider>())Destroy(c);
            foreach(var part in nocked.GetComponentsInChildren<Renderer>())part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var size=FirstPersonGrip.Of(kind,nocked,Vector3.forward,.01f);float s=Held.joined?Mathf.Min(1,.30f/Mathf.Max(.05f,size.top-size.bottom)):1;nocked.localScale=Vector3.one*s;nockEnd=size.bottom*s;nockTip=size.top*s;
        }
        if(!nocked)return;
        nocked.gameObject.SetActive(main.shown.gameObject.activeSelf);
        Vector3 from,along;
        if(Held.joined)
        {
            var way=main.shown.localRotation;along=way*Vector3.up;
            from=main.shown.localPosition+way*(new Vector3(main.grip.core.x,main.grip.top-(nockTip-nockEnd)-.02f,main.grip.core.z)-main.grip.edge*.034f);
        }
        else
        {
            if(!OnString(out from))return;
            // It rests on the hand that holds the bow, on the side away from the string arm.
            var rest=arms.Right.wristAt+arms.Right.handTurn*(arms.Right.knuckles-arms.Right.wrist)+Shown.turn*new Vector3(-.012f,.052f,.01f);
            along=(rest-from).normalized;
        }
        nocked.localRotation=Quaternion.FromToRotation(Vector3.up,along);nocked.localPosition=from-along*nockEnd;
    }

    // ---- Spells ---------------------------------------------------------------------------------------------------------------------------
    // The places and the timing are the body's own (CastSchoolArms), brought into the view: the same school reads the same from
    // inside and from outside.
    float castLead,castBoth;
    static Vector3 Gesture(Vector3 place,int side)
    {
        float s=side==0?-1:1;
        return new Vector3(s*(.135f+Mathf.Clamp(place.x,-.6f,.9f)*.20f),-.155f+Mathf.Clamp(place.y,-.65f,.75f)*.20f,Mathf.Lerp(.36f,.64f,Mathf.InverseLerp(-.1f,1,place.z)));
    }
    void Cast(ref FirstPersonPose p,float dt)
    {
        var g=combat.CastGesture;var arms=live && live.Gait!=null?live.Gait.SchoolArms:null;
        float w=Mathf.Max(g!=null?g.Weight:0,arms!=null?arms.Weight:0);
        bool any=w>.02f && combat.Attack==null;
        var kind=g!=null?g.Style:CastPose.Kind.Hand;
        castLead=Mathf.MoveTowards(castLead,any?1:0,dt*(any?8:4.5f));
        var school=arms!=null?arms.Showing:School.None;
        int side=arms!=null && school!=School.None?arms.Side:kind is CastPose.Kind.Hand or CastPose.Kind.Symbol?0:1;
        bool both=any && kind!=CastPose.Kind.Both && CastSchoolArms.TwoHanded(school) && (side==0?!main.shown:!off.shown && !Held.joined);
        castBoth=Mathf.MoveTowards(castBoth,both?1:0,dt*7);
        if(castLead<=0)return;
        bool released=arms!=null && school!=School.None?arms.Released:g.Showing.EndsWith("Release");
        float along=arms!=null?arms.Along:0;
        if(any)
        {
            var place=school!=School.None?CastSchoolArms.Place(school,true,released,along,0,Time.time):released?new Vector3(-.1f,.1f,.95f):new Vector3(.1f,.05f,.45f);
            leadAt=Vector3.Lerp(leadAt,Gesture(place,side),leadSet?1-Mathf.Exp(-(released?26:13)*dt):1);leadSet=true;leadSide=side;open=Mathf.MoveTowards(open,released?1:0,dt*(released?11:5));
            otherAt=Gesture(CastSchoolArms.Place(school,false,released,along,0,Time.time),1-side);
            if(school==School.Divine)otherAt=Gesture(CastSchoolArms.Place(school,true,released,along,0,Time.time),1-side);
            castSchool=school;
        }
        else leadSet=false;
        float k=Mathf.SmoothStep(0,1,castLead);
        bool holds=leadSide==1?main.shown:off.shown;
        if(holds)
        {
            // A staff, a wand, a symbol: lifted in the gathering, then given toward the mark.
            var up=Vector3.Lerp(new Vector3(leadSide==1?-.10f:.10f,.98f,-.02f),new Vector3(leadSide==1?-.10f:.12f,.74f,.66f),open);
            if(leadSide==1)
            {
                bool shaft=main.grip!=null && main.grip.top-main.grip.hi>.45f || Held.joined;
                var at=shaft?Vector3.Lerp(Held.ready.grip,leadAt,.45f)+new Vector3(0,.03f,0):leadAt;
                // A book is short and broad: it is brought in and up, or its hand would hide it at the edge of the picture.
                if(combat.Weapon && combat.Weapon.conduit==ConduitKind.Grimoire){at.x=Mathf.Min(at.x,.165f);at.y=Mathf.Max(at.y,-.150f);at.z=Mathf.Max(at.z,.46f);}
                p.grip=Vector3.Lerp(p.grip,at,k);p.turn=Quaternion.Slerp(p.turn,FirstPersonPose.Turn(up,Held.ready.Front),k);
            }
            else{p.off=Vector3.Lerp(p.off,leadAt,k);p.offTurn=Quaternion.Slerp(p.offTurn,FirstPersonPose.Turn(up,new Vector3(.4f,-.2f,.85f)),k);}
        }
        else Bare(ref p,leadSide,leadAt,k,open);
        if(castBoth>0)Bare(ref p,1-leadSide,otherAt,Mathf.SmoothStep(0,1,castBoth),open);
        if(leadSide==0 && k>.15f && Held.joined)OffFree=true;
    }
    Vector3 leadAt,otherAt;bool leadSet;int leadSide;float open;School castSchool;
    void Bare(ref FirstPersonPose p,int side,Vector3 at,float k,float given)
    {
        float s=side==0?-1:1;Vector3 thumb,way;Vector3 thumb2=new(-s,.18f,.05f),way2=new(-s*.12f,.80f,.58f);
        // Gathering: the palm turned up and in, the fingers round what is being made. Given: the palm to the mark.
        thumb=new Vector3(s*.35f,.72f,-.35f);way=new Vector3(-s*.35f,.42f,.84f);
        switch(castSchool)
        {
            case School.Healing:thumb2=new Vector3(s*.9f,.25f,.1f);way2=new Vector3(-s*.15f,.2f,.95f);break;
            case School.Divine:thumb=new Vector3(s*.6f,.4f,-.5f);way=new Vector3(s*.1f,.9f,.35f);thumb2=new Vector3(s*.7f,.3f,-.5f);way2=new Vector3(s*.35f,.85f,.3f);break;
            case School.Defence:thumb=thumb2=new Vector3(-s*.15f,.35f,-.9f);way=way2=new Vector3(-s*.55f,.80f,.15f);break;
            case School.Gravity:case School.Summoning:thumb2=new Vector3(-s,.05f,.1f);way2=new Vector3(-s*.1f,-.15f,.98f);break;
            case School.Dark:thumb=new Vector3(-s*.5f,.5f,.4f);way=new Vector3(-s*.35f,.75f,.45f);break;
        }
        var turn=Quaternion.Slerp(FirstPersonPose.Turn(thumb,way),FirstPersonPose.Turn(thumb2,way2),given);
        var shape=given<.5f?castSchool==School.Dark?FirstPersonArms.Hook:FirstPersonArms.Spell:castSchool is School.Healing?FirstPersonArms.Palm:FirstPersonArms.Flat;
        if(side==1){p.grip=Vector3.Lerp(p.grip,at,k);p.turn=Quaternion.Slerp(p.turn,turn,k);if(k>.3f)mainShape=shape;}
        else{p.off=Vector3.Lerp(p.off,at,k);p.offTurn=Quaternion.Slerp(p.offTurn,turn,k);if(k>.3f)offShape=shape;}
    }

    // ---- Things done with the hands -----------------------------------------------------------------------------------------------------
    // A left hand that is full puts by what it holds, does the work empty, and takes it up again: 0 in the hand, 1 put by. Only what is
    // seen: the shield or the torch is still carried, and a guard brings it back at once.
    float aside;bool OffAway=>aside>=.5f;
    float reach,tend;Vector3 reachAt=new(-.05f,-.12f,.58f);PlayerAttack hands;
    void Reach(ref FirstPersonPose p,float dt)
    {
        if(!hands)hands=combat.GetComponent<PlayerAttack>();
        var care=BandageAction.Of(combat);
        bool tends=care && care.Busy;
        tend=Mathf.MoveTowards(tend,tends?1:0,dt*4);
        var live=InteractionHands.Live;bool own=DungeonParty.Local<PlayerAttack>()==hands;
        bool holds=own && live && live.Focus && live.Progress>0 || hands && hands.UsingDoor;
        float since=Time.time-reached;bool acts=since<reachFor;
        reach=Mathf.MoveTowards(reach,holds || acts?1:0,dt*(holds || acts?6.5f:4));
        // The hand with nothing in it does the work; with both full the off hand does it with what it has.
        int side=!main.shown && off.shown || !main.shown?1:0;float s=side==0?-1:1;
        bool laden=side==0 && (off.shown || twin.shown),busy=combat.Guarding || combat.Attack!=null;
        aside=Mathf.MoveTowards(aside,laden && (holds || acts) && !busy?1:0,dt/(busy?.10f:.18f));
        if(aside>0){float sink=1-Mathf.Abs(aside*2-1);p.off+=new Vector3(-.05f,-.34f,-.06f)*(sink*sink*(3-2*sink));}
        if(reach>0)
        {
            var at=new Vector3(s*.04f,-.115f,.60f);Vector3 thumb=new(-s*.45f,.85f,.1f),way=new(-s*.12f,.12f,.98f);var shape=FirstPersonArms.Palm;
            if(holds && live && live.Focus)
            {
                var v=view.transform.InverseTransformPoint(live.Focus.transform.position);
                if(v.z>.2f)at+=new Vector3(Mathf.Clamp(v.x/v.z*.5f,-.12f,.12f),Mathf.Clamp(v.y/v.z*.45f,-.14f,.08f),0);
                // Working at it: small turns of the wrist.
                float work=Time.time*7;at+=new Vector3(Mathf.Sin(work)*.006f,Mathf.Sin(work*1.7f)*.005f,0);thumb=Quaternion.AngleAxis(Mathf.Sin(work)*13,Vector3.forward)*thumb;shape=FirstPersonArms.Hook;
            }
            else if(acts)
            {
                float t=since/reachFor;
                if(Low.Contains(reaching)){at=new Vector3(s*.05f,-.235f,.56f);thumb=new Vector3(-s*.9f,.3f,.1f);way=new Vector3(-s*.05f,-.55f,.82f);}
                else if(reaching=="Drink")
                {
                    flaskSide=side;float up=Hump(t,.4f,.4f);at=Vector3.Lerp(new Vector3(s*.16f,-.20f,.42f),new Vector3(s*.045f,-.105f,.30f),up);
                    // The bottle is tipped back as it comes to the mouth.
                    thumb=new Vector3(-s*.2f,.9f-.35f*up,.1f-.85f*up);way=new Vector3(-s*.75f,.1f+.45f*up,.35f);
                }
                else if(reaching=="Throw"){at=Vector3.Lerp(new Vector3(s*.24f,.02f,.30f),new Vector3(s*.03f,-.02f,.66f),t*2);thumb=new Vector3(-s*.8f,.4f,-.2f);way=new Vector3(0,.4f,.9f);}
                shape=t<.42f && reaching!="Drink"?FirstPersonArms.Palm:FirstPersonArms.Hook;
            }
            reachAt=Vector3.Lerp(reachAt,at,reach>.98f?1-Mathf.Exp(-14*dt):1);
            float k=Mathf.SmoothStep(0,1,reach);bool full=side==0?laden && !OffAway:main.shown;if(laden)k*=Mathf.SmoothStep(0,1,aside*2-1);
            if(side==0){OffFree|=k>.05f;p.off=Vector3.Lerp(p.off,reachAt,k);if(!full){p.offTurn=Quaternion.Slerp(p.offTurn,FirstPersonPose.Turn(thumb,way),k);offShape=shape;}}
            else{p.grip=Vector3.Lerp(p.grip,reachAt,k);if(!full){p.turn=Quaternion.Slerp(p.turn,FirstPersonPose.Turn(thumb,way),k);mainShape=shape;}}
            // The armed hand stands aside for it.
            if(side==0 && main.shown){p.grip+=new Vector3(.045f,-.05f,-.03f)*k;p.turn=Quaternion.Euler(0,10*k,-9*k)*p.turn;}
        }
        if(tend>0)
        {
            // One forearm held across, the other hand going round it.
            float k=Mathf.SmoothStep(0,1,tend),round=Time.time*6.5f;OffFree=true;
            p.off=Vector3.Lerp(p.off,new Vector3(.055f,-.165f,.42f),k);p.offTurn=Quaternion.Slerp(p.offTurn,FirstPersonPose.Turn(new Vector3(-.1f,.8f,.6f),new Vector3(.88f,.1f,.15f)),k);offShape=FirstPersonArms.Loose;
            if(!main.shown)
            {
                p.grip=Vector3.Lerp(p.grip,new Vector3(-.02f+Mathf.Sin(round*.23f)*.02f,-.165f+Mathf.Cos(round)*.045f,.40f+Mathf.Sin(round)*.045f),k);
                p.turn=Quaternion.Slerp(p.turn,FirstPersonPose.Turn(new Vector3(-.5f,.4f,.7f),new Vector3(-.7f,.1f+.5f*Mathf.Cos(round),.3f)),k);mainShape=FirstPersonArms.Hook;
            }
            else{p.grip+=new Vector3(.07f,-.12f,-.05f)*k;p.turn=Quaternion.Euler(14*k,14*k,-14*k)*p.turn;}
        }
    }
    // Hand over hand on the rungs: a hand on a rung stays on it while the body goes past, then goes up to the next.
    void Climb(ref FirstPersonPose p)
    {
        if(!motor.Climbing)return;
        const float Step=.6f;OffFree=true;
        for(int side=0;side<2;side++)
        {
            float s=side==0?-1:1,u=Mathf.Repeat(motor.ClimbHeight/Step+(side==0?0:.5f),1),y=u<.62f?Mathf.Lerp(.10f,-.21f,u/.62f):Mathf.Lerp(-.21f,.10f,Mathf.SmoothStep(0,1,(u-.62f)/.38f));
            float away=u<.62f?0:Mathf.Sin((u-.62f)/.38f*Mathf.PI)*.05f;
            var at=new Vector3(s*.125f,y,.50f-away);var turn=FirstPersonPose.Turn(new Vector3(-s,.05f,0),new Vector3(0,.35f,.93f));
            if(side==0){p.off=at;p.offTurn=turn;offShape=away>.01f?FirstPersonArms.Loose:FirstPersonArms.Hook;}
            else if(!main.shown){p.grip=at;p.turn=turn;mainShape=away>.01f?FirstPersonArms.Loose:FirstPersonArms.Hook;}
            else p.grip+=new Vector3(.05f,-.12f,-.06f);
        }
    }

    // ---- Walls -------------------------------------------------------------------------------------------------------------------------------
    // A long weapon is drawn in and stood up before it reaches a wall. What it can strike is not asked here and does not change.
    readonly RaycastHit[] ahead=new RaycastHit[12];float near,walled;
    void Wall(ref FirstPersonPose p,float dt)
    {
        float want=first?0:walled;
        if(first && main.shown && main.grip!=null)
        {
            var tip=p.grip+p.turn*Vector3.up*Mathf.Max(.1f,Mathf.Min(main.grip.top-bodyAt,1.5f));
            Vector3 eye=view.transform.position,to=transform.TransformPoint(tip)-eye;float far=to.magnitude+.06f;
            int n=Physics.SphereCastNonAlloc(eye,.05f,to/Mathf.Max(.01f,far-.06f),ahead,far,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)
            {
                var c=ahead[i].collider;
                if(c.transform.IsChildOf(combat.transform) || c.attachedRigidbody && !c.attachedRigidbody.isKinematic || c.GetComponentInParent<Health>())continue;
                want=Mathf.Max(want,1-ahead[i].distance/far);
            }
        }
        walled=want;want=Mathf.Clamp01(want*1.25f);
        near=Mathf.Lerp(near,want,1-Mathf.Exp(-(want>near?16:7)*dt));
        if(near<.004f)return;
        bool strikes=combat.Attack!=null;float k=near;
        p.grip+=new Vector3(.02f,-.035f,-.13f)*k;if(Held.joined || off.shown)p.off+=new Vector3(0,-.02f,-.08f)*k;
        if(!strikes)p.turn=Quaternion.Slerp(p.turn,FirstPersonPose.Turn(new Vector3(-.12f,.97f,.02f),p.Front),Mathf.Clamp01(k*1.15f));
    }

    // ---- Lent out ----------------------------------------------------------------------------------------------------------------------------
    // By the fire the seated body's hands are shown as they are, holding what it holds: from and turn bring the world into the view.
    public void Borrow(Vector3 from,Quaternion turn,float scale,Vector3 shift)
    {
        if(arms==null || !combat)return;
        borrowed=2;var half=new Vector2(worldLens*view.aspect,worldLens);
        for(int s=0;s<2;s++)
        {
            var a=arms.Of(s);var hand=turn*bodyHands.Turn(s)*Quaternion.Inverse(Quaternion.LookRotation(a.fingers,a.back));
            FirstPersonArms.Handle(a,.012f,8,out var mid,out _);
            var at=turn*(bodyHands.Fist(s)-from)*scale+shift;
            for(int d=0;d<5;d++)for(int j=0;j<3;j++)a.bend[d,j]=a.want[d,j]=bodyHands.Bend(s,d,j)*(d==0?.6f:1);
            Arm(a,at-hand*(mid-a.wrist),hand,half,Time.deltaTime);
        }
    }
}

// Where the shown hands and blades are in the world, for what is drawn on them: a blade's trail, sparks along an edge, a spell in the hand.
// A point at its own full distance from the eye, on the line on which it is seen.
public sealed partial class FirstPersonViewModel
{
    static FirstPersonViewModel current;
    public static FirstPersonViewModel Of(Component who)=>current && current.isActiveAndEnabled && current.combat && who && who.transform==current.combat.transform && current.arms!=null && current.arms.Skin.enabled?current:null;
    Vector3 InWorld(Vector3 p){float k=transform.localScale.x/Near;return view.transform.TransformPoint(new Vector3(p.x*k,p.y*k,p.z));}
    public static bool OnBlade(Transform model,float along,out Vector3 at)
    {
        at=default;var v=current;if(!v || !v.isActiveAndEnabled || !model)return false;
        var c=v.main.source==model?v.main:v.twin.source==model?v.twin:null;
        // What is worn on the fist goes on from the knuckles.
        if(c!=null && c==v.main && !c.shown && v.Held.fists && v.arms.Right.settled){var a=v.arms.Right;at=v.InWorld(a.wristAt+a.handTurn*(a.fingers*(.085f+Mathf.Clamp(along,0,.34f))));return true;}
        if(c==null && v.combat.Contact?.OtherFist==model && v.Held.fists && v.arms.Left.settled){var a=v.arms.Left;at=v.InWorld(a.wristAt+a.handTurn*(a.fingers*(.085f+Mathf.Clamp(along,0,.34f))));return true;}
        if(c==null || !c.shown || !c.shown.gameObject.activeInHierarchy)return false;
        at=v.InWorld(c.shown.localPosition+c.shown.localRotation*(Vector3.up*along));return true;
    }
    // The hand that casts, or the head of the staff it holds.
    // What gathers in the hand stays in the hand as it rises, and is as small as the hand is near.
    SpellVisual gathering;
    public static void Ride(SpellVisual e,Vector3 at)
    {
        if(!current || !current.Casting(out var mine) || (mine-at).sqrMagnitude>.0004f)return;
        current.gathering=e;e.transform.localScale=Vector3.one*.5f;
    }
    public static Vector3 Beyond(Vector3 at)
    {
        if(!current || !current.view || current.arms==null || !current.arms.Skin.enabled)return Vector3.zero;
        var eye=current.view.transform;return (at-eye.position).sqrMagnitude<1.1f?eye.TransformPoint(new Vector3(0,.35f,1.15f))-at:Vector3.zero;
    }
    void Gathered(){Flask();if(gathering && Casting(out var at))gathering.transform.position=at;}
    public bool Casting(out Vector3 at)
    {
        at=default;if(arms==null)return false;
        int side=castLead>0?leadSide:combat.CastGesture!=null && combat.CastGesture.Style is CastPose.Kind.Hand or CastPose.Kind.Symbol?0:1;var c=side==1?main:off;var a=arms.Of(side);
        if(!a.settled)return false;
        at=c.shown && c.item && CastPose.Catalyst(c.item) && c.grip!=null && c.grip.handle?c.shown.localPosition+c.shown.localRotation*(c.grip.Lean==Quaternion.identity?new Vector3(0,Mathf.Min(c.grip.top-.05f,.75f),0):c.grip.Real(c.grip.On(c.grip.top-.05f)))
            :a.wristAt+a.handTurn*(a.fingers*.10f-a.back*.05f);
        // Never out of the picture: what leaves the hand is seen to leave it.
        at.z=Mathf.Max(at.z,.35f);at=InWorld(at);return true;
    }
}
