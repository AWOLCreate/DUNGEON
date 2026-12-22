using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The mirror (O at the guild or the camp): the player's own body, wearing what is being tried, seen through a camera
// that turns around it and zooms. Every choice shows at once on the real character; Save keeps it, Cancel (or Esc)
// puts the kept look back. Pieces not yet earned can be tried but not kept; gold pieces are bought here at the guild.
// Also installs WornLook on player bodies.
public sealed class AppearanceMirror : MonoBehaviour
{
    public static AppearanceMirror Live {get;private set;}
    public bool IsOpen=>open;
    public Appearance.Look Editing=>editing;
    public Camera Preview=>view;
    public float Turn {get=>turn;set=>turn=value;}
    public float Zoom {get=>zoom;set=>zoom=Mathf.Clamp(value,0,1);}
    bool open,savedVisible;CursorLockMode savedLock;
    Appearance.Look editing;
    CombatController combat;Inventory bag;Transform who;
    Camera view;Light lamp;RenderTexture image;
    float turn=180,zoom=.35f,nextScan;
    string notice="";
    Vector2 scroll;
    void Awake()=>Live=this;
    static bool Allowed=>SceneManager.GetActiveScene().name is "GuildScene" or "CampScene";
    void Update()
    {
        if(Time.unscaledTime>=nextScan)
        {
            nextScan=Time.unscaledTime+.5f;
            foreach(var body in FindObjectsByType<LiveCharacterAnimation>())
                if(body.GetComponent<PlayerAttack>() && !body.GetComponent<WornLook>())body.gameObject.AddComponent<WornLook>();
        }
        var k=UnityEngine.InputSystem.Keyboard.current;
        if(!open)
        {
            if(k!=null && GameKeys.Pressed(k.oKey) && Allowed)Open();
            return;
        }
        if((k!=null && (GameKeys.Pressed(k.escapeKey) || GameKeys.Pressed(k.oKey))) || !Allowed || !who || (combat && combat.Phase==CombatPhase.Disabled)){Cancel();return;}
        if(k!=null){if(GameKeys.Held(k.leftArrowKey))turn+=120*Time.unscaledDeltaTime;if(GameKeys.Held(k.rightArrowKey))turn-=120*Time.unscaledDeltaTime;}
        Aim();
    }
    public bool Open()
    {
        if(open)return true;
        var player=FindObjectsByType<WornLook>().FirstOrDefault();
        if(!player)return false;
        who=player.transform;combat=player.GetComponent<CombatController>();bag=player.GetComponent<Inventory>();
        if(combat && (combat.MenuOpen || !combat.TryOpenMenu()))return false;
        open=true;if(combat)combat.MenuOpen=true;
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        editing=Appearance.Saved.Copy();Appearance.Preview(editing);notice="";
        turn=180;zoom=.35f;
        image=new RenderTexture(512,640,24){name="Mirror"};
        view=new GameObject("Mirror Camera").AddComponent<Camera>();
        view.targetTexture=image;view.fieldOfView=30;view.nearClipPlane=.05f;view.farClipPlane=60;
        view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.12f,.11f,.13f);
        // A soft lamp beside the mirror so the face is lit whatever the room's light does.
        lamp=new GameObject("Mirror Lamp").AddComponent<Light>();
        lamp.type=LightType.Point;lamp.range=7;lamp.intensity=2.2f;lamp.color=new Color(1f,.95f,.88f);lamp.shadows=LightShadows.None;ShadowBudget.Fill.Add(lamp);
        Aim();
        AudioCuePlayer.UI("PackOpen");
        return true;
    }
    void Aim()
    {
        if(!view || !who)return;
        float dist=Mathf.Lerp(4.2f,1.6f,zoom),height=Mathf.Lerp(1.0f,1.45f,zoom);
        var focus=who.position+Vector3.up*height;
        var dir=Quaternion.Euler(0,who.eulerAngles.y+turn,0)*Vector3.back;
        view.transform.SetPositionAndRotation(focus+dir*dist+Vector3.up*.25f,Quaternion.LookRotation(-dir*dist-Vector3.up*.25f));
        // Anything more than a body's width in front of the player (counters, signs) is cut away.
        view.nearClipPlane=Mathf.Max(.05f,dist-1.1f);
        if(lamp)lamp.transform.position=focus+Quaternion.Euler(0,35,0)*dir*2.2f+Vector3.up*1.2f;
    }
    public bool Save()
    {
        bool ok=Appearance.Keep(editing,out notice);
        AudioCuePlayer.UI(ok?"Confirm":"Denied");
        if(ok)Close();
        return ok;
    }
    public void Cancel(){Appearance.EndPreview();Close();}
    void Close()
    {
        if(!open)return;
        open=false;
        if(combat)combat.MenuOpen=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        if(view)Destroy(view.gameObject);
        if(lamp)Destroy(lamp.gameObject);
        if(image){image.Release();Destroy(image);}
        AudioCuePlayer.UI("PackClose");
    }
    public void Choose(Appearance.Look look){editing=look.Copy();Appearance.Preview(editing);}
    void Changed()=>Appearance.Preview(editing);
    void OnGUI()
    {
        if(!open)return;
        var box=new Rect(Screen.width*.5f-430,Screen.height*.5f-290,860,580);
        using var scale=new GuildSheet.Scale(860,580,GameSettings.Scale);
        GuildSheet.Frame(box);
        var head=new GUIStyle(GUI.skin.label){font=UiGuild.Face,fontSize=20,fontStyle=FontStyle.Bold};
        var body=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};
        var small=new GUIStyle(body){fontSize=12};
        GUI.Label(new Rect(box.x+16,box.y+10,500,30),"Mirror",head);
        GUI.Label(new Rect(box.x+110,box.y+16,560,22),"Cosmetic only: appearance never changes combat, armour or weight.",small);
        // The picture: drag to turn, wheel to zoom.
        var pic=new Rect(box.x+16,box.y+48,384,480);
        if(image)GUI.DrawTexture(pic,image,ScaleMode.ScaleAndCrop);
        var e=Event.current;
        if(pic.Contains(e.mousePosition))
        {
            if(e.type==EventType.MouseDrag){turn-=e.delta.x*.6f;e.Use();}
            if(e.type==EventType.ScrollWheel){Zoom-=e.delta.y*.03f;e.Use();}
        }
        if(GUI.Button(new Rect(pic.x,pic.yMax+6,60,24),"<"))turn+=30;
        if(GUI.Button(new Rect(pic.x+64,pic.yMax+6,60,24),">"))turn-=30;
        GUI.Label(new Rect(pic.x+132,pic.yMax+8,50,22),"Zoom",small);
        Zoom=GUI.HorizontalSlider(new Rect(pic.x+175,pic.yMax+12,200,20),zoom,0,1);
        // The choices.
        var list=new Rect(box.x+416,box.y+48,428,430);
        float y=list.y;
        foreach(Appearance.Slot slot in System.Enum.GetValues(typeof(Appearance.Slot)))
        {
            var options=new[]{""}.Concat(Appearance.Pieces.Where(p=>p.slot==slot).Select(p=>p.id)).ToArray();
            string current=Appearance.Get(editing,slot);
            int i=System.Array.IndexOf(options,current);
            var piece=Appearance.Find(current);
            string name=piece?.name??"None";
            string unlock=piece?.unlock??"";
            int pick=Row(ref y,list,SlotName(slot),name,i,options.Length,unlock,current,body,small);
            if(pick!=i){Appearance.Set(editing,slot,options[pick]);Changed();}
        }
        editing.skin=Swatch(ref y,list,"Skin tone",Appearance.Skins,"skin",editing.skin,body,small);
        editing.hairColour=Swatch(ref y,list,"Hair colour",Appearance.HairColours,"hair",editing.hairColour,body,small);
        editing.dye=Swatch(ref y,list,"Cloth dye",Appearance.Dyes,"dye",editing.dye,body,small);
        editing.trim=Swatch(ref y,list,"Trim",Appearance.Trims,"trim",editing.trim,body,small);
        if(Appearance.HairHidden(editing) && editing.hair!="")GUI.Label(new Rect(list.x,y,list.width,20),"Hair is tucked under the hood or helmet.",small);
        y+=24;
        // Presets: keep this look in a slot, or try one kept earlier.
        for(int p=0;p<Appearance.PresetCount;p++)
        {
            GUI.Label(new Rect(list.x,y,90,24),"Preset "+(p+1),body);
            if(GUI.Button(new Rect(list.x+90,y,110,24),"Store here")){Appearance.StorePreset(p,editing);notice="Stored in preset "+(p+1)+".";}
            var kept=Appearance.Preset(p);
            GUI.enabled=kept!=null;
            if(GUI.Button(new Rect(list.x+206,y,110,24),"Try it")){Choose(kept);notice="Trying preset "+(p+1)+".";}
            GUI.enabled=true;
            y+=28;
        }
        GUI.Label(new Rect(box.x+416,box.yMax-70,428,40),notice,body);
        if(GUI.Button(new Rect(box.xMax-236,box.yMax-34,104,26),"Save"))Save();
        if(GUI.Button(new Rect(box.xMax-124,box.yMax-34,104,26),"Cancel"))Cancel();
        GUI.Label(new Rect(box.x+16,box.yMax-26,400,20),"Drag or arrows to turn, wheel to zoom, Esc to cancel",small);
    }
    static string SlotName(Appearance.Slot s)=>s switch{Appearance.Slot.Hair=>"Hair",Appearance.Slot.Face=>"Face",Appearance.Slot.Head=>"Hood or helm",Appearance.Slot.Cloak=>"Cloak",_=>"Accessory"};
    int Row(ref float y,Rect list,string label,string name,int index,int count,string unlock,string key,GUIStyle body,GUIStyle small)
    {
        GUI.Label(new Rect(list.x,y,110,24),label,body);
        int pick=index;
        if(GUI.Button(new Rect(list.x+112,y,26,24),"<"))pick=(index-1+count)%count;
        GUI.Label(new Rect(list.x+144,y,150,24),name,body);
        if(GUI.Button(new Rect(list.x+296,y,26,24),">"))pick=(index+1)%count;
        Status(list,y,unlock,key,small);
        y+=30;
        return pick;
    }
    int Swatch(ref float y,Rect list,string label,Appearance.Swatch[] palette,string kind,int index,GUIStyle body,GUIStyle small)
    {
        GUI.Label(new Rect(list.x,y,110,24),label,body);
        int pick=index;
        if(GUI.Button(new Rect(list.x+112,y,26,24),"<"))pick=(index-1+palette.Length)%palette.Length;
        var old=GUI.color;GUI.color=palette[index].colour;GUI.DrawTexture(new Rect(list.x+144,y+4,16,16),Texture2D.whiteTexture);GUI.color=old;
        GUI.Label(new Rect(list.x+164,y,130,24),palette[index].name,body);
        if(GUI.Button(new Rect(list.x+296,y,26,24),">"))pick=(index+1)%palette.Length;
        Status(list,y,palette[index].unlock,Appearance.Key(kind,palette[index]),small);
        y+=30;
        if(pick!=index){index=pick;Appearance.Preview(Rebuilt(kind,pick));}
        return index;
    }
    Appearance.Look Rebuilt(string kind,int pick)
    {
        switch(kind){case "skin":editing.skin=pick;break;case "hair":editing.hairColour=pick;break;case "dye":editing.dye=pick;break;default:editing.trim=pick;break;}
        return editing;
    }
    void Status(Rect list,float y,string unlock,string key,GUIStyle small)
    {
        if(Appearance.Owns(unlock,key))return;
        int price=Appearance.Price(unlock);
        if(price>0)
        {
            if(GUI.Button(new Rect(list.x+328,y,100,24),"Buy "+price+"g"))
                AudioCuePlayer.UI(Appearance.Buy(bag,unlock,key,out notice)?"Confirm":"Denied");
        }
        else GUI.Label(new Rect(list.x+328,y,100,28),Appearance.Describe(unlock),small);
    }
}
