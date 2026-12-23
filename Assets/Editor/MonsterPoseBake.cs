using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Generic FBX curves sampled in Editor can be stripped in standalone players.
// Bake the same local space channels that drive gameplay sockets, not world poses.
public static class MonsterPoseBake
{
    [MenuItem("DUNGEON/Animation/Rebuild creature poses")]
    public static void Run()
    {
        foreach(string path in Paths)Bake(path);
    }
    // Every creature a player build can meet (MonsterPoseBank looks for the bank beside its definition).
    public static readonly string[] Paths={"Hunt/Scavenger","Hunt/Hound","Hunt/Brute","Hunt/Skeleton","Hunt/Knight","Hunt/Spider","Hunt/Broodmother","Hunt/Bat","Kista/Regent","Mimic/Mimic",
        "World/Hollowdeep/Creatures/Crystalback","World/Hollowdeep/Creatures/Burrower","World/Hollowdeep/Creatures/Sentinel","World/Hollowdeep/Creatures/Deepcrawler","World/Hollowdeep/Creatures/Colossus",
        "World/Cathedral/Creatures/Crab","World/Cathedral/Creatures/SeaBishop","World/Cathedral/Creatures/Relicback","World/Cathedral/Creatures/Penitent","World/Cathedral/Creatures/SluiceEel","World/Cathedral/Creatures/VigilSaint","World/Cathedral/Creatures/Immured","World/Cathedral/Creatures/Votive"};
    // A remade flyer (the Bat) is drawn dying at the height of the floor, but its body hangs `aloft` above it: the way down is laid under its death.
    static float Fall(MonsterDefinition def,AnimationClip clip,float t)
    {
        if(def.aloft<=0 || !AssetDatabase.GetAssetPath(clip).Contains("/Bestiary/"))return 0;
        string name=clip.name.Split('|')[^1];
        if(name=="Dead")return def.aloft;
        if(name!="Death")return 0;
        float down=Mathf.Clamp01((t-.12f)/(clip.length*.8f-.12f));
        return def.aloft*down*down;
    }
    public static void Bake(string path)
    {
        {
            var def=Resources.Load<MonsterDefinition>(path);
            var root=UnityEngine.Object.Instantiate(def.prefab);
            try
            {
                var brain=root.GetComponent<MonsterBrain>();
                var model=brain?brain.visual:root;
                // What hangs and swings, and the marks it is kept off by, are moved by TideSway and never by a clip.
                var joints=System.Array.FindAll(model.GetComponentsInChildren<Transform>(),t=>!t.name.StartsWith("Sway") && !t.name.StartsWith("Guard_"));
                using var buffer=new MemoryStream();
                using var writer=new BinaryWriter(buffer);
                writer.Write(joints.Length);
                foreach(var joint in joints)writer.Write(AnimationUtility.CalculateTransformPath(joint,model.transform));
                writer.Write(def.clips.Length);
                foreach(var clip in def.clips)
                {
                    int steps=Mathf.Max(1,Mathf.CeilToInt(clip.length*45));
                    writer.Write(clip.name);
                    writer.Write(steps);
                    for(int i=0;i<=steps;i++)
                    {
                        clip.SampleAnimation(model,clip.length*i/steps);
                        float fall=Fall(def,clip,clip.length*i/steps);
                        foreach(var joint in joints)
                        {
                            var p=joint.localPosition;
                            if(fall>0 && joint.parent==model.transform)p-=joint.parent.InverseTransformVector(Vector3.up*fall);
                            var q=joint.localRotation;
                            writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);
                            writer.Write(q.x);writer.Write(q.y);writer.Write(q.z);writer.Write(q.w);
                        }
                    }
                }
                writer.Flush();
                string file="Assets/Resources/"+path+"Motion.bytes";
                File.WriteAllBytes(file,buffer.ToArray());
                AssetDatabase.ImportAsset(file);
                Debug.Log($"Pose bank {file}: {joints.Length} joints, {def.clips.Length} clips, {buffer.Length} bytes");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
