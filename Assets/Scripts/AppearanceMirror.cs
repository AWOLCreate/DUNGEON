using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The mirror (O at the guild or the camp): the player's own body, wearing what is being tried, seen through a camera
// that turns around it and zooms. Every choice shows at once on the real character; Save keeps it, Cancel (or Esc)
// puts the kept look back. Pieces not yet earned can be tried but not kept; gold pieces are bought here at the guild.
// The choices are on three pages: the head (the camera comes close), the clothes (it stands back) and the presets. A name opens
// the whole list of its kind; colours are picked straight from their squares.
// Also installs WornLook on player bodies.
public sealed class AppearanceMirror : MonoBehaviour
{
    public static AppearanceMirror Live {get;private set;}
    public bool IsOpen=>open;
    public Appearance.Look Editing=>editing;
    public Camera Preview=>view;
    public float Turn {get=>turn;set=>turn=value;}
    public float Zoom {get=>zoom;set{zoom=Mathf.Clamp(value,0,1);glide=-1;}}
    bool open,savedVisible;CursorLockMode savedLock;
    Appearance.Look editing;
    CombatController combat;Inventory bag;Transform who;
    Camera view;Light lamp;RenderTexture image;
    float turn=180,zoom=.35f,nextScan;
    string notice="";
    Vector2 scroll;
    // Which page is open, which list of pieces stands over it, and where the camera is gliding to (-1: nowhere).
    public enum Page{Head,Clothes,Presets}
    public Page Showing {get;private set;}
    public Appearance.Slot? Listing {get;private set;}
    const float Near=.92f,Far=.12f;
    float glide=-1;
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
        if(glide>=0){zoom=Mathf.MoveTowards(zoom,glide,2.4f*Time.unscaledDeltaTime);if(zoom==glide)glide=-1;}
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
        turn=180;zoom=.35f;GoTo(Page.Head);
        image=new RenderTexture(512,640,24){name="Mirror"};
        view=new GameObject("Mirror Camera").AddComponent<Camera>();
        view.targetTexture=image;view.fieldOfView=30;view.nearClipPlane=.05f;view.farClipPlane=60;
        view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.12f,.11f,.13f);
        // A soft lamp beside the mirror so the face is lit whatever the room's light does.
        EyeActor.Watch=view.transform;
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
        open=false;EyeActor.Watch=null;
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
        float slid=GUI.HorizontalSlider(new Rect(pic.x+175,pic.yMax+12,200,20),zoom,0,1);
        if(slid!=zoom)Zoom=slid;       // only a hand on it stops the glide
        // The choices.
        for(int i=0;i<3;i++)
        {
            var page=(Page)i;
            if(GuildSheet.Tab(new Rect(box.x+416+i*112,box.y+46,108,27),PageName(page),Showing==page) && Showing!=page)GoTo(page);
        }
        var list=new Rect(box.x+416,box.y+82,428,412);
        float y=list.y;
        if(Listing is Appearance.Slot slot)Choices(slot,list,body,small);
        else if(Showing==Page.Head)HeadRows(ref y,list,body,small);
        else if(Showing==Page.Clothes)ClothesRows(ref y,list,body,small);
        else PresetRows(ref y,list,body,small);
        GUI.Label(new Rect(box.x+416,box.yMax-74,428,36),notice,body);
        if(GUI.Button(new Rect(box.xMax-236,box.yMax-34,104,26),"Save"))Save();
        if(GUI.Button(new Rect(box.xMax-124,box.yMax-34,104,26),"Cancel"))Cancel();
        GUI.Label(new Rect(box.x+16,box.yMax-21,400,20),"Drag or arrows to turn, wheel to zoom, Esc to cancel",small);
    }
    static string PageName(Page p)=>p==Page.Head?"Head":p==Page.Clothes?"Clothes":"Presets";
    public void GoTo(Page page)
    {
        Showing=page;Listing=null;notice="";
        glide=page==Page.Head?Near:page==Page.Clothes?Far:.3f;
    }
    void HeadRows(ref float y,Rect list,GUIStyle body,GUIStyle small)
    {
        Piece(ref y,list,Appearance.Slot.Hair,body,small);
        Piece(ref y,list,Appearance.Slot.Beard,body,small);
        editing.hairColour=Swatch(ref y,list,"Hair colour",Appearance.HairColours,"hair",editing.hairColour,body,small);
        editing.skin=Swatch(ref y,list,"Skin tone",Appearance.Skins,"skin",editing.skin,body,small);
        Piece(ref y,list,Appearance.Slot.Face,body,small);
        // These change nothing on the other faces, so they are only offered with the drawn one.
        if(editing.face==EyeActor.Piece)
        {
            Pick(ref y,list,"Eye type",Appearance.EyeTypes,ref editing.eyes,body,small);
            Pick(ref y,list,"Eyebrow type",Appearance.BrowTypes,ref editing.brows,body,small);
            Pick(ref y,list,"Pupils",Appearance.Pupils,ref editing.pupil,body,small);
            editing.eyeColour=Swatch(ref y,list,"Eye colour",Appearance.EyeColours,"eyes",editing.eyeColour,body,small);
        }
        Piece(ref y,list,Appearance.Slot.Wear,body,small);
        string note=Appearance.HairHidden(editing) && editing.hair!=""?"Hair is tucked under the hood or helmet.":
            editing.wear=="Wear_Kerchief" && (editing.beard!="" || editing.face=="Face_Beard")?"The kerchief covers the beard.":"";
        if(note!="")GUI.Label(new Rect(list.x,y,list.width,20),note,small);
    }
    void ClothesRows(ref float y,Rect list,GUIStyle body,GUIStyle small)
    {
        Piece(ref y,list,Appearance.Slot.Outfit,body,small);
        editing.dye2=Swatch(ref y,list,"Outfit dye",Appearance.Dyes,"dye2",editing.dye2,body,small);
        Piece(ref y,list,Appearance.Slot.Head,body,small);
        Piece(ref y,list,Appearance.Slot.Cloak,body,small);
        Piece(ref y,list,Appearance.Slot.Extra,body,small);
        editing.dye=Swatch(ref y,list,"Cloth dye",Appearance.Dyes,"dye",editing.dye,body,small);
        editing.trim=Swatch(ref y,list,"Trim",Appearance.Trims,"trim",editing.trim,body,small);
        GUI.Label(new Rect(list.x,y+4,list.width,36),"Armour is worn over the outfit: only the clothes under it are put away.",small);
    }
    // Presets keep a look in a slot, or bring back one kept earlier.
    void PresetRows(ref float y,Rect list,GUIStyle body,GUIStyle small)
    {
        for(int p=0;p<Appearance.PresetCount;p++)
        {
            GUI.Label(new Rect(list.x,y,90,24),"Preset "+(p+1),body);
            if(GUI.Button(new Rect(list.x+90,y,110,24),"Store here")){Appearance.StorePreset(p,editing);notice="Stored in preset "+(p+1)+".";}
            var kept=Appearance.Preset(p);
            GUI.enabled=kept!=null;
            if(GUI.Button(new Rect(list.x+206,y,110,24),"Try it")){Choose(kept);notice="Trying preset "+(p+1)+".";}
            GUI.enabled=true;
            y+=30;
        }
        y+=14;
        if(GUI.Button(new Rect(list.x,y,200,26),"Surprise me")){Choose(Surprise());notice="A look made from what is yours.";}
        if(GUI.Button(new Rect(list.x+206,y,200,26),"Start over")){Choose(Appearance.Look.Fresh());notice="The drawn face and nothing else.";}
        y+=34;
        GUI.Label(new Rect(list.x,y,list.width,40),"Nothing here is kept until you press Save.",small);
    }
    // A look at random, from pieces and colours already earned.
    static Appearance.Look Surprise()
    {
        var l=new Appearance.Look();
        string One(Appearance.Slot slot,float chance)
        {
            var own=Appearance.Pieces.Where(p=>p.slot==slot && Appearance.Owns(p.unlock,Appearance.Key(p))).ToArray();
            return own.Length==0 || Random.value>chance?"":own[Random.Range(0,own.Length)].id;
        }
        int Of(Appearance.Swatch[] colours,string kind)
        {
            for(int tries=0;tries<20;tries++){int i=Random.Range(0,colours.Length);if(Appearance.Owns(colours[i].unlock,Appearance.Key(kind,colours[i])))return i;}
            return 0;
        }
        l.hair=One(Appearance.Slot.Hair,.9f);l.beard=One(Appearance.Slot.Beard,.35f);l.wear=One(Appearance.Slot.Wear,.2f);l.head=One(Appearance.Slot.Head,.3f);
        l.outfit=One(Appearance.Slot.Outfit,1);l.cloak=One(Appearance.Slot.Cloak,.4f);l.extra=One(Appearance.Slot.Extra,.5f);l.face=EyeActor.Piece;
        l.eyes=Random.Range(0,Appearance.EyeTypes.Length);l.brows=Random.Range(0,Appearance.BrowTypes.Length);l.pupil=Random.Range(0,Appearance.Pupils.Length);
        l.skin=Of(Appearance.Skins,"skin");l.hairColour=Of(Appearance.HairColours,"hair");l.dye=Of(Appearance.Dyes,"dye");l.dye2=Of(Appearance.Dyes,"dye");
        l.trim=Of(Appearance.Trims,"trim");l.eyeColour=Of(Appearance.EyeColours,"eyes");
        return l;
    }
    void Pick(ref float y,Rect list,string label,string[] names,ref int value,GUIStyle body,GUIStyle small)
    {
        int pick=Row(ref y,list,label,names[value],value,names.Length,"","",body,small,out _);
        if(pick!=value){value=pick;Changed();}
    }
    static string[] Options(Appearance.Slot slot)=>new[]{""}.Concat(Appearance.Pieces.Where(p=>p.slot==slot).Select(p=>p.id)).ToArray();
    void Piece(ref float y,Rect list,Appearance.Slot slot,GUIStyle body,GUIStyle small)
    {
        var options=Options(slot);
        string current=Appearance.Get(editing,slot);
        int i=Mathf.Max(0,System.Array.IndexOf(options,current));
        var piece=Appearance.Find(current);
        int pick=Row(ref y,list,SlotName(slot),piece?.name??"None",i,options.Length,piece?.unlock??"",current,body,small,out bool open);
        if(pick!=i){Appearance.Set(editing,slot,options[pick]);Changed();}
        if(open){Listing=slot;notice="";}
    }
    // Every piece of one kind, two to a row. Trying one shows it at once; the list stays open until Back.
    void Choices(Appearance.Slot slot,Rect list,GUIStyle body,GUIStyle small)
    {
        GUI.Label(new Rect(list.x,list.y,250,26),SlotName(slot),body);
        if(GUI.Button(new Rect(list.xMax-104,list.y,104,26),"Back")){Listing=null;return;}
        var options=Options(slot);string current=Appearance.Get(editing,slot);
        for(int i=0;i<options.Length;i++)
        {
            var piece=Appearance.Find(options[i]);
            string unlock=piece?.unlock??"";
            var r=new Rect(list.x+(i%2)*216,list.y+36+(i/2)*50,208,44);
            bool on=options[i]==current,own=Appearance.Owns(unlock,options[i]);
            if(GUI.Toggle(r,on,own ? piece?.name ?? "None" : piece?.name+"\n"+Appearance.Describe(unlock),GUI.skin.button)!=on && !on){Appearance.Set(editing,slot,options[i]);Changed();notice="";}
        }
        var chosen=Appearance.Find(current);
        if(chosen!=null)Status(new Rect(list.x,0,list.width,0),list.y+40+(options.Length+1)/2*50,chosen.Value.unlock,current,small);
    }
    static string SlotName(Appearance.Slot s)=>s switch{Appearance.Slot.Hair=>"Hair",Appearance.Slot.Face=>"Face",Appearance.Slot.Head=>"Hat or helm",Appearance.Slot.Cloak=>"Cloak",
        Appearance.Slot.Beard=>"Beard",Appearance.Slot.Outfit=>"Outfit",Appearance.Slot.Wear=>"On the face",_=>"Accessory"};
    // One choice: step through it with the arrows, or (open) click the name for the whole list.
    int Row(ref float y,Rect list,string label,string name,int index,int count,string unlock,string key,GUIStyle body,GUIStyle small,out bool open)
    {
        GUI.Label(new Rect(list.x,y,110,24),label,body);
        int pick=index;
        if(GUI.Button(new Rect(list.x+112,y,26,24),"<"))pick=(index-1+count)%count;
        open=GUI.Button(new Rect(list.x+142,y,150,24),name);
        if(GUI.Button(new Rect(list.x+296,y,26,24),">"))pick=(index+1)%count;
        Status(list,y,unlock,key,small);
        y+=30;
        return pick;
    }
    // Colours are squares: click one. The line under them names the one chosen, and says how it is earned if it is not yet yours.
    int Swatch(ref float y,Rect list,string label,Appearance.Swatch[] palette,string kind,int index,GUIStyle body,GUIStyle small)
    {
        string owner=kind=="dye2"?"dye":kind;      // a dye is bought once and serves both
        GUI.Label(new Rect(list.x,y,110,24),label,body);
        int pick=index;var old=GUI.color;
        for(int i=0;i<palette.Length;i++)
        {
            var r=new Rect(list.x+112+i*25,y+1,21,21);
            if(i==index){GUI.color=new Color(.95f,.86f,.6f);GUI.DrawTexture(new Rect(r.x-2,r.y-2,25,25),Texture2D.whiteTexture);}
            GUI.color=palette[i].colour;GUI.DrawTexture(r,Texture2D.whiteTexture);
            // Not yet earned: a dark corner.
            if(!Appearance.Owns(palette[i].unlock,Appearance.Key(owner,palette[i]))){GUI.color=new Color(.08f,.07f,.09f);GUI.DrawTexture(new Rect(r.xMax-8,r.y,8,8),Texture2D.whiteTexture);}
            GUI.color=old;
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))pick=i;
        }
        GUI.Label(new Rect(list.x+112,y+24,210,18),palette[index].name,small);
        Status(list,y+23,palette[index].unlock,Appearance.Key(owner,palette[index]),small);
        y+=46;
        if(pick!=index){index=pick;Appearance.Preview(Rebuilt(kind,pick));}
        return index;
    }
    Appearance.Look Rebuilt(string kind,int pick)
    {
        switch(kind){case "skin":editing.skin=pick;break;case "hair":editing.hairColour=pick;break;case "dye":editing.dye=pick;break;case "dye2":editing.dye2=pick;break;case "eyes":editing.eyeColour=pick;break;default:editing.trim=pick;break;}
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
