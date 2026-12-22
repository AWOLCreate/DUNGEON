using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 24 (sections 111-120): the camp grows into a settlement through investment.
// Each facility has an id, levels, a gold cost and Hollowdeep materials per level, a guild-rank prerequisite, a
// function, and pieces that appear around the camp. Benefits are horizontal (preparation, storage, services), never
// large permanent damage bonuses.
//   Training grounds   sparring partners from the deep (Crystalback, Burrower, then Sentinel and Deepcrawler).
//   Medical tent       better recovery on returning to camp (+15% of health a level; never a full reset).
//   Supply warehouse   persistent storage for materials and equipment, moved (never copied) to and from the pack.
//   Arcane laboratory  ability research at camp: specialization changes cost half.
//   Trophy hall        a display of real accomplishments: bosses, variants, creatures, campaigns. Nothing consumed.
//   Map archive        destinations charted and visited, and the bestiary, without revealing unexplored layouts.
//   Equipment workshop dye and trim changes to the saved look at camp.
// Ownership (120): the settlement belongs to the campaign's host (solo: the player), stored under "Dungeon.Camp" and
// carried in the save; a character's own progression stays with the character. Joining another party's camp never
// copies or spends its resources.
public static class CampWorks
{
    public sealed class Facility{public string id,name,text;public int[] gold;public (string mineral,int count)[][] materials;public GuildRank[] rank;}
    static (string,int)[] M(params (string,int)[] m)=>m;
    public static readonly Facility[] Facilities=
    {
        new Facility{id="training",name="Training grounds",text="Spar with creatures of the deep.",gold=new[]{150,350},materials=new[]{M(("copper",3)),M(("hollowsteel",2))},rank=new[]{GuildRank.F,GuildRank.D}},
        new Facility{id="medical",name="Medical tent",text="Better recovery on returning to camp.",gold=new[]{120,280},materials=new[]{M(("copper",2)),M(("azure",2))},rank=new[]{GuildRank.F,GuildRank.E}},
        new Facility{id="warehouse",name="Supply warehouse",text="Store materials and equipment between expeditions.",gold=new[]{100,220,400},materials=new[]{M(),M(("copper",4)),M(("deepstone",3))},rank=new[]{GuildRank.F,GuildRank.E,GuildRank.C}},
        new Facility{id="laboratory",name="Arcane laboratory",text="Research abilities: specializations cost half to change.",gold=new[]{260},materials=new[]{M(("azure",3),("ember",1))},rank=new[]{GuildRank.E}},
        new Facility{id="trophies",name="Trophy hall",text="Show what you have done.",gold=new[]{180},materials=new[]{M(("gold",1))},rank=new[]{GuildRank.E}},
        new Facility{id="maps",name="Map archive",text="The places you have charted and the creatures you know.",gold=new[]{120},materials=new[]{M()},rank=new[]{GuildRank.F}},
        new Facility{id="workshop",name="Equipment workshop",text="Change the dye and trim of your gear at camp.",gold=new[]{160},materials=new[]{M(("alloy",2))},rank=new[]{GuildRank.E}},
    };
    public static string StorageKey="Dungeon.Camp";
    public static Facility Get(string id)=>Facilities.FirstOrDefault(f=>f.id==id);
    public static int Level(string id)=>PlayerPrefs.GetInt(StorageKey+".Level."+id,0);
    public static ItemDefinition Mineral(string id)=>Resources.Load<MineralDefinition>("World/Hollowdeep/Minerals/"+id)?.item;
    public static string Cost(string id)
    {
        var f=Get(id);int l=Level(id);if(f==null || l>=f.gold.Length)return "complete";
        var mats=f.materials[l].Select(m=>$"{m.count} {Mineral(m.mineral)?.displayName??m.mineral}");
        return string.Join(", ",new[]{$"{f.gold[l]} g"}.Concat(mats))+(GuildStanding.Current<f.rank[l]?$" (rank {f.rank[l]})":"");
    }
    public static bool Build(string id,Inventory bag,out string message)
    {
        var f=Get(id);
        if(f==null){message="No such facility.";return false;}
        int l=Level(id);
        if(l>=f.gold.Length){message=f.name+" is complete.";return false;}
        if(GuildStanding.Current<f.rank[l]){message=$"{f.name} needs guild rank {f.rank[l]}.";return false;}
        if(!bag){message="No one to pay.";return false;}
        foreach(var (mineral,n) in f.materials[l])
            if(Count(bag,Mineral(mineral))<n){message=$"{f.name} needs {n} {Mineral(mineral)?.displayName??mineral}.";return false;}
        if(!bag.SpendGold(f.gold[l])){message=$"{f.name} costs {f.gold[l]} gold.";return false;}
        foreach(var (mineral,n) in f.materials[l])Take(bag,Mineral(mineral),n);
        PlayerPrefs.SetInt(StorageKey+".Level."+id,l+1);PlayerPrefs.Save();
        AudioCuePlayer.UI("Fitting",.34f);
        Raise(true);
        message=$"{f.name} built ({l+1} of {f.gold.Length}).";return true;
    }
    static int Count(Inventory bag,ItemDefinition d)=>d?bag.items.Where(i=>i.definition==d).Sum(i=>i.quantity):0;
    static void Take(Inventory bag,ItemDefinition d,int n){while(n>0){var it=bag.items.First(i=>i.definition==d);int k=Mathf.Min(n,it.quantity);bag.Remove(bag.items.IndexOf(it),k);n-=k;}}
    public static void ResetCamp(){foreach(var f in Facilities)PlayerPrefs.DeleteKey(StorageKey+".Level."+f.id);PlayerPrefs.DeleteKey(StorageKey+".Stored");}

