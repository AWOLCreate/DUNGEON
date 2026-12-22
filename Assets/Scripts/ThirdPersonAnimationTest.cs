using UnityEngine;

[DefaultExecutionOrder(10000)]
public sealed class ThirdPersonAnimationTest : MonoBehaviour
{
    public bool IsThirdPerson { get; private set; }
    Camera view;
    Transform originalParent;
    Vector3 originalPosition;
    Quaternion originalRotation;
    Transform viewModel;
    float distance=3.5f;
    float boom=3.5f;
    readonly RaycastHit[] obstructions=new RaycastHit[32];
    Behaviour cameraBrain;
    StarterAssets.FirstPersonController motor;
    float standingPivot;
    bool brainWasEnabled;
    float shoulder,since;bool hidden;
    CampfireSeat seat;
    SkinnedMeshRenderer[] skins=new SkinnedMeshRenderer[0];
    // Camera feel pass: the view sits over the right shoulder (centred behind the body, the body covered the aim),
    // can look up as well as down, and the body is hidden while a wall has pushed the camera into the head.
    public const float Shoulder=.55f,LookUp=-35f,LookDown=65f;
    void Start()
    {
        view=GetComponent<PlayerAttack>()?.playerCamera;
        if(!view){enabled=false;return;}
        originalParent=view.transform.parent;
        motor=GetComponent<StarterAssets.FirstPersonController>();
        var ctrl=GetComponent<CharacterController>();
        standingPivot=ctrl?ctrl.center.y+ctrl.height*.12f:1.2f;
        originalPosition=view.transform.localPosition;
        originalRotation=view.transform.localRotation;
        foreach(var component in view.GetComponents<Behaviour>())
            if(component.GetType().Name=="CinemachineBrain")cameraBrain=component;
    }
    public void SetThirdPerson(bool value)
    {
        if(!view)return;
        if(value==IsThirdPerson)return;
        if(value)
        {
            brainWasEnabled=cameraBrain && cameraBrain.enabled;
            if(cameraBrain)cameraBrain.enabled=false;
        }
        else if(cameraBrain)cameraBrain.enabled=brainWasEnabled;
        IsThirdPerson=value;since=Time.unscaledTime;shoulder=0;OwnView.Outside=value;
        var ownedVisual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        skins=ownedVisual?ownedVisual.GetComponentsInChildren<SkinnedMeshRenderer>():new SkinnedMeshRenderer[0];hidden=false;
        foreach(var skin in skins)
        {
            skin.enabled=true;
            skin.forceRenderingOff=false;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            if(value)view.cullingMask|=1<<skin.gameObject.layer;
        }
        viewModel=view.transform.Find("FirstPersonViewModel");
        if(viewModel)viewModel.gameObject.SetActive(!value);
        if(!value)
        {
            view.transform.SetParent(originalParent,false);
            view.transform.localPosition=originalPosition;
            view.transform.localRotation=originalRotation;
        }
    }
    void Update()
    {
        if(GetComponent<CombatController>()?.MenuOpen==true)return;
        if(GameKeys.Down(KeyCode.V))SetThirdPerson(!IsThirdPerson);
        if(IsThirdPerson)distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*.25f,1.5f,6f);
    }
    void LateUpdate()
    {
        if(!IsThirdPerson||!view)return;
        var pivot=transform.TransformPoint(Vector3.up*(standingPivot-(motor?motor.EyeDrop:0)));
        float inputPitch=originalParent?Mathf.DeltaAngle(0,originalParent.localEulerAngles.x):15f;
        // Do not inherit camera-target roll or allow the orbit beneath the floor.
        var look=Quaternion.Euler(Mathf.Clamp(inputPitch+15f,LookUp,LookDown),transform.eulerAngles.y,0);
        // The shoulder: the pivot slides right first (kept clear of a wall on that side), then the boom goes back from it.
        var right=transform.right;
        float side=Shoulder;
        if(Physics.SphereCast(pivot,.18f,right,out var wall,Shoulder,~0,QueryTriggerInteraction.Ignore) && !wall.transform.IsChildOf(transform))side=Mathf.Max(0,wall.distance-.04f);
        shoulder=Mathf.Lerp(shoulder,side,1-Mathf.Exp(-10*Time.deltaTime));
        pivot+=right*shoulder;
        // Looking up, the camera turns but does not swing down to the floor behind (there it pressed in against the
        // ground and the head filled the view): the boom keeps a near-level line.
        var arm=Quaternion.Euler(Mathf.Max(look.eulerAngles.x>180?look.eulerAngles.x-360:look.eulerAngles.x,-6f),transform.eulerAngles.y,0);
        Vector3 direction=-(arm*Vector3.forward);
        float safeDistance=distance;
        int count=Physics.SphereCastNonAlloc(pivot,.18f,direction,obstructions,distance,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
            if(!obstructions[i].transform.IsChildOf(transform))
                safeDistance=Mathf.Min(safeDistance,Mathf.Max(.18f,obstructions[i].distance-.04f));
        // Pull in immediately for safety, ease back only when the wall clears.
        boom=Mathf.Min(safeDistance,Mathf.Lerp(boom,safeDistance,1-Mathf.Exp(-14*Time.deltaTime)));
        view.transform.SetPositionAndRotation(pivot+direction*boom,look);
        // Pressed into the head by a wall, the camera would look out through the inside of the face.
        bool inside=boom<.75f;
        // The helm, the hair and the hat are seen from out here (at the fire the seat takes the camera back into the head).
        if(!seat)TryGetComponent(out seat);
        OwnView.Outside=!inside && !(seat && seat.Seat);
        if(inside!=hidden){hidden=inside;foreach(var skin in skins)if(skin)skin.shadowCastingMode=inside?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:UnityEngine.Rendering.ShadowCastingMode.On;}
    }
    void OnDisable(){SetThirdPerson(false);}
    // A hint for the first seconds in third person, then out of the way.
    void OnGUI()
    {
        if(!IsThirdPerson)return;
        float age=Time.unscaledTime-since;if(age>6)return;
        var saved=GUI.color;GUI.color=new Color(1,1,1,Mathf.Clamp01(6-age));
        GUI.Box(new Rect(15,Screen.height-55,330,30),"Third person    V: first person    Wheel: zoom");
        GUI.color=saved;
    }
}
