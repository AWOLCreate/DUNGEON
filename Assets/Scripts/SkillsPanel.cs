using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Skills & Magic menu (K). Choose a starting preset once, see every ability, equip four, buy new ones at the guild.
[DefaultExecutionOrder(-150)]
public sealed class SkillsPanel : MonoBehaviour
{
    public KeyCode toggleKey=KeyCode.K;
    Inventory bag;
    CombatController combat;
    CursorLockMode savedLock;
    bool savedVisible, open, merchant;
    int selected, tab;
    readonly int[] pending=new int[CharacterStats.Count];
    Vector2 scroll;
    string notice="",naming;
    bool typing;
    GUIStyle title,label,small,dim;
    static readonly Color Brass=UiGuild.Sun;
    static readonly Color Slate=new(.115f,.14f,.21f);
    public bool IsOpen=>open;
    public bool AtMerchant=>open && merchant;
    static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    void Awake(){bag=GetComponent<Inventory>();combat=GetComponent<CombatController>();}
    void OnDisable(){Close();}
    public void Close()
    {
        if(!open)return;
        open=false;
        merchant=false;
        System.Array.Clear(pending,0,pending.Length);
        if(combat)combat.MenuOpen=false;
        AudioCuePlayer.UI("PackClose");
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
    }
    // Opened from the Spellwright's Lectern: the trading buttons work.
    public bool OpenAtMerchant()
    {
        if(!open)Toggle();
        if(!open)return false;
        merchant=true;
        if(tab!=1)tab=0;
        return true;
    }
    // Opened from a camp station on a given page (0 skills, 1 character).
    public bool OpenAt(int page)
    {
        if(!open)Toggle();
        if(!open)return false;
        tab=page;
        return true;
    }
    public void Toggle()
    {
        if(open){Close();return;}
        if(!combat || combat.MenuOpen || !combat.TryOpenMenu())return;
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        open=true;combat.MenuOpen=true;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        notice="";
        AudioCuePlayer.UI("PackOpen");
    }
    void Update()
    {
        if(DungeonParty.Menu || !combat)return;
        if(combat.Phase==CombatPhase.Disabled){Close();return;}
        if(GameKeys.Down(ControlBindings.Key(ControlAction.Skills)) && !(open && typing) && !Rebinding)Toggle();
        if(!open)typing=false;
        if(open && GameKeys.Down(KeyCode.Escape) && !Rebinding)Close();
        if(!open || tab!=2){binding=-1;rebinding=null;}
    }
    bool Button(Rect rect,string text,bool active=false,bool enabled=true)
    {
        // What is chosen or on is a flat blue field with a gold edge, inside its own box: many of these stand side by side here.
        Fill(rect,!enabled?UiGuild.Ink:active || rect.Contains(Event.current.mousePosition)?UiGuild.Lapis:new Color(.13f,.15f,.22f));
        if(active && enabled)Fill(new Rect(rect.x,rect.yMax-3,rect.width,3),UiGuild.Sun);
        GUI.Label(new Rect(rect.x+8,rect.center.y-10,rect.width-12,22),text,enabled?label:dim);
        bool clicked=GUI.Button(rect,"",GUIStyle.none) && enabled;
        if(clicked)AudioCuePlayer.UI("Select",.18f);
        return clicked;
    }
    void Say(bool ok,string message){notice=message;AudioCuePlayer.UI(ok?"Equip":"Denied");}
    public void Hear(string message,bool ok)=>Say(ok,message);
    void OnGUI()
    {
        if(!open || !combat || DungeonParty.Menu)return;
        title??=new GUIStyle(GUI.skin.label){fontSize=25,fontStyle=FontStyle.Bold,normal={textColor=Brass}};
        label??=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true,normal={textColor=Color.white}};
        small??=new GUIStyle(label){fontSize=12,normal={textColor=Brass}};
        dim??=new GUIStyle(label){normal={textColor=UiGuild.Silver}};
        GUI.depth=-200;
        var matrix=GUI.matrix;
        float scale=Mathf.Min(Screen.width/920f,Screen.height/610f,1.35f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width/2f-442*scale,Screen.height/2f-282*scale,0),Quaternion.identity,Vector3.one*scale);
        GuildSheet.Frame(new Rect(0,0,884,564));
        string heading=CharacterSkills.Preset==StartingPreset.None?"Starting kit":tab==1?"Character":tab==2?"Controls":StartingArmory.Enabled && !StartingArmory.Claimed?"Starting armory":"Skills & magic";
        UiGuild.Heading(25,15,heading,null,25,1);
        if(Button(new Rect(763,19,96,32),$"Close   [{ControlBindings.Label(ControlAction.Skills)}]"))Close();
        if(CharacterSkills.Preset==StartingPreset.None)Presets();
        else if(StartingArmory.Enabled && !StartingArmory.Claimed && CharacterSkills.CanChangeLoadout)
        {
            // Attributes and the kit are set together before setting out (spec 30, 41, 42): the Character page stays reachable.
            if(Button(new Rect(452,19,84,32),"Armory",tab!=1))tab=0;
            if(Button(new Rect(540,19,124,32),CharacterProgress.Unspent>0?$"Character ({CharacterProgress.Unspent})":"Character",tab==1))tab=1;
            if(tab==1)Character();else ArmoryPanel.Draw(bag,Say);
        }
        else
        {
            if(Button(new Rect(452,19,84,32),"Skills",tab==0))tab=0;
            if(Button(new Rect(540,19,124,32),CharacterProgress.Unspent>0?$"Character ({CharacterProgress.Unspent})":"Character",tab==1))tab=1;
            if(Button(new Rect(668,19,90,32),"Controls",tab==2))tab=2;
            if(tab==0)Library();
            else if(tab==2)Controls();
            else Character();
        }
        GUI.Label(new Rect(24,526,836,26),notice,small);
        GUI.matrix=matrix;
    }
    // RR-004 and RR-011: the presets are starting kits. Each card says what it suggests (a skill, a kit and its weight, and
    // the Armory budget it uses); the Armory comes next, where every piece and the skill can be changed.
    void Presets()
    {
        bool armory=StartingArmory.Enabled;
        GUI.Label(new Rect(24,64,830,44),armory?"Choose a starting kit. It is a starting point, not a class: next, in the Armory, you can change every piece and the skill, and any ability can be learned later.":"Choose a starting kit. It is a starting point, not a class: any ability can be learned later, whatever you choose. You choose once.",label);
        var options=new[]{
            (StartingPreset.Knight,"Knight's kit","Sword, ward and mail. Holds the line and breaks posture."),
            (StartingPreset.Mage,"Mage's kit","Staff and robes that strengthen arcane abilities. Fights at range on mana."),
            (StartingPreset.Priest,"Priest's kit","Mace, holy symbol and padded vestments. Heals and endures."),
            (StartingPreset.Thief,"Thief's kit","Daggers, leathers, lockpicks, smoke and caltrops. Strikes from behind, opens what is locked.")};
        for(int i=0;i<options.Length;i++)
        {
            var (preset,name,text)=options[i];
            var r=new Rect(24+i*209,124,201,300);
            Fill(r,Slate);
            UiGuild.Rule(r.x+10,r.y,r.width-20,.85f,UiGuild.Lapis);
            GUI.Label(new Rect(r.x+12,r.y+10,184,34),name,new GUIStyle(title){fontSize=20});
            GUI.Label(new Rect(r.x+12,r.y+46,180,64),text,small);
            var kit=StartingArmory.Suggest(preset);
            string skill=armory?(string.IsNullOrEmpty(kit.skill)?"Your pick, in the Armory":AbilityLibrary.Get(kit.skill)?.displayName??kit.skill):AbilityLibrary.Get(AbilityLibrary.StartingAbility(preset))?.displayName;
            string pieces=string.Join(", ",kit.Items.Take(5).Select(d=>d.displayName));
            GUI.Label(new Rect(r.x+12,r.y+114,180,20),"Suggested skill",dim);
            GUI.Label(new Rect(r.x+12,r.y+132,180,22),skill,label);
            GUI.Label(new Rect(r.x+12,r.y+158,180,20),armory?$"Kit: {kit.Cost} of {StartingArmory.Budget} credits, {kit.Weight:0.#} lb":"Kit",dim);
            GUI.Label(new Rect(r.x+12,r.y+176,180,66),pieces,small);
            if(Button(new Rect(r.x+12,r.y+246,177,40),armory?"Start from this kit":"Begin with this kit",true))
                Say(CharacterSkills.ChoosePreset(preset,bag,out notice),notice);
        }
    }
    // Attributes: plan with + and -, see the result, then confirm or cancel. Nothing is spent until Confirm.
    void Character()
    {
        bool guild=merchant && SceneManager.GetActiveScene().name=="GuildScene";
        int planned=pending.Sum();
        int free=CharacterProgress.Unspent-planned;
        var hp=GetComponent<Health>();
        GUI.Label(new Rect(24,489,60,24),"Name",dim);
        GUI.SetNextControlName("charname");
        naming??=CharacterSkills.Name;
        naming=GUI.TextField(new Rect(76,487,190,26),naming,CharacterSkills.NameLimit);
        typing=GUI.GetNameOfFocusedControl()=="charname";
        if(Button(new Rect(272,487,96,26),"Set name",false,naming.Trim()!=CharacterSkills.Name)){bool ok=CharacterSkills.Rename(naming,out notice);if(ok){naming=CharacterSkills.Name;DungeonParty.TakeName();}Say(ok,notice);}
        GUI.Label(new Rect(24,62,520,22),$"{CharacterSkills.Name}, started as {CharacterSkills.Preset}     Points to spend: {free}     Earned in total: {CharacterProgress.Earned}",small);
        GUI.Label(new Rect(24,84,520,22),$"Each successful quota campaign grants {CharacterProgress.CampaignReward} points. Early points in an attribute count the most.",dim);
        for(int i=0;i<CharacterStats.Count;i++)
        {
            float y=118+i*52;
            int have=CharacterStats.Base+CharacterProgress.Allocated(i);
            Fill(new Rect(24,y,520,46),Slate);
            GUI.Label(new Rect(36,y+3,150,22),((CharacterStats.Attribute)i).ToString(),label);
            GUI.Label(new Rect(36,y+23,330,22),CharacterStats.Meaning[i],dim);
            GUI.Label(new Rect(372,y+12,70,22),pending[i]>0?$"{have} +{pending[i]}":have.ToString(),pending[i]>0?small:label);
            if(Button(new Rect(446,y+8,40,30),"-",false,pending[i]>0))pending[i]--;
            if(Button(new Rect(492,y+8,40,30),"+",false,free>0))pending[i]++;
        }
        GUI.Label(new Rect(566,62,294,22),planned>0?"WITH PLANNED POINTS":"FROM ATTRIBUTES",small);
        GUI.Label(new Rect(566,86,294,190),CharacterStats.Describe(pending),label);
        GUI.Label(new Rect(566,282,294,110),
            $"Health   {(hp?hp.CurrentHealth:0)} / {(hp?hp.maxHealth:0)}\n"+
            $"Stamina   {Mathf.CeilToInt(combat.Stamina)} / {combat.MaxStamina:0}\n"+
            $"Mana   {Mathf.FloorToInt(combat.Mana)} / {combat.MaxMana:0}\n"+
            $"Carry   {(bag?bag.currentWeight:0):0.#} / {(bag?bag.MaxWeight:0):0.#} lb",label);
        if(Button(new Rect(566,398,142,36),"Confirm",planned>0,planned>0))
        {
            bool ok=CharacterSkills.Allocate((int[])pending.Clone(),out notice);
            if(ok)System.Array.Clear(pending,0,pending.Length);
            Say(ok,notice);
        }
        if(Button(new Rect(716,398,144,36),"Cancel",false,planned>0)){System.Array.Clear(pending,0,pending.Length);notice="Plan cleared.";}
        int spent=Enumerable.Range(0,CharacterStats.Count).Sum(CharacterProgress.Allocated);
        if(guild && spent>0 && Button(new Rect(566,442,294,34),$"Redistribute all for {CharacterProgress.RespecPrice} gold",false,bag && bag.gold>=CharacterProgress.RespecPrice))
        {
            System.Array.Clear(pending,0,pending.Length);
            Say(CharacterSkills.Respec(bag,out notice),notice);
        }
        else if(!guild && spent>0)GUI.Label(new Rect(566,448,294,22),"Redistribute points at the Spellwright's Lectern.",dim);
    }
    // The control reference, read from the live bindings so it never disagrees with the game. Build queue item 3: each row
    // names the controls it changes (ControlBindings); a row with none is fixed. Abilities have their own buttons.
    static readonly (string name,ControlAction[] keys)[] Layout={
        ("Move / look",new[]{ControlAction.Forward,ControlAction.Left,ControlAction.Back,ControlAction.Right}),
        ("Sprint",new[]{ControlAction.Sprint}),
        ("Crouch (slide while sprinting)",new[]{ControlAction.Crouch}),
        ("Jump",new[]{ControlAction.Jump}),
        ("Attack (hold to charge)",null),
        ("Attack direction",null),
        ("Guard (with the shield if one is worn)",new[]{ControlAction.Guard}),
        ("Bow: aim  /  draw (hold, release to loose)",new[]{ControlAction.Aim,ControlAction.DrawBow}),
        ("Dodge",new[]{ControlAction.Dodge}),
        ("Feint (during a wind-up)",new[]{ControlAction.Feint}),
        ("Finishing strike",new[]{ControlAction.Finish}),
        ("Draw / sheathe weapon",new[]{ControlAction.Draw}),
        ("Abilities",null),
        ("Pick up",new[]{ControlAction.PickUp}),
        ("Use, carve, open (hold for doors)",new[]{ControlAction.Use}),
        ("Drop last item",new[]{ControlAction.Drop}),
        ("Inventory",new[]{ControlAction.Inventory}),
        ("Skills & Magic, character, controls",new[]{ControlAction.Skills}),
        ("Party",null),
    };
    public static string[,] ControlRows()
    {
        var r=CombatTuning.Live;
        string K(KeyCode k)=>ControlBindings.Label(k);
        // Four arrow keys are named once ("Left / Right / Up / Down arrows"), so the row fits its column.
        static bool Arrow(KeyCode k)=>k==KeyCode.UpArrow || k==KeyCode.DownArrow || k==KeyCode.LeftArrow || k==KeyCode.RightArrow;
        bool arrows=Arrow(r.left) && Arrow(r.right) && Arrow(r.high) && Arrow(r.low);
        string D(KeyCode k)=>arrows?K(k).Replace(" arrow",""):K(k);
        string directions=$"{D(r.left)} / {D(r.right)} / {D(r.high)} / {D(r.low)}{(arrows?" arrows":"")}, thrust {K(r.thrust)}, or move the mouse";
        var rows=new string[Layout.Length,2];
        for(int i=0;i<Layout.Length;i++)
        {
            var (name,keys)=Layout[i];
            rows[i,0]=name;
            rows[i,1]=name switch
            {
                "Move / look"=>string.Join(" ",keys.Select(ControlBindings.Label))+"  /  mouse",
                "Attack (hold to charge)"=>"Left mouse",
                "Attack direction"=>r.modifierKeys?directions:"Move the mouse as you attack",
                "Abilities"=>string.Join("  ",Enumerable.Range(0,CharacterSkills.Slots).Select(AbilityBindings.Label))+"     gamepad "+string.Join("  ",AbilityBindings.PadNames),
                "Party"=>"F2",
                "Bow: aim  /  draw (hold, release to loose)"=>ControlBindings.Label(ControlAction.Aim)+"  /  "+ControlBindings.Label(ControlAction.DrawBow),
                _=>ControlBindings.Label(keys[0])
            };
        }
        return rows;
    }
    // The words of the spell page and of the ability-key line, in one place: the panel draws them and CastCheck pictures them.
    // Where the spell page puts its statistics, its key-and-mode lines and its slot buttons. Seven lines of statistics fit
    // (a spell with an effect line and a note), and the key lines start below them.
    public static readonly Rect StatsRect=new(404,256,456,124),BoundRect=new(404,380,456,50);
    public const float EquipY=432;
    public static string SlotLine()=>string.Join("     ",Enumerable.Range(0,CharacterSkills.Slots).Select(i=>{var a=AbilityLibrary.Get(CharacterSkills.Slot(i));return $"{AbilityBindings.Label(i)}: {(a!=null?a.displayName+" ("+CastRules.Mode(a)+")":"empty")}";}));
    public static string SpellHead(AbilityDefinition s,bool learned)=>$"{s.School}   {s.targeting}   {CastRules.Mode(s)}   {(learned?"Learned":"Locked")}";
    public static string SpellStats(AbilityDefinition s)
    {
        string effect=s.Summary;
        return $"Cost   {s.cost:0} {s.resource.ToString().ToLower()}\n"+
            $"Cooldown   {s.cooldown:0.#} s      Cast   {s.castTime:0.##} s\n"+
            (effect.Length>0?effect+"\n":"")+
            $"Requires   {s.Requirement}{(SpellConduits.Need(s)!=ConduitNeed.None?"; "+SpellConduits.NeedText(s):"")}      Scales with   {s.scaling}\n"+
            $"Learned from   {s.Source}"+
            (s.unavailable!=null?"\n"+s.unavailable:"");
    }
    public static string SpellBound(AbilityDefinition s,bool learned,string now)
    {
        int at=System.Array.FindIndex(Enumerable.Range(0,CharacterSkills.Slots).ToArray(),i=>CharacterSkills.Slot(i)==s.id);
        string bound=at>=0?$"On key {AbilityBindings.Label(at)} (gamepad {AbilityBindings.PadNames[at]})":"Not in a slot";
        return $"{bound}{(learned?"   Now: "+(now??"ready"):"")}\n{CastRules.Contract(s)}";
    }
    int binding=-1;
    ControlAction? rebinding;
    // Build queue items 3 and 4: every row with a key button can be changed here. Click it, then press the new key (a mouse
    // button other than the left works too); Esc cancels. A key in use elsewhere swaps or is refused, never doubled.
    void Controls()
    {
        var rows=ControlRows();
        for(int i=0;i<rows.GetLength(0);i++)
        {
            float y=62+i*22;
            if(i%2==0)Fill(new Rect(24,y,836,22),Slate);
            GUI.Label(new Rect(36,y+1,330,22),rows[i,0],label);
            var keys=Layout[i].keys;
            if(Layout[i].name=="Abilities")
            {
                for(int s=0;s<CharacterSkills.Slots;s++)
                    if(Button(new Rect(372+s*62,y+1,58,20),binding==s?"...":AbilityBindings.Label(s),binding==s)){binding=binding==s?-1:s;rebinding=null;}
                if(Button(new Rect(372+CharacterSkills.Slots*62,y+1,120,20),"Reset 1 2 3 4")){AbilityBindings.ResetDefaults();binding=-1;notice="Ability keys reset.";}
                GUI.Label(new Rect(372+CharacterSkills.Slots*62+128,y+1,112,22),"gamepad "+string.Join("  ",AbilityBindings.PadNames),small);
            }
            else if(keys==null)GUI.Label(new Rect(372,y+1,480,22),rows[i,1],small);
            else for(int k=0;k<keys.Length;k++)
            {
                var a=keys[k];
                // Four movement keys sit close; the bow's two (aim, draw) are wider, for "Right mouse" and "Left mouse".
                bool four=keys.Length>2;float step=four?62:keys.Length>1?154:0;
                if(Button(new Rect(372+k*step,y+1,four?58:150,20),rebinding==a?"...":ControlBindings.Label(a),rebinding==a)){rebinding=rebinding==a?null:a;binding=-1;}
                if(Layout[i].name=="Move / look" && k==keys.Length-1)GUI.Label(new Rect(372+keys.Length*62+6,y+1,200,22),"look with the mouse",small);
            }
        }
        float by=62+rows.GetLength(0)*22+4;
        // What is being bound, or what each ability key casts and how it is pressed.
        GUI.Label(new Rect(36,by,824,22),rebinding.HasValue?$"Press a key for {ControlBindings.Name(rebinding.Value).ToLower()} (Esc cancels)":binding>=0?$"Press a key for ability {binding+1} (Esc cancels)":SlotLine(),small);
        // Item 4: feint shares the draw key by default; it can have its own, which leaves that key to draw and sheathe.
        bool shared=ControlBindings.FeintSharesDraw;
        if(Button(new Rect(24,by+26,230,30),shared?"Give feint its own key":$"Feint back on {ControlBindings.Label(ControlAction.Draw)}",shared && rebinding==ControlAction.Feint))
        {
            if(shared){rebinding=ControlAction.Feint;binding=-1;}
            else{bool ok=ControlBindings.Rebind(ControlAction.Feint,ControlBindings.Key(ControlAction.Draw),out notice);Say(ok,notice);}
        }
        if(Button(new Rect(262,by+26,170,30),"Reset all controls"))
        {
            ControlBindings.ResetDefaults();AbilityBindings.ResetDefaults();binding=-1;rebinding=null;
            Say(true,"Every control is back on its default key.");
        }
        GUI.Label(new Rect(442,by+30,418,24),shared?$"Feint and draw share {ControlBindings.Label(ControlAction.Draw)}; a late feint never sheathes mid-fight.":$"{ControlBindings.Label(ControlAction.Draw)} only draws and sheathes.",small);
        if(binding>=0 || rebinding.HasValue)
        {
            var e=Event.current;
            // The left button clicks the menu; the other buttons can be bound (abilities take only the side buttons).
            int lowest=rebinding==ControlAction.DrawBow?0:rebinding.HasValue?1:3;
            KeyCode pressed=e.type==EventType.KeyDown?e.keyCode:e.type==EventType.MouseDown && e.button>=lowest && e.button<=6?KeyCode.Mouse0+e.button:KeyCode.None;
            if(pressed==KeyCode.Escape){binding=-1;rebinding=null;notice="Unchanged.";e.Use();}
            else if(pressed!=KeyCode.None)
            {
                bool ok=rebinding.HasValue?ControlBindings.Rebind(rebinding.Value,pressed,out notice):AbilityBindings.Rebind(binding,pressed,out notice);
                Say(ok,notice);
                if(ok){binding=-1;rebinding=null;}
                e.Use();
            }
        }
    }
    public bool Rebinding=>open && tab==2 && (binding>=0 || rebinding.HasValue);
    // Skill Shards in the pack: redeemed or sold at the guild, otherwise only listed.
    bool mastery;
    // Mastery of a learned ability: level, progress, the specialization chosen or on offer, and what the ability does now.
    void Mastery(AbilityDefinition s,bool guild)
    {
        int level=AbilityMastery.Level(s.id);
        var chosen=AbilityMastery.Chosen(s);
        string bar=new string('|',Mathf.RoundToInt(AbilityMastery.Progress(s.id)*20)).PadRight(20,'.');
        GUI.Label(new Rect(404,262,456,40),$"Mastery {level} of 5{(AbilityMastery.Mastered(s.id)?"   (mastered)":"")}\n"+(level<5?$"[{bar}]   {AbilityMastery.Points(s.id):0} / {AbilityMastery.Needs[level-1]}":"")+"   "+HowEarned(s),label);
        GUI.Label(new Rect(404,304,456,40),$"Now: cost {AbilityMastery.Cost(s):0.#} {s.resource.ToString().ToLower()}, cooldown {AbilityMastery.Cooldown(s):0.#} s"+
            (AbilityMastery.KindOf(s)==AbilityMastery.Kind.Damage?$", damage x{AbilityMastery.Damage(s):0.##}, posture x{AbilityMastery.Posture(s):0.##}":AbilityMastery.KindOf(s)==AbilityMastery.Kind.Healing?$", healing x{AbilityMastery.Heal(s):0.##}":"")+
            (chosen!=null?$"\nSpecialized: {chosen.name}. {chosen.text}":level<AbilityMastery.SpecializeAt?$"\nA specialization opens at mastery {AbilityMastery.SpecializeAt}.":"\nChoose one specialization:"),label);
        if(chosen==null && level>=AbilityMastery.SpecializeAt)
        {
            var opts=AbilityMastery.Options(s);
            float w=(456-(opts.Length-1)*6f)/opts.Length;
            for(int i=0;i<opts.Length;i++)
                if(Button(new Rect(404+i*(w+6),348,w,30),opts[i].name))Say(AbilityMastery.Specialize(s,opts[i].id,out notice),notice);
            GUI.Label(new Rect(404,380,456,22),string.Join("   ",opts.Select(o=>o.name+": "+o.text)),small);
        }
        else if(chosen!=null && guild && Button(new Rect(404,348,456,30),$"Change specialization for {AbilityMastery.RespecPrice} gold",false,bag && bag.gold>=AbilityMastery.RespecPrice))
            Say(AbilityMastery.Respecialize(s,bag,out notice),notice);
    }
    static string HowEarned(AbilityDefinition s)=>AbilityMastery.KindOf(s) switch{
        AbilityMastery.Kind.Damage=>"Grows by hurting creatures in earnest.",
        AbilityMastery.Kind.Healing=>"Grows by restoring health that was missing.",
        AbilityMastery.Kind.Defence=>"Grows by damage it keeps off.",
        _=>"Grows by use in new rooms of the dungeon."};
    void Shards(bool guild)
    {
        if(!bag)return;
        int index=bag.items.FindIndex(SkillShards.IsShard);
        if(index<0)return;
        var item=bag.items[index];
        var ability=AbilityLibrary.Get(item.definition.teaches);
        int count=bag.items.Count(SkillShards.IsShard);
        bool known=CharacterSkills.Knows(ability.id);
        GUI.Label(new Rect(404,478,456,20),$"SKILL SHARDS IN PACK: {count}     {item.definition.displayName}"+(known?"   (already known)":""),small);
        if(!guild){GUI.Label(new Rect(404,498,456,22),"Carry it out and redeem it at the Spellwright's Lectern in the guild.",dim);return;}
        if(!known && Button(new Rect(404,498,224,26),"Redeem",true))Say(SkillShards.Redeem(bag,index,out notice),notice);
        if(Button(new Rect(known?404:636,498,224,26),$"Sell for {item.definition.value} gold"))Say(SkillShards.SellDuplicate(bag,index,out notice),notice);
    }
    // ---- The slots ----------------------------------------------------------------------------------------------------
    int slot;
    public const string SlotsHelp="YOUR SKILLS   (pick a slot, then a skill below)";
    static int SlotOf(string id){for(int i=0;i<CharacterSkills.Slots;i++)if(CharacterSkills.Slot(i)==id)return i;return -1;}
    // A skill chosen in the list points at the slot it is in; one that is in none, at the first empty slot if the chosen one is taken.
    void Aim(AbilityDefinition a,bool known)
    {
        int at=SlotOf(a.id);
        if(at>=0){slot=at;return;}
        if(!known || string.IsNullOrEmpty(CharacterSkills.Slot(slot)))return;
        for(int i=0;i<CharacterSkills.Slots;i++)if(string.IsNullOrEmpty(CharacterSkills.Slot(i))){slot=i;return;}
    }
    void Reveal(int row)=>scroll.y=Mathf.Clamp(scroll.y,row*34-350,row*34);
    // What the button does, in full: into which slot, and what leaves it.
    public static string EquipLine(AbilityDefinition s,int slot)
    {
        if(CharacterSkills.Slot(slot)==s.id)return $"Take out of slot {slot+1}";
        var other=AbilityLibrary.Get(CharacterSkills.Slot(slot));
        int from=SlotOf(s.id);
        if(from>=0)return other==null?$"Move to slot {slot+1}":$"Swap with {other.displayName} in slot {slot+1}";
        return other==null?$"Equip in slot {slot+1}":$"Equip in slot {slot+1}, in place of {other.displayName}";
    }
    bool SlotBox(Rect r,int i,bool chosen)
    {
        var a=AbilityLibrary.Get(CharacterSkills.Slot(i));
        bool over=r.Contains(Event.current.mousePosition);
        Fill(r,chosen?UiGuild.Lapis:over?new Color(.18f,.24f,.4f):Slate);
        if(chosen)Fill(new Rect(r.x,r.y,4,r.height),UiGuild.Sun);
        GUI.Label(new Rect(r.x+12,r.y+9,24,22),AbilityBindings.Label(i),small);
        GUI.Label(new Rect(r.x+38,r.y+8,r.width-42,22),a?.displayName??"Empty",a!=null?label:dim);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void Library()
    {
        bool canEquip=CharacterSkills.CanChangeLoadout;
        bool guild=merchant && SceneManager.GetActiveScene().name=="GuildScene";
        GUI.Label(new Rect(236,26,212,24),$"{(bag?bag.gold:0)} gold   Mana {Mathf.FloorToInt(combat.Mana)}/{combat.MaxMana:0}",label);
        var list=AbilityLibrary.All;
        selected=Mathf.Clamp(selected,0,list.Count-1);
        // The one set of skills there is: four slots, each with its key. A click picks the slot (and shows what is in it); the
        // button under the skill's page then fills it or empties it.
        GUI.Label(new Rect(24,62,836,20),canEquip?SlotsHelp:"YOUR SKILLS   (change them at camp or the guild)",small);
        for(int i=0;i<CharacterSkills.Slots;i++)
            if(SlotBox(new Rect(24+i*210,84,206,38),i,slot==i && canEquip))
            {
                slot=i;AudioCuePlayer.UI("Select",.18f);
                for(int k=0;k<list.Count;k++)if(list[k].id==CharacterSkills.Slot(i)){selected=k;Reveal(k);}
            }
        scroll=GUI.BeginScrollView(new Rect(24,134,360,384),scroll,new Rect(0,0,340,list.Count*34));
        for(int i=0;i<list.Count;i++)
        {
            var a=list[i];
            bool known=CharacterSkills.Knows(a.id);
            int at=SlotOf(a.id);
            string state=at>=0?"Slot "+(at+1):known?"Learned":a.unavailable!=null?"Unavailable":!a.lectern?"Shard":$"{a.price} g";
            var row=new Rect(0,i*34,340,30);
            bool current=selected==i;
            Fill(row,current?UiGuild.Lapis:row.Contains(Event.current.mousePosition)?new Color(.18f,.24f,.4f):Slate);
            if(current)Fill(new Rect(row.x,row.y,4,row.height),UiGuild.Sun);
            GUI.Label(new Rect(9,row.y+5,157,22),a.displayName,label);
            GUI.Label(new Rect(170,row.y+5,90,22),a.School,current?label:dim);
            GUI.Label(new Rect(262,row.y+5,78,22),state,known?small:dim);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none)){selected=i;Aim(a,known);AudioCuePlayer.UI("Select",.18f);}
        }
        GUI.EndScrollView();
        var s=list[selected];
        bool learned=CharacterSkills.Knows(s.id);
        GUI.Label(new Rect(404,134,456,36),s.displayName,title);
        GUI.Label(new Rect(404,170,456,22),SpellHead(s,learned),small);
        GUI.Label(new Rect(404,196,456,64),CastRules.Describe(s),label);
        if(learned && Button(new Rect(752,134,108,28),mastery?"Statistics":"Mastery",mastery))mastery=!mastery;
        if(learned && mastery)Mastery(s,guild);
        else {
        GUI.Label(StatsRect,SpellStats(s),label);
        // How the key works, which key it is on now, and (in the dungeon) the reason it cannot be cast at this moment.
        var caster=GetComponent<AbilityCaster>();
        string now=learned && caster?caster.Unusable(s):null;
        GUI.Label(BoundRect,SpellBound(s,learned,now),small);
        }
        if(learned)
        {
            bool there=CharacterSkills.Slot(slot)==s.id;
            if(Button(new Rect(404,EquipY,456,38),canEquip?EquipLine(s,slot):"Change skills at camp or the guild",!there,canEquip))
            {
                bool ok=CharacterSkills.Equip(slot,there?null:s.id,out notice);
                Say(ok,ok?there?$"Slot {slot+1} is empty.":$"{s.displayName} is in slot {slot+1}.":notice);
            }
        }
        else if(s.unavailable==null && !s.lectern)GUI.Label(new Rect(404,432,456,38),"Not taught at the lectern: learn it from a Skill Shard.",label);
        else if(s.unavailable==null)
        {
            bool afford=bag && bag.gold>=s.price;
            if(Button(new Rect(404,432,456,38),guild?$"Learn for {s.price} gold":"Learn at the Spellwright's Lectern in the guild",afford,guild && afford))
                Say(CharacterSkills.Purchase(s.id,bag,out notice),notice);
        }
        Shards(guild);
    }
}
