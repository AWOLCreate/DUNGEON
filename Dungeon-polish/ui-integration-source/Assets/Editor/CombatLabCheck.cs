using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class CombatLabCheck
{
    const string Key="CombatLab.running", Out="Logs/Combat/";
    static IEnumerator job;
    static int frame=-1, count, errors;
    static Health target, health, other;
    static Inventory bag;
    static CombatController c;
    static PlayerAttack p;
    static ThirdPersonAnimationTest view;
    static string starts,hits;
    static int movieFrame;
    static CombatLabCheck(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        Directory.CreateDirectory(Out);
        Directory.CreateDirectory(Out+"Frames");
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.45f)return;
        try
        {
            Time.captureFramerate=60;
            if(Time.time>90)throw new TimeoutException("Combat check timed out");
            job??=Suite();
            if(job.MoveNext())return;
        }
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SessionState.SetBool(Key,false);
        File.WriteAllText(Out+"FrameCount.txt",movieFrame.ToString());
        Debug.Log($"COMBAT checks {count}, failures {errors}");
        EditorApplication.Exit(errors==0?0:1);
    }
    static void Check(bool ok,string name)
    {
        count++;
        if(!ok)errors++;
        Debug.Log("COMBAT "+(ok?"OK ":"FAIL ")+name);
    }
    internal static void Capture(Camera source,string name,Vector3 center,float angle,float zoom=1.05f)
    {
        var view=source;
        if(angle!=999)
        {
            view=new GameObject("Observation").AddComponent<Camera>();
            view.enabled=false;
            view.orthographic=true;
            view.orthographicSize=zoom;
            view.transform.rotation=Quaternion.Euler(3,angle,0);
            view.transform.position=center-view.transform.forward*4;
        }
        var last=RenderTexture.active;
        var old=view.targetTexture;
        var target=RenderTexture.GetTemporary(720,480,24);
        var tex=new Texture2D(720,480,TextureFormat.RGB24,false);
        try
        {
            view.targetTexture=target;
            view.Render();
            RenderTexture.active=target;
            tex.ReadPixels(new Rect(0,0,720,480),0,0);
            tex.Apply();
            File.WriteAllBytes(Out+name+".png",tex.EncodeToPNG());
        }
        finally
        {
            view.targetTexture=old;
            RenderTexture.active=last;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(tex);
            if(view!=source)Object.Destroy(view.gameObject);
        }
    }

    static IEnumerator Chain(string expected,bool heavy=false,bool obstruction=false)
    {
        starts=hits="";
        while(c.Stamina<99.9f)yield return null;
        int before=target.CurrentHealth;
        c.Press();
        if(!heavy)c.Release();
        else while(c.Attack==null)yield return null;
        Check(c.Attack!=null && !c.Request(false) && !c.TryOpenMenu(),"startup lock");
        bool snap=false;
        var camera=p.playerCamera;
        var rot=camera.transform.rotation;
        var pos=camera.transform.position;
        var lens=camera.fieldOfView;
        bool stable=true;
        while(c.Attack!=null)
        {
            if(!obstruction)PhaseVIIReview.Frame(p,c);
            if(Quaternion.Angle(camera.transform.rotation,rot)>.05f ||
                (camera.transform.position-pos).magnitude>.001f || Mathf.Abs(camera.fieldOfView-lens)>.001f)stable=false;
            if(!obstruction && Time.timeScale==1 && frame%2==0)
                Capture(camera,"Frames/"+(movieFrame++).ToString("D4"),p.transform.position+Vector3.up*(c.Weapon?1.2f:.87f),114,c.Weapon?1.44f:1.05f);
            if(c.Progress<.3f)snap=false;
            if(c.Progress>.4f && !snap)
            {
                snap=true;
                if(!obstruction)
                {
                    var center=p.transform.position+Vector3.up*.87f;
                    var name=c.Attack.clip;
                    if(Time.timeScale==1)
                    {
                        foreach(int angle in new[]{0,90,-90,180,140})Capture(p.playerCamera,name+angle,center,angle);
                        Capture(p.playerCamera,name+"View",center,999);
                    }
                    if(c.Weapon)Check(!bag.ToggleDraw()&&!bag.Unequip(0),"switch lock");
                    if(!heavy && c.ComboIndex<c.Style.combo.Length-1)
                        Check(c.Request(false) && !c.Request(false),"single buffer "+name);
                }
            }
            yield return null;
        }
        Check(stable,"camera stable "+expected);
        Check(starts==expected,"moves: "+starts);
        Check(hits==(obstruction?"":expected),"contacts: "+hits+" expected "+(obstruction?"none":expected));
        Check(obstruction?before==target.CurrentHealth:before>target.CurrentHealth,"health delta "+(before-target.CurrentHealth));
    }
    static IEnumerator Suite()
    {
        p=Object.FindAnyObjectByType<PlayerAttack>();
        c=p.GetComponent<CombatController>();
        health=p.GetComponent<Health>();
        bag=p.GetComponent<Inventory>();
        view=p.GetComponent<ThirdPersonAnimationTest>();
        view.SetThirdPerson(true);
        Check(c.Style.Valid && !c.Weapon && !bag.persistRun,"unarmed isolated scene");
        for(int i=0;i<5;i++)yield return null;
        LootItem Find(string key)=>Object.FindObjectsByType<LootItem>().First(x=>x.definition && x.definition.id=="dungeon."+key);
        var sword=Find("Wayfarer");
        p.playerCamera.transform.LookAt(sword.transform.position);
        Check(p.TryGetCenterHit(out var hit) && hit.collider.gameObject==sword.gameObject,"aim at actual pickup");
        p.SendMessage("TryPickup");
        Check(bag.items.Count==1 && !bag.Collect(sword) && bag.currentWeight==4 && !c.Weapon,"third-person pickup without auto equip");
        p.GetComponent<CharacterController>().Move(Vector3.back*7);
        for(int i=0;i<35;i++)yield return null;
        var t=new GameObject("MultiCollider");
        target=t.AddComponent<Health>();
        target.ConfigureState(3000,3000,false);
        t.transform.position=p.transform.position+new Vector3(0,1.1f,.74f);
        for(int i=0;i<2;i++)t.AddComponent<BoxCollider>().size=new Vector3(.69f,1.06f,.45f);
        Debug.Log("POSITIONS "+p.transform.position+" "+t.transform.position+" "+p.transform.forward);
        c.Started+=a=>starts+=a.clip+" ";
        c.Hit+=(h,d)=>{
            Check((h==target||h==other) && c.Phase==CombatPhase.Active,"active target "+c.Attack?.clip);
            hits+=c.Attack.clip+" ";
        };
        yield return null;
        foreach(var step in AsFrames(Chain("Jab Cross Hook Uppercut ")))yield return step;
        foreach(float rate in new[]{.5f,.25f})
        {
            Time.timeScale=rate;
            foreach(var step in AsFrames(Chain("Jab Cross Hook Uppercut ")))yield return step;
        }
        Time.timeScale=1;
        view.SetThirdPerson(false);
        foreach(var step in AsFrames(Chain("Haymaker ",true)))yield return step;
        view.SetThirdPerson(true);
        int hp=health.CurrentHealth;
        c.Guard(true);
        health.ReceiveHit(20,p.transform.position+p.transform.forward);
        Check(c.Guarding && health.CurrentHealth<hp && health.CurrentHealth>hp-20,"frontal guard");
        hp=health.CurrentHealth;
        health.ReceiveHit(10,p.transform.position-p.transform.forward);
        Check(c.Phase==CombatPhase.Hit && health.CurrentHealth==hp-10,"rear bypass");
        while(!c.CanInteract)yield return null;
        c.Request(false);
        health.ReceiveHit(1,p.transform.position,2);
        Check(c.Phase==CombatPhase.Stagger && c.Attack==null,"stagger interrupt");
        while(!c.CanInteract)yield return null;
        var wall=new GameObject("Obstruction");
        wall.AddComponent<BoxCollider>().size=new Vector3(2,3,.02f);
        wall.transform.position=p.transform.position+Vector3.forward*.415f;
        yield return null;
        foreach(var step in AsFrames(Chain("Jab ",false,true)))yield return step;
        Object.Destroy(wall);
        var ore=Find("Ore");
        var cargo=Find("Cargo");
        var ward=Find("Ward");
        Check(bag.Collect(ore) && bag.currentWeight==9,"single pickup + stack");
        Check(bag.Split(1,2) && bag.Move(2,1) && bag.items.Count==2 && bag.items[1].quantity==5,"split + merge");
        Check(!bag.AddItem(cargo.definition.Create(2)) && bag.currentWeight==9,"capacity reject");
        int slots=bag.capacity;
        bag.capacity=2;
        Check(!bag.Collect(ward) && !ward.Claimed && !bag.Split(1,1) && bag.items.Count==2,"full pack keeps loot");
        bag.capacity=slots;
        Check(bag.Collect(ward)&&bag.Equip(2,GearSlot.OffHand)&&bag.BlockBonus>0,"offhand modifier");
        var testItem=Object.Instantiate(bag.items[0].definition);
        testItem.twoHanded=true;testItem.handRule=HandRule.TwoHanded;   // migrated items carry an explicit hand rule (section 7)
        Check(bag.AddItem(testItem.Create()) && !bag.Equip(3,GearSlot.MainHand) && bag.Remove(3,1),"reserved hand rejected");
        Object.Destroy(testItem);
        for(int i=0;i<3;i++)Check(bag.Unequip(2)&&bag.Defense==0&&bag.Equip(2,GearSlot.OffHand)&&Mathf.Approximately(bag.Defense,.05f),"no stat drift");
        Check(bag.Unequip(2)&&bag.Drop(2,1,p.transform.position+Vector3.up*.8f+Vector3.back*2),"remove ward");
        var panel=p.GetComponent<InventoryPanel>();
        panel.Toggle();
        Check(c.MenuOpen&&!bag.Equip(1,GearSlot.MainHand)&&bag.Equip(0,GearSlot.MainHand)&&bag.currentWeight==9&&c.Weapon,"slot and weight");
        panel.Close();
        while(!c.CanInteract)yield return null;
        Check(bag.ToggleDraw()&&!c.Weapon && c.Contact.Model,"stow");
        while(!c.CanInteract)yield return null;
        Check(bag.ToggleDraw()&&c.Weapon,"draw");
        while(!c.CanInteract)yield return null;
        for(int i=0;i<12;i++)yield return null;
        Capture(p.playerCamera,"Ready",p.transform.position+Vector3.up*.87f,140);
        foreach(var step in AsFrames(Chain("Cut ReturnCut Sweep ")))yield return step;
        foreach(float rate in new[]{.5f,.25f})
        {
            Time.timeScale=rate;
            foreach(var step in AsFrames(Chain("Cut ReturnCut Sweep ")))yield return step;
        }
        Time.timeScale=1;
        view.SetThirdPerson(false);
        foreach(var step in AsFrames(Chain("Cleave ",true)))yield return step;
        var saved=bag.CreateSnapshot();
        bag.LoadSnapshot(saved,bag.gold,bag.bonusMaxWeight);
        Check(c.Weapon && bag.currentWeight==9 && bag.items[0].equipped,"snapshot restore");
        var second=new GameObject("Second target");
        second.transform.position=t.transform.position+Vector3.forward*.35f;
        second.AddComponent<BoxCollider>().size=new Vector3(.55f,1.25f,.2f);
        other=second.AddComponent<Health>();
        other.ConfigureState(300,300,false);
        int priorTarget=target.CurrentHealth;
        c.Request(false);
        while(c.Attack!=null)yield return null;
        Check(target.CurrentHealth==priorTarget-22 && other.CurrentHealth==278,"two targets once each");
        // Audio pass 2: a fight ducks the place's bed, and the final mix carries the limiter.
        Check(AudioCuePlayer.Ducked,"a landed blow ducks the ambience bed");
        var ear=UnityEngine.Object.FindAnyObjectByType<AudioListener>();
        Check(ear && ear.GetComponent<MasterLimiter>(),"the listener carries the master limiter");
        Object.Destroy(second);
        Check(bag.Unequip(0)&&!c.Weapon && !c.Contact.Model && bag.currentWeight==9,"unequip");
        while(!c.CanInteract)yield return null;
        Check(bag.Drop(0,1,p.transform.position+Vector3.up*.8f+Vector3.back)&&bag.currentWeight==5,"drop");
        yield return null;
        Check(bag.Collect(Find("Wayfarer")) && bag.currentWeight==9,"recollect");
        var motor=p.GetComponent<StarterAssets.FirstPersonController>();
        var standard=motor.MoveSpeed;
        Check(bag.Collect(cargo) && bag.currentWeight==43,"heavy pack");
        yield return null;
        Check(motor.MoveSpeed<standard,"load response "+standard+" to "+motor.MoveSpeed);
        panel.Toggle();
        Check(c.MenuOpen&&!c.Request(false),"pack blocks combat");
        panel.Close();
        view.SetThirdPerson(true);
        var manager=RunManager.Instance;
        var tray=new GameObject("Guild tray").AddComponent<SellZone>();
        var goods=Object.Instantiate(Resources.Load<GameObject>("Loadout/OrePickup"),Vector3.left*8,Quaternion.identity).GetComponent<LootItem>();
        goods.SetData(goods.definition.Create(10));
        tray.SendMessage("OnTriggerEnter",goods.GetComponent<Collider>());
        int total=tray.SellLootInZone();
        Check(total==60 && !bag.Collect(goods) && tray.SellLootInZone()==0,"sell stack exactly once");
        int oldQuota=manager.CurrentQuotaValue,oldGold=bag.gold;
        manager.CommitGuildTurnIn(total,bag);
        Check(manager.CurrentQuotaValue==oldQuota+total && bag.gold==oldGold+manager.GetGuildPayoutEstimate(total),"guild payout");
        int oldBonus=p.RunBonus;
        bag.AddGold(manager.GetGuildUpgradeCost(GuildUpgradeType.CombatTraining));
        Check(manager.TryPurchaseGuildUpgrade(GuildUpgradeType.CombatTraining,bag,out _) && p.RunBonus>oldBonus,"guild training");
        target.ConfigureState(11+p.RunBonus,11+p.RunBonus,false);
        var corpse=t.AddComponent<Carvable>();
        corpse.lootPrefab=Resources.Load<GameObject>("Loadout/OrePickup");
        t.transform.rotation=Quaternion.Euler(0,180,0);
        var ai=t.AddComponent<EnemyAI>();
        ai.player=p.transform;
        Check(c.Request(false)&&c.Attack.clip=="Jab","unarmed restored");
        while(c.Attack!=null)yield return null;
        Check(target.IsDead && corpse.CanCarve,"enemy killed with upgraded jab");
        if(corpse.CanCarve)
        {
            corpse.Carve();
            yield return null;
            Check(bag.Collect(Find("Ore")) && bag.currentWeight==44,"carve and collect");
        }
        var input=p.GetComponent<StarterAssets.StarterAssetsInputs>();
        var ctrl=p.GetComponent<CharacterController>();
        Check(bag.Equip(1,GearSlot.MainHand),"equip from rearranged pack");
        while(!c.CanInteract)yield return null;
        foreach(var dir in new[]{Vector2.left,Vector2.up,Vector2.right,Vector2.down,new Vector2(1,1),new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1)})
        {
            input.MoveInput(dir.normalized);
            for(int i=0;i<22;i++)yield return null;
            var v=p.transform.InverseTransformDirection(ctrl.velocity);
            Check(Vector2.Dot(dir.normalized,new Vector2(v.x,v.z))>.5f && c.Weapon,"directional carry "+dir);
        }
        input.MoveInput(Vector2.zero);
        for(int shape=0;shape<2;shape++)
        {
            float distance=0;
            for(int i=0;i<160;i++)
            {
                float a=i*2*Mathf.PI/160;
                input.MoveInput(new Vector2(Mathf.Sin(a),shape==0?Mathf.Cos(a):Mathf.Sin(2*a))*.67f);
                if(i==24)Check(c.Request(false),"attack during curve "+shape);
                yield return null;
                distance+=ctrl.velocity.magnitude*Time.deltaTime;
            }
            Check(distance>1 && distance<5 && c.CanInteract,"curve "+shape+" travel "+distance);
        }
        input.MoveInput(Vector2.zero);
        for(int i=0;i<30;i++)yield return null;
        Check(ctrl.velocity.magnitude<.1f,"stop after curves");
        foreach(float x in new[]{-6f,7f})
        {
            ctrl.enabled=false;
            p.transform.position=new Vector3(x,.14f,x<0?-3:-1);
            ctrl.enabled=true;
            input.MoveInput(Vector2.up);
            float high=0;
            for(int i=0;i<165;i++)
            {
                high=Mathf.Max(high,p.transform.position.y);
                if(i==115)Capture(p.playerCamera,x<0?"Ramp":"Steps",p.transform.position+Vector3.up*.87f,x<0?90:-90);
                yield return null;
            }
            Check(high>.46f,"climb "+(x<0?"ramp ":"stairs ")+high);
            input.MoveInput(Vector2.zero);
            for(int i=0;i<30;i++)yield return null;
        }
        c.Request(false);
        health.TakeDamage(health.maxHealth+1);
        Check(c.Phase==CombatPhase.Disabled&&!c.Request(false),"death");
        yield return null;
        health.RestoreFullHealth();
        Check(c.CanInteract && c.Attack==null,"revive");
    }
    static IEnumerable AsFrames(IEnumerator test){while(test.MoveNext())yield return test.Current;}
}
