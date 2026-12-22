using UnityEngine;
using UnityEngine.InputSystem;

// A scene-local live insert. The player's own camera, input and simulation never change.
public sealed class GuildTravel : MonoBehaviour
{
    static GuildTravel current;
    public static bool Active=>current;
    bool night, armed;
    string detail;
    float age=-1;
    Health life;
    Camera lens;
    RenderTexture film;
    Vector3 subject, start, aim;
    bool attempted, rendered, ending;
    float waiting;
    public static void Show(bool overnight,int day)
    {
        if(Application.isBatchMode || DungeonParty.Guest)return;
        if(current)current.Finish();
        current=new GameObject("Travel caption").AddComponent<GuildTravel>();
        current.night=overnight;
        var place=overnight?DestinationDefinition.Active:null;
        current.detail=overnight?"Day "+day+(place?"    /    "+place.title:""):"Expedition complete    /    Day "+day;
    }
    public static bool Presented(bool overnight)=>current && current.night==overnight && current.age>=.3f && !LoadingVeil.Showing;
    void Update()
    {
        if(ending)return;
        if(DungeonParty.Guest || age>=0 && (!life || life.IsDead || LoadingVeil.Showing))
        {Finish();return;}
        // Scene setup can stall the first frames. Count visible time without consuming the caption on a hitch.
        float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
        if(age<0)
        {
            if(LoadingVeil.Showing)return;
            life=DungeonParty.Local<Health>();
            if(!life)
            {
                waiting+=dt;
                if(waiting>3)Finish();
                return;
            }
            if(life.IsDead){Finish();return;}
            life.DamageTaken+=Interrupted;
            age=0;
        }
        else age+=dt;
        if(age>=Duration || GameKeys.Blocked || ExpeditionJournal.Open ||
           life.TryGetComponent<InventoryPanel>(out var pack) && pack.IsOpen ||
           life.TryGetComponent<CombatController>(out var combat) && combat.MenuOpen)
        {Finish();return;}
        var key=Keyboard.current?.backspaceKey;
        var pad=Gamepad.current?.selectButton;
        if(armed && (GameKeys.Pressed(key)||GameKeys.Pressed(pad))){Finish();return;}
        if(!GameKeys.Held(key) && !GameKeys.Held(pad))armed=true;
    }
    void Interrupted(int damage){if(damage>0)Finish();}
    void OnApplicationFocus(bool focused){if(!focused)Finish();}
    void Finish()
    {
        if(ending)return;
        ending=true;
        enabled=false;
        Destroy(gameObject);
    }
    void OnDisable()
    {
        if(current==this)current=null;
        if(life)life.DamageTaken-=Interrupted;
        DropShot();
    }
    void DropShot()
    {
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=AfterCamera;
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=BeforeCamera;
        Cover(true);
        if(lens){lens.enabled=false;lens.targetTexture=null;Destroy(lens.gameObject);}
        if(film){film.Release();Destroy(film);}
        lens=null;
        film=null;
        rendered=false;
    }
    // The wagon's cover is out of the way for this lens alone.
    Transform cover;
    void Cover(bool shown){if(cover)foreach(var r in cover.GetComponentsInChildren<Renderer>())r.forceRenderingOff=!shown;}
    void BeforeCamera(UnityEngine.Rendering.ScriptableRenderContext context,Camera cam)
    {
        if(night)Cover(cam!=lens);
    }
    void AfterCamera(UnityEngine.Rendering.ScriptableRenderContext context,Camera cam)
    {
        if(cam!=lens)return;
        rendered=true;Cover(true);
    }

    float ResolveAt=>night?2.6f:2.7f;
    void LateUpdate()
    {
        if(age<.12f || !life)return;
        if(UiGuild.ReducedMotion || age>=ResolveAt+.25f || DungeonParty.Host)
        {
            if(film)DropShot();
            attempted=true;
            return;
        }
        if(!attempted)
        {
            attempted=true;
            try{FramePlayer();}
            catch(System.Exception error)
            {
                DropShot();
                Debug.LogWarning("Travel shot unavailable: "+error.Message);
            }
        }
        if(!lens)return;
        if(!rendered && age>.6f){DropShot();return;}
        // Hold the framing at the original spot. Never follow a player back into combat.
        if((life.transform.position-subject).sqrMagnitude>1.44f || !film || !film.IsCreated())
        {DropShot();return;}
        if(night)
        {
            var enemies=MonsterBrain.Living;
            for(int i=0;i<enemies.Count;i++)
                if(enemies[i] && (enemies[i].transform.position-subject).sqrMagnitude<144)
                {DropShot();return;}
        }
        float t=Mathf.InverseLerp(.5f,ResolveAt,age);
        Vector3 eye=night?start:Vector3.MoveTowards(start,aim,.85f*UiGuild.EaseOut(t));
        lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
    }

