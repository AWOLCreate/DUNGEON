using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Section 14: the item Inspector. Base data as before, then the two grips side by side (serialized properties, so undo
// and prefab overrides work), the final derived numbers for this character, the Magic Conduit and how Fireball comes out
// of it, and the validator's findings. "Write derived profiles" turns the derived (unmigrated) profiles into data.
[CustomEditor(typeof(ItemDefinition)),CanEditMultipleObjects]
public sealed class ItemDefinitionEditor : Editor
{
    static readonly string[] gripFields={"handRule","profilesAuthored","oneHand","twoHand","conduit"};
    bool showBase=true;
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var item=(ItemDefinition)target;
        showBase=EditorGUILayout.Foldout(showBase,"Item data",true);
        if(showBase)DrawPropertiesExcluding(serializedObject,gripFields.Append("m_Script").ToArray());
        bool hand=item.category==ItemKind.Weapon || item.slot==GearSlot.MainHand || item.slot==GearSlot.OffHand;
        if(hand)Grips_(item);
        serializedObject.ApplyModifiedProperties();
        var found=EquipmentValidator.Validate(item);
        if(found.Count>0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Validation",EditorStyles.boldLabel);
            foreach(var f in found)EditorGUILayout.HelpBox(f.text,f.error?MessageType.Error:MessageType.Warning);
        }
    }
    void Grips_(ItemDefinition item)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Grips and Magic Conduit (sections 7-14)",EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("handRule"),new GUIContent("Hand rule",$"Auto derives: {Grips.Derived(item)}"));
        EditorGUILayout.LabelField("Effective rule",Grips.Rule(item)+(item.handRule==HandRule.Auto?" (derived)":" (explicit)"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("conduit"),new GUIContent("Magic Conduit"));
        EditorGUILayout.LabelField("Effective conduit",$"{Grips.Conduit(item)}  affinity {Grips.Affinity(item)}{(item.profilesAuthored?"":" (derived)")}");
        EditorGUILayout.PropertyField(serializedObject.FindProperty("profilesAuthored"));
        if(!item.profilesAuthored)EditorGUILayout.HelpBox("Profiles are derived from the family and the design tables until written. The fields below are ignored until then.",MessageType.Info);
        using(new EditorGUILayout.HorizontalScope())
        {
            Column(item,false,serializedObject.FindProperty("oneHand"));
            Column(item,true,serializedObject.FindProperty("twoHand"));
        }
        if(GUILayout.Button("Write derived profiles into this item"))
        {
            foreach(var t in targets)
            {
                var i=(ItemDefinition)t;
                Undo.RecordObject(i,"Write grip profiles");
                EquipmentMigration.Write(i);
                EditorUtility.SetDirty(i);
            }
            serializedObject.Update();
        }
    }
    // The rows one grip column shows (label, value): drawn by the Inspector and read by EquipFiveCheck as its capture.
    public static List<(string label,string value)> Rows(ItemDefinition item,bool two)
    {
        var r=new List<(string,string)>();
        var h=EquipmentStats.For(item,two);
        if(!h.supported){r.Add(("Grip","Not supported"));return r;}
        var pw=EquipmentStats.ForCharacter(h);
        r.Add(("Damage",pw.Total.ToString("0.0")));
        r.Add((" ",$"{pw.baseDamage:0} x{pw.grip:0.00} + attr {pw.Attributes:0.0}"));
        r.Add(("Grades",$"STR {WeaponScaling.Letter(h.str)} DEX {WeaponScaling.Letter(h.dex)} INT {WeaponScaling.Letter(h.intel)} FTH {WeaponScaling.Letter(h.faith)}"));
        r.Add(("Speed / recovery",$"x{h.speed:0.00} / x{h.recovery:0.00}"));
        r.Add(("Stamina / posture",$"x{h.stamina:0.00} / x{h.posture:0.00}"));
        r.Add(("Guard / parry",$"x{h.guard:0.00} / x{h.parry:0.00}"));
        r.Add(("Charge / poise",$"x{h.charge:0.00} / +{h.hyperarmor:0.00}"));
        r.Add(("Reach",$"{h.reach:0.00} m"));
        r.Add(("Moveset",h.moveset?h.moveset.name:"-"));
        r.Add(("Hold",string.IsNullOrEmpty(h.animation)?"-":h.animation+(WeaponHold.Grips.ContainsKey(h.animation)?" (authored path)":" (clip only)")));
        // Hand targets: where the hands go on this grip (the authored hold's hand path, or the moveset's stance clip), the
        // sweep span along the model, and where the item is put away.
        var hold=!string.IsNullOrEmpty(h.animation) && WeaponHold.Grips.ContainsKey(h.animation)?"authored hand path":h.moveset && !string.IsNullOrEmpty(h.moveset.stance)?"stance "+h.moveset.stance:"socket";
        r.Add(("Hand targets",$"{(two?"both hands":"main hand")}: {hold}; sweep {item.sweepStart:0.00}-{item.sweepEnd:0.00} m; stow {item.stow}"));
        if(h.foldDamage!=1 || h.foldSpeed!=1 || h.foldStamina!=1)r.Add(("Moveset fold",$"dmg x{h.foldDamage:0.00} spd x{h.foldSpeed:0.00} sta x{h.foldStamina:0.00}"));
        if(Grips.IsConduit(item))
        {
            r.Add(("Conductivity",$"arcane {Grips.Conductivity(item,two,AbilityCategory.Arcane):P0}  divine {Grips.Conductivity(item,two,AbilityCategory.Divine):P0}"));
            var t=EquipmentCasting.Traits(item,two);
            r.Add(("Casting traits",$"mana x{t.mana:0.00} cast x{t.cast:0.00} channel x{t.channel:0.00} heal x{t.heal:0.00} duration x{t.duration:0.00}"));
            var fb=AbilityLibrary.Get("fireball");
            r.Add(("Fireball",SpellConduits.Deliver(fb,item,two).ToString()));
        }
        return r;
    }
    static void Column(ItemDefinition item,bool two,SerializedProperty prop)
    {
        using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox,GUILayout.MinWidth(200)))
        {
            EditorGUILayout.LabelField(two?"Two hands":"One hand",EditorStyles.boldLabel);
            foreach(var (label,value) in Rows(item,two))
                EditorGUILayout.LabelField(label,value,label==" " || label=="Moveset fold"?EditorStyles.miniLabel:label=="Fireball" || label=="Hand targets" || label=="Casting traits"?EditorStyles.wordWrappedMiniLabel:EditorStyles.label);
            if(item.profilesAuthored)EditorGUILayout.PropertyField(prop,new GUIContent("Profile data"),true);
        }
    }
}

