using UnityEngine;
using System.Collections.Generic;
using System.IO;

// Drive imported Generic clips and socket queries from the same clock.
public sealed class MonsterMotion
{
    readonly Dictionary<string,AnimationClip> clips=new();
    readonly Dictionary<string,Transform> sockets=new();
    readonly GameObject model;
    readonly Transform[] joints;
    readonly Quaternion[] from;
    readonly Vector3[] start;
    readonly MonsterPoseBank poses;
    readonly Transform[] channels;
    internal string Clip=>playing;
    // After a clip has been laid on the body whole: a boss carried from one blow into another eases it over from there (BossFlow.cs).
    internal System.Action Settled;
    // Whether it moves by a baked bank, the only thing a player build can pose it from.
    internal bool Baked=>channels!=null;
    internal float Sample {get;private set;}
    string playing;
    float fade,cycle,blend=.1f;
    bool warned;
    public MonsterMotion(GameObject visual,MonsterDefinition def)
    {
        model=visual;
        foreach(var c in def.clips)clips[c.name.Split('|')[^1]]=c;
        joints=model.GetComponentsInChildren<Transform>();
        from=new Quaternion[joints.Length];
        start=new Vector3[joints.Length];
        foreach(var t in joints)sockets[t.name]=t;
        if(model.TryGetComponent<Animator>(out var animator))animator.enabled=false;
        poses=MonsterPoseBank.Load(def);
        if(poses!=null)channels=poses.Bind(model.transform);
        Apply(clips["Idle"],0);
    }
    static readonly Dictionary<AnimationClip,string> clipNames=new();
    void Apply(AnimationClip clip,float t)
    {
        // The clip's name, kept: Object.name makes a new string every time it is read.
        if(!clipNames.TryGetValue(clip,out var called))clipNames[clip]=called=clip.name;
        if(channels!=null && poses.Sample(called,t,channels))return;
        // A player build cannot sample generic clips: without a baked bank the creature keeps its pose (warned once).
        if(!Application.isEditor){if(!warned){warned=true;Debug.LogWarning("No baked poses for "+model.name+" "+clip.name+": run DUNGEON/Animation/Rebuild creature poses");}return;}
        clip.SampleAnimation(model,t*clip.length);
    }
    public Vector3 Point(string socket)=>sockets[socket].position;
    public Transform Joint(string name)=>sockets.TryGetValue(name,out var t)?t:null;
    public float Length(string id)=>clips[id].length;
    // How long a change of clip blends, by what it changes to: a blow lands at once, a gait shift is quick, settling
    // into a rest or a guard takes its time.
    internal static float Blend(string id)=>id switch
    {
        "Flinch" or "HeavyHit" or "Parried" or "Death"=>.05f,
        "Walk" or "Run" or "StrafeL" or "StrafeR" or "Back" or "Start" or "Stop" or "TurnLeft" or "TurnRight"=>.14f,
        "Idle" or "Guard" or "Alert" or "Stunned" or "Recover"=>.24f,
        _=>.1f
    };
    static bool Gait(string id)=>id is "Walk" or "Run" or "StrafeL" or "StrafeR" or "Back";
    // A caller that knows better than the table says how long the change blends (settle, in seconds).
    public void Play(string id,float progress=-1,float speed=1,float settle=-1)
    {
        // One that only ever stands (a Vigil Saint) has no motion for this.
        if(!clips.TryGetValue(id,out var clip))return;
        carried=null;
        if(playing!=id)
        {
            for(int i=0;i<joints.Length;i++)
            {
                from[i]=joints[i].localRotation;
                start[i]=joints[i].localPosition;
            }
            // Walk and run share the footfall: the new gait picks up where the feet are instead of from its first frame.
            cycle=playing!=null && Gait(playing) && Gait(id) && progress<0?Sample*clip.length:0;
            // A clip that leads into a blow (Swing_Reverse) ends exactly in it: nothing to smooth, and the blade must not lag.
            fade=0;blend=playing!=null && playing.IndexOf('_')>0 && playing.EndsWith(id)?.0001f:settle>0?settle:Blend(id);playing=id;
        }
        cycle+=Time.deltaTime*speed;
        Sample=progress<0?cycle%clip.length/clip.length:Mathf.Clamp01(progress);
        Apply(clip,Sample);
        fade+=Time.deltaTime/blend;
        if(fade>=1){Settled?.Invoke();return;}
        float w=fade*fade*(3-2*fade);
        for(int i=0;i<joints.Length;i++)
        {
            var j=joints[i];
            // Never the visual root: no clip moves it, and an overlay on it (ExecutionBody) would be blended in for good.
            if(j==model.transform)continue;
            j.localRotation=Quaternion.Slerp(from[i],j.localRotation,w);
            j.localPosition=Vector3.Lerp(start[i],j.localPosition,w);
        }
    }
    // Leads the body over from one clip into the middle of another without stopping it: every joint keeps the speed it had and loses, within
    // `over` seconds, what still parts it from where the new clip wants it. pace: how much of the clip passes in a second.
    Vector3[] turned,turning,moved,moving;
    Quaternion[] priorTurn;
    float gone,span;
    string carried;
    public void Carry(string id,float progress,float pace,float over)
    {
        if(!clips.TryGetValue(id,out var clip))return;
        progress=Mathf.Clamp01(progress);
        if(playing!=id || carried!=id)
        {
            const float h=1/60f;int n=joints.Length;
            turned??=new Vector3[n];turning??=new Vector3[n];moved??=new Vector3[n];moving??=new Vector3[n];priorTurn??=new Quaternion[n];
            for(int i=0;i<n;i++){from[i]=joints[i].localRotation;start[i]=joints[i].localPosition;turning[i]=moving[i]=Vector3.zero;}
            if(playing!=null && playing!=id && clips.TryGetValue(playing,out var was) && Sample*was.length>h)
            {
                Apply(was,Sample-h/was.length);
                for(int i=0;i<n;i++){turning[i]=Turned(from[i],joints[i].localRotation)/h;moving[i]=(start[i]-joints[i].localPosition)/h;}
            }
            Apply(clip,Mathf.Max(0,progress-pace*h));
            for(int i=0;i<n;i++){turned[i]=joints[i].localPosition;priorTurn[i]=joints[i].localRotation;}
            Apply(clip,progress);
            for(int i=0;i<n;i++)
            {
                // Its speed against the new clip's own, held to what the way it has to go can take up.
                turning[i]-=Turned(joints[i].localRotation,priorTurn[i])/h;moving[i]-=(joints[i].localPosition-turned[i])/h;
                moved[i]=start[i]-joints[i].localPosition;turned[i]=Turned(from[i],joints[i].localRotation);
                turning[i]=Vector3.ClampMagnitude(turning[i],(1.4f*turned[i].magnitude+.5f)/over);moving[i]=Vector3.ClampMagnitude(moving[i],(1.4f*moved[i].magnitude+.02f)/over);
            }
            playing=carried=id;gone=0;span=over;fade=1;
        }
        else gone+=Time.deltaTime;
        Sample=progress;
        Apply(clip,progress);
        if(gone>=span)return;
        for(int i=0;i<joints.Length;i++)
        {
            var j=joints[i];
            if(j==model.transform)continue;
            var a=Left(turned[i],turning[i],span,gone);float angle=a.magnitude;
            if(angle>1e-5f)j.localRotation=Quaternion.AngleAxis(angle*Mathf.Rad2Deg,a/angle)*j.localRotation;
            j.localPosition+=Left(moved[i],moving[i],span,gone);
        }
    }
    // The turn that takes b to a, as an axis times an angle.
    static Vector3 Turned(Quaternion a,Quaternion b)
    {
        var q=a*Quaternion.Inverse(b);if(q.w<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
        var v=new Vector3(q.x,q.y,q.z);float s=v.magnitude;
        return s<1e-6f?v*2:v*(2*Mathf.Atan2(s,q.w)/s);
    }
    // What is left after t seconds of an offset that starts moving at `speed` and is gone, and still, at `over`.
    internal static Vector3 Left(Vector3 offset,Vector3 speed,float over,float t)
    {
        float u=Mathf.Clamp01(t/over),u3=u*u*u,u4=u3*u,u5=u4*u;
        return offset*(1-10*u3+15*u4-6*u5)+speed*(over*(u-6*u3+8*u4-3*u5));
    }
}

// Immutable samples are shared across all creatures; only the bindings are per instance.
sealed class MonsterPoseBank
{
    static readonly Dictionary<string,MonsterPoseBank> cache=new();
    readonly string[] paths;
    readonly Dictionary<string,(Vector3 p,Quaternion q)[]> clips=new();
    // The bank sits beside the creature's definition (MonsterPoseBake.Paths).
    static readonly string[] Folders={"Hunt/","Kista/","Mimic/","World/Hollowdeep/Creatures/","World/Cathedral/Creatures/",CreatureBody.Home};
    public static MonsterPoseBank Load(MonsterDefinition def)
    {
        string key=null;TextAsset data=null;
        string called=def.motion.Length>0?def.motion:def.borrowed?def.frame.ToString():def.name;
        foreach(var folder in Folders){key=folder+called+"Motion";if(cache.TryGetValue(key,out var known))return known;data=Resources.Load<TextAsset>(key);if(data)break;}
        if(!data)return null;
        return cache[key]=new MonsterPoseBank(data.bytes);
    }
    MonsterPoseBank(byte[] bytes)
    {
        using var input=new BinaryReader(new MemoryStream(bytes));
        paths=new string[input.ReadInt32()];
        for(int i=0;i<paths.Length;i++)paths[i]=input.ReadString();
        int count=input.ReadInt32();
        for(int c=0;c<count;c++)
        {
            var name=input.ReadString();
            var frames=new (Vector3,Quaternion)[(input.ReadInt32()+1)*paths.Length];
            for(int i=0;i<frames.Length;i++)
                frames[i]=(new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle()),
                    new Quaternion(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle()));
            clips.Add(name,frames);
        }
    }
    public Transform[] Bind(Transform root)
    {
        var result=new Transform[paths.Length];
        for(int i=0;i<paths.Length;i++)
        {
            result[i]=paths[i].Length==0?root:root.Find(paths[i]);
            if(!result[i])throw new InvalidDataException("Rebake creature pose: "+paths[i]);
        }
        return result;
    }
    public bool Sample(string name,float t,Transform[] targets)
    {
        if(!clips.TryGetValue(name,out var data))return false;
        int last=data.Length/paths.Length-1;
        float time=Mathf.Clamp01(t)*last;
        int frame=Mathf.Min(last-1,(int)time);
        float f=time-frame;
        for(int i=0;i<paths.Length;i++)
        {
            // A replica may use the visual root itself for its network transform.
            if(paths[i].Length==0)continue;
            int a=frame*paths.Length+i,b=a+paths.Length;
            targets[i].SetLocalPositionAndRotation(Vector3.Lerp(data[a].p,data[b].p,f),
                Quaternion.Slerp(data[a].q,data[b].q,f));
        }
        return true;
    }
}
