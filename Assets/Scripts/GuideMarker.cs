using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Three stops 6: the next step shown as one mark in the world instead of a box of words. FirstSteps.Target() says where
// and with which glyph; this only draws it. Local to this player, no collider, nothing sent. Off the screen the mark
// becomes an edge arrow on an ellipse inside the HUD's margins. The controls a new player needs are shown here too, one
// small key cap by the crosshair, each once per character.
[DefaultExecutionOrder(11200)]
public sealed class GuideMarker : MonoBehaviour
{
    public const float Rise=.25f,Near=2.5f,Tall=.55f,Behind=.35f,Hush=4,Bob=.06f,Beat=1.6f;
    public static GuideMarker Live {get;private set;}
    // What is on show now (the checks read these).
    public string Glyph {get;private set;}="";
    public Vector3 At {get;private set;}
    public float Strength {get;private set;}
    public bool OnEdge {get;private set;}
    public float Pixels {get;private set;}
    public Transform Mark=>root;
    public Vector2 Edge {get;private set;}
    public static float LastBlow=-99;

    Transform root;
    readonly Renderer[] layers=new Renderer[4];
    readonly Material[] inks=new Material[4];
    Texture2D arrow;
    FirstSteps.Aim aim;
    float askAt,shown,wall=1,angle;
    bool blocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(Live)return;
        var go=new GameObject("Guide marker");DontDestroyOnLoad(go);Live=go.AddComponent<GuideMarker>();
        Health.Lost-=Blow;Health.Lost+=Blow;
    }
    // Damage given or taken: the mark keeps out of a fight.
    static void Blow(Health to,int amount,Transform by)
    {
        var me=DungeonParty.Local<Health>();
        if(me && (to==me || by && by.root==me.transform.root))LastBlow=Time.unscaledTime;
    }
    // Any menu, travel, loading, the title, death, the lost campaign and an execution hide it.
    public static bool Hidden(CombatController me)
    {
        string scene=SceneManager.GetActiveScene().name;
        if(scene==TitleScreen.SceneName || scene.StartsWith("GameOver") || RunManager.Instance && RunManager.Instance.IsGameOver)return true;
        if(!me || me.MenuOpen || me.Victim!=null || me.TryGetComponent<Health>(out var life) && life.IsDead)return true;
        if(me.TryGetComponent<HubMenu>(out var menu) && menu.IsOpen)return true;
        return GuildTravel.Active || LoadingVeil.Showing || DeathScreen.Showing || ExpeditionJournal.Open || ExpeditionTable.Reading || DungeonParty.Menu || SettingsMenu.Live && SettingsMenu.Live.Open;
    }
    void Build()
    {
        root=new GameObject("Mark").transform;root.SetParent(transform,false);
        var shader=Shader.Find("Dungeon/GuideMark");
        string[] names={"guide_shadow","guide_plate","guide_rim",null};
        for(int i=0;i<4;i++)
        {
            var q=GameObject.CreatePrimitive(PrimitiveType.Quad);DestroyImmediate(q.GetComponent<Collider>());
            q.name=names[i]??"glyph";q.transform.SetParent(root,false);
            inks[i]=new Material(shader){hideFlags=HideFlags.HideAndDontSave,renderQueue=4000+i};
            if(names[i]!=null)inks[i].mainTexture=Art(names[i]);
            layers[i]=q.GetComponent<Renderer>();layers[i].sharedMaterial=inks[i];
            layers[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;layers[i].receiveShadows=false;
        }
        // The glyph: 41% of the plate's width (208 of the picture's 256), centred 40% down the plate.
        layers[3].transform.localScale=Vector3.one*(.41f*208/256f);
        layers[3].transform.localPosition=new Vector3(0,.5f-(6+.4f*244)/256f,0);
        root.gameObject.SetActive(false);
    }
    static readonly Dictionary<string,Texture2D> art=new();
    static Texture2D Art(string name)
    {
        if(!art.TryGetValue(name,out var t) || !t)art[name]=t=Resources.Load<Texture2D>("UI/Guide/"+name);
        return t;
    }

    // Its height on a 1080 line screen, before the player's text size: a thing of .55 m, held between 40 and 110.
    public static float Height(float away,float fov)=>Mathf.Clamp(Tall*1080/(2*Mathf.Max(.1f,away)*Mathf.Tan(fov*.5f*Mathf.Deg2Rad)),40,110);

    void LateUpdate()
    {
        if(!root)Build();
        var me=DungeonParty.Local<CombatController>();
        var cam=me && me.TryGetComponent<PlayerAttack>(out var hands)?hands.playerCamera:null;
        bool away=!cam || GameSettings.Guidance==GameSettings.Guide.Off || Hidden(me);
        Keys(me,cam,away);
        if(away || Time.unscaledTime-LastBlow<Hush){Drop();return;}
        if(Time.unscaledTime>=askAt)
        {
            askAt=Time.unscaledTime+.2f;
            var next=FirstSteps.Target();
            if(next.glyph!=aim.glyph || (next.at-aim.at).sqrMagnitude>1)shown=0;
            aim=next;
            if(aim.glyph!=null)
            {
                var eye=cam.transform.position;var to=aim.at+Vector3.up*(Rise+.1f)-eye;
                blocked=false;
                foreach(var h in Physics.RaycastAll(eye,to,Mathf.Max(0,to.magnitude-.2f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(!h.collider.transform.IsChildOf(me.transform) && !(aim.on && h.collider.transform.IsChildOf(aim.on))){blocked=true;break;}
            }
        }
        if(aim.glyph==null || Vector3.Distance(me.transform.position,new Vector3(aim.at.x,me.transform.position.y,aim.at.z))<Near && Mathf.Abs(aim.at.y-me.transform.position.y)<4){Drop();return;}
        shown=Mathf.MoveTowards(shown,1,Time.unscaledDeltaTime/.35f);
        wall=Mathf.MoveTowards(wall,blocked?Behind:1,Time.unscaledDeltaTime/.25f);
        Glyph=aim.glyph;At=aim.at;Strength=shown*wall;

        var point=aim.at+Vector3.up*Rise;
        var v=cam.WorldToViewportPoint(point);
        // A little of the plate must be inside the screen, or the arrow speaks for it.
        OnEdge=v.z<=.05f || v.x<.02f || v.x>.98f || v.y<.02f || v.y>.96f;
        root.gameObject.SetActive(!OnEdge);
        if(OnEdge)
        {
            var side=cam.transform.InverseTransformPoint(point);
            var d=new Vector2(side.x,side.y);
            if(side.z<=0)d=new Vector2(side.x,Mathf.Min(side.y,-Mathf.Abs(side.x)*.35f)); // Behind: down and to its side.
            angle=Mathf.Atan2(-d.y,d.x);
            return;
        }
        float far=Mathf.Max(.1f,v.z);
        Pixels=Height(far,cam.fieldOfView)*GameSettings.Scale;
        float size=Pixels/1080f*2*far*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
        root.rotation=Quaternion.LookRotation(point-cam.transform.position,Vector3.up);
        float bob=GameSettings.ReducedMotion?0:Bob*.5f*(1+Mathf.Sin(Time.unscaledTime*Mathf.PI*2/Beat));
        // The picture's point is 250 of 256 down.
        root.position=point+Vector3.up*bob+root.up*(size*(250/256f-.5f));
        root.localScale=Vector3.one*size;
        inks[3].mainTexture=Art(aim.glyph);
        Paint(0,UiGuild.A(UiGuild.Ink,.8f));Paint(1,UiGuild.A(UiGuild.Ink,.92f));Paint(2,UiGuild.Sun);Paint(3,UiGuild.Bone);
    }
    void Paint(int i,Color c)=>inks[i].color=UiGuild.A(c,Strength);
    void Drop(){shown=0;Glyph="";Strength=0;OnEdge=false;if(root)root.gameObject.SetActive(false);}

    // ---- the keys, each once ----------------------------------------------------------------------------------------------
    public enum Lesson{Move,Attack,Guard,Dodge,Carve,PickUp}
    public Lesson? Showing {get;private set;}
    float lookAt;
    public static string Key(Lesson l)=>l switch
    {
        Lesson.Move=>string.Join(" ",ControlBindings.Label(ControlAction.Forward),ControlBindings.Label(ControlAction.Left),ControlBindings.Label(ControlAction.Back),ControlBindings.Label(ControlAction.Right)),
        Lesson.Attack=>"LMB",Lesson.Guard=>Short(ControlAction.Guard),Lesson.Dodge=>Short(ControlAction.Dodge),
        Lesson.Carve=>Short(ControlAction.Use),_=>Short(ControlAction.PickUp)
    };
    static string Short(ControlAction a)=>UiGuild.KeyName(ControlBindings.Key(a));
    static bool Pressed(Lesson l)=>l switch
    {
        Lesson.Move=>ControlBindings.Held(ControlAction.Forward) || ControlBindings.Held(ControlAction.Left) || ControlBindings.Held(ControlAction.Back) || ControlBindings.Held(ControlAction.Right),
        Lesson.Attack=>GameKeys.MouseDown(0),Lesson.Guard=>ControlBindings.Held(ControlAction.Guard),Lesson.Dodge=>ControlBindings.Down(ControlAction.Dodge),
        Lesson.Carve=>ControlBindings.Down(ControlAction.Use),_=>ControlBindings.Down(ControlAction.PickUp)
    };
    void Keys(CombatController me,Camera cam,bool away)
    {
        if(away || !FirstSteps.Teaching){Showing=null;return;}
        if(Showing is { } now && Pressed(now)){Showing=null;lookAt=Time.unscaledTime+.6f;return;}
        if(Time.unscaledTime<lookAt)return;
        lookAt=Time.unscaledTime+.15f;
        if(Showing is { } still){if(!Needed(still,me,cam))Showing=null;return;}
        foreach(Lesson l in System.Enum.GetValues(typeof(Lesson)))
            if(!FirstSteps.Taught(l) && Needed(l,me,cam)){FirstSteps.Teach(l);Showing=l;return;}
    }
    static bool Needed(Lesson l,CombatController me,Camera cam)
    {
        if(l==Lesson.Move)return !(me.TryGetComponent<CampfireSeat>(out var seat) && seat.Index>=0) && FirstSteps.Reached>=FirstSteps.Stage.SetOut;
        if(l==Lesson.PickUp || l==Lesson.Carve)
        {
            if(!me.TryGetComponent<PlayerAttack>(out var hands) || !hands.TryGetCenterHit(out var hit))return false;
            if(l==Lesson.PickUp)return hit.collider.GetComponentInParent<LootItem>();
            var body=hit.collider.GetComponentInParent<Carvable>();return body && body.CanCarve;
        }
        foreach(var m in MonsterBrain.Living)
        {
            if(!m || m.Life.IsDead)continue;
            var to=m.transform.position-me.transform.position;
            if(l==Lesson.Attack){if(to.magnitude<5 && Vector3.Dot(cam.transform.forward,to.normalized)>.5f && m.Clear(cam.transform.position,me.transform))return true;}
            // A blow being drawn back at this player: guard it the first time, step away from one after that.
            else if(m.State==HuntState.Prepare && m.Target && m.Target.transform==me.transform && to.magnitude<6)return true;
        }
        return false;
    }

    void OnGUI()
    {
        if(Event.current.type==EventType.Repaint)Paint(Screen.width,Screen.height);
    }
    public void Paint(float wide,float high)
    {
        float u=UiGuild.Unit(wide,high);
        if(OnEdge && Strength>0)
        {
            if(!arrow)arrow=Art("guide_edge");
            float size=60*u;
            var c=Edge=Ring(angle,wide,high);
            var was=UiGuild.Matrix;
            UiGuild.Rotate(angle*Mathf.Rad2Deg,c);
            UiGuild.Draw(new Rect(c.x-size*.5f,c.y-size*.5f,size,size),arrow,new Rect(0,0,1,1),UiGuild.A(UiGuild.Sun,Strength));
            UiGuild.Matrix=was;
        }
        if(Showing is { } l)
        {
            float t=Mathf.Max(13,18*u);
            string word=l==Lesson.PickUp?"Pick up":l.ToString();
            UiGuild.Dry=true;float w=UiGuild.Key(0,0,Key(l),word,t,u);UiGuild.Dry=false;
            UiGuild.Key(wide*.5f-w*.5f,high*.5f+118*u,Key(l),word,t,u,UiGuild.Bone);
        }
    }
    // The ellipse the edge arrow rides: inside the corners the HUD holds.
    public static Vector2 Ring(float a,float w,float h)=>new(w*.5f+Mathf.Cos(a)*w*.4f,h*.5f+Mathf.Sin(a)*h*.36f);
}
