using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// A creature that slumps in a posture break or falls from a finishing strike keeps hold of what it carries: the arm and the
// weapon stay with the body, above the floor (seen before: the body sunk through the floor, with the club standing alone).
//   -executeMethod ExecutionClubCheck.Run    prints "CLUB PASS/FAIL ..." and "CLUB results N checks, M failures"
// Measured on the skinned mesh itself, not only on the bones. Pictures in Logs/Executions/Club_*.png.
public static class ExecutionClubCheck{public static void Run()=>PhaseIIITest.BeginClub();}

public static partial class PhaseIIITest
{
    const string ClubKey="Dungeon.ExecutionClub";
    static IEnumerator clubJob;
    static int clubFrame=-1,clubCount,clubErr;
    [InitializeOnLoadMethod] static void ClubHook(){EditorApplication.update-=ClubTick;EditorApplication.update+=ClubTick;}
    internal static void BeginClub()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("batch mode only");
        Directory.CreateDirectory("Logs/Executions");
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(ClubKey,true);
        EditorApplication.EnterPlaymode();
    }
    static void ClubTick()
    {
        if(!SessionState.GetBool(ClubKey,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || clubFrame==Time.frameCount)return;
        clubFrame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=60;
            if(Time.time>400)throw new TimeoutException();
            clubJob??=ClubRun();
            if(clubJob.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);clubErr++;}
        SessionState.SetBool(ClubKey,false);
        Debug.Log($"CLUB results {clubCount} checks, {clubErr} failures");
        EditorApplication.Exit(clubErr>0?1:0);
    }
    static void Cl(bool ok,string what){clubCount++;if(!ok)clubErr++;Debug.Log("CLUB "+(ok?"PASS ":"FAIL ")+what);}
    // The drawn mesh: lowest point of the whole body and of the weapon arm with what it holds, above the floor under the
    // creature, and how much of each is under it.
    static (float body,float arm,float bodyUnder,float armUnder,float top) Lowest(MonsterBrain m)
    {
        float floor=m.transform.position.y,body=99,arm=99,top=-99;int n=0,under=0,an=0,aunder=0;
        var baked=new Mesh();
        foreach(var r in m.visual.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if(!r.enabled || !r.sharedMesh)continue;
            r.BakeMesh(baked,true);
            var vs=baked.vertices;var ws=r.sharedMesh.boneWeights;var to=r.transform.localToWorldMatrix;
            var held=r.bones.Select(b=>b && (b.name=="PalmR" || b.name=="Tip" || b.name=="ElbowR" || b.name.StartsWith("DigitR"))).ToArray();
            for(int i=0;i<vs.Length;i++)
            {
                float y=to.MultiplyPoint3x4(vs[i]).y-floor;
                n++;body=Mathf.Min(body,y);top=Mathf.Max(top,y);if(y<-.03f)under++;
                if(i<ws.Length && held[ws[i].boneIndex0]){an++;arm=Mathf.Min(arm,y);if(y<-.03f)aunder++;}
            }
        }
        Object.Destroy(baked);
        return (body,arm,n>0?under/(float)n:0,an>0?aunder/(float)an:0,top);
    }
    static IEnumerator ClubRun()
    {
        p=Object.FindAnyObjectByType<PlayerAttack>();c=p.GetComponent<CombatController>();
        hp=p.GetComponent<Health>();bag=p.GetComponent<Inventory>();
        ThiefArts.Roll=()=>.99f;
        foreach(var _ in Run(Arm(true)))yield return null;
        foreach(var n in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))n.enabled=false;
        var click=typeof(PlayerAttack).GetMethod("Attack",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        bool Running()=>c.Attack!=null && c.Attack.context==AttackContext.Execution;
        foreach(var tribe in new[]{"Scavenger","Skeleton","Knight","Brute"})
        foreach(var cause in new[]{BreakCause.Pressure,BreakCause.Heavy,BreakCause.Shield,BreakCause.Rear,BreakCause.Parry})
        {
            foreach(var _ in Run(Rest()))yield return null;
            hp.ConfigureState(5000,5000,false);PlacePlayer(arena);yield return null;
            var m=Spawn(tribe,arena+new Vector3(0,0,6),false);
            yield return null;yield return null;
            m.enabled=false;
            var at=arena+p.transform.rotation*new Vector3(0,0,.55f+m.Size);
            m.transform.SetPositionAndRotation(at,Quaternion.LookRotation(Vector3.ProjectOnPlane(p.transform.position-at,Vector3.up)));
            Physics.SyncTransforms();m.Life.ConfigureState(30,30,false);m.enabled=true;
            yield return null;
            var stand=Lowest(m);
            m.posture.Add(m.posture.maximum-1,m.transform.position);
            m.Life.ReceiveHit(new CombatImpact(p.transform,m.transform.position+Vector3.up,"test","Blow",1,0,0));
            m.BrokeBy(cause);
            foreach(var _ in Wait(.5f))yield return null;
            var slump=Lowest(m);var pose=ExecutionBody.PoseOf(m);
            if(cause!=BreakCause.Rear)ObserveShot($"Club_{tribe}_{pose}",m.Core,p.transform.position);
            string line=$"{tribe} {cause} ({pose}): standing low {stand.body:F2} arm {stand.arm:F2}; slumped low {slump.body:F2} ({slump.bodyUnder:P0} under), arm {slump.arm:F2} ({slump.armUnder:P0} under), top {slump.top:F2}";
            Cl(m.posture.Broken && slump.armUnder<.04f && slump.bodyUnder<.06f,line);
            click.Invoke(p,null);c.Release();
            bool went=Running();float worstArm=0,worstBody=0;string when="";
            while(Running())
            {
                yield return null;
                if(!m)break;
                var l=Lowest(m);
                if(l.armUnder>worstArm){worstArm=l.armUnder;when=c.Stage.ToString();}
                worstBody=Mathf.Max(worstBody,l.bodyUnder);
            }
            foreach(var _ in Wait(1.5f))yield return null;
            var end=m?Lowest(m):default;
            if(m && cause==BreakCause.Shield)ObserveShot($"Club_{tribe}_Dead",m.Core,p.transform.position);
            Cl(went && worstArm<.06f && worstBody<.1f && end.armUnder<.04f,$"{tribe} {cause}: through the finishing strike at most {worstArm:P0} of the weapon arm ({when}) and {worstBody:P0} of the body under the floor; lying dead {end.armUnder:P0} and {end.bodyUnder:P0}");
            if(m)Object.Destroy(m.gameObject);
            yield return null;
        }
    }
}
