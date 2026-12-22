using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-190)]
public sealed partial class DungeonParty : MonoBehaviour
{
    const int Port=27841, Protocol=810;
    const string Camp="CampScene",Dungeon="DungeonScene",Guild="GuildScene";
    static DungeonParty live;
    public static bool Guest=>live && live.server!=null;
    public static bool Host=>live && live.listener!=null;
    public static bool Menu=>live && (live.menu || live.frozen || live.changing);
    public static KistaPlan Accepted {get;private set;}
    public static T Local<T>() where T:Component
    {
        var player=GameObject.FindGameObjectWithTag("Player");
        if(player && player.TryGetComponent<T>(out var t))return t;
        return FindObjectsByType<T>().FirstOrDefault(x=>!x.GetComponent<NetworkTraveller>());
    }

    TcpListener listener;
    TcpClient pending;
    Task connecting;
    PartyLink server;
    readonly List<PartyLink> peers=new();
    readonly Dictionary<int,NetworkTraveller> replicas=new();
    PlayerAttack local;
    string scene, display="Delver", address="127.0.0.1", status="Offline", roster="";
    bool showMain,menu,lan,debug,ready,changing,frozen;
    int own,epoch,day,frameAt,serial;
    float connectUntil,sendAt,rtt,priorScale;
    string planJson,soloState;
    static float Now=>Time.realtimeSinceStartup;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if(live)return;
        live=new GameObject("Expedition party").AddComponent<DungeonParty>();
        TakeName();
        DontDestroyOnLoad(live);
        SceneManager.sceneLoaded+=live.Loaded;
    }
    void Loaded(Scene s,LoadSceneMode mode)
    {
        if(mode==LoadSceneMode.Additive)return;
        scene=s.name;frameAt=Time.frameCount+2;changing=false;menu=false;
        local=null;replicas.Clear();ClearWorld();
        if(Host){epoch++;day=0;planJson=null;ready=false;}
        if(Guest)ack=false;
    }
    void OnDestroy()
    {
        SceneManager.sceneLoaded-=Loaded;
        StopParty("Closed",false);
    }
    void Freeze(bool freeze)
    {
        if(frozen==freeze)return;
        frozen=freeze;
        if(freeze){priorScale=Time.timeScale;Time.timeScale=0;}
        else Time.timeScale=priorScale;
    }
    void StartHost()
    {
        if(scene!=Camp || Guest || Host)return;
        try
        {
            listener=new TcpListener(lan?IPAddress.Any:IPAddress.Loopback,Port);
            listener.Start(4);
            epoch++;own=0;ready=false;day=0;
            Application.runInBackground=true;
            status=lan?"Hosting on LAN":"Hosting locally";
        }
        catch(Exception e){StopParty(e.Message);}
    }
    void Join()
    {
        if(Host || Guest || pending!=null || scene!=Camp)return;
        if(!IPAddress.TryParse(address.Trim(),out var ip)){status="Enter the host's IPv4 address";return;}
        Application.runInBackground=true;
        pending=new TcpClient();
        connecting=pending.ConnectAsync(ip,Port);
        connectUntil=Now+8;status="Connecting...";
    }
    void StopParty(string reason,bool reload=true)
    {
        bool guest=server!=null && own>0;
        pending?.Close();pending=null;connecting=null;
        listener?.Stop();listener=null;
        server?.Dispose();server=null;
        foreach(var p in peers.ToArray())Drop(p);
        Freeze(false);
        status=reason;roster="";own=0;ready=false;Accepted=null;epoch=0;staleReward=null;
        events.Clear();commands.Clear();ack=false;
        if(soloState!=null && RunManager.Instance)
        {
            JsonUtility.FromJsonOverwrite(soloState,RunManager.Instance);
            soloState=null;
        }
        if(guest && reload)
        {
            changing=true;
            SceneManager.LoadScene(Camp);
        }
    }
    void Drop(PartyLink p)
    {
        peers.Remove(p);
        p.Dispose();
        if(!p.pawn)return;
        var bag=p.pawn.bag;
        for(int i=bag.items.Count-1;i>=0;i--)
        {
            if(bag.items[i].equipped)bag.Unequip(i);
            var item=bag.items[i].Clone();
            var prefab=item.definition && item.definition.worldPrefab?item.definition.worldPrefab:bag.lootPrefab;
            if(!prefab){Debug.LogError("Missing drop prefab: "+item.itemName);continue;}
            item.equipped=item.sheathed=false;
            var drop=Instantiate(prefab,p.pawn.transform.position+Vector3.up*(.65f+.09f*i),Quaternion.identity);
            drop.GetComponent<LootItem>().SetData(item);
            var rb=drop.GetComponent<Rigidbody>()??drop.AddComponent<Rigidbody>();
            rb.isKinematic=false;rb.useGravity=true;
        }
        p.pawn.gameObject.SetActive(false);
        Destroy(p.pawn.gameObject);
    }
    public static bool CanDepart()
    {
        if(Guest)return false;
        if(!Host || live.peers.Count==0)return true;
        if(!live.frozen && live.ready && live.peers.All(p=>p.ready && p.acknowledged==live.epoch))return true;
        RunManager.Instance.PostNotice("All players must ready up in F2.");
        return false;
    }
    public static void Travel(string destination)
    {
        if(!Host)return;
        live.changing=true;
        foreach(var p in live.peers)
        {
            p.ready=false;
            if(!p.pawn)continue;
            p.pack=p.pawn.bag.CreateSnapshot();p.gold=p.pawn.bag.gold;p.bonus=p.pawn.bag.bonusMaxWeight;
            p.levels=p.pawn.levels;
            p.hp=p.pawn.life.CurrentHealth;p.max=p.pawn.life.maxHealth;
            if(destination!=Camp || live.scene!=Dungeon)continue;
            CostGuest(p.pawn,(StartingPreset)p.preset,p.pack);      // DeathReturn.cs
            if(p.hp<=0){p.hp=p.max=100;p.bonus=0;p.levels=new int[5];}
            else p.hp=Math.Min(p.max,p.hp+Mathf.RoundToInt(p.max*RunManager.Instance.GetCampReturnHealPercent()/100f));
        }
    }
    public static void Overnight()
    {
        if(!Host)return;
        foreach(var p in live.peers)
            if(p.pawn && !p.pawn.life.IsDead)p.pawn.life.HealToAtLeastPercent(Mathf.Clamp(RunManager.Instance.overnightCaravanHealPercent+p.pawn.levels[3]*RunManager.Instance.recoveryUpgradeAmount,.2f,1f));
    }
    // Readiness covers what the player prepared: a change of preset, equipped abilities or equipped gear
    // after readying up withdraws it, so nobody departs on a loadout the party did not see.
    string readyAs;
    internal string Preparation()
    {
        var bag=local?local.GetComponent<Inventory>():null;
        return CharacterSkills.Preset+"|"+string.Join(",",Enumerable.Range(0,CharacterSkills.Slots).Select(CharacterSkills.Slot))+"|"+
            (bag?string.Join(",",bag.items.Where(i=>i.equipped && i.definition).Select(i=>i.definition.id)):"");
    }
    void GuardReadiness()
    {
        if(!ready || scene!=Camp){readyAs=null;return;}
        var now=Preparation();
        if(readyAs==null){readyAs=now;return;}
        if(now==readyAs)return;
        ready=false;readyAs=null;
        RunManager.Instance?.PostNotice("Preparation changed: ready up again in F2.");
    }
    public static bool LocalReady=>live && live.ready;
    void Update()
    {
        if(Time.frameCount<frameAt || changing)return;
        if(!local)local=Local<PlayerAttack>();
        if(!local)return;
        if(showMain){showMain=false;Panel(true);}
        if((GameKeys.Down(KeyCode.F2) || GameKeys.Pressed(UnityEngine.InputSystem.Keyboard.current?.f2Key)) || menu && GameKeys.Down(KeyCode.Escape))Panel(!menu);
        if(Debug.isDebugBuild && GameKeys.Down(KeyCode.F3))debug=!debug; // RR-003: development builds only
        GuardReadiness();
        try
        {
            if(pending!=null)
            {
                if(Now>connectUntil)throw new TimeoutException("No response");
                if(!connecting.IsCompleted)return;
                connecting.GetAwaiter().GetResult();
                soloState=JsonUtility.ToJson(RunManager.Instance);
                server=new PartyLink(pending,0);pending=null;
                server.Send(new InputFrame{hello=Protocol,name=display});
                status="Joining camp";own=-1;epoch=0;ready=false;sendAt=0;
            }
            if(Host)Serve();
            else if(Guest)Receive();
        }
        catch(Exception e){Debug.LogWarning(e);StopParty("Session ended: "+e.Message);}
    }
    void Serve()
    {
        if(listener.Pending())
        {
            int id=Enumerable.Range(1,3).FirstOrDefault(n=>peers.All(p=>p.id!=n));
            var conn=new PartyLink(listener.AcceptTcpClient(),id);
            if(id==0 || scene!=Camp)
            {
                conn.Send(new Snapshot{error=id==0?"Party full":"Join when the party returns to camp"});
                conn.Dispose();
            }
            else peers.Add(conn);
        }
        var world=KistaWorld.Live;
        if(scene==Dungeon && (!world || world.plan.day<1))return;
        if(world && day!=world.plan.day)
        {
            day=world.plan.day;epoch++;planJson=JsonUtility.ToJson(world.plan);
        }
        foreach(var p in peers.ToArray())
        {
            try
            {
                for(int i=0;i<12 && p.Read<InputFrame>(out var f);i++)
                {
                    if(p.name==null)
                    {
                        if(f.hello!=Protocol)throw new FormatException();
                        p.name=Clean(f.name);
                    }
                    else if(f.epoch==epoch)
                    {
                        p.acknowledged=epoch;p.ready=f.ready;p.preset=f.preset;p.echo=f.clock;
                        if(!f.loading && p.pawn && !frozen)Drive(p,f);
                    }
                }
                if(p.name!=null && !p.pawn)
                {
                    p.pawn=NetworkTraveller.Spawn(p.id,local,local.transform.position+local.transform.right*p.id*.62f);
                    p.pawn.levels=p.levels;
                    p.pawn.GetComponent<PlayerAttack>().ApplyRunDamageBonus(p.levels[4]*RunManager.Instance.combatUpgradeAmount);
                    p.pawn.bag.LoadSnapshot(p.pack,p.gold,p.bonus);
                    p.pawn.life.ConfigureState(p.max,p.hp,false);
                    p.pawn.teleport=1;
                }
            }
            catch(Exception e){Debug.LogWarning("Guest left: "+e.Message);Drop(p);}
        }
        Freeze(peers.Any(p=>p.name!=null && p.acknowledged!=epoch));
        if(Now<sendAt || peers.Count==0)return;
        sendAt=Now+.05f;
        var state=Capture();
        foreach(var p in peers.ToArray())
        {
            if(p.name==null)continue;
            if(p.Busy)
            {
                if(p.backlog.Count<128)p.backlog.AddRange(events);
                continue;
            }
            state.sounds=p.backlog.Count>0?p.backlog.Concat(events).ToArray():events.ToArray();
            p.backlog.Clear();
            try
            {
                state.you=p.id;state.echo=p.echo;
                if(p.sent!=epoch)
                {
                    state.plan=planJson;
                    p.sent=epoch;
                }
                else state.plan=null;
                p.Send(state);
            }
            catch(Exception){Drop(p);}
        }
        events.Clear();
    }
    static string Clean(string s)
    {
        var name=new string((s??"").Where(c=>char.IsLetterOrDigit(c)||c==' ').Take(18).ToArray()).Trim();
        return name.Length>0?name:"Delver";
    }
    bool ack;
    void Receive()
    {
        Snapshot last=null;
        for(int i=0;i<12 && server.Read<Snapshot>(out var s);i++)
        {
            if(!string.IsNullOrEmpty(s.error))throw new Exception(s.error);
            if(s.scene!=Camp && s.scene!=Dungeon && s.scene!=Guild)throw new FormatException();
            if(s.epoch<epoch)continue;
            if(s.epoch!=epoch)
            {
                epoch=s.epoch;own=s.you;ack=false;commands.Clear();teleport=0;
                Accepted=s.scene==Dungeon?JsonUtility.FromJson<KistaPlan>(s.plan):null;
                if(local)local.GetComponent<Inventory>().persistRun=false;
                if(scene!=s.scene)
                {
                    ready=false;changing=true;Freeze(true);
                    LoadingVeil.Load(s.scene);
                    return;
                }
                if(Accepted!=null && KistaWorld.Live)
                {
                    if(!KistaWorld.Live.Grow())throw new InvalidOperationException("Could not load the expanded ruins");
                }
                else foreach(var o in FindObjectsByType<LootItem>())Destroy(o.gameObject);
                Panel(false);
            }
            if(s.echo>0)rtt=(Now-s.echo)*1000;
            last=s;PlayEvents(s);
        }
        if(last!=null)
        {
            status="Connected";roster=last.roster;rosterIds=last.members;Freeze(last.loading);
            Apply(last);ack=true;
        }
        if(!ack || Now<sendAt || server.Busy)return;
        sendAt=Now+.04f;
        server.Send(MakeInput());commands.Clear();
    }
    void Panel(bool open)
    {
        menu=open;
        var panel=local.GetComponent<InventoryPanel>();
        if(!panel)return;
        panel.Close();
        if(open){panel.Toggle();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
    void OnGUI()
    {
        if(!local)return;
        Meters();
        GUI.depth=-100;
        if(frozen)GUI.Box(new Rect(Screen.width/2-120,55,240,28),"Waiting for the party to load");
        if(Time.unscaledTime<rewardUntil)GUI.Box(new Rect(Screen.width/2-230,90,460,30),RewardNotice);
        if(debug)
        {
            var c=local.GetComponent<CombatController>();
            GUI.Box(new Rect(10,Screen.height-112,470,86),
                $"{status}   #{own}   tick {serial}   echo {rtt:F0} ms   host AI\n"+
                $"{scene}   {epoch}   day {RunManager.Instance.currentDay}   seed {KistaWorld.Live?.plan.seed}\n"+
                $"{local.GetComponent<LiveCharacterAnimation>()?.DebugPose}   {c?.Phase}   {c?.Attack?.clip}   {c?.Progress:F2}   event {eventId}");
        }
        if(!menu)
        {
            // Multiplayer is on hold: a solo player is not told about hosting; a party still sees its muster key.
            if(scene==Camp && !ExpeditionTable.Reading && (Host||Guest))
                GUI.Box(new Rect(Screen.width-181,Screen.height-42,170,26),"F2   /   Muster & readiness");
            return;
        }
        using var sheet=new GuildSheet.Scale(430,552,GameSettings.Scale);
        var partyRect=new Rect(Screen.width*.5f-215,Screen.height*.5f-276,430,552);
        GuildSheet.Header(partyRect,"Expedition party","F2   Close");
        GUILayout.BeginArea(new Rect(partyRect.x+20,partyRect.y+50,390,488));
        GUILayout.Label(status);
        if(!Host && !Guest && pending==null)
        {
            if(scene==Camp)MusterPanel();
            else if(GUILayout.Button("Play Solo"))Panel(false);
            if(scene==Camp)
            {
                GUILayout.Label("Display name");
                display=GUILayout.TextField(display,18);
                lan=GUILayout.Toggle(lan,"Allow trusted LAN connections");
                if(GUILayout.Button("Host Game"))StartHost();
                GUILayout.Label("Host address");
                address=GUILayout.TextField(address,45);
                if(GUILayout.Button("Join Game"))Join();
            }
            else GUILayout.Label("Host or join at camp.");
        }
        else
        {
            if(scene==Camp)MusterPanel();
            else
            {
                GUILayout.Label(Host?Members():roster);
                GUILayout.Label(DestinationDefinition.Active.title+"   /   "+scene);
            }
            if(GUILayout.Button("Disconnect"))StopParty("Disconnected");
            if(GUILayout.Button("Return to Main Menu")){StopParty("Offline");showMain=true;}
        }
        if(GUILayout.Button("Back to game"))Panel(false);
        GUILayout.EndArea();
    }
}
