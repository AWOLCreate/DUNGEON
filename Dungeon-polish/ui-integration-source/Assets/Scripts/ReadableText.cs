using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Visual review: words standing in the world (station names and prices, the caravan's Set Camp / Commit / Overnight
// boards, the travel buttons) were drawn by Unity's font shader over everything, so they showed through the boards,
// counters and walls in front of them (a row of guild stalls piled their names into one heap) and, seen from behind,
// read backwards. Here every TextMesh is drawn depth-tested (WorldText), so whatever stands in front hides it, and a
// floating label whose back is to the viewer turns half round about its own upright, so it reads left to right. Text
// written on a board turns too, and the board, standing between it and the viewer, hides it. It keeps no state: text that already turns to
// face the viewer (the camp's labels) is never behind it, and is left alone.
public sealed class ReadableText : MonoBehaviour
{
    static ReadableText live;
    readonly List<Transform> texts=new();
    float scanAt;
    public static int Turned {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(live)return;
        live=new GameObject("Readable text").AddComponent<ReadableText>();
        DontDestroyOnLoad(live.gameObject);
        SceneManager.sceneLoaded+=(_,_)=>{if(live)live.scanAt=0;};
        // A dynamic font may rebuild its glyph texture as new characters are needed; the copies follow it.
        Font.textureRebuilt+=f=>{if(f && byFont.TryGetValue(f,out var m) && m)m.mainTexture=f.material.mainTexture;};
    }
    void Scan()
    {
        texts.Clear();
        foreach(var t in FindObjectsByType<TextMesh>(FindObjectsSortMode.None)){texts.Add(t.transform);Depth(t);}
        foreach(var t in FindObjectsByType<TMPro.TextMeshPro>(FindObjectsSortMode.None))texts.Add(t.transform);
        scanAt=Time.unscaledTime+1.5f;
    }
    // Each font's text is drawn with the depth-tested world text material, so a wall or a board hides the words behind it.
    static Material depthText;
    static readonly Dictionary<Font,Material> byFont=new();
    public static int Hidden {get;private set;}
    static void Depth(TextMesh t)
    {
        if(!t.font || !t.TryGetComponent<MeshRenderer>(out var r))return;
        depthText??=Resources.Load<Material>("WorldText");
        if(!depthText || !depthText.shader.isSupported)return;
        if(!byFont.TryGetValue(t.font,out var m) || !m)
        {
            m=byFont[t.font]=new Material(depthText){name="WorldText "+t.font.name,mainTexture=t.font.material.mainTexture};
        }
        if(r.sharedMaterial==m)return;
        r.sharedMaterial=m;Hidden++;
    }
    void LateUpdate()
    {
        var cam=Camera.main;
        if(!cam)return;
        if(Time.unscaledTime>=scanAt)Scan();
        var eye=cam.transform.position;
        foreach(var t in texts)
        {
            if(!t || !t.gameObject.activeInHierarchy)continue;
            // A service's floating name fades with distance (fully read within 7 m, gone by 12 m), so a row of stalls
            // seen end-on is not a pile of words on top of one another.
            if(t.name=="StationLabel" && t.TryGetComponent<TextMesh>(out var label))
            {
                var c=label.color;c.a=Mathf.Clamp01((12-Vector3.Distance(eye,t.position))/5);label.color=c;
            }
            // The readable side of world text faces back along its forward axis.
            if(Vector3.Dot(eye-t.position,t.forward)<=0)continue;
            t.rotation=Quaternion.AngleAxis(180,t.up)*t.rotation;
            Turned++;
        }
    }
}
