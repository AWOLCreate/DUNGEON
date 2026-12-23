using UnityEngine;

// The weight of the arms and what they carry, laid over the pose: a breath, a step, the lag of a turn of the head, a landing, a blow
// that jars. Damped springs, driven by what the player's body really does. Nothing here moves the camera, and every part of it can be
// turned down (GameSettings.ViewSway, ViewBob).
public sealed class FirstPersonMotion
{
    // One spring for a value of three parts: hz how quick, z how damped (1: no overshoot).
    public struct Spring
    {
        public Vector3 at,speed;
        public void Step(Vector3 to,float hz,float z,float dt)
        {
            // Small fixed steps, so a slow frame settles as a fast one does.
            for(float left=Mathf.Min(dt,.1f);left>0;left-=1f/240)
            {
                float d=Mathf.Min(left,1f/240),w=hz*Mathf.PI*2;
                speed+=(w*w*(to-at)-2*z*w*speed)*d;at+=speed*d;
            }
        }
    }
    Spring place,lean,jarAt,jarTurn;
    Quaternion looked=Quaternion.identity;bool seen;Vector3 paced;float stride,bobbing,breath,air,rush;
    float fall;bool stood=true;
    public float Pump;
    public Vector3 Move {get;private set;}
    public Vector3 Turn {get;private set;}        // degrees: pitch, yaw, roll
    // A jolt: metres a second and degrees a second given to the hands at once.
    public void Jar(Vector3 push,Vector3 twist){jarAt.speed+=push;jarTurn.speed+=twist;}
    public void Reset(){place=lean=jarAt=jarTurn=default;seen=false;}
    // velocity in the view's own yaw frame; weight 0 to 1.
    public void Step(Quaternion look,Vector3 velocity,bool grounded,float crouch,float slide,float weight,float steady,float sway,float bob,float dt)
    {
        if(dt<=0)return;
        var d=Vector3.zero;
        if(seen)
        {
            var q=Quaternion.Inverse(looked)*look;q.ToAngleAxis(out float angle,out var axis);
            if(angle>180)angle-=360;
            if(float.IsFinite(axis.x) && Mathf.Abs(angle)<60)d=axis*(angle/dt);
        }
        looked=look;seen=true;
        // The hands trail a turning head and come up to it again; heavy things trail further and slower.
        d=Vector3.ClampMagnitude(d,420)*sway*(1-.6f*steady);
        float heavy=Mathf.Lerp(.7f,1.35f,weight);
        lean.Step(new Vector3(-d.x*.016f,-d.y*.018f,d.y*.010f)*heavy,Mathf.Lerp(3.4f,2.1f,weight),.82f,dt);
        var flat=new Vector3(velocity.x,0,velocity.z);float pace=flat.magnitude;
        var change=Vector3.ClampMagnitude((flat-paced)/Mathf.Max(dt,1e-3f),30);paced=Vector3.Lerp(paced,flat,1-Mathf.Exp(-14*dt));
        if(grounded && !stood)
        {
            float hard=Mathf.Clamp01((-fall-2)/9);
            // Hands in the middle of a blow are braced: coming down does not turn the edge back.
            float give=1-.75f*steady;Jar(new Vector3(0,-(.18f+.62f*hard)*(.8f+.4f*weight),0)*give,new Vector3(26+70*hard,0,0)*give);
        }
        else if(!grounded && stood && velocity.y>1)Jar(new Vector3(0,-.22f,0),new Vector3(16,0,0));
        stood=grounded;if(!grounded)fall=velocity.y;
        air=Mathf.MoveTowards(air,grounded?0:1,dt*5);
        var want=new Vector3(-velocity.x*.0030f,Mathf.Clamp(-velocity.y,-5,7)*.0034f*air,-velocity.z*.0022f)*sway-change*(.00035f*sway)*heavy;
        want+=new Vector3(.012f,-.010f,-.015f)*crouch+new Vector3(.02f,.012f,-.02f)*slide;
        place.Step(want,Mathf.Lerp(3.2f,2.2f,weight),.9f,dt);
        // A step: down onto each foot, over toward it, the hands a moment behind. About a stride and a half a second at a walk.
        bobbing=Mathf.Lerp(bobbing,grounded?Mathf.Clamp01(pace/4)*(1-slide):0,1-Mathf.Exp(-7*dt));
        rush=Mathf.Lerp(rush,Mathf.InverseLerp(4.2f,6.2f,pace),1-Mathf.Exp(-6*dt));
        stride+=dt*Mathf.Lerp(5.6f,8.8f,Mathf.InverseLerp(1.5f,6.2f,pace))*(pace>.2f?1:0);
        float b=bobbing*bob*(1-.7f*steady)*Mathf.Lerp(1,3.1f,rush);
        var step=new Vector3(Mathf.Sin(stride)*.0062f,-Mathf.Abs(Mathf.Cos(stride))*.0074f+.0037f,Mathf.Sin(stride*2+.6f)*.0024f)*b;
        var rock=new Vector3(Mathf.Sin(stride*2-.5f)*.55f,Mathf.Sin(stride-.4f)*.75f,-Mathf.Sin(stride-.2f)*.9f)*b;
        // Arms pump against each other in a run.
        Pump=Mathf.Sin(stride)*b*Mathf.Clamp01(rush);
        breath+=dt*Mathf.Lerp(1.45f,2.5f,bobbing);
        float still=(1-.6f*bobbing)*(1-.5f*steady);
        step+=new Vector3(0,Mathf.Sin(breath)*.0021f,Mathf.Sin(breath*.5f+1)*.0010f)*still;
        rock+=new Vector3(-Mathf.Sin(breath-.5f)*.36f,Mathf.Sin(breath*.37f)*.28f,0)*still;
        jarAt.Step(Vector3.zero,Mathf.Lerp(5.2f,3.4f,weight),.62f,dt);jarTurn.Step(Vector3.zero,Mathf.Lerp(5.0f,3.2f,weight),.58f,dt);
        Move=place.at+step+Vector3.ClampMagnitude(jarAt.at,.09f);Turn=lean.at+rock+Vector3.ClampMagnitude(jarTurn.at,16);
    }
}
