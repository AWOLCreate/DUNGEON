using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public sealed class GameplaySceneLighting : MonoBehaviour
{
    [SerializeField] Color warmKey=new Color(1f,.84f,.65f);
    [SerializeField] Color coolFill=new Color(.53f,.70f,1f);
    [SerializeField,Range(0,3)] float keyIntensity=1.25f;
    [SerializeField,Range(0,1)] float fillIntensity=.28f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded-=OnSceneLoaded;
        SceneManager.sceneLoaded+=OnSceneLoaded;
    }
    static void OnSceneLoaded(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="CampScene" && scene.name!="GuildScene" && scene.name!="DungeonScene")return;
        foreach(var root in scene.GetRootGameObjects())
            if(root.GetComponentInChildren<GameplaySceneLighting>())return;
        var rig=new GameObject("Gameplay Lighting - Warm Key and Cool Fill");
        SceneManager.MoveGameObjectToScene(rig,scene);
        rig.AddComponent<GameplaySceneLighting>();
    }
    IEnumerator Start()
    {
        bool dungeon=gameObject.scene.name=="DungeonScene";
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=dungeon?new Color(.12f,.17f,.24f):new Color(.35f,.44f,.58f);
        RenderSettings.ambientEquatorColor=new Color(.19f,.22f,.27f);
        RenderSettings.ambientGroundColor=new Color(.09f,.075f,.06f);
        Light key=null;
        foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(light.gameObject.scene==gameObject.scene && light.type==LightType.Directional && light.enabled)
            {key=light;break;}
        if(!key)key=CreateLight("Warm Key",LightType.Directional);
        key.color=warmKey;key.intensity=dungeon?.55f:keyIntensity;
        key.transform.rotation=Quaternion.Euler(48,-32,0);
        key.shadows=LightShadows.Soft;key.shadowStrength=.8f;
        key.shadowBias=.035f;key.shadowNormalBias=.25f;
        RenderSettings.sun=key;
        var fill=CreateLight("Cool Fill",LightType.Directional);
        fill.color=coolFill;fill.intensity=dungeon?.16f:fillIntensity;
        fill.transform.rotation=Quaternion.Euler(30,145,0);
        fill.shadows=LightShadows.None;
        // From here on the sun, fill, ambient light, fog, sky and colour grade follow the place and the hour.
        gameObject.AddComponent<WorldMood>().Use(key,fill);
        // Stations are assembled after scene load. Let their startup finish first.
        yield return null;
        yield return null;
        int count=0;
        foreach(var station in FindObjectsByType<GuildUpgradeStation>(FindObjectsSortMode.None))
        {
            if(station.gameObject.scene!=gameObject.scene || station.GetComponentInParent<HubStop>() || count++>=8)continue;
            var accent=CreateLight("Station Accent",LightType.Point);
            accent.transform.position=station.transform.position+Vector3.up*2;
            accent.color=new Color(1f,.66f,.32f);accent.intensity=2;
            accent.range=5;accent.shadows=LightShadows.None;
        }
    }
    Light CreateLight(string label,LightType type)
    {
        var child=new GameObject(label);child.transform.SetParent(transform,false);
        var light=child.AddComponent<Light>();light.type=type;return light;
    }
}
