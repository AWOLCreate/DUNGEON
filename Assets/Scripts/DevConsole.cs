using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Phase VIII+ items 150-152: one developer panel for combat, dungeon and boss. Debug builds and the editor only.
//   F5        open, then step through Combat / Dungeon / Boss / closed
//   [ and ]   choose a boss control        Enter   run it
// Nothing here changes an ordinary game: the boss-generation override is read only where DevConsole.Allowed.
public sealed class DevConsole : MonoBehaviour
{
    public static bool Allowed=>Debug.isDebugBuild;
    // -1 natural odds, 0 never, 1..3 on that day.
    public static int ForceBoss=-1;
    public static DevConsole Live {get;private set;}
    public int Tab {get;set;}   // 0 closed, 1 combat, 2 dungeon, 3 boss, 4.. DevPages (Phase X 188-191)
    public int Choice {get;private set;}
    public string Said {get;private set;}="";
    GUIStyle text;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Allowed || Live)return;
        var o=new GameObject("Developer Console");
        DontDestroyOnLoad(o);
        Live=o.AddComponent<DevConsole>();
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.F5))Tab=(Tab+1)%(4+DevPages.All.Length);
        if(ExpeditionTable.Reading)return;   // [ and ] at the expedition table choose the difficulty
        if(Tab>=4){PageInput();return;}
        if(Tab!=3)return;
        var list=BossControls();
        if(Input.GetKeyDown(KeyCode.RightBracket))Choice=(Choice+1)%list.Count;
        if(Input.GetKeyDown(KeyCode.LeftBracket))Choice=(Choice+list.Count-1)%list.Count;
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))Run(list[Mathf.Clamp(Choice,0,list.Count-1)]);
    }

    // ---- 150 Combat
    public static string CombatText(PlayerAttack p)
    {
        if(!p)return "No player.";
        var c=p.GetComponent<CombatController>();var bag=p.GetComponent<Inventory>();var body=p.GetComponent<CharacterController>();
        if(!c)return "No combat controller.";
        var a=c.Attack;var s=new StringBuilder();
        s.AppendLine($"State            {c.Phase}   context {c.Context}   intent {c.Intent}");
        s.AppendLine($"Attack           {(a!=null?a.id+" ("+a.clip+")"+(a.heavy?" heavy":""):"none")}   combo {c.ComboIndex}   buffered {c.Buffered}");
        s.AppendLine($"Direction        {c.Direction}   guard {c.Sector}");
        s.AppendLine($"Velocity         {(body?body.velocity.magnitude:0):F2} m/s   ground {c.GroundSpeed:F2}   airborne {c.Airborne}   low {c.Low}");
        s.AppendLine($"Momentum         {c.Momentum:P0}   rushing {c.Rushing}");
        s.AppendLine($"Charge           level {c.ChargeLevel}   held {c.Charge:F2}s");
        s.AppendLine($"Clash            {(a!=null && a.ClashStrength>0?"eligible, strength "+c.ClashStrength.ToString("F1"):"not eligible")}   last {c.LastClash}   total {c.Clashes}");
        if(a!=null)
        {
            bool live=c.Progress>=a.active.x && c.Progress<=a.active.y;
            s.AppendLine($"Active window    {a.active.x:F2}-{a.active.y:F2}   now {c.Progress:F2}   {(live?"LIVE":c.Progress<a.active.x?"wind-up":"recovery")}");
            s.AppendLine($"Feint window     until {a.Commit:F2}   {(c.Progress<a.Commit?"open":"closed")}   feints {c.Feints}");
            bool morphs=a.morphs!=null && a.morphs.Length>0;
            s.AppendLine($"Morph window     {(morphs?a.morphWindow.x.ToString("F2")+"-"+Mathf.Min(a.morphWindow.y,a.Commit).ToString("F2")+"   "+(c.Progress>=a.morphWindow.x && c.Progress<Mathf.Min(a.morphWindow.y,a.Commit)?"open":"closed")+"   into "+string.Join(",",a.morphs):"none")}   morphs {c.Morphs}");
        }
        else s.AppendLine("Active window    -\nFeint window     -\nMorph window     -");
        float parry=c.Style?c.Style.parryWindow:0;
        s.AppendLine($"Perfect guard    window {parry:F2}s   {(c.Guarding?(c.Deflecting?"OPEN "+(parry-c.GuardAge).ToString("F2")+"s left":"closed, guard held "+c.GuardAge.ToString("F2")+"s"):"not guarding")}   deflections {c.Deflections}");
        float dodge=CombatTuning.Live.perfectDodge;
        s.AppendLine($"Perfect dodge    window {dodge:F2}s   {(c.Phase==CombatPhase.Dodge?(c.DodgeAge<dodge?"OPEN "+(dodge-c.DodgeAge).ToString("F2")+"s left":"closed"):"not stepping")}   steps {c.Dodges}/{c.PerfectDodges} perfect");
        s.AppendLine($"Stamina          {c.Stamina:F0}   mana {c.Mana:F0}/{c.MaxMana:F0}   posture {c.Posture:F0}{(c.Broken?"  BROKEN":"")}");
        // Nearest enemy.
        MonsterBrain near=null;float best=400;
        foreach(var m in MonsterBrain.Living){if(!m)continue;float d=(m.transform.position-p.transform.position).sqrMagnitude;if(d<best){best=d;near=m;}}
        var king=KistaWorld.Live?KistaWorld.Live.King:null;
        bool kingNear=king && !king.Life.IsDead && (king.transform.position-p.transform.position).sqrMagnitude<900;
        if(kingNear)
            s.AppendLine($"Enemy            {king.Phase} stage {king.Stage}   hp {king.Life.CurrentHealth}/{king.Life.maxHealth}   posture {king.posture.Value:F0}/{king.posture.maximum:F0}{(king.posture.Broken?" BROKEN":"")}\n"+
                $"Hyperarmour      {(king.Armored?"ARMORED":"open")}   shrugged {king.Shrugged}   interrupts {king.Interrupts}\n"+
                $"Weak points      last region {king.LastPart}   your last {c.LastPart} x{c.LastQuality:F2}   seams {(king.Volumes && king.Volumes.GapsOpen?"open":"closed")}");
        else if(near)
            s.AppendLine($"Enemy            {near.data.name} {near.State}   hp {near.Life.CurrentHealth}/{near.Life.maxHealth}   posture {near.posture.Value:F0}/{near.posture.maximum:F0}{(near.posture.Broken?" BROKEN":"")}\n"+
                $"Hyperarmour      -\nWeak points      your last {c.LastPart} x{c.LastQuality:F2}");
        else s.AppendLine("Enemy            none near\nHyperarmour      -\nWeak points      -");
        string Wear(GearSlot slot){var g=bag?bag.Gear(slot):null;return g==null?"-":g.definition.displayName+" "+(g.definition.durability>0?bag.Condition(g).ToString("P0"):"n/a");}
        s.AppendLine($"Durability       main {Wear(GearSlot.MainHand)}   off {Wear(GearSlot.OffHand)}   chest {Wear(GearSlot.Chest)}");
        s.Append($"Authority        {(DungeonParty.Guest?"guest: the host decides hits, guards and steps":DungeonParty.Host?"host: decides for all players":"solo: this machine")}");
        return s.ToString();
    }

    // ---- 151 Dungeon
    public static string DungeonText(KistaWorld w)
    {
        if(!w || w.plan==null)return "No expedition loaded ("+SceneManager.GetActiveScene().name+").";
        var plan=w.plan;var s=new StringBuilder();
        s.AppendLine($"Seed {plan.seed}   day {plan.day}   expedition {plan.expedition.Substring(0,Mathf.Min(8,plan.expedition.Length))}   destination {plan.destination}");
        s.AppendLine($"Rooms {plan.rooms.Count}   added per night {string.Join(" / ",Enumerable.Range(1,Mathf.Max(1,plan.day)).Select(d=>plan.rooms.Count(r=>r.day==d)))}   links {plan.ways.Count}   stairs {plan.ways.Count(x=>x.steps!=null && x.steps.Length>1 && Mathf.Abs(x.steps[0].y-x.steps[^1].y)>.5f)}");
        s.AppendLine($"Occupancy volumes {plan.cells.Count}   rejected placements {plan.rejected}   unreachable rooms {w.Unreachable}");
        int open=plan.rooms.Sum(r=>r.ports.Count(p=>string.IsNullOrEmpty(p.link)));
        s.AppendLine($"Expansion sockets open {open} of {plan.rooms.Sum(r=>r.ports.Length)}");
        s.AppendLine($"Boss   room {(plan.boss<0?"none":plan.boss+" ("+plan.rooms[plan.boss].id+")")}   opportunity site {plan.opportunitySite}   attempts {plan.placementAttempts}   awake {plan.awake}   defeated {plan.defeated}   override {(ForceBoss<0?"natural":ForceBoss==0?"never":"day "+ForceBoss)}");
        var candidates=Enumerable.Range(0,plan.rooms.Count).Where(i=>plan.rooms[i].band>=2 && plan.rooms[i].band<=5 && plan.rooms[i].ports.Any(p=>string.IsNullOrEmpty(p.link))).ToList();
        s.AppendLine($"Boss candidates (depth band 2-5 with a free socket): {(candidates.Count==0?"none":string.Join(",",candidates.Take(24)))}");
        s.AppendLine("  #  id          theme / module            day  band  depth(phys)  yaw   position            links");
        for(int i=0;i<plan.rooms.Count;i++)
        {
            var r=plan.rooms[i];
            var links=plan.ways.Where(x=>x.a==i || x.b==i).Select(x=>(x.a==i?x.b:x.a)+(x.steps!=null && x.steps.Length>1 && Mathf.Abs(x.steps[0].y-x.steps[^1].y)>.5f?"s":""));
            s.AppendLine($"{i,3}  {Clip(r.id,10),-10}  {Clip(r.theme+" / "+r.module,24),-24}  {r.day,3}  {r.band,4}  {r.depth,5:F1} ({r.center.y,6:F1})  {r.yaw,4:F0}  {r.center.x,6:F0},{r.center.y,5:F0},{r.center.z,6:F0}  {string.Join(" ",links)}{(r.azure?"  azure":"")}{(i==plan.boss?"  THRONE":"")}");
        }
        return s.ToString();
    }
    static string Clip(string v,int n)=>string.IsNullOrEmpty(v)?"":v.Length<=n?v:v.Substring(0,n);

    // ---- 152 Boss
    public static List<string> BossControls()
    {
        var list=new List<string>{"Boss generation: natural odds","Boss generation: force on next expedition (day 1)","Boss generation: force in tonight's expansion","Boss generation: force none",
            "Reset encounter","Trigger Phase II","Reset boss health","Reset boss posture","Test boss death","Test knockback on me","Test arena hazards (Blades, Coronation, Echoes)"};
        var king=KistaWorld.Live?KistaWorld.Live.King:null;
        if(king)foreach(var id in king.AttackIds)list.Add("Ability: "+id);
        return list;
    }
    public bool Run(string control)
    {
        bool ok=Do(control,out var said);
        Said=(ok?"Done: ":"Refused: ")+control+(said.Length>0?"   ("+said+")":"");
        return ok;
    }
    public static bool Do(string control,out string said)
    {
        said="";
        if(!Allowed){said="developer builds only";return false;}
        var w=KistaWorld.Live;var king=w?w.King:null;
        if(control.StartsWith("Boss generation"))
        {
            if(DungeonParty.Guest){said="host only";return false;}
            ForceBoss=control.Contains("natural")?-1:control.Contains("none")?0:control.Contains("tonight")?Mathf.Clamp((w?w.plan.day:0)+1,1,3):1;
            said=ForceBoss<0?"natural":ForceBoss==0?"never":"day "+ForceBoss;
            return true;
        }
        if(DungeonParty.Guest){said="host only";return false;}
        if(!king){said="no King in this expedition";return false;}
        var me=DungeonParty.Local<PlayerAttack>();
        switch(control)
        {
            case "Reset encounter":return king.ResetEncounter();
            case "Trigger Phase II":if(king.Phase=="Throne"){said="he is not awake";return false;}return king.DevAwaken();
            case "Reset boss health":if(king.Life.IsDead){said="he is dead";return false;}king.Life.RestoreFullHealth();return true;
            case "Reset boss posture":king.posture.Clear();return true;
            case "Test boss death":if(king.Life.IsDead)return false;king.Life.Invulnerable=false;king.Life.TakeDamage(999999);return true;
            case "Test knockback on me":
                if(!me)return false;
                me.GetComponent<Health>().ReceiveHit(1,king.transform.position,0,9);
                return true;
            case "Test arena hazards (Blades, Coronation, Echoes)":
                if(king.Phase=="Throne" || king.Life.IsDead){said="he is not awake";return false;}
                king.Unleash(new[]{"Blades","Coronation","Echo"}[hazard++%3]);return true;
        }
        if(control.StartsWith("Ability: "))
        {
            if(king.Phase=="Throne" || king.Life.IsDead){said="he is not awake";return false;}
            string id=control.Substring(9);
            if(System.Array.IndexOf(Unbound,id)>=0)king.Unleash(id);else king.Command(id);
            return true;
        }
        said="unknown control";
        return false;
    }
    static int hazard;
    static readonly string[] Unbound={"Procession","Coronation","Blades","Echo","Shatter","Fall"};

    void OnGUI()
    {
        if(Tab==0)return;
        text??=new GUIStyle(GUI.skin.label){fontSize=12,wordWrap=false,richText=false,font=Font.CreateDynamicFontFromOSFont(new[]{"Consolas","Courier New","Lucida Console"},12)};
        GUI.depth=-300;
        string title=Tab==1?"COMBAT":Tab==2?"DUNGEON":Tab==3?"BOSS":DevPages.All[Tab-4].title;
        string body=Tab==1?CombatText(DungeonParty.Local<PlayerAttack>()):Tab==2?DungeonText(KistaWorld.Live):Tab==3?BossPage():PageText(DevPages.All[Tab-4]);
        float width=Tab==2||Tab>=4?Mathf.Min(Screen.width-20,900):620;
        float height=Mathf.Min(Screen.height-70,text.CalcHeight(new GUIContent(body),width-16)+34);
        var r=new Rect(Screen.width-width-10,36,width,height);
        var old=GUI.color;GUI.color=new Color(0,0,0,.82f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        GUI.Label(new Rect(r.x+8,r.y+4,width-16,20),$"DEVELOPER  /  {title}        F5 next page",text);
        GUI.Label(new Rect(r.x+8,r.y+26,width-16,height-30),body,text);
    }
    // Phase X 188-191: the pages in DevPages share the console's [ ] Enter controls.
    public string PageSaid {get;private set;}=""; 
    void PageInput()
    {
        var list=DevPages.All[Tab-4].controls();
        if(list.Count==0)return;
        if(Input.GetKeyDown(KeyCode.RightBracket))Choice=(Choice+1)%list.Count;
        if(Input.GetKeyDown(KeyCode.LeftBracket))Choice=(Choice+list.Count-1)%list.Count;
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))RunPage(Choice);
    }
    public string RunPage(int i)
    {
        var list=DevPages.All[Tab-4].controls();
        i=Mathf.Clamp(i,0,list.Count-1);
        try{PageSaid=list[i].name+": "+list[i].run();}catch(System.Exception e){PageSaid=list[i].name+": failed, "+e.Message;}
        return PageSaid;
    }
    string PageText(DevPages.Page p)
    {
        var s=new StringBuilder(p.text());
        var list=p.controls();
        Choice=Mathf.Clamp(Choice,0,Mathf.Max(0,list.Count-1));
        s.AppendLine();s.AppendLine("[ and ] choose, Enter runs");
        for(int i=0;i<list.Count;i++)s.AppendLine((i==Choice?" >  ":"    ")+list[i].name);
        s.Append(PageSaid);
        return s.ToString();
    }
    string BossPage()
    {
        var w=KistaWorld.Live;var king=w?w.King:null;var s=new StringBuilder();
        s.AppendLine(king?$"King   {king.Phase}   stage {king.Stage}   hp {king.Life.CurrentHealth}/{king.Life.maxHealth}   posture {king.posture.Value:F0}   resets {king.Resets}   empty hall {king.EmptyFor:F1}s"
            :DungeonParty.Guest?"The King is the host's.":"No King in this expedition.");
        s.AppendLine($"Generation override: {(ForceBoss<0?"natural odds":ForceBoss==0?"never":"day "+ForceBoss)}");
        s.AppendLine("[ and ] choose, Enter runs");
        var list=BossControls();
        Choice=Mathf.Clamp(Choice,0,list.Count-1);
        for(int i=0;i<list.Count;i++)s.AppendLine((i==Choice?" >  ":"    ")+list[i]);
        s.Append(Said);
        return s.ToString();
    }
}
