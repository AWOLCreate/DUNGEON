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
    void OnGUI()
    {
        if(!Reading)return;
        var prev=GUI.matrix;
        float scale=Mathf.Min(Screen.width/800f,Screen.height/510f,1.3f);
        GUI.matrix=Matrix4x4.TRS(new(Screen.width*.5f-380*scale,Screen.height*.5f-230*scale,0),Quaternion.identity,Vector3.one*scale);
        var map=maps[page];
        var old=GUI.color;
        GUI.color=new(.065f,.096f,.11f,.985f);GUI.DrawTexture(new(0,0,760,460),Texture2D.whiteTexture);
        GUI.color=new(.91f,.73f,.43f);GUI.DrawTexture(new(0,0,760,3),Texture2D.whiteTexture);
        GUI.Label(new(26,20,410,30),"C A R A V A N    /    EXPEDITION   "+(page+1)+"   OF   "+maps.Length);
        GUI.color=old;
        if(map.preview)GUI.DrawTexture(new(24,61,310,312),map.preview,ScaleMode.ScaleAndCrop);
        GUI.Label(new(360,54,390,44),map.title,new GUIStyle(GUI.skin.label){fontSize=27,fontStyle=FontStyle.Bold});
        var body=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true};
        GUI.Label(new(360,107,369,189),map.description,body);
        GUI.Label(new(360,286,380,108),"Danger   "+map.danger+"\nLoot       "+map.loot+"\nDifficulty   "+map.Difficulty+
            (map.requiredRank>GuildRank.F?"   /   Guild rank "+map.requiredRank:"")+"\n"+map.days+" days   /   "+(map.travelCost==0?"No fare":map.travelCost+" gold"),body);
        // Expedition modifiers the guild has word of; others are only found down there.
        var word=ExpeditionModifiers.Offered(map.id,map.biome && !string.IsNullOrEmpty(map.biome.architecture)).Where(m=>m.known).ToList();
        {
            var tier=ExpeditionDifficulty.Of(ExpeditionDifficulty.Chosen);
            int up=(int)tier.tier+1;string next=up<ExpeditionDifficulty.Rules.Length && !ExpeditionDifficulty.Unlocked((ExpeditionDifficulty.Tier)up,out var lockedBy)?$"   {ExpeditionDifficulty.Rules[up].name} {lockedBy}":"";
            GUI.Label(new(24,397,620,40),$"[ ]  Difficulty {ExpeditionDifficulty.Describe(tier)}{next}",new GUIStyle(GUI.skin.label){fontSize=12,wordWrap=true});
        }
        if(GUI.Button(new(24,399,140,39),"Cancel"))inventory.Close();
        if(maps.Length>1 && GUI.Button(new(178,399,156,39),"Next destination"))page=(page+1)%maps.Length;
        if(Debug.isDebugBuild)GUI.Label(new(360,372,380,24),"Developer: F6 "+(DestinationDefinition.IgnoreRank?"rank ignored":"to ignore guild rank"));
        GUI.enabled=map.Available(out var why);
        bool depart=GUI.Button(new(360,399,370,39),GUI.enabled?"Confirm expedition":why);
        GUI.enabled=true;GUI.matrix=prev;
        if(depart)Confirm();
    }
}
