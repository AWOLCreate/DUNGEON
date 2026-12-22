using UnityEngine;

// Never install a local input stack or a camera on this root.
public sealed class NetworkTraveller : MonoBehaviour
{
    internal int[] levels=new int[5];
    public int slot;
    // The four abilities this player carried into the dungeon (indices into the library), and the host's last word to them.
    [System.NonSerialized] public int[] kit;
    // The last few go out in every snapshot, so two answers in one tick are both heard.
    readonly System.Collections.Generic.List<string> answers=new();
    [System.NonSerialized] public int saidCount;
    [System.NonSerialized] public bool kitted;
    // Host: this body has fallen in this scene, raised again or not (DeathRules counts either).
    [System.NonSerialized] public bool fell;
    public string said=>string.Join("\n",answers);
    public void Say(string text)
    {
        if(string.IsNullOrEmpty(text))return;
        answers.Add(text.Replace("\n"," "));
        if(answers.Count>8)answers.RemoveAt(0);
        saidCount++;
    }
    // The host moved this body itself (a blink, a dash): its owner must take the new position instead of dragging it back.
    public void Moved(){teleport++;}
    public Vector3 velocity, goal;
    public float yaw,pitch,low,slide,skidTime;
    public bool grounded=true,holding;
    internal float lastMove,credit=.25f;
    internal int teleport;
    internal DungeonDoorInteractable door;
    internal float doorStart;
    float height;
    internal bool CanRise=>!Physics.Raycast(transform.position+Vector3.up*1.45f,Vector3.up,.55f,~0,QueryTriggerInteraction.Ignore);
    Vector3 center;
    internal void Stance(float value,float skid)
    {
        low=Mathf.Clamp01(value);slide=Mathf.Clamp01(skid);
        float size=low>.01f?Mathf.Clamp(1.52f,2*motor.radius,height):height;
        if(Mathf.Approximately(size,motor.height))return;
        motor.height=size;
        motor.center=center-Vector3.up*((height-size)*.5f);
    }
    public CharacterController motor;
    public Inventory bag;
    public Health life;
    public CombatController fight;

    internal static NetworkTraveller Spawn(int id,PlayerAttack local,Vector3 position)
    {
        var root=new GameObject("Traveller "+id);
        root.transform.position=position;
        var p=root.AddComponent<NetworkTraveller>();
        p.goal=position;p.slot=id;
        var template=local.GetComponent<CharacterController>();
        var c=p.motor=root.AddComponent<CharacterController>();
        p.height=template.height;p.center=template.center;
        c.height=template.height;c.radius=template.radius;c.center=template.center;
        c.skinWidth=template.skinWidth;c.stepOffset=template.stepOffset;c.slopeLimit=template.slopeLimit;
        p.bag=root.AddComponent<Inventory>();p.bag.persistRun=false;
        p.bag.lootPrefab=local.GetComponent<Inventory>().lootPrefab;
        p.life=root.AddComponent<Health>();
        p.life.ConfigureState(100,100,false);
        root.AddComponent<PlayerAttack>();
        LiveCharacterAnimation.Install(root);
        p.fight=root.AddComponent<CombatController>();
        root.AddComponent<PlayerFoley>();
        foreach(var player in FindObjectsByType<PlayerAttack>())
            if(player.gameObject!=root)foreach(var other in player.GetComponents<Collider>())
                Physics.IgnoreCollision(c,other);
        return p;
    }
    void Update()
    {
        fell|=life.IsDead;
        if(!DungeonParty.Guest || life.IsDead)return;
        float t=1-Mathf.Exp(-20*Time.deltaTime);
        transform.position=(transform.position-goal).sqrMagnitude>9?goal:Vector3.Lerp(transform.position,goal,t);
        transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.Euler(0,yaw,0),t);
    }
}
