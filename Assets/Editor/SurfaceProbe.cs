using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Audio: which footstep surface each place reports (SurfaceSound.Under), on a grid round the spawn and in every room.
//   -executeMethod SurfaceProbe.Run
// Logs SURFACE <place>: counts per surface, and the collider names behind each; and SURFACE bed: the ambience at the
// spawn outside and inside a room.
[InitializeOnLoad]
public static class SurfaceProbe
{
    const string Key="Dungeon.SurfaceProbe";
    static IEnumerator<object> job;
    static SurfaceProbe(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-shotFolder");
        SessionState.SetString(Key+".Folder",at>=0?args[at+1]:"Art/PhaseX/Logs/Shots");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log("SURFACE done");
        EditorApplication.Exit(0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static void Report(string place,IEnumerable<Vector3> points)
    {
        var count=new Dictionary<string,int>();var names=new Dictionary<string,HashSet<string>>();
        foreach(var p in points)
        {
            if(!Physics.Raycast(p+Vector3.up*2,Vector3.down,out var hit,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            string s=SurfaceSound.Under(hit.point);
            count[s]=count.TryGetValue(s,out var c)?c+1:1;
            if(!names.TryGetValue(s,out var set))names[s]=set=new HashSet<string>();
            if(set.Count<6)set.Add(System.Text.RegularExpressions.Regex.Replace(hit.collider.name,@"[_ ]?-?\d+","#"));
        }
        foreach(var kv in count)Debug.Log($"SURFACE {place}: {kv.Key} x{kv.Value}  ({string.Join(", ",names[kv.Key])})");
    }
    static IEnumerable<Vector3> Grid(Vector3 c,float half,float step){for(float x=-half;x<=half;x+=step)for(float z=-half;z<=half;z+=step)yield return c+new Vector3(x,0,z);}
    static IEnumerable<object> Load(string scene,string dest)
    {
        if(dest!=null)typeof(DestinationDefinition).GetProperty("Selected").SetValue(null,DestinationDefinition.All().FirstOrDefault(d=>d.id==dest));
        var old=KistaWorld.Live;
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
        for(int i=0;i<600;i++){if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name==scene && DungeonParty.Local<PlayerAttack>() && (scene!="DungeonScene" || KistaWorld.Live && KistaWorld.Live!=old && KistaWorld.Live.Rooms.Length>0))break;yield return null;}
        foreach(var _ in Wait(2))yield return null;
    }
    static IEnumerable<object> Beds(string dungeon)
    {
        var f=typeof(AudioCuePlayer).GetField("bedKey",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var live=Object.FindAnyObjectByType<AudioCuePlayer>();
        foreach(var _ in Wait(1))yield return null;
        string outside=live?(string)f.GetValue(live):"none";
        var me=DungeonParty.Local<PlayerAttack>();var cc=me.GetComponent<CharacterController>();
        var start=me.transform.position;
        cc.enabled=false;me.transform.position=KistaWorld.Live.Rooms[1].position+Vector3.up*.1f;cc.enabled=true;
        foreach(var _ in Wait(1))yield return null;
        string inside=live?(string)f.GetValue(live):"none";
        cc.enabled=false;me.transform.position=start;cc.enabled=true;
        Debug.Log($"SURFACE bed {dungeon}: outside {outside}, inside {inside}");
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in Load("DungeonScene","kista"))yield return null;
        var me=DungeonParty.Local<PlayerAttack>().transform.position;
        Report("Kista approach (spawn, 40 m grid)",Grid(me,20,2));
        Report("Kista rooms",KistaWorld.Live.Rooms.SelectMany(r=>Grid(r.position,4,2)));
        foreach(var _ in Beds("Kista"))yield return null;
        foreach(var _ in Load("DungeonScene","hollowdeep"))yield return null;
        me=DungeonParty.Local<PlayerAttack>().transform.position;
        Report("Hollowdeep spawn (20 m grid)",Grid(me,10,2));
        Report("Hollowdeep halls",KistaWorld.Live.Rooms.SelectMany(r=>Grid(r.position,4,2)));
        foreach(var _ in Beds("Hollowdeep"))yield return null;
        foreach(var _ in Load("CampScene",null))yield return null;
        Report("Camp (40 m grid)",Grid(DungeonParty.Local<PlayerAttack>().transform.position,20,2));
        foreach(var _ in Load("GuildScene",null))yield return null;
        Report("Guild (24 m grid)",Grid(DungeonParty.Local<PlayerAttack>().transform.position,12,2));
    }
}
