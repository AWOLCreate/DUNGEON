using UnityEngine;
using UnityEditor;
using System.Linq;
using Object=UnityEngine.Object;
using System.IO;

public static partial class PhaseIIIBuild
{
    const string Dir="Assets/Resources/Hunt/";
    static T Asset<T>(string key) where T:ScriptableObject
    {
        string path=Dir+key+".asset";
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!value){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}
        EditorUtility.SetDirty(value);return value;
    }
    static Material Paint(Material input)
    {
        var key=input.name;
        string path=Dir+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m)
        {
            m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m,path);
        }
        string hex=key switch{
            "Moss"=>"819658","Ink"=>"251c2b","RedClay"=>"a14432","Bark"=>"613c30","Brass"=>"e89943",
            "Chalk"=>"ffe7ad","Ember"=>"fff05a","Lichen"=>"41594b","Graphite"=>"3f385a","Mist"=>"897bbe",
            "Rift"=>"b550fa","Slate"=>"646377","Sand"=>"cb995f","Ash"=>"999392","Tin"=>"a4c7ce",
            "Bronze"=>"b86937","Jade"=>"288b83","Night"=>"28283d",_=>"888888"};
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        m.color=color;
        m.SetFloat("_Smoothness",.27f);
        if(key=="Ember"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1,.52f,.03f));}
        EditorUtility.SetDirty(m);return m;
    }
    static MonsterStrike Cut(string id,string socket,int dmg,float reach,float start,float active,float recovery,float radius,float weight=1,Defense defense=Defense.Either,float advance=0)
        =>new(){id=id,socket=socket,damage=dmg,reach=reach,startup=start,active=active,recovery=recovery,radius=radius,weight=weight,defense=defense,advance=advance,
                 stagger=dmg>=18?1:.35f,push=dmg*.053f,cooldown=recovery+.25f,blockable=defense!=Defense.None};
    static MonsterDefinition Creature(Tribe tribe,string label,int hp,float speed,float size,float height,float poise,float duration,params MonsterStrike[] attacks)
    {
        string key=tribe.ToString(),path="Assets/Bestiary/"+key+".fbx";
        var d=Asset<MonsterDefinition>(key);
        d.title=label;d.tribe=tribe;d.hp=hp;d.speed=speed;d.radius=size;d.height=height;d.poise=poise;d.carveSeconds=duration;d.attacks=attacks;
        d.clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        if(d.clips.Length<19)throw new System.Exception("Clip count "+d.clips.Length);
        var root=new GameObject(label);
        var visual=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform,false);
        visual.name="Body";
        foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        foreach(var a in attacks)if(!visual.GetComponentsInChildren<Transform>().Any(t=>t.name==a.socket))throw new System.Exception(a.socket);
        var brain=root.AddComponent<MonsterBrain>();brain.data=d;brain.visual=visual;
        root.GetComponent<Health>().maxHealth=hp;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=size;cap.height=height;cap.center=Vector3.up*height*.5f;
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+key+".prefab");
        Object.DestroyImmediate(root);
        Debug.Log("III imported "+label+" clips "+d.clips.Length);
        return d;
    }
    public static void First()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
        Creature(Tribe.Scavenger,"Dungeon Scavenger",60,3.5f,.285f,1.38f,13,1.55f,
            Cut("Swing","Tip",10,1.36f,.445f,.22f,.40f,.185f,2),
            Cut("Reverse","Tip",10,1.35f,.38f,.23f,.39f,.18f,1.6f),
            Cut("Overhead","Tip",18,1.24f,.93f,.08f,.52f,.2f,.72f,Defense.WeaponOnly));
        AssetDatabase.SaveAssets();
    }
}
