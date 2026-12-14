// QA: what the player sees of their own arms. Standing still looking level, standing still looking down,
// then driven forward at walking and running speed.
// Writes Evidence/FirstPerson/idle.png, down.png, walk.png and run.png and reports where each wrist sits in the view.
// Stills only: nothing here judges how it feels in motion.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class QAFirstPerson
{
    const int W=480,H=300;
    static Texture2D Grab(Camera cam)
    {
        var rt=RenderTexture.GetTemporary(W,H,24);
        var prev=cam.targetTexture;
        cam.targetTexture=rt;cam.Render();cam.targetTexture=prev;
        var old=RenderTexture.active;RenderTexture.active=rt;
        var t=new Texture2D(W,H,TextureFormat.RGB24,false);
        t.ReadPixels(new Rect(0,0,W,H),0,0);t.Apply();
        RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
        return t;
    }
    static void Strip(string name,List<Texture2D> shots)
    {
        var sheet=new Texture2D(W*shots.Count,H,TextureFormat.RGB24,false);
        for(int i=0;i<shots.Count;i++){sheet.SetPixels(i*W,0,W,H,shots[i].GetPixels());Object.Destroy(shots[i]);}
        string dir=Path.Combine(QARunner.Evidence,"FirstPerson");Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir,name+".png"),sheet.EncodeToPNG());
        Object.Destroy(sheet);
    }
    public static IEnumerator Run()
    {
        PlayerAttack player=null;
        for(int i=0;i<300 && !player;i++){player=Object.FindAnyObjectByType<PlayerAttack>();yield return null;}
        if(!player){QARunner.Fail("first person: no player in the scene");yield break;}
        var cam=player.playerCamera;
        var body=player.GetComponent<CharacterController>();
        var motor=player.GetComponent<StarterAssets.FirstPersonController>();
        var combat=player.GetComponent<CombatController>();
        for(int i=0;i<90;i++)yield return null;
        Transform model=cam.transform.Find("FirstPersonViewModel");
        QARunner.Check(model,"first person: the view model exists on the player's camera");
        if(!model)yield break;
        QARunner.Info($"first person: weapon drawn {(bool)combat.Weapon}, combat blend {combat.Blend:F2}, phase {combat.Phase}, fov {cam.fieldOfView:F0}");
        var hands=new List<Transform>();
        foreach(var n in new[]{"LeftHand","RightHand"})foreach(Transform c in model)if(c.name==n)hands.Add(c);
        QARunner.Check(hands.Count==2,"first person: both wrist bones found in the view model");
        // x and y in -1..1 of the view (negative y is below centre); "behind" when the point is not in front of the camera.
        Vector3 At(Transform w){var v=cam.WorldToViewportPoint(w.position);return new Vector3(v.x*2-1,v.y*2-1,v.z);}
        bool Seen(Transform w){var p=At(w);return p.z>0 && Mathf.Abs(p.x)<1 && Mathf.Abs(p.y)<1;}
        string Where(){string s="";foreach(var w in hands){var p=At(w);s+=$"{w.name} x {p.x:F2} y {p.y:F2}{(p.z<=0?" (behind)":Seen(w)?" (in view)":" (out of view)")}; ";}return s;}
        float Pitch()=>Mathf.DeltaAngle(0,cam.transform.eulerAngles.x);
        IEnumerator Look(float pitch)
        {
            // The same transform the look input turns. Held for a while so the camera rig settles on it.
            for(int i=0;i<40;i++){if(motor && motor.CinemachineCameraTarget)motor.CinemachineCameraTarget.transform.localRotation=Quaternion.Euler(pitch,0,0);yield return null;}
        }
        var shots=new List<Texture2D>();
        for(int k=0;k<2;k++){for(int i=0;i<12;i++)yield return null;shots.Add(Grab(cam));}
        QARunner.Info($"first person at rest, camera pitch {Pitch():F0}: "+Where());
        bool seenLevel=false;foreach(var w in hands)seenLevel|=Seen(w);
        Strip("idle",shots);
        QARunner.Check(combat.Blend>0 || !seenLevel,"first person: at rest looking level, neither hand is in view");
        shots=new List<Texture2D>();
        foreach(float pitch in new[]{45f,65f,85f})
        {
            var look=Look(pitch);while(look.MoveNext())yield return null;
            shots.Add(Grab(cam));
            QARunner.Info($"first person at rest, asked for pitch {pitch:F0}, camera pitch {Pitch():F0}: "+Where());
        }
        int seenDown=0;foreach(var w in hands)if(Seen(w))seenDown++;
        Strip("down",shots);
        QARunner.Check(Pitch()>70,$"first person: the test did tilt the camera down (pitch {Pitch():F0})");
        QARunner.Check(seenDown==2,"first person: at rest looking straight down, both hands are in view at the sides");
        var back=Look(0);while(back.MoveNext())yield return null;
        if(motor)motor.enabled=false;
        foreach(var (name,speed) in new[]{("walk",1.8f),("run",5.6f)})
        {
            shots=new List<Texture2D>();
            float top=-9;
            // By game time, not frame count: batch frames are far shorter than a stride.
            float start=Time.time,next=start+1.6f;
            while(Time.time<start+2.5f)
            {
                body.Move((player.transform.forward*speed+Vector3.down*2)*Time.deltaTime);
                yield return null;
                if(Time.time<start+1.5f)continue;
                foreach(var w in hands){var p=At(w);if(p.z>0)top=Mathf.Max(top,p.y);}
                if(Time.time>=next && shots.Count<8){next+=.07f;shots.Add(Grab(cam));}
            }
            QARunner.Info($"first person {name} at {speed} m/s, camera pitch {Pitch():F0}: highest a wrist reached in the view y {top:F2} (-1 is the bottom edge); last frame {Where()}");
            Strip(name,shots);
            if(name=="run")QARunner.Check(top>-1,"first person: at a run the hands come up into the view");
        }
        // --- A light carried in the off hand (S-5). Standing, then running, torch then lantern. ---------
        var bag=player.GetComponent<Inventory>();
        foreach(string kind in new[]{"Torch","Lantern"})
        {
            var def=Resources.Load<ItemDefinition>("Loadout/"+kind);
            if(!def || !def.worldPrefab){QARunner.Fail($"first person: no Loadout/{kind} to carry");continue;}
            var lying=Object.Instantiate(def.worldPrefab,player.transform.position+player.transform.forward*1.2f+Vector3.up*.5f,Quaternion.identity).GetComponent<LootItem>();
            yield return null;
            bool got=bag.Collect(lying);
            yield return null;
            bool worn=bag.Equip(bag.items.FindIndex(i=>i.definition==def),GearSlot.OffHand);
            for(int i=0;i<60;i++)yield return null;
            // Stand still for real: with the motor off, the controller keeps reporting the last run's velocity until it moves again.
            float t0=Time.time;while(Time.time<t0+1.2f){body.Move(Vector3.down*.02f*Time.deltaTime);yield return null;}
            shots=new List<Texture2D>{Grab(cam)};
            var left=hands[0];
            {
                // Is the light lit, and is the first-person copy's flame alive at the moment of the capture?
                var real=combat.Contact.OffModel?combat.Contact.OffModel.GetComponentInChildren<LightSource>(true):null;
                var copy=model.GetComponentInChildren<LightSource>(true);
                var motes=model.GetComponentInChildren<ParticleSystem>(true);
                int systems=model.GetComponentsInChildren<ParticleSystem>(true).Length,realSystems=combat.Contact.OffModel?combat.Contact.OffModel.GetComponentsInChildren<ParticleSystem>(true).Length:0;
                QARunner.Info($"first person {kind} flame: carried light lit {(real?real.Lit.ToString():"none")}; first-person copy {(copy?"lit "+copy.Lit:"none")}, particles {(motes?motes.particleCount+(motes.isPlaying?" playing":" stopped")+(motes.gameObject.activeInHierarchy?"":" (inactive)"):"no system")} of {systems} systems in the view model, {realSystems} on the body's light; timeScale {Time.timeScale}, deltaTime {Time.deltaTime:F4}");
            }
            QARunner.Info($"first person carrying a {kind}: collected {got}, equipped {worn}, carry weight {combat.Contact.Held:F2}; standing {Where()}");
            QARunner.Check(worn && combat.Contact.Held>.9f && Seen(left),$"first person: standing with a {kind} in the off hand, the left hand is in view");
            float start=Time.time,next=start+1.6f;bool always=true;
            while(Time.time<start+2.4f)
            {
                body.Move((player.transform.forward*5.6f+Vector3.down*2)*Time.deltaTime);
                yield return null;
                if(Time.time<start+1.5f)continue;
                always&=Seen(left);
                if(Time.time>=next && shots.Count<7){next+=.1f;shots.Add(Grab(cam));}
            }
            QARunner.Check(always,$"first person: running with a {kind}, the left hand stays in view through the stride");
            QARunner.Info($"first person running with a {kind}: {Where()}");
            Strip("carry-"+kind.ToLower(),shots);
            t0=Time.time;while(Time.time<t0+.6f)yield return null;
        }
        if(motor)motor.enabled=true;
    }
}
