using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The wading walk (DungeonGait, "Wading"), walked through the Drowned Cathedral's deepest basin and photographed (Logs/Combat/Wade/*.png).
//   -executeMethod WadeCheck.Run        prints "WADE results N checks, M failures"
[InitializeOnLoad]
public static class WadeCheck
{
    const string Key="Wade.Check",Out="Logs/Combat/Wade/";
    static IEnumerator<object> job;static int count,errors,frame=-1;static float started;static readonly HashSet<string> faults=new();
    static WadeCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"WADE PASS ":"WADE FAIL ")+what);}
    public static void Run()
    {
        SessionState.SetBool(Key,true);SessionState.SetInt("Kista.Seed",7);SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Heard(string text,string stack,LogType kind){if((kind==LogType.Exception || kind==LogType.Error) && !stack.Contains("UnityEditor.Search"))faults.Add(text.Length>160?text[..160]:text);}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;frame=Time.frameCount;
        try
        {
            Time.captureFramerate=60;if(started==0){started=Time.realtimeSinceStartup;Application.logMessageReceived+=Heard;}
            if(Time.realtimeSinceStartup-started>300)throw new TimeoutException("the check ran out of time");
            job??=Play();if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);Ok(false,"the check threw "+e.Message);}
        Application.logMessageReceived-=Heard;Ok(faults.Count==0,"nothing went wrong in the log ("+string.Join("; ",faults)+")");
        Time.captureFramerate=0;CathedralTide.Force=-1;SessionState.EraseBool(Key);SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        Debug.Log($"WADE results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){float u=Time.time+s;while(Time.time<u)yield return null;}
    static void Shot(string name,Vector3 eye,Vector3 look)
    {
        Directory.CreateDirectory(Out);var cam=new GameObject("Eye").AddComponent<Camera>();if(Camera.main)cam.CopyFrom(Camera.main);cam.enabled=false;cam.fieldOfView=42;cam.nearClipPlane=.05f;cam.cullingMask=~0;cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
        var lamp=new GameObject("Lamp").AddComponent<Light>();lamp.type=LightType.Point;lamp.range=14;lamp.intensity=4;lamp.color=new Color(1,.86f,.7f);lamp.transform.position=eye+cam.transform.right*.8f+cam.transform.up*.9f;
        const int w=720,h=900;var target=RenderTexture.GetTemporary(w,h,24);cam.targetTexture=target;cam.Render();RenderTexture.active=target;var t=new Texture2D(w,h,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,w,h),0,0);t.Apply();RenderTexture.active=null;File.WriteAllBytes(Out+name+".png",t.EncodeToPNG());
        cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(t);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(lamp.gameObject);
    }
    static IEnumerator<object> Play()
    {
        for(float lim=Time.realtimeSinceStartup+90;!(KistaWorld.Live && DungeonParty.Local<PlayerAttack>());){if(Time.realtimeSinceStartup>lim){Ok(false,"no world or no player");yield break;}yield return null;}
        var world=KistaWorld.Live;var root=world.transform.parent;var at0=world.transform.position;Object.DestroyImmediate(world.gameObject);
        world=KistaWorld.Create(root,at0,Resources.LoadAll<DestinationDefinition>("World").First(d=>d.id=="cathedral"));var me=DungeonParty.Local<PlayerAttack>();me.GetComponent<Health>().Invulnerable=true;
        CathedralTide.Force=1;foreach(var _ in Wait(1.5f))yield return null;
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.DestroyImmediate(m.gameObject);
        if(TrapDirector.Live)foreach(var t in TrapDirector.Live.Placed.ToArray())if(t)t.gameObject.SetActive(false);
        me.GetComponent<ThirdPersonAnimationTest>()?.SetThirdPerson(true);
        var pad=me.GetComponent<StarterAssetsInputs>();var cc=me.GetComponent<CharacterController>();var combat=me.GetComponent<CombatController>();var live=me.GetComponent<LiveCharacterAnimation>();
        var rig=me.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").GetComponent<Animator>();Transform B(HumanBodyBones b)=>rig.GetBoneTransform(b);
        void Level(float to){CathedralTide.Force=to;foreach(var q in CathedralTide.Live.Pools)q.surface=q.At(to);}
        Level(1);
        // The longest straight walk with one depth of water over it.
        Vector3 from=default,dir=default;float best=0;
        foreach(var q in CathedralTide.Live.Pools)foreach(var way in new[]{q.floor.forward,q.floor.right,-q.floor.forward,-q.floor.right})for(float x=-q.half.x+1;x<q.half.x;x+=1)for(float z=-q.half.y+1;z<q.half.y;z+=1)
        {
            var a=q.floor.TransformPoint(new Vector3(x,-q.cut+.1f,z));float n=0,deep=0;
            for(;n<9;n+=.5f){var b=a+way*n;if(!Physics.Raycast(b+Vector3.up*1.2f,Vector3.down,out var hit,1.6f,~0,QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y-(a.y-.1f))>.06f || Physics.CheckSphere(b+Vector3.up*1f,.45f,~0,QueryTriggerInteraction.Ignore))break;deep=CathedralTide.DepthAt(hit.point+Vector3.up*.02f);}
            float score=n>=6?6+deep*4:n;if(score>best){best=score;from=a;dir=way;}
        }
        Ok(best>6,$"there is a basin to walk through (score {best:0.0})");if(best<=6)yield break;
        void Put(){cc.enabled=false;me.transform.SetPositionAndRotation(from+Vector3.up*.05f,Quaternion.LookRotation(dir));cc.enabled=true;Physics.SyncTransforms();}
        var across=Vector3.Cross(Vector3.up,dir);
        var bag=me.GetComponent<Inventory>();
        for(int i=0;i<bag.items.Count;i++)if(bag.items[i].equipped && (bag.items[i].definition.slot==GearSlot.MainHand || bag.items[i].definition.slot==GearSlot.OffHand))bag.Unequip(i);
        bag.bonusMaxWeight+=200;
        void Arm(string path){var d=Resources.Load<ItemDefinition>(path);bag.AddItem(d.Create());bag.Equip(bag.items.FindIndex(i=>i.definition==d),d.slot);}
        // Whatever greets a new character stands over the keys; here nobody is there to close it.
        var menu=typeof(CombatController).GetProperty("MenuOpen");menu.SetValue(combat,false);
        float dryKnee=0,dryPitch=0;
        // Dry, to the shin, to the thigh, to the chest.
        foreach(var (name,tide,sprint,armed) in new[]{("0-dry",-1f,false,false),("1-shallow",.25f,false,false),("2-thigh",.6f,false,false),("3-chest",.8f,false,false),("3b-chin",1f,false,false),("4-chin-hurry",1f,true,false),("5-chin-armed",1f,false,true),("6-chin-two",1f,false,true)})
        {
            if(tide<0){foreach(var q in CathedralTide.Live.Pools)q.surface=-q.cut-1;CathedralTide.Force=0;foreach(var q in CathedralTide.Live.Pools)q.hold=-q.cut-1;}else{foreach(var q in CathedralTide.Live.Pools)q.hold=null;Level(tide);}
            Put();pad.MoveInput(Vector2.zero);pad.SprintInput(false);foreach(var _ in Wait(1.2f))yield return null;
            if(armed){Arm(name.EndsWith("two")?"Loadout/Greatsword":"Loadout/Wayfarer");foreach(var _ in Wait(1.5f))yield return null;}
            float depth=CathedralTide.DepthAt(me.transform.position);
            float gap0=(B(HumanBodyBones.LeftHand).position-B(HumanBodyBones.RightHand).position).magnitude,gap=0,head=9,knee=0,lift=0,low=9,slide=0,hand=9,pitch=0,jump=0;int n=0,held=0;Vector3[] was=new Vector3[2];Quaternion[] arm={B(HumanBodyBones.LeftUpperArm).rotation,B(HumanBodyBones.RightUpperArm).rotation};int shots=0;
            if(tide>=0)Shot(name+"-stand",me.transform.position-dir*.5f+across*3+Vector3.up*1.6f,me.transform.position+Vector3.up*.95f);
            pad.MoveInput(Vector2.up);pad.SprintInput(sprint);float t0=Time.time;
            while(Time.time<t0+2.05f)
            {
                yield return null;pad.MoveInput(Vector2.up);menu.SetValue(combat,false);if(Time.time<t0+.9f){arm[0]=B(HumanBodyBones.LeftUpperArm).rotation;arm[1]=B(HumanBodyBones.RightUpperArm).rotation;continue;}
                n++;float floor=Physics.RaycastAll(me.transform.position+Vector3.up,Vector3.down,2,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(me.transform)).Select(h=>h.point.y).DefaultIfEmpty(me.transform.position.y).Max();int f=0;
                foreach(var b in new[]{HumanBodyBones.LeftToes,HumanBodyBones.RightToes})
                {
                    var ball=B(b).position;float up=ball.y-floor;lift=Mathf.Max(lift,up);low=Mathf.Min(low,up);
                    if(up<.045f && was[f]!=default && was[f].y-floor<.045f){slide+=Vector3.ProjectOnPlane(ball-was[f],Vector3.up).magnitude/Time.deltaTime;held++;}
                    was[f++]=ball;
                }
                head=Mathf.Min(head,B(HumanBodyBones.Head).position.y-floor);knee=Mathf.Max(knee,Mathf.Max(B(HumanBodyBones.LeftLowerLeg).position.y,B(HumanBodyBones.RightLowerLeg).position.y)-floor);
                gap=Mathf.Max(gap,(B(HumanBodyBones.LeftHand).position-B(HumanBodyBones.RightHand).position).magnitude);
                hand=Mathf.Min(hand,Mathf.Min(B(HumanBodyBones.LeftHand).position.y,B(HumanBodyBones.RightHand).position.y)-floor);
                pitch+=Vector3.SignedAngle(Vector3.up,Vector3.ProjectOnPlane(B(HumanBodyBones.Neck).position-B(HumanBodyBones.Hips).position,across),across);
                int k=0;foreach(var b in new[]{HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm}){var q=B(b).rotation;jump=Mathf.Max(jump,Quaternion.Angle(q,arm[k]));arm[k++]=q;}
                if(shots<4 && Mathf.Repeat(live.GaitPhase-shots*.25f,1)<.06f){Shot($"{name}-walk{shots}",me.transform.position+dir*(shots==3?3:.2f)+across*(shots==3?.6f:3)+Vector3.up*1.6f,me.transform.position+Vector3.up*.95f);shots++;}
            }
            pitch/=n;float pace=Vector3.ProjectOnPlane(cc.velocity,Vector3.up).magnitude;
            Debug.Log($"WADE note {name}: water {depth:0.00} m, pace {pace:0.00} m/s , wade {live.Gait.WadeShown:0.00}, knees {knee*100:0.0}, head joint {head:0.00}, toes lifted {lift*100:0.0} cm and as low as {low*100:0.0}, lean {pitch:0.0}, lowest hand {hand:0.00} m, planted foot moves {(held>0?slide/held:0):0.00} m/s over {held}, arm turns {jump:0.0} deg in a frame");
            Ok(low>.0f,$"{name}: no foot goes through the floor ({low*100:0.0} cm)");
            Ok(jump<16,$"{name}: the arms never jump ({jump:0.0} degrees in a frame)");
            if(tide<0){dryKnee=knee;dryPitch=pitch;Ok(live.Gait.WadeShown<.01f,"on a dry floor nothing of the wade shows");}
            else if(depth>.3f)
            {
                Ok(knee>dryKnee+.02f,$"{name}: the knees come higher than on a dry floor ({knee*100:0.0} against {dryKnee*100:0.0} cm)");Ok(head+.13f>depth+.08f,$"{name}: the eyes stay well over the water ({head+.13f:0.00} over {depth:0.00} m)");
                if(name.EndsWith("two"))Ok(combat.HeldTwoHanded && gap<gap0+.03f,$"{name}: both hands keep their grip (apart {gap:0.00} m walking, {gap0:0.00} standing)");
                if(depth>1.05f){if(name.EndsWith("two"))Ok(hand>depth-.14f,$"{name}: the weapon is held at the top of the water ({hand:0.00} at {depth:0.00} m)");else if(!armed)Ok(hand>depth,$"{name}: both hands are clear of the water ({hand:0.00} over {depth:0.00} m)");if(!armed && depth<1)Ok(pitch>dryPitch+1,$"{name}: the body leans into it ({pitch:0.0} against {dryPitch:0.0} degrees)");}
            }
        }
        pad.MoveInput(Vector2.zero);pad.SprintInput(false);
    }
}