    void FramePlayer()
    {
        if(!life.TryGetComponent<PlayerAttack>(out var player)
            || !player.playerCamera || !life.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual"))return;
        var deck=GameObject.Find("CaravanFloor");
        if(!deck || !night && !CampHub.Current)return;
        subject=life.transform.position;
        var chest=(life.TryGetComponent<CharacterController>(out var body)?body.bounds.center:subject)
            +Vector3.up*.16f;
        var across=Vector3.ProjectOnPlane(deck.transform.position-subject,Vector3.up);
        if(across.sqrMagnitude>(night?12:64))return;
        bool small=!night && CampHub.Small;
        cover=CaravanDressing.Live?CaravanDressing.Live.Canopy:null;
        // Look down across the real cargo deck, or approach from the caravan toward the fire.
        var forward=night?deck.transform.forward:(CampHub.Fire-subject);
        forward=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.99f)return;
        var side=Vector3.Cross(Vector3.up,forward);
        aim=chest+(night?across*.24f:forward*.65f+side*.6f);
        for(int i=0;i<2;i++)
        {
            start=chest-forward*(night?2.35f:4.2f)+side*((i==0?1:-1)*(night?1.65f:1.25f))
                +Vector3.up*(night?1.35f:.37f);
            // The small camp: from the map table, over the party and the fire to the wagon.
            if(small){start=CampHub.Lens;aim=new Vector3(.2f,.95f,-1.65f);}
            var ray=start-chest;
            if(Physics.CheckSphere(start,.18f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || Physics.SphereCast(chest,.12f,ray.normalized,out _,ray.magnitude,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            film=new RenderTexture(768,336,24,RenderTextureFormat.Default){name="Caravan travel"};
            if(!film.Create()){DropShot();return;}
            lens=new GameObject("Caravan shot").AddComponent<Camera>();
            lens.transform.SetParent(transform,false);
            lens.targetTexture=film;
            lens.aspect=(float)film.width/film.height;
            lens.cullingMask=player.playerCamera.cullingMask & ~LayerMask.GetMask("UI");
            lens.clearFlags=CameraClearFlags.Skybox;
            lens.backgroundColor=UiGuild.Ink;
            // Clip the near face of the signs behind the party without changing their gameplay visibility.
            lens.nearClipPlane=night?.45f:small?.2f:2.35f;
            lens.farClipPlane=42;
            lens.fieldOfView=night?46:small?31:39;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=AfterCamera;
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=BeforeCamera;
            return;
        }
    }
    float Duration=>UiGuild.ReducedMotion?1.4f:4;
    void OnGUI()
    {
        if(age<0 || Event.current.type!=EventType.Repaint || GameKeys.Blocked || LoadingVeil.Showing)return;
        float u=Mathf.Min(Screen.width/1440f,Screen.height/900f);
        float old=UiGuild.Alpha;
        try
        {
            UiGuild.TextOverWorld(Screen.width-34*u,Screen.height-62*u,Gamepad.current!=null?"View / Backspace   Skip":"Backspace   Skip",20*u,UiGuild.Bone,true,1);
            bool motion=!UiGuild.ReducedMotion;
            float fade=motion?Mathf.Clamp01(age/.25f)*Mathf.Clamp01((Duration-age)/.35f):1;
            float reveal=motion && age<ResolveAt+.25f && (!attempted || rendered)?UiGuild.EaseOut((age-ResolveAt)/.25f):1;
            float x=54*u,y=Screen.height-200*u;
            if(rendered && film && motion)
            {
                float opacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,night?.4f:.5f,age))
                    *(1-Mathf.InverseLerp(ResolveAt,ResolveAt+.25f,age));
                UiGuild.Alpha=old*opacity;
                var frame=new Rect(x-24*u,y-240*u,496*u,217*u);
                UiGuild.Field(new Rect(frame.x-6*u,frame.y-6*u,frame.width+12*u,frame.height+16*u),u);
                UiGuild.Draw(frame,film,new Rect(0,0,1,1),Color.white);
                UiGuild.Rule(frame.x,frame.yMax,frame.width,u,night?UiGuild.Lapis:UiGuild.Sun);
            }
            UiGuild.Alpha=old*fade;
            Caption(x,y,u,reveal);
        }
        finally{UiGuild.Alpha=old;}
    }
    void Caption(float x,float y,float u,float reveal)
    {
        UiGuild.Field(new Rect(x-30*u,y-16*u,510*u,(114+45*reveal)*u),u,.8f);
        Crest(x,y+7*u,u);
        UiGuild.Heading(x+72*u,y,night?"Overnight":"Back at Camp",null,56*u,u);
        UiGuild.Rule(x,y+80*u,(146+247*reveal)*u,u,UiGuild.Sun);
        UiGuild.Alpha*=reveal;
        if(reveal<=0)return;
        UiGuild.Draw(new Rect(x,y+102*u,16*u,16*u),"diamond_solid",UiGuild.Sun);
        UiGuild.Text(x+30*u,y+95*u,UiGuild.Fit(detail,23*u,true,416*u),23*u,UiGuild.Bone,true);
    }
    void Crest(float x,float y,float u)
    {
        // Scan lines for a crescent or a tent with its flap open.
        int height=Mathf.Max(1,Mathf.RoundToInt(52*u));
        for(int i=0;i<height;i++)
        {
            float t=(i+.5f)/height;
            float outer=night?Mathf.Sqrt(1-Mathf.Pow(2*t-1,2))*26:t*32;
            float inner=night?Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(2*t-.88f,2)))*25-11:Mathf.Max(0,t-.42f)*20;
            float width=Mathf.Clamp(outer-inner,0,outer*2);
            UiGuild.Fill(new Rect(x+(32-outer)*u,Mathf.Round(y)+i,width*u,1),UiGuild.Sun);
            if(!night)UiGuild.Fill(new Rect(x+(32+inner)*u,Mathf.Round(y)+i,width*u,1),UiGuild.Sun);
        }
        if(night)UiGuild.Draw(new Rect(x+37*u,y+10*u,13*u,13*u),"diamond_solid",UiGuild.Sun);
    }
}
