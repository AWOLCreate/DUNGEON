using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Cooperative enemy targeting (Phase VIII item 135), in Play Mode in the combat lab with the local player and one
// guest-style pawn standing in for a second player.
//   Unity -batchmode -executeMethod HuntTargetCheck.Run
[InitializeOnLoad]
public static class HuntTargetCheck
{
    const string Key="HuntTarget.batch";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static HuntTargetCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"HT PASS ":"HT FAIL ")+label);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,"run");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=30;
            if(Time.time>90)throw new TimeoutException();
            job??=Check();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        Debug.Log($"HT results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static void Strike(MonsterBrain m,Transform by,int damage)=>
        m.Life.ReceiveHit(new CombatImpact(by,m.Center,"test","Blunt",damage,0,0,null,m.Center-by.position-Vector3.up));
    static void Place(Component c,Vector3 at,float yaw)
    {
        var cc=c.GetComponent<CharacterController>();
        if(cc)cc.enabled=false;
        c.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        if(cc)cc.enabled=true;
        Physics.SyncTransforms();
    }
    static IEnumerator Check()
    {
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var pHp=p.GetComponent<Health>();
        Place(p,new Vector3(0,.14f,-10),0);
        var spawn=Type.GetType("NetworkTraveller, Assembly-CSharp").GetMethod("Spawn",BindingFlags.Static|BindingFlags.NonPublic);
        var q=(Component)spawn.Invoke(null,new object[]{7,p,new Vector3(4,.14f,-10)});
        var qHp=q.GetComponent<Health>();
        yield return null;
        pHp.ConfigureState(5000,5000,false);qHp.ConfigureState(5000,5000,false);
        Ok(Object.FindObjectsByType<PlayerAttack>().Length==2,"two players stand in the lab");
        var scavenger=Resources.Load<MonsterDefinition>("Hunt/Scavenger");

        // Nearest first.
        var a=Object.Instantiate(scavenger.prefab,new Vector3(.3f,0,-6.5f),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        for(float end=Time.time+4;Time.time<end && !a.Target;)yield return null;
        Ok(a.Target==pHp,$"a creature picks the nearer player first ({a.Target?.name})");

        // One stray hit from the other player does not pull it away.
        for(float end=Time.time+5;Time.time<end && a.Committed;)yield return null;
        Strike(a,q.transform,4);
        for(float end=Time.time+.3f;Time.time<end;)yield return null;
        Ok(a.Target==pHp,"one stray hit from the other player does not turn it");

        // Sustained aggression does.
        int hits=1;
        for(float end=Time.time+12;Time.time<end && a.Target!=qHp;)
        {
            if(!a.Committed){Strike(a,q.transform,4);hits++;}
            for(float pause=Time.time+.35f;Time.time<pause && a.Target!=qHp;)yield return null;
        }
        Ok(a.Target==qHp && hits>=2,$"repeated attacks from the other player turn it ({hits} hits)");

        // It does not flip straight back: the first player's blows wait out the switching cooldown.
        Strike(a,p.transform,4);Strike(a,p.transform,4);
        bool held=true;
        for(float end=Time.time+1.2f;Time.time<end;){if(a.Target!=qHp)held=false;yield return null;}
        Ok(held,"no instant switch back after turning");
        Object.Destroy(a.gameObject);
        yield return null;

        // A second creature shares the party out rather than piling on the same player.
        var b=Object.Instantiate(scavenger.prefab,new Vector3(-.4f,0,-7.2f),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        for(float end=Time.time+4;Time.time<end && !b.Target;)yield return null;
        Ok(b.Target==pHp,"the first creature takes the nearer player");
        var c=Object.Instantiate(scavenger.prefab,new Vector3(1.8f,0,-6),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        float toP=Vector3.Distance(c.transform.position,p.transform.position),toQ=Vector3.Distance(c.transform.position,q.transform.position);
        for(float end=Time.time+4;Time.time<end && !c.Target;)yield return null;
        Ok(c.Target==qHp && toP<toQ,$"the second creature goes for the free player although the other is nearer ({toP:0.0} m vs {toQ:0.0} m)");
        Object.Destroy(b.gameObject);Object.Destroy(c.gameObject);

        // Creatures differ in how readily they change targets.
        var brute=Resources.Load<MonsterDefinition>("Hunt/Brute");
        var hound=Resources.Load<MonsterDefinition>("Hunt/Hound");
        Ok(brute.fickle<scavenger.fickle && hound.fickle>scavenger.fickle && hound.preyOnWounded>0,
            $"the Brute is stubborn ({brute.fickle}), the Hound opportunistic ({hound.fickle}, prefers the wounded)");
        Object.Destroy(q.gameObject);
    }
}
