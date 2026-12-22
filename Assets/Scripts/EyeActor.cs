using System.Collections.Generic;
using UnityEngine;

// Moves the drawn face (Face_Drawn): reads what this player is doing, lets EyeMind decide, and redraws the eyes with EyeRig.
// WornLook puts it on after dressing the body. It rebuilds the face's own mesh on the face's own renderer, so whatever hides
// the look from its wearer's camera hides the eyes too. Presentation only: nothing here is read by gameplay.
[DefaultExecutionOrder(10960)]
public sealed class EyeActor : MonoBehaviour
{
    public const string Piece="Face_Drawn";
    static bool warned;
    public EyeMind Mind {get;private set;}
    public EyeSense Sense=EyeSense.Calm;
    // Set by the mirror while it is open: the eyes look at whoever is choosing.
    public static Transform Watch;
    readonly EyeRig rig=new EyeRig();
    EyeStyle style;Color iris;bool hooded,lit;
    Mesh mesh;Renderer body;MaterialPropertyBlock paint;Material tinted;
    Vector3 ahead,across,above;                     // the face's own axes, in this piece's space
    Health life;CombatController combat;HitReaction hits;AbilityCaster caster;PlayerAttack player;Inventory bag;
    StarterAssets.FirstPersonController mover;CharacterController feet;Transform leftHand,rightHand;
    float landedAt=-99,lootAt=-99,lootWorth,nextScan;int worth;Health threat;Vector3 lastAhead;

    // The one call the game makes, at the end of WornLook.Dress.
    public static void Wear(WornLook on,Appearance.Look look)
    {
        foreach(var piece in on.Worn)
        {
            if(!piece || piece.name!="Look "+Piece)continue;
            var filter=piece.GetComponentInChildren<MeshFilter>();
            if(!filter || !filter.sharedMesh)return;
            if(!filter.sharedMesh.isReadable)
            {
                if(!warned)Debug.LogWarning("EYES "+Piece+" cannot be read; run AppearanceBuild.Build. The face stays still.");
                warned=true;return;
            }
            var actor=filter.gameObject.AddComponent<EyeActor>();
            if(!actor.Begin(on,filter,look))Destroy(actor);
            return;
        }
    }
    bool Begin(WornLook on,MeshFilter filter,Appearance.Look look)
    {
        var source=filter.sharedMesh;body=filter.GetComponent<Renderer>();
        var had=body.sharedMaterials;int white=-1,ink=-1,brow=-1;
        for(int i=0;i<had.Length && i<source.subMeshCount;i++)
        {
            string n=had[i]?had[i].name:"";
            if(n.StartsWith("EyeWhite"))white=i;else if(n.StartsWith("Ink"))ink=i;else if(n.StartsWith("Hair"))brow=i;
        }
        if(white<0 || ink<0 || brow<0 || !rig.Read(source.vertices,source.GetTriangles(white),source.GetTriangles(brow)))
        {Debug.LogWarning("EYES "+Piece+" does not have two whites and two brows; the face stays still.");return false;}
        var a=rig.eyes[0];var b=rig.eyes[1];
        ahead=(a.forward+b.forward).normalized;across=(b.centre-a.centre).normalized;above=(a.up+b.up).normalized;

        style=new EyeStyle{eyes=look.eyes,brow=look.brows,pupil=look.pupil};
        if(look.head.StartsWith("Helm_"))style.brow=EyeStyle.NoBrow;      // the rim sits where the brows are (armour helmets: LookLayers)
        hooded=look.head.StartsWith("Hood_") || look.head=="Hat_Pointed" || look.head=="Hat_Wide";iris=Appearance.EyeColours[look.eyeColour].colour;

        mesh=new Mesh{name="Eyes"};mesh.MarkDynamic();mesh.subMeshCount=EyeRig.Parts;
        var skin=on.Skin.sharedMaterial;
        tinted=new Material(had[ink]){name="Iris"};tinted.SetColor("_BaseColor",iris);tinted.SetColor("_Color",iris);
        var six=new Material[EyeRig.Parts];
        six[EyeRig.White]=six[EyeRig.Glint]=had[white];six[EyeRig.Ink]=had[ink];six[EyeRig.Iris]=tinted;six[EyeRig.Lid]=skin;six[EyeRig.Brow]=had[brow];
        paint=new MaterialPropertyBlock();
        Mind=new EyeMind(on.GetInstanceID());
        Draw(Mind.Now);
        filter.sharedMesh=mesh;body.sharedMaterials=six;

        life=on.GetComponent<Health>();combat=on.GetComponent<CombatController>();caster=on.GetComponent<AbilityCaster>();
        player=on.GetComponent<PlayerAttack>();bag=on.GetComponent<Inventory>();feet=on.GetComponent<CharacterController>();
        mover=on.GetComponent<StarterAssets.FirstPersonController>();
        foreach(var bone in on.Skin.bones)if(bone){if(bone.name=="LeftHand")leftHand=bone;else if(bone.name=="RightHand")rightHand=bone;}
        if(combat)combat.Hit+=Landed;
        if(player)player.AnimationAction+=Did;
        if(bag){worth=Worth();bag.Changed+=Counted;}
        return true;
    }
    void OnDestroy()
    {
        if(combat)combat.Hit-=Landed;
        if(player)player.AnimationAction-=Did;
        if(bag)bag.Changed-=Counted;
        // The pack's preview figure is a clone that shows this same mesh, and lasts up to 4 s after it was last looked at.
        if(mesh)Destroy(mesh,6);
        if(tinted)Destroy(tinted,6);
    }
    void Landed(Health target,int amount){if(combat.Attack!=null && combat.Attack.heavy)landedAt=Time.time;}
    // Changed comes before "Pickup", so the difference in the bag's worth is ready when the pickup is announced.
    int gained;
    int Worth(){int n=0;foreach(var i in bag.items)if(i!=null)n+=i.TotalValue;return n;}
    void Counted(){int now=Worth();gained=now-worth;worth=now;}
    void Did(string action)
    {
        if(action!="Pickup")return;
        lootAt=Time.time;lootWorth=Mathf.Clamp01(gained/100f);gained=0;
    }

