using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase VIII items 52-56 and 155 (phase-x): how the standing sword and unarmed attacks move the whole body.
// Each move gets a row of seven keys from three-quarter view, a row at contact from front, rear and both sides
// plus three first-person frames, and measured numbers: hip turn, shoulder turn against the hips, weight shift,
// drop, head travel and planted-foot slip.
//   xw run AnimAudit.Run
[InitializeOnLoad]
public static class AnimAudit
{
    const string Key="AnimAudit.mode";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static CombatController c;static Inventory bag;static Health hp;static Transform me;static Animator body;
    static AnimAudit(){EditorApplication.update+=Tick;}
    public static void Run()=>Begin("run");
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
            if(!p){if(TrialWait.Overdue("AnimAudit.load",90f)){Ok(false,"no player");Finish(1);}return;}
            c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();me=p.transform;
            body=me.GetComponentInChildren<Animator>();
            Time.captureFramerate=30;frames=0;
            SessionState.SetString(Key,mode+"!");
            try{RunSteps();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");EditorApplication.Exit(code);}
    static ItemDefinition Def(string key)=>Resources.Load<ItemDefinition>("Loadout/"+key);

    const int W=220,H=260,Cols=7;
    static readonly float[] marks={.08f,.2f,.32f,.42f,.52f,.66f,.86f};
    const int ContactMark=4;
    static Texture2D sheet;static int row;static string set;
    static readonly List<string> lines=new();
    static void Blank(int rows)
    {
        sheet=new Texture2D(W*Cols,H*rows,TextureFormat.RGB24,false);
        var px=sheet.GetPixels32();for(int i=0;i<px.Length;i++)px[i]=new Color32(30,30,34,255);sheet.SetPixels32(px);
    }
    // Orthographic view from an angle about the body: 0 front, 180 rear, 90 its right, -90 its left, 50 three-quarter.
    static void Shot(float angle,int x,int y)
    {
        if(y>=sheet.height/H)return;
        var cam=new GameObject("Audit view").AddComponent<Camera>();
        cam.enabled=false;cam.orthographic=true;cam.orthographicSize=1.2f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.17f,.19f);
        var toward=Quaternion.Euler(0,angle,0)*me.forward;
        cam.transform.rotation=Quaternion.LookRotation(-toward+Vector3.down*.1f);
        cam.transform.position=me.position+Vector3.up*1.0f-cam.transform.forward*6;
        var rt=RenderTexture.GetTemporary(W,H,24);var last=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            sheet.ReadPixels(new Rect(0,0,W,H),x*W,sheet.height-(y+1)*H);sheet.Apply();}
        finally{cam.targetTexture=null;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(cam.gameObject);}
    }
    // A close view of one hand, from an angle about the forearm.
    static void HandShot(HumanBodyBones bone,float angle,int x,int y,float pitch=0)
    {
        if(y>=sheet.height/H)return;
        var hand=body.GetBoneTransform(bone);var mid=body.GetBoneTransform(bone==HumanBodyBones.RightHand?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal);
        var at=Vector3.Lerp(hand.position,mid.position,.6f);
        var cam=new GameObject("Hand view").AddComponent<Camera>();
        cam.enabled=false;cam.orthographic=true;cam.orthographicSize=.11f;cam.nearClipPlane=.01f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.17f,.19f);
        var toward=Quaternion.Euler(0,angle,0)*Quaternion.AngleAxis(-pitch,me.right)*me.forward;
        cam.transform.rotation=Quaternion.LookRotation(-toward);cam.transform.position=at+toward*.35f;cam.nearClipPlane=.2f;
        var rt=RenderTexture.GetTemporary(W,H,24);var last=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,W,H),x*W,sheet.height-(y+1)*H);sheet.Apply();}
        finally{cam.targetTexture=null;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(cam.gameObject);}
    }
    static void FirstPerson(int x,int y)
    {
        if(y>=sheet.height/H)return;
        var cam=Camera.main;if(!cam)return;
        var rt=RenderTexture.GetTemporary(W,H,24);var keep=cam.targetTexture;var last=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,W,H),x*W,sheet.height-(y+1)*H);sheet.Apply();}
        finally{cam.targetTexture=keep;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);}
    }

    // Measured over one move, in the body's own frame.
    sealed class Motion
    {
        public float hipLo=999,hipHi=-999,twistLo=999,twistHi=-999,shiftLo=999,shiftHi=-999,sideLo=999,sideHi=-999,dropLo=999,dropHi=-999,slip,slipL,slipR,headTravel,root;public Vector3? lastRoot;
        public Vector3? lastL,lastR,lastHead;
        public float Hip=>hipHi-hipLo;public float Twist=>twistHi-twistLo;public float Shift=>shiftHi-shiftLo;public float Side=>sideHi-sideLo;public float Drop=>dropHi-dropLo;
    }
    static float Yaw(Vector3 across)=>Vector3.SignedAngle(me.right,Vector3.ProjectOnPlane(across,Vector3.up),Vector3.up);
    static void Sample(Motion m)
    {
        var lt=body.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;var rt=body.GetBoneTransform(HumanBodyBones.RightUpperLeg).position;
        var ls=body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;var rs=body.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
        float hip=Yaw(rt-lt),shoulder=Yaw(rs-ls);
        m.hipLo=Mathf.Min(m.hipLo,hip);m.hipHi=Mathf.Max(m.hipHi,hip);
        float twist=Mathf.DeltaAngle(hip,shoulder);m.twistLo=Mathf.Min(m.twistLo,twist);m.twistHi=Mathf.Max(m.twistHi,twist);
        var pelvis=me.InverseTransformPoint(body.GetBoneTransform(HumanBodyBones.Hips).position);
        m.shiftLo=Mathf.Min(m.shiftLo,pelvis.z);m.shiftHi=Mathf.Max(m.shiftHi,pelvis.z);
        m.sideLo=Mathf.Min(m.sideLo,pelvis.x);m.sideHi=Mathf.Max(m.sideHi,pelvis.x);
        m.dropLo=Mathf.Min(m.dropLo,pelvis.y);m.dropHi=Mathf.Max(m.dropHi,pelvis.y);
        var head=me.InverseTransformPoint(body.GetBoneTransform(HumanBodyBones.Head).position);
        if(m.lastHead.HasValue)m.headTravel+=(head-m.lastHead.Value).magnitude;m.lastHead=head;
        // A foot on the floor should stay where it is planted.
        m.slipL+=Slip(ref m.lastL,Contact(true),m);if(m.lastRoot.HasValue)m.root+=Vector3.Distance(me.position,m.lastRoot.Value);m.lastRoot=me.position;
        m.slipR+=Slip(ref m.lastR,Contact(false),m);
    }
    static float Slip(ref Vector3? last,Vector3 foot,Motion m)
    {
        bool down=foot.y-me.position.y<.14f;float s=0;
        if(down && last.HasValue){var d=foot-last.Value;d.y=0;s=d.magnitude;m.slip+=s;}
        last=down?foot:null;return s;
    }
    // Where a foot touches: the ball when the heel is up, the ankle above the heel when it is flat.
    static Vector3 Contact(bool left)
    {
        var a=body.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot).position;var t=body.GetBoneTransform(left?HumanBodyBones.LeftToes:HumanBodyBones.RightToes);
        return t && t.position.y<a.y-.03f?t.position:a;
    }
    static float FootLow()=>Mathf.Min(body.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,body.GetBoneTransform(HumanBodyBones.RightFoot).position.y)-me.position.y;
    static readonly List<string> table=new();
    static void Move(string label,AttackDirection dir,bool heavy,bool chain,bool next=false)
    {
        int mark=0;bool began=false,queued=false;string id="";Motion m=null;int top=0;
        steps.Enqueue((label,()=>{
            if(!began)
            {
                if(!chain && (c.Attack!=null || !c.CanInteract))return false;
                if(chain && c.Attack==null && frames>20)return true;
                if(!chain){c.Aim(dir);c.Request(heavy);}
                began=c.Attack!=null;
                if(began){id=c.Attack.id;top=row;row+=2;m=new Motion();lines.Add($"rows {top}-{top+1}: {id}");}
                return false;
            }
            if(c.Attack==null || c.Attack.id!=id)return Report(id,m);
            Sample(m);
            float p=c.PoseProgress;
            while(mark<marks.Length && p>=marks[mark])
            {
                Shot(50,mark,top);
                if(mark==ContactMark){Shot(0,0,top+1);Shot(180,1,top+1);Shot(-90,2,top+1);Shot(90,3,top+1);}
                if(mark==1)FirstPerson(4,top+1);if(mark==ContactMark-1)FirstPerson(5,top+1);if(mark==5)FirstPerson(6,top+1);
                mark++;
            }
            if(next && !queued && p>.6f){queued=true;c.Request(false);}
            return false;},160));
    }
    // A move started by its own call and photographed over a fixed time.
    static void Timed(string label,Func<bool> start,float seconds,Action end)
    {
        float began=-1;int mark=0,top=0;
        steps.Enqueue((label,()=>{
            if(began<0)
            {
                if(frames<8 || !c.CanInteract)return false;
                if(!start()){if(frames<90)return false;Ok(false,label+" could not start"+(label.StartsWith("cast")?" ("+me.GetComponent<AbilityCaster>().Unusable(AbilityLibrary.Get(label.Substring(5)))+")":""));return true;}
                began=Time.time;top=row;row+=2;lines.Add($"rows {top}-{top+1}: {label}");return false;
            }
            float p=(Time.time-began)/seconds;
            while(mark<marks.Length && p>=marks[mark])
            {
                Shot(50,mark,top);
                if(mark==ContactMark){Shot(0,0,top+1);Shot(180,1,top+1);Shot(-90,2,top+1);Shot(90,3,top+1);}
                if(mark==1)FirstPerson(4,top+1);if(mark==ContactMark-1)FirstPerson(5,top+1);if(mark==5)FirstPerson(6,top+1);
                mark++;
            }
            if(p<1)return false;
            end?.Invoke();Ok(true,label+" photographed");return true;},400));
    }
    static bool Report(string id,Motion m)
    {
        if(m==null)return true;
        table.Add($"{set,-8} {id,-26} hips {m.Hip,5:0}  shoulders/hips {m.Twist,5:0}  forward {m.Shift*100,5:0}  side {m.Side*100,5:0}  drop {m.Drop*100,5:0}  head {m.headTravel*100,5:0}  slip L {m.slipL*100,4:0} R {m.slipR*100,4:0}  root {m.root*100,4:0}  feet y {FootLow(),5:0.000}");
        return true;
    }
    static void Save()
    {
        var dir=Path.GetFullPath("Logs/Combat/Anim");Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir,set+".png"),sheet.EncodeToPNG());
        File.WriteAllLines(Path.Combine(dir,set+".txt"),lines);
    }
    static void RunSteps()
    {
        steps.Enqueue(("stage",()=>{
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Audit floor";floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(30,1,30);
            var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.position=new Vector3(300,.05f,300);me.rotation=Quaternion.identity;cc.enabled=true;Physics.SyncTransforms();return true;},2));
        steps.Enqueue(("settle",()=>frames>20,25));
        hp.ConfigureState(900,900,false);
        foreach(var key in new[]{"Unarmed","Wayfarer"})
        {
            steps.Enqueue(("arm "+key,()=>{
                if(key=="Unarmed"){if(!c.Weapon)return c.CanInteract;if(frames==1)bag.Unequip(bag.items.FindIndex(i=>i.definition==c.Weapon));return false;}
                var d=Def(key);if(c.Weapon==d)return c.CanInteract;
                if(frames%15==1 && c.CanChangeGear){if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());bag.Equip(bag.items.FindIndex(i=>i.definition==d),GearSlot.MainHand);}
                return false;},240));
            steps.Enqueue(("sheet "+key,()=>{if(frames<15)return false;set=key;row=0;lines.Clear();Blank(22);
                Note($"{key}: style {c.Style.name}");return true;},30));
            Move(key+" combo 1",AttackDirection.None,false,false,true);
            Move(key+" combo 2",AttackDirection.None,false,true,true);
            Move(key+" combo 3",AttackDirection.None,false,true,true);
            Move(key+" combo 4",AttackDirection.None,false,true);
            Move(key+" heavy",AttackDirection.None,true,false);
            foreach(var d in new[]{AttackDirection.Left,AttackDirection.Right,AttackDirection.High,AttackDirection.Low,AttackDirection.Thrust})
                Move(key+" "+d,d,false,false);
            foreach(var before in new[]{true,false})
            steps.Enqueue(("hands "+key+(before?" before":""),()=>{
                DungeonGait.PhaseVIIFist=before;
                if(frames<2)return false;
                // The striking hand at full reach, where nothing hides it: the opening blow at contact.
                if(c.Attack==null){if(c.CanInteract && frames<60)c.Request(false);return frames>100;}
                if(c.PoseProgress<.44f)return false;
                var lead=body.GetBoneTransform(HumanBodyBones.LeftHand).position;var rear=body.GetBoneTransform(HumanBodyBones.RightHand).position;
                var hand=me.InverseTransformPoint(lead).z>me.InverseTransformPoint(rear).z?HumanBodyBones.LeftHand:HumanBodyBones.RightHand;
                Debug.Log($"X FIST {(before?"before":"after")} {c.Attack.id} apart left {DungeonGait.FistApart[0]:0.0} right {DungeonGait.FistApart[1]:0.0}");
                lines.Add($"row {row}: {(before?"Phase VII fist, ":"")}{c.Attack.id} {hand} at contact from front, its right, its left, rear, above-front, above-right, below");
                HandShot(hand,0,0,row);HandShot(hand,90,1,row);HandShot(hand,-90,2,row);HandShot(hand,180,3,row);HandShot(hand,20,4,row,50);HandShot(hand,110,5,row,50);HandShot(hand,40,6,row,-50);
                row++;return true;},160));
            steps.Enqueue(("save "+key,()=>{Save();return true;},2));
        }
        // Defence and magic (item 155): guard, the four dodges and two spells, timed rather than by attack progress.
        steps.Enqueue(("defence sheet",()=>{
            if(c.Weapon){if(frames%15==1 && c.CanChangeGear)bag.Unequip(bag.items.FindIndex(i=>i.definition==c.Weapon));return false;}
            if(!c.CanInteract || frames<15)return false;
            set="Defence";row=0;lines.Clear();Blank(14);
            AbilityCaster.AnyScene=true;CharacterSkills.Learn("arcane_bolt",out _);CharacterSkills.Learn("healing_light",out _);return true;},240));
        Timed("guard",()=>{c.Guard(true);return true;},.6f,()=>c.Guard(false));
        foreach(var d in new[]{(new Vector2(0,1),"forward"),(new Vector2(-1,0),"left"),(new Vector2(1,0),"right"),(new Vector2(0,-1),"back")})
            Timed("dodge "+d.Item2,()=>c.Dodge(d.Item1),CombatTuning.Live.dodgeSeconds+CombatTuning.Live.dodgeRecovery,null);
        foreach(var id in new[]{"arcane_bolt","healing_light"})
            Timed("cast "+id,()=>{var a=AbilityLibrary.Get(id);c.RestoreMana(999);if(id=="healing_light")hp.ConfigureState(900,400,false);return me.GetComponent<AbilityCaster>().CastFor(a);},AbilityLibrary.Get(id).castTime+.5f,null);
        steps.Enqueue(("save defence",()=>{Save();return true;},2));
        steps.Enqueue(("table",()=>{
            foreach(var t in table)Note(t);
            File.WriteAllLines(Path.GetFullPath("Logs/Combat/Anim/Motion.txt"),table);
            Ok(table.Count>=18,$"every standing attack measured ({table.Count})");
            return true;},2));
    }
}
