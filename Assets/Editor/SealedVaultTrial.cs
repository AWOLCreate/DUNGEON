using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The sealed vault tried in play and photographed (Logs/Combat/Vault/*.png): in plain gray, then where it stands in a hall.
//   -executeMethod SealedVaultTrial.Run [-place kista|hollowdeep|cathedral]        prints "VAULT results N checks, M failures"
[InitializeOnLoad]
public static class SealedVaultTrial
{
    const string Key="Vault.Trial",Out="Logs/Combat/Vault/";
    static IEnumerator<object> job;static int count,errors,frame=-1;static float started;static readonly HashSet<string> faults=new();
    static SealedVaultTrial(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"VAULT PASS ":"VAULT FAIL ")+what);}
    public static void Run()
    {
        var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-place");SessionState.SetString(Key+".Place",i>0?a[i+1]:"kista");
        SessionState.SetBool(Key,true);SessionState.SetInt("Kista.Seed",7);SessionState.SetString("Dungeon.Objective.Force","none");SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;frame=Time.frameCount;
        try
        {
            Time.captureFramerate=30;if(started==0){started=Time.realtimeSinceStartup;Application.logMessageReceived+=Heard;}
            if(Time.realtimeSinceStartup-started>420)throw new TimeoutException("the trial ran out of time");
            job??=Trial();if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);Ok(false,"the trial threw "+e.Message);}
        Application.logMessageReceived-=Heard;Ok(faults.Count==0,"nothing went wrong in the log ("+string.Join("; ",faults)+")");Time.captureFramerate=0;
        foreach(var k in new[]{Key})SessionState.EraseBool(k);SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Objective.Force");SessionState.EraseString("Dungeon.Modifiers.Force");
        ExpeditionObjectives.StorageKey="Dungeon.Objective";GuildStanding.StorageKey=standing;
        Debug.Log($"VAULT results {count} checks, {errors} failures");int bad=errors;job=null;count=errors=0;started=0;if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);else EditorApplication.ExitPlaymode();
    }
    static string standing;
    static void Heard(string text,string stack,LogType kind){if((kind==LogType.Exception || kind==LogType.Error) && !stack.Contains("UnityEditor.Search") && !text.StartsWith("VAULT"))faults.Add(text.Length>160?text[..160]:text);}
    static IEnumerable<object> Wait(float s){float u=Time.time+s;while(Time.time<u)yield return null;}
    static void Shot(string name,Vector3 eye,Vector3 look,float wide,float torch,Color? back=null)
    {
        System.IO.Directory.CreateDirectory(Out);
        var cam=new GameObject("Observer").AddComponent<Camera>();if(Camera.main)cam.CopyFrom(Camera.main);cam.enabled=false;cam.fieldOfView=wide;cam.nearClipPlane=.05f;cam.cullingMask=~0;cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
        if(back is {} c){cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=c;}
        Light lamp=null;if(torch>0){lamp=new GameObject("Torch").AddComponent<Light>();lamp.type=LightType.Point;lamp.range=12;lamp.intensity=torch;lamp.color=new Color(1,.7f,.42f);lamp.transform.position=eye+cam.transform.right*.45f+cam.transform.up*.1f;}
        const int w=1200,h=1200;var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,4);var tex=new Texture2D(w,h,TextureFormat.RGB24,false);var last=RenderTexture.active;
        cam.targetTexture=target;cam.Render();RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();System.IO.File.WriteAllBytes(Out+name+".png",tex.EncodeToPNG());
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(tex);Object.DestroyImmediate(cam.gameObject);if(lamp)Object.DestroyImmediate(lamp.gameObject);
    }
    static IEnumerator<object> Trial()
    {
        standing=GuildStanding.StorageKey;GuildStanding.StorageKey="Vault.Trial.Guild";ExpeditionObjectives.StorageKey="Vault.Trial.Objective";
        for(float lim=Time.realtimeSinceStartup+90;!(KistaWorld.Live && DungeonParty.Local<PlayerAttack>());){if(Time.realtimeSinceStartup>lim){Ok(false,"no world or no player");yield break;}yield return null;}
        string place=SessionState.GetString(Key+".Place","kista");var world=KistaWorld.Live;var me=DungeonParty.Local<PlayerAttack>();
        if(place!="kista")
        {
            var root=world.transform.parent;var at0=world.transform.position;Object.DestroyImmediate(world.gameObject);
            world=KistaWorld.Create(root,at0,Resources.LoadAll<DestinationDefinition>("World").First(d=>d.id==place));me=DungeonParty.Local<PlayerAttack>();
        }
        me.GetComponent<Health>().Invulnerable=true;foreach(var _ in Wait(1.5f))yield return null;
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.DestroyImmediate(m.gameObject);
        if(TrapDirector.Live)foreach(var t in TrapDirector.Live.Placed.ToArray())if(t)t.gameObject.SetActive(false);
        foreach(var r in me.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;

        // ---- Plain gray, by itself, high above the halls
        if(place=="kista")
        {
            var there=new Vector3(0,400,0);var stage=new GameObject("Stage").transform;stage.position=there;
            var clay=new Material(Shader.Find("Universal Render Pipeline/Lit"));clay.SetColor("_BaseColor",new Color(.5f,.5f,.5f));clay.SetFloat("_Smoothness",.35f);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.SetParent(stage,false);floor.GetComponent<Renderer>().sharedMaterial=clay;
            void Lamp(Vector3 at,float power,float range){var l=new GameObject("L").AddComponent<Light>();l.type=LightType.Point;l.transform.SetParent(stage,false);l.transform.localPosition=at;l.range=range;l.intensity=power;l.shadows=LightShadows.Soft;}
            Lamp(new Vector3(-2.6f,3.4f,3.2f),9,12);Lamp(new Vector3(3.2f,2.2f,2f),3.5f,10);Lamp(new Vector3(1,3.5f,-3.4f),6,12);
            var copy=Object.Instantiate(Resources.Load<GameObject>("Objectives/Vault/SealedVault"),there,Quaternion.identity,stage).GetComponent<SealedVault>();copy.enabled=false;copy.GetComponent<LODGroup>().ForceLOD(0);
            foreach(var r in copy.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(_=>clay).ToArray();
            var bg=new Color(.09f,.1f,.11f);Vector3 eye=there+new Vector3(-1.5f,2.1f,3.6f),mid=there+new Vector3(0,1.05f,0);
            copy.Set(3,false);yield return null;Shot("gray-1-closed",eye,mid,38,0,bg);Shot("gray-2-face",there+new Vector3(-.4f,1.2f,2.1f),there+new Vector3(0,.85f,.5f),42,0,bg);
            copy.Restore(there+new Vector3(0,1.1f,1.6f));while(copy.Clock<2.2f)copy.Step(1/60f);Shot("gray-3-gears",there+new Vector3(-.4f,1.2f,2.1f),there+new Vector3(0,.85f,.5f),42,0,bg);
            while(copy.Clock<4.6f)copy.Step(1/60f);Shot("gray-4-half",eye+Vector3.up*.3f,mid,40,0,bg);
            while(!copy.Open)copy.Step(1/60f);Shot("gray-5-open",eye+Vector3.up*.4f,mid,42,0,bg);
            float d0=copy.Drive;for(int k=0;k<60;k++)copy.Step(1/60f);Ok(copy.Drive>d0+8,"once open the clockwork goes on turning ("+(copy.Drive-d0).ToString("0")+" degrees a second)");
            copy.GetComponent<LODGroup>().ForceLOD(1);yield return null;Shot("gray-6-far",eye+Vector3.up*.4f,mid,42,0,bg);
            Object.DestroyImmediate(stage.gameObject);
        }

        // ---- In a hall, as the game sets it out
        SessionState.SetString("Dungeon.Objective.Force","mechanism");ExpeditionObjectives.Forget(world.plan.destination,world.plan.expedition);ExpeditionObjectives.Attach(world);
        var site=world.GetComponent<ObjectiveSite>();for(int k=0;k<900 && !(site.Mechanism && site.Day>0);k++)yield return null;
        Ok(site.Mechanism && site.Vault,"the mechanism stands in a hall");if(!site.Vault)yield break;
        var v=site.Vault;var o=v.transform;var hall=world.Rooms.OrderBy(r=>(r.position-o.position).sqrMagnitude).First();
        var into=Physics.OverlapCapsule(o.position+Vector3.up*1.1f,o.position+Vector3.up*1.3f,.9f,~0,QueryTriggerInteraction.Ignore).Where(c=>!c.transform.IsChildOf(o) && !c.GetComponentInParent<PlayerAttack>()).Select(c=>c.name).ToArray();
        Ok(into.Length==0,"it stands clear of walls and pillars ("+string.Join(",",into)+")");
        var feet=Enumerable.Range(0,16).Select(n=>o.position+Quaternion.Euler(0,n*22.5f,0)*Vector3.forward*1.05f).Select(f=>Physics.RaycastAll(f+Vector3.up*1.2f,Vector3.down,3,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(o) && !h.collider.GetComponentInParent<LootItem>()).Select(h=>h.point.y).DefaultIfEmpty(-99).Max()-o.position.y).ToArray();
        Ok(feet.Max()-feet.Min()<.13f && Mathf.Abs(feet.Max())<.13f,$"its foot is on level floor ({feet.Min():0.00} to {feet.Max():0.00})");
        Ok(v.Fitted==3-site.Record.needed && v.sockets.Count(s=>s.cog.gameObject.activeSelf)==v.Fitted,$"it wants {site.Record.needed} cogs and shows {v.Fitted} in place");
        void Put(Vector3 p){var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=p+Vector3.up*.05f;me.transform.rotation=Quaternion.LookRotation(Vector3.Scale(o.position-p,new Vector3(1,0,1)));cc.enabled=true;Physics.SyncTransforms();}
        Vector3 At(float x,float y,float z)=>o.TransformPoint(new Vector3(x,y,z));
        Put(At(0,0,1.8f));foreach(var _ in Wait(.6f))yield return null;Shot(place+"-1-hall",At(-1.5f,1.75f,3.5f),At(0,1f,0),52,2.2f);
        float swung=0,strained=0;var bob=v.parts.First(p=>p.name=="Pendulum");var ga=v.parts.First(p=>p.name=="GearA");
        for(int k=0;k<75;k++){swung=Mathf.Max(swung,Quaternion.Angle(bob.at.localRotation,bob.rest));strained=Mathf.Max(strained,Quaternion.Angle(ga.at.localRotation,ga.rest));yield return null;}
        Ok(swung>4 && swung<5.5f && strained>3 && strained<8 && v.Clock<0,$"broken, its pendulum swings {swung:0.0} degrees and the first wheel strains {strained:0.0} against what is missing");
        Shot(place+"-2-face",At(-.45f,1.45f,2.1f),At(0,.9f,.4f),48,1.3f);
        var lying=new HashSet<LootItem>(Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None));var bag=me.GetComponent<Inventory>();for(int k=0;k<site.Record.needed;k++){var c=ExpeditionObjectives.Cog.Create();bag.AddItem(c);}
        for(int k=0;k<90 && !site.Record.restored;k++)yield return null;Ok(site.Record.restored && v.Opening && !site.Record.rewarded,"given its cogs it takes them and begins to open");
        float worst=0;bool shot=false,shot2=false;var core0=v.core.localPosition.y;
        for(int k=0;k<400 && !v.Open;k++)
        {
            // Two meshed wheels agree at every moment: a tooth of one passes for a tooth of the other.
            worst=Mathf.Max(worst,Mathf.Abs(Mathf.DeltaAngle(v.sockets[1].cog.localEulerAngles.z,v.sockets[2].cog.localEulerAngles.z)-Mathf.DeltaAngle(v.sockets[1].rest*-1,v.sockets[2].rest*-1))>.05f && v.Clock>v.trainStart?1:0);
            if(!shot && v.Clock>2.2f){shot=true;Shot(place+"-3-gears",At(-.45f,1.45f,2.1f),At(0,.9f,.4f),48,1.3f);}
            if(!shot2 && v.Clock>4.6f){shot2=true;Shot(place+"-4-half",At(-1.3f,2.0f,3.1f),At(0,1.1f,0),52,1.6f);}
            yield return null;
        }
        Ok(v.Open && worst==0,"it opens in its six seconds with the cogs in step");Ok(v.core.localPosition.y-core0>.27f,"the core has risen");
        foreach(var _ in Wait(1))yield return null;
        var relic=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).FirstOrDefault(l=>l.definition==ExpeditionObjectives.Relic);
        Ok(site.Record.rewarded && relic && (relic.transform.position-v.seat.position).magnitude<.3f,"the relic lies in the raised cradle");
        var beside=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l!=relic && !lying.Contains(l) && (l.transform.position-o.position).magnitude<3.2f).ToArray();
        Ok(beside.Length>=site.Drops-1 && beside.All(l=>Vector3.Scale(l.transform.position-o.position,new Vector3(1,0,1)).magnitude>.95f && l.transform.position.y<o.position.y+.8f),$"the rest lies on the floor before it ({beside.Length})");
        if(relic)
        {
            var eye=me.transform.position+Vector3.up*1.62f;var goal=relic.GetComponent<Collider>().bounds.center;bool hit=Physics.Raycast(eye,goal-eye,out var h,4,~0,QueryTriggerInteraction.Ignore)&&h.collider.GetComponentInParent<LootItem>()==relic;
            Ok(hit && (goal-eye).magnitude<3,$"it can be reached from the floor ({(goal-eye).magnitude:0.0} m, sees {(h.collider?h.collider.name:"nothing")})");
        }
        Shot(place+"-5-open",At(-1.3f,2.2f,3.1f),At(0,1.15f,0),54,1.6f);
        // Another night: found as it was left, and nothing given twice.
        int drops=site.Drops;ExpeditionObjectives.Attach(world);yield return null;for(int k=0;k<900 && !(site.Mechanism && site.Day>0);k++)yield return null;foreach(var _ in Wait(.5f))yield return null;
        Ok(site.Vault.Open && site.Vault.Drive>=site.Vault.turn && site.Drops==drops,"the next night it still stands open and gives nothing more");
        // Left half way.
        site.Record.rewarded=false;GuildStanding.ResetStanding();ExpeditionObjectives.Save(site.Record);ExpeditionObjectives.Attach(world);yield return null;for(int k=0;k<900 && !(site.Mechanism && site.Day>0);k++)yield return null;foreach(var _ in Wait(.5f))yield return null;
        Ok(site.Record.rewarded && site.Drops>drops,"left before it had opened, it gives what it kept when it is found again");
        ExpeditionObjectives.Forget(world.plan.destination,world.plan.expedition);GuildStanding.ResetStanding();
    }
}
