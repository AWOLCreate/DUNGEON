using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X milestone 7 (section 25): the three mining tools from Art/PhaseX/Hollowdeep/tools.py, as held weapons with
// pickups and icons in Resources/World/Hollowdeep/Tools.   xw run PhaseXTools.Build
public static class PhaseXTools
{
    const string Dir="Assets/Resources/World/Hollowdeep/Tools/";
    static readonly Dictionary<string,(string hex,bool metal,bool glow)> Colours=new(){
        {"ToolAsh",("7a5634",false,false)},{"ToolWrap",("3a2618",false,false)},{"ToolIron",("5c6068",true,false)},{"ToolSteel",("9aa0aa",true,false)},
        {"ToolBrass",("c9953f",true,false)},{"ToolHollowsteel",("3c5a70",true,false)},{"ToolCore",("52c8ff",false,true)}};
    public static void Build()
    {
        int count=0,errors=0;
        void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
        try
        {
            var src=new[]{"Art/PhaseX/Hollowdeep/Tools/MiningTools.fbx","../Art/PhaseX/Hollowdeep/Tools/MiningTools.fbx"}.FirstOrDefault(File.Exists);
            if(src==null)throw new FileNotFoundException("MiningTools.fbx: run Art/PhaseX/Hollowdeep/tools.py");
            PhaseXProps.Folder("Assets/Resources/World/Hollowdeep","Tools");
            File.Copy(src,Dir+"MiningTools.fbx",true);
            AssetDatabase.ImportAsset(Dir+"MiningTools.fbx",ImportAssetOptions.ForceUpdate);
            var meshes=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"MiningTools.fbx").GetComponentsInChildren<MeshFilter>().ToDictionary(m=>m.name);
            var mace=AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Resources/Loadout/Mace.asset");
            Material Paint(Material source)
            {
                string name=source?source.name.Split('.')[0]:"ToolIron";
                var c=Colours.TryGetValue(name,out var v)?v:(hex:"ff00ff",metal:false,glow:false);
                ColorUtility.TryParseHtmlString("#"+c.hex,out var tint);
                var m=PhaseXProps.Paint(name,Dir,tint,c.glow);
                m.SetFloat("_Metallic",c.metal?.75f:0);m.SetFloat("_Smoothness",c.metal?.5f:c.glow?.7f:.15f);
                return m;
            }
            var made=new List<ItemDefinition>();
            foreach(var (key,tier,title,text,weight,value,durability,damage,speed,reach) in new[]{
                ("PickBasic",0,"Miner's Pickaxe","An iron pick on an ash haft. Breaks copper, iron, silver and azure crystal. It will do as a weapon, badly.",4f,24,160,13,.86f,1.3f),
                ("PickReinforced",1,"Reinforced Pickaxe","A steel pick with brass langets down the haft. Bites gold, deepstone, emberstone and resonant crystal, and works softer seams faster.",5.5f,70,260,16,.84f,1.4f),
                ("PickAdvanced",2,"Hollowsteel Rock Breaker","A hollowsteel hammer and spike around a crystal core. The only tool that breaks hollowsteel ore and ancient alloy. Loud.",7f,160,380,21,.8f,1.45f)})
            {
                var f=meshes[key];
                var model=new GameObject(key+"Model");
                model.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
                model.AddComponent<MeshRenderer>().sharedMaterials=f.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
                var held=PrefabUtility.SaveAsPrefabAsset(model,Dir+key+"Model.prefab");
                var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+key+".asset");
                if(!d){d=ScriptableObject.CreateInstance<ItemDefinition>();AssetDatabase.CreateAsset(d,Dir+key+".asset");}
                d.id=MiningTools.Ids[tier];d.displayName=title;d.description=text;d.rarity=tier==0?"Common":tier==1?"Uncommon":"Rare";
                d.category=ItemKind.Weapon;d.slot=GearSlot.MainHand;d.weapon=WeaponClass.Mace;d.moveset=mace.moveset;d.twoHanded=false;
                d.equippedModel=held;d.weight=weight;d.value=value;d.durability=durability;d.damage=damage;d.speed=speed;d.reach=reach;d.clash=1.1f;
                d.gripOffset=mace.gripOffset;d.gripEuler=mace.gripEuler;d.gripRoll=mace.gripRoll;d.sweepStart=.42f;d.sweepEnd=.78f;d.stackLimit=1;
                d.arcane=d.divine=d.defense=d.blockBonus=0;
                d.icon=PhaseXProps.Icon(held,key,Dir);
                var pick=new GameObject(key+"Pickup");
                var show=Object.Instantiate(model,pick.transform);show.name="Model";
                show.transform.localRotation=Quaternion.Euler(0,0,-90);
                var rb=show.GetComponent<Renderer>().bounds;
                show.transform.localPosition=-rb.center;
                var box=pick.AddComponent<BoxCollider>();box.size=rb.size;
                var body=pick.AddComponent<Rigidbody>();body.mass=weight;body.angularDamping=2;
                pick.AddComponent<LootItem>().SetData(d.Create());
                d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(pick,Dir+key+"Pickup.prefab");
                EditorUtility.SetDirty(d);
                Object.DestroyImmediate(pick);Object.DestroyImmediate(model);
                made.Add(d);
            }
            // Milestone 9: the drive cog that brings a dead machine back. The wall gear from the props kit, at hand size.
            var gear=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/World/Hollowdeep/Props/Gear.prefab");
            var cog=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"DriveCog.asset");
            if(!cog){cog=ScriptableObject.CreateInstance<ItemDefinition>();AssetDatabase.CreateAsset(cog,Dir+"DriveCog.asset");}
            cog.id=MiningTools.Cog;cog.displayName="Drive Cog";cog.category=ItemKind.Quest;cog.rarity="Uncommon";cog.weight=3;cog.value=20;cog.stackLimit=3;
            cog.description="A toothed bronze wheel from the old works. A dead engine missing one will turn again with it.";
            var cogPick=new GameObject("DriveCogPickup");
            var cogShow=Object.Instantiate(gear,cogPick.transform);cogShow.name="Model";cogShow.transform.localScale=Vector3.one*.16f;
            cogShow.transform.localRotation=Quaternion.Euler(90,0,0);
            var cb=cogShow.GetComponent<Renderer>().bounds;cogShow.transform.localPosition=-cb.center;
            var cbox=cogPick.AddComponent<BoxCollider>();cbox.size=Vector3.Max(cb.size,Vector3.one*.08f);
            var crb=cogPick.AddComponent<Rigidbody>();crb.mass=3;crb.angularDamping=2;
            cogPick.AddComponent<LootItem>().SetData(cog.Create());
            cog.icon=PhaseXProps.Icon(cogPick,"DriveCog",Dir);
            cog.worldPrefab=PrefabUtility.SaveAsPrefabAsset(cogPick,Dir+"DriveCogPickup.prefab");
            Object.DestroyImmediate(cogPick);
            EditorUtility.SetDirty(cog);
            AssetDatabase.SaveAssets();
            Ok(cog.worldPrefab && cog.icon && Resources.Load<ItemDefinition>("World/Hollowdeep/Tools/DriveCog")==cog,"the drive cog has a pickup and an icon");
            Ok(made.Count==3,"three mining tools built (basic, reinforced, advanced)");
            Ok(made.All(d=>d.equippedModel && d.worldPrefab && d.icon && d.weight>0 && d.durability>0 && d.moveset),"each has a held model, a pickup, an icon, weight, durability and a swing");
            Ok(made.Select((d,i)=>MiningTools.Tier(d)==i).All(x=>x),"tool tiers read back from the items");
            Ok(Enumerable.Range(0,3).All(i=>MiningTools.Item(i)==made[i]),"the game finds each tool by tier");
            Ok(File.Exists("Art/PhaseX/Hollowdeep/Tools/MiningTools.blend") || File.Exists("../Art/PhaseX/Hollowdeep/Tools/MiningTools.blend"),"the editable Blender source sits beside the export");
        }
        catch(System.Exception e){Debug.Log("X FAIL exception "+e);errors++;}
        Debug.Log($"X results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
}
