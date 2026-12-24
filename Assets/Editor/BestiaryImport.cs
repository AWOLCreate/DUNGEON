using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The remade bestiary: every ordinary creature of the dungeon in the body made for it by Art/Bestiary (its own geometry code; no
// modelling program), and the six variants, each in a body of its own (World/Bestiary/Own). The models, sheets and clips lie ready in Resources/World/Bestiary. This puts
// them on the creatures that are already there: the same definition, the same prefab, the same scripts and spoils, a new body and a
// longer list of blows. Nothing else about a creature is touched, and running it again changes nothing. What the variants wore before
// is still made: it is what they fall back on where their own body is missing.
//   Dungeon > Bestiary > Import everything      (batch: -executeMethod BestiaryImport.Everything)
// Every blow comes from Art/Bestiary/moves.json, which the clips were made from too.
public static class BestiaryImport
{
    const string Dir="Assets/Resources/World/Bestiary/",Book="Art/Bestiary/moves.json",Worn="Art/Bestiary/variants.json",Hits="Art/Bestiary/flesh.json",Flow="Art/Bestiary/flow.json",Loose="Art/Bestiary/sway.json",Sea="World/Cathedral/Creatures/";
    const string Hunt="Hunt/",Deep="World/Hollowdeep/Creatures/";
    static int count,errors;
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"BESTIARY PASS ":"BESTIARY FAIL ")+what);}

    // home: where its definition is loaded from. height, radius: of the new body (nought keeps what it had). room: metres its hide may move
    // beyond the box it was modelled in. own: the clips its script plays by name.
    sealed class Kind
    {
        public string name,home,own="";public float height,radius,room=.6f;
        // New blows speak with a sound the game already has: blow=sound.
        public string sounds="";
    }
    static readonly Kind[] kinds={
        new(){name="Scavenger",home=Hunt,sounds="Jab=Jab,Ankles=Sweep,Leap=Overhead,Kick=Swipe,Whirl=Cross"},
        new(){name="Hound",home=Hunt,sounds="Snap=Bite,Rake=Rake,Harry=Bite,HarryR=Bite,Rift=Lunge"},
        new(){name="Brute",home=Hunt,sounds="Hook=Haymaker,Gore=Charge,Stomp=Slam,Sweep=Backhand",room=1},
        new(){name="Skeleton",home=Hunt,height=1.68f,radius=.30f,sounds="Thrust=Pierce,Reap=Sweep,Lurch=Overhead,Whirl=Cross"},
        new(){name="Knight",home=Hunt,height=1.95f,radius=.40f,sounds="Thrust=Pierce,Reap=Cleave,Judgement=Overhead,Boot=Swipe,Whirl=Cleave",room=.9f},
        new(){name="Spider",home=Hunt,sounds="Bite=Bite,Stab=Jab,Slam=Slam,Venom=Lash,Whirl=Sweep"},
        new(){name="Broodmother",home=Hunt,sounds="Bite=Bite,Stab=Jab,Slam=Slam,Venom=Lash,Whirl=Sweep,Brood=Bristle",room=1.2f},
        new(){name="Bat",home=Hunt,sounds="Rake=Rake,Buffet=Swipe,Shriek=Bite,Wheel=Swipe"},
        new(){name="Mimic",home="Mimic/",own="Reveal,Settle,Shiver",sounds="Gnash=Chomp,Rake=Rake,Thrash=Lash,Slam=Slam,Buck=Headbutt",room=1},
        new(){name="Crystalback",home=Deep,own="Feed",sounds="Gore=Headbutt,Stomp=Slam,Trample=Slam",room=1.2f},
        new(){name="Burrower",home=Deep,own="Burrow,Emerge",sounds="Bite=Bite,Scythe=Swipe,Tailwhip=Tailsweep",room=1.2f},
        new(){name="Sentinel",home=Deep,own="Dormant,Wake",sounds="Piston=Drive,Turnabout=ArmSweep",room=1.2f},
        new(){name="Deepcrawler",home=Deep,own="Hang,Drop,Climb",sounds="Snip=Bite,Impale=Pierce,Scythe=BodySweep,Scuttle=Lash",room=2}};
    // The variants made as whole creatures: whose prefab each is built from, and what may move beyond its box.
    static readonly (string name,string of,float room)[] owned={("Alpha","Hound",.6f),("Shadow","Hound",.9f),("Armored","Scavenger",.6f),("Trickster","Scavenger",.6f),("Ancient","Brute",1),("Cursed","Brute",1)};
    static readonly string[] ordinary={"Idle","Alert","Guard","TurnLeft","TurnRight","Start","Stop","Walk","Run","Flinch","HeavyHit","Parried","Stunned","Recover","Death","Dead"};

    [System.Serializable] sealed class Blow{public string id,socket,like;public float[] way;public int damage,side;public float minimum,reach,startup,active,recovery,cooldown,advance,radius,weight=1,stagger,push,armor,armorFrom=.35f,clash,turn=35;public bool blockable=true,flank;}
    [System.Serializable] sealed class Play{public string id;public float seconds,minimum,maximum,cooldown,weight;public bool near,dodge;public string[] into;public float[] way;}
    [System.Serializable] sealed class Creature{public int[] triangles;public float glow,weave,side,back,walk,run;public Blow[] strikes;public Play[] antics;}
    [System.Serializable] sealed class Join{public string after,on,next,clip;public float at,beat,weight;}
    [System.Serializable] sealed class Strings{public int most;public float restraint,breath;public Join[] links;}
    [System.Serializable] sealed class Hide{public Flesh[] flesh;}
    [System.Serializable] sealed class Outfit{public string @base,model;public float glow;public Swung[] sway;}
    [System.Serializable] sealed class Swung{public string piece;public BeastSway.Chain[] chains;}

    [MenuItem("Dungeon/Bestiary/Import everything",false,0)]
    public static void Everything()
    {
        count=errors=0;
        try
        {
            AssetDatabase.Refresh();
            var book=Entries(File.ReadAllText(Book));var hits=Entries(File.ReadAllText(Hits));var loose=Entries(File.ReadAllText(Loose));
            foreach(var k in kinds)
            {
                if(!book.TryGetValue(k.name,out var text)){Ok(false,k.name+" is not in "+Book);continue;}
                Body(k,JsonUtility.FromJson<Creature>(text),hits.TryGetValue(k.name,out var h)?JsonUtility.FromJson<Hide>(h).flesh:new Flesh[0],loose.TryGetValue(k.name,out var l)?JsonUtility.FromJson<BeastSway.Book>(l):null);
            }
            var flows=Entries(File.ReadAllText(Flow));
            foreach(var (name,text) in flows)if(!owned.Any(o=>o.name==name))Joins(name,(kinds.FirstOrDefault(k=>k.name==name)?.home??Sea)+name,JsonUtility.FromJson<Strings>(text));
            foreach(var o in owned)
            {
                if(!book.TryGetValue(o.name,out var text)){Ok(false,o.name+" is not in "+Book+": it stays its origin's body, dressed");continue;}
                Own(o.name,kinds.First(k=>k.name==o.of),o.room,JsonUtility.FromJson<Creature>(text),hits.TryGetValue(o.name,out var h)?JsonUtility.FromJson<Hide>(h).flesh:new Flesh[0],loose.TryGetValue(o.name,out var l)?JsonUtility.FromJson<BeastSway.Book>(l):null,flows.TryGetValue(o.name,out var f)?JsonUtility.FromJson<Strings>(f):null);
            }
            foreach(var (_,text) in Entries(File.ReadAllText(Worn)))Outfits(JsonUtility.FromJson<Outfit>(text));
            AssetDatabase.SaveAssets();
            foreach(var k in kinds)MonsterPoseBake.Bake(k.home+k.name);
            foreach(var o in owned)if(Resources.Load<CreatureBody>(CreatureBody.Home+o.name))MonsterPoseBake.BakeOwn(o.name);
            AssetDatabase.SaveAssets();
        }
        catch(System.Exception e){Ok(false,"the import stopped: "+e);}
        Debug.Log($"BESTIARY results: {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    // The books are one object with a creature to each name; JsonUtility reads only a shape it knows, so they are taken apart by hand first.
    static Dictionary<string,string> Entries(string json)
    {
        var all=new Dictionary<string,string>();int depth=0,start=0;bool quoted=false;string key=null;int q=0;
        for(int i=0;i<json.Length;i++)
        {
            char c=json[i];
            if(c=='"' && json[i-1]!='\\'){quoted=!quoted;if(quoted)q=i+1;else if(depth==1)key=json.Substring(q,i-q);continue;}
            if(quoted)continue;
            if(c=='{' && ++depth==2)start=i;
            if(c=='}' && depth--==2)all[key]=json.Substring(start,i+1-start);
        }
        return all;
    }

    // ---- Surfaces
    // Colour, relief and mask are kept as fine as they come (4096 only for what is larger than a man); light has little in it and is packed harder.
    static Texture2D Sheet(string at,string map)
    {
        var path=new[]{".jpg",".png"}.Select(e=>at+"_"+map+e).FirstOrDefault(File.Exists);if(path==null)return null;
        var t=(TextureImporter)AssetImporter.GetAtPath(path);bool colour=map is "Color" or "Glow",hair=at.EndsWith("_Hair"),cut=hair && map=="Color";
        var type=map=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;var from=map=="Mask" || cut?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
        int most=hair?1024:map is "Color" or "Normal"?4096:2048;var pack=map=="Glow"?TextureImporterCompression.Compressed:TextureImporterCompression.CompressedHQ;
        if(t.textureType!=type || t.sRGBTexture!=colour || t.alphaSource!=from || t.maxTextureSize!=most || t.anisoLevel!=4 || t.textureCompression!=pack || t.alphaIsTransparency!=cut || t.mipMapsPreserveCoverage!=cut || cut && t.alphaTestReferenceValue!=CreatureVariant.HairCut)
        {
            t.textureType=type;t.sRGBTexture=colour;t.alphaSource=from;t.maxTextureSize=most;t.anisoLevel=4;t.mipmapEnabled=true;t.wrapMode=TextureWrapMode.Clamp;t.textureCompression=pack;t.isReadable=false;
            // A hair thins out with distance unless every smaller picture is made to cover as much as the first.
            t.alphaIsTransparency=cut;t.mipMapsPreserveCoverage=cut;if(cut)t.alphaTestReferenceValue=CreatureVariant.HairCut;
            t.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    // Mask: red how metallic, green how much of the sky reaches it, alpha how smooth. One picture serves both of the shader's slots.
    // What the ordinary shader cannot say of a hide (Resources/Shaders/BeastHide.shader): crystal, skin a torch shows through, smoke. Where on it that is, the
    // blue of its mask says. All other hides, and all of them if that shader is missing, wear the ordinary one, which knows the same slots by the same names.
    sealed class Look
    {
        public string word;public System.Action<Material> tune;
        static readonly Dictionary<string,Look> known=new()
        {
            // Dark sea-green mineral, and dark violet glass: smooth, not metal, pale along its edges, a little light let in from behind.
            ["Crystalback_Skin"]=Crystal(new(.42f,.74f,.66f),new(.16f,.95f,.70f),.55f),["Cursed_Skin"]=Crystal(new(.62f,.46f,.88f),new(.55f,.22f,1),.55f),
            // Wing and ear: blood-warm. The frills: paler, and thinner still between their ribs.
            ["Bat_Skin"]=Thin(new(1,.34f,.13f),1.7f),["Burrower_Skin"]=Thin(new(1,.36f,.24f),1.3f),
            ["Shadow_Hair"]=new(){word="_BEAST_SMOKE",tune=m=>{m.SetFloat("_Cutoff",CreatureVariant.HairCut);m.SetColor("_SmokeColor",new Color(.022f,.092f,.19f));m.SetFloat("_Thin",1);m.SetVector("_Turn",new Vector4(.03f,.12f,0,0));}},
        };
        static Look Crystal(Color edge,Color through,float much)=>new(){word="_BEAST_CRYSTAL",tune=m=>{m.SetFloat("_Gloss",.85f);m.SetFloat("_Shine",.05f);m.SetColor("_EdgeColor",edge);m.SetFloat("_Edge",.55f);m.SetFloat("_EdgePower",1.8f);m.SetColor("_ThroughColor",through);m.SetFloat("_Through",much);}};
        static Look Thin(Color through,float much)=>new(){word="_BEAST_THIN",tune=m=>{m.SetColor("_ThroughColor",through);m.SetFloat("_Through",much);}};
        public static readonly string[] Words={"_BEAST_PLAIN","_BEAST_CRYSTAL","_BEAST_THIN","_BEAST_SMOKE"};
        public static Look Of(string sheet)=>known.TryGetValue(sheet.Replace("_Far","_Skin"),out var l)?l:null;
    }
    static Material Skin(string at,float glow)
    {
        var look=Look.Of(Path.GetFileName(at));var hide=look!=null?Resources.Load<Shader>("Shaders/BeastHide"):null;
        if(look!=null)Ok(hide && !ShaderUtil.ShaderHasError(hide),Path.GetFileName(at)+" has the shader for what it is made of"+(hide?"":" (it falls back on the ordinary one)"));
        if(hide && ShaderUtil.ShaderHasError(hide))hide=null;
        var path=at+".mat";var lit=hide?hide:Shader.Find("Universal Render Pipeline/Lit");var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(lit);AssetDatabase.CreateAsset(m,path);}
        m.shader=lit;
        foreach(var w in Look.Words)if(hide && w==look.word)m.EnableKeyword(w);else m.DisableKeyword(w);
        if(hide){m.SetFloat("_Beast",System.Array.IndexOf(Look.Words,look.word));look.tune(m);}
        void Map(string slot,string word,Texture t){m.SetTexture(slot,t);if(t)m.EnableKeyword(word);else m.DisableKeyword(word);}
        var colour=Sheet(at,"Color");var mask=Sheet(at,"Mask");var light=glow>0?Sheet(at,"Glow"):null;
        m.SetTexture("_BaseMap",colour);m.SetColor("_BaseColor",Color.white);
        Map("_BumpMap","_NORMALMAP",Sheet(at,"Normal"));m.SetFloat("_BumpScale",1);
        Map("_MetallicGlossMap","_METALLICSPECGLOSSMAP",mask);m.SetFloat("_Metallic",1);m.SetFloat("_Smoothness",1);m.SetFloat("_SmoothnessTextureChannel",0);
        Map("_OcclusionMap","_OCCLUSIONMAP",mask);m.SetFloat("_OcclusionStrength",1);
        Map("_EmissionMap","_EMISSION",light);m.SetColor("_EmissionColor",light?Color.white*glow:Color.black);m.globalIlluminationFlags=light?MaterialGlobalIlluminationFlags.RealtimeEmissive:MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        m.SetFloat("_Cull",2);m.enableInstancing=true;EditorUtility.SetDirty(m);
        Ok(colour && mask,Path.GetFileName(at)+" has its colour and its mask"+(light?$", and burns {glow:0.0}":""));
        return m;
    }
    // Hair, down, smoke in rags: flat locks cut out of a sheet, seen from both sides. No lock, no material.
    // has: whether the model has any (several creatures lost theirs when they were made again: their locks are part of the hide now). A material left over from
    // before is taken away with the last thing that spoke of it, and sheets that nothing asks for are named, since all of Resources goes into a build.
    static Material Hair(string at,bool has)
    {
        bool sheets=File.Exists(at+"_Color.png");
        if(!has || !sheets)
        {
            Ok(!has,Path.GetFileName(at)+(has?" is in the model, but there is no sheet for it":": none in the model"));
            if(File.Exists(at+".mat"))AssetDatabase.DeleteAsset(at+".mat");
            if(sheets)Debug.LogWarning("BESTIARY note: "+at+"_*.* belongs to nothing any more and would go into the build");
            return null;
        }
        var m=Skin(at,0);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",CreatureVariant.HairCut);m.EnableKeyword("_ALPHATEST_ON");m.SetFloat("_Surface",0);m.SetFloat("_AlphaToMask",1);
        m.SetFloat("_Cull",0);m.doubleSidedGI=true;m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.AlphaTest;EditorUtility.SetDirty(m);return m;
    }
    static GameObject Model(string path,bool moves,bool bends=false)
    {
        var i=AssetImporter.GetAtPath(path) as ModelImporter;if(!i)throw new FileNotFoundException(path);
        i.materialImportMode=ModelImporterMaterialImportMode.None;i.importCameras=i.importLights=i.importBlendShapes=false;i.globalScale=1;i.useFileScale=true;i.isReadable=false;i.meshCompression=ModelImporterMeshCompression.Off;i.optimizeMeshPolygons=i.optimizeMeshVertices=true;i.weldVertices=true;i.keepQuads=false;i.indexFormat=ModelImporterIndexFormat.Auto;i.skinWeights=ModelImporterSkinWeights.Standard;
        i.importNormals=ModelImporterNormals.Import;i.importTangents=ModelImporterTangents.CalculateMikk;i.optimizeGameObjects=false;
        i.animationType=moves || bends?ModelImporterAnimationType.Generic:ModelImporterAnimationType.None;if(bends)i.avatarSetup=ModelImporterAvatarSetup.NoAvatar;i.importAnimation=moves;
        if(moves)
        {
            i.avatarSetup=ModelImporterAvatarSetup.NoAvatar;i.resampleCurves=true;
            i.animationCompression=ModelImporterAnimationCompression.KeyframeReduction;i.animationRotationError=.1f;i.animationPositionError=.1f;i.animationScaleError=.5f;
        }
        i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }
    // The three copies of a body, near to far, each with its hair (<Name>_LOD0 and <Name>_Hair_LOD0 end alike). The last is kept to the end: nothing that hunts may vanish.
    static void Distances(GameObject root,bool ends=false)
    {
        var levels=root.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.Contains("_LOD")).GroupBy(r=>r.name[^1]).OrderBy(g=>g.Key).Select(g=>g.ToArray()).ToArray();
        if(levels.Length<2)return;
        if(!root.TryGetComponent<LODGroup>(out var group))group=root.AddComponent<LODGroup>();
        var at=new[]{.30f,.11f,ends?.012f:.001f};
        foreach(var r in levels[^1])if(r.name.Contains("_Hair"))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        group.SetLODs(levels.Select((r,i)=>new LOD(i==levels.Length-1?at[2]:at[i],r)).ToArray());group.RecalculateBounds();
    }

    // ---- Hair, cloth, chains: what swings by itself (BeastSway). Every bone it is told of must be in the model.
    static void Sways(GameObject on,BeastSway.Chain[] chains,BeastSway.Limb[] hard,string whose)
    {
        if(on.TryGetComponent<BeastSway>(out var had))Object.DestroyImmediate(had);
        if(chains==null || chains.Length==0)return;
        var there=on.GetComponentsInChildren<Transform>(true).Select(t=>t.name).ToHashSet();
        var gone=chains.SelectMany(c=>c.bones).Where(b=>!there.Contains(b)).ToArray();
        Ok(gone.Length==0,$"{whose} has {chains.Length} loose things that swing"+(gone.Length>0?" (missing "+string.Join(", ",gone.Take(4))+")":""));
        on.AddComponent<BeastSway>().book=new BeastSway.Book{chains=chains,hard=hard??new BeastSway.Limb[0]};
    }

    // ---- Bodies
    static void Body(Kind kind,Creature made,Flesh[] flesh,BeastSway.Book loose)
    {
        var d=Resources.Load<MonsterDefinition>(kind.home+kind.name);
        if(!d || !d.prefab){Ok(false,"no creature at "+kind.home+kind.name);return;}
        string path=Dir+kind.name+".fbx";var model=Model(path,true);var coat=Coat.Of(kind.name,made.glow,model);
        d.clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        // It moves by its own poses now, whoever's voice and hit regions it still has.
        d.motion=kind.name;d.flesh=flesh;
        var clips=new Dictionary<string,AnimationClip>();foreach(var c in d.clips)clips[c.name.Split('|')[^1]]=c;
        var sounds=kind.sounds.Split(',').Select(s=>s.Split('=')).Where(s=>s.Length==2).ToDictionary(s=>s[0],s=>s[1]);
        // A new blow made on an old one sounds like it, unless it has been given a sound of its own.
        string Heard(string id)=>string.IsNullOrEmpty(id)?null:sounds.TryGetValue(id,out var s)?s:made.strikes.Any(x=>x.like==id) && !made.strikes.Any(x=>x.id==id && !string.IsNullOrEmpty(x.like))?id:null;
        d.attacks=made.strikes.Select(b=>Strike(b,d.attacks.FirstOrDefault(a=>a.id==b.id),Heard(b.id) ?? Heard(b.like))).ToArray();
        d.antics=Antics(made);
        d.weave=made.weave;d.sidePace=made.side;d.backPace=made.back;
        if(kind.height>0)d.height=kind.height;if(kind.radius>0)d.radius=kind.radius;
        Holds(d.title,model,d.clips);
        var needed=ordinary.Concat(d.attacks.Select(a=>a.id)).Concat(d.antics.Select(a=>a.id)).Concat(made.side>0?new[]{"StrafeL","StrafeR","Back"}:new string[0]).Concat(kind.own.Split(',').Where(n=>n!="")).ToArray();
        Ok(needed.All(clips.ContainsKey),$"{d.title} has every motion it plays ({d.clips.Length} clips; missing {string.Join(",",needed.Where(n=>!clips.ContainsKey(n)))})");
        var off=d.attacks.Where(a=>clips.TryGetValue(a.id,out var c) && Mathf.Abs(c.length-a.Duration)>.07f).Select(a=>$"{a.id} {clips[a.id].length:0.00} for {a.Duration:0.00} s").ToArray();
        Ok(off.Length==0,$"{d.title}'s clips are as long as its {d.attacks.Length} blows"+(off.Length>0?" ("+string.Join(", ",off)+")":""));

        // The way under a blow is as long as the blow, and an antic's as long as its clip; what may follow an antic is a blow it has.
        var short_=d.attacks.Where(a=>a.Travels && Mathf.Abs((a.way.Length-1)*MonsterBrain.WayStep-a.Duration)>.08f).Select(a=>a.id).Concat(d.antics.Where(a=>a.way.Length<2 || Mathf.Abs((a.way.Length-1)*MonsterBrain.WayStep-a.seconds)>.08f || !clips.TryGetValue(a.id,out var c) || Mathf.Abs(c.length-a.seconds)>.07f || a.into.Any(n=>d.attacks.All(b=>b.id!=n))).Select(a=>a.id)).ToArray();
        Ok(short_.Length==0,$"{d.title} goes somewhere in {d.attacks.Count(a=>a.Travels)} of its blows and {d.antics.Length} antics"+(short_.Length>0?" (wrong: "+string.Join(", ",short_)+")":""));

        var at=AssetDatabase.GetAssetPath(d.prefab);var root=PrefabUtility.LoadPrefabContents(at);
        try
        {
            var brain=root.GetComponent<MonsterBrain>();var old=brain.visual;
            // The new bodies are made as large as they are to stand. The Broodmother's prefab still blew up a Grave Spider half as large again, and would do
            // it to her a second time: her scale goes into her capsule, and she stands at one.
            float blown=root.transform.localScale.x;
            if(Mathf.Abs(blown-1)>.001f)
            {
                root.transform.localScale=Vector3.one;
                foreach(var c in root.GetComponents<CapsuleCollider>()){c.radius*=blown;c.height*=blown;c.center*=blown;}
                Debug.Log($"BESTIARY note: {d.title}'s prefab was scaled {blown:0.00} times, and is not any more: her body is made at its own size");
            }
            var (body,bones)=Wear(root,brain,model,coat,d,d.title,kind.room,loose);
            var lost=d.attacks.Select(a=>a.socket).Where(n=>!bones.ContainsKey(n)).Distinct().ToArray();
            Ok(lost.Length==0,$"every socket of {d.title} is a bone ({bones.Count} transforms{(lost.Length>0?"; missing "+string.Join(",",lost):"")})");
            Ok(flesh.Length>0 && flesh.All(f=>bones.ContainsKey(f.bone)),$"a blade finds the whole of {d.title} ({flesh.Length} regions more)");
            // What the old skeleton had and this one has not may still be asked for by name.
            if(old){var gone=old.GetComponentsInChildren<Transform>(true).Where(t=>t!=old.transform && !t.GetComponent<Renderer>() && !bones.ContainsKey(t.name)).Select(t=>t.name).ToArray();if(gone.Length>0)Debug.Log($"BESTIARY note: {d.title}'s old body also had {string.Join(",",gone)}");}
            brain.visual=body;if(old)Object.DestroyImmediate(old);
            Ok(Whole(root),$"{d.title}'s hide and hair change with the distance together");
            if(root.TryGetComponent<CapsuleCollider>(out var cap) && (kind.height>0 || kind.radius>0)){cap.radius=d.radius;cap.height=Mathf.Max(d.height,d.radius*2);cap.center=Vector3.up*(d.aloft+cap.height*.5f);}
            PrefabUtility.SaveAsPrefabAsset(root,at);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        EditorUtility.SetDirty(d);
        Ok(d.prefab && d.prefab.GetComponent<MonsterBrain>().visual && Whole(d.prefab),$"{d.title} stands in its new body ({made.triangles[0]} triangles near, {made.triangles[^1]} far)");
    }
    static MonsterAntic[] Antics(Creature made)=>(made.antics??new Play[0]).Select(a=>new MonsterAntic{id=a.id,seconds=a.seconds,minimum=a.minimum,maximum=a.maximum,cooldown=a.cooldown,weight=a.weight,near=a.near,dodge=a.dodge,into=a.into,way=Way(a.way)}).ToArray();
    // What a body is drawn with: near, far (a layout of its own, and a small sheet to go with it), and its hair if it has any.
    sealed class Coat
    {
        public Material near,far,hair;
        public static Coat Of(string name,float glow,GameObject model)=>new(){near=Skin(Dir+name+"_Skin",glow),far=Skin(Dir+name+"_Far",glow),hair=Hair(Dir+name+"_Hair",model.GetComponentsInChildren<Renderer>(true).Any(r=>r.name.Contains("_Hair")))};
        public Material On(Renderer r)=>r.name.Contains("_Hair") && hair?hair:r.name.EndsWith("_LOD2")?far:near;
    }
    // Three copies of the hide, and three of the hair or none; one of each to a distance.
    static bool Whole(GameObject root)
    {
        var all=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);var levels=root.GetComponentInChildren<LODGroup>(true)?.GetLODs();
        return all.Length is 3 or 6 && levels!=null && levels.Length==3 && levels.All(l=>l.renderers.Length==all.Length/3 && l.renderers.All(r=>r && r.sharedMaterials.All(m=>m && m.name.Contains("_Hair")==r.name.Contains("_Hair"))));
    }
    // Nothing that was grown on may come off. Bodies of the mesh that lie on each other over a good stretch at rest (a wing's skin on its arm, a plate on its strap)
    // may slide a little in a clip, but not part: a wing once tore half a metre from its arm, and every other check passed. The same rule and the same
    // figures as Art/Bestiary/forge/apart.py, where a sound creature's worst pair parts by a tenth of its size (a hood in a roll), and that wing by half.
    const float Touch=.007f,Parted=.14f;const int Many=24,Looks=8;
    static void Holds(string title,GameObject model,AnimationClip[] clips)
    {
        var body=Object.Instantiate(model);var bent=new Mesh();
        try
        {
            var r=body.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x=>x.name.EndsWith("_LOD0") && !x.name.Contains("_Hair"));
            if(!r){Ok(false,title+" has no near body to look at");return;}
            r.BakeMesh(bent,true);var rest=bent.vertices;var faces=bent.triangles;if(rest.Length==0){Ok(false,title+"'s points cannot be read; whether it holds together is not known");return;}float size=Mathf.Max(bent.bounds.size.x,Mathf.Max(bent.bounds.size.y,bent.bounds.size.z));
            // Points that lie in one place are one point; points that share a face are one body.
            var one=new Dictionary<Vector3Int,int>();var same=new int[rest.Length];for(int i=0;i<rest.Length;i++){var k=Vector3Int.RoundToInt(rest[i]*1e5f);if(!one.TryGetValue(k,out int j))one[k]=j=i;same[i]=j;}
            var up=Enumerable.Range(0,rest.Length).ToArray();int Root(int i){while(up[i]!=i)i=up[i]=up[up[i]];return i;}
            for(int i=0;i<faces.Length;i+=3){int a=Root(same[faces[i]]);up[Root(same[faces[i+1]])]=a;up[Root(same[faces[i+2]])]=a;}
            // Not what is meant to part: cloth and hair that swing by themselves (no clip moves them, so here they stay behind), and the two of a pair, left and right (a spider's fangs).
            var skin=r.sharedMesh.boneWeights;string On(int i)=>r.bones[skin[i].boneIndex0].name;bool Swings(string n)=>n.Length>2 && n[0]=='S' && (n[1]=='w' || n[1]=='v') && (char.IsDigit(n[2]) || n.Length>3 && char.IsUpper(n[2]) && char.IsDigit(n[3]));
            bool Bound(int a,int b){string x=On(a),y=On(b);return !Swings(x) && !Swings(y) && !(x!=y && x[..^1]==y[..^1] && (x[^1]=='L' && y[^1]=='R' || x[^1]=='R' && y[^1]=='L'));}
            var cells=new Dictionary<Vector3Int,List<int>>();Vector3Int Cell(Vector3 p)=>Vector3Int.FloorToInt(p/Touch);
            foreach(int i in one.Values){var c=Cell(rest[i]);if(!cells.TryGetValue(c,out var l))cells[c]=l=new List<int>();l.Add(i);}
            var pairs=new Dictionary<(int,int),List<(int,int)>>();var least=new Dictionary<int,(float d,int j)>();
            foreach(int i in one.Values)
            {
                least.Clear();var c=Cell(rest[i]);int mine=Root(i);
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)if(cells.TryGetValue(c+new Vector3Int(x,y,z),out var l))foreach(int j in l)
                {
                    int his=Root(j);if(his<=mine)continue;float d=(rest[i]-rest[j]).sqrMagnitude;if(d<Touch*Touch && (!least.TryGetValue(his,out var had) || d<had.d))least[his]=(d,j);
                }
                foreach(var (his,to) in least){if(!Bound(i,to.j))continue;if(!pairs.TryGetValue((mine,his),out var l))pairs[(mine,his)]=l=new List<(int,int)>();l.Add((i,to.j));}
            }
            var held=pairs.Values.Where(l=>l.Count>=Many).ToArray();float worst=0;string where="";var gaps=new List<float>();
            if(held.Length>0)foreach(var clip in clips)for(int k=0;k<Looks;k++)
            {
                clip.SampleAnimation(body,clip.length*k/(Looks-1f));r.BakeMesh(bent,true);var now=bent.vertices;
                foreach(var l in held)
                {
                    gaps.Clear();foreach(var (a,b) in l)gaps.Add((now[a]-now[b]).magnitude);gaps.Sort();float g=gaps[Mathf.Min(gaps.Count-1,gaps.Count*9/10)];
                    if(g>worst){worst=g;where=$"{clip.name.Split('|')[^1]} at {clip.length*k/(Looks-1f):0.00} s, near {rest[l[0].Item1]:0.00}, {On(l[0].Item1)} from {On(l[0].Item2)}";}
                }
            }
            Ok(worst<size*Parted,$"{title} holds together: {held.Length} pairs of its parts touch, and none leaves the other by more than {worst*100:0} cm of its {size*100:0}"+(worst>0?$" ({where})":""));
        }
        finally{Object.DestroyImmediate(body);Object.DestroyImmediate(bent);}
    }
    // Puts a model on a prefab where its old body stands (which is left for the caller to take away), with its materials, its distances, what
    // swings on it and the lamps of the old one.
    static (GameObject body,Dictionary<string,Transform> bones) Wear(GameObject root,MonsterBrain brain,GameObject model,Coat coat,MonsterDefinition d,string title,float room,BeastSway.Book loose)
    {
        var old=brain.visual;
        var body=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);PrefabUtility.UnpackPrefabInstance(body,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        body.name=old?old.name:"Body";body.transform.localPosition=Vector3.up*d.aloft;body.transform.localRotation=Quaternion.identity;body.layer=old?old.layer:root.layer;
        foreach(var t in body.GetComponentsInChildren<Transform>())t.gameObject.layer=body.layer;
        foreach(var r in body.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var worn=coat.On(r);r.sharedMaterials=r.sharedMaterials.Select(_=>worn).ToArray();var b=r.localBounds;b.Expand(room*2/Mathf.Max(.0001f,(r.rootBone?r.rootBone:r.transform).lossyScale.x));r.localBounds=b;
        }
        Distances(body);
        var bones=body.GetComponentsInChildren<Transform>().GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        if(loose!=null)Sways(body,loose.chains,loose.hard,title);
        // A lamp (the Sentinel's furnace) goes over to the same bone of the new body.
        if(old)foreach(var lamp in old.GetComponentsInChildren<Light>(true))
        {
            var to=lamp.transform.parent && bones.TryGetValue(lamp.transform.parent.name,out var same)?same:null;Ok(to,$"{title}'s {lamp.name} has a bone to hang on");if(!to)continue;
            var local=lamp.transform.localPosition;var world=to.position+(lamp.transform.position-lamp.transform.parent.position);lamp.transform.SetParent(to,false);lamp.transform.position=world;
        }
        return (body,bones);
    }
    // ---- A variant as a creature of its own: its origin's prefab in another body, and beside it what CreatureVariants lays under the rule.
    static void Own(string name,Kind kind,float room,Creature made,Flesh[] flesh,BeastSway.Book loose,Strings strings)
    {
        var d=Resources.Load<MonsterDefinition>(kind.home+kind.name);string path=Dir+name+".fbx",home="Assets/Resources/"+CreatureBody.Home;
        if(!d || !d.prefab || !File.Exists(path)){Ok(false,$"{name}: no {(d?path:kind.name)}");return;}
        Directory.CreateDirectory(home);AssetDatabase.Refresh();
        var model=Model(path,true);var coat=Coat.Of(name,made.glow,model);var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        Holds(name,model,clips);
        string file=home+name+".asset";var own=AssetDatabase.LoadAssetAtPath<CreatureBody>(file);if(!own){own=ScriptableObject.CreateInstance<CreatureBody>();AssetDatabase.CreateAsset(own,file);}
        var root=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(d.prefab));
        try
        {
            var brain=root.GetComponent<MonsterBrain>();var old=brain.visual;var (body,bones)=Wear(root,brain,model,coat,d,name,room,loose);
            var lost=d.attacks.Select(a=>a.socket).Concat(flesh.Select(f=>f.bone)).Where(n=>!bones.ContainsKey(n)).Distinct().ToArray();
            Ok(lost.Length==0 && flesh.Length>0,$"every socket and every region of {name} is a bone ({bones.Count} transforms, {flesh.Length} regions more{(lost.Length>0?"; missing "+string.Join(",",lost):"")})");
            if(old){var gone=old.GetComponentsInChildren<Transform>(true).Where(t=>t!=old.transform && !t.GetComponent<Renderer>() && !System.Text.RegularExpressions.Regex.IsMatch(t.name,"^S[wv][A-Z]?\\d") && !bones.ContainsKey(t.name)).Select(t=>t.name).ToArray();if(gone.Length>0)Debug.Log($"BESTIARY note: {kind.name} also has {string.Join(",",gone)}, and {name} has not");}
            brain.visual=body;if(old)Object.DestroyImmediate(old);
            Ok(Whole(root),$"{name} stands in a body of its own ({made.triangles[0]} triangles near, {made.triangles[^1]} far)");
            own.prefab=PrefabUtility.SaveAsPrefabAsset(root,home+name+".prefab");
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        own.motion=name;own.flesh=flesh;own.antics=Antics(made);own.walk=made.walk;own.run=made.run;own.side=made.side;own.back=made.back;
        own.courses=made.strikes.Where(b=>b.way!=null && b.way.Length>=6).Select(b=>new CreatureBody.Course{blow=b.id,way=Way(b.way)}).ToArray();
        own.clips=clips;own.links=new MonsterLink[0];
        if(strings!=null)
        {
            var wanted=strings.links.Where(l=>!string.IsNullOrEmpty(l.clip)).ToArray();
            if(wanted.Length>0){var joins=Led(name,name,own.prefab.GetComponent<MonsterBrain>().visual.transform,wanted);if(joins!=null)own.clips=clips.Concat(joins).ToArray();}
            own.links=Links(strings);
        }
        var has=own.clips.ToDictionary(c=>c.name.Split('|')[^1]);
        var needed=ordinary.Concat(d.attacks.Select(a=>a.id)).Concat(own.antics.Select(a=>a.id)).Concat(new[]{"StrafeL","StrafeR","Back"}).Concat(own.links.Where(l=>l.clip!="").Select(l=>l.clip)).Concat(kind.own.Split(',').Where(n=>n!="")).Distinct().Where(n=>!has.ContainsKey(n)).ToArray();
        Ok(needed.Length==0,$"{name} has every motion it plays ({own.clips.Length} clips{(needed.Length>0?"; missing "+string.Join(",",needed):"")})");
        // The rule changes no blow's time, so its own clips must be as long as its origin's blows.
        var off=d.attacks.Where(a=>has.TryGetValue(a.id,out var c) && Mathf.Abs(c.length-a.Duration)>.07f || a.Travels && own.courses.All(c=>c.blow!=a.id || c.way.Length!=a.way.Length)).Select(a=>a.id).ToArray();
        Ok(off.Length==0,$"{name}'s blows keep the time and the way of a {kind.name}'s"+(off.Length>0?" (not "+string.Join(", ",off)+")":""));
        Ok(own.walk>0 && own.run>0,$"{name} walks at {own.walk:0.00} and runs at {own.run:0.00} m/s in its own clips");
        EditorUtility.SetDirty(own);
    }
    static Vector3[] Way(float[] w)=>w==null || w.Length<6?new Vector3[0]:Enumerable.Range(0,w.Length/3).Select(i=>new Vector3(w[i*3],w[i*3+1],w[i*3+2])).ToArray();
    static readonly Dictionary<string,AudioClip> heard=new();
    static AudioClip Sound(string named)
    {
        if(heard.TryGetValue(named,out var c) && c)return c;
        return heard[named]=Resources.LoadAll<AudioClip>("Resonance").FirstOrDefault(a=>System.Text.RegularExpressions.Regex.Replace(a.name,"_\\d+$","")==named);
    }
    // A blow it had before keeps what the book does not speak of: whose guard it asks for, its sound, its spark, whom it may hit.
    static MonsterStrike Strike(Blow b,MonsterStrike had,string sound)
    {
        var s=had??new MonsterStrike{defense=b.blockable?Defense.Either:Defense.None};
        s.id=b.id;s.socket=b.socket;s.damage=b.damage;s.minimum=b.minimum;s.reach=b.reach;s.startup=b.startup;s.active=b.active;s.recovery=b.recovery;s.cooldown=b.cooldown;s.advance=b.advance;
        s.radius=b.radius;s.weight=b.weight;s.stagger=b.stagger;s.push=b.push;s.armor=b.armor;s.armorFrom=b.armorFrom;s.clash=b.clash;s.turn=b.turn;s.blockable=b.blockable;s.flank=b.flank;s.side=b.side;s.way=Way(b.way);
        if(had==null && sound!=null){s.cue=Sound(sound);Ok(s.cue,$"{b.id} has a sound ({sound})");}
        return s;
    }

    static MonsterLink[] Links(Strings made)
    {
        BlowOutcome On(string w)=>w switch{"miss"=>BlowOutcome.Missed,"hit"=>BlowOutcome.Struck,"block"=>BlowOutcome.Blocked,"parry"=>BlowOutcome.Parried,_=>BlowOutcome.Any};
        return made.links.Select(l=>new MonsterLink{after=l.after,on=On(l.on),next=l.next,at=l.at,beat=l.beat,weight=l.weight,clip=l.clip??""}).ToArray();
    }
    // The clips that lead a body from one blow into another, or null if there is no file of them.
    static AnimationClip[] Led(string name,string title,Transform body,Join[] wanted)
    {
        var path=Dir+"Flow/"+name+"_Flow.fbx";
        var i=AssetImporter.GetAtPath(path) as ModelImporter;if(!i){Ok(false,"no "+path);return null;}
        // The root is kept, so that every curve speaks of the same bone, by the same path, as in the body's own file.
        i.materialImportMode=ModelImporterMaterialImportMode.None;i.importCameras=i.importLights=i.importBlendShapes=false;i.globalScale=1;i.useFileScale=true;i.preserveHierarchy=true;i.optimizeGameObjects=false;
        i.animationType=ModelImporterAnimationType.Generic;i.avatarSetup=ModelImporterAvatarSetup.NoAvatar;i.importAnimation=true;i.resampleCurves=true;
        i.animationCompression=ModelImporterAnimationCompression.KeyframeReduction;i.animationRotationError=.1f;i.animationPositionError=.1f;i.animationScaleError=.5f;i.SaveAndReimport();
        var joins=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        var astray=joins.SelectMany(c=>AnimationUtility.GetCurveBindings(c)).Select(b=>b.path).Distinct().Where(p=>p!="" && p!="Flow" && !body.Find(p)).ToArray();
        Ok(astray.Length==0,$"{title}'s joining clips move its own bones"+(astray.Length>0?" (not "+string.Join(", ",astray.Take(4))+")":""));
        var names=joins.Select(c=>c.name.Split('|')[^1]).ToHashSet();var gone=wanted.Where(l=>!names.Contains(l.clip)).Select(l=>l.clip).ToArray();
        Ok(gone.Length==0,$"{title} has a clip for each of its {wanted.Length} joins"+(gone.Length>0?" (missing "+string.Join(", ",gone)+")":""));
        return joins;
    }

    // ---- From one blow into the next: the links, and the clips that lead the body over (Flow/<name>_Flow.fbx: bones and movement, no body).
    static void Joins(string name,string at,Strings made)
    {
        var d=Resources.Load<MonsterDefinition>(at);if(!d){Ok(false,"no creature at "+at);return;}
        var wanted=made.links.Where(l=>!string.IsNullOrEmpty(l.clip)).ToArray();
        if(wanted.Length>0)
        {
            var joins=Led(name,d.title,d.prefab.GetComponent<MonsterBrain>().visual.transform,wanted);if(joins==null)return;
            var names=joins.Select(c=>c.name.Split('|')[^1]).ToHashSet();d.clips=d.clips.Where(c=>c && !names.Contains(c.name.Split('|')[^1])).Concat(joins).ToArray();
        }
        d.links=Links(made);
        d.longest=made.most;d.restraint=made.restraint;d.breath=made.breath;EditorUtility.SetDirty(d);
        bool Known(string id)=>d.attacks.Any(a=>a.id==id);
        Ok(d.links.All(l=>Known(l.next) && (l.after=="Parried" || Known(l.after))),$"{d.title} joins {d.links.Length} pairs of blows, up to {d.longest} in a string");
        var late=d.links.Where(l=>l.after!="Parried" && l.at>=d.attacks.First(a=>a.id==l.after).Duration).Select(l=>l.after+" to "+l.next).ToArray();
        Ok(late.Length==0,$"{d.title}'s blows are taken over before they are done"+(late.Length>0?" ("+string.Join(", ",late)+")":""));
    }

    // ---- What the variants wear: one prefab to a piece, under the name CreatureVariants asks for, in the creature's own space.
    static void Outfits(Outfit o)
    {
        string dir=Dir+"Variants/";bool bends=o.sway!=null && o.sway.Length>0;var model=Model(dir+o.model+".fbx",false,bends);var skin=Skin(dir+o.model+"_Worn",o.glow);var afar=Skin(dir+o.model+"_WornFar",o.glow);
        foreach(var map in new[]{"Color","Mask","Glow"})Sheet(dir+o.model+"_Body",map);          // the shared body in its own colours, for the four that have them
        var whole=Object.Instantiate(model);
        try
        {
            foreach(var group in whole.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.Contains("_LOD")).GroupBy(r=>r.name.Substring(0,r.name.LastIndexOf("_LOD"))).ToArray())
            {
                var piece=new GameObject(group.Key);
                // What swings on it hangs from a small skeleton of its own, which goes with it to the bone it is worn on.
                var own=whole.transform.Find(group.Key+"_Root");if(own)own.SetParent(piece.transform,true);
                foreach(var r in group)
                {
                    r.transform.SetParent(piece.transform,true);var worn=r.name.EndsWith("_LOD2")?afar:skin;r.sharedMaterials=r.sharedMaterials.Select(_=>worn).ToArray();
                    if(r is SkinnedMeshRenderer s){var b=s.localBounds;b.Expand(.5f/Mathf.Max(.0001f,(s.rootBone?s.rootBone:s.transform).lossyScale.x));s.localBounds=b;}
                }
                var told=o.sway?.FirstOrDefault(w=>w.piece==group.Key);if(told!=null)Sways(piece,told.chains,null,group.Key);
                Distances(piece);
                var made=PrefabUtility.SaveAsPrefabAsset(piece,"Assets/Resources/Variants/"+group.Key+".prefab");Object.DestroyImmediate(piece);
                Ok(made && VariantTuning.Live.table.Any(v=>v.pieces.Contains(group.Key)),$"{group.Key} is worn by a variant");
            }
        }
        finally{Object.DestroyImmediate(whole);}
    }
}
