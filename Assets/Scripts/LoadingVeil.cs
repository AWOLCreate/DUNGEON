using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Title and loading look (visual only): arriving in a scene, the screen comes up out of a dark veil with the place's name,
// so the first frames (props settling, lights waking) are not seen raw. Leaving the title, the veil is drawn first and the
// load follows a frame later, so the frozen frame while a scene loads is the veil and not the menu.
// Nothing here is shown for the test harnesses or in batch mode; no game state is read or changed.
public sealed class LoadingVeil : MonoBehaviour
{
    static LoadingVeil live;
    float shownAt=-10,holdUntil;string place="";bool covering;
    Texture2D black;GUIStyle name,hint;
    public const float Fade=.9f;
    public static bool Showing=>live && (live.covering || Time.unscaledTime-live.holdUntil<Fade);
    static bool Quiet=>Application.isBatchMode || TitleScreen.Harness() && !Application.isEditor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if(live)return;
        var o=new GameObject("Loading veil");DontDestroyOnLoad(o);live=o.AddComponent<LoadingVeil>();
        SceneManager.sceneLoaded+=(scene,mode)=>{if(mode==LoadSceneMode.Single && live)live.Arrive(scene.name);};
    }
    // Load a scene behind the veil: the veil shows this frame, the load starts at the end of the next.
    public static void Load(string scene)
    {
        if(Quiet || !live){SceneManager.LoadScene(scene);return;}
        live.StartCoroutine(live.Cover(scene));
    }
    IEnumerator Cover(string scene)
    {
        covering=true;place=Name(scene);
        yield return null;yield return new WaitForEndOfFrame();
        SceneManager.LoadScene(scene);
    }
    void Arrive(string scene)
    {
        covering=false;
        if(Quiet || scene==TitleScreen.SceneName){holdUntil=-10;return;}
        place=Name(scene);holdUntil=Time.unscaledTime+.35f;
    }
    static string Name(string scene)=>scene switch
    {
        "CampScene"=>"The Camp",
        "GuildScene"=>"The Guild Hall",
        "DungeonScene"=>DestinationDefinition.Selected?DestinationDefinition.Selected.title:"The Dungeon",
        _=>""
    };
    void OnGUI()
    {
        float a=covering?1:1-Mathf.Clamp01((Time.unscaledTime-holdUntil)/Fade);
        if(a<=0)return;
        GUI.depth=-1000;
        if(!black){black=new Texture2D(1,1);black.SetPixel(0,0,new Color(.03f,.025f,.02f));black.Apply();}
        name??=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(Screen.height*.045f),fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=new Color(.86f,.78f,.6f)}};
        hint??=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(Screen.height*.02f),alignment=TextAnchor.MiddleCenter,normal={textColor=new Color(.7f,.68f,.62f)}};
        var keep=GUI.color;
        GUI.color=new Color(1,1,1,a);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),black);
        if(place!="")
        {
            GUI.Label(new Rect(0,Screen.height*.42f,Screen.width,Screen.height*.08f),place,name);
            if(covering)GUI.Label(new Rect(0,Screen.height*.5f,Screen.width,Screen.height*.05f),"Loading",hint);
        }
        GUI.color=keep;
    }
}
