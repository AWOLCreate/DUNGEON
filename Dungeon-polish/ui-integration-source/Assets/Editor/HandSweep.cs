using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StarterAssets;

// The person: "make sure the hand looks perfect at all times in every animation". For every loadout (bare hands, each
// weapon, the off-hand items) and every thing the body does (idle, walk, run, guard, a light strike at wind-up, contact and
// follow-through, a heavy at contact, a dodge, a hit taken, a spell where the loadout allows one), both hands close up
// from outside and from the palm side, and the first-person view. One sheet per loadout in Art/PhaseX/Hands/Sweep.
//   -executeMethod HandSweep.Run   (HAND_SWEEP=Wayfarer,Staff limits the loadouts)
[InitializeOnLoad]
public static class HandSweep
{
    const string Key="Dungeon.HandSweep";
    static IEnumerator job;static int fails;
    static HandSweep(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"HANDS done, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    const int T=200,Cols=5;
    static Texture2D sheet;static RenderTexture rt;static Camera close;
    static CombatController c;static Inventory bag;static Health hp;static Transform me;static Animator body;
    static void Tile(Camera cam,int col,int row)
    {
        cam.targetTexture=rt;cam.Render();cam.targetTexture=null;RenderTexture.active=rt;
        var t=new Texture2D(T,T,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,T,T),0,0);t.Apply();RenderTexture.active=null;
        sheet.SetPixels(col*T,sheet.height-(row+1)*T,T,T,t.GetPixels());UnityEngine.Object.Destroy(t);
    }
    static void HandTiles(int row)
    {
        int col=0;
        foreach(var (bone,mid,s) in new[]{(HumanBodyBones.RightHand,HumanBodyBones.RightMiddleProximal,1),(HumanBodyBones.LeftHand,HumanBodyBones.LeftMiddleProximal,-1)})
        {
            var h=body.GetBoneTransform(bone);var m=body.GetBoneTransform(mid);
            var at=Vector3.Lerp(h.position,m.position,.55f);
            foreach(var angle in new[]{60f*s,-150f*s})
            {
                var from=(Quaternion.Euler(0,angle,0)*me.forward+Vector3.up*.35f).normalized;
                close.transform.SetPositionAndRotation(at+from*.6f,Quaternion.LookRotation(-from));
                Tile(close,col++,row);
            }
        }
    }
    // The game is played in first person: the whole sweep runs in it, and the close-ups see the body all the same.
    static void FirstPerson(int row)=>Tile(Camera.main,4,row);
    static IEnumerator Play()
    {
        PlayerAttack p=null;
        while(!(p=UnityEngine.Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        foreach(var _ in Wait(2))yield return null;
        c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();me=p.transform;body=me.GetComponentInChildren<Animator>();
        hp.ConfigureState(90000,90000,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(40,1,40);
        var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.SetPositionAndRotation(new Vector3(300,.05f,300),Quaternion.identity);cc.enabled=true;Physics.SyncTransforms();
        var input=me.GetComponent<StarterAssetsInputs>();
        var view=me.GetComponent<ThirdPersonAnimationTest>();if(view)view.SetThirdPerson(false);
        foreach(var _ in Wait(.5f))yield return null;
        rt=new RenderTexture(T,T,24);
        close=new GameObject("Hand close").AddComponent<Camera>();close.enabled=false;close.orthographic=true;close.orthographicSize=.15f;close.nearClipPlane=.43f;close.farClipPlane=.8f;
        close.clearFlags=CameraClearFlags.SolidColor;close.backgroundColor=new Color(.18f,.19f,.22f);
        AbilityCaster.AnyScene=true;CharacterSkills.Learn("arcane_bolt",out _);
        var loads=new[]{"Unarmed","Wayfarer","Wayfarer+Ward","Wayfarer+Torch","Wayfarer+Lantern","Mace","Mace+Symbol","Staff","Greatsword","Spear","Warhammer","Dagger","Battleaxe","Longbow"};
        var only=Environment.GetEnvironmentVariable("HAND_SWEEP");if(!string.IsNullOrEmpty(only))loads=only.Split(',');
        // Review only: HAND_TRIES=N sweeps bare hands once per trial fist Hand_FistTry1..N (guard and a jab).
        int tries=int.TryParse(Environment.GetEnvironmentVariable("HAND_TRIES"),out var nt)?nt:0;
        if(tries>0)loads=Enumerable.Range(0,tries+1).Select(k=>"Unarmed#"+k).ToArray();
        Directory.CreateDirectory("Art/PhaseX/Hands/Sweep");
        foreach(var load in loads)
        {
            // Gear: take everything off, then put this loadout on.
            foreach(var slot in new[]{GearSlot.OffHand,GearSlot.MainHand})
            {
                if(bag.Gear(slot)==null)continue;
                while(!c.CanChangeGear)yield return null;
                bag.Unequip(bag.items.FindIndex(i=>i==bag.Gear(slot)));
                foreach(var _ in Wait(.3f))yield return null;
            }
            DungeonGait.FistTry=load.Contains('#') && !load.EndsWith("#0")?"Hand_FistTry"+load.Split('#')[1]:null;
            // Starter-model stand-ins from earlier loadouts are put away, so the bag never fills.
            bag.items.RemoveAll(i=>i.definition && i.definition.name.Contains('='));
            var parts=load.Split('#')[0].Split('+');
            for(int k=0;k<parts.Length;k++)
            {
                if(parts[k]=="Unarmed")continue;
                // "Item=Model": the item as it is, holding a starter model instead (Resources/Starter/<Model>Model).
                var spec=parts[k].Split('=');
                var d=Resources.Load<ItemDefinition>("Loadout/"+spec[0]);
                if(!d){Debug.LogError("HANDS no item "+parts[k]);fails++;continue;}
                if(spec.Length>1)
                {
                    var look=Resources.Load<GameObject>("Starter/"+spec[1]+"Model");
                    if(!look){Debug.LogError("HANDS no model "+spec[1]);fails++;continue;}
                    var twin=bag.items.Select(i=>i.definition).FirstOrDefault(x=>x && x.name==d.name+"="+spec[1]);
                    if(!twin){twin=UnityEngine.Object.Instantiate(d);twin.name=d.name+"="+spec[1];twin.equippedModel=look;}
                    d=twin;
                }
                if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
                var slot=k==0?GearSlot.MainHand:GearSlot.OffHand;
                float until=Time.time+4;
                while(Time.time<until && (bag.Gear(slot)==null || bag.Gear(slot).definition!=d)){if(c.CanChangeGear)bag.Equip(bag.items.FindIndex(i=>i.definition==d),slot);foreach(var _ in Wait(.3f))yield return null;}
            }
            foreach(var _ in Wait(1))yield return null;
            var rows=new List<string>();
            sheet=new Texture2D(T*Cols,T*12,TextureFormat.RGB24,false);
            var px=sheet.GetPixels32();for(int i=0;i<px.Length;i++)px[i]=new Color32(30,30,34,255);sheet.SetPixels32(px);
            int row=0;
            void Shot(string what){if(row>=12)return;HandTiles(row);FirstPerson(row);rows.Add($"row {row}: {what} (from the nearest old hand shape: left {DungeonGait.FistApart[0]:0} deg, right {DungeonGait.FistApart[1]:0} deg)");row++;}
            // Standing, walking, running.
            foreach(var _ in Wait(.6f))yield return null;Shot("idle");
            input.MoveInput(new Vector2(0,.5f));foreach(var _ in Wait(1.1f))yield return null;Shot("walk");
            input.MoveInput(Vector2.up);input.SprintInput(true);foreach(var _ in Wait(1.1f))yield return null;Shot("run");
            input.MoveInput(Vector2.zero);input.SprintInput(false);foreach(var _ in Wait(.8f))yield return null;
            c.Guard(true);foreach(var _ in Wait(.6f))yield return null;Shot("guard");c.Guard(false);foreach(var _ in Wait(.5f))yield return null;
            // A light strike at three moments, a heavy at contact.
            foreach(var heavy in new[]{false,true})
            {
                float until=Time.time+3;while(Time.time<until && !c.CanInteract)yield return null;
                c.Aim(AttackDirection.None);c.Request(heavy);
                until=Time.time+3;
                foreach(var mark in heavy?new[]{.45f}:new[]{.15f,.45f,.75f})
                {
                    while(Time.time<until && (c.Attack==null || c.PoseProgress<mark))yield return null;
                    if(c.Attack!=null)Shot($"{(heavy?"heavy":"light")} {c.Attack.id} at {mark:0.00}");
                }
                until=Time.time+3;while(Time.time<until && c.Attack!=null)yield return null;
                foreach(var _ in Wait(.4f))yield return null;
            }
            // A dodge, a hit taken, a spell.
            if(c.Dodge(Vector2.right)){foreach(var _ in Wait(CombatTuning.Live.dodgeSeconds*.5f))yield return null;Shot("dodge");}
            foreach(var _ in Wait(1))yield return null;
            hp.TakeDamage(5);foreach(var _ in Wait(.12f))yield return null;Shot("hurt");
            foreach(var _ in Wait(1))yield return null;
            c.RestoreMana(999);
            if(me.GetComponent<AbilityCaster>().CastFor(AbilityLibrary.Get("arcane_bolt")))
            {
                foreach(var _ in Wait(AbilityLibrary.Get("arcane_bolt").castTime*.6f))yield return null;Shot("cast");
            }
            foreach(var _ in Wait(1))yield return null;
            sheet.Apply();
            var name=load.Replace("+","_").Replace("#","_try");
            File.WriteAllBytes($"Art/PhaseX/Hands/Sweep/{name}.png",sheet.EncodeToPNG());
            File.WriteAllLines($"Art/PhaseX/Hands/Sweep/{name}.txt",new[]{"columns: right hand outside, right palm side, left hand outside, left palm side, first person"}.Concat(rows));
            Debug.Log($"HANDS {load}: {row} rows");
        }
    }
}
