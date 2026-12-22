using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// The Vigil Saint is made of two things, and this brings in both of them and a third.
//   The statue   - Saint.fbx: one carved figure for every way it stands, one head with three faces, and the pieces it breaks into (Art/Cathedral/Creatures/
//                  saint/build.py). SaintFigure shows one of them at a time; VigilSaint.fbx is only the bones, for a blade to find.
//   The Immured  - Immured.fbx: what is in it (immured/build.py): hide, linen, relics and hair, each a mesh of its own at three distances, and the places on
//                  it that are molten once more, in the lava's own shader.
//   The statues  - SaintProps.fbx: the same figures as nothing but statues, to be set down anywhere (Resources/World/Cathedral/Statues), and what falls
//                  off them when somebody knocks one down.
public static partial class CathedralBestiary
{
    const string Marbles="Assets/Resources/"+MarbleStatue.Folder;
    [System.Serializable] sealed class Stood{public string pose="",face="";public float[] at={},turn={};}
    [System.Serializable] sealed class Carved{public Stood[] stands={};public float[] joint={},eye={};public float scale;public int shards,heaps,chips;}
    static Dictionary<string,Transform> carved=new(),spare=new();static Carved note=new();
    static Vector3 V(float[] a)=>new(a[0],a[1],a[2]);
    static Quaternion Q(float[] a)=>new(a[0],a[1],a[2],a[3]);
    static Dictionary<string,Transform> Pieces(string file)=>Model(file,false,true).transform.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()).ToDictionary(t=>t.name);
    static void Quarry()
    {
        if(carved.Count>0 && carved.Values.First())return;
        carved=Pieces("Saint");spare=Pieces("SaintProps");note=JsonUtility.FromJson<Carved>(File.ReadAllText(Dir+"Saint.json"));
        Ok(note.stands.Length>=10 && note.joint.Length==3 && note.eye.Length==3,$"the statue has {note.stands.Length} ways to stand ({carved.Count} pieces, and {spare.Count} for the ones that only stand about)");
    }

    // ---- Paint -----------------------------------------------------------------------------------------------------------------------------------
    // One marble for all of them. What the sea and the damp have done to it since is different on every figure, and lies over it as a second, coarser sheet.
    static Material Stone(string pose)
    {
        if(pose=="StanceBreach")pose="StanceHold";
        var m=Skin("Saint_Stone","Saint_"+pose);var soil=Tex("Saint_"+pose,"Soil",false);if(!m)return null;
        m.SetTexture("_DetailAlbedoMap",soil);m.SetFloat("_DetailAlbedoMapScale",1);if(soil)m.EnableKeyword("_DETAIL_MULX2");else{m.DisableKeyword("_DETAIL_MULX2");Ok(false,"no soil for "+pose);}m.DisableKeyword("_DETAIL_SCALED");
        Cold(m);return m;
    }
    // The gold is cold until something heats it (SaintFigure.Warm); the shader has to be the one that can glow all the same.
    // Not quite black, and marked as giving light: Unity takes the keyword off any other, and then its cracks can never light up.
    static void Cold(Material m){m.SetColor("_EmissionColor",new Color(.002f,.001f,.0005f));m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;EditorUtility.SetDirty(m);}
    static Material Paint(string sheet,string pose){if(sheet=="Saint_Stone")return Stone(pose);var m=Skin(sheet);if(m && sheet=="Saint_Head")Cold(m);return m;}
    static Material Lava()
    {
        const string called="Immured_Lava";if(painted.TryGetValue(called,out var had))return had;
        var shader=Shader.Find("Dungeon/Lava")??AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/Lava.shader");if(!shader){Ok(false,"no shader for the lava");return null;}
        var path=Dir+called+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;var heat=Tex("Immured","Heat",false);m.SetTexture("_HeatMap",heat);m.renderQueue=-1;EditorUtility.SetDirty(m);Ok(heat,"where it is molten, and how hot, is written down for the shader");
        return painted[called]=m;
    }

    // ---- Pieces ---------------------------------------------------------------------------------------------------------------------------------------
    static GameObject Cut(Dictionary<string,Transform> from,string name,Transform parent,string pose)
    {
        if(!from.TryGetValue(name,out var node)){Ok(false,"no piece called "+name);var none=new GameObject(name);none.transform.SetParent(parent,false);return none;}
        var o=Object.Instantiate(node.gameObject,parent,false);o.name=name;o.transform.SetLocalPositionAndRotation(node.localPosition,node.localRotation);o.transform.localScale=node.localScale;
        var r=o.GetComponent<MeshRenderer>();r.sharedMaterials=r.sharedMaterials.Select(m=>Paint(Plain(m.name),pose)).ToArray();return o;
    }
    static Renderer[] Skins(Dictionary<string,Transform> from,string name,Transform parent,string pose)
    {
        var all=Enumerable.Range(0,3).Where(i=>from.ContainsKey($"{name}_LOD{i}")).Select(i=>Cut(from,$"{name}_LOD{i}",parent,pose).GetComponent<Renderer>()).ToArray();
        if(all.Length==0)Ok(false,"nothing called "+name);return all;
    }
    static StoneBits Bits(Dictionary<string,Transform> from,string prefix,string pose,bool head=true)
    {
        string Sheet(Transform t)=>Plain(t.GetComponent<MeshRenderer>().sharedMaterial.name);
        var all=from.Values.Where(t=>t.name.StartsWith(prefix+"_") && (head || Sheet(t)!="Saint_Head")).OrderBy(t=>t.name,System.StringComparer.Ordinal).ToArray();
        return new StoneBits{mesh=all.Select(t=>t.GetComponent<MeshFilter>().sharedMesh).ToArray(),paint=all.Select(t=>Paint(Sheet(t),pose)).ToArray(),at=all.Select(t=>t.localPosition).ToArray(),turn=all.Select(t=>t.localRotation).ToArray(),size=all.Select(t=>t.localScale).ToArray()};
    }
    // Whatever is named for a distance is drawn at that one; whatever is not, at all of them. at: how much of the screen's height it still fills when the next one takes over.
    static void Levels(GameObject root,params float[] at)
    {
        if(!root.TryGetComponent<LODGroup>(out var g))g=root.AddComponent<LODGroup>();
        var all=root.GetComponentsInChildren<Renderer>(true);int Of(string n){int i=n.LastIndexOf("_LOD");return i<0?-1:n[i+4]-'0';}
        int Last(string stem)=>all.Where(r=>r.name.StartsWith(stem+"_LOD")).Max(r=>Of(r.name));
        g.SetLODs(at.Select((h,i)=>new LOD(h,all.Where(r=>{int n=Of(r.name);return n<0 || n==i || n<i && n==Last(r.name[..r.name.LastIndexOf("_LOD")]);}).ToArray())).ToArray());
        g.fadeMode=LODFadeMode.None;g.RecalculateBounds();
    }

    // ---- The statue that walks -------------------------------------------------------------------------------------------------------------------------------
    static MonsterDefinition VigilSaint(Dictionary<string,ItemDefinition> spoils)
    {
        Quarry();
        var d=Define("VigilSaint",Tribe.VigilSaint,"Vigil Saint","VigilSaint",Strikes(book.VigilSaint,true),CathedralAnatomy.SaintParts,string.Join(",",note.stands.Select(s=>s.pose).Where(p=>p!="StanceBreach")));
        // No blow wears it down and none finishes it: the first one lets out what is inside (VigilSaint.cs), and that has a life of its own.
        d.hp=230;d.speed=5.4f;d.radius=.42f;d.height=2.1f;d.poise=95;d.poiseDecay=5;d.resist=.9f;d.carveSeconds=3;
        d.sight=16;d.fov=160;d.memory=8;d.leash=30;d.patrol=0;d.turnSpeed=170;d.hearing=.8f;d.darkSight=1;d.peripheral=40;d.reachOut=1;d.caution=0;d.fickle=0;
        d.finishGap=1.2f;d.finishUnarmed=false;d.executable=false;d.concurrent=1;d.harvest=new Harvest[0];
        Raise(d,"VigilSaint","Saint",null,.6f,typeof(VigilSaint),(body,bone)=>
        {
            Ok(bone("Head").position.y>1.6f && bone("Head").position.y<2.3f,$"it stands a head taller than a man ({bone("Head").position.y:0.00} m to the neck)");
            var figure=Figure(body.transform.parent);body.transform.parent.GetComponent<VigilSaint>().figure=figure;
            // The bones and the marble have to be in the same place, or a blade goes through one to find the other.
            var idle=note.stands.First(s=>s.pose=="Idle");Ok((bone("Head").position-V(idle.at)).magnitude<.12f,$"the bones stand in the marble (the neck {(bone("Head").position-V(idle.at)).magnitude*100:0.0} cm off)");
        });
        return d;
    }
    static SaintFigure Figure(Transform parent)
    {
        var root=new GameObject("Figure");root.transform.SetParent(parent,false);var f=root.AddComponent<SaintFigure>();var stands=new List<SaintFigure.Stand>();
        foreach(var s in note.stands)
        {
            var at=new GameObject(s.pose).transform;at.SetParent(root.transform,false);
            stands.Add(new SaintFigure.Stand{pose=s.pose,face=s.face,at=V(s.at),turn=Q(s.turn),skins=Skins(carved,s.pose,at,s.pose)});
        }
        f.stands=stands.ToArray();
        f.head=new GameObject("Head").transform;f.head.SetParent(root.transform,false);f.head.SetLocalPositionAndRotation(stands[0].at,stands[0].turn);
        var set=new GameObject("Set").transform;set.SetParent(f.head,false);set.localPosition=-V(note.joint);
        f.faces=new[]{"Calm","Awake","Howl"}.Select(n=>new SaintFigure.Mask{name=n,skins=Skins(carved,"Face"+n,set,"Idle")}).ToArray();f.crown=Skins(carved,"Crown",set,"Idle");
        f.eye=new GameObject("Eye socket").transform;f.eye.SetParent(f.head,false);f.eye.localPosition=V(note.eye)-V(note.joint);f.eyeSkin=Cut(carved,"Eye",f.eye,"Idle").GetComponent<Renderer>();
        Levels(root,.42f,.15f,.008f);
        // What is left of it for a moment, and what is left of it for good, are nobody's to cull but their own.
        f.husk=new GameObject("Husk");f.husk.transform.SetParent(root.transform,false);Skins(carved,"Husk",f.husk.transform,"StanceBreak");Levels(f.husk,.30f,.10f,.008f);
        f.plinth=Cut(carved,"Base",root.transform,"StanceBreak");
        f.chips=Bits(carved,"Chip","StanceHold");f.shards=Bits(carved,"Shard","StanceBreak");f.heap=Bits(carved,"Heap","StanceBreak");
        Ok(f.stands.All(s=>s.skins.Length>=2) && f.faces.All(m=>m.skins.Length==3) && f.stands.All(s=>f.faces.Any(m=>m.name==s.face)),"every way it stands is a figure with a face, near and far");
        Ok(f.shards.Count==note.shards && f.heap.Count==note.heaps && f.chips.Count==note.chips && f.shards.Count>50,$"it breaks into {f.shards.Count} pieces above the waist and {f.heap.Count} below ({f.chips.Count} where the arm comes through)");
        f.husk.SetActive(false);f.plinth.SetActive(false);return f;
    }

    // ---- What is in it ----------------------------------------------------------------------------------------------------------------------------------------
    static MonsterDefinition Immured(Dictionary<string,ItemDefinition> spoils)
    {
        var d=Define("Immured",Tribe.Immured,"The Immured","Immured",Strikes(book.Immured),CathedralAnatomy.ImmuredParts,"Breach,Emerge");
        // Faster than a man walks and not quite as fast as he runs. It does not let go of anybody easily, and it hears him long before it sees him.
        d.hp=260;d.speed=5.2f;d.radius=.40f;d.height=1.35f;d.poise=34;d.poiseDecay=9;d.resist=.35f;d.carveSeconds=3;
        d.sight=20;d.fov=210;d.memory=12;d.leash=400;d.patrol=3;d.turnSpeed=420;d.hearing=1.5f;d.darkSight=1;d.peripheral=60;d.reachOut=1.4f;d.caution=0;d.fickle=.3f;
        d.finishGap=1.1f;d.finishUnarmed=false;d.executable=true;d.concurrent=1;
        d.harvest=new[]{Take(spoils,"GoldSeam",1,2,1,true),Take(spoils,"SaintHand",1,1,.6f)};
        Raise(d,"Immured","Immured",new[]{.080f,.080f,.055f,.055f,.105f,.100f,.125f,.070f,.060f,.098f}.Select(g=>g*1.2f).ToArray(),1.6f,typeof(Immured),(body,bone)=>
        {
            Levels(body,.34f,.13f,.004f);body.GetComponent<TideSway>().floors=true;
            var fire=body.AddComponent<LavaGlow>();fire.skins=body.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Lava")).ToArray();foreach(var r in fire.skins){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
            // The lamp in its breast hangs a hand before it, where the light comes out.
            var chest=body.transform.InverseTransformPoint(bone("Chest").position);Lamp(body.transform,bone("Chest"),chest+new Vector3(0,.10f,.34f),new Color(1,.44f,.12f),3.8f,1.5f);fire.lamp=bone("Chest").GetComponentInChildren<Light>();
            var skins=body.GetComponentsInChildren<SkinnedMeshRenderer>();int near=skins.Where(s=>s.name.EndsWith("_LOD0")).Sum(s=>s.sharedMesh.triangles.Length/3);
            Ok(fire.skins.Length==3 && fire.lamp && skins.Length==15 && near>100000,$"it is five meshes at three distances ({near:#,0} triangles near by), and the lava one of them");
            Ok(bone("Halo") && new[]{"HandL","HandR","Chest","Neck","Spine2","UpperArmL","UpperArmR","MiddleL2","MiddleR2"}.All(n=>bone(n)),"every place its fight asks for is a bone");
        });
        return d;
    }

    // ---- The ones that are only statues -------------------------------------------------------------------------------------------------------------------------------
    static void Statues()
    {
        Quarry();if(!Directory.Exists(Marbles)){Directory.CreateDirectory(Marbles);AssetDatabase.Refresh();}
        int made=0;foreach(var (name,pose) in MarbleStatue.Whole)if(Statue(name,pose,true))made++;if(Statue(MarbleStatue.Headless,"StanceRest",false))made++;
        // One that has been opened from inside, and nothing in it.
        {
            var root=new GameObject(MarbleStatue.Opened);Skins(carved,"Husk",root.transform,"StanceBreak");Levels(root,.30f,.10f,.006f);
            Stand(root,1.18f,.84f,.80f);var stone=Knock(root,2,34);stone.bits=Bits(carved,"Heap","StanceBreak");stone.plinth=Cut(carved,"Base",root.transform,"StanceBreak");stone.plinth.SetActive(false);if(Keep(root))made++;
        }
        // And a heap of one, its head and its halo beside it. That is past breaking.
        {
            var root=new GameObject(MarbleStatue.Heap);foreach(var n in new[]{"Rubble","RubbleHead","RubbleHalo"})Skins(spare,n,root.transform,"StanceRest");Levels(root,.26f,.09f,.005f);Stand(root,.52f,1.45f,1.45f);if(Keep(root))made++;
        }
        // The great ones along the walls are cut from the same block, twice the size and out of anybody's reach.
        {
            var root=new GameObject(MarbleStatue.Colossus);Body(root,"Idle",true);Levels(root,.62f,.24f,.012f);root.transform.localScale=Vector3.one*(4.7f/2.5f);if(Keep(root))made++;
        }
        {var root=new GameObject("SaintHaloProp");Cut(spare,"HaloProp",root.transform,"Idle");if(Keep(root))made++;}
        AssetDatabase.SaveAssets();Ok(made==MarbleStatue.Whole.Length+5,$"{made} statues to be set down ({Marbles})");
    }
    // The figure with its head on, or what is left of the neck.
    static void Body(GameObject root,string pose,bool whole)
    {
        var s=note.stands.First(q=>q.pose==pose);Skins(carved,pose,root.transform,pose);
        var head=new GameObject("Head").transform;head.SetParent(root.transform,false);head.SetLocalPositionAndRotation(V(s.at),Q(s.turn));var set=new GameObject("Set").transform;set.SetParent(head,false);set.localPosition=-V(note.joint);
        if(!whole){Cut(spare,"Stump",set,pose);return;}
        Skins(carved,"Face"+s.face,set,pose);Skins(carved,"Crown",set,pose);
        // Behind this face is an eye. On these it is a stone one.
        if(s.face=="Howl"){var eye=new GameObject("Eye socket").transform;eye.SetParent(head,false);eye.localPosition=V(note.eye)-V(note.joint);Cut(carved,"Eye",eye,pose);}
    }
    static bool Statue(string name,string pose,bool whole)
    {
        var root=new GameObject(name);Body(root,pose,whole);Levels(root,.42f,.15f,.008f);
        float tall=note.stands.First(q=>q.pose==pose).at[1]+(whole?.36f:.06f);Stand(root,tall,.84f,.80f);
        var stone=Knock(root,3,70);stone.bits=Bits(spare,pose+"_Bit",pose,whole);stone.plinth=Cut(spare,pose+"_Base",root.transform,pose);stone.plinth.SetActive(false);root.AddComponent<SaintCandle>();
        Ok(stone.bits.Count>40,$"{name} is {tall:0.00} m tall and comes down in {stone.bits.Count} pieces");return Keep(root);
    }
    // Left out of the baked floor; it carves its own hole in it for as long as it stands (as the crates do: BreakableBuild).
    static void Stand(GameObject root,float tall,float wide,float deep)
    {
        var box=root.AddComponent<BoxCollider>();box.center=Vector3.up*tall*.5f;box.size=new Vector3(wide,tall,deep);
        root.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        var block=root.AddComponent<NavMeshObstacle>();block.shape=NavMeshObstacleShape.Box;block.center=box.center;block.size=new Vector3(wide+.06f,tall,deep+.06f);block.carving=true;
    }
    static MarbleStatue Knock(GameObject root,int blows,float heard)
    {
        var prop=root.AddComponent<Breakable>();prop.material="Stone";prop.lootChance=0;prop.pieces=new Mesh[0];prop.at=new Vector3[0];prop.turn=new Quaternion[0];prop.paint=new Material[0];
        var stone=root.AddComponent<MarbleStatue>();stone.blows=blows;stone.heard=heard;return stone;
    }
    static bool Keep(GameObject root)
    {
        bool ok=PrefabUtility.SaveAsPrefabAsset(root,Marbles+root.name+".prefab");Object.DestroyImmediate(root);return ok;
    }
}
