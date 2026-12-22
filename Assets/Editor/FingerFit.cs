using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The person, 2026-12-22: in some grips the index and the little finger do not close on the handle. Everything that is held by a
// haft, stem or handle is taken up on the player's own body in the running game, and each finger's skin is measured against the
// model's own surface: how far off it (or inside it) the finger is, how far it is closed, and whether there is any handle where it lies.
//   sp.ps1 -Method FingerFit.Run                 the check (GRIPFINGERS lines, exit 1 on a failure)
//   sp.ps1 -Method FingerFit.Run -Extra '-fit'   also works out how far each joint should open and writes Logs/GripFingers.txt
//                                                (copied to Assets/Resources/GripFingers.txt, read by GripFingers)
[InitializeOnLoad]
public static class FingerFit
{
    const string Key="Dungeon.FingerFit";
    // Metres: how far off the handle a finger may stand, and how far its skin may sink into it.
    const float Loose=.004f,Deep=.005f;
    const int Rows=61,Turns=48;const float Step=.003f;
    static readonly string[] Digits={"Index","Middle","Ring","Little"};
    static IEnumerator job;static int count,errors;static PlayerAttack p;static CombatController c;static Inventory bag;
    static FingerFit(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Steps();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;WeaponHold.Shut=false;
        Debug.Log($"GRIPFINGERS results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static void Ok(bool ok,string what){count++;if(!ok)errors++;Debug.Log("GRIPFINGERS "+(ok?"PASS ":"FAIL ")+what);}
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static IEnumerator Steps()
    {
        string was=CharacterSkills.StorageKey;
        CharacterSkills.UseStore("Dungeon.FingerFit.Character");CharacterSkills.ResetCharacter();
        for(int i=0;i<12;i++)CharacterSkills.AwardCampaign("finger-fit-"+i,6,out _);
        for(int i=0;i<60;i++){var add=new int[CharacterStats.Count];add[i%add.Length]=1;CharacterSkills.Allocate(add,out _);}
        for(int i=0;i<200;i++){var add=new int[CharacterStats.Count];add[i%2==0?(int)CharacterStats.Attribute.Strength:(int)CharacterStats.Attribute.Dexterity]=1;if(!CharacterSkills.Allocate(add,out _))break;}
        try{var run=Play();while(run.MoveNext())yield return run.Current;}
        finally{CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);}
    }
    // One finger: its joints, its hand-open turns, and its skin by the joint that carries it.
    sealed class Finger{public string name;public readonly Transform[] joint=new Transform[3];public readonly Quaternion[] rest=new Quaternion[3];public readonly List<int>[] skin={new(),new(),new()};}
    static SkinnedMeshRenderer body;static Vector3[] verts;static BoneWeight[] weights;static Matrix4x4[] bind;static Transform[] bones;
    static readonly Dictionary<bool,Finger[]> hands=new();static readonly Dictionary<bool,List<int>> palms=new();
    static void Skin()
    {
        body=p.GetComponentsInChildren<Animator>().SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>()).First(s=>s.enabled && s.bones.Any(b=>b && b.name=="LeftElbowHelp"));
        verts=body.sharedMesh.vertices;weights=body.sharedMesh.boneWeights;bind=body.sharedMesh.bindposes;bones=body.bones;
        foreach(bool left in new[]{true,false})
        {
            string s=left?"Left":"Right";int hand=Array.FindIndex(bones,b=>b.name==s+"Hand");
            hands[left]=Digits.Select(d=>
            {
                var f=new Finger{name=d};int up=hand;
                for(int j=0;j<3;j++)
                {
                    int i=Array.FindIndex(bones,b=>b.name==s+d+(j+1));f.joint[j]=bones[i];f.rest[j]=bind[up].rotation*Quaternion.Inverse(bind[i].rotation);up=i;
                    for(int v=0;v<verts.Length;v++)if(Share(v,i)>.55f)f.skin[j].Add(v);
                }
                return f;
            }).ToArray();
            palms[left]=Enumerable.Range(0,verts.Length).Where(v=>Share(v,hand)>.95f).ToList();
        }
    }
    static float Share(int v,int b){var w=weights[v];return (w.boneIndex0==b?w.weight0:0)+(w.boneIndex1==b?w.weight1:0)+(w.boneIndex2==b?w.weight2:0)+(w.boneIndex3==b?w.weight3:0);}
    static Vector3 At(int v)
    {
        var w=weights[v];var q=verts[v];
        Vector3 One(int b,float k)=>k<=0?Vector3.zero:(bones[b].localToWorldMatrix*bind[b]).MultiplyPoint3x4(q)*k;
        return One(w.boneIndex0,w.weight0)+One(w.boneIndex1,w.weight1)+One(w.boneIndex2,w.weight2)+One(w.boneIndex3,w.weight3);
    }
    // The handle as its outline about the line it is held by: how far its surface is from that line, by place along it and turn round it.
    sealed class Outline
    {
        public Vector3 at,dir,u,v;public float round;public readonly float[,] r=new float[Rows,Turns];
        public bool Any(float along){int i=Mathf.RoundToInt(along/Step)+Rows/2;if(i<0 || i>=Rows)return false;int n=0;for(int k=0;k<Turns;k++)if(r[i,k]>0)n++;return n>=Turns*.6f;}
        // Above the surface (metres), or nothing where there is no handle.
        public float? Over(Vector3 q)
        {
            var d=q-at;float a=Vector3.Dot(d,dir);if(round>0)return (d-dir*a).magnitude-round;int i=Mathf.RoundToInt(a/Step)+Rows/2;if(i<0 || i>=Rows)return null;
            float x=Vector3.Dot(d,u),y=Vector3.Dot(d,v);int k=((Mathf.RoundToInt(Mathf.Atan2(y,x)/(2*Mathf.PI)*Turns)%Turns)+Turns)%Turns;
            return r[i,k]>0?new Vector2(x,y).magnitude-r[i,k]:null;
        }
    }
    static Outline Trace(Transform model,Vector3 at,Vector3 dir,bool inside)
    {
        var o=new Outline{at=at,dir=dir.normalized};o.u=Vector3.Cross(o.dir,Mathf.Abs(o.dir.y)<.9f?Vector3.up:Vector3.right).normalized;o.v=Vector3.Cross(o.dir,o.u);
        var made=new List<GameObject>();bool back=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
        var walls=new List<MeshCollider>();
        foreach(var f in model.GetComponentsInChildren<MeshFilter>())
        {
            if(!f.sharedMesh || !f.TryGetComponent<MeshRenderer>(out var mr) || !mr.enabled || f.name.Contains("LOD1") || f.name.Contains("LOD2"))continue;
            var g=new GameObject("trace");g.transform.SetPositionAndRotation(f.transform.position,f.transform.rotation);g.transform.localScale=f.transform.lossyScale;
            var m=g.AddComponent<MeshCollider>();m.sharedMesh=f.sharedMesh;walls.Add(m);made.Add(g);
        }
        Physics.SyncTransforms();
        const float far=.055f;
        for(int i=0;i<Rows;i++)for(int k=0;k<Turns;k++)
        {
            float t=k*2*Mathf.PI/Turns;var way=o.u*Mathf.Cos(t)+o.v*Mathf.Sin(t);var foot=at+o.dir*((i-Rows/2)*Step);float best=0;
            foreach(var w in walls)
            {
                // A weapon's grip is met from outside; a handle standing before a shield's board from its own middle.
                if(inside){if(w.Raycast(new Ray(foot,way),out var h,.03f) && (best==0 || h.distance<best))best=h.distance;}
                else if(w.Raycast(new Ray(foot+way*far,-way),out var h,far) && far-h.distance>best)best=far-h.distance;
            }
            o.r[i,k]=best>.05f?0:best;
        }
        Physics.queriesHitBackfaces=back;
        foreach(var g in made)UnityEngine.Object.DestroyImmediate(g);
        return o;
    }
    static (float over,int n) Off(Outline o,IEnumerable<int> skin)
    {
        float least=99;int n=0;
        foreach(var v in skin){var d=o.Over(At(v));if(d==null)continue;n++;least=Mathf.Min(least,d.Value);}
        return (least,n);
    }
    // Degrees this finger is bent from the open hand, all three joints.
    static float Bent(Finger f)=>Enumerable.Range(0,3).Sum(j=>Quaternion.Angle(f.joint[j].localRotation,f.rest[j]));
    // Closes a finger the way a hand does: all of it together until a part meets the handle, then what lies beyond that part goes on.
    // The answer is each joint's share of the way from its closed pose to the open hand; under 0 it closes further than the pose.
    static float[] Close(Finger f,Outline o,bool left)
    {
        var from=f.joint.Select(j=>j.localRotation).ToArray();var share=new float[]{1,1,1};int free=0;
        var palm=palms[left].Select(At).ToArray();
        for(float s=1;s>=-.3f && free<3;s-=.025f)
        {
            var old=(float[])share.Clone();
            for(int j=free;j<3;j++)share[j]=s;
            for(int j=0;j<3;j++)f.joint[j].localRotation=Quaternion.SlerpUnclamped(from[j],f.rest[j],share[j]);
            int met=-1;
            for(int j=2;j>=free;j--)
            {
                bool hit=Off(o,f.skin[j]).over<-.001f;
                if(!hit && s<.1f && j>0)foreach(var v in f.skin[j]){var q=At(v);foreach(var w in palm)if((q-w).sqrMagnitude<.002f*.002f){hit=true;break;}if(hit)break;}
                if(hit){met=j;break;}
            }
            if(met<0)continue;
            for(int j=free;j<=met;j++)share[j]=old[j];
            free=met+1;
        }
        for(int j=0;j<3;j++)f.joint[j].localRotation=from[j];
        return share;
    }
    // Where a round haft of each thickness lies best in the hand: resting on the palm, every finger closing on it about alike. The turns
    // are from the line hafts have now: about the hand's own length (its roll) and about the palm's outward line (toward the little finger).
    static void Line()
    {
        var fs=hands[false];var hand=fs[0].joint[0].parent;var palm=palms[false].Select(v=>hand.InverseTransformPoint(At(v))*hand.lossyScale.x).ToArray();
        foreach(float r in new[]{.012f,.016f,.020f,.025f,.030f,.036f,.043f})
        {
            var found=new List<(float cost,string say)>();
            foreach(float roll in new[]{0f,5,10,15,20,25,30,-5,-10,-15,-20,-25})foreach(float lean in new[]{0f,-8,-16})foreach(float y in new[]{.072f,.082f,.092f,.102f})
            {
                var dir=Quaternion.AngleAxis(roll,Vector3.up)*Quaternion.AngleAxis(lean,Vector3.right)*WeaponHold.HaftLine;
                float x=-.1f;float Clear(float at){var c0=new Vector3(at,y,.003f);float m=99;foreach(var q in palm){var d=q-c0;if(Mathf.Abs(Vector3.Dot(d,dir))>.05f)continue;m=Mathf.Min(m,Vector3.ProjectOnPlane(d,dir).magnitude-r);}return m;}
                while(x<0 && Clear(x)>-.001f)x+=.001f;
                var o=new Outline{at=hand.position+hand.rotation*new Vector3(x,y,.003f),dir=hand.rotation*dir,round=r};
                var got=new List<float[]>();float cost=0;var over=new List<float>();
                foreach(var f in fs)
                {
                    var s=Close(f,o,false);got.Add(s);var from=f.joint.Select(j=>j.localRotation).ToArray();
                    for(int j=0;j<3;j++)f.joint[j].localRotation=Quaternion.SlerpUnclamped(from[j],f.rest[j],s[j]);
                    float gap=Off(o,f.skin[1].Concat(f.skin[2])).over;over.Add(gap);
                    for(int j=0;j<3;j++)f.joint[j].localRotation=from[j];
                    cost+=Mathf.Abs(gap)*60;
                }
                float mean=got.Average(s=>s[0]);cost+=got.Sum(s=>Mathf.Abs(s[0]-mean)+.3f*Mathf.Abs(s[1]-got.Average(q=>q[1])));cost+=Mathf.Abs(lean)*.01f;
                found.Add((cost,$"roll {roll} lean {lean} y {y:0.000} x {x:0.000} cost {cost:0.00}; shares {string.Join(" | ",got.Select(s=>$"{s[0]:0.00} {s[1]:0.00} {s[2]:0.00}"))}; gaps {string.Join(" ",over.Select(g=>(g*1000).ToString("0")))}"));
            }
            foreach(var f in found.OrderBy(f=>f.cost).Take(6))Debug.Log($"GRIPFINGERS line r {r*1000:0} {f.say}");
            Debug.Log($"GRIPFINGERS line r {r*1000:0} as it is: {found.Where(f=>f.say.StartsWith("roll 0 lean 0 ")).OrderBy(f=>f.cost).First().say}");
        }
    }
    static string V3(Vector3 v)=>$"({v.x*1000:0},{v.y*1000:0},{v.z*1000:0})";
    static Camera eye;static RenderTexture shot;
    // Close pictures of a hand on its handle: along the handle from either end, and from the finger and the back side.
    static void Look(string name,Transform hand,Vector3 at,Vector3 line)
    {
        if(!eye){eye=new GameObject("Finger eye").AddComponent<Camera>();eye.enabled=false;eye.fieldOfView=30;eye.nearClipPlane=.02f;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.55f,.58f,.62f);shot=new RenderTexture(420,420,24){antiAliasing=4};
            var lamp=eye.gameObject.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=3;lamp.intensity=1.2f;}
        var dir=line.normalized;var palm=hand.position;var toFingers=Vector3.ProjectOnPlane(at-palm,dir).normalized;var side=Vector3.Cross(dir,toFingers);
        var page=new Texture2D(420*6,420,TextureFormat.RGB24,false);int n=0;
        foreach(var way in new[]{dir,-dir,side,-side,toFingers,(toFingers+side*.6f+dir*.5f).normalized})
        {
            eye.transform.position=at+way*.5f;eye.transform.LookAt(at,Mathf.Abs(Vector3.Dot(way,dir))>.9f?toFingers:dir);eye.targetTexture=shot;eye.Render();
            RenderTexture.active=shot;page.ReadPixels(new Rect(0,0,420,420),420*n++,0);RenderTexture.active=null;
        }
        page.Apply();File.WriteAllBytes($"Logs/FingerFit/{name}.png",page.EncodeToPNG());UnityEngine.Object.Destroy(page);
    }
    static string V(Vector3 v)=>$"({v.x:0.00},{v.y:0.00},{v.z:0.00})";
    static int Give(ItemDefinition d){bag.AddItem(d.Create());return bag.items.FindLastIndex(i=>i.definition==d && !i.equipped);}
    static IEnumerable<object> Hold(ItemDefinition d,GearSlot slot)
    {
        int at=Give(d);if(at<0)yield break;
        if(slot==GearSlot.OffHand)bag.items[at].offHand=true;
        for(float until=Time.time+3;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,slot);yield return null;}
        if(!bag.items[at].equipped)Debug.Log($"GRIPFINGERS note could not equip {d.name}");
    }
    static IEnumerator Play()
    {
        while(!(p=UnityEngine.Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        foreach(var _ in Wait(2))yield return null;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        bag=p.GetComponent<Inventory>();c=p.GetComponent<CombatController>();bag.bonusMaxWeight+=500;
        Skin();
        bool fit=Array.IndexOf(Environment.GetCommandLineArgs(),"-fit")>=0;
        var table=new SortedDictionary<string,string>(StringComparer.Ordinal);
        var all=new[]{"Armory","Loadout"}.SelectMany(f=>Resources.LoadAll<ItemDefinition>(f)).Distinct().OrderBy(d=>d.name).ToArray();
        var sword=all.First(d=>d.name=="ArmoryIronSword");
        // -look 'A,B': only these, with the hand close up from four sides (Logs/FingerFit).
        var args=Environment.GetCommandLineArgs();int li=Array.IndexOf(args,"-look");
        if(li>=0){var names=args[li+1].Split(',');all=all.Where(d=>names.Contains(d.name)).ToArray();Directory.CreateDirectory("Logs/FingerFit");}
        if(Array.IndexOf(args,"-line")>=0)
        {
            foreach(var _ in Hold(all.First(d=>d.name=="ArmoryIronSword"),GearSlot.MainHand))yield return null;
            WeaponHold.Shut=true;foreach(var _ in Wait(1))yield return null;yield return new WaitForEndOfFrame();Line();yield break;
        }
        foreach(bool left in new[]{true,false})
        {
            string s=left?"Left":"Right";Vector3 M(string n)=>bind[Array.FindIndex(bones,b=>b.name==n)].inverse.GetColumn(3);var turn=bind[Array.FindIndex(bones,b=>b.name==s+"Hand")].rotation;
            Debug.Log($"GRIPFINGERS note {s} knuckle row in the hand's frame {turn*(M(s+"Index1")-M(s+"Little1")).normalized}, haft line {WeaponHold.HaftLine}; knuckles {string.Join(" ",Digits.Select(d=>V3(turn*(M(s+d+"1")-M(s+"Hand")))))}");
        }
        // -shieldarm: the player's own view of the shield arm, carried and on guard, for a few settings of it.
        if(Array.IndexOf(args,"-shieldarm")>=0)
        {
            var own=p.playerCamera?p.playerCamera:Camera.main;var big=new RenderTexture(640,360,24){antiAliasing=4};var fields=new[]{(FirstPersonViewModel.ShieldElbow,FirstPersonViewModel.ShieldBend),(new Vector3(-.9f,.15f,-.3f),1f),(new Vector3(-.8f,-.15f,-.5f),1f),(new Vector3(-.95f,0,-.2f),.75f)};
            Directory.CreateDirectory("Logs/FingerFit");
            foreach(var name in new[]{"ArmoryWoodenShield","TowerShield","Greatshield"})
            {
                bag.ClearItems();foreach(var _ in Wait(.3f))yield return null;
                foreach(var _ in Hold(sword,GearSlot.MainHand))yield return null;foreach(var _ in Hold(all.First(d=>d.name==name),GearSlot.OffHand))yield return null;
                var page=new Texture2D(640*4,720,TextureFormat.RGB24,false);
                for(int k=0;k<4;k++)
                {
                    (FirstPersonViewModel.ShieldElbow,FirstPersonViewModel.ShieldBend)=fields[k];
                    for(int up=0;up<2;up++)
                    {
                        c.SetGuardInput(up==1);foreach(var _ in Wait(.9f))yield return null;yield return new WaitForEndOfFrame();
                        var keep=own.targetTexture;own.targetTexture=big;own.Render();own.targetTexture=keep;RenderTexture.active=big;page.ReadPixels(new Rect(0,0,640,360),640*k,360*(1-up));RenderTexture.active=null;
                    }
                }
                c.SetGuardInput(false);page.Apply();File.WriteAllBytes($"Logs/FingerFit/Arm_{name}.png",page.EncodeToPNG());
            }
            yield break;
        }
        foreach(var d in all.Where(d=>d.equippedModel && (d.category==ItemKind.Weapon || d.slot==GearSlot.OffHand)))
        {
            bool off=d.slot==GearSlot.OffHand,shield=CombatController.IsShield(d);
            c.SetGuardInput(false);bag.ClearItems();foreach(var _ in Wait(.3f))yield return null;
            if(off)foreach(var _ in Hold(sword,GearSlot.MainHand))yield return null;
            foreach(var _ in Hold(d,off?GearSlot.OffHand:GearSlot.MainHand))yield return null;
            foreach(var _ in Wait(1.1f))yield return null;
            for(int grip=0;grip<2;grip++)
            {
                if(grip==1)
                {
                    // The other grip, where the item has one.
                    var it=bag.items.FirstOrDefault(i=>i.definition==d && i.equipped);
                    if(off || it==null || Grips.Rule(d)!=HandRule.Versatile)break;
                    bool before=c.HeldTwoHanded;it.twoHands=!it.twoHands;bag.GripCommit();foreach(var _ in Wait(1))yield return null;
                    if(c.HeldTwoHanded==before)break;
                }
                string how=c.HeldTwoHanded?"2H":"1H";
                foreach(bool left in new[]{false,true})
                {
                    var main=c.Contact.Model;var other=c.Contact.OffModel;Transform model=null;
                    if(!left && !off)model=main;
                    else if(left && off)model=other;
                    else if(left && !off && c.Weapon && c.Weapon.paired)model=WeaponArts.Of(c)?WeaponArts.Of(c).Twin:null;
                    else if(left && !off && c.HeldTwoHanded && WeaponHold.Joined(c))model=main;
                    if(!model || c.Style && !off && (c.Style.name is "MovesFist" or "MovesClaws" || d.conduit==ConduitKind.RunicGauntlet))continue;
                    yield return new WaitForEndOfFrame();
                    foreach(int pass in fit?new[]{0,1}:new[]{0})
                    {
                        WeaponHold.Shut=pass==1;
                        if(pass==1)for(int i=0;i<4;i++)yield return null;
                        yield return new WaitForEndOfFrame();
                        var hand=p.GetComponentsInChildren<Transform>().First(t=>t==hands[left][0].joint[0].parent);
                        var s=GripSeat.Of(d);
                        var line=shield && s.upright?model.up:shield||d.conduit==ConduitKind.Grimoire||s.right<=0&&off?hand.rotation*WeaponHold.HaftLine:model.rotation*Quaternion.Inverse(s.turn)*Vector3.up;
                        var at=model.TransformPoint(shield||off?s.core:s.core);
                        // Along the haft to where this hand is; a model with no measures of its own is held at the fist's middle.
                        var fist=hand.TransformPoint(Vector3.zero)+hand.rotation*(left?WeaponHold.FistLeft:WeaponHold.FistRight);
                        if(!shield && s.right<=0)at=fist;
                        if(!shield)at+=line.normalized*Vector3.Dot(fist-at,line.normalized);
                        var o=Trace(model,at,line,shield);
                        string key=d.equippedModel.name+(left?" L":c.HeldTwoHanded?" R2":" R");
                        if(pass==0)
                        {
                            if(li>=0)Look($"{d.name}_{how}_{(left?"L":"R")}",hand,shield?at:fist,line);
                            var said=new List<string>();bool ok=true;
                            foreach(var f in hands[left])
                            {
                                var (over,n)=Off(o,f.skin[1].Concat(f.skin[2]).Concat(f.skin[0]));
                                float along=Vector3.Dot((f.joint[1].position+f.joint[2].position)*.5f-at,o.dir);bool there=o.Any(along);
                                bool good=!there || over<=Loose && over>=-Deep;ok&=good;
                                said.Add($"{f.name} {(there?$"{over*1000:0.0} mm":"no handle there")} bent {Bent(f):0}{(good?"":" !")}");
                            }
                            float thick=0;int hits=0;for(int i=Rows/2-5;i<=Rows/2+5;i++)for(int k=0;k<Turns;k++)if(o.r[i,k]>0){thick+=o.r[i,k];hits++;}
                            string line2=$"{d.name} ({d.equippedModel.name}) {how} {(left?"left":"right")}: {string.Join(", ",said)}; handle {(hits>0?thick/hits*1000:0):0} mm half thick, {Vector3.Distance(at,fist)*1000:0} mm from the fist's middle";
                            if(hits==0)Debug.Log("GRIPFINGERS note no handle "+line2);else Ok(ok,line2);
                        }
                        else if(!table.ContainsKey(key))
                        {
                            if(d.conduit==ConduitKind.Grimoire || d.light==LightKind.Lantern)continue;
                            var there=hands[left].Select(f=>o.Any(Vector3.Dot((f.joint[1].position+f.joint[2].position)*.5f-at,o.dir))).ToArray();
                            if(!there.Any(x=>x))continue;
                            var got=hands[left].Select(f=>Close(f,o,left)).ToArray();
                            // A finger past the end of the handle goes with its neighbour.
                            for(int i=0;i<4;i++)if(!there[i]){int near=Enumerable.Range(0,4).Where(k=>there[k]).OrderBy(k=>Mathf.Abs(k-i)).First();got[i]=got[near].Select(x=>shield?x*.4f:Mathf.Min(x,.6f)).ToArray();}
                            table[key]=string.Join(" ",got.SelectMany(x=>x).Select(x=>x.ToString("0.00#",CultureInfo.InvariantCulture)));
                        }
                    }
                    WeaponHold.Shut=false;for(int i=0;i<3;i++)yield return null;
                }
                if(shield)
                    foreach(bool up in new[]{false,true})
                    {
                        c.SetGuardInput(up);foreach(var _ in Wait(.7f))yield return null;yield return new WaitForEndOfFrame();
                        var eye=UnityEngine.Object.FindAnyObjectByType<FirstPersonViewModel>().transform;var to=Quaternion.Inverse(p.transform.rotation);
                        Transform N(string n)=>eye.Find(n);var bone=bones.ToDictionary(b=>b.name);
                        string Arm(Func<string,Vector3> a){Vector3 x=a("LeftUpperArm"),y=a("LeftLowerArm"),z=a("LeftHand");return $"elbow {Vector3.Angle(x-y,z-y):0}, upper arm {V((y-x).normalized)}, forearm {V((z-y).normalized)}";}
                        Debug.Log($"GRIPFINGERS note shield arm {d.name} {(up?"guard":"carried")}: body {Arm(n=>to*bone[n].position)}, shoulder to hand {V(to*(bone["LeftHand"].position-bone["LeftUpperArm"].position))}; view {Arm(n=>N(n).localPosition)}, elbow at {V(N("LeftLowerArm").localPosition)}, hand at {V(N("LeftHand").localPosition)}");
                    }
                c.SetGuardInput(false);
            }
        }
        if(fit){Directory.CreateDirectory("Logs");File.WriteAllLines("Logs/GripFingers.txt",table.Select(x=>x.Key+" "+x.Value));Debug.Log($"GRIPFINGERS fitted {table.Count} hands");}
    }
}
