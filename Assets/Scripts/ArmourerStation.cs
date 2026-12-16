using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The guild's equipment merchant. Stock is every weapon, armour, light and consumable item the game defines,
// priced at twice what the guild pays for it. Purchases take real gold and put the real item in the pack.
public static class GearShop
{
    public static float Markup=>CombatTuning.Live.shopMarkup;
    static ItemDefinition[] stock;
    public static IReadOnlyList<ItemDefinition> Stock=>stock??=Resources.LoadAll<ItemDefinition>("Loadout")
        .Where(d=>d.worldPrefab && (d.category==ItemKind.Weapon || d.category==ItemKind.Armor || d.category==ItemKind.Light || d.category==ItemKind.Consumable || d.id is ThiefTools.Picks or ThiefTools.Smoke or ThiefTools.Caltrops))
        .OrderBy(d=>d.category).ThenBy(d=>d.value).ToArray();
    public static int Price(ItemDefinition d)=>d?Mathf.Max(1,Mathf.RoundToInt(d.value*Markup*ThiefArts.Haggle)):0;
    public static bool Buy(Inventory bag,ItemDefinition d,out string message)
    {
        message="";
        if(!bag || !d || !Stock.Contains(d)){message="Not for sale.";return false;}
        if(SceneManager.GetActiveScene().name!="GuildScene"){message="Gear is sold at the guild.";return false;}
        int price=Price(d);
        if(bag.gold<price){message=$"Needs {price} gold.";return false;}
        var item=d.Create();
        if(!bag.CanAddItem(item)){message="No room or too heavy to carry.";return false;}
        // A guest's purse and pack are kept by the host: ask it, and the answer comes back as a notice.
        if(DungeonParty.Guest)
        {
            int index=System.Array.IndexOf(Stock.ToArray(),d);
            bool asked=DungeonParty.Order("buy",index);
            message=asked?$"Asking for {d.displayName}...":"Busy, try again.";
            return asked;
        }
        bag.gold-=price;
        bag.AddItem(item);
        message=$"Bought {d.displayName} for {price} gold.";
        return true;
    }
}

public sealed class GearShopPanel : MonoBehaviour
{
    bool open, savedVisible;
    CursorLockMode savedLock;
    Inventory bag;
    CombatController combat;
    string notice="";
    public bool IsOpen=>open;
    public void Hear(string text){if(open){notice=text;AudioCuePlayer.UI(text.StartsWith("Bought")?"Confirm":"Denied");}}
    void Awake(){bag=GetComponent<Inventory>();combat=GetComponent<CombatController>();}
    void OnDisable(){Close();}
    public bool Open()
    {
        if(open)return true;
        if(!combat || combat.MenuOpen || !combat.TryOpenMenu())return false;
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        open=true;combat.MenuOpen=true;notice="";
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        AudioCuePlayer.UI("PackOpen");
        return true;
    }
    public void Close()
    {
        if(!open)return;
        open=false;
        if(combat)combat.MenuOpen=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        AudioCuePlayer.UI("PackClose");
    }
    void Update()
    {
        if(open && (GameKeys.Down(KeyCode.Escape) || combat.Phase==CombatPhase.Disabled || SceneManager.GetActiveScene().name!="GuildScene"))Close();
    }
    void OnGUI()
    {
        if(!open)return;
        var r=new Rect((Screen.width-560)/2,(Screen.height-420)/2,560,420);
        GUI.Box(r,"");
        GUILayout.BeginArea(new Rect(r.x+16,r.y+12,r.width-32,r.height-24));
        GUILayout.BeginHorizontal();
        GUILayout.Label($"<size=20><b>{ArmourerStation.Title}</b></size>");
        GUILayout.FlexibleSpace();
        GUILayout.Label($"{bag.gold} gold    {bag.currentWeight:0.#} / {bag.MaxWeight:0.#} lb");
        GUILayout.EndHorizontal();
        GUILayout.Space(8);
        foreach(var d in GearShop.Stock)
        {
            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label($"{d.displayName}   ({d.category}{(d.slot!=GearSlot.None?", "+d.slot:"")}, {d.weight:0.#} lb)",GUILayout.Width(330));
            int price=GearShop.Price(d);
            GUI.enabled=bag.gold>=price;
            if(GUILayout.Button($"Buy  {price} g",GUILayout.Width(150)))
            {
                bool ok=GearShop.Buy(bag,d,out notice);
                AudioCuePlayer.UI(ok?"Equip":"Denied");
            }
            GUI.enabled=true;
            GUILayout.EndHorizontal();
        }
        GUILayout.FlexibleSpace();
        GUILayout.Label(notice);
        if(GUILayout.Button("Close   [Esc]"))Close();
        GUILayout.EndArea();
    }
}

