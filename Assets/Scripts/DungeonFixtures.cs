using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public sealed class FixtureTuning
{
    public static FixtureTuning Live=new();
    public bool enabled=true;
    // Chances, each rolled once per eligible room on the room's own stream.
    [Range(0,1)] public float treasuryGate=.8f, leverShare=.35f, plateShare=.25f, chest=.75f, chestLocked=.35f;
    [Range(0,1)] public float rune=.3f, blade=.2f, secret=.25f, shrine=.7f;
    [Range(0,1)] public float shrineRisk=.15f;
    [Range(0,1)] public float oil=.3f, water=.35f;
    // Chance that a chest holds one of the weapon families, and that a chest without a bow still holds a few arrows.
    [Range(0,1)] public float arms=.3f, arrows=.25f, armour=.15f;
}

// Phase IX: builds fixtures out of the dungeon's own stone and iron, and decides where a generated dungeon gets them.
// Placement is read from the plan's seed, so the same expedition always has the same fixtures; nothing here changes the layout.
public sealed class DungeonFixtures : MonoBehaviour
{
    public static DungeonFixtures Live {get;private set;}
    static readonly Dictionary<string,int> memory=new();
    static string expedition="";
    public readonly List<Component> Placed=new();
    KistaWorld world;
    int built;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Dungeon fixtures");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<DungeonFixtures>();
    }
    public static void Remember(Interactable thing)
    {
        if(thing && thing.id!="")memory[expedition+"/"+thing.id]=thing.State;
    }
    public static void Recall(Interactable thing)
    {
        if(memory.TryGetValue(expedition+"/"+thing.id,out int state))thing.Restore(state);
    }
    void Update()
    {
        var now=KistaWorld.Live;
        if(now!=world){world=now;built=0;Placed.Clear();}
        if(!world || world.plan==null || !FixtureTuning.Live.enabled)return;
        // Until fixture state travels between machines, a party's dungeon has none: every machine must see the same doors.
        if(DungeonParty.Host || DungeonParty.Guest)return;
        if(world.plan.expedition!=expedition){expedition=world.plan.expedition;memory.Clear();}
        var rooms=world.Rooms;
        for(;built<rooms.Length && built<world.plan.rooms.Count;built++)
            try{Furnish(world,rooms,built);}
            catch(System.Exception e){Debug.LogWarning($"IX fixtures skipped room {built}: {e.Message}");}
    }

    // ---- Placement -------------------------------------------------------------------------------------
    static bool Floor(Vector3 at,out Vector3 spot)=>HuntSpawner.Space(at,.55f,1.7f,out spot) && (spot-at).sqrMagnitude<3*3;
    // The weapon families are found, not bought: a chest may hold one, on a stream of its own so nothing else in the
    // room changes. A bow comes with arrows; other chests sometimes hold a few.
    public static readonly string[] Armory={"Greatsword","Spear","Warhammer","Dagger","Battleaxe","Longbow"};
    public static readonly string[] Wardrobe={"Hauberk","Robe","Vestment"};
    // Magic Conduits and the finer staffs and blades are found too, deeper down (sections 11-13): each entry opens from a
    // room depth (0 at the gate, 1 at the deepest), and a chest with no weapon may hold one of those open to it. The roll
    // runs on its own stream seeded from the chest's own rolls, so no existing roll or find changes.
    public static readonly (string path,float from)[] Arcana={
        ("Loadout/Conduits/ConduitWand",0),("Loadout/Conduits/ConduitTalisman",0),("Loadout/Conduits/ConduitChime",.1f),
        ("Loadout/Conduits/ConduitGrimoire",.25f),("Loadout/Conduits/ConduitOrb",.25f),("Loadout/Conduits/ConduitRelic",.3f),
        ("Loadout/Conduits/ConduitStaff",.3f),("Loadout/Conduits/ConduitEmberbrand",.35f),
        ("Loadout/Conduits/ConduitGauntlet",.5f),("Loadout/Conduits/ConduitStormSpear",.55f),("Loadout/Conduits/ConduitGreatstaff",.6f),
        ("Loadout/Conduits/ConduitArchmageStaff",.8f)};
    // Chance a weaponless chest holds one: rising with depth.
    public static float ArcanaChance(float depth)=>.06f+.14f*Mathf.Clamp01(depth);
    public static ItemDefinition ArcanaFind(System.Random own,float depth)
    {
        double roll=own.NextDouble();int pick=own.Next(1<<20);
        if(roll>=ArcanaChance(depth))return null;
        var open=Arcana.Where(a=>a.from<=depth+1e-4f).ToArray();
        return open.Length==0?null:Resources.Load<ItemDefinition>(open[pick%open.Length].path);
    }
    // The rarer arms (pass 5, section 7 classes and the 51D exotics) on the same footing: depth-gated, in a weaponless chest
    // that found no conduit, on a stream of their own. A crossbow comes with bolts.
    public static readonly (string path,float from)[] Rarities={
        ("Loadout/Fist/Claws",0),("Loadout/Fist/Cestus",0),("Loadout/BastardSword",.15f),("Loadout/Exotic/MirroredBuckler",.2f),
        ("Loadout/Greatswords/Zweihander",.35f),("Loadout/Ranged/HeavyCrossbow",.4f),("Loadout/Shields/Greatshield",.5f),
        ("Loadout/Exotic/BoneScythe",.6f),("Loadout/Greatswords/ColossalBlade",.7f)};
    public static ItemDefinition RarityFind(System.Random own,float depth)
    {
        double roll=own.NextDouble();int pick=own.Next(1<<20);
        if(roll>=ArcanaChance(depth))return null;
        var open=Rarities.Where(a=>a.from<=depth+1e-4f).ToArray();
        return open.Length==0?null:Resources.Load<ItemDefinition>(open[pick%open.Length].path);
    }
    public static void Arm(TreasureChest box,System.Random rng,FixtureTuning rules,float depth=0)
    {
        var sheaf=Resources.Load<ItemDefinition>("Loadout/Arrow");
        double arm=rng.NextDouble(),extra=rng.NextDouble();int which=rng.Next(Armory.Length);
        ItemDefinition found=arm<rules.arms?Resources.Load<ItemDefinition>("Loadout/"+Armory[which]):null;
        // Every roll is taken whether or not it is used, so one chance never shifts another.
        double wear=rng.NextDouble();int piece=rng.Next(Wardrobe.Length);
        var tierA=GearForge.Roll(rng,depth);var tierB=GearForge.Roll(rng,depth);
        if(found && found.worldPrefab)box.forged.Add(GearForge.Make(found,tierA,rng));
        if(wear<rules.armour && Resources.Load<ItemDefinition>("Loadout/"+Wardrobe[piece]) is ItemDefinition worn && worn.worldPrefab)box.forged.Add(GearForge.Make(worn,tierB,rng));
        if(!found)
        {
            var own=new System.Random(unchecked((int)(arm*1e9)^(int)(wear*7e8)^which*7919^piece*104729));
            var arcane=ArcanaFind(own,depth);
            if(arcane && arcane.worldPrefab)box.forged.Add(GearForge.Make(arcane,GearForge.Roll(own,depth),own));
            else
            {
                var rare=new System.Random(unchecked((int)(arm*1e9)^(int)(wear*7e8)^which*6151^piece*92821^0x5a17));
                var piece2=RarityFind(rare,depth);
                if(piece2 && piece2.worldPrefab)
                {
                    box.forged.Add(GearForge.Make(piece2,GearForge.Roll(rare,depth),rare));
                    if(piece2.weapon==WeaponClass.Bow && !string.IsNullOrEmpty(piece2.ammo) && Resources.LoadAll<ItemDefinition>("Loadout").FirstOrDefault(d=>d.id==piece2.ammo) is ItemDefinition quiver && quiver.worldPrefab)
                    {box.loot.Add(quiver);box.loot.Add(quiver);}
                }
            }
        }
        bool bow=found && found.weapon==WeaponClass.Bow;
        if(sheaf && sheaf.worldPrefab && (bow || extra<rules.arrows)){box.loot.Add(sheaf);if(bow)box.loot.Add(sheaf);}
    }
    static ItemDefinition Spoil(System.Random rng,float depth)
    {
        var spoils=DestinationDefinition.Active?.biome?.spoils;
        if(spoils==null || spoils.Length==0)return null;
        int low=Mathf.Min(spoils.Length-1,(int)(depth*4)),high=Mathf.Min(spoils.Length,3+(int)(depth*4));
        return spoils[rng.Next(low,Mathf.Max(low+1,high))];
    }
    void Furnish(KistaWorld w,Transform[] rooms,int i)
    {
        var plan=w.plan;var r=plan.rooms[i];var rules=FixtureTuning.Live;
        if(i==0 || r.azure || i==plan.boss || r.theme=="Throne" || r.theme=="Vigil" || r.theme=="Gate")return;
        var rng=plan.Stream(i+5150);
        var room=rooms[i];var parent=w.transform;
        var links=r.ports.Where(p=>!string.IsNullOrEmpty(p.link)).ToArray();
        // Each roll is made whether or not it is used, so one fixture never shifts another's dice.
        double gate=rng.NextDouble(),how=rng.NextDouble(),chest=rng.NextDouble(),locked=rng.NextDouble(),rune=rng.NextDouble(),blade=rng.NextDouble(),secret=rng.NextDouble(),shrine=rng.NextDouble();
        int keyRoom=i>1?1+rng.Next(i-1):-1,shrineKind=rng.Next(3),shrineSeed=rng.Next();
        bool deadEnd=links.Length==1;
        string tag=r.id;
        if(r.theme=="Treasury")
        {
            if(deadEnd && gate<rules.treasuryGate)
            {
                var port=links[0];
                var at=w.transform.TransformPoint(port.floor);
                var facing=w.transform.rotation*Quaternion.Euler(0,port.yaw,0);
                var way=plan.ways.FirstOrDefault(x=>x.id==port.link);
                int other=way==null?-1:way.a==i?way.b:way.a;
                // The mechanism always stands on the near side: in the room the treasury opens off.
                Vector3 outside=default;
                bool reach=other>=0 && Floor(rooms[other].position+Vector3.ProjectOnPlane(at-rooms[other].position,Vector3.up).normalized*Mathf.Min(5,Mathf.Min(plan.rooms[other].width,plan.rooms[other].length)*.3f)+rooms[other].right*2.2f,out outside);
                if(reach && how<rules.leverShare)
                {
                    var bars=Gate(parent,tag+".gate",at,facing,"treasury gate",true);
                    bars.mechanismOnly=true;
                    var lever=Lever(parent,tag+".lever",outside,Quaternion.LookRotation(Vector3.ProjectOnPlane(at-outside,Vector3.up)),"lever","Chains run from it toward the "+r.theme.ToLower()+" gate");
                    lever.targets.Add(bars);
                    Keep(bars);Keep(lever);
                }
                else if(reach && how<rules.leverShare+rules.plateShare)
                {
                    var bars=Gate(parent,tag+".gate",at,facing,"treasury gate",true);
                    bars.mechanismOnly=true;
                    var plate=Plate(parent,tag+".plate",outside,facing);
                    plate.targets.Add(bars);
                    Keep(bars);Placed.Add(plate);
                }
                else Keep(Gate(parent,tag+".door",at,facing,"door",false));
            }
            if(chest<rules.chest && Floor(room.TransformPoint(new Vector3(0,.2f,-r.length*.28f)),out var spot))
            {
                var box=Chest(parent,tag+".chest",spot,Quaternion.LookRotation(Vector3.ProjectOnPlane(room.position-spot,Vector3.up).sqrMagnitude>.01f?Vector3.ProjectOnPlane(room.position-spot,Vector3.up):room.forward));
                for(int k=0;k<2;k++)if(Spoil(rng,Mathf.Min(1,r.depth+.25f)) is ItemDefinition item)box.loot.Add(item);
                Arm(box,plan.Stream(i+7391),rules,r.depth);
                var key=Resources.Load<ItemDefinition>("Loadout/AncientKey");
                // A lock is only put on when its key can be laid in a room nearer the gate than this one.
                if(locked<rules.chestLocked && key && key.worldPrefab && keyRoom>0 && !plan.rooms[keyRoom].azure && plan.rooms[keyRoom].theme!="Treasury" &&
                   Floor(rooms[keyRoom].TransformPoint(new Vector3(2.5f,.2f,-2.5f)),out var lay))
                {
                    box.needs=key.id;box.consumes=true;
                    var drop=Instantiate(key.worldPrefab,lay+Vector3.up*.3f,Quaternion.identity,parent);
                    drop.name=tag+".key "+key.displayName;
                    drop.GetComponent<LootItem>().SetData(key.Create());
                    if(Spoil(rng,1) is ItemDefinition bonus)box.loot.Add(bonus);
                }
                // Phase IX: deeper down, a chest without a lock may not be a chest. The Mimic has swallowed what the chest
                // would have held and a little more; it is read from a stream of its own, so nothing else in the room shifts.
                var lurk=CreatureVariants.Stream(plan.seed,0,i+8642);
                Mimic beast=box.needs=="" && lurk.NextDouble()<Mimic.Odds(r.depth)?Mimic.Place(parent,tag+".mimic",spot,box.transform.rotation):null;
                if(beast)
                {
                    beast.loot.AddRange(box.loot);beast.forged.AddRange(box.forged);
                    if(Spoil(lurk,1) is ItemDefinition hoard)beast.loot.Add(hoard);
                    box.gameObject.SetActive(false);Destroy(box.gameObject);
                    Keep(beast.lure);
                }
                else Keep(box);
            }
            return;
        }
        if((r.theme=="Shrine" || r.theme=="Chapel") && shrine<rules.shrine && Floor(room.TransformPoint(new Vector3(0,.2f,r.length*.22f)),out var altar))
        {
            var s=Altar(parent,tag+".shrine",altar,Quaternion.LookRotation(-room.forward),(ShrineKind)shrineKind,rules.shrineRisk,shrineSeed);
            s.gift=Spoil(rng,Mathf.Min(1,r.depth+.3f));
            Keep(s);
        }
        if(rune<rules.rune && links.Length>0 && r.theme!="Shrine" && r.theme!="Chapel")
        {
            // Just inside a doorway and to one side of it: a clear lane is always left.
            var port=links[rng.Next(links.Length)];
            var door=w.transform.TransformPoint(port.floor);
            var inward=Vector3.ProjectOnPlane(room.position-door,Vector3.up).normalized;
            var side=Vector3.Cross(Vector3.up,inward)*(rng.Next(2)==0?1.1f:-1.1f);
            if(Floor(door+inward*3.2f+side,out var glyph) && (glyph-(door+inward*3.2f+side)).sqrMagnitude<.5f)Placed.Add(Rune(parent,tag+".rune",glyph));
        }
        if(blade<rules.blade && (r.theme=="Gallery" || r.theme=="Cloister" || r.theme=="Guard") && r.height>=6 && Floor(room.TransformPoint(new Vector3(-r.width*.2f,.2f,0)),out var under))
            Placed.Add(Blade(parent,tag+".blade",under,room.rotation));
        if(secret<rules.secret && (r.theme=="Ossuary" || r.theme=="Den" || r.theme=="Cloister" || r.theme=="Prison" || r.theme=="Barracks") &&
           Floor(room.TransformPoint(new Vector3(r.width*.5f-1.6f,.2f,r.length*.5f-1.6f)),out var nook))
        {
            var cache=Cache(parent,tag+".cache",nook,Quaternion.LookRotation(Vector3.ProjectOnPlane(room.position-nook,Vector3.up)));
            if(Spoil(rng,1) is ItemDefinition prize)cache.loot.Add(prize);
            if(r.depth>.4f && SkillShards.Pick(rng) is ItemDefinition shard && shard.worldPrefab)cache.loot.Add(shard);
            // A set piece, on dice of its own (EquipmentSets): Hollowdeep pieces in the mines, Hollow Hunter pieces elsewhere.
            if(EquipmentSets.Cache(plan.Stream(i+7390),DestinationDefinition.Active?DestinationDefinition.Active.id:"kista") is ItemDefinition piece)cache.loot.Add(piece);
            Keep(cache);
        }
        // Spilt oil where soldiers were quartered, standing water where the stone weeps. Their own dice, so nothing above ever shifts.
        var wet=plan.Stream(i+7270);
        double spill=wet.NextDouble();float sx=(float)wet.NextDouble()-.5f,sz=(float)wet.NextDouble()-.5f;
        bool oil=r.theme=="Barracks" || r.theme=="Guard" || r.theme=="Prison",water=r.theme=="Cloister" || r.theme=="Ossuary" || r.theme=="Den";
        if((oil && spill<rules.oil || water && spill<rules.water) && Floor(room.TransformPoint(new Vector3(sx*r.width*.5f,.2f,sz*r.length*.5f)),out var pool))
            Placed.Add(StatusZone.Make(parent,tag+(oil?".oil":".water"),pool,oil?ZoneKind.Oil:ZoneKind.Water,oil?1.6f:2.2f));
    }
    void Keep(Interactable thing){Placed.Add(thing);Recall(thing);}

    // ---- Builders (also used by the test suites) --------------------------------------------------------
    static Transform Root(Transform parent,string id,Vector3 at,Quaternion facing)
    {
        var o=new GameObject(id).transform;
        o.SetParent(parent,true);o.SetPositionAndRotation(at,facing);
        // Fixtures are furniture: they never change the walkable floor the dungeon bakes and checks when it grows.
        o.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        return o;
    }
    static GameObject Part(Transform parent,PrimitiveType shape,Vector3 at,Vector3 size,string material,bool solid=false,Vector3 euler=default)
    {
        var o=GameObject.CreatePrimitive(shape);
        o.transform.SetParent(parent,false);o.transform.localPosition=at;o.transform.localScale=size;o.transform.localEulerAngles=euler;
        var m=Resources.Load<Material>("Hunt/"+material);if(m)o.GetComponent<Renderer>().sharedMaterial=m;
        if(!solid)ColliderStrip.Strip(o);
        return o;
    }
    public static DungeonGate Gate(Transform parent,string id,Vector3 at,Quaternion facing,string title,bool bars,float width=4,float height=5)
    {
        var root=Root(parent,id,at,facing);
        var leaf=new GameObject("Leaf").transform;leaf.SetParent(root,false);
        if(bars)
        {
            int n=Mathf.Max(3,Mathf.RoundToInt(width/.55f));
            for(int k=0;k<n;k++)Part(leaf,PrimitiveType.Cylinder,new Vector3(-width*.5f+width*(k+.5f)/n,height*.5f,0),new Vector3(.09f,height*.5f,.09f),"Graphite");
            for(int k=0;k<3;k++)Part(leaf,PrimitiveType.Cube,new Vector3(0,height*(.12f+.38f*k),0),new Vector3(width,.12f,.14f),"Tin");
        }
        else
        {
            Part(leaf,PrimitiveType.Cube,new Vector3(0,height*.5f,0),new Vector3(width,height,.16f),"Bark");
            for(int k=0;k<3;k++)Part(leaf,PrimitiveType.Cube,new Vector3(0,height*(.15f+.35f*k),0),new Vector3(width,.14f,.2f),"Bronze");
            Part(leaf,PrimitiveType.Sphere,new Vector3(width*.36f,1.15f,.14f),Vector3.one*.16f,"Brass");
            Part(leaf,PrimitiveType.Sphere,new Vector3(width*.36f,1.15f,-.14f),Vector3.one*.16f,"Brass");
        }
        var gate=root.gameObject.AddComponent<DungeonGate>();
        gate.id=id;gate.title=title;gate.leaf=leaf;gate.size=new Vector3(width,height,bars?.3f:.4f);gate.slide=Vector3.up*(height-.25f);
        gate.range=3.4f;gate.holdSeconds=bars?.8f:.35f;
        return gate;
    }
    public static DungeonLever Lever(Transform parent,string id,Vector3 at,Quaternion facing,string title,string purpose)
    {
        var root=Root(parent,id,at,facing);
        Part(root,PrimitiveType.Cube,new Vector3(0,.45f,0),new Vector3(.5f,.9f,.5f),"Masonry",true);
        var arm=new GameObject("Arm").transform;arm.SetParent(root,false);arm.localPosition=new Vector3(0,.9f,0);
        Part(arm,PrimitiveType.Cylinder,new Vector3(0,.35f,0),new Vector3(.07f,.35f,.07f),"Graphite");
        Part(arm,PrimitiveType.Sphere,new Vector3(0,.72f,0),Vector3.one*.17f,"Brass",true);
        arm.localRotation=Quaternion.Euler(-55,0,0);
        var lever=root.gameObject.AddComponent<DungeonLever>();
        lever.id=id;lever.title=title;lever.arm=arm;lever.purpose=purpose;lever.holdSeconds=.6f;
        return lever;
    }
    public static PressurePlate Plate(Transform parent,string id,Vector3 at,Quaternion facing)
    {
        var root=Root(parent,id,at,facing);
        Part(root,PrimitiveType.Cube,new Vector3(0,.015f,0),new Vector3(1.9f,.03f,1.9f),"Graphite");
        var stone=Part(root,PrimitiveType.Cube,new Vector3(0,.07f,0),new Vector3(1.6f,.08f,1.6f),"TileB",true).transform;
        Part(stone,PrimitiveType.Cylinder,new Vector3(0,.55f,0),new Vector3(.5f,.05f,.5f),"Brass");
        var plate=root.gameObject.AddComponent<PressurePlate>();
        plate.stone=stone;plate.name=id;
        return plate;
    }
    public static RuneTrap Rune(Transform parent,string id,Vector3 at)
    {
        var root=Root(parent,id,at,Quaternion.identity);
        var trap=root.gameObject.AddComponent<RuneTrap>();
        // The carved stone, let into the floor, and what burns in its cuts.
        if(Made("RuneStone",root,Vector3.zero,Vector3.one*(trap.radius/1.2f)) && Made("RuneCuts",root,Vector3.zero,Vector3.one*(trap.radius/1.2f)) is {} cuts)
        {
            trap.mark=cuts.GetComponentInChildren<Renderer>();trap.mark.sharedMaterial=Interactable.Glow(RuneTrap.Hue);trap.mark.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            trap.glow=Lamp(root);return trap;
        }
        var disc=Part(root,PrimitiveType.Cylinder,new Vector3(0,.012f,0),new Vector3(trap.radius*2,.006f,trap.radius*2),"Ink");
        var ring=Part(root,PrimitiveType.Cylinder,new Vector3(0,.02f,0),new Vector3(trap.radius*1.5f,.006f,trap.radius*1.5f),"Ink");
        var bar=Part(root,PrimitiveType.Cube,new Vector3(0,.03f,0),new Vector3(trap.radius*1.7f,.01f,.12f),"Ink",false,new Vector3(0,45,0));
        var glow=Interactable.Glow(RuneTrap.Hue);
        ring.GetComponent<Renderer>().sharedMaterial=glow;bar.GetComponent<Renderer>().sharedMaterial=glow;
        trap.mark=ring.GetComponent<Renderer>();
        trap.glow=Lamp(root);
        return trap;
    }
    static Light Lamp(Transform root)
    {
        var lamp=new GameObject("Glow").AddComponent<Light>();
        lamp.transform.SetParent(root,false);lamp.transform.localPosition=Vector3.up*.5f;
        lamp.type=LightType.Point;lamp.color=RuneTrap.Hue;lamp.range=4.5f;lamp.shadows=LightShadows.None;return lamp;
    }
    // A modelled piece (Art/Cathedral/more.py); null where it has not been imported, and the plain blocks stand in.
    public static GameObject Made(string key,Transform parent,Vector3 at,Vector3? size=null)
    {
        var prefab=Resources.Load<GameObject>("World/Cathedral/"+key);if(!prefab)return null;
        var o=Instantiate(prefab,parent,false);o.name=key;o.transform.localPosition=at;o.transform.localRotation=Quaternion.identity;o.transform.localScale=size??Vector3.one;ColliderStrip.StripAll(o);return o;
    }
    public static SwingBlade Blade(Transform parent,string id,Vector3 floor,Quaternion facing)
    {
        var root=Root(parent,id,floor+Vector3.up*4.3f,facing);
        var trap=root.gameObject.AddComponent<SwingBlade>();
        trap.length=3.5f;
        Part(root,PrimitiveType.Cube,Vector3.zero,new Vector3(.5f,.3f,.5f),"Graphite");
        var arm=new GameObject("Arm").transform;arm.SetParent(root,false);
        Part(arm,PrimitiveType.Cylinder,new Vector3(0,-trap.length*.5f,0),new Vector3(.06f,trap.length*.5f,.06f),"Graphite");
        Part(arm,PrimitiveType.Cube,new Vector3(0,-trap.length,0),new Vector3(1.1f,.7f,.06f),"Edge");
        trap.arm=arm;
        return trap;
    }
    public static TreasureChest Chest(Transform parent,string id,Vector3 at,Quaternion facing)
    {
        var root=Root(parent,id,at,facing);
        var lid=new GameObject("Lid").transform;lid.SetParent(root,false);
        if(Made("ChestBody",root,Vector3.zero))
        {
            lid.localPosition=new Vector3(0,.6f,-.385f);Made("ChestLid",lid,Vector3.zero);Made("ChestLock",lid,Vector3.zero);
            var hull=root.gameObject.AddComponent<BoxCollider>();hull.center=new Vector3(0,.3f,0);hull.size=new Vector3(1.16f,.6f,.76f);
            var top=lid.gameObject.AddComponent<BoxCollider>();top.center=new Vector3(0,.14f,.385f);top.size=new Vector3(1.16f,.28f,.76f);
        }
        else
        {
            Part(root,PrimitiveType.Cube,new Vector3(0,.3f,0),new Vector3(1.1f,.6f,.7f),"Bark",true);
            for(int s=-1;s<=1;s+=2)Part(root,PrimitiveType.Cube,new Vector3(s*.4f,.3f,0),new Vector3(.09f,.62f,.72f),"Bronze");
            lid.localPosition=new Vector3(0,.6f,-.35f);
            Part(lid,PrimitiveType.Cube,new Vector3(0,.09f,.35f),new Vector3(1.12f,.18f,.72f),"Bark",true);
            Part(lid,PrimitiveType.Cube,new Vector3(0,.09f,.71f),new Vector3(.16f,.2f,.05f),"Brass");
        }
        var chest=root.gameObject.AddComponent<TreasureChest>();
        chest.id=id;chest.title="chest";chest.lid=lid;chest.holdSeconds=.9f;chest.range=2.8f;
        return chest;
    }
    public static SecretCache Cache(Transform parent,string id,Vector3 at,Quaternion facing)
    {
        var root=Root(parent,id,at,facing);
        // The niche behind, the stone in front of it, and the marks its dragging left on the floor.
        Part(root,PrimitiveType.Cube,new Vector3(0,.45f,-.45f),new Vector3(1,.9f,.5f),"Night",true);
        var stone=Part(root,PrimitiveType.Cube,new Vector3(0,.45f,0),new Vector3(.95f,.9f,.4f),"Masonry",true).transform;
        Part(root,PrimitiveType.Cube,new Vector3(.4f,.006f,.45f),new Vector3(.9f,.004f,.07f),"Chalk",false,new Vector3(0,14,0));
        Part(root,PrimitiveType.Cube,new Vector3(.45f,.006f,.62f),new Vector3(.8f,.004f,.05f),"Chalk",false,new Vector3(0,9,0));
        var cache=root.gameObject.AddComponent<SecretCache>();
        cache.id=id;cache.title="loose stone";cache.stone=stone;cache.holdSeconds=2;cache.range=2.4f;
        return cache;
    }
    public static Shrine Altar(Transform parent,string id,Vector3 at,Quaternion facing,ShrineKind kind,float risk,int seed)
    {
        var root=Root(parent,id,at,facing);
        Part(root,PrimitiveType.Cube,new Vector3(0,.25f,0),new Vector3(1.5f,.5f,1),"Masonry",true);
        Part(root,PrimitiveType.Cube,new Vector3(0,1.15f,-.25f),new Vector3(.9f,1.3f,.3f),"Slate",true);
        Part(root,PrimitiveType.Sphere,new Vector3(0,.68f,.15f),Vector3.one*.3f,kind==ShrineKind.Mending?"Jade":kind==ShrineKind.Vigour?"Sand":"Brass");
        // The damage that warns of it is really there to be seen.
        if(risk>0)Part(root,PrimitiveType.Cube,new Vector3(.12f,1.2f,-.09f),new Vector3(.03f,1.1f,.04f),"Ink",false,new Vector3(0,0,risk<.2f?12:-20));
        if(risk>=.2f)Part(root,PrimitiveType.Cube,new Vector3(-.2f,.52f,.3f),new Vector3(.5f,.01f,.3f),"RedClay");
        var lamp=new GameObject("Glow").AddComponent<Light>();
        lamp.transform.SetParent(root,false);lamp.transform.localPosition=new Vector3(0,.9f,.4f);
        lamp.type=LightType.Point;lamp.range=5;lamp.shadows=LightShadows.None;
        // Green, gold or pale: never the royal blue.
        lamp.color=kind==ShrineKind.Mending?new Color(.35f,1,.5f):kind==ShrineKind.Vigour?new Color(1,.85f,.5f):new Color(1,.7f,.25f);
        var shrine=root.gameObject.AddComponent<Shrine>();
        shrine.id=id;shrine.title="shrine of "+kind.ToString().ToLower();shrine.kind=kind;shrine.risk=risk;shrine.seed=seed;shrine.glow=lamp;
        shrine.holdSeconds=1.5f;shrine.range=2.8f;
        return shrine;
    }
}
