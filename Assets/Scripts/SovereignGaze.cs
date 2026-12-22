using UnityEngine;

// He watches you. Between his blows the helm comes round after whoever he has chosen, slowly, ahead of the shoulders, and sinks
// the nearer they stand: a heavy head on a tired neck. The clip's own pose stays underneath, and a blow takes the head back for
// itself. It is only seen: he aims with his feet and his blade, as before.
[DefaultExecutionOrder(-40)]
public sealed class SovereignGaze : MonoBehaviour
{
    [Tooltip("Degrees the helm turns past where the clip holds it: to either side, down, and up.")]
    [Range(0,60)] public float side=34,down=15,up=7;
    [Tooltip("Seconds it takes to come round.")] [Range(.05f,2)] public float lag=.38f;
    KistaSovereign king;Transform helm,visor,crown;Quaternion was,wrote;bool turned;
    float yaw,pitch,share,yawing,pitching;
    // For the trials: degrees it is turned now.
    public float Turned=>yaw*share;
    public static SovereignGaze On(KistaSovereign by,MonsterMotion m)
    {
        var g=by.gameObject.AddComponent<SovereignGaze>();
        g.king=by;g.helm=m.Joint("Mask");g.visor=m.Joint("Visor");g.crown=m.Joint("Crown");
        return g;
    }
    // Before the next clip is laid on: the helm as the last one left it.
    void Update()
    {
        if(turned && helm && helm.localRotation==wrote)helm.localRotation=was;
        turned=false;
    }
    void LateUpdate()
    {
        if(!helm || !visor || !crown || Time.deltaTime<=0)return;
        var who=king.Watched;bool free=who && !king.Life.IsDead && king.Phase=="Idle";
        share=Mathf.MoveTowards(share,free?1:0,Time.deltaTime*(free?1.4f:4.5f));
        if(share<=0){yaw=pitch=yawing=pitching=0;return;}
        // Where the clip has him looking, as a bearing off his own front and an angle under the level.
        var axis=(crown.position-helm.position).normalized;var face=Vector3.ProjectOnPlane(visor.position-helm.position,axis).normalized;
        var front=king.transform.forward;float own=Vector3.SignedAngle(front,Vector3.ProjectOnPlane(face,Vector3.up),Vector3.up),bent=-Mathf.Asin(Mathf.Clamp(face.y,-1,1))*Mathf.Rad2Deg;
        float wantYaw=0,wantPitch=0;
        if(who)
        {
            var to=who.transform.position+Vector3.up*1.5f-visor.position;var flat=Vector3.ProjectOnPlane(to,Vector3.up);
            if(flat.sqrMagnitude>.01f)wantYaw=Mathf.Clamp(Mathf.DeltaAngle(own,Vector3.SignedAngle(front,flat,Vector3.up)),-side,side);
            // The eyes do half of the looking down.
            wantPitch=Mathf.Clamp(Mathf.Atan2(-to.y,flat.magnitude)*Mathf.Rad2Deg*.55f-bent,-up,down);
        }
        yaw=Mathf.SmoothDamp(yaw,wantYaw,ref yawing,lag,95);pitch=Mathf.SmoothDamp(pitch,wantPitch,ref pitching,lag*1.4f,50);
        float ease=share*share*(3-2*share);
        was=helm.localRotation;
        helm.rotation=Quaternion.AngleAxis(yaw*ease,Vector3.up)*Quaternion.AngleAxis(pitch*ease,Vector3.Cross(Vector3.up,face).normalized)*helm.rotation;
        wrote=helm.localRotation;turned=true;
    }
}