    // ---- Functions ----------------------------------------------------------------------------------------------------
    public static Tribe[] Partners(Tribe[] basic)
    {
        int l=Level("training");
        if(l==0)return basic;
        var more=new List<Tribe>(basic){Tribe.Crystalback,Tribe.Burrower};
        if(l>=2){more.Add(Tribe.Sentinel);more.Add(Tribe.Deepcrawler);}
        return more.ToArray();
    }
    public static float CampRecovery(float basic)=>Mathf.Min(.85f,basic+.15f*Level("medical"));
    public static int Respec(int basic)=>Level("laboratory")>0?basic/2:basic;
    public static int WarehouseSlots=>new[]{0,12,24,40}[Mathf.Clamp(Level("warehouse"),0,3)];

    [System.Serializable] public sealed class Stored{public string item;public int quantity;public float wear;public int grade;public string enchant;public string itemName,hiddenEnchant,hiddenName,curse;public bool unknown,curseKnown;public bool kept;public float weight;public int value;}
    [System.Serializable] sealed class Store{public List<Stored> items=new();}
    static Store store;
    static Store Data=>store??=JsonUtility.FromJson<Store>(PlayerPrefs.GetString(StorageKey+".Stored","{}"))??new Store();
    static void SaveStore(){PlayerPrefs.SetString(StorageKey+".Stored",JsonUtility.ToJson(Data));PlayerPrefs.Save();}
    public static IReadOnlyList<Stored> Warehouse=>Data.items;
    public static void Reload()=>store=null;
    // Moved, never copied: the pack loses what the warehouse gains, in that order, and the reverse.
    public static bool Deposit(Inventory bag,int index,out string message)
    {
        if(Level("warehouse")==0){message="There is no warehouse.";return false;}
        if(!bag || index<0 || index>=bag.items.Count){message="Nothing to store.";return false;}
        var it=bag.items[index];
        if(it.equipped){message="Take it off first.";return false;}
        if(!it.definition || SkillShards.IsShard(it)){message="That cannot be stored.";return false;}
        if(Data.items.Count>=WarehouseSlots && !Data.items.Any(s=>s.item==it.definition.name && it.Limit>1)){message="The warehouse is full.";return false;}
        var copy=new Stored{item=it.definition.name,quantity=it.quantity,wear=it.wear,grade=it.grade,enchant=it.enchant,itemName=it.itemName,unknown=it.unknown,hiddenEnchant=it.hiddenEnchant,hiddenName=it.hiddenName,curse=it.curse,curseKnown=it.curseKnown,kept=true,weight=it.weight,value=it.value};
        if(!bag.Remove(index,it.quantity)){message="Could not take it from the pack.";return false;}
        var same=it.Limit>1?Data.items.FirstOrDefault(s=>s.item==copy.item):null;
        if(same!=null)same.quantity+=copy.quantity;else Data.items.Add(copy);
        SaveStore();
        message=$"Stored {it.definition.displayName} x{copy.quantity}.";return true;
    }
    public static bool Withdraw(Inventory bag,int index,out string message)
    {
        if(!bag || index<0 || index>=Data.items.Count){message="Nothing there.";return false;}
        var s=Data.items[index];
        var def=Resources.LoadAll<ItemDefinition>("").FirstOrDefault(d=>d.name==s.item);
        if(!def){message=s.item+" can no longer be made out; it stays stored.";return false;}
        var item=def.Create();item.quantity=s.quantity;item.wear=s.wear;item.grade=s.grade;item.enchant=s.enchant??"";
        if(!string.IsNullOrEmpty(s.itemName))item.itemName=s.itemName;
        item.unknown=s.unknown;item.hiddenEnchant=s.hiddenEnchant??"";item.hiddenName=s.hiddenName??"";item.curse=s.curse??"";item.curseKnown=s.curseKnown;
        // QA M3: the stored weight and value come back (a curse's weight, a forged item's worth); older records predate them.
        if(s.kept){item.weight=s.weight;item.value=s.value;}
        if(!bag.CanAddItem(item)){message="No room in the pack.";return false;}
        Data.items.RemoveAt(index);SaveStore();
        bag.AddItem(item);
        message=$"Took {def.displayName} x{s.quantity}.";return true;
    }