// Editor-side validation of item data (section 14): impossible grips, invalid modifiers, missing clips and references,
// missing anchors, incompatible spells and duplicate ids.
public static class EquipmentValidator
{
    public readonly struct Finding
    {
        public readonly bool error;public readonly string text;
        public Finding(bool e,string t){error=e;text=t;}
        public override string ToString()=>(error?"ERROR ":"warn ")+text;
    }
    public static IEnumerable<ItemDefinition> AllItems()=>AssetDatabase.FindAssets("t:ItemDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(i=>i);
    public static bool Handheld(ItemDefinition i)=>i && (i.category==ItemKind.Weapon && i.slot==GearSlot.MainHand || i.slot==GearSlot.OffHand);
    static bool Bad(float v,float lo=.05f,float hi=5)=>!float.IsFinite(v) || v<lo || v>hi;
    public static List<Finding> Validate(ItemDefinition item,ICollection<string> duplicates=null)
    {
        var f=new List<Finding>();
        void E(string t)=>f.Add(new Finding(true,$"{item.name}: {t}"));
        void W(string t)=>f.Add(new Finding(false,$"{item.name}: {t}"));
        if(!item)return f;
        if(string.IsNullOrEmpty(item.id))E("no id");
        if(duplicates!=null && duplicates.Contains(item.id))E($"duplicate id {item.id}");
        if(!Handheld(item))
        {
            if(item.conduit!=ConduitKind.None)E("a Magic Conduit must be held: it is not a hand item");
            if(item.handRule!=HandRule.Auto)W("hand rule on an item that is not held");
            return f;
        }
        var rule=Grips.Rule(item);
        if(item.twoHanded && rule!=HandRule.TwoHanded)W($"saved as two-handed but its rule is {rule}");
        if(item.paired && rule!=HandRule.TwoHanded)E("a pair fills both hands: rule must be TwoHanded");
        if(item.slot==GearSlot.OffHand && rule!=HandRule.OneHanded && item.category!=ItemKind.Weapon)W($"off-hand piece with rule {rule}: only weapons can be taken in both hands today");
        if(item.profilesAuthored)
        {
            if(rule==HandRule.TwoHanded && item.oneHand!=null && item.oneHand.supported)E("impossible grip: two-handed only, yet the one-handed profile is supported");
            if(rule==HandRule.OneHanded && item.twoHand!=null && item.twoHand.supported)E("impossible grip: one-handed only, yet the two-handed profile is supported");
            if(rule==HandRule.Versatile && (item.oneHand==null || !item.oneHand.supported || item.twoHand==null || !item.twoHand.supported))E("versatile, yet a grip is unsupported");
        }
        bool conduit=Grips.IsConduit(item);
        foreach(bool two in new[]{false,true})
        {
            var p=Grips.Profile(item,two);
            if(!p.supported)continue;
            string g=two?"two-handed":"one-handed";
            var mods=new (string n,float v)[]{("damage",p.damage),("attack speed",p.attackSpeed),("stamina",p.stamina),("posture",p.posture),("guard",p.guard),
                ("knockback",p.knockback),("critical",p.critical),("execution",p.execution),("charge",p.charge),("recovery",p.recovery),("reach",p.reach),("parry",p.parry),("movement",p.movement)};
            foreach(var (n,v) in mods)if(Bad(v))E($"{g} {n} modifier {v} is invalid");
            if(!float.IsFinite(p.hyperarmor) || p.hyperarmor<0)E($"{g} hyperarmor {p.hyperarmor} is invalid");
            if(item.category==ItemKind.Weapon)
            {
                var h=EquipmentStats.For(item,two);
                if(!h.moveset)E($"{g}: no moveset");
                else if(!h.moveset.Valid)E($"{g}: moveset {h.moveset.name} has missing clips or broken timing");
                if(p.moveset && !p.moveset.Valid)E($"{g}: grip moveset {p.moveset.name} is invalid (missing clips)");
                if(two && rule==HandRule.Versatile && (!p.moveset || p.moveset==item.moveset))W("two-handed grip keeps the one-handed combo set (no distinct moves)");
                if(two && !string.IsNullOrEmpty(h.animation) && !WeaponHold.Grips.ContainsKey(h.animation))W($"two-handed: no authored hold for {h.animation}; the off hand is not placed on the haft");
                if(two && h.reach>0 && item.sweepEnd>0 && Mathf.Abs(h.reach-item.reach)>.5f)W($"two-handed reach {h.reach:0.00} m differs from the sweep ({item.reach:0.00} m)");
            }
            if(conduit)
            {
                if(p.conductivity<0 || p.conductivity>2 || !float.IsFinite(p.conductivity))E($"{g} conductivity {p.conductivity} is invalid");
                if(p.conductivity<=0)W($"{g}: a Magic Conduit with no conductivity in this grip");
            }
            else if(p.conductivity>0)E($"{g} conductivity {p.conductivity} on an item that is not a Magic Conduit");
            if(p.manifestations!=null)
                foreach(var o in p.manifestations)
                {
                    if(o==null)continue;
                    if(!conduit)E($"{g}: manifestation override on an item that is not a Magic Conduit");
                    if(!string.IsNullOrEmpty(o.spell))
                    {
                        var a=AbilityLibrary.Get(o.spell);
                        if(a==null)E($"{g}: manifestation override names an unknown spell '{o.spell}'");
                        else if(a.category==AbilityCategory.Martial)E($"{g}: manifestation override on {o.spell}, which is not a spell");
                        else if(!SpellConduits.Accepts(a,item))E($"{g}: overrides {o.spell}, which this conduit cannot cast");
                    }
                    if(Bad(o.radius) || Bad(o.speed) || Bad(o.range,.05f,5) || o.linger<0)E($"{g}: manifestation scales out of range");
                }
        }
        // Anchors: what the hands and the sweep need.
        if(!item.equippedModel)E("no equipped model");
        if(item.category==ItemKind.Weapon)
        {
            if(!item.moveset)E("no moveset");
            if(item.sweepEnd<=item.sweepStart)E("sweep end is not past its start");
            if(!item.icon)W("no icon");
        }
        if(conduit && item.equippedModel && item.equippedModel.GetComponentsInChildren<Renderer>(true).Length==0)E("conduit model has nothing to cast from");
        return f;
    }
    public static List<Finding> ValidateAll(out int items)
    {
        var all=AllItems().ToList();items=all.Count;
        var dup=all.Where(i=>!string.IsNullOrEmpty(i.id)).GroupBy(i=>i.id).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
        var f=new List<Finding>();
        foreach(var i in all)f.AddRange(Validate(i,dup));
        return f;
    }
    [MenuItem("Dungeon/Equipment/Validate all items")]
    static void Menu()
    {
        var f=ValidateAll(out int n);
        foreach(var x in f)if(x.error)Debug.LogError(x);else Debug.LogWarning(x);
        Debug.Log($"Equipment validation: {n} items, {f.Count(x=>x.error)} errors, {f.Count(x=>!x.error)} warnings");
    }
}

// Section 9 migration: turns the derived profiles into authored data, item by item. Behaviour does not change: the same
// numbers that were derived are written. Run from the Inspector button or the menu; batch: EquipmentMigration.Run.
public static class EquipmentMigration
{
    public static void Write(ItemDefinition i)
    {
        if(!EquipmentValidator.Handheld(i))return;
        var rule=Grips.Rule(i);
        var kind=Grips.Conduit(i);
        var one=Grips.Profile(i,false).Clone();var two=Grips.Profile(i,true).Clone();
        i.handRule=rule;i.conduit=kind;i.oneHand=one;i.twoHand=two;i.profilesAuthored=true;i.stow=Stows.Point(i);
    }
    // Held conduits no longer add a flat bonus (section 13): their text says what they now do, with the item's own numbers.
    static readonly (string id,string text)[] Texts={
        ("dungeon.Staff","An oak staff holding a blue stone, an apprentice's Magic Conduit: arcane spells draw on it at {0} Magic Conductivity in one hand and {1} braced in both, where Fireball becomes a wider, slower blast. It strikes like a light sword."),
        ("dungeon.Symbol","A brass sunburst carried in the off hand: a Sacred Seal, the Magic Conduit of divine spells, at {0} Magic Conductivity. Fireball leaves it as a quick spark. It steadies a guard a little."),
        ("dungeon.Mace","A flanged mace, blessed: a Magic Conduit like an enchanted blade, {0} Magic Conductivity in one hand and {1} in both; Fireball leaves it as a fiery arc. Slower than a sword and harder to turn aside."),
        ("dungeon.armory.apprenticestaff","A basic arcane Magic Conduit: {0} Magic Conductivity in one hand, {1} in both hands. It strikes harder with Intelligence."),
        ("dungeon.armory.pilgrimscepter","A basic divine Magic Conduit: {0} Magic Conductivity in one hand, {1} in both hands; Fireball lingers where it lands. It strikes harder with Faith.")};
    public static int FixTexts()
    {
        int n=0;
        foreach(var i in EquipmentValidator.AllItems())
            foreach(var (id,text) in Texts)
            {
                if(i.id!=id)continue;
                var school=i.divine>i.arcane?AbilityCategory.Divine:AbilityCategory.Arcane;
                string one=Mathf.RoundToInt(Grips.Conductivity(i,false,school)*100)+"%",two=Mathf.RoundToInt(Grips.Conductivity(i,true,school)*100)+"%";
                var want=string.Format(text,one,two);
                if(i.description!=want){i.description=want;EditorUtility.SetDirty(i);n++;}
            }
        return n;
    }
    [MenuItem("Dungeon/Equipment/Write derived grip profiles into every item")]
    public static void Run()
    {
        int n=0;
        foreach(var i in EquipmentValidator.AllItems())
        {
            if(i.profilesAuthored || !EquipmentValidator.Handheld(i))continue;
            Write(i);EditorUtility.SetDirty(i);n++;
        }
        int texts=FixTexts();
        AssetDatabase.SaveAssets();
        Debug.Log($"EquipmentMigration wrote profiles into {n} items, rewrote {texts} conduit descriptions");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
