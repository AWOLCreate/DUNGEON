using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The Iron Colossus's own part of the creature importer: his scale, his skin and his book of moves.
//   -executeMethod PhaseXCreatures.BuildColossus    the Colossus alone, with his pose bank
public static partial class PhaseXCreatures
{
    public const float ColossusScale=.84f;
    const string Skins=Dir+"Colossus/";
    public static void BuildColossus()
    {
        count=errors=0;
        try
        {
            Colossus(Spoils());
            AssetDatabase.SaveAssets();
            MonsterPoseBake.Bake("World/Hollowdeep/Creatures/Colossus");
            AssetDatabase.SaveAssets();
        }
        catch(System.Exception e){Ok(false,"build threw "+e);}
        Debug.Log($"X results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static Texture2D Skin(string file,bool normal,bool linear)
    {
        var path=Skins+file;var at=(TextureImporter)AssetImporter.GetAtPath(path);
        if(!at)throw new FileNotFoundException(path);
        at.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        at.sRGBTexture=!normal && !linear;at.mipmapEnabled=true;at.maxTextureSize=4096;at.anisoLevel=4;
        at.textureCompression=TextureImporterCompression.CompressedHQ;at.alphaSource=TextureImporterAlphaSource.FromInput;at.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static readonly Dictionary<string,Material> skins=new();
    // The body's sheet is worn by five surfaces, so that the visor, the furnace and each stack can be lit by themselves.
    static Material ColossusSkin(Material source)
    {
        string name=source?source.name.Split('.')[0]:"ColossusBody";
        if(skins.TryGetValue(name,out var had) && had)return had;
        string sheet=name=="ColossusLimbs"?"ColossusLimbs":name is "ColossusForge" or "ColossusCoals"?"ColossusForge":"ColossusBody";
        var path=Skins+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        // The slag is a surface of its own: crust moving on something bright.
        if(name=="ColossusSlag"){m.shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/ForgeSlag.shader");m.SetColor("_EmissionColor",Color.black);EditorUtility.SetDirty(m);return skins[name]=m;}
        m.shader=Shader.Find("Universal Render Pipeline/Lit");
        string Ext(string kind)=>File.Exists(Skins+sheet+"_"+kind+".png")?".png":".jpg";
        Texture2D T(string kind,bool normal=false,bool linear=false)=>Skin(sheet+"_"+kind+Ext(kind),normal,linear);
        m.SetColor("_BaseColor",Color.white);m.SetTexture("_BaseMap",T("BaseColor"));
        m.SetTexture("_BumpMap",T("Normal",true));m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap",T("MetallicSmoothness",false,true));m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",1);
        m.SetTexture("_OcclusionMap",T("Occlusion",false,true));m.EnableKeyword("_OCCLUSIONMAP");m.SetFloat("_OcclusionStrength",1);
        // Cold until the restart: the map is there, its light is black. The boss lights each surface with a property block.
        m.SetTexture("_EmissionMap",T("Emission"));m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);
        m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return skins[name]=m;
    }

    // ---- His blows. Hit, Active and what is left of the clip after them; no step, no turn and no cooldown of their own:
    // the boss moves and aims him, and the director spaces his actions. Weight 0 throughout: this brain never picks one. ----
    static MonsterStrike[] ColossusStrikes()
    {
        MonsterStrike S(string id,string socket,int damage,float hit,float active,float rest,float radius,bool guard,float push,float armor,float reach)=>new()
            {id=id,socket=socket,damage=damage,startup=hit,active=active,recovery=rest,radius=radius,blockable=guard,clash=guard?1.4f:0,defense=guard?Defense.Either:Defense.None,
            push=push,stagger=1,armor=armor,armorFrom=0,reach=reach,turn=0,advance=0,cooldown=0,weight=0,opening=1.2f,cue=ColossusCue(id)};
        // The seven he no longer uses stay in the data, as they were, so that nothing which names them is lost.
        MonsterStrike Old(string id,string socket,int damage,float reach,float startup,float active,float recovery,float radius,Defense defense,float armor)
        {var m=Move(id,socket,damage,reach,startup,active,recovery,radius,1,defense,0,0,armor,0);m.weight=0;m.turn=0;return m;}
        return new[]{
            // Cold Iron
            S("ColossusHammer","HammerTip",42,1.15f,.20f,1.65f,.84f,false,6,60,5),
            S("ColossusSweep","HammerTip",30,.95f,.65f,1.10f,.84f,true,5,40,6.2f),
            S("ColossusRake","ClawTip",22,.65f,.40f,.95f,.85f,true,0,40,6.5f),
            S("ColossusStompL","FootL",30,.85f,.15f,1.00f,1.5f,false,4,60,3.5f),
            S("ColossusStompR","FootR",30,.85f,.15f,1.00f,1.5f,false,4,60,3.5f),
            S("ColossusFaultline","HammerTip",30,1.75f,.67f,.78f,.65f,false,4,50,10),
            S("ColossusAdvance","ForeL",34,1.30f,.75f,1.35f,.8f,true,3,60,9.5f),
            // Uncontained Furnace
            S("ColossusCharge","HammerTip",44,.85f,.75f,.30f,.84f,false,7,120,14),
            S("ColossusBoots","FootL",12,.85f,.75f,.30f,1.5f,true,4,120,14),
            S("ColossusHook","HammerTip",34,.80f,.80f,.10f,.84f,true,6,80,7.4f),
            S("ColossusPiston","HammerTip",46,1.10f,.20f,1.70f,.84f,false,6,90,5.5f),
            S("ColossusRing","HammerTip",16,1.20f,.45f,0,.5f,true,3,90,5.5f),
            S("ColossusCrosscut","HammerTip",32,.60f,.50f,.10f,.84f,true,5,70,8),
            S("ColossusVault","HammerTip",46,2.00f,.12f,1.90f,.84f,false,6,100,14),
            S("ColossusBackdraft","ClawTip",20,.75f,.40f,.05f,1.05f,true,2,50,3.5f),
            // Set aside
            Old("ColossusAssembly","HammerTip",30,4.6f,3.5f,.35f,1.15f,1.6f,Defense.Either,40),
            Old("ColossusArmor","PlateC",6,3.2f,.6f,1.6f,.6f,2f,Defense.Either,95),
            Old("ColossusBarrage","Core",1,22,1.0f,1.9f,.7f,.05f,Defense.None,70),
            Old("ColossusEruption","Core",1,9,2.35f,.5f,.75f,.05f,Defense.None,90),
            Old("ColossusRuin","HammerTip",34,5.5f,1.85f,.3f,1.05f,1.6f,Defense.Either,60),
            Old("ColossusDischarge","Core",1,20,1.9f,1.4f,.9f,.05f,Defense.None,80),
            Old("ColossusOverdrive","ClawTip",30,4.6f,3.3f,.25f,2.45f,1.6f,Defense.Either,50),
            Old("ColossusLastFurnace","HammerTip",50,24,6.4f,.3f,1.3f,2,Defense.None,120)};
    }
    // One short groan of the machinery gathering, for every blow: what tells them apart is what the body does.
    static AudioClip ColossusCue(string id)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Resonance/Colossus/ColossusGather_"+(id.Length%3)+".wav");
    [System.Serializable] sealed class ClipTable{public ColossusClip[] clips;}
    // ---- His book of moves (Resources/World/Hollowdeep/Creatures/ColossusMoves), from the table of the encounter and the
    // root travel written beside the clips (Art/PhaseX/Hollowdeep/Creatures/Colossus/clips.json). ----
    static void ColossusBook(MonsterDefinition d)
    {
        var b=Asset<ColossusMoves>(Dir+"ColossusMoves.asset");
        b.clips=JsonUtility.FromJson<ClipTable>(File.ReadAllText("Art/PhaseX/Hollowdeep/Creatures/Colossus/clips.json")).clips;
        ColossusBurn Burn(float from,float to,int spends=4)=>new(){start=from,end=to,spends=spends};
        // Cold: he follows at 40 degrees a second until the lock.
        ColossusBeat Cold(string strike,ColossusWork work,float lockAt,float aim,float opening,bool stops=true)=>new(){clip=strike,strike=strike,work=work,track=40,lockAt=lockAt,aim=aim,opening=opening,stops=stops};
        ColossusBeat Hot(string strike,ColossusWork work,float lockAt,float aim,float snapAt,params ColossusBurn[] burns)=>new(){clip=strike,strike=strike,work=work,track=75,lockAt=lockAt,aim=aim,snapAt=snapAt,burns=burns};
        ColossusBeat Vent(float seconds)=>new(){clip="Vent",work=ColossusWork.Vent,length=seconds,opening=seconds};
        ColossusAction Do(string id,string title,int phase,float near,float far,float weight,float cooldown,int burns,params ColossusBeat[] beats)=>new(){id=id,title=title,phase=phase,near=near,far=far,weight=weight,cooldown=cooldown,burns=burns,beats=beats};
        ColossusBeat Rush(int spends=4)=>Hot("ColossusCharge",ColossusWork.Rush,.55f,2.14f,.55f,Burn(.85f,1.45f,spends));
        ColossusBeat Hook(int spends=4){var h=Hot("ColossusHook",ColossusWork.Hook,.30f,0,.45f,Burn(.70f,1.50f,spends));h.pressure=2;return h;}
        ColossusBeat Piston(int spends=4){var p=Hot("ColossusPiston",ColossusWork.Piston,.80f,.63f,.80f,Burn(1.10f,1.20f,spends));p.opening=1.7f;return p;}
        var back=Hot("ColossusBackdraft",ColossusWork.Backdraft,.50f,-.9f,.50f,Burn(.75f,1.10f));back.stops=false;
        var step=new ColossusBeat{clip="ColossusCrosscutStep",work=ColossusWork.Dash,track=75,lockAt=.70f,snapAt=.50f,burns=new[]{Burn(.70f,1.10f)}};
        var vault=Hot("ColossusVault",ColossusWork.Vault,1.05f,.28f,.75f,Burn(1.05f,1.20f),Burn(1.80f,2.00f));vault.opening=1.9f;
        var knock=new ColossusBeat{clip="Knock",work=ColossusWork.Knock,cut=.45f,track=75,lockAt=.45f,aim=2.14f};
        // The lift of the Piston Drop, a tenth slower, and out of its opening early: the long vent is this string's.
        var last=Piston(2);last.holdAt=.70f;last.hold=.10f;last.cut=1.75f;last.opening=0;
        b.actions=new[]{
            Do("Hammer","Dead Weight",1,2.8f,5,1.3f,5,0,Cold("ColossusHammer",ColossusWork.Cap,.80f,.62f,1.65f)),
            Do("Sweep","Rail Sweep",1,3.6f,6.2f,1.1f,5,0,Cold("ColossusSweep",ColossusWork.Sweep,.70f,0,1.10f)),
            Do("Rake","Ore Rake",1,2.5f,6.5f,1,4,0,Cold("ColossusRake",ColossusWork.Rake,.40f,-1.75f,.95f)),
            Do("Stomp","Seized Joint",1,0,3.5f,1.4f,4,0,Cold("ColossusStompL",ColossusWork.Stomp,.50f,-1.83f,1),Cold("ColossusStompR",ColossusWork.Stomp,.50f,1.65f,1)),
            Do("Fault","Fault Line",1,5,13,1,9,0,Cold("ColossusFaultline",ColossusWork.Fault,.80f,0,.78f)),
            Do("Haul","Broken Haul",1,6.5f,9.5f,1.6f,10,0,Cold("ColossusAdvance",ColossusWork.Haul,1,0,1.35f,false)),
            Do("Slump","against a wall",1,0,99,0,0,0,new ColossusBeat{clip="ColossusAdvance",work=ColossusWork.Slump,from=2.05f,length=2,opening=2}),
            Do("Rush","Foundry Rush",2,6.5f,14,1.4f,6,1,Rush(),Vent(1.7f)),
            Do("Hook","Hook Turn",2,2.5f,7.6f,0,0,1,Hook(),Vent(1.7f)),
            Do("Piston","Piston Drop",2,2.8f,5.5f,1.2f,7,1,Piston()),
            Do("Crosscut","Crosscut",2,3.5f,8,1,9,2,step,Hot("ColossusCrosscut",ColossusWork.Crosscut,.30f,0,.30f,Burn(.50f,1.05f)),Vent(1.7f)),
            Do("Vault","Furnace Vault",2,8,14,1,12,2,vault),
            Do("Backdraft","Backdraft",2,0,3.5f,1.6f,7,1,back,Vent(1.7f)),
            Do("LastShift","Last Shift",2,6.5f,14,2.5f,30,3,knock,knock,knock,Rush(3),Hook(3),last,Vent(2.6f)),
            Do("Jam","crumpled into his own arm",2,0,99,0,0,0,new ColossusBeat{clip="Jam",work=ColossusWork.Jam,length=2.1f,opening=2.1f})};
        var shift=b.Action("LastShift");shift.ultimate=true;shift.below=.25f;
        // The boots stand to either side of him: who is under one need not be in front.
        b.Action("Stomp").angle=180;b.Action("Hook").angle=180;b.Action("Backdraft").angle=40;
        // He finishes coming round to them on the heel, after the first burn is out.
        b.Action("Crosscut").beats[1].track=150;
        EditorUtility.SetDirty(b);
        var strikes=d.attacks.Select(a=>a.id).ToHashSet();
        var clips=b.clips.Select(c=>c.name).ToHashSet();
        Ok(b.actions.SelectMany(a=>a.beats).All(x=>clips.Contains(x.clip) && (x.strike=="" || strikes.Contains(x.strike))),"every beat of the Colossus's thirteen moves has its clip and its blow");
        foreach(var x in b.actions.SelectMany(a=>a.beats).Where(x=>x.strike!="" && x.cut<=0))
        {
            var s=d.attacks.First(a=>a.id==x.strike);
            Ok(Mathf.Abs(s.Duration+x.hold-b.Clip(x.clip).length)<.05f,$"{x.strike}: {s.Duration:0.00} s of blow in a clip of {b.Clip(x.clip).length:0.00} s");
        }
    }
}