    public static IEnumerable<string> Trophies()
    {
        foreach(var r in BossVariants.Records.AllRecords.Where(r=>r.defeats>0))
        {
            yield return (r.boss switch{"kista"=>"The Sovereign's crown","cathedral"=>"The Sea Bishop's mitre",_=>"The Colossus's furnace door"})+$" (felled {r.defeats})";
            foreach(var v in r.variants)yield return "Trophy of "+(BossVariants.Get(v)?.name??v);
        }
        foreach(var b in ExpeditionJournal.Beasts.Where(b=>b.felled>=10))yield return $"Mounted {b.title} ({b.felled} felled)";
        int campaigns=PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","").Split('|').Count(s=>s.StartsWith("campaign:"));
        for(int i=0;i<campaigns;i++)yield return $"Campaign banner {i+1}";
    }
    public static IEnumerable<string> Maps()
    {
        var visited=new HashSet<string>(ExpeditionJournal.Beasts.SelectMany(b=>b.places.Append(b.habitat??"")));
        if(ExpeditionJournal.Last!=null)visited.Add(ExpeditionJournal.Last.destination);
        foreach(var d in DestinationDefinition.Charted())yield return d.title+(visited.Contains(d.title)?"  (explored)":"  (charted, not yet visited)");
    }

    // ---- What can be seen at the camp -----------------------------------------------------------------------------------
    public static int Pieces {get;private set;}
    public static event System.Action Changed;
    static void Raise(bool rebuild){Changed?.Invoke();if(rebuild)Show();}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook(){UnityEngine.SceneManagement.SceneManager.sceneLoaded+=(s,m)=>{if(s.name=="CampScene")Show();};if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="CampScene")Show();}
    // Art/CorePass/LAYOUT.json, "facilities": one piece for each level, the second of the pot and the rack a small pennant.
    static readonly (string id,int level,string model,Vector3 at,float yaw,Vector3 centre,Vector3 box)[] Standing=
    {
        ("training",1,"UpTraining",new(-3.6f,0,.35f),0,new(0,.75f,0),new(1.15f,1.5f,.3f)),
        ("medical",1,"UpMedical",new(-3.95f,0,-3.6f),0,new(.15f,.45f,0),new(1,.9f,.6f)),
        ("warehouse",1,"UpWarehouse",new(5.2f,0,-4.55f),0,new(0,.6f,0),new(.64f,1.2f,.64f)),
        ("warehouse",2,"UpWarehouse",new(5.95f,0,-4.55f),0,new(0,.6f,0),new(.64f,1.2f,.64f)),
        ("warehouse",3,"UpWarehouse",new(6.65f,0,-4.55f),0,new(0,.6f,0),new(.64f,1.2f,.64f)),
        // The layout has it at (-4, -.75), where it closes the way to the map table once everything is bought.
        ("laboratory",1,"UpLaboratory",new(-5.1f,0,.3f),0,new(0,.3f,0),new(.6f,.6f,.6f)),
        ("trophies",1,"UpTrophies",new(1.6f,1.35f,.46f),0,default,default),
        ("maps",1,"UpMaps",new(-6.2f,0,-.05f),-90,new(0,.72f,0),new(.96f,1.44f,.28f)),
        ("workshop",1,"UpWorkshop",new(-3.6f,0,-4.65f),180,new(0,.4f,0),new(.96f,.8f,.52f)),
    };
    static void Stand(Transform root)
    {
        foreach(var s in Standing)
        {
            if(Level(s.id)<s.level)continue;
            var site=new GameObject(Get(s.id).name+" "+s.level).transform;site.SetParent(root,false);
            site.SetPositionAndRotation(s.at,Quaternion.Euler(0,s.yaw,0));
            CoreSet.Place(s.model,site);
            if(s.box!=default)CoreSet.Box(site,"Solid",s.centre,s.box);
            Pieces++;
        }
        if(Level("training")>1)Pennant(root,new(-3.04f,1.36f,.4f));
        if(Level("medical")>1)Pennant(root,new(-3.95f,1f,-3.6f));
    }
    static void Pennant(Transform root,Vector3 at)
    {
        var cloth=Resources.Load<Material>("Art/Materials/RedCloth");
        var o=new GameObject("Pennant",typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(root,false);o.transform.position=at;
        var m=new Mesh{name="Pennant"};
        Vector3 a=new(0,.3f,0),b=new(0,.06f,0),c=new(.36f,.18f,.02f);
        Vector3 l=new(-.012f,-.05f,0),r=new(.012f,-.05f,0),tl=new(-.012f,.34f,0),tr=new(.012f,.34f,0);
        m.vertices=new[]{a,c,b,a,b,c,tl,tr,l,r,tl,l,tr,r};
        m.uv=new Vector2[]{new(0,1),new(1,.5f),new(0,0),new(0,1),new(0,0),new(1,.5f),new(0,1),new(.05f,1),new(0,0),new(.05f,0),new(0,1),new(0,0),new(.05f,1),new(.05f,0)};
        m.triangles=new[]{0,1,2,3,4,5,6,7,8,8,7,9,10,11,12,12,11,13};
        m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
        o.GetComponent<MeshFilter>().sharedMesh=m;o.GetComponent<MeshRenderer>().sharedMaterial=cloth;
        Pieces++;
    }
    // One marked structure for each facility level, in a ring around the camp's heart.
    public static void Show()
    {
        var old=GameObject.Find("Camp facilities");if(old)Object.Destroy(old);
        var hub=CampHub.Current?CampHub.Current.transform.position:Vector3.zero;
        var root=new GameObject("Camp facilities");Pieces=0;
        if(CampHub.Small){Stand(root.transform);return;}
        var src=Resources.Load<Material>("ExpeditionUnlit");
        for(int i=0;i<Facilities.Length;i++)
        {
            int l=Level(Facilities[i].id);if(l==0)continue;
            float a=i*Mathf.PI*2/Facilities.Length;
            var at=hub+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*14;
            if(UnityEngine.AI.NavMesh.SamplePosition(at,out var g,6,UnityEngine.AI.NavMesh.AllAreas))at=g.position;
            var site=new GameObject(Facilities[i].name);site.transform.SetParent(root.transform);site.transform.position=at;
            for(int k=0;k<l;k++)
            {
                var tent=GameObject.CreatePrimitive(k==0?PrimitiveType.Cube:PrimitiveType.Cylinder);
                ColliderStrip.Strip(tent);
                tent.name=Facilities[i].name+" "+(k+1);tent.transform.SetParent(site.transform,false);
                tent.transform.localPosition=new Vector3(k*1.8f,k==0?1:.6f,0);tent.transform.localScale=k==0?new Vector3(2.6f,2,2.2f):new Vector3(1.1f,.6f,1.1f);
                var m=src?new Material(src):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.color=Color.HSVToRGB(i/(float)Facilities.Length,.35f,.6f);tent.GetComponent<Renderer>().sharedMaterial=m;
                Pieces++;
            }
            var label=new GameObject("Sign").AddComponent<TextMesh>();label.transform.SetParent(site.transform,false);
            label.transform.localPosition=Vector3.up*2.6f;label.text=Facilities[i].name;label.characterSize=.18f;label.anchor=TextAnchor.MiddleCenter;
        }
    }
}
