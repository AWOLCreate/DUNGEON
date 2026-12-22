using UnityEngine;
using UnityEngine.SceneManagement;

// RR-004: a new character's first minutes. On the first arrival at camp with no starting kit chosen, the setup runs:
// the mirror (appearance), then the starting kits (the presets, which only suggest), then the Starting Armory. After
// that one line at the top of the screen names the next step of the first loop: choose a kit, set out from the
// expedition table, carve and loot in Kista, extract, turn in at the guild. It hides after the first turn-in and can
// be turned off in Settings (Accessibility: Guidance). Three stops 6: the step is shown by a mark in the world
// (Target, drawn by GuideMarker); the line of words is drawn only under "Markers and words". Progress is kept beside the character.
public sealed class FirstSteps : MonoBehaviour
{
    public enum Stage{Kit,Armory,SetOut,Carve,Extract,Guild,Done}
    static string Key=>CharacterSkills.StorageKey+".FirstSteps";
    public static Stage Reached {get=>(Stage)PlayerPrefs.GetInt(Key,0);private set{if(value<=Reached)return;PlayerPrefs.SetInt(Key,(int)value);PlayerPrefs.Save();}}
    public static void Reset(){PlayerPrefs.DeleteKey(Key);PlayerPrefs.DeleteKey(Key+".Keys");setupDone=SettingUp=false;Still=Astray=0;}
    // Which control reminders this character has already been shown (GuideMarker), one bit each. A character past the first
    // turn-in needs none.
    public static bool Teaching=>!DungeonParty.Guest && Reached<Stage.Done;
    public static bool Taught(GuideMarker.Lesson l)=>(PlayerPrefs.GetInt(Key+".Keys",0)&1<<(int)l)!=0;
    public static void Teach(GuideMarker.Lesson l){PlayerPrefs.SetInt(Key+".Keys",PlayerPrefs.GetInt(Key+".Keys",0)|1<<(int)l);PlayerPrefs.Save();}
    // Test runs skip the automatic setup unless a trial asks for it.
    public static bool ForceSetup;
    static bool setupDone;
    // True while the first visit is being taken, seated at the fire.
    public static bool SettingUp {get;private set;}
    static FirstSteps live;
    int pickedAtEntry=-1;bool mirrorShown;
    GUIStyle line,small;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(live)return;
        var go=new GameObject("First steps");DontDestroyOnLoad(go);live=go.AddComponent<FirstSteps>();
        SceneManager.sceneLoaded+=(s,m)=>Arrived(s.name);
        Carvable.CarvedOne+=(c,d,l)=>{if(Reached>=Stage.SetOut)Reached=Stage.Extract;};
        Arrived(SceneManager.GetActiveScene().name);
    }
    static void Arrived(string scene)
    {
        if(DungeonParty.Guest)return;
        if(scene=="DungeonScene" && Reached>=Stage.SetOut){Reached=Stage.Carve;if(live)live.pickedAtEntry=-1;}
        else if((scene=="CampScene" || scene=="GuildScene") && Reached>=Stage.Carve && Reached<Stage.Guild)Reached=Stage.Guild;
    }
    // RunManager.CommitGuildTurnIn: the first loop is complete.
    public static void TurnedIn(){if(Reached>=Stage.SetOut)Reached=Stage.Done;}
    // What the line says now, or "" when nothing is shown.
    public static string Objective()
    {
        if(!GameSettings.Objectives || DungeonParty.Guest || SceneManager.GetActiveScene().name==TitleScreen.SceneName)return "";
        string skills=ControlBindings.Label(ControlAction.Skills);
        if(CharacterSkills.Preset==StartingPreset.None)return "Choose a starting kit: press "+skills;
        if(StartingArmory.Enabled && !StartingArmory.Claimed)return "Pick your gear in the Starting Armory: press "+skills;
        if(Reached<Stage.SetOut)
        {
            // A character who already has a campaign behind them (made before this line existed) is not walked through it.
            bool veteran=PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation",0)>0 || RunManager.Instance && RunManager.Instance.cycleNumber>1;
            Reached=veteran?Stage.Done:Stage.SetOut;
            if(veteran)return "";
        }
        string scene=SceneManager.GetActiveScene().name;
        return Reached switch
        {
            Stage.SetOut=>"Go to the expedition table and set out for Kista",
            Stage.Carve=>$"Fell a creature, carve it ({ControlBindings.Label(ControlAction.Use)}) and take what you find",
            Stage.Extract=>scene=="DungeonScene"?"Find the way out and extract to camp":"Set out again, or bring your finds to the guild",
            Stage.Guild=>scene=="GuildScene"?"Turn in your finds at the guild counter":RunManager.Instance && RunManager.Instance.currentDay<=1?"Rest, then go to the guild tomorrow to turn in your finds":"Go to the guild and turn in your finds",
            _=>""
        };
    }
    public static bool Showing=>Objective()!="";
    // ---- the marker ---------------------------------------------------------------------------------------------------------
    // Where the next step is and the glyph that says what it is (GuideMarker draws it). glyph is null when there is none.
    public readonly struct Aim
    {
        public readonly Vector3 at;public readonly string glyph;public readonly Transform on;
        public Aim(Vector3 at,string glyph,Transform on){this.at=at;this.glyph=glyph;this.on=on;}
    }
    // Seconds spent standing about at camp or guild, and seconds spent under the ground no nearer to the way out.
    public static float Still {get;set;}
    public static float Astray {get;set;}
    public const float StillFor=30,AstrayFor=45,BodyReach=12;
    static Aim On(StopKind kind,string glyph)=>HubStop.Of(kind) is { } s && s?Over(s,glyph):default;
    // The top of a thing: over its boxes, or over the thing itself.
    static Aim Over(Component c,string glyph)
    {
        var at=c.transform.position;bool any=false;float top=0;
        var mid=c is HubStop stop?stop.Centre:at;
        foreach(var box in c.GetComponentsInChildren<Collider>())if(box.enabled){top=any?Mathf.Max(top,box.bounds.max.y):box.bounds.max.y;if(!any && c is not HubStop)mid=box.bounds.center;any=true;}
        return new Aim(new Vector3(mid.x,any?top:mid.y,mid.z),glyph,c.transform);
    }
    // Pure: it reads the state of play and changes nothing.
    public static Aim Target()
    {
        var run=RunManager.Instance;var me=DungeonParty.Local<Health>();
        if(GameSettings.Guidance==GameSettings.Guide.Off || DungeonParty.Guest || !run || !me)return default;
        string scene=SceneManager.GetActiveScene().name;
        bool camp=scene=="CampScene",guild=scene=="GuildScene",dungeon=scene=="DungeonScene";
        if(CharacterSkills.Preset==StartingPreset.None || StartingArmory.Enabled && !StartingArmory.Claimed)
            return camp?On(StopKind.Fire,"glyph_journal"):default;
        var stage=Reached;
        if(stage<Stage.SetOut)
        {
            bool veteran=PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation",0)>0 || run.cycleNumber>1;
            stage=veteran?Stage.Done:Stage.SetOut;
        }
        bool due=run.currentDay>=run.maxDays && run.GetRemainingQuotaValue()>0 && !run.CycleResolved;
        // After the first turn-in only a player who has come to a stand, or one whose last day is here with the quota owed.
        if(stage==Stage.Done && !((camp || guild) && (due || Still>=StillFor)))return default;
        if(dungeon)
        {
            if(stage==Stage.Carve)return Body(me) is { } b && b?Over(b,"glyph_carve"):default;
            if(stage!=Stage.Extract && stage!=Stage.Guild)return default;
            if(Underground(me.transform.position))return Astray>=AstrayFor && WayOut() is { } door && door?Over(door,"glyph_leave"):default;
            var wagon=Object.FindAnyObjectByType<CaravanZone>();
            if(wagon && wagon.IsPlayerInside(me.gameObject))return On(StopKind.Leave,"glyph_bell");
            return wagon?Over(wagon,"glyph_caravan"):default;
        }
        var bag=me.GetComponent<Inventory>();
        bool carries=bag && bag.items.Exists(i=>Sells(bag,i));
        if(guild)
        {
            var floor=Object.FindAnyObjectByType<SellZone>();
            if(!run.CycleResolved && floor)
            {
                if(floor.HasLoot())return On(StopKind.Counter,"glyph_pay");
                if(carries)return new Aim(Low(floor),"glyph_deliver",floor.transform);
            }
            return default;
        }
        if(!camp)return default;
        bool open=run.currentDay>1;
        // Past the first loop the guild is only pointed at when it is wanted.
        if(stage==Stage.Done && !due && !carries)open=false;
        return stage==Stage.SetOut?On(StopKind.Table,"glyph_expedition"):On(StopKind.Table,open?"glyph_guild":"glyph_expedition");
    }
    static bool Sells(Inventory bag,LootItemData i)=>i!=null && i.value>0 && !i.equipped && !(i.definition && i.definition.category==ItemKind.Consumable);
    static Vector3 Low(Component floor)=>floor.TryGetComponent<Collider>(out var c)?new Vector3(c.bounds.center.x,c.bounds.min.y+.4f,c.bounds.center.z):floor.transform.position;
    public static bool Underground(Vector3 at)=>KistaWorld.Live && KistaWorld.Live.Indoors(at);
    // The door that leads back outside: the one under the ground, nearest to its mouth.
    static DungeonDoorInteractable WayOut()
    {
        foreach(var d in Object.FindObjectsByType<DungeonDoorInteractable>(FindObjectsSortMode.None))if(d.Out)return d;
        return null;
    }
    static Carvable Body(Health me)
    {
        Carvable best=null;float near=BodyReach;var eye=me.transform.position+Vector3.up*1.5f;
        foreach(var c in Object.FindObjectsByType<Carvable>(FindObjectsSortMode.None))
        {
            if(!c.CanCarve)continue;
            float d=Vector3.Distance(me.transform.position,c.transform.position);
            if(d>=near)continue;
            var to=c.transform.position+Vector3.up*.5f;bool seen=true;
            foreach(var h in Physics.RaycastAll(eye,to-eye,(to-eye).magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!h.collider.transform.IsChildOf(c.transform) && !h.collider.transform.IsChildOf(me.transform) && !h.collider.GetComponentInParent<LootItem>() && !h.collider.GetComponentInParent<MonsterBrain>()){seen=false;break;}
            if(seen){best=c;near=d;}
        }
        return best;
    }
    // Come to a stand: the same few steps, with no menu open. Astray: no three metres nearer to the way out.
    Vector3 stood;float closest=float.PositiveInfinity;
    void Clocks(string scene)
    {
        var me=DungeonParty.Local<CombatController>();
        if(!me)return;
        var at=me.transform.position;
        bool hub=scene=="CampScene" || scene=="GuildScene";
        if(!hub || me.MenuOpen || (at-stood).sqrMagnitude>2.25f){stood=at;Still=0;}else Still+=Time.deltaTime;
        if(scene!="DungeonScene" || Reached!=Stage.Extract && Reached!=Stage.Guild || !Underground(at)){closest=float.PositiveInfinity;Astray=0;return;}
        if(!way)way=WayOut();
        float far=way?Vector3.Distance(at,way.transform.position):0;
        if(far<closest-3){closest=far;if(Astray<AstrayFor)Astray=0;}else Astray+=Time.deltaTime;
    }
    DungeonDoorInteractable way;
    // RR-004: the controls the next step needs, under the objective, so a new player never has to open the controls list.
    public static string Hint()
    {
        string text=Objective();
        if(text=="")return "";
        // Every key named here is the player's own binding (build queue item 3).
        static string L(ControlAction a)=>ControlBindings.Label(a);
        if(text.EndsWith("press "+L(ControlAction.Skills)))return $"{L(ControlAction.Skills)} opens Skills & Magic. Its Controls tab lists every key.";
        string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        string guard=L(ControlAction.Guard);
        guard=guard=="Right mouse"?"right mouse":guard;
        return Reached switch
        {
            Stage.SetOut=>$"{L(ControlAction.Forward)} {L(ControlAction.Left)} {L(ControlAction.Back)} {L(ControlAction.Right)} to move, {L(ControlAction.Sprint)} to sprint. Look at the expedition table and click Plan expedition.",
            Stage.Carve=>$"Left mouse attacks, {guard} guards, {L(ControlAction.Dodge)} dodges. Press {L(ControlAction.Use)} on a fallen creature to carve it; {L(ControlAction.PickUp)} picks things up.",
            Stage.Extract=>scene=="DungeonScene"?"Walk back out the way you came. At the caravan, look at Return to Camp and click.":$"{L(ControlAction.Inventory)} opens your pack.",
            _=>""
        };
    }
    void Update()
    {
        if(DungeonParty.Guest)return;
        string scene=SceneManager.GetActiveScene().name;
        Clocks(scene);
        // The line of words used to move the first step on as it was drawn; with marks only, it is asked here.
        if(Reached<Stage.SetOut && Time.frameCount%10==0)Objective();
        // In the dungeon, picking anything up counts as looting.
        if(scene=="DungeonScene" && Reached==Stage.Carve)
        {
            var bag=DungeonParty.Local<Inventory>();
            if(bag){if(pickedAtEntry<0)pickedAtEntry=bag.items.Count;else if(bag.items.Count>pickedAtEntry)Reached=Stage.Extract;}
        }
        if(scene=="CampScene" && !setupDone && Time.timeSinceLevelLoad>1.5f && CharacterSkills.Preset==StartingPreset.None && (ForceSetup || !TitleScreen.Harness()))Setup();
        if(SettingUp && (scene!="CampScene" || setupDone))
        {
            var skills=DungeonParty.Local<SkillsPanel>();
            if(scene!="CampScene" || !skills || !skills.IsOpen){SettingUp=false;CampfireSeat.EndVisit(DungeonParty.Local<PlayerAttack>());}
        }
    }
    // Appearance first, then the kits and the Armory in the Skills menu (one after the other, as each closes).
    void Setup()
    {
        var skills=DungeonParty.Local<SkillsPanel>();
        if(!skills)return;
        // The whole of it is taken at the camp fire, already seated.
        if(!SettingUp){SettingUp=true;CampfireSeat.Visit(DungeonParty.Local<PlayerAttack>());}
        var mirror=AppearanceMirror.Live;
        if(!mirrorShown && mirror){if(mirror.IsOpen){mirrorShown=true;return;}if(mirror.Open()){mirrorShown=true;return;}}
        if(mirror && mirror.IsOpen)return;
        mirrorShown=true;
        if(!skills.IsOpen && skills.OpenAt(0))setupDone=true;
    }
    // The words: only for those who ask for them (Guidance: Markers and words).
    public static int Boxes {get;private set;}
    void OnGUI()
    {
        if(GameSettings.Guidance!=GameSettings.Guide.Words)return;
        if(GuildTravel.Active || GuildHud.Showing && GuildHud.Live.Said!="")return;
        string text=Objective();
        if(text=="")return;
        var me=DungeonParty.Local<CombatController>();
        if(me && me.MenuOpen)return;
        if(SettingsMenu.Live && SettingsMenu.Live.Open || DeathScreen.Showing)return;
        float s=GameSettings.Scale;
        Boxes++;
        line??=new GUIStyle(GUI.skin.box){fontSize=15,alignment=TextAnchor.MiddleCenter,wordWrap=false,normal={textColor=new Color(.98f,.86f,.6f)}};
        line.fontSize=Mathf.RoundToInt(15*s);
        float w=line.CalcSize(new GUIContent(text)).x+40;
        var goal=new Rect(Screen.width*.5f-w*.5f,Screen.height*.085f,w,28*s);
        UiGuild.Field(goal,.62f*s,.92f);
        UiGuild.Draw(new Rect(goal.x+8,goal.center.y-4,8,8),"diamond_solid",UiGuild.Sun);
        GUI.Label(goal,text,line);
        string hint=Hint();
        if(hint=="")return;
        small??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=false,normal={textColor=new Color(.9f,.88f,.82f)}};
        small.fontSize=Mathf.RoundToInt(13*s);
        float hw=small.CalcSize(new GUIContent(hint)).x+24;
        var shade=GUI.color;GUI.color=new Color(0,0,0,.55f);
        GUI.DrawTexture(new Rect(Screen.width*.5f-hw*.5f,Screen.height*.085f+29*s,hw,22*s),Texture2D.whiteTexture);
        GUI.color=shade;
        GUI.Label(new Rect(Screen.width*.5f-hw*.5f,Screen.height*.085f+29*s,hw,22*s),hint,small);
    }
}
