using StarterAssets;
using UnityEngine;

public class HumanoidPoseDriver : MonoBehaviour
{
    private const float WalkCycleSpeed = 8.5f;
    private const float AirborneLegDrop = 8f;

    private enum DriveMode
    {
        Player,
        Preview
    }

    [SerializeField] private Animator animator;
    [SerializeField] private Transform skeletonRoot;
    [SerializeField] private DriveMode driveMode = DriveMode.Player;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private FirstPersonController firstPersonController;
    [SerializeField] private Transform lookSource;
    [SerializeField] private float previewMoveSpeed = 0.55f;
    [SerializeField] private float strideAmplitude = 16f;
    [SerializeField] private float armAmplitude = 20f;
    [SerializeField] private float forearmAmplitude = 12f;
    [SerializeField] private float calfAmplitude = 14f;
    [SerializeField] private float chestTwistAmplitude = 5f;
    [SerializeField] private float headPitchAmplitude = 8f;
    [SerializeField] private float attackRecoverySpeed = 5.5f;
    [SerializeField] private float idleBreathAmplitude = 2.2f;
    [SerializeField] private float idleSwayAmplitude = 1.4f;
    [SerializeField] private float moveBlendSharpness = 8f;
    [SerializeField] private float relaxedArmPitch = -100f;
    [SerializeField] private float relaxedArmRoll = 60f;
    [SerializeField] private float relaxedForearmBend = 0f;
    [SerializeField] private float relaxedHandPitch = 30f;
    [SerializeField] private float relaxedForearmRoll = 15f;
    [SerializeField] private float armRelaxWeight = 1f;
    [SerializeField] private float armSwingWeight = 0.15f;
    [SerializeField] private float attackPoseWeight = 0f;
    [SerializeField] private float legSwingWeight = 1f;

    private Transform hips;
    private Transform spine;
    private Transform chest;
    private Transform head;
    private Transform leftUpperArm;
    private Transform rightUpperArm;
    private Transform leftLowerArm;
    private Transform rightLowerArm;
    private Transform leftHand;
    private Transform rightHand;
    private Transform leftUpperLeg;
    private Transform rightUpperLeg;
    private Transform leftLowerLeg;
    private Transform rightLowerLeg;
    private Transform leftFoot;
    private Transform rightFoot;

    private Quaternion hipsBaseRotation;
    private Quaternion spineBaseRotation;
    private Quaternion chestBaseRotation;
    private Quaternion headBaseRotation;
    private Quaternion leftUpperArmBaseRotation;
    private Quaternion rightUpperArmBaseRotation;
    private Quaternion leftLowerArmBaseRotation;
    private Quaternion rightLowerArmBaseRotation;
    private Quaternion leftHandBaseRotation;
    private Quaternion rightHandBaseRotation;
    private Quaternion leftUpperLegBaseRotation;
    private Quaternion rightUpperLegBaseRotation;
    private Quaternion leftLowerLegBaseRotation;
    private Quaternion rightLowerLegBaseRotation;
    private Quaternion leftFootBaseRotation;
    private Quaternion rightFootBaseRotation;

    private float gaitPhase;
    private float idlePhase;
    private float attackBlend;
    private float moveBlend;
    private StarterAssetsInputs starterInputs;

    private void Reset()
    {
        animator = GetComponent<Animator>();
        skeletonRoot = transform;
        characterController = GetComponentInParent<CharacterController>();
        firstPersonController = GetComponentInParent<FirstPersonController>();
        starterInputs = GetComponentInParent<StarterAssetsInputs>();

        if (firstPersonController != null && firstPersonController.CinemachineCameraTarget != null)
        {
            lookSource = firstPersonController.CinemachineCameraTarget.transform;
        }
    }

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (skeletonRoot == null)
        {
            skeletonRoot = transform;
        }

        if (characterController == null)
        {
            characterController = GetComponentInParent<CharacterController>();
        }

        if (firstPersonController == null)
        {
            firstPersonController = GetComponentInParent<FirstPersonController>();
        }

        if (starterInputs == null)
        {
            starterInputs = GetComponentInParent<StarterAssetsInputs>();
        }

        if (lookSource == null && firstPersonController != null && firstPersonController.CinemachineCameraTarget != null)
        {
            lookSource = firstPersonController.CinemachineCameraTarget.transform;
        }

