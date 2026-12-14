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
        IsThirdPerson=value;
        var ownedVisual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        foreach(var skin in ownedVisual?ownedVisual.GetComponentsInChildren<SkinnedMeshRenderer>():new SkinnedMeshRenderer[0])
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
        if(Input.GetKeyDown(KeyCode.V))SetThirdPerson(!IsThirdPerson);
        if(IsThirdPerson)distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*.25f,1.5f,6f);
    }
    void LateUpdate()
    {
        if(!IsThirdPerson||!view)return;
        var pivot=transform.TransformPoint(Vector3.up*(standingPivot-(motor?motor.EyeDrop:0)));
        float inputPitch=originalParent?Mathf.DeltaAngle(0,originalParent.localEulerAngles.x):15f;
        // Do not inherit camera-target roll or allow the orbit beneath the floor.
        var look=Quaternion.Euler(Mathf.Clamp(inputPitch+15f,5f,65f),transform.eulerAngles.y,0);
        Vector3 direction=-(look*Vector3.forward);
        float safeDistance=distance;
        int count=Physics.SphereCastNonAlloc(pivot,.18f,direction,obstructions,distance,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
            if(!obstructions[i].transform.IsChildOf(transform))
                safeDistance=Mathf.Min(safeDistance,Mathf.Max(.18f,obstructions[i].distance-.04f));
        // Pull in immediately for safety, ease back only when the wall clears.
        boom=Mathf.Min(safeDistance,Mathf.Lerp(boom,safeDistance,1-Mathf.Exp(-14*Time.deltaTime)));
        view.transform.SetPositionAndRotation(pivot+direction*boom,look);
    }
    void OnDisable(){SetThirdPerson(false);}
    void OnGUI()
    {
        if(!IsThirdPerson)return;
        GUI.Box(new Rect(15,Screen.height-55,490,35),"Third person test | V: first person | Wheel: zoom | Move/attack normally");
    }
}
