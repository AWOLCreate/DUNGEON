using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Breakable props in the combat lab: a real blow (sword, then fists) breaks each one; the pieces fly from the blow,
// fall, rest and sink away; walls still ring and stay whole. Writes Logs/Combat/Breakables.png: each prop before the
// blow, then six moments of its breaking.
//   xw run BreakableCheck.Run
[InitializeOnLoad]
public static class BreakableCheck
{
    const string Key="BreakableCheck.mode";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static CombatController c;static Inventory bag;static Transform me;
    static BreakableCheck(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,"run");
        EditorApplication.EnterPlaymode();
    }
    // The props in a real dungeon (the Tour's seed, day one): how many, where they stand, and a picture of some.
    //   xw run BreakableCheck.Dungeon
    public static void Dungeon()
    {
        SessionState.SetInt("Kista.Seed",212);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetString(Key,"dungeon");
        EditorApplication.EnterPlaymode();
    }
    static void InDungeon()
    {
        if(++frames<900 || !KistaWorld.Live || Breakable.All.Count==0){if(frames>=900 && TrialWait.Overdue("BreakableCheck.dungeon",90f)){Ok(false,"no props appeared in the dungeon");Done();}return;}
        Debug.Log("X note refused: "+string.Join(", ",Breakable.Refused.Select(kv=>kv.Key+" "+kv.Value)));
        // Only the dungeon's own props: each has its hull (scenery copies elsewhere drop theirs).
        var props=Breakable.All.Where(b=>b && b.GetComponent<BoxCollider>()).ToList();
        var kinds=props.GroupBy(b=>b.name.Replace("(Clone)","")).Select(g=>$"{g.Key} {g.Count()}");
        Ok(props.Count>=6,$"the dungeon's first day holds {props.Count} breakable props ({string.Join(", ",kinds)})");
        int floating=0,buried=0,crowded=0;
        foreach(var b in props)
        {
            var box=b.GetComponent<BoxCollider>();Collider floor=null;
            if(!Physics.Raycast(b.transform.position+Vector3.up*.3f,Vector3.down,out var hit,1,~0,QueryTriggerInteraction.Ignore) || hit.collider==box)floating++;
            else{floor=hit.collider;if(hit.distance<.25f)buried++;else if(hit.distance>.36f)floating++;}
            var hits=Physics.OverlapBox(box.bounds.center,box.size*.45f,b.transform.rotation,~0,QueryTriggerInteraction.Ignore);
            if(hits.Any(h=>h!=box && !h.transform.IsChildOf(b.transform) && h!=floor))crowded++;
        }
        Ok(floating==0 && buried==0,$"every prop stands on the floor ({floating} floating, {buried} sunk)");
        Ok(crowded==0,$"no prop stands inside furniture or a wall ({crowded})");
        sheet=new Texture2D(W*Cols,H,TextureFormat.RGB24,false);
        int k=0;
        foreach(var b in props.Take(Cols))
        {
            if(b.transform.parent)foreach(var ren in b.transform.parent.GetComponentsInChildren<Renderer>())ren.forceRenderingOff=false;
            var cam=new GameObject("Breakable view").AddComponent<Camera>();
            cam.enabled=false;cam.fieldOfView=60;cam.nearClipPlane=.05f;
            var look=b.transform.position+Vector3.up*.4f;
            var away=b.transform.parent?Vector3.ProjectOnPlane(b.transform.parent.position-b.transform.position,Vector3.up).normalized:Vector3.forward;
            var from=look+away*1.3f+Vector3.up*1.9f;
            cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(look-from));
            var rt=RenderTexture.GetTemporary(W,H,24);var last=RenderTexture.active;
            try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,W,H),k*W,0);sheet.Apply();}
            finally{cam.targetTexture=null;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(cam.gameObject);}
            k++;
        }
        var dir=Path.GetFullPath("Logs/Combat");Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir,"BreakablesInRooms.png"),sheet.EncodeToPNG());
        Done();
    }
    static void Done(){SessionState.EraseInt("Kista.Seed");Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Tick()
    {
        var mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(mode=="dungeon"){InDungeon();return;}
        if(mode=="run")
        {
            var p=Object.FindAnyObjectByType<PlayerAttack>();
            if(!p){if(TrialWait.Overdue("BreakableCheck.load",90f)){Ok(false,"no player");Finish(1);}return;}
            c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();me=p.transform;
            p.GetComponent<Health>().ConfigureState(900,900,false);
            Time.captureFramerate=30;frames=0;
            SessionState.SetString(Key,"run!");
            try{Plan();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");EditorApplication.Exit(code);}

    const int W=240,H=220,Cols=7;
    static Texture2D sheet;static int row;
    static readonly List<string> lines=new();
    static void Shot(Vector3 look,int x)
    {
        var cam=new GameObject("Breakable view").AddComponent<Camera>();
        cam.enabled=false;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.17f,.19f);cam.fieldOfView=40;
        var from=look+me.right*2.4f+Vector3.up*1.7f-me.forward*.6f;
        cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(look+Vector3.up*.2f-from));
        var rt=RenderTexture.GetTemporary(W,H,24);var last=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,W,H),x*W,sheet.height-(row+1)*H);sheet.Apply();}
        finally{cam.targetTexture=null;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(cam.gameObject);}
    }
    static void Arm(string key)
    {
        steps.Enqueue(("arm "+key,()=>{
            if(key=="Unarmed"){if(!c.Weapon)return c.CanInteract;if(frames%15==1 && c.CanChangeGear)bag.Unequip(bag.items.FindIndex(i=>i.definition==c.Weapon));return false;}
            var d=Resources.Load<ItemDefinition>("Loadout/"+key);if(c.Weapon==d)return c.CanInteract;
            if(frames%15==1 && c.CanChangeGear){if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());bag.Equip(bag.items.FindIndex(i=>i.definition==d),GearSlot.MainHand);}
            return false;},240));
    }
    static void Plan()
    {
        var names=new[]{"Crate","Barrel","Urn","Jar"};
        sheet=new Texture2D(W*Cols,H*names.Length,TextureFormat.RGB24,false);
        {var px=sheet.GetPixels32();for(int i=0;i<px.Length;i++)px[i]=new Color32(30,30,34,255);sheet.SetPixels32(px);}
        steps.Enqueue(("stage",()=>{
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Breakable floor";floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(30,1,30);
            var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.position=new Vector3(300,.05f,300);me.rotation=Quaternion.identity;cc.enabled=true;Physics.SyncTransforms();return true;},2));
        steps.Enqueue(("settle",()=>frames>20,25));
        steps.Enqueue(("the props are built",()=>{
            foreach(var n in names)
            {
                var prefab=Resources.Load<GameObject>("Breakables/"+n);
                var b=prefab?prefab.GetComponent<Breakable>():null;
                var size=b?b.Size:Vector3.zero;
                bool sound=Resources.LoadAll<AudioClip>("Resonance").Any(a=>a.name.StartsWith((b&&b.material=="Clay"?"Clay":"Wood")+"Break_"));
                Ok(b && b.pieces.Length>=12 && b.pieces.Length==b.at.Length && b.paint.All(m=>m) && size.y>.3f && size.y<1.2f && sound,
                    $"{n}: {b?.pieces.Length} pieces, {size.x:F2} x {size.y:F2} x {size.z:F2} m, {b?.material}, its breaking sound exists");
            }
            return true;},2));
        int k=0;
        foreach(var n in names)
        {
            string weapon=k<2?"Wayfarer":"Unarmed";
            int at=k++;
            Arm(weapon);
            Breakable prop=null;int pieces=0;float broke=-1;int shot=0;Vector3 look=default;bool measured=false;float[] marks={.05f,.2f,.45f,1.2f,2.8f,3.6f};
            steps.Enqueue(("place "+n,()=>{
                var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.position=new Vector3(300+at*4,.05f,300);me.rotation=Quaternion.identity;cc.enabled=true;
                var o=Object.Instantiate(Resources.Load<GameObject>("Breakables/"+n),me.position+me.forward*(n=="Jar"?.75f:.95f)-Vector3.up*.05f,Quaternion.Euler(0,30,0));
                prop=o.GetComponent<Breakable>();pieces=prop.pieces.Length;look=o.transform.position;Physics.SyncTransforms();
                row=at;Shot(look,0);return true;},2));
            steps.Enqueue(($"{weapon} breaks the {n}",()=>{
                if(frames<6)return false;
                if(!prop.IsBroken)
                {
                    if(c.Attack==null && c.CanInteract){c.Aim(n=="Jar"?AttackDirection.Low:AttackDirection.None);c.Request(false);}
                    return false;
                }
                if(broke<0){broke=Time.time;Ok(prop.Spawned==pieces,$"{weapon}: one blow breaks the {n} into its {pieces} pieces{(prop.Dropped!=""?", and a "+prop.Dropped+" falls out":"")}");}
                float t=Time.time-broke;
                while(shot<marks.Length && t>=marks[shot]){Shot(look,1+shot);shot++;}
                if(!measured && t>=.45f)
                {
                    measured=true;var mine=Debris.Live.Where(d=>d.name.StartsWith(n)).ToList();
                    float spread=mine.Count==0?0:mine.Max(d=>Vector3.ProjectOnPlane(d.transform.position-look,Vector3.up).magnitude);
                    float ahead=mine.Count==0?0:mine.Average(d=>Vector3.Dot(d.transform.position-look,me.forward));
                    lines.Add($"{n}: {pieces} pieces, spread {spread:F2} m after .45 s, average {ahead:F2} m on along the blow");
                    Ok(spread>.5f && spread<4 && ahead>-.05f,$"{n}: the pieces fly from the blow ({spread:F2} m out, {ahead:F2} m on along it)");
                }
                return shot==marks.Length;},400));
            steps.Enqueue(($"the {n} pieces are gone",()=>{
                bool gone=!Debris.Live.Any(d=>d && d.name.StartsWith(n));
                if(gone){Ok(true,$"{n}: every piece has sunk away within {Time.time-broke:F1} s");return true;}
                return false;},150));
        }
        steps.Enqueue(("a wall still rings",()=>{
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=me.position+me.forward;
            bool none=!Breakable.Strike(wall.GetComponent<Collider>(),wall.transform.position,me.forward,false);
            Ok(none,"a blow on a wall breaks nothing and is left to the wall's own sound");
            Object.Destroy(wall);return true;},2));
        steps.Enqueue(("too many pieces",()=>{
            for(int i=0;i<12;i++){var o=Object.Instantiate(Resources.Load<GameObject>("Breakables/Crate"),new Vector3(320+i*1.2f,0,320),Quaternion.identity);o.GetComponent<Breakable>().Break(o.transform.position,Vector3.forward);}
            Ok(Debris.Live.Count<=Debris.Limit,$"twelve crates at once leave at most {Debris.Limit} pieces live ({Debris.Live.Count})");
            return true;},2));
        steps.Enqueue(("save",()=>{
            var dir=Path.GetFullPath("Logs/Combat");Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir,"Breakables.png"),sheet.EncodeToPNG());File.WriteAllLines(Path.Combine(dir,"Breakables.txt"),lines);return true;},2));
    }
}
