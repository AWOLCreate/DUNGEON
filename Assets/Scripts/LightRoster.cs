using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The scene's lights, found once a second for every lighting system that needs the list (LightLife's flicker,
// VolumetricShafts' glows and march): each used to make its own pass over every object in the scene.
// Stamp changes whenever the list has been read again, so a reader rebuilds its own filtered list only then.
public static class LightRoster
{
    static readonly List<Light> all=new();
    static float next=-1;
    public static int Stamp {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){all.Clear();next=-1;Stamp=0;SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene scene,LoadSceneMode mode){next=-1;}
    // Every Light on an active object (enabled or not), no more than a second old.
    public static List<Light> All
    {
        get
        {
            if(Time.unscaledTime>=next || next-Time.unscaledTime>1.5f)
            {
                next=Time.unscaledTime+1;
                all.Clear();all.AddRange(Object.FindObjectsByType<Light>(FindObjectsSortMode.None));
                Stamp++;
            }
            return all;
        }
    }
}