        CacheBones();
    }

    private void Update()
    {
        if (driveMode == DriveMode.Player && Input.GetMouseButtonDown(0))
        {
            attackBlend = 1f;
        }

        attackBlend = Mathf.MoveTowards(attackBlend, 0f, Time.deltaTime * attackRecoverySpeed);
    }

    private void LateUpdate()
    {
        if (hips == null)
        {
            CacheBones();
        }

        if (!IsReady())
        {
            return;
        }

        hips.localRotation = hipsBaseRotation;
        spine.localRotation = spineBaseRotation;
        chest.localRotation = chestBaseRotation;
        head.localRotation = headBaseRotation;
        leftUpperArm.localRotation = leftUpperArmBaseRotation;
        rightUpperArm.localRotation = rightUpperArmBaseRotation;
        leftLowerArm.localRotation = leftLowerArmBaseRotation;
        rightLowerArm.localRotation = rightLowerArmBaseRotation;
        leftHand.localRotation = leftHandBaseRotation;
        rightHand.localRotation = rightHandBaseRotation;
        leftUpperLeg.localRotation = leftUpperLegBaseRotation;
        rightUpperLeg.localRotation = rightUpperLegBaseRotation;
        leftLowerLeg.localRotation = leftLowerLegBaseRotation;
        rightLowerLeg.localRotation = rightLowerLegBaseRotation;
        leftFoot.localRotation = leftFootBaseRotation;
        rightFoot.localRotation = rightFootBaseRotation;

        float targetMoveBlend = GetTargetMoveBlend();
        float blendStep = moveBlendSharpness * Time.deltaTime;
        moveBlend = Mathf.MoveTowards(moveBlend, targetMoveBlend, blendStep);

        float gaitSpeed = Mathf.Lerp(0f, WalkCycleSpeed, Mathf.Max(moveBlend, driveMode == DriveMode.Preview ? Mathf.Clamp01(previewMoveSpeed) : 0f));
        gaitPhase = Mathf.Repeat(gaitPhase + Time.deltaTime * gaitSpeed, Mathf.PI * 2f);
        idlePhase = Mathf.Repeat(idlePhase + Time.deltaTime * (1.4f + (1f - moveBlend) * 0.8f), Mathf.PI * 2f);

        ApplyIdlePose();
        ApplyMovementPose();
        ApplyAttackPose();
    }

    private bool IsReady()
    {
        return hips != null
            && chest != null
            && head != null
            && leftUpperArm != null
            && rightUpperArm != null
            && leftUpperLeg != null
            && rightUpperLeg != null;
    }

    private float GetSignedPitch()
    {
        if (lookSource == null)
        {
            return 0f;
        }

        float pitch = lookSource.localEulerAngles.x;
        if (pitch > 180f)
        {
            pitch -= 360f;
        }

        return pitch;
    }

    private float GetTargetMoveBlend()
    {
        if (driveMode == DriveMode.Preview)
        {
            return Mathf.Clamp01(previewMoveSpeed);
        }

        float horizontalSpeed = 0f;
        if (characterController != null)
        {
            Vector3 velocity = characterController.velocity;
            horizontalSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
        }

        float referenceSpeed = 1f;
        if (firstPersonController != null)
        {
            referenceSpeed = Mathf.Max(firstPersonController.MoveSpeed, firstPersonController.SprintSpeed, 0.01f);
        }

        if (starterInputs != null && starterInputs.move.sqrMagnitude > 0.001f)
        {
            float inputMagnitude = Mathf.Clamp01(starterInputs.move.magnitude);
            float desiredSpeed = (starterInputs.sprint && firstPersonController != null)
                ? firstPersonController.SprintSpeed
                : firstPersonController != null ? firstPersonController.MoveSpeed : referenceSpeed;
            horizontalSpeed = Mathf.Max(horizontalSpeed, desiredSpeed * inputMagnitude);
        }

        return Mathf.Clamp01(horizontalSpeed / referenceSpeed);
    }

    private void ApplyIdlePose()
    {
        float idleWeight = 1f - moveBlend;
        float breath = Mathf.Sin(idlePhase) * idleBreathAmplitude * idleWeight;
        float sway = Mathf.Sin(idlePhase * 0.5f) * idleSwayAmplitude * idleWeight;
        float pitch = Mathf.Clamp(GetSignedPitch(), -55f, 55f);
        float pitchWeight = headPitchAmplitude / 10f;
        float groundedWeight = firstPersonController == null || firstPersonController.Grounded ? 1f : 0f;

        float relaxWeight = Mathf.Clamp01(armRelaxWeight);
        leftUpperArm.localRotation *= Quaternion.Euler(relaxedArmPitch * relaxWeight, 0f, -relaxedArmRoll * relaxWeight);
        rightUpperArm.localRotation *= Quaternion.Euler(relaxedArmPitch * relaxWeight, 0f, relaxedArmRoll * relaxWeight);
        leftLowerArm.localRotation *= Quaternion.Euler(relaxedForearmBend * relaxWeight, 0f, relaxedForearmRoll * relaxWeight);
        rightLowerArm.localRotation *= Quaternion.Euler(relaxedForearmBend * relaxWeight, 0f, -relaxedForearmRoll * relaxWeight);
        leftHand.localRotation *= Quaternion.Euler(relaxedHandPitch * relaxWeight, 0f, 0f);
        rightHand.localRotation *= Quaternion.Euler(relaxedHandPitch * relaxWeight, 0f, 0f);

        hips.localRotation *= Quaternion.Euler(breath * 0.12f, 0f, sway * 0.45f * groundedWeight);
        spine.localRotation *= Quaternion.Euler(breath * 0.22f, 0f, sway * 0.18f);
        chest.localRotation *= Quaternion.Euler((breath * 0.32f) - (pitch * 0.11f * pitchWeight), sway * 0.18f, sway * 0.08f);
        head.localRotation *= Quaternion.Euler(-pitch * 0.32f * pitchWeight, sway * 0.12f, -sway * 0.08f);
    }

    private void ApplyMovementPose()
    {
        float locomotionWeight = Mathf.Max(moveBlend, driveMode == DriveMode.Preview ? Mathf.Clamp01(previewMoveSpeed) : 0f);
        if (locomotionWeight <= 0.001f)
        {
            return;
        }

        float leftStride = Mathf.Sin(gaitPhase);
        float rightStride = Mathf.Sin(gaitPhase + Mathf.PI);
        float leftRecover = Mathf.Max(0f, -leftStride);
        float rightRecover = Mathf.Max(0f, -rightStride);
        float bodyTwist = Mathf.Sin(gaitPhase) * chestTwistAmplitude * locomotionWeight * 0.22f;
        float legWeight = Mathf.Clamp01(legSwingWeight);
        float armWeight = Mathf.Clamp01(armSwingWeight);
        float leftLegLift = leftStride * strideAmplitude * locomotionWeight * 0.72f * legWeight;
        float rightLegLift = rightStride * strideAmplitude * locomotionWeight * 0.72f * legWeight;
        float leftKneeBend = leftRecover * calfAmplitude * locomotionWeight * 0.5f * legWeight;
        float rightKneeBend = rightRecover * calfAmplitude * locomotionWeight * 0.5f * legWeight;

        bool grounded = firstPersonController == null || firstPersonController.Grounded;
        float airborneOffset = grounded ? 0f : AirborneLegDrop;

        hips.localRotation *= Quaternion.Euler(0f, bodyTwist * 0.12f, Mathf.Sin(gaitPhase * 2f) * locomotionWeight * 0.6f);
        spine.localRotation *= Quaternion.Euler(0f, -bodyTwist * 0.12f, 0f);
        chest.localRotation *= Quaternion.Euler(0f, bodyTwist, 0f);

        leftUpperArm.localRotation *= Quaternion.Euler(rightStride * armAmplitude * locomotionWeight * 0.8f * armWeight, 0f, bodyTwist * 0.15f * armWeight);
        rightUpperArm.localRotation *= Quaternion.Euler(leftStride * armAmplitude * locomotionWeight * 0.8f * armWeight, 0f, -bodyTwist * 0.15f * armWeight);

        leftLowerArm.localRotation *= Quaternion.Euler(leftRecover * forearmAmplitude * locomotionWeight * 0.45f * armWeight, 0f, 0f);
        rightLowerArm.localRotation *= Quaternion.Euler(rightRecover * forearmAmplitude * locomotionWeight * 0.45f * armWeight, 0f, 0f);

        leftUpperLeg.localRotation *= Quaternion.Euler(leftLegLift - airborneOffset, 0f, leftLegLift * 0.18f);
        rightUpperLeg.localRotation *= Quaternion.Euler(rightLegLift - airborneOffset, 0f, -rightLegLift * 0.18f);

        leftLowerLeg.localRotation *= Quaternion.Euler(leftKneeBend, 0f, leftKneeBend * 0.08f);
        rightLowerLeg.localRotation *= Quaternion.Euler(rightKneeBend, 0f, -rightKneeBend * 0.08f);

        leftFoot.localRotation *= Quaternion.Euler((-leftLegLift * 0.22f) + (leftKneeBend * 0.16f), 0f, 0f);
        rightFoot.localRotation *= Quaternion.Euler((-rightLegLift * 0.22f) + (rightKneeBend * 0.16f), 0f, 0f);
    }

    private void ApplyAttackPose()
    {
        if (attackBlend <= 0.001f)
        {
            return;
        }

        float windup = Mathf.SmoothStep(0f, 1f, attackBlend) * Mathf.Clamp01(attackPoseWeight);
        chest.localRotation *= Quaternion.Euler(-3f * windup, 10f * windup, 0f);
        head.localRotation *= Quaternion.Euler(0f, 4f * windup, 0f);
        rightUpperArm.localRotation *= Quaternion.Euler(-18f * windup, 10f * windup, -8f * windup);
        rightLowerArm.localRotation *= Quaternion.Euler(-16f * windup, 0f, 0f);
        rightHand.localRotation *= Quaternion.Euler(-10f * windup, 0f, 0f);
        leftUpperArm.localRotation *= Quaternion.Euler(6f * windup, -4f * windup, 4f * windup);
    }

    private void CacheBones()
    {
        if (animator != null && animator.isHuman)
        {
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            leftLowerLeg = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            rightLowerLeg = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        Transform root = skeletonRoot != null ? skeletonRoot : transform;

        hips ??= FindBone(root, "Hips");
        spine ??= FindBone(root, "Spine");
        chest ??= FindBone(root, "Chest");
        head ??= FindBone(root, "Head");
        leftUpperArm ??= FindBone(root, "LeftUpperArm");
        rightUpperArm ??= FindBone(root, "RightUpperArm");
        leftLowerArm ??= FindBone(root, "LeftLowerArm");
        rightLowerArm ??= FindBone(root, "RightLowerArm");
        leftHand ??= FindBone(root, "LeftHand");
        rightHand ??= FindBone(root, "RightHand");
        leftUpperLeg ??= FindBone(root, "LeftUpperLeg");
        rightUpperLeg ??= FindBone(root, "RightUpperLeg");
        leftLowerLeg ??= FindBone(root, "LeftLowerLeg");
        rightLowerLeg ??= FindBone(root, "RightLowerLeg");
        leftFoot ??= FindBone(root, "LeftFoot");
        rightFoot ??= FindBone(root, "RightFoot");

        hipsBaseRotation = hips != null ? hips.localRotation : Quaternion.identity;
        spineBaseRotation = spine != null ? spine.localRotation : Quaternion.identity;
        chestBaseRotation = chest != null ? chest.localRotation : Quaternion.identity;
        headBaseRotation = head != null ? head.localRotation : Quaternion.identity;
        leftUpperArmBaseRotation = leftUpperArm != null ? leftUpperArm.localRotation : Quaternion.identity;
        rightUpperArmBaseRotation = rightUpperArm != null ? rightUpperArm.localRotation : Quaternion.identity;
        leftLowerArmBaseRotation = leftLowerArm != null ? leftLowerArm.localRotation : Quaternion.identity;
        rightLowerArmBaseRotation = rightLowerArm != null ? rightLowerArm.localRotation : Quaternion.identity;
        leftHandBaseRotation = leftHand != null ? leftHand.localRotation : Quaternion.identity;
        rightHandBaseRotation = rightHand != null ? rightHand.localRotation : Quaternion.identity;
        leftUpperLegBaseRotation = leftUpperLeg != null ? leftUpperLeg.localRotation : Quaternion.identity;
        rightUpperLegBaseRotation = rightUpperLeg != null ? rightUpperLeg.localRotation : Quaternion.identity;
        leftLowerLegBaseRotation = leftLowerLeg != null ? leftLowerLeg.localRotation : Quaternion.identity;
        rightLowerLegBaseRotation = rightLowerLeg != null ? rightLowerLeg.localRotation : Quaternion.identity;
        leftFootBaseRotation = leftFoot != null ? leftFoot.localRotation : Quaternion.identity;
        rightFootBaseRotation = rightFoot != null ? rightFoot.localRotation : Quaternion.identity;
    }

    private static Transform FindBone(Transform root, string boneName)
    {
        if (root == null)
        {
            return null;
        }

        if (root.name == boneName)
        {
            return root;
        }

        for (int index = 0; index < root.childCount; index++)
        {
            Transform result = FindBone(root.GetChild(index), boneName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }
}
