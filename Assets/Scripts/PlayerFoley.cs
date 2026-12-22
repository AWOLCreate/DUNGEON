using UnityEngine;

[DefaultExecutionOrder(9000)]
public sealed class PlayerFoley : MonoBehaviour
{
    CharacterController body;
    NetworkTraveller remote;
    StarterAssets.FirstPersonController motor;
    Inventory pack;
    LiveCharacterAnimation motion;
    Health life;
    Transform left,right;
    bool grounded,started,walking,low,sliding;
    float lastYaw,fall,stepAt,rustle,skidAt;
    int half;
    AudioSource loop;
    void Start()
    {
        remote=GetComponent<NetworkTraveller>();
        body=GetComponent<CharacterController>();
        motor=GetComponent<StarterAssets.FirstPersonController>();
        motion=GetComponent<LiveCharacterAnimation>();
        pack=GetComponent<Inventory>();
        life=GetComponent<Health>();
        var rig=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual")?.GetComponent<Animator>();
        if(!rig || !rig.isHuman || !body || !motion || (!motor && !remote)){enabled=false;return;}
        left=rig.GetBoneTransform(HumanBodyBones.LeftFoot);
        right=rig.GetBoneTransform(HumanBodyBones.RightFoot);
        lastYaw=transform.eulerAngles.y;
    }
    void OnDisable(){if(loop)loop.Stop();loop=null;sliding=false;started=false;}
    void LateUpdate()
    {
        if(!body.enabled || (motor && !motor.enabled) || life.IsDead){OnDisable();return;}
        var p=transform.position;
        var v=remote?remote.velocity:body.velocity;
        float speed=new Vector2(v.x,v.z).magnitude;
        bool floor=remote?remote.grounded:body.isGrounded;
        bool moving=speed>.26f;
        float yaw=transform.eulerAngles.y;
        float turn=Mathf.Abs(Mathf.DeltaAngle(yaw,lastYaw))/Mathf.Max(.001f,Time.deltaTime);
        lastYaw=yaw;
        float load=pack?pack.currentWeight/Mathf.Max(1,pack.MaxWeight):0;
        int side=motion.ContactPhase<.5f?0:1;
        if(started)
        {
            if(grounded && !floor && v.y>.3f){AudioCuePlayer.Play("Jump",p,Bus.Movement);FxBody.Jump(p);}
            if(!floor)fall=Mathf.Max(fall,-v.y);
            if(!grounded && floor)
            {
                if(fall>1.65f)
                {
                    AudioCuePlayer.Play("Land",p,Bus.Movement,fall>6?.65f:.32f);
                    AudioCuePlayer.Play(SurfaceSound.Under(p),p,Bus.Movement,.45f);
                    if(!FxBody.Land(SurfaceSound.Under(p),p,fall) && fall>6)HuntCue.Burst(p,Color.gray,7);
                    stepAt=Time.time+.12f;
                }
                fall=0;
            }
            if((remote?remote.low>.01f:motor.IsLow)!=low || moving!=walking && floor && Time.time>rustle)
            {
                AudioCuePlayer.Play(moving||(remote?remote.low>.01f:motor.IsLow)?"Cloth":"Scuff",p,Bus.Movement,.19f);
                rustle=Time.time+.22f;
            }
            if(floor && !(remote?remote.slide>.05f:motor.Sliding) && (moving || turn>45) && side!=half && Time.time>=stepAt)
            {
                var foot=side==0?left.position:right.position;
                float gain=((remote?remote.low>.01f:motor.IsLow)?.21f:Mathf.Lerp(.31f,.55f,speed/6))*(1+load*.17f);
                string material=SurfaceSound.Under(foot);
                if(material=="Metal" || material=="Gravel")gain*=.78f;
                if(material=="Stone")gain*=.85f; // the person found stone steps (Kista, the guild) too sharp; Art/Sound/warm.py darkened them too
                AudioCuePlayer.Play(material,foot,Bus.Movement,gain,false,155);
                bool loose=material=="Sand" || material=="Dirt" || material=="Gravel";
                if(!FxBody.Step(material,foot,v,speed) && speed>4 && loose)
                    HuntCue.Burst(foot,new Color(.71f,.61f,.52f,.55f),3);
                AudioCuePlayer.Play("Cloth",p+Vector3.up,Bus.Movement,.095f,false,198);
                if(load>.69f)AudioCuePlayer.Play("Equip",p+Vector3.up,Bus.Movement,.12f,false,191);
                stepAt=Time.time+.104f;
            }
        }
        if(sliding!=(remote?remote.slide>.05f:motor.Sliding))
        {
            if(loop)loop.Stop();
            loop=null;
            sliding=(remote?remote.slide>.05f:motor.Sliding);
            AudioCuePlayer.Play(sliding?"Scuff":speed<.25f?"Land":"Release",p,Bus.Movement,.38f);
            if(sliding)loop=AudioCuePlayer.Play("Slide",p,Bus.Movement,.25f,true);
        }
        if(sliding)
        {
            if(loop){loop.transform.position=p;loop.volume=Mathf.Clamp01(speed/7)*.37f;loop.pitch=.72f+speed*.05f;}
            if(floor && Time.time>=skidAt)
            {
                skidAt=Time.time+.19f;
                AudioCuePlayer.Play(SurfaceSound.Under(p),p,Bus.Movement,.2f);
                if(!FxBody.Slide(SurfaceSound.Under(p),p,-transform.forward))HuntCue.Burst(p,Color.gray,3,-transform.forward);
            }
        }
        FxBody.Breathe(this,speed,low);
        walking=moving;low=(remote?remote.low>.01f:motor.IsLow);half=side;grounded=floor;started=true;
    }
}