// A rack of arms beside the other guild stations. Clicking it opens the shop.
public sealed class ArmourerStation : InteractiveStationBase
{
    public const string Title="Armourer's Rack";
    protected override bool IsStationAvailable()=>true;
    public string GetPromptText()=>$"Click  {Title}\nBuy weapons, shields and lights";
    public void Press(PlayerAttack player)
    {
        if(!player){PlayNegativeFeedback();return;}
        if(!player.TryGetComponent<GearShopPanel>(out var shop))shop=player.gameObject.AddComponent<GearShopPanel>();
        if(shop.Open())PlayPositiveFeedback();else PlayNegativeFeedback();
    }
    public static void Ensure()
    {
        if(SceneManager.GetActiveScene().name!="GuildScene" || FindAnyObjectByType<ArmourerStation>())return;
        var sell=FindAnyObjectByType<SellZone>();
        var anchor=sell?sell.transform.position:new Vector3(-.5f,0,4.5f);
        anchor.y=0;
        var root=new GameObject(Title,typeof(BoxCollider));
        root.transform.SetPositionAndRotation(anchor+new Vector3(-3.6f,0,3.4f),Quaternion.identity);
        var box=root.GetComponent<BoxCollider>();box.size=new Vector3(1.6f,1.8f,.8f);box.center=new Vector3(0,.9f,0);
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        void Part(string name,PrimitiveType type,Vector3 at,Vector3 size,Color tint,float tilt=0)
        {
            var p=GameObject.CreatePrimitive(type);
            p.name=name;Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(root.transform,false);p.transform.localPosition=at;p.transform.localScale=size;
            p.transform.localRotation=Quaternion.Euler(0,0,tilt);
            p.GetComponent<Renderer>().sharedMaterial=new Material(shader){color=tint};
        }
        var wood=new Color(.32f,.22f,.14f);var iron=new Color(.55f,.56f,.6f);
        Part("Post L",PrimitiveType.Cube,new Vector3(-.7f,.8f,0),new Vector3(.08f,1.6f,.08f),wood);
        Part("Post R",PrimitiveType.Cube,new Vector3(.7f,.8f,0),new Vector3(.08f,1.6f,.08f),wood);
        Part("Bar",PrimitiveType.Cube,new Vector3(0,1.45f,0),new Vector3(1.5f,.07f,.1f),wood);
        Part("Bar low",PrimitiveType.Cube,new Vector3(0,.35f,0),new Vector3(1.5f,.07f,.1f),wood);
        for(int i=0;i<3;i++)Part("Blade "+i,PrimitiveType.Cube,new Vector3(-.4f+i*.4f,.9f,.04f),new Vector3(.05f,1.05f,.02f),iron,i==1?0:i==0?4:-4);
        Part("Shield",PrimitiveType.Cylinder,new Vector3(.55f,.95f,.1f),new Vector3(.42f,.02f,.42f),new Color(.45f,.3f,.18f));
        root.transform.Find("Shield").localRotation=Quaternion.Euler(90,0,0);
        var label=new GameObject("Header").AddComponent<TextMesh>();
        label.transform.SetParent(root.transform,false);label.transform.localPosition=new Vector3(0,1.95f,0);
        label.text=Title;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.fontSize=40;label.characterSize=.05f;label.color=new Color(.95f,.9f,.8f);label.fontStyle=FontStyle.Bold;
        var station=root.AddComponent<ArmourerStation>();
        station.ConfigureFeedbackTargets(new Renderer[0],label.transform);
    }
}
