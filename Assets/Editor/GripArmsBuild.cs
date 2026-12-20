using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Sections 7, 10, 11 and 13 (sp-equipment): the grip movesets, the missing Magic Conduits and the single dagger.
// Run: GripArmsBuild.Build (batch). Builds, in Resources/Loadout:
//  - grip movesets over the body clips of Art/PhaseVIII/grips.py (DungeonGrips.bytes) and WeaponHold's two-handed paths:
//    MovesSwordTwo, MovesLongsword, MovesLongswordTwo, MovesKatana, MovesKatanaTwo, MovesMaceTwo, MovesStaffTwo, and the
//    one-handed sets of the weapons authored for two hands: MovesSpearOne, MovesAxeOne, MovesHammerOne; MovesDaggerOne;
//  - Conduits/: wand, grimoire, crystal orb, greatstaff, chime, talisman, relic, Runic Gauntlet, enchanted spear, each with
//    a held model kitbashed from existing meshes and materials, a pickup and an icon; and Dirk (a single dagger);
//  - Resources/GripTuning.asset with the section 9 and 13 starting values.
// Existing item assets and ids are not touched here (EquipmentMigration writes their hand rules and profiles).
public static class GripArmsBuild
{
    const string Dir="Assets/Resources/Loadout/";
    const string Conduits=Dir+"Conduits/";
    static T Asset<T>(string path) where T:ScriptableObject
    {
        var a=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!a){a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,path);}
        return a;
    }
    static AttackDefinition Copy(AttackDefinition a)=>JsonUtility.FromJson<AttackDefinition>(JsonUtility.ToJson(a));
    static IEnumerable<AttackDefinition> All(CombatMoveset m)
    {
        foreach(var a in m.combo)yield return a;
        yield return m.heavy;
        if(m.rushLight!=null)yield return m.rushLight;
        if(m.rushHeavy!=null)yield return m.rushHeavy;
        if(m.moves!=null)foreach(var a in m.moves)if(a!=null)yield return a;
    }
    // One strike of a grip's own list: its clip, timing, weight and window. The rest comes from the family's template.
    struct S
    {
        public string tail,clip;public float duration,damage,stamina;public Vector2 active;public bool charge;
        public S(string t,string c,float d,float dmg,float sta,float a0,float a1,bool ch=false){tail=t;clip=c;duration=d;damage=dmg;stamina=sta;active=new(a0,a1);charge=ch;}
    }
    static AttackDefinition Strike(AttackDefinition template,string prefix,S s,bool heavy)
    {
        var a=Copy(template);
        a.id=prefix+s.tail;a.clip=s.clip;a.duration=s.duration;a.damageScale=s.damage;a.stamina=s.stamina;
        a.active=s.active;a.buffer=new Vector2(Mathf.Min(.2f,s.active.x-.05f),.86f);a.chain=new Vector2(Mathf.Max(.74f,s.active.y+.02f),.93f);
        a.context=AttackContext.Standing;a.direction=AttackDirection.None;a.heavy=heavy;a.charge=s.charge;a.chargeAt=0;a.commit=0;
        a.morphs=null;a.minSpeed=a.referenceSpeed=a.healthMomentum=a.postureMomentum=0;
        return a;
    }
    static CombatMoveset Moves(string name,CombatMoveset source,string prefix,S[] combo,S heavy,Action<AttackDefinition> each,Action<CombatMoveset> set,
        string lightCue=null,string heavyCue=null)
    {
        var m=Asset<CombatMoveset>(Dir+name+".asset");
        EditorUtility.CopySerialized(source,m);
        m.name=name;
        var template=source.combo[0];
        m.combo=combo.Select(s=>Strike(template,prefix,s,false)).ToArray();
        m.heavy=heavy.clip==null?Copy(source.heavy):Strike(source.heavy??template,prefix,heavy,true);
        if(heavy.clip==null){m.heavy.id=prefix+heavy.tail;}
        // The family's contextual strikes come along under this set's own ids.
        var used=new HashSet<string>(All(m).Take(m.combo.Length+1).Select(a=>a.id));
        var renamed=new Dictionary<string,string>();
        foreach(var a in All(m).Skip(m.combo.Length+1))
        {
            string tail=a.id.Substring(a.id.IndexOf('.')+1),id=prefix+tail;
            for(int n=2;!used.Add(id);n++)id=prefix+tail+n;
            renamed[a.id]=id;a.id=id;
        }
        foreach(var a in All(m))if(a.morphs!=null)a.morphs=a.morphs.Where(renamed.ContainsKey).Select(x=>renamed[x]).ToArray();
        foreach(var a in All(m))
        {
            each?.Invoke(a);
            if(lightCue!=null)a.swingCue=a==m.heavy || a.charge?heavyCue:lightCue;
        }
        set?.Invoke(m);
        m.Normalize();
        EditorUtility.SetDirty(m);
        var bad=All(m).Where(a=>!a.Valid).Select(a=>a.id+"("+a.clip+")").ToArray();
        if(!m.Valid || bad.Length>0)throw new Exception($"Moveset {name} is not valid: {string.Join(", ",bad)}");
        Debug.Log($"GRIPARMS moveset {name}: combo {string.Join(" ",m.combo.Select(a=>a.clip+"@"+a.duration.ToString("0.00")))}, heavy {m.heavy.clip}, {All(m).Count()} strikes");
        return m;
    }
    static float P(AttackDefinition a)=>a.postureScale>0?a.postureScale:1;
    static CombatMoveset Load(string name)=>AssetDatabase.LoadAssetAtPath<CombatMoveset>(Dir+name+".asset")??throw new Exception(name+" missing");

    static void BuildMovesets()
    {
        var sword=Load("Sword");var mace=Load("MovesMace");var staff=Load("MovesStaff");
        var spear=Load("MovesSpear");var axe=Load("MovesBattleaxe");var hammer=Load("MovesWarhammer");
        // Arming sword (and broad, short, curved swords) in both hands: descending diagonal, rising cut, overhead finish.
        Moves("MovesSwordTwo",sword,"swordtwo.",new[]{new S("Diagonal","TwoDiagonal",.72f,1,11,.38f,.58f),new S("Rising","TwoRising",.7f,1.05f,11,.37f,.57f),
            new S("Overhead","TwoOverhead",.86f,1.35f,14,.4f,.6f)},new S("Plunge","TwoPlunge",.92f,1.9f,22,.4f,.62f,true),
            a=>{a.postureScale=P(a)*1.15f;a.movement*=.85f;a.knockback*=1.15f;},m=>{m.mitigation=Mathf.Min(.9f,m.mitigation*1.12f);},"GreatswordSwing","GreatswordHeavy");
        // Longsword, one hand: horizontal cut, reverse cut, thrust, a precise parry.
        Moves("MovesLongsword",sword,"longsword.",new[]{new S("Cut","SlashR",.6f,1,9,.36f,.6f),new S("Reverse","SlashL",.62f,1.05f,9,.36f,.6f),
            new S("Thrust","Stab",.58f,1.15f,10,.34f,.58f)},new S("Heavy",null,0,0,0,0,0),
            null,m=>{m.parryWindow*=1.2f;});
        // Longsword, two hands: descending diagonal, rising cut, overhead finish, reinforced deflection.
        Moves("MovesLongswordTwo",sword,"longswordtwo.",new[]{new S("Diagonal","TwoDiagonal",.74f,1,11,.38f,.58f),new S("Rising","TwoRising",.7f,1.05f,11,.37f,.57f),
            new S("Overhead","TwoOverhead",.9f,1.4f,15,.4f,.6f)},new S("Crown","TwoOverhead",1.02f,2,24,.42f,.62f,true),
            a=>{a.postureScale=P(a)*1.15f;a.movement*=.85f;},m=>{m.mitigation=Mathf.Min(.9f,m.mitigation*1.25f);m.parryWindow*=1.1f;m.guardArc+=10;},"GreatswordSwing","GreatswordHeavy");
        // Katana, one hand: a quick drawing cut and precise cuts.
        Moves("MovesKatana",sword,"katana.",new[]{new S("DrawCut","Cut",.5f,.95f,8,.3f,.55f),new S("Return","ReturnCut",.55f,1,8,.33f,.58f),
            new S("Thrust","Stab",.52f,1.1f,8,.32f,.56f)},new S("Iai","Undercut",.7f,1.7f,16,.36f,.6f),
            a=>{a.movement=Mathf.Min(1,a.movement*1.1f);},null);
        // Katana, two hands: flowing cuts with stronger posture pressure.
        Moves("MovesKatanaTwo",sword,"katanatwo.",new[]{new S("Flow","TwoFlow",.62f,1,10,.36f,.56f),new S("Rising","TwoRising",.64f,1.05f,10,.37f,.57f),
            new S("Diagonal","TwoDiagonal",.66f,1.15f,11,.38f,.58f),new S("Flow2","TwoFlow",.6f,1.25f,10,.36f,.56f)},new S("Crown","TwoOverhead",.88f,1.8f,20,.4f,.6f,true),
            a=>{a.postureScale=P(a)*1.25f;a.movement*=.9f;},null,"GreatswordSwing","GreatswordHeavy");
        // Mace or scepter in two hands: planted rotational cleaves and a crushing blow.
        Moves("MovesMaceTwo",mace,"macetwo.",new[]{new S("Wheel","TwoWheel",.84f,1.05f,13,.4f,.6f),new S("WheelBack","TwoWheelBack",.82f,1.15f,13,.4f,.6f)},
            new S("Crush","TwoCrush",1.02f,1.95f,26,.42f,.62f,true),
            a=>{a.postureScale=P(a)*1.2f;a.knockback*=1.2f;a.movement*=.8f;},m=>{m.mitigation=Mathf.Min(.9f,m.mitigation*1.1f);},"MaulSwing","MaulHeavy");
        // Staff braced in two hands: quarterstaff combinations.
        Moves("MovesStaffTwo",staff,"stafftwo.",new[]{new S("Jab","StaffJab",.5f,.85f,6,.34f,.56f),new S("SwingR","StaffSwingR",.62f,1,8,.37f,.58f),
            new S("SwingL","StaffSwingL",.62f,1.1f,8,.37f,.58f)},new S("Sweep","StaffSweep",.88f,1.55f,15,.4f,.62f),
            a=>{a.knockback*=1.2f;},m=>{m.mitigation=Mathf.Min(.9f,m.mitigation*1.1f);m.guardArc=Mathf.Max(m.guardArc,140);});
        // Spear in one hand: guarded thrusts beside a shield, a shorter grip.
        Moves("MovesSpearOne",spear,"spearone.",new[]{new S("Stab","Stab",.55f,1,7,.34f,.58f),new S("Stab2","Stab",.55f,1.05f,7,.34f,.58f),
            new S("Thrust","LungeThrust",.7f,1.2f,10,.36f,.6f)},new S("Lunge",null,0,0,0,0,0),
            a=>{a.range*=.85f;a.movement=Mathf.Min(1,a.movement*1.05f);},null);
        // Battle axe and war hammer in one hand: compact strikes.
        Moves("MovesAxeOne",axe,"axeone.",new[]{new S("SlashR","SlashR",.58f,1,9,.36f,.6f),new S("SlashL","SlashL",.6f,1.05f,9,.36f,.6f),
            new S("Chop","Chop",.68f,1.25f,11,.38f,.6f)},new S("Cleave",null,0,0,0,0,0),
            a=>{a.range*=.8f;a.movement=Mathf.Min(1,a.movement*1.1f);},null);
        Moves("MovesHammerOne",hammer,"hammerone.",new[]{new S("Chop","Chop",.7f,1,11,.38f,.6f),new S("Swing","SlashR",.68f,1.05f,11,.36f,.6f),
            new S("Chop2","Chop",.76f,1.25f,12,.38f,.6f)},new S("Heavy",null,0,0,0,0,0),
            a=>{a.range*=.8f;a.movement=Mathf.Min(1,a.movement*1.1f);},null);
        // A single dagger: quick close strikes, cheap on breath, little posture.
        Moves("MovesDaggerOne",sword,"daggerone.",new[]{new S("Cut","Cut",.45f,.9f,6,.32f,.56f),new S("Stab","Stab",.42f,1,6,.3f,.55f),
            new S("Return","ReturnCut",.48f,1.05f,6,.32f,.56f)},new S("Heavy",null,0,0,0,0,0),
            a=>{a.range=1.1f;a.radius=.06f;a.postureScale=P(a)*.6f;a.movement=Mathf.Min(1,a.movement*1.2f);a.knockback*=.6f;if(a.heavy){a.duration*=.85f;a.damageScale=1.6f;}},
            m=>{m.mitigation=.3f;m.guardArc=80;},"DaggerSlash","DaggerHeavy");
    }

    // --- Conduit models: existing meshes and materials, origin at the grip, +Y toward the striking or casting end ----------
    static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Art/Materials/"+name+".mat")??throw new Exception(name+".mat missing");
    static void Part(GameObject root,PrimitiveType type,Vector3 at,Vector3 size,Vector3 euler,string mat)
    {
        var p=GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(p.GetComponent<Collider>());
        p.name=type+" "+mat;
        p.transform.SetParent(root.transform,false);
        p.transform.localPosition=at;p.transform.localScale=size;p.transform.localRotation=Quaternion.Euler(euler);
        p.GetComponent<MeshRenderer>().sharedMaterial=Mat(mat);
    }
    static GameObject From(string prefab,Vector3 scale)
    {
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+prefab+".prefab")??throw new Exception(prefab+" missing");
        var root=new GameObject();
        var copy=(GameObject)Object.Instantiate(src,root.transform);copy.name="Base";
        copy.transform.localScale=Vector3.Scale(copy.transform.localScale,scale);
        return root;
    }
    static float Top(GameObject root)=>root.GetComponentsInChildren<Renderer>().Select(r=>r.bounds.max.y).Max()-root.transform.position.y;
    static GameObject Model(string key)
    {
        GameObject m;
        switch(key)
        {
            case "Wand":
                m=new GameObject();
                Part(m,PrimitiveType.Cylinder,new(0,.12f,0),new(.018f,.16f,.018f),Vector3.zero,"DarkWood");
                Part(m,PrimitiveType.Cylinder,new(0,0,0),new(.024f,.045f,.024f),Vector3.zero,"Leather");
                Part(m,PrimitiveType.Sphere,new(0,.29f,0),new(.035f,.035f,.035f),Vector3.zero,"Crystal");
                break;
            case "Grimoire":
                m=new GameObject();
                Part(m,PrimitiveType.Cube,new(0,.09f,0),new(.06f,.22f,.16f),Vector3.zero,"Leather");
                Part(m,PrimitiveType.Cube,new(0,.09f,.006f),new(.05f,.2f,.155f),Vector3.zero,"Parchment");
                Part(m,PrimitiveType.Cube,new(0,.09f,.08f),new(.066f,.04f,.02f),Vector3.zero,"Brass");
                break;
            case "Orb":
                m=new GameObject();
                Part(m,PrimitiveType.Cylinder,new(0,.02f,0),new(.028f,.06f,.028f),Vector3.zero,"DarkWood");
                Part(m,PrimitiveType.Cylinder,new(0,.09f,0),new(.07f,.02f,.07f),Vector3.zero,"Brass");
                Part(m,PrimitiveType.Sphere,new(0,.17f,0),new(.14f,.14f,.14f),Vector3.zero,"Crystal");
                break;
            case "Greatstaff":
                m=From("StaffModel",new(1.15f,1.25f,1.15f));
                {
                    float top=Top(m);
                    Part(m,PrimitiveType.Sphere,new(0,top+.06f,0),new(.13f,.13f,.13f),Vector3.zero,"Crystal");
                    Part(m,PrimitiveType.Cylinder,new(0,top-.06f,0),new(.06f,.03f,.06f),Vector3.zero,"Iron");
                    Part(m,PrimitiveType.Cylinder,new(0,top*.55f,0),new(.05f,.02f,.05f),Vector3.zero,"Iron");
                }
                break;
            case "Chime":
                m=new GameObject();
                Part(m,PrimitiveType.Cylinder,new(0,.01f,0),new(.02f,.06f,.02f),Vector3.zero,"DarkWood");
                Part(m,PrimitiveType.Sphere,new(0,.12f,0),new(.09f,.08f,.09f),Vector3.zero,"Brass");
                Part(m,PrimitiveType.Cylinder,new(0,.09f,0),new(.095f,.012f,.095f),Vector3.zero,"Brass");
                Part(m,PrimitiveType.Sphere,new(0,.075f,0),new(.03f,.03f,.03f),Vector3.zero,"Iron");
                break;
            case "Talisman":
                m=new GameObject();
                Part(m,PrimitiveType.Cylinder,new(0,.05f,0),new(.008f,.05f,.008f),Vector3.zero,"Rope");
                Part(m,PrimitiveType.Cylinder,new(0,.13f,0),new(.075f,.008f,.075f),new(90,0,0),"CarvedStone");
                Part(m,PrimitiveType.Sphere,new(0,.13f,.01f),new(.025f,.025f,.025f),Vector3.zero,"Ember");
                break;
            case "Relic":
                m=new GameObject();
                Part(m,PrimitiveType.Cube,new(0,.08f,0),new(.08f,.1f,.06f),Vector3.zero,"Brass");
                Part(m,PrimitiveType.Cube,new(0,.085f,0),new(.05f,.06f,.066f),Vector3.zero,"Crystal");
                Part(m,PrimitiveType.Cylinder,new(0,.15f,0),new(.012f,.025f,.012f),Vector3.zero,"Brass");
                break;
            case "Gauntlet":
                m=new GameObject();
                Part(m,PrimitiveType.Cube,new(0,.01f,0),new(.1f,.12f,.11f),Vector3.zero,"Iron");
                Part(m,PrimitiveType.Cube,new(0,.08f,0),new(.11f,.035f,.12f),Vector3.zero,"Iron");
                Part(m,PrimitiveType.Cube,new(0,.02f,.057f),new(.09f,.014f,.004f),Vector3.zero,"Ember");
                Part(m,PrimitiveType.Cube,new(0,.05f,.057f),new(.09f,.014f,.004f),Vector3.zero,"Ember");
                break;
            case "StormSpear":
                m=From("SpearModel",Vector3.one);
                {
                    float top=Top(m);
                    Part(m,PrimitiveType.Cylinder,new(0,top-.42f,0),new(.045f,.02f,.045f),Vector3.zero,"Crystal");
                    Part(m,PrimitiveType.Cylinder,new(0,top-.52f,0),new(.045f,.02f,.045f),Vector3.zero,"Crystal");
                    Part(m,PrimitiveType.Sphere,new(0,top-.47f,0),new(.03f,.03f,.03f),Vector3.zero,"Ember");
                }
                break;
            default:throw new Exception("No model for "+key);
        }
        m.name=key+"Model";
        var held=PrefabUtility.SaveAsPrefabAsset(m,Conduits+key+"Model.prefab");
        Object.DestroyImmediate(m);
        return held;
    }
    static Texture2D Icon(string path,GameObject model)
    {
        var show=(GameObject)Object.Instantiate(model,new Vector3(500,500,500),Quaternion.Euler(0,205,-28));
        var bounds=show.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
        var cam=new GameObject("Icon camera").AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=bounds.extents.magnitude*.78f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
        cam.transform.position=bounds.center-Vector3.forward*5;cam.nearClipPlane=.1f;cam.farClipPlane=20;
        var sun=new GameObject("Icon light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.transform.rotation=Quaternion.Euler(35,25,0);
        var rt=RenderTexture.GetTemporary(128,128,24,RenderTextureFormat.ARGB32);
        cam.targetTexture=rt;cam.Render();
        var last=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);
        tex.ReadPixels(new Rect(0,0,128,128),0,0);
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
        var px=tex.GetPixels32();var corner=px[0];int drawn=0;
        for(int i=0;i<px.Length;i++)
        {
            bool empty=px[i].a<8 || Mathf.Abs(px[i].r-corner.r)+Mathf.Abs(px[i].g-corner.g)+Mathf.Abs(px[i].b-corner.b)<6;
            if(empty)px[i]=new Color32(0,0,0,0);else{px[i].a=255;drawn++;}
        }
        tex.SetPixels32(px);tex.Apply();
        Debug.Log($"GRIPARMS icon {path} covers {drawn*100/px.Length}%");
        Object.DestroyImmediate(show);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(sun.gameObject);
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(old){EditorUtility.CopySerialized(tex,old);return old;}
        AssetDatabase.CreateAsset(tex,path);
        return tex;
    }
    static GameObject Pickup(string path,GameObject model,ItemDefinition d)
    {
        var pick=new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
        var show=(GameObject)Object.Instantiate(model,pick.transform);show.name="Model";
        show.transform.localRotation=Quaternion.Euler(0,0,-90);
        var rb=show.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
        show.transform.localPosition=-rb.center;
        var box=pick.AddComponent<BoxCollider>();box.size=Vector3.Max(rb.size,new Vector3(.08f,.05f,.08f));
        pick.AddComponent<Rigidbody>().mass=Mathf.Max(.5f,d.weight);
        pick.AddComponent<LootItem>().SetData(d.Create());
        var saved=PrefabUtility.SaveAsPrefabAsset(pick,path);
        Object.DestroyImmediate(pick);
        return saved;
    }

    static void BuildItems()
    {
        if(!AssetDatabase.IsValidFolder(Conduits.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/Resources/Loadout","Conduits");
        var staff=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Staff.asset");
        var symbol=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Symbol.asset");
        var spear=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Spear.asset");
        var dagger=AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Resources/Armory/ArmoryIronDagger.asset");
        var boxing=Load("Boxing");
        if(!staff || !symbol || !spear || !dagger)throw new Exception("A source item is missing");
        var made=new List<string>();
        void Weapon(ItemDefinition d,ItemDefinition like)
        {
            d.category=ItemKind.Weapon;d.slot=GearSlot.MainHand;d.paired=false;d.ammo="";d.inflictChance=0;d.stackLimit=1;d.rarity="";
            d.gripOffset=like.gripOffset;d.gripEuler=like.gripEuler;d.gripRoll=like.gripRoll;d.sound=like.sound;d.impact=like.impact;
            d.defense=d.blockBonus=0;d.bonusDamage=0;d.scaled=true;d.clash=.6f;d.light=LightKind.None;d.teaches="";d.set="";d.starterCost=-1;d.outfit="";
        }
        void OffHand(ItemDefinition d)
        {
            d.category=ItemKind.Armor;d.slot=GearSlot.OffHand;d.weapon=WeaponClass.None;d.twoHanded=d.paired=false;d.moveset=null;d.stackLimit=1;d.rarity="";
            d.gripOffset=symbol.gripOffset;d.gripEuler=symbol.gripEuler;d.gripRoll=symbol.gripRoll;d.damage=0;d.speed=1;d.reach=1;d.durability=0;
            d.defense=d.blockBonus=0;d.light=LightKind.None;d.teaches="";d.set="";d.starterCost=-1;d.outfit="";d.ammo="";
        }
        foreach(var key in new[]{"Wand","Grimoire","Orb","Greatstaff","Chime","Talisman","Relic","Gauntlet","StormSpear"})
        {
            var model=Model(key);
            var d=Asset<ItemDefinition>(Conduits+"Conduit"+key+".asset");
            d.equippedModel=model;d.handRule=HandRule.Auto;d.profilesAuthored=false;d.oneHand=new GripProfile();d.twoHand=new GripProfile();d.stow=StowPoint.Auto;
            d.arcane=d.divine=0;
            switch(key)
            {
                case "Wand":
                    Weapon(d,dagger);d.id="dungeon.conduit.wand";d.displayName="Ashwood Wand";d.conduit=ConduitKind.Wand;d.handRule=HandRule.OneHanded;
                    d.description="A Magic Conduit: a short ashwood wand tipped with blue glass. Rapid casting; Fireball leaves it as a fast, narrow bolt. Magic Conductivity 100% in one hand. It is no weapon: a blow with it is a punch.";
                    d.weapon=WeaponClass.None;d.twoHanded=false;d.moveset=boxing;d.damage=4;d.speed=1.1f;d.reach=.9f;d.weight=.4f;d.durability=80;d.value=45;d.arcane=.2f;
                    d.sweepStart=.05f;d.sweepEnd=.3f;break;
                case "Grimoire":
                    Weapon(d,dagger);d.id="dungeon.conduit.grimoire";d.displayName="Bound Grimoire";d.conduit=ConduitKind.Grimoire;d.handRule=HandRule.Versatile;
                    d.description="A Magic Conduit: a leather-bound book of workings, held in one hand or opened in both. Efficient sustained effects; Fireball leaves a lingering patch of flame. Magic Conductivity 100% in one hand, 115% in both.";
                    d.weapon=WeaponClass.None;d.twoHanded=false;d.moveset=boxing;d.damage=4;d.speed=1;d.reach=.9f;d.weight=1.5f;d.durability=90;d.value=70;d.arcane=.2f;
                    d.sweepStart=0;d.sweepEnd=.2f;break;
                case "Orb":
                    Weapon(d,dagger);d.id="dungeon.conduit.orb";d.displayName="Crystal Orb";d.conduit=ConduitKind.Orb;d.handRule=HandRule.Versatile;
                    d.description="A Magic Conduit: a clear crystal sphere on a brass cup, held up in one hand or framed by both. Control; Fireball travels slowly and further. Magic Conductivity 95% in one hand, 115% in both.";
                    d.weapon=WeaponClass.None;d.twoHanded=false;d.moveset=boxing;d.damage=4;d.speed=1;d.reach=.9f;d.weight=1.2f;d.durability=90;d.value=75;d.arcane=.2f;
                    d.sweepStart=.05f;d.sweepEnd=.24f;break;
                case "Greatstaff":
                    Weapon(d,staff);d.id="dungeon.conduit.greatstaff";d.displayName="Ironbound Greatstaff";d.conduit=ConduitKind.Greatstaff;d.handRule=HandRule.TwoHanded;
                    d.description="A Magic Conduit: a tall iron-banded staff crowned with crystal, too heavy for one hand. Heavy dedicated casting; Fireball becomes a wide, slow blast. Magic Conductivity 145% in both hands.";
                    d.weapon=WeaponClass.Polearm;d.twoHanded=true;d.moveset=Load("MovesStaffTwo");d.damage=18;d.speed=.85f;d.reach=2.2f;d.weight=5;d.durability=180;d.value=110;d.arcane=.25f;
                    d.clash=1;d.sweepStart=staff.sweepStart*1.25f;d.sweepEnd=staff.sweepEnd*1.25f;break;
                case "Chime":
                    OffHand(d);d.id="dungeon.conduit.chime";d.displayName="Temple Chime";d.conduit=ConduitKind.Chime;
                    d.description="A Magic Conduit: a brass hand bell rung to carry a prayer. Divine specialization; Fireball rings out as a short burst around the bearer. Magic Conductivity 100% in one hand.";
                    d.weight=.6f;d.value=55;d.divine=.2f;d.sweepStart=.05f;d.sweepEnd=.17f;break;
                case "Talisman":
                    OffHand(d);d.id="dungeon.conduit.talisman";d.displayName="Carved Talisman";d.conduit=ConduitKind.Talisman;
                    d.description="A Magic Conduit: a carved stone disc on a cord, an ember bead at its heart. Fireball leaves it as a quick spark. Magic Conductivity 90% in one hand.";
                    d.weight=.3f;d.value=45;d.divine=.2f;d.sweepStart=.05f;d.sweepEnd=.16f;break;
                case "Relic":
                    OffHand(d);d.id="dungeon.conduit.relic";d.displayName="Saint's Relic";d.conduit=ConduitKind.Relic;
                    d.description="A Magic Conduit: a small brass reliquary with a crystal window. Divine rites such as the resurrection pass through it. Magic Conductivity 105% in one hand.";
                    d.weight=.8f;d.value=80;d.divine=.2f;d.sweepStart=.05f;d.sweepEnd=.17f;break;
                case "Gauntlet":
                    Weapon(d,dagger);d.id="dungeon.conduit.gauntlet";d.displayName="Runic Gauntlet";d.conduit=ConduitKind.RunicGauntlet;d.handRule=HandRule.OneHanded;
                    d.description="A Magic Conduit: an iron gauntlet with glowing runes across the knuckles. Close-range impact; it strikes as a fist, and Fireball bursts from the punch. Magic Conductivity 85% in one hand.";
                    d.weapon=WeaponClass.None;d.twoHanded=false;d.moveset=boxing;d.damage=9;d.speed=1;d.reach=1;d.weight=2;d.durability=200;d.value=85;d.arcane=.15f;
                    d.gripOffset=Vector3.zero;d.gripEuler=Vector3.zero;d.gripRoll=0;d.sweepStart=0;d.sweepEnd=.1f;break;
                case "StormSpear":
                    EditorUtility.CopySerialized(spear,d);d.name="Conduit"+key;
                    d.equippedModel=model;d.handRule=HandRule.Auto;d.profilesAuthored=false;d.oneHand=new GripProfile();d.twoHand=new GripProfile();d.stow=StowPoint.Auto;
                    d.id="dungeon.conduit.stormspear";d.displayName="Stormglass Spear";d.conduit=ConduitKind.EnchantedSpear;
                    d.description="An enchanted spear and a Magic Conduit: crystal bands below the head carry magic along the haft. Magical reach; Fireball flies further and faster from its point. Magic Conductivity 80% in one hand, 90% in both.";
                    d.arcane=.15f;d.divine=0;d.value=140;d.starterCost=-1;d.outfit="";break;
            }
            // Magic scaling grade of a dedicated conduit, as the apprentice staff has it.
            if(d.category==ItemKind.Weapon){if(d.arcane>0)d.intScale=staff.intScale;if(d.divine>0)d.faithScale=staff.intScale;}
            d.icon=Icon(Conduits+"Conduit"+key+"Icon.asset",model);
            d.worldPrefab=Pickup(Conduits+"Conduit"+key+"Pickup.prefab",model,d);
            EditorUtility.SetDirty(d);
            made.Add(d.displayName);
        }
        // A single dagger (section 7: daggers are one-handed; the pair stays as it is).
        {
            var d=Asset<ItemDefinition>(Dir+"Dirk.asset");
            Weapon(d,dagger);
            d.id="dungeon.Dirk";d.displayName="Iron Dirk";d.handRule=HandRule.Auto;d.profilesAuthored=false;d.oneHand=new GripProfile();d.twoHand=new GripProfile();d.stow=StowPoint.Auto;
            d.description="A single long dagger for one hand, leaving the other free for a shield, a light or a Magic Conduit. Quick, cheap strikes with little reach or posture damage.";
            d.scaled=false;d.weapon=WeaponClass.Dagger;d.twoHanded=false;d.conduit=ConduitKind.None;d.arcane=d.divine=0;d.moveset=Load("MovesDaggerOne");d.equippedModel=dagger.equippedModel;
            d.damage=10;d.speed=1.3f;d.reach=1.1f;d.weight=.8f;d.durability=110;d.value=50;d.clash=.55f;d.sweepStart=dagger.sweepStart;d.sweepEnd=dagger.sweepEnd;
            d.icon=Icon(Dir+"DirkIcon.asset",d.equippedModel);
            d.worldPrefab=Pickup(Dir+"DirkPickup.prefab",d.equippedModel,d);
            EditorUtility.SetDirty(d);
            made.Add(d.displayName);
        }
        Debug.Log($"GRIPARMS items {made.Count}: {string.Join(", ",made)}");
    }
    static void BuildTuning()
    {
        var t=AssetDatabase.LoadAssetAtPath<GripTuning>("Assets/Resources/GripTuning.asset");
        if(!t){t=ScriptableObject.CreateInstance<GripTuning>();AssetDatabase.CreateAsset(t,"Assets/Resources/GripTuning.asset");}
        EditorUtility.SetDirty(t);
    }
    public static void Build()
    {
        AssetDatabase.Refresh();
        BuildTuning();
        BuildMovesets();
        AssetDatabase.SaveAssets();
        BuildItems();
        AssetDatabase.SaveAssets();
        Debug.Log("GRIPARMS built");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
