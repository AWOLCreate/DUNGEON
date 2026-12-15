using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ExpeditionTable : MonoBehaviour
{
    public static ExpeditionTable Current {get;private set;}
    public static bool Reading => Current && Current.panel && Current.combat && Current.combat.MenuOpen;
    CombatController combat;
    InventoryPanel inventory;
    bool panel;
    DestinationDefinition[] maps;
    int page;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install(){SceneManager.sceneLoaded-=Place;SceneManager.sceneLoaded+=Place;}
    static void Place(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="CampScene" || Current)return;
        var map=Resources.Load<GameObject>("Kista/MapTable");
        var player=DungeonParty.Local<PlayerAttack>();
        if(!map || !player)return;
        var pos=player.transform.TransformPoint(1.65f,0,2.6f);
        if(Physics.Raycast(pos+Vector3.up*2,Vector3.down,out var ground,12,~0,QueryTriggerInteraction.Ignore))pos=ground.point;
        var obj=Instantiate(map,pos,player.transform.rotation*Quaternion.Euler(0,24,0));
        var box=obj.AddComponent<BoxCollider>();box.center=Vector3.up*.49f;box.size=new(2,.99f,1.16f);
        Current=obj.AddComponent<ExpeditionTable>();
        Current.maps=DestinationDefinition.Charted();
    }
    public void Open()
    {
        if(!inventory)
        {
            var owner=DungeonParty.Local<PlayerAttack>();
            if(!owner)return;
            combat=owner.GetComponent<CombatController>();
            inventory=owner.GetComponent<InventoryPanel>();
        }
        if(!inventory || combat.MenuOpen || maps.Length==0)return;
        inventory.Toggle();panel=combat.MenuOpen;
    }
    void Update()
    {
        if(panel && (!combat || !combat.MenuOpen))panel=false;
        // Developer builds: F6 at the open table ignores guild rank until ranks and contracts exist.
        if(Reading && Debug.isDebugBuild && Input.GetKeyDown(KeyCode.F6))DestinationDefinition.IgnoreRank=!DestinationDefinition.IgnoreRank;
        // Phase X 30: [ and ] choose the difficulty for the expedition.
        if(Reading && Input.GetKeyDown(KeyCode.RightBracket))ExpeditionDifficulty.Cycle(1);
        if(Reading && Input.GetKeyDown(KeyCode.LeftBracket))ExpeditionDifficulty.Cycle(-1);
    }
    public void Confirm()
    {
        if(!Reading || !maps[page].Available(out _))return;
        DestinationDefinition.Selected=maps[page];
        inventory.Close();panel=false;
        RunManager.Instance.GoToDungeon();
    }
    // Phase X 184: the destination menu shows the artwork, name, description, resource identity, danger and difficulty,
    // access requirements, the modifiers the guild has word of and the contracts that lead there. It never shows a
    // boss's presence or the current layout. Only a destination that is built and open can be confirmed.
    public static string Contracts(DestinationDefinition map)
    {
        var mine=GuildContracts.Taken.Where(k=>k.destination==map.id).Select(k=>$"{k.title} ({k.progress}/{k.needed}, taken)");
        var offered=GuildContracts.Offers.Where(k=>k.destination==map.id).Select(k=>k.title);
        var all=mine.Concat(offered).ToList();
        return all.Count==0?"No contracts lead here":"Contracts: "+string.Join(", ",all.Take(4))+(all.Count>4?$" and {all.Count-4} more":"");
    }
    public static string Access(DestinationDefinition map)=>map.Available(out var why)?"Open to you"+(map.requiredRank>GuildRank.F?$" (guild rank {map.requiredRank})":""):"Closed: "+why;
    public static string Word(DestinationDefinition map)
    {
        var word=ExpeditionModifiers.Offered(map.id,map.biome && !string.IsNullOrEmpty(map.biome.architecture)).Where(m=>m.known).ToList();
        return word.Count==0?"No word of anything unusual":"Word: "+string.Join(", ",word.Select(m=>m.name));
    }
    void OnGUI()
    {
        if(!Reading)return;
        var prev=GUI.matrix;
        float scale=Mathf.Min(Screen.width/800f,Screen.height/560f,1.3f);
        GUI.matrix=Matrix4x4.TRS(new(Screen.width*.5f-380*scale,Screen.height*.5f-255*scale,0),Quaternion.identity,Vector3.one*scale);
        var map=maps[page];
        var old=GUI.color;
        GUI.color=new(.065f,.096f,.11f,.985f);GUI.DrawTexture(new(0,0,760,510),Texture2D.whiteTexture);
        GUI.color=new(.91f,.73f,.43f);GUI.DrawTexture(new(0,0,760,3),Texture2D.whiteTexture);
        GUI.Label(new(26,20,410,30),"C A R A V A N    /    EXPEDITION   "+(page+1)+"   OF   "+maps.Length);
        GUI.color=old;
        if(map.preview)GUI.DrawTexture(new(24,61,310,250),map.preview,ScaleMode.ScaleAndCrop);
        GUI.Label(new(360,54,390,40),map.title,new GUIStyle(GUI.skin.label){fontSize=27,fontStyle=FontStyle.Bold});
        var body=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true};
        var small=new GUIStyle(GUI.skin.label){fontSize=13,wordWrap=true};
        var quiet=new GUIStyle(small){fontStyle=FontStyle.Italic};
        GUI.Label(new(360,98,380,120),map.description,body);
        if(!string.IsNullOrEmpty(map.identity))GUI.Label(new(360,214,380,40),map.identity,quiet);
        GUI.Label(new(360,256,380,78),"Danger   "+map.danger+"\nLoot       "+map.loot+"\nDifficulty   "+map.Difficulty+"   /   "+map.days+" days   /   "+(map.travelCost==0?"No fare":map.travelCost+" gold"),small);
        GUI.Label(new(360,334,380,22),Access(map),new GUIStyle(small){fontStyle=FontStyle.Bold});
        GUI.Label(new(24,320,310,40),Word(map),quiet);
        GUI.Label(new(24,360,310,40),Contracts(map),small);
        {
            var tier=ExpeditionDifficulty.Of(ExpeditionDifficulty.Chosen);
            int up=(int)tier.tier+1;string next=up<ExpeditionDifficulty.Rules.Length && !ExpeditionDifficulty.Unlocked((ExpeditionDifficulty.Tier)up,out var lockedBy)?$"  {ExpeditionDifficulty.Rules[up].name} {lockedBy}.":"";
            GUI.Label(new(360,362,380,72),$"[ and ] difficulty   {ExpeditionDifficulty.Describe(tier)}{next}",small);
        }
        if(Debug.isDebugBuild)GUI.Label(new(24,410,320,22),"Developer: F6 "+(DestinationDefinition.IgnoreRank?"rank ignored":"to ignore guild rank"),small);
        if(GUI.Button(new(24,449,140,39),"Cancel"))inventory.Close();
        if(maps.Length>1 && GUI.Button(new(178,449,156,39),"Next destination"))page=(page+1)%maps.Length;
        GUI.enabled=map.Available(out var why);
        bool depart=GUI.Button(new(360,449,370,39),GUI.enabled?"Confirm expedition":why);
        GUI.enabled=true;GUI.matrix=prev;
        if(depart)Confirm();
    }
}
