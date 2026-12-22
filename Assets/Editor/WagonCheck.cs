using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The wagon and its one leave stand, in play mode in the dungeon: the deck, the racks and the two field stations stand clear
// of each other, thrown loot is taken from both sides, and leaving keeps every rule the three old stands had.
//   -executeMethod WagonCheck.Run [-shotFolder folder]   prints "WAGON results N checks, M failures"
[InitializeOnLoad]
public static class WagonCheck
{
    const string Key="Dungeon.WagonCheck";
    static int count,errors;static IEnumerator<object> job;
    static WagonCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("WAGON FAIL "+what);}else Debug.Log("WAGON ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        CaravanWorks.ResetCaravan();
        PlayerPrefs.SetInt(CaravanWorks.StorageKey+".Level.cargo",3);PlayerPrefs.Save();
        SessionState.SetString("Dungeon.Modifiers.Force","none");SessionState.SetInt("Kista.Seed",212);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);errors++;}
        CaravanWorks.ResetCaravan();
        SessionState.SetBool(Key,false);SessionState.EraseString("Dungeon.Modifiers.Force");SessionState.EraseInt("Kista.Seed");EditorApplication.update-=Tick;
        Debug.Log($"WAGON results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static PlayerAttack me;static CharacterController body;
    static void Put(Vector3 at){body.enabled=false;me.transform.position=at+Vector3.up*.1f;body.enabled=true;Physics.SyncTransforms();}
    static void Picture(string name,Vector3 at,Vector3 look)
    {
        var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-shotFolder");if(i<0)return;
        Directory.CreateDirectory(a[i+1]);
        var cam=new GameObject("Shot").AddComponent<Camera>();cam.CopyFrom(me.playerCamera);cam.enabled=false;
        cam.transform.SetPositionAndRotation(at,Quaternion.LookRotation(look-at));
        var rt=new RenderTexture(1920,1080,24);cam.targetTexture=rt;for(int k=0;k<3;k++)cam.Render();
        RenderTexture.active=rt;var t=new Texture2D(1920,1080,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1080),0,0);t.Apply();
        File.WriteAllBytes(Path.Combine(a[i+1],name+".png"),t.EncodeToPNG());
        RenderTexture.active=null;Object.Destroy(rt);Object.Destroy(t);Object.Destroy(cam.gameObject);
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>() && Object.FindAnyObjectByType<CaravanZone>() && CaravanDressing.Live,90f))yield return null;
        foreach(var _ in TrialWait.Seconds(2f))yield return null;
        me=DungeonParty.Local<PlayerAttack>();body=me.GetComponent<CharacterController>();
        var run=RunManager.Instance;var zone=Object.FindAnyObjectByType<CaravanZone>();var wagon=CaravanDressing.Live;
        Ok(wagon,"the wagon stands in the dungeon");if(!wagon)yield break;
        var w=wagon.transform.position;
        Ok(GameObject.Find("CaravanFloor") && !GameObject.Find("CaravanFloor").GetComponent<Renderer>().enabled && GameObject.Find("CaravanFloor").GetComponent<Collider>().enabled,"the old floor is felt and not seen");
        Ok(zone.IsPlayerInside(me.gameObject),$"one arrives on the deck ({me.transform.position})");
        // One stand.
        var stop=HubStop.Of(StopKind.Leave);
        Ok(stop && !Object.FindObjectsByType<TravelButton>(FindObjectsSortMode.None).Any(b=>b.isActiveAndEnabled),"one leave stand in place of three");
        if(!stop)yield break;
        // Racks, stations and the wagon keep clear of each other.
        var racks=zone.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Cargo Rack")).ToList();
        Ok(racks.Count==3 && racks.All(r=>r.GetComponentsInChildren<Transform>().Count(t=>t.name=="Crate")==3),"three racks of three crates");
        Ok(racks.All(r=>{var p=wagon.transform.InverseTransformPoint(r.position);return Mathf.Abs(p.x-2.35f)<.01f && Mathf.Abs(p.y-CaravanDressing.Deck)<.01f && p.z<.01f && p.z>-1.2f;}),"on the foredeck");
        Bounds B(Component c){var rs=c.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
        var hull=new Bounds(w+Vector3.up,new Vector3(4.2f,2,3.6f));
        foreach(var s in Object.FindObjectsByType<WorldProcessStation>(FindObjectsSortMode.None))Ok(!s.GetComponent<Collider>().bounds.Intersects(hull),$"{s.name} stands clear of the wagon ({s.transform.position-w})");
        // Loot from both long sides and the back.
        var bone=Resources.Load<ItemDefinition>("Hunt/Claw");var thrown=new List<LootItem>();
        foreach(var (from,way) in new[]{(new Vector3(1.1f,1.4f,-3),new Vector3(0,1.5f,3)),(new Vector3(.4f,1.4f,3),new Vector3(0,1.5f,-3)),(new Vector3(-3.6f,1.4f,0),new Vector3(3.2f,1.5f,0))})
        {
            var o=Object.Instantiate(bone.worldPrefab,w+from,Quaternion.identity);o.GetComponent<LootItem>().SetData(bone.Create());
            if(o.TryGetComponent<Rigidbody>(out var rb)){rb.isKinematic=false;rb.linearVelocity=way;}
            thrown.Add(o.GetComponent<LootItem>());
        }
        int worth=thrown.Sum(l=>l.TotalValue);int had=zone.CurrentCargoValue;
        foreach(var _ in TrialWait.Until(()=>zone.CurrentCargoValue>=had+worth,5f))yield return null;
        Ok(zone.CurrentCargoValue==had+worth,$"loot thrown from both sides and the back is aboard ({had} to {zone.CurrentCargoValue}, {worth} thrown)");
        // On foot: up the step, off again over a long side.
        Put(w+new Vector3(-3.8f,.4f,-.5f));for(int i=0;i<25;i++){body.Move(Vector3.right*.12f+Vector3.down*.06f);if(i%8==0)yield return null;}yield return null;
        Ok(zone.IsPlayerInside(me.gameObject) && me.transform.position.y>w.y+CaravanDressing.Deck-.05f,$"up the step into the wagon ({me.transform.position-w})");
        // The stand's rules.
        var fight=me.GetComponent<CombatController>();
        var menu=HubMenu.For(me);
        Put(stop.transform.position+stop.transform.forward*-1.3f);yield return null;
        var eye=me.transform.position+Vector3.up*.6f;
        Ok(Physics.Raycast(eye,(stop.Centre-eye).normalized,out var h,3) && h.collider.GetComponentInParent<HubStop>()==stop,"looking at the stand finds it");
        var shown=me.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();foreach(var r in shown)r.enabled=false;
        Picture("LeaveStand",w+new Vector3(-.4f,1.95f,-.4f),stop.Centre);Picture("Wagon",w+new Vector3(-6,2.4f,-5),w+Vector3.up);Picture("Stations",w+new Vector3(0,3.2f,-8),w+Vector3.up*.6f);foreach(var r in shown)if(r)r.enabled=true;
        int day=run.currentDay;
        // On foot, down the back: the zone only knows a body that has walked out of it.
        Put(w+new Vector3(-1.4f,.4f,-.5f));foreach(var _ in TrialWait.Seconds(.3f))yield return null;
        for(int i=0;i<20;i++){body.Move(new Vector3(-.1f,-.06f,-.03f));if(i%2==0)yield return null;}
        foreach(var _ in TrialWait.Seconds(.4f))yield return null;
        Ok(!zone.IsPlayerInside(me.gameObject),$"standing outside the wagon ({me.transform.position-w})");
        Ok(menu.Open(stop) && menu.IsOpen,"its menu opens");yield return null;
        foreach(var r in menu.Rows)Debug.Log($"WAGON row {r.option.id}: {r.name} | {r.line} | {r.why}");
        Ok(menu.Rows.Count==2,"two choices");
        foreach(var id in new[]{"camp","night"}){menu.Choose(id);yield return null;}
        Ok(run.currentDay==day && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="DungeonScene","nobody leaves from outside the wagon");
        menu.Leave();yield return null;
        Put(w+new Vector3(0,.4f,0));foreach(var _ in TrialWait.Seconds(.6f))yield return null;
        menu.Open(stop);yield return null;
        foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        Ok(menu.IsOpen,"from inside the wagon the menu stays open");
        const string stay="night";
        menu.Choose(stay);
        foreach(var _ in TrialWait.Until(()=>run.currentDay==day+1,6f))yield return null;
        Ok(run.currentDay==day+1,$"staying overnight spends one day ({day} to {run.currentDay}; {menu.Notice})");
        foreach(var _ in TrialWait.Seconds(2.5f))yield return null;
        me=DungeonParty.Local<PlayerAttack>();body=me.GetComponent<CharacterController>();zone=Object.FindAnyObjectByType<CaravanZone>();stop=HubStop.Of(StopKind.Leave);wagon=CaravanDressing.Live;menu=HubMenu.For(me);
        Ok(stop && wagon,"the wagon and its stand are there in the morning");
        // The last day.
        run=RunManager.Instance;int most=run.maxDays;run.maxDays=run.currentDay;
        Put(wagon.transform.position+new Vector3(0,.4f,0));foreach(var _ in TrialWait.Seconds(.6f))yield return null;
        if(menu.IsOpen){menu.Leave();foreach(var _ in TrialWait.Seconds(.5f))yield return null;}
        foreach(var _ in TrialWait.Until(()=>menu.IsOpen || menu.Open(stop),8f))yield return null;
        Ok(menu.IsOpen,"the menu opens in the morning");yield return null;var last=menu.Rows.First(r=>r.option.id==stay);Ok(!string.IsNullOrEmpty(last.why),$"with no days left, staying is locked and says why: {last.why} (day {RunManager.Instance.currentDay} of {RunManager.Instance.maxDays}, {menu.IsOpen})");menu.Leave();foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        run.maxDays=most;
        foreach(var _ in TrialWait.Until(()=>menu.IsOpen || menu.Open(stop),8f))yield return null;foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        menu.Choose("camp");yield return null;foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        if(menu.Asking){Debug.Log("WAGON asked once more");menu.Answer(true);}
        foreach(var _ in TrialWait.RealUntil(()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="CampScene",40f))yield return null;
        Ok(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="CampScene",$"returning goes to camp ({menu?.Notice})");
        foreach(var _ in TrialWait.RealUntil(()=>CaravanDressing.Live && DungeonParty.Local<PlayerAttack>(),20f))yield return null;
        foreach(var _ in TrialWait.Seconds(2f))yield return null;
        var home=Object.FindAnyObjectByType<CaravanZone>();
        Ok(home && home.CurrentCargoValue>=worth,$"with the haul aboard ({(home?home.CurrentCargoValue:-1)} of {worth})");
    }
}
