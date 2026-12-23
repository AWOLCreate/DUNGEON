using System.Collections.Generic;
using UnityEngine;

public sealed class LiveCharacterAnimation : MonoBehaviour
{
    Animator animator;
    Health health;
    CharacterController controller;
    PlayerAttack attack;
    SkinnedMeshRenderer[] skins;
    readonly List<Rigidbody> bodies=new List<Rigidbody>();
    readonly List<Collider> colliders=new List<Collider>();
    Transform[] bones;
    Vector3[] positions;
    Quaternion[] rotations;
    bool dead, grounded, initialized;
    float cancelAt;
    Transform visualOffset;
    DungeonGait gait;
    // The pose writer, for trials and the first-person arms (what it last applied).
    public DungeonGait Gait=>gait;
    public float ContactPhase=>gait?.ContactPhase??0;
    public float GaitPhase => gait?.Phase ?? 0;
    public string DebugPose => dead?"Ragdoll":gait?.DebugPose;
    public bool IsRagdoll => dead;
    public int BodyCount => bodies.Count;

    // The skeleton of the body that is seen. In some scenes the player also carries the older scene figure, undrawn and left standing
    // where it was, and a plain search finds that one first: gear and holds would follow it instead of the body.
    public static Animator Seen(Component on)
    {
        var owned=on.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        var a=owned?owned.GetComponentInChildren<Animator>():null;
        return a?a:on.GetComponentInChildren<Animator>();
    }
    public static void Install(GameObject player)
    {
        if(player.GetComponent<LiveCharacterAnimation>())return;
        var prefab=Resources.Load<GameObject>("DungeonAnimatedCharacter");
        if(!prefab)return;
        // A replacement model may have any name. Preserve it, but never leave two bodies active.
        foreach(var existing in player.GetComponentsInChildren<SkinnedMeshRenderer>())existing.enabled=false;
        foreach(var existing in player.GetComponentsInChildren<Animator>())existing.enabled=false;
        var old=player.transform.Find("HumanoidVisual");
        if(old)old.gameObject.SetActive(false);
        var capsuleVisual=player.transform.Find("Capsule");
        if(capsuleVisual && capsuleVisual.TryGetComponent<MeshRenderer>(out var capsuleRenderer))capsuleRenderer.enabled=false;
        var offset=new GameObject("CharacterGroundOffset").transform;
        offset.SetParent(player.transform,false);
        var visual=Instantiate(prefab,offset);
        visual.name="AnimatedCharacterVisual";
        visual.transform.localPosition=Vector3.zero;
        visual.transform.localRotation=Quaternion.identity;
        foreach(var driver in player.GetComponentsInChildren<HumanoidPoseDriver>())driver.enabled=false;
        if(!player.GetComponent<NetworkTraveller>() && !player.GetComponent<ThirdPersonAnimationTest>())player.AddComponent<ThirdPersonAnimationTest>();
        player.AddComponent<LiveCharacterAnimation>();
        player.GetComponent<Health>()?.RefreshDamageFlashBaseline();
    }
    void Awake()
    {
        Initialize();
    }
    public void Initialize()
    {
        if(initialized)return;
        var ownedVisual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        animator=ownedVisual?ownedVisual.GetComponentInChildren<Animator>():null;
        health=GetComponent<Health>();
        controller=GetComponent<CharacterController>();attack=GetComponent<PlayerAttack>();
        if(!animator||!animator.isHuman||!animator.runtimeAnimatorController)
        {Debug.LogError("Player animation requires its owned humanoid visual and animation controller.",this);enabled=false;return;}
        initialized=true;
        skins=animator.GetComponentsInChildren<SkinnedMeshRenderer>();
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=BeginCamera;
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=EndCamera;
        Camera.onPreCull+=PrepareCamera;
        Camera.onPostRender+=RestoreCamera;
        animator.applyRootMotion=false;
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        animator.enabled=true;
        if(controller && Resources.Load<TextAsset>("DungeonGait"))
            gait=new DungeonGait(animator,controller);
        animator.Rebind();animator.Update(0);
        visualOffset=transform.Find("CharacterGroundOffset");
        AlignFeet();
        bones=animator.GetComponentsInChildren<Transform>();
        positions=new Vector3[bones.Length];rotations=new Quaternion[bones.Length];
        for(int i=0;i<bones.Length;i++){positions[i]=bones[i].localPosition;rotations[i]=bones[i].localRotation;}
        BuildRagdoll();
        if(health){health.Died+=Die;health.Revived+=Revive;health.DamageTaken+=Hurt;}
        if(attack)attack.AnimationAction+=PlayAction;
        grounded=controller && controller.isGrounded;
        if(health && health.IsDead)Die();
    }
    public void AlignFeet()
    {
        if(!visualOffset || !controller || skins==null)return;
        gait?.Evaluate(0);
        float minimum=float.PositiveInfinity;
        var mesh=new Mesh();
        foreach(var skin in skins)
        {
            skin.updateWhenOffscreen=true;
            skin.BakeMesh(mesh);
            // BakeMesh already produces scaled skinned vertices for this imported rig.
            // Applying the FBX renderer's 100x scale again buried the body below the floor.
            foreach(var vertex in mesh.vertices)minimum=Mathf.Min(minimum,(skin.transform.position+skin.transform.rotation*vertex).y);
        }
        Destroy(mesh);
        float floor=transform.TransformPoint(controller.center-Vector3.up*controller.height*.5f).y;
        // A grounded capsule floats one skin width above a flat floor.
        if(float.IsFinite(minimum))visualOffset.position+=Vector3.up*(floor-minimum-controller.skinWidth+.002f);
    }
    void OnDestroy()
    {
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=BeginCamera;
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=EndCamera;
        Camera.onPreCull-=PrepareCamera;
        Camera.onPostRender-=RestoreCamera;
        if(health){health.Died-=Die;health.Revived-=Revive;health.DamageTaken-=Hurt;}
        if(attack)attack.AnimationAction-=PlayAction;
    }
    void BeginCamera(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)=>PrepareCamera(camera);
    void EndCamera(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)=>RestoreCamera(camera);
    void PrepareCamera(Camera camera)
    {
        // Keep the local first-person camera out of the head, while other cameras see the body.
        bool hide=!dead && attack && camera==attack.playerCamera && !(GetComponent<ThirdPersonAnimationTest>()?.IsThirdPerson ?? false);
        GetComponent<CombatController>()?.Contact?.HideForCamera(hide);
        foreach(var skin in skins)skin.shadowCastingMode=hide?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:UnityEngine.Rendering.ShadowCastingMode.On;
    }
    void RestoreCamera(Camera camera)
    {
        GetComponent<CombatController>()?.Contact?.HideForCamera(false);
        if(skins!=null)foreach(var skin in skins)skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
    }
    void BuildRagdoll()
    {
        var ids=new[]{HumanBodyBones.Hips,HumanBodyBones.Spine,HumanBodyBones.Chest,HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot};
        foreach(var id in ids)
        {
            var bone=animator.GetBoneTransform(id);if(!bone)continue;
            var rb=bone.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.mass=id==HumanBodyBones.Hips?8:2;
            rb.interpolation=RigidbodyInterpolation.None;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            rb.solverIterations=12;rb.solverVelocityIterations=6;bodies.Add(rb);
            var shape=new GameObject("RagdollCollider");shape.transform.SetParent(bone,false);
            // Collider children use world dimensions to avoid FBX bone-scale assumptions.
            shape.transform.localScale=new Vector3(1/bone.lossyScale.x,1/bone.lossyScale.y,1/bone.lossyScale.z);
            var capsule=shape.AddComponent<CapsuleCollider>();capsule.radius=id==HumanBodyBones.Head?.20f:.065f;
            capsule.height=id==HumanBodyBones.Head?.4f:.22f;capsule.direction=1;
            capsule.center=Vector3.up*(id==HumanBodyBones.Head?.12f:.08f);
            string next=id.ToString().Replace("UpperArm","LowerArm").Replace("LowerLeg","Foot");
            if(id.ToString().Contains("LowerArm"))next=id.ToString().Replace("LowerArm","Hand");
            if(id.ToString().Contains("UpperLeg"))next=id.ToString().Replace("UpperLeg","LowerLeg");
            if(id.ToString().EndsWith("Foot"))next=id.ToString().Replace("Foot","Toes");
            if(id==HumanBodyBones.Hips){next="Spine";capsule.radius=.12f;}
            if(id==HumanBodyBones.Spine){next="Chest";capsule.radius=.149f;}
            if(id==HumanBodyBones.Chest){next="Neck";capsule.radius=.14f;}
            if(next!=id.ToString() && System.Enum.TryParse(next,out HumanBodyBones endpoint))
            {
                var end=animator.GetBoneTransform(endpoint);
                if(end)
                {
                    Vector3 direction=end.position-bone.position;
                    shape.transform.rotation=Quaternion.FromToRotation(Vector3.up,direction.normalized);
                    capsule.height=Mathf.Max(capsule.radius*2,direction.magnitude);
                    capsule.center=Vector3.up*direction.magnitude*.5f;
                }
            }
            if(id==HumanBodyBones.LeftLowerArm || id==HumanBodyBones.RightLowerArm)
            {
                // Compound shape on the forearm rigidbody: the fingers have no bodies.
                var hand=animator.GetBoneTransform(id==HumanBodyBones.LeftLowerArm?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                var palm=new GameObject("RagdollPalm").transform;
                palm.SetParent(hand,false);
                palm.localScale=new Vector3(1/hand.lossyScale.x,1/hand.lossyScale.y,1/hand.lossyScale.z);
                var pad=palm.gameObject.AddComponent<CapsuleCollider>();
                pad.direction=1;
                pad.radius=.065f;
                pad.height=.205f;
                pad.center=Vector3.up*.085f;
                pad.enabled=false;
                colliders.Add(pad);
                void CoverDigit(HumanBodyBones left,HumanBodyBones right,float radius)
                {
                    var finger=animator.GetBoneTransform(id==HumanBodyBones.LeftLowerArm?left:right);
                    if(!finger)return;
                    var tip=finger.gameObject.AddComponent<SphereCollider>();
                    tip.radius=radius/Mathf.Abs(finger.lossyScale.x);
                    tip.center=Vector3.up*(.017f/Mathf.Abs(finger.lossyScale.y));
                    tip.enabled=false;
                    colliders.Add(tip);
                }
                CoverDigit(HumanBodyBones.LeftThumbIntermediate,HumanBodyBones.RightThumbIntermediate,.038f);
                CoverDigit(HumanBodyBones.LeftLittleIntermediate,HumanBodyBones.RightLittleIntermediate,.035f);
                CoverDigit(HumanBodyBones.LeftIndexIntermediate,HumanBodyBones.RightIndexIntermediate,.035f);
                CoverDigit(HumanBodyBones.LeftMiddleIntermediate,HumanBodyBones.RightMiddleIntermediate,.036f);
            }
            if(id==HumanBodyBones.LeftFoot || id==HumanBodyBones.RightFoot)
            {
                capsule.height=.33f;
                capsule.radius=.101f;
            }
            if(id==HumanBodyBones.LeftUpperLeg || id==HumanBodyBones.RightUpperLeg)
            {
                capsule.radius=.101f;
                capsule.height=.42f;
            }
            if(id==HumanBodyBones.LeftLowerLeg || id==HumanBodyBones.RightLowerLeg)
            {
                capsule.radius=.088f;
                capsule.height=.435f;
            }
            if(id==HumanBodyBones.Hips)
            {
                capsule.radius=.14f;
                capsule.center=Vector3.up*.032f;
                capsule.height=.28f;
            }
            if(id==HumanBodyBones.Spine || id==HumanBodyBones.Chest || id==HumanBodyBones.Hips)
            {
                // Match the wide torso without making it equally thick front-to-back.
                shape.transform.rotation=transform.rotation;
                capsule.direction=0;
                capsule.height=id==HumanBodyBones.Hips?.444f:.393f;
            }
            if(id==HumanBodyBones.Head)
            {
                capsule.center=Vector3.up*.21f;
                capsule.height=.456f;
                capsule.radius=.228f;
            }
            capsule.enabled=false;colliders.Add(capsule);
        }
        foreach(var rb in bodies)
        {
            var parent=rb.transform.parent;
            while(parent && !parent.GetComponent<Rigidbody>())parent=parent.parent;
            if(!parent)continue;
            var joint=rb.gameObject.AddComponent<CharacterJoint>();joint.connectedBody=parent.GetComponent<Rigidbody>();
            joint.enablePreprocessing=false;joint.enableProjection=true;
            joint.lowTwistLimit=new SoftJointLimit{limit=-25};joint.highTwistLimit=new SoftJointLimit{limit=25};
            joint.swing1Limit=new SoftJointLimit{limit=45};joint.swing2Limit=new SoftJointLimit{limit=30};
            bool knee=rb.name.EndsWith("LowerLeg");
            if(knee || rb.name.EndsWith("LowerArm"))
            {
                // Limits are relative to the pose in which the joint was created.
                var end=rb.transform.Find(rb.name.Replace(knee?"LowerLeg":"LowerArm",knee?"Foot":"Hand"));
                if(!end)continue;
                Vector3 upper=rb.position-parent.position,lower=end.position-rb.position;
                float flex=Vector3.Angle(upper,lower);
                var axis=Vector3.Cross(upper,lower).normalized;
                var expected=knee?transform.right:-transform.right;
                if(Vector3.Dot(axis,expected)<.8f)axis=expected;
                joint.axis=rb.transform.InverseTransformDirection(axis);
                joint.swingAxis=rb.transform.InverseTransformDirection(Vector3.ProjectOnPlane(lower,axis).normalized);
                joint.lowTwistLimit=new SoftJointLimit{limit=-Mathf.Max(0,flex-3)};
                joint.highTwistLimit=new SoftJointLimit{limit=135-flex};
                joint.swing1Limit=new SoftJointLimit{limit=knee?5:10};
                joint.swing2Limit=new SoftJointLimit{limit=knee?6:15};
            }
        }
    }
    // Every deed of the hands passes here, by its own name; the player's own view shows it too.
    public event System.Action<string> Acted;
    public void PlayAction(string action)
    {
        if(dead||!animator||!animator.enabled)return;
        Acted?.Invoke(action);
        // Interactions named for what they do share the two authored hand clips; the animator has no trigger of their own,
        // so before this they played nothing.
        action=action switch{"CaravanConfirm" or "GuildPurchase" or "OpenDoor"=>"Grab","DepositLoot" or "Drop"=>"Pickup",_=>action};
        foreach(var parameter in animator.parameters)
            if(parameter.type==AnimatorControllerParameterType.Trigger)animator.ResetTrigger(parameter.nameHash);
        cancelAt=0;
        animator.ResetTrigger("CancelAction");animator.SetTrigger(action);
        if(action=="Carve")cancelAt=Time.time+1.2f;
    }
    void Hurt(int damage){if(health && health.CurrentHealth>0 && !GetComponent<CombatController>())PlayAction("HitReact");}
    void Die()
    {
        if(dead)return;dead=true;cancelAt=0;animator.enabled=false;
        var velocity=controller && controller.enabled?controller.velocity:Vector3.zero;
        if(controller)controller.enabled=false;
        foreach(var c in colliders)c.enabled=true;
        // Ignore pairs only once both shapes are live. Include the old player's
        // capsule, which otherwise intersects the newly activated ragdoll.
        foreach(var other in GetComponentsInChildren<Collider>())
        {
            if(!other.enabled)continue;
            foreach(var c in colliders)
                if(other!=c && other.attachedRigidbody!=c.attachedRigidbody)
                    Physics.IgnoreCollision(c,other,true);
        }
        foreach(var rb in bodies){rb.interpolation=RigidbodyInterpolation.Interpolate;rb.isKinematic=false;rb.linearVelocity=velocity;rb.WakeUp();}
    }
    void Revive()
    {
        if(!dead)return;
        foreach(var rb in bodies){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;rb.interpolation=RigidbodyInterpolation.None;}
        foreach(var c in colliders)c.enabled=false;
        for(int i=0;i<bones.Length;i++){bones[i].localPosition=positions[i];bones[i].localRotation=rotations[i];}
        dead=false;animator.enabled=true;animator.Rebind();animator.Update(0);
        if(controller)controller.enabled=true;
    }
    void Update()
    {
        if(dead||!animator||!controller||!controller.enabled)return;
        var velocity=controller.velocity;velocity.y=0;
        var movement=GetComponent<StarterAssets.FirstPersonController>();
        float walkSpeed=movement?Mathf.Max(.1f,movement.MoveSpeed):4f;
        float runSpeed=movement?Mathf.Max(walkSpeed+.1f,movement.SprintSpeed):6f;
        float speed=velocity.magnitude;
        float blend=speed<=walkSpeed?speed/walkSpeed:1f+(speed-walkSpeed)/(runSpeed-walkSpeed);
        animator.SetFloat("Speed",Mathf.Clamp(blend,0,2),.10f,Time.deltaTime);
        bool now=controller.isGrounded;
        if(grounded&&!now&&controller.velocity.y>0)PlayAction("Jump");
        if(!grounded&&now)PlayAction("Land");grounded=now;
        if(cancelAt>0&&Time.time>=cancelAt){animator.SetTrigger("CancelAction");cancelAt=0;}
    }
    void LateUpdate()
    {
        if(!dead && animator && animator.enabled && controller && controller.enabled)
        {
            gait?.Evaluate(Time.deltaTime);
            WeaponHold.After(GetComponent<CombatController>());
            gait?.WadeHaft();
            gait?.HoldSnapshot();
            GetComponent<CombatController>()?.AfterPose();
            gait?.CastArms(Time.deltaTime);
            ClimbGesture.After(this);
            // The cast, carry and climb poses are laid over the limited hand: the thumb tips are held to their hinge last.
            gait?.LimitTips();
            // A shield guard lifts the shield arm over everything above (DungeonGait.ShieldGuardArm).
            gait?.ShieldGuardArm();
        }
    }
}
