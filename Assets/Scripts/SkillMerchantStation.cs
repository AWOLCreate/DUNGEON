using UnityEngine;
using UnityEngine.SceneManagement;

// The guild's Spellwright: a physical lectern where abilities are bought, Skill Shards redeemed and attributes
// redistributed. The K menu shows the same pages anywhere, but only this station trades.
public sealed class SkillMerchantStation : InteractiveStationBase
{
    public const string Title="Spellwright's Lectern";
    protected override bool IsStationAvailable()=>true;
    public string GetPromptText()=>$"Click  {Title}\nLearn abilities, redeem Skill Shards, train attributes";
    public void Press(PlayerAttack player)
    {
        var panel=player?player.GetComponent<SkillsPanel>():null;
        if(!panel || !panel.OpenAtMerchant()){PlayNegativeFeedback();return;}
        PlayPositiveFeedback();
    }

    // Builds the lectern beside the other guild stations, once per guild visit.
    public static void Ensure()
    {
        if(SceneManager.GetActiveScene().name!="GuildScene" || FindAnyObjectByType<SkillMerchantStation>())return;
        var sell=FindAnyObjectByType<SellZone>();
        var anchor=sell?sell.transform.position:new Vector3(-.5f,0,4.5f);
        anchor.y=0;
        var root=new GameObject(Title,typeof(BoxCollider));
        root.transform.position=anchor+new Vector3(0,0,3.4f);
        var box=root.GetComponent<BoxCollider>();box.size=new Vector3(1.2f,1.6f,1f);box.center=new Vector3(0,.8f,0);
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        Transform Part(string name,PrimitiveType type,Vector3 at,Vector3 size,Color tint)
        {
            var p=GameObject.CreatePrimitive(type);
            p.name=name;Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(root.transform,false);p.transform.localPosition=at;p.transform.localScale=size;
            p.GetComponent<Renderer>().sharedMaterial=new Material(shader){color=tint};
            return p.transform;
        }
        Part("Stand",PrimitiveType.Cylinder,new Vector3(0,.5f,0),new Vector3(.22f,.5f,.22f),new Color(.3f,.22f,.15f));
        Part("Base",PrimitiveType.Cylinder,new Vector3(0,.04f,0),new Vector3(.7f,.04f,.7f),new Color(.25f,.2f,.15f));
        var desk=Part("Desk",PrimitiveType.Cube,new Vector3(0,1.08f,0),new Vector3(.9f,.08f,.62f),new Color(.36f,.26f,.18f));
        desk.localRotation=Quaternion.Euler(-18,0,0);
        Part("Book",PrimitiveType.Cube,new Vector3(0,1.16f,.02f),new Vector3(.62f,.05f,.42f),new Color(.36f,.2f,.5f)).localRotation=Quaternion.Euler(-18,0,0);
        var crystal=Part("Focus",PrimitiveType.Sphere,new Vector3(0,1.52f,.2f),Vector3.one*.16f,new Color(.75f,.6f,1));
        var light=crystal.gameObject.AddComponent<Light>();
        light.type=LightType.Point;light.color=new Color(.7f,.55f,1);light.range=2.4f;light.intensity=1.1f;light.shadows=LightShadows.None;
        var label=new GameObject("Header").AddComponent<TextMesh>();
        label.transform.SetParent(root.transform,false);label.transform.localPosition=new Vector3(0,1.95f,0);
        label.text=Title;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.fontSize=40;label.characterSize=.05f;label.color=new Color(.92f,.86f,1);label.fontStyle=FontStyle.Bold;
        var station=root.AddComponent<SkillMerchantStation>();
        station.ConfigureFeedbackTargets(new Renderer[0],crystal);
    }
}
