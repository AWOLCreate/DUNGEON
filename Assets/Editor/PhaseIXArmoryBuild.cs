using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase IX M9: turns Armory.fbx (Art/PhaseIX/armory.py) into the six weapon families: item definitions, held models,
// pickups, icons and a moveset for each, in Resources/Loadout. Run: PhaseIXArmoryBuild.Build
// The movesets are shaped from the sword's authored strikes: each family chooses which of them it has, in what order,
// how long they take, how far they reach and what they cost. No family is the sword with other numbers.
public static class PhaseIXArmoryBuild
{
    const string Dir="Assets/Resources/Loadout/";
    public static readonly string[] Keys={"Greatsword","Spear","Warhammer","Dagger","Battleaxe","Longbow"};
    static T Asset<T>(string key) where T:ScriptableObject
    {
        var a=AssetDatabase.LoadAssetAtPath<T>(Dir+key+".asset");
        if(!a){a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,Dir+key+".asset");}
        return a;
    }
    static Material Paint(Material source)
    {
        string name=source.name.Split('.')[0];
        string path=Dir+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        var hex=new Dictionary<string,string>{{"ArmIron","4a4d55"},{"ArmYew","8a6a3c"}};
        if(m && !hex.ContainsKey(name))return m;
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        if(hex.TryGetValue(name,out var h) && ColorUtility.TryParseHtmlString("#"+h,out var tint))m.color=tint;
        m.SetFloat("_Metallic",name=="ArmIron"?.7f:0);m.SetFloat("_Smoothness",name=="ArmIron"?.4f:.2f);
        EditorUtility.SetDirty(m);
        return m;
    }
    static Texture2D Icon(string key,GameObject model)
    {
        var show=Object.Instantiate(model,new Vector3(500,500,500),Quaternion.Euler(0,205,-28));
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
        Debug.Log($"IX armory icon {key} covers {drawn*100/px.Length}%");
        Object.DestroyImmediate(show);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(sun.gameObject);
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+key+"Icon.asset");
        if(old){EditorUtility.CopySerialized(tex,old);return old;}
        AssetDatabase.CreateAsset(tex,Dir+key+"Icon.asset");
        return tex;
    }

    // --- Movesets ----------------------------------------------------------------------------------------------
    static AttackDefinition Copy(AttackDefinition a)=>JsonUtility.FromJson<AttackDefinition>(JsonUtility.ToJson(a));
    static AttackDefinition As(AttackDefinition a,AttackContext context,AttackDirection direction,bool heavy,float damage)
    {
        var c=Copy(a);c.context=context;c.direction=direction;c.heavy=heavy;c.damageScale=damage;
        // A strike borrowed from a run no longer needs the run.
        if(context!=AttackContext.Sprint){c.minSpeed=c.referenceSpeed=c.healthMomentum=c.postureMomentum=0;}
        return c;
    }
    static IEnumerable<AttackDefinition> All(CombatMoveset m)
    {
        foreach(var a in m.combo)yield return a;
        yield return m.heavy;
        if(m.rushLight!=null && m.rushLight.Valid)yield return m.rushLight;
        if(m.rushHeavy!=null && m.rushHeavy.Valid)yield return m.rushHeavy;
        if(m.moves!=null)foreach(var a in m.moves)if(a!=null)yield return a;
    }
    static float Posture(AttackDefinition a)=>a.postureScale>0?a.postureScale:1;
    // Each family's own swing sounds (Art/PhaseVIII/arms_audio.py): one for its quick blows, one for its heavy ones.
    public static void Cue(CombatMoveset m,string family)
    {
        var light=new Dictionary<string,string>{{"Greatsword","GreatswordSwing"},{"Spear","SpearThrust"},{"Warhammer","MaulSwing"},{"Dagger","DaggerSlash"},{"Battleaxe","AxeSwing"}};
        var heavy=new Dictionary<string,string>{{"Greatsword","GreatswordHeavy"},{"Spear","SpearLunge"},{"Warhammer","MaulHeavy"},{"Dagger","DaggerHeavy"},{"Battleaxe","AxeHeavy"}};
        if(!light.ContainsKey(family))return;
        foreach(var a in All(m))a.swingCue=a==m.heavy || a.charge?heavy[family]:light[family];
        EditorUtility.SetDirty(m);
    }
    static CombatMoveset Moves(string family,CombatMoveset sword,CombatMoveset boxing)
    {
        var m=Asset<CombatMoveset>("Moves"+family);
        EditorUtility.CopySerialized(sword,m);
        m.name="Moves"+family;
        // Work on copies: CopySerialized already made them this asset's own.
        AttackDefinition S(string clip)=>All(sword).First(a=>a.clip==clip);
        AttackDefinition B(string clip)=>All(boxing).First(a=>a.clip==clip);
        var moves=m.moves.ToList();
        void Drop(Func<AttackDefinition,bool> which)=>moves.RemoveAll(a=>which(a));
        void Each(Action<AttackDefinition> change){m.moves=moves.ToArray();foreach(var a in All(m))change(a);}
        switch(family)
        {
            case "Greatsword":
                // Weight and sweep: the sword's own cuts, slower, wider, dearer, and far harder to stop.
                m.combo=new[]{As(S("Sweep"),AttackContext.Standing,AttackDirection.None,false,1),As(S("ReturnCut"),AttackContext.Standing,AttackDirection.None,false,1.1f),
                    As(S("Sweep"),AttackContext.Standing,AttackDirection.None,false,1.45f)};
                m.combo[2].duration*=1.15f;
                m.heavy.charge=true;m.heavy.damageScale=2;
                Each(a=>{a.range=2.1f;a.radius=.09f;a.stamina*=1.45f;a.postureScale=Posture(a)*1.3f;a.movement*=.7f;a.rotation*=.8f;a.knockback*=1.4f;a.stagger*=1.25f;});
                m.mitigation=.7f;m.guardArc=125;m.parryWindow=.14f;
                break;
            case "Spear":
                // Reach and spacing: the combination is three thrusts, the heavy a charged lunge; cuts are few and weak.
                m.combo=new[]{As(S("Stab"),AttackContext.Standing,AttackDirection.None,false,1),As(S("LungeThrust"),AttackContext.Standing,AttackDirection.None,false,1.1f),
                    As(S("Stab"),AttackContext.Standing,AttackDirection.None,false,1.3f)};
                m.combo[2].duration*=1.15f;
                m.heavy=As(S("Lunge"),AttackContext.Standing,AttackDirection.None,true,1.9f);m.heavy.charge=true;m.heavy.movement=.25f;
                Drop(a=>a.context==AttackContext.Standing && (a.direction==AttackDirection.High || a.direction==AttackDirection.Low));
                moves.Add(As(S("Stab"),AttackContext.Standing,AttackDirection.High,false,1.05f));
                moves.Add(As(S("Stab"),AttackContext.Standing,AttackDirection.Low,false,.95f));
                Each(a=>
                {
                    bool thrust=a.clip=="Stab" || a.clip=="LungeThrust" || a.clip=="Lunge";
                    a.range=thrust?2.7f:2.3f;a.radius=.06f;
                    if(thrust)a.postureScale=Posture(a)*.8f;else a.damageScale*=.8f;
                });
                m.mitigation=.5f;m.guardArc=100;
                break;
            case "Warhammer":
                // Posture and commitment: two blows, a long way apart, and a charged one. It cannot parry and has no thrust.
                m.combo=new[]{As(S("Chop"),AttackContext.Standing,AttackDirection.None,false,1),As(S("Sweep"),AttackContext.Standing,AttackDirection.None,false,1.2f)};
                m.heavy.charge=true;m.heavy.damageScale=1.9f;
                Drop(a=>a.direction==AttackDirection.Thrust);
                Each(a=>{a.range=1.8f;a.radius=.1f;a.duration*=1.1f;a.stamina*=1.6f;a.postureScale=Posture(a)*1.9f;a.movement*=.5f;a.knockback*=1.8f;a.stagger*=1.5f;
                    a.chain=new Vector2(.86f,.95f);a.buffer=new Vector2(a.buffer.x,Mathf.Min(a.buffer.y,.95f));});
                if(m.rushHeavy!=null && m.rushHeavy.Valid){var r=m.rushHeavy;if(r.minSpeed<=0){r.minSpeed=3.5f;r.referenceSpeed=6.5f;}r.postureMomentum=Mathf.Max(r.postureMomentum,.6f);r.healthMomentum=Mathf.Max(r.healthMomentum,.3f);}
                m.allowParry=false;m.mitigation=.62f;m.guardArc=110;
                break;
            case "Dagger":
                // Speed: five strikes, right and left hand by turns, each its own; a thin guard.
                var l1=As(B("Jab"),AttackContext.Standing,AttackDirection.None,false,.85f);var l2=As(B("Hook"),AttackContext.Standing,AttackDirection.None,false,1);
                m.combo=new[]{As(S("Cut"),AttackContext.Standing,AttackDirection.None,false,.9f),l1,As(S("ReturnCut"),AttackContext.Standing,AttackDirection.None,false,.95f),l2,
                    As(S("Stab"),AttackContext.Standing,AttackDirection.None,false,1.1f)};
                m.heavy.charge=false;m.heavy.damageScale=1.5f;
                Each(a=>
                {
                    bool left=a.source==StrikeSource.LeftHand;
                    a.range=left?1.1f:1.15f;if(!left)a.radius=.06f;
                    a.duration*=.8f;a.stamina*=.6f;a.postureScale=Posture(a)*.6f;a.movement=Mathf.Min(1,a.movement*1.35f);a.knockback*=.6f;
                    if(a.context==AttackContext.PerfectDodge)a.damageScale*=1.35f;
                    if(a.context==AttackContext.Evasive)a.damageScale*=1.15f;
                });
                m.mitigation=.3f;m.guardArc=80;
                break;
            case "Battleaxe":
                // Committed cuts: two sweeps into an overhead, a charged cleave; more hurt than the greatsword, less guard.
                m.combo=new[]{As(S("SlashR"),AttackContext.Standing,AttackDirection.None,false,1.05f),As(S("SlashL"),AttackContext.Standing,AttackDirection.None,false,1.1f),
                    As(S("Chop"),AttackContext.Standing,AttackDirection.None,false,1.4f)};
                m.heavy.charge=true;m.heavy.damageScale=2.05f;
                Drop(a=>a.direction==AttackDirection.Thrust);
                Each(a=>{a.range=1.85f;a.radius=.095f;a.duration*=1.05f;a.stamina*=1.35f;a.postureScale=Posture(a)*1.35f;a.movement*=.65f;a.knockback*=1.5f;
                    a.chain=new Vector2(.82f,.93f);a.buffer=new Vector2(a.buffer.x,Mathf.Min(a.buffer.y,.93f));});
                if(m.rushLight!=null && m.rushLight.Valid)m.rushLight.healthMomentum=Mathf.Max(m.rushLight.healthMomentum,.35f);
                m.mitigation=.5f;m.guardArc=105;m.parryWindow=.15f;
                break;
            case "Mace":
                // Phase VIII item 50: the Pilgrim's Mace. Weight on the end of a short haft: three blows that land hard on
                // posture and balance and hold the body a moment longer; no thrust, a narrower parry.
                m.combo=new[]{As(S("Chop"),AttackContext.Standing,AttackDirection.None,false,1),As(S("SlashR"),AttackContext.Standing,AttackDirection.None,false,1.05f),
                    As(S("Chop"),AttackContext.Standing,AttackDirection.None,false,1.3f)};
                m.combo[2].duration*=1.12f;
                m.heavy.charge=true;m.heavy.damageScale=1.85f;
                Drop(a=>a.direction==AttackDirection.Thrust);
                Each(a=>{a.range=1.35f;a.radius=.1f;a.duration*=1.08f;a.stamina*=1.25f;a.postureScale=Posture(a)*1.5f;a.movement*=.75f;a.knockback*=1.5f;a.stagger*=1.4f;
                    a.hitStop=a.heavy || a.context==AttackContext.Sprint || a.context==AttackContext.Air?.08f:.05f;});
                m.mitigation=.5f;m.guardArc=105;m.parryWindow=.15f;
                break;
            case "Staff":
                // Phase VIII item 50: the Apprentice's Staff when it has to be a weapon. Long pokes and a sweep that keep
                // things off; little hurt, little posture, cheap, and a wide guard along the stave.
                m.combo=new[]{As(S("Stab"),AttackContext.Standing,AttackDirection.None,false,.9f),As(S("Sweep"),AttackContext.Standing,AttackDirection.None,false,1),
                    As(S("Stab"),AttackContext.Standing,AttackDirection.None,false,1.15f)};
                m.heavy=As(S("Sweep"),AttackContext.Standing,AttackDirection.None,true,1.6f);m.heavy.charge=false;
                Each(a=>{a.range=1.9f;a.radius=.055f;a.stamina*=.85f;a.postureScale=Posture(a)*.8f;a.knockback=Mathf.Max(a.knockback*1.3f,.4f);a.hitStop=.02f;});
                m.mitigation=.45f;m.guardArc=130;m.parryWindow=.16f;
                break;
            case "Longbow":
                // The stave is not swung; these only describe how it is held and how poorly it guards.
                m.allowParry=false;m.mitigation=.2f;m.guardArc=80;
                break;
        }
        m.moves=moves.ToArray();
        // Ids are the family's own, and unique within it; turns into other strikes follow the new names.
        var names=new Dictionary<AttackDefinition,string>();var used=new HashSet<string>();
        var old=new Dictionary<string,string>();
        string prefix=family.ToLowerInvariant()+".";
        foreach(var a in All(m))
        {
            string tail=a.id.Substring(a.id.IndexOf('.')+1),id=prefix+tail;
            for(int n=2;!used.Add(id);n++)id=prefix+tail+n;
            if(!old.ContainsKey(a.id))old[a.id]=id;
            names[a]=id;
        }
        foreach(var a in All(m))
        {
            if(a.morphs!=null)a.morphs=a.morphs.Where(old.ContainsKey).Select(x=>old[x]).ToArray();
            a.id=names[a];
        }
        Cue(m,family);
        m.Normalize();
        EditorUtility.SetDirty(m);
        if(!m.Valid || All(m).Any(a=>!a.Valid))throw new Exception("Moveset for "+family+" is not valid: "+string.Join(", ",All(m).Where(a=>!a.Valid).Select(a=>a.id)));
        return m;
    }

    // Phase VIII item 50: the Priest's mace and the Mage's staff stop borrowing the sword's moveset.
    public static void StartArms()
    {
        AssetDatabase.Refresh();
        var sword=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Wayfarer.asset");
        var boxing=AssetDatabase.LoadAssetAtPath<CombatMoveset>(Dir+"Boxing.asset");
        if(!sword || !sword.moveset || !boxing)throw new Exception("The sword or the boxing moveset is missing");
        foreach(string key in new[]{"Mace","Staff"})
        {
            var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+key+".asset");
            if(!d)throw new Exception(key+".asset missing");
            d.moveset=Moves(key,sword.moveset,boxing);
            EditorUtility.SetDirty(d);
            Debug.Log($"VIII start arms {key}: {All(d.moveset).Count()} strikes, combo {string.Join(" ",d.moveset.combo.Select(a=>a.clip))}, heavy {d.moveset.heavy.clip}");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("VIII start arms built");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    public static void Build()
    {
        AssetDatabase.Refresh();
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Armory.fbx");
        if(!kit)throw new Exception("Armory.fbx missing");
        var sword=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Wayfarer.asset");
        var boxing=AssetDatabase.LoadAssetAtPath<CombatMoveset>(Dir+"Boxing.asset");
        if(!sword || !sword.moveset || !boxing)throw new Exception("The sword or the boxing moveset is missing");
        var made=new List<string>();
        foreach(var mesh in kit.GetComponentsInChildren<MeshFilter>())
        {
            string key=mesh.name;
            if(key!="Arrow" && !Keys.Contains(key))continue;
            var model=new GameObject(key+"Model");
            model.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            model.AddComponent<MeshRenderer>().sharedMaterials=mesh.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
            var b=mesh.sharedMesh.bounds;
            Debug.Log($"IX armory {key} bounds {b.center} {b.size}");
            var held=PrefabUtility.SaveAsPrefabAsset(model,Dir+key+"Model.prefab");
            var d=Asset<ItemDefinition>(key);
            d.id="dungeon."+key;d.stackLimit=1;d.equippedModel=held;d.rarity="";
            d.gripOffset=key=="Longbow"?new Vector3(-.029f,.0235f,-.0105f):sword.gripOffset; /* the longbow's stave stands 6 cm off its model's own line */d.gripEuler=sword.gripEuler;d.gripRoll=key is "Battleaxe" or "Warhammer" or "Longbow"?270:sword.gripRoll; /* the bit and the hammer face lead; a bow's string is toward the archer */d.sound=sword.sound;d.impact=sword.impact;
            d.category=ItemKind.Weapon;d.slot=GearSlot.MainHand;d.twoHanded=true;d.paired=false;d.ammo="";d.inflictChance=0;
            d.defense=d.blockBonus=d.arcane=d.divine=0;d.bonusDamage=0;
            int sheaf=1;
            switch(key)
            {
                case "Greatsword":
                    d.displayName="Ashen Greatsword";d.description="A two-handed sword as tall as a shoulder. Slow, wide sweeps that are hard to turn aside and cost a great deal of breath. Its heavy blow can be held and charged.";
                    d.weapon=WeaponClass.Greatsword;d.damage=34;d.speed=.78f;d.reach=2.1f;d.clash=1.6f;d.weight=9;d.durability=240;d.value=120;d.sweepStart=.25f;d.sweepEnd=1.42f;break;
                case "Spear":
                    d.displayName="Warden's Spear";d.description="A long ash spear. Three thrusts and a charged lunge that reach well past a sword; its few cuts are weak and its guard is narrow. A wall in the way stops it like anything else.";
                    d.weapon=WeaponClass.Polearm;d.damage=19;d.speed=1;d.reach=2.7f;d.clash=.9f;d.weight=4.5f;d.durability=150;d.value=90;d.sweepStart=1.05f;d.sweepEnd=1.6f;break;
                case "Warhammer":
                    d.displayName="Gravel Maul";d.description="A long-hafted war hammer. Two slow blows and a charged one that break a creature's posture faster than anything else. It cannot parry, has no thrust, and leaves its bearer open after every swing.";
                    d.weapon=WeaponClass.Hammer;d.damage=26;d.speed=.7f;d.reach=1.8f;d.clash=1.9f;d.weight=10;d.durability=300;d.value=110;d.sweepStart=.85f;d.sweepEnd=1.1f;break;
                case "Dagger":
                    d.displayName="Twin Fangs";d.description="A pair of daggers, one in each hand. Five quick strikes, right and left by turns, cheap on breath and strong after a dodge. Short reach, little posture damage and a thin guard.";
                    d.weapon=WeaponClass.Dagger;d.paired=true;d.damage=11;d.speed=1.35f;d.reach=1.15f;d.clash=.55f;d.weight=1.6f;d.durability=110;d.value=95;d.sweepStart=.08f;d.sweepEnd=.36f;break;
                case "Battleaxe":
                    d.displayName="Bearded Axe";d.description="A long axe with one bearded blade. Two sweeps into an overhead cut, quicker than a greatsword, and one wound in three bleeds; but it is shorter, guards worse and has no thrust.";
                    d.weapon=WeaponClass.Axe;d.damage=28;d.speed=.84f;d.reach=1.85f;d.clash=1.45f;d.weight=7.5f;d.durability=220;d.value=115;d.sweepStart=.6f;d.sweepEnd=1.02f;
                    d.inflicts=StatusKind.Bleeding;d.inflictChance=.35f;break;
                case "Longbow":
                    d.displayName="Yew Longbow";d.description="A tall bow. Hold the attack to nock and draw, release to loose; a fuller draw flies faster and hits harder. Drawing slows you to less than half pace, a blow breaks the draw, and it is no use without arrows.";
                    d.weapon=WeaponClass.Bow;d.ammo="dungeon.Arrow";d.damage=24;d.speed=1;d.reach=1.2f;d.clash=.4f;d.weight=2.5f;d.durability=140;d.value=100;d.sweepStart=.1f;d.sweepEnd=.8f;break;
                case "Arrow":
                    d.displayName="Arrow";d.description="An ash arrow with a bodkin head, for a longbow. One that misses can often be picked up again; one that strikes home is spent.";
                    d.category=ItemKind.Material;d.slot=GearSlot.None;d.twoHanded=false;d.weapon=WeaponClass.None;d.stackLimit=30;d.damage=0;d.speed=1;d.reach=1.5f;d.clash=1;d.weight=.06f;d.durability=0;d.value=2;sheaf=6;break;
            }
            d.moveset=key=="Arrow"?null:Moves(key,sword.moveset,boxing);
            // The bow never swings; its sound is the loose.
            if(key=="Longbow")d.sound=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Resonance/Arms/BowLoose_0.wav");
            d.icon=Icon(key,held);
            var pick=new GameObject(key+"Pickup");
            var show=Object.Instantiate(model,pick.transform);show.name="Model";
            show.transform.localRotation=Quaternion.Euler(0,0,-90);
            var rb=show.GetComponent<Renderer>().bounds;
            show.transform.localPosition=-rb.center;
            var box=pick.AddComponent<BoxCollider>();box.size=Vector3.Max(rb.size,new Vector3(.08f,.05f,.08f));
            pick.AddComponent<Rigidbody>().mass=Mathf.Max(.5f,d.weight);
            pick.AddComponent<LootItem>().SetData(d.Create(sheaf));
            d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(pick,Dir+key+"Pickup.prefab");
            EditorUtility.SetDirty(d);
            Object.DestroyImmediate(pick);Object.DestroyImmediate(model);
            made.Add(d.displayName);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("IX armory built "+made.Count+": "+string.Join(", ",made));
        if(made.Count!=7)throw new Exception("Armory pieces missing");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
