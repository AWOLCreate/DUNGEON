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
    internal float Sample {get;private set;}
    string playing;
    float fade,cycle;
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
    void Apply(AnimationClip clip,float t)
    {
        if(channels!=null && poses.Sample(clip.name,t,channels))return;
        // A player build cannot sample generic clips: without a baked bank the creature keeps its pose (warned once).
        if(!Application.isEditor){if(!warned){warned=true;Debug.LogWarning("No baked poses for "+model.name+" "+clip.name+": run DUNGEON/Animation/Rebuild creature poses");}return;}
        clip.SampleAnimation(model,t*clip.length);
    }
    public Vector3 Point(string socket)=>sockets[socket].position;
    public Transform Joint(string name)=>sockets.TryGetValue(name,out var t)?t:null;
    public float Length(string id)=>clips[id].length;
    public void Play(string id,float progress=-1,float speed=1)
    {
        var clip=clips[id];
        if(playing!=id)
        {
            for(int i=0;i<joints.Length;i++)
            {
                from[i]=joints[i].localRotation;
                start[i]=joints[i].localPosition;
            }
            fade=cycle=0;playing=id;
        }
        cycle+=Time.deltaTime*speed;
        Sample=progress<0?cycle%clip.length/clip.length:Mathf.Clamp01(progress);
        Apply(clip,Sample);
        fade+=Time.deltaTime*10;
        if(fade>=1)return;
        for(int i=0;i<joints.Length;i++)
        {
            var j=joints[i];
            j.localRotation=Quaternion.Slerp(from[i],j.localRotation,fade);
            j.localPosition=Vector3.Lerp(start[i],j.localPosition,fade);
        }
    }
}

// Immutable samples are shared across all creatures; only the bindings are per instance.
sealed class MonsterPoseBank
{
    static readonly Dictionary<string,MonsterPoseBank> cache=new();
    readonly string[] paths;
    readonly Dictionary<string,(Vector3 p,Quaternion q)[]> clips=new();
    // The bank sits beside the creature's definition (MonsterPoseBake.Paths).
    static readonly string[] Folders={"Hunt/","Kista/","Mimic/","World/Hollowdeep/Creatures/"};
    public static MonsterPoseBank Load(MonsterDefinition def)
    {
        string key=null;TextAsset data=null;
        foreach(var folder in Folders){key=folder+def.name+"Motion";if(cache.TryGetValue(key,out var known))return known;data=Resources.Load<TextAsset>(key);if(data)break;}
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