    void LateUpdate()
    {
        if(!mesh)return;
        // The turn of the head is measured even when nobody sees it, so a blink is not saved up.
        var now=transform.TransformDirection(ahead);
        float turn=lastAhead==Vector3.zero || Time.deltaTime<=0?0:Vector3.Angle(lastAhead,now)/Time.deltaTime;
        lastAhead=now;
        Read(turn);
        var pose=Mind.Step(Sense,Time.deltaTime);
        if(!body.isVisible)return;
        Draw(pose);
    }
    // For a picture of this face taken while no camera sees the wearer (DeathPortrait): the eyes as they are this moment.
    public void Redraw(){if(mesh)Draw(Mind.Now);}
    void Read(float turn)
    {
        var s=EyeSense.Calm;s.headTurn=turn;
        s.dead=life && life.IsDead;s.health=life?life.HealthPercent:1;
        bool menu=Watch;
        s.aim=menu?Toward(Watch.position):player && player.playerCamera?Along(player.playerCamera.transform.forward):Vector2.zero;
        if(!menu)
        {
            if(!hits && life)hits=life.GetComponent<HitReaction>();     // added by the first blow
            if(hits)
            {
                s.hitAge=hits.Last==HitOutcome.Blocked || hits.Last==HitOutcome.Parried?99:Time.time-hits.LastAt;
                s.hitFrom=new Vector2(Vector3.Dot(life.transform.TransformDirection(hits.LastLocal),transform.TransformDirection(across).normalized),0);
                s.hitWeight=hits.Last>=HitOutcome.Heavy?1:hits.Last==HitOutcome.Moderate?.6f:.3f;
            }
            s.landedAge=Time.time-landedAt;s.lootAge=Time.time-lootAt;s.lootWorth=lootWorth;s.loot=new Vector2(.12f,-.95f);
            if(combat)
            {
                var p=combat.Phase;
                s.charging=p==CombatPhase.Charging;s.winding=p==CombatPhase.Startup;s.swinging=p==CombatPhase.Active;
                s.guarding=p==CombatPhase.Blocking || p==CombatPhase.Parry || combat.Guarding;
            }
            if(s.guarding)
            {
                if(Time.time>=nextScan){nextScan=Time.time+.25f;threat=Threat();}
                if(threat){s.threatened=true;s.threat=Toward(threat.transform.position+Vector3.up*1.2f);}
            }
            if(caster)
            {
                var stage=caster.Stage;var spell=caster.Pending;
                s.casting=spell!=null && spell.category!=AbilityCategory.Martial && stage!=CastStage.None && stage!=CastStage.Recovery;
                if(s.casting)
                {
                    s.school=spell.tint;
                    var hand=!leftHand?rightHand:!rightHand?leftHand:leftHand.position.y>rightHand.position.y?leftHand:rightHand;   // the raised one
                    if(hand)s.hand=Toward(hand.position);
                }
            }
            if(mover)
            {
                var v=feet?feet.velocity:Vector3.zero;v.y=0;
                s.moving=v.magnitude>.3f;s.low=mover.IsLow;s.sprinting=!mover.IsLow && v.magnitude>mover.MoveSpeed+.4f;
            }
        }
        Sense=s;
    }
    // Whoever is hunting this player and is closest, within reach of mattering.
    Health Threat()
    {
        Health best=null;float near=100;
        foreach(var h in Health.Active)
        {
            if(!h || h.IsDead || !h.TryGetComponent<MonsterBrain>(out var brain) || brain.Target!=life)continue;
            float d=(h.transform.position-life.transform.position).sqrMagnitude;
            if(d<near){near=d;best=h;}
        }
        return best;
    }
    Vector2 Toward(Vector3 world)=>Along(world-transform.TransformPoint((rig.eyes[0].centre+rig.eyes[1].centre)*.5f));
    // A direction in the world as a place on the eye. 38 degrees off the face's own line is as far as an eye turns.
    Vector2 Along(Vector3 world)
    {
        var d=transform.InverseTransformDirection(world).normalized;
        float x=Vector3.Dot(d,across),y=Vector3.Dot(d,above),z=Vector3.Dot(d,ahead);
        return new Vector2(Mathf.Clamp(Mathf.Atan2(x,Mathf.Max(.05f,z))*Mathf.Rad2Deg/38,-1,1),Mathf.Clamp(Mathf.Atan2(y,Mathf.Max(.05f,z))*Mathf.Rad2Deg/38,-1,1));
    }
    void Draw(EyePose pose)
    {
        if(hooded)pose.browLift=Mathf.Min(pose.browLift,0);      // a raised brow would meet the cloth or the brim
        rig.Build(pose,style);
        mesh.Clear();mesh.SetVertices(rig.vertices);mesh.subMeshCount=EyeRig.Parts;
        for(int i=0;i<EyeRig.Parts;i++)mesh.SetTriangles(rig.triangles[i],i);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        // A cast colours the pupils over the top; otherwise the material shows, and a damage flash with it.
        if(pose.tint<.02f){if(lit)body.SetPropertyBlock(null,EyeRig.Iris);lit=false;return;}
        lit=true;var c=Color.Lerp(iris,pose.colour,pose.tint*.85f);
        paint.SetColor("_BaseColor",c);paint.SetColor("_Color",c);
        body.SetPropertyBlock(paint,EyeRig.Iris);
    }
}
