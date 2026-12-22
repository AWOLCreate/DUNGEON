using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase VIII help (phase-x): the six later weapon families held and swung as themselves.
//   xw run ArmsCheck.Measure / ArmsCheck.Run
[InitializeOnLoad]
public static class ArmsCheck
{
    const string Key="ArmsCheck.mode";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static CombatController c;static Inventory bag;static Health hp;static Transform me;
    static ArmsCheck(){EditorApplication.update+=Tick;}
    public static void Measure()=>Begin("measure");
    public static void Run()=>Begin("run");
    public static void Reach()=>Begin("reach");
    // Gives the six families their own swing sounds and the bow its loose, without rebuilding their models.
    public static void Sounds()
    {
        AssetDatabase.Refresh();
        foreach(var key in DungeonFixtures.Armory)
        {
            var d=Def(key);
            PhaseIXArmoryBuild.Cue(d.moveset,key);
            if(key=="Longbow"){d.sound=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Resonance/Arms/BowLoose_0.wav");EditorUtility.SetDirty(d);}
            Debug.Log($"X note {key}: {string.Join(", ",new[]{d.moveset.heavy}.Concat(d.moveset.combo).Select(a=>a.id+"="+a.swingCue))} sound {(d.sound?d.sound.name:"none")}");
        }
        AssetDatabase.SaveAssets();
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    static void Begin(string mode)
    {
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Note(string s)=>Debug.Log("X note "+s);
    static void Tick()
    {
        var mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(!mode.EndsWith("!"))
        {
            var p=Object.FindAnyObjectByType<PlayerAttack>();
            if(!p){if(TrialWait.Overdue("ArmsCheck.load",90f)){Ok(false,"no player");Finish(1);}return;}
            c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();me=p.transform;
            Time.captureFramerate=30;frames=0;
            SessionState.SetString(Key,mode+"!");
            try{if(mode=="measure")MeasureSteps();else if(mode=="reach")ReachSteps();else RunSteps();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");EditorApplication.Exit(code);}
    static ItemDefinition Def(string key)=>Resources.Load<ItemDefinition>("Loadout/"+key);
    static void Wield(string key,string label)
    {
        steps.Enqueue((label,()=>{
            var d=Def(key);
            if(c.Weapon==d)return c.CanInteract;
            if(frames==1){if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());bag.Equip(bag.items.FindIndex(i=>i.definition==d),GearSlot.MainHand);}
            return false;},90));
    }
    static string V(Vector3 v)=>$"({v.x:0.000},{v.y:0.000},{v.z:0.000})";
    static void MeasureSteps()
    {
        steps.Enqueue(("settle",()=>frames>20,25));
        foreach(var key in new[]{"Sword"}.Concat(DungeonFixtures.Armory))
        {
            Wield(key,"wield "+key);
            steps.Enqueue(("measure "+key,()=>{
                if(frames<15)return false;
                var a=me.GetComponentInChildren<Animator>();
                var hand=a.GetBoneTransform(HumanBodyBones.RightHand);var lhand=a.GetBoneTransform(HumanBodyBones.LeftHand);
                var model=c.Contact.Model;var d=c.Weapon;
                var b=model.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((x,y)=>{x.Encapsulate(y);return x;});
                // Extent of the model along its own up axis, in metres from the grip point.
                float lo=float.MaxValue,hi=float.MinValue;
                foreach(var mf in model.GetComponentsInChildren<MeshFilter>())
                    foreach(var v in mf.sharedMesh.vertices){var w=mf.transform.TransformPoint(v);float along=Vector3.Dot(w-model.position,model.up);lo=Mathf.Min(lo,along);hi=Mathf.Max(hi,along);}
                Note($"{key}: up in hand {V(hand.InverseTransformDirection(model.up))} fwd in hand {V(hand.InverseTransformDirection(model.forward))} grip in hand {V(hand.InverseTransformPoint(model.position))} along up {lo:0.000}..{hi:0.000} sweep {d.sweepStart:0.00}..{d.sweepEnd:0.00} paired {d.paired} stance {c.Style.stance} guard {c.Style.guard}");
                Note($"{key}: hand rot rel root {hand.rotation.eulerAngles} root {me.rotation.eulerAngles} hand pos rel root {V(me.InverseTransformPoint(hand.position))} lhand {V(me.InverseTransformPoint(lhand.position))} scale {hand.lossyScale.x:0.000}");
                return true;},40));
        }
    }
    const int W=220,H=260,Cols=7;
    static readonly float[] marks={.12f,.27f,.38f,.47f,.56f,.68f,.84f};
    static Texture2D sheet;static int cell;static string family;
    static readonly List<string> rows=new();
    static float maxGap,worstAim;static string worstAt;
    static void Shot()
    {
        var cam=new GameObject("Arms view").AddComponent<Camera>();
        cam.enabled=false;cam.orthographic=true;cam.orthographicSize=1.05f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.17f,.19f);
        var toward=Quaternion.Euler(0,50,0)*me.forward;
        cam.transform.rotation=Quaternion.LookRotation(-toward+Vector3.down*.1f);
        cam.transform.position=me.position+Vector3.up*1.0f-cam.transform.forward*6;cam.orthographicSize=1.2f;
        var rt=RenderTexture.GetTemporary(W,H,24);var last=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            int x=cell%Cols,y=cell/Cols;
            sheet.ReadPixels(new Rect(0,0,W,H),x*W,sheet.height-(y+1)*H);sheet.Apply();cell++;}
        finally{cam.targetTexture=null;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(cam.gameObject);}
    }
    static void Measure(string at)
    {
        var hold=me.GetComponent<WeaponHold>();var g=WeaponHold.For(c);
        if(!hold || g==null)return;
        if(g.kind==WeaponHold.Kind.TwoHands){maxGap=Mathf.Max(maxGap,hold.OffGap);if(hold.OffGap>.05f)Note($"{family} gap {hold.OffGap*100:0} cm at {at} path {hold.Path} w {hold.Authored:0.00}");}
        if(hold.Path!="clip" && hold.Authored>.95f){float aim=Vector3.Angle(c.Contact.Model.up,hold.WantedDir);if(aim>worstAim){worstAim=aim;worstAt=at+" "+hold.Path;}}
    }
    static void Save()
    {
        var dir=Path.GetFullPath("Logs/Combat/Arms");Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir,family+".png"),sheet.EncodeToPNG());
        File.WriteAllLines(Path.Combine(dir,family+".txt"),rows);
    }
    static void Move(bool heavy,string label,bool first,bool queue)
    {
        int mark=0;bool began=false,queued=false;string id="";
        steps.Enqueue((label,()=>{
            if(!began)
            {
                if(first && (c.Attack!=null || !c.CanInteract))return false;
                if(!first && c.Attack==null && frames>20)return true;
                if(first && c.Attack==null)c.Request(heavy);
                began=c.Attack!=null;
                if(began){id=c.Attack.id;rows.Add($"row {cell/Cols}: {id}");}
                return false;
            }
            if(c.Attack==null)return true;
            if(c.Attack.id!=id)return true;
            float p=c.PoseProgress;
            while(mark<marks.Length && p>=marks[mark]){Measure($"{id}@{marks[mark]:0.00}");Shot();mark++;}
            if(queue && !queued && p>.6f){queued=true;c.Request(false);}
            if(mark>=marks.Length && !queue)return c.Attack==null;
            return false;},150));
        steps.Enqueue(("pad "+label,()=>{while(cell%Cols!=0)cell++;return true;},2));
    }
    static void ReachSteps()
    {
        steps.Enqueue(("settle",()=>frames>20,25));
        foreach(var key in new[]{"Spear","Warhammer"})
        {
            Wield(key,"wield "+key);
            steps.Enqueue(("wait "+key,()=>frames>15,20));
            bool began=false;
            steps.Enqueue(("probe "+key,()=>{
                if(!began){c.Request(false);began=c.Attack!=null;return false;}
                if(c.Attack==null)return true;
                var m=c.Contact.Model;var h=me.GetComponent<WeaponHold>();
                var tip=me.InverseTransformPoint(m.TransformPoint(Vector3.up*c.Weapon.sweepEnd));
                var root=me.InverseTransformPoint(m.TransformPoint(Vector3.up*c.Weapon.sweepStart));
                Note($"{key} {c.Attack.id} p {c.PoseProgress:0.00} {c.Phase} path {h?.Path} w {h?.Authored:0.00} tip {V(tip)} near {V(root)} miss {h?.Reached:0.00} reason {c.Contact.Reason}");
                return false;},120));
        }
    }
    static void RunSteps()
    {
        steps.Enqueue(("stage",()=>{
            // An empty floor far from the lab, so nothing stands between the camera and the body.
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Arms floor";floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(30,1,30);
            var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.position=new Vector3(300,.05f,300);me.rotation=Quaternion.identity;cc.enabled=true;Physics.SyncTransforms();return true;},2));
        steps.Enqueue(("settle",()=>frames>20,25));
        hp.ConfigureState(900,900,false);
        foreach(var key in DungeonFixtures.Armory)
        {
            Wield(key,"wield "+key);
            steps.Enqueue(("sheet "+key,()=>{family=key;cell=0;rows.Clear();maxGap=0;worstAim=0;worstAt="";sheet=new Texture2D(W*Cols,H*6,TextureFormat.RGB24,false);
                var px=sheet.GetPixels32();for(int i=0;i<px.Length;i++)px[i]=new Color32(30,30,34,255);sheet.SetPixels32(px);return true;},2));
            steps.Enqueue(("stance "+key,()=>{if(frames<20)return false;var h=me.GetComponent<WeaponHold>();
                Ok(h && h.Path=="stance",$"{key}: held in a stance of its own ({(h?h.Path:"none")})");Ok(h && h.Bent<12,$"{key}: the hands run on from the forearms in the stance (bent {(h?h.Bent:0):0} degrees)");rows.Add("row 0: stance, guard"+(key=="Longbow"?", drawing, full draw":""));Measure("stance");Shot();return true;},40));
            steps.Enqueue(("guard "+key,()=>{c.Guard(true);if(frames<12)return false;Measure("guard");{var h=me.GetComponent<WeaponHold>();Ok(h && h.Bent<12,$"{key}: ...and on guard (bent {(h?h.Bent:0):0} degrees)");}Shot();c.Guard(false);return true;},30));
            steps.Enqueue(("unguard "+key,()=>frames>12,15));
            if(key=="Longbow")
            {
                steps.Enqueue(("draw",()=>{
                    if(frames==1){var arrow=Def("Arrow");bag.AddItem(arrow.Create(20));WeaponArts.Draw(c,true);}
                    var a=WeaponArts.Of(c);
                    if(frames==14){Shot();}
                    if(frames==45){Shot();var h=me.GetComponent<WeaponHold>();Ok(a && a.Drawing && h.Path=="draw",$"the bow is raised and drawn ({h.Path}, charge {(a?a.Charge:0):0.00})");WeaponArts.Draw(c,false);return true;}
                    return false;},60));
                steps.Enqueue(("loose",()=>frames>30,35));
            }
            else
            {
                steps.Enqueue(("pad",()=>{while(cell%Cols!=0)cell++;return true;},2));
                Move(false,key+" light 1",true,true);Move(false,key+" light 2",false,true);Move(false,key+" light 3",false,false);
                Move(true,key+" heavy",true,false);
            }
            steps.Enqueue(("first person "+key,()=>{
                // What the player sees of it: the game camera, in the stance.
                if(frames<10)return false;
                var cam=Camera.main;if(!cam)return true;
                var rt=RenderTexture.GetTemporary(W*2,H,24);var keep=cam.targetTexture;var last=RenderTexture.active;
                try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;while(cell%Cols!=0)cell++;int y=cell/Cols;if(y<6){sheet.ReadPixels(new Rect(0,0,W*2,H),0,sheet.height-(y+1)*H);sheet.Apply();rows.Add($"row {y}: first person");}cell+=Cols;}
                finally{cam.targetTexture=keep;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);}
                return true;},20));
            steps.Enqueue(("report "+key,()=>{
                var g=WeaponHold.For(c);
                if(key!="Longbow")Ok(c.Style.heavy.swingCue!="" && c.Style.combo.All(a=>a.swingCue!="" && Resources.Load<AudioClip>("Resonance/Arms/"+a.swingCue+"_0")) && Resources.Load<AudioClip>("Resonance/Arms/"+c.Style.heavy.swingCue+"_0") && c.Style.heavy.swingCue!=c.Style.combo[0].swingCue,$"{key}: swings with sounds of its own ({c.Style.combo[0].swingCue}, heavy {c.Style.heavy.swingCue})");
                else Ok(c.Weapon.sound && c.Weapon.sound.name.StartsWith("BowLoose"),"Longbow: looses with a twang of its own");
                if(g.kind==WeaponHold.Kind.TwoHands)Ok(maxGap<.05f,$"{key}: the off hand stays on the haft (largest gap {maxGap*100:0.0} cm)");
                if(key!="Longbow" && key!="Dagger")Ok(worstAim<20,$"{key}: the weapon follows its authored path (worst {worstAim:0} degrees at {worstAt})");
                Save();return true;},2));
        }
    }
}
