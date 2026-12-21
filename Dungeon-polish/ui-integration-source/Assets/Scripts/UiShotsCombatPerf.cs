using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class UiShots
{
    IEnumerator CombatPerformance()
    {
        yield return Dungeon();
        var world=KistaWorld.Live;
        var deck=GameObject.Find("CaravanFloor");
        Pose(deck.transform.position,0,0);
        RunManager.Instance.currentDay=1;
        if(!RunManager.Instance.StayOvernightAtCaravan()){Debug.LogError("Combat benchmark cannot start day two");yield break;}
        yield return new WaitForSecondsRealtime(4);
        var king=world.King;
        if(!king){Debug.LogError("Combat benchmark has no boss");yield break;}
        var hall=world.Rooms[world.plan.boss];
        Vector3 at=hall.TransformPoint(0,0,8);
        float yaw=Quaternion.LookRotation(king.transform.position-at).eulerAngles.y;
        Pose(at,yaw,-10);
        Me.GetComponent<Health>().Invulnerable=true;
        RunManager.Instance.SetEnemiesTemporarilyDisabled(false);
        // Let the hall register the player's arrival before issuing its challenge.
        yield return null;
        yield return null;
        yield return null;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        king.Challenge();
        Line($"boss challenge phase {king.Phase}, inside {king.Inside(Me.transform.position,.3f)}, enabled {king.enabled}, player interact {Me.GetComponent<CombatController>().CanInteract}");
        for(int stage=1;stage<=2;stage++)
        {
            if(stage==2)king.Life.ConfigureState(king.Life.BaseMaxHealth,Mathf.FloorToInt(king.Life.BaseMaxHealth*.45f),false);
            yield return new WaitForSecondsRealtime(8);
            var times=new List<float>();int gc=GC.CollectionCount(0),attacks=0;
            string previous="";
            float end=Time.realtimeSinceStartup+12;
            while(Time.realtimeSinceStartup<end)
            {
                string current=king.Attack!=null?king.Attack.id:"";
                if(current!="" && current!=previous)attacks++;
                previous=current;
                // Keep the stationary invulnerable fixture within the boss's working range.
                Vector3 stand=king.transform.position+king.transform.forward*1.8f;
                stand.y=hall.position.y;
                float facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-stand,Vector3.up)).eulerAngles.y;
                Pose(stand,facing,-10);
                times.Add(Time.unscaledDeltaTime*1000);
                yield return null;
            }
            times.Sort();
            Line($"boss stage {stage} actual {king.Stage}, attack starts {attacks}, frames {times.Count}, median {times[times.Count/2]:F2} ms, p99 {times[(int)(times.Count*.99)]:F2} ms, GCs {GC.CollectionCount(0)-gc}");
            yield return Shot("combat_perf_phase"+stage);
            if(attacks==0 || king.Stage!=stage)Debug.LogError("Combat benchmark did not exercise the expected phase");
        }
    }
}
