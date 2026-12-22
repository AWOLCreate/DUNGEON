using UnityEngine;

public class Carvable : MonoBehaviour
{
    public int maxCarves = 1;
    public GameObject lootPrefab;
    public Transform lootSpawnPoint;

    private int remainingCarves;
    private bool canCarve = false;
    // A body with nothing to give (a sparring partner).
    public bool Barren;
    // Section 37: a creature's body gives a harvest only if a player's damage took health from it in this life (HarvestRight).
    // A body that is not a creature (a plain carvable prop) has no such rule.
    public bool Entitled => !Hunted || KillCredit.Eligible(Body);
    Component Body => corpse ? corpse : (Component)this;
    // Dead and ready, whoever killed it: an ineligible body may lie there, it just gives nothing.
    public bool Ready => canCarve && remainingCarves > 0 && !Barren;
    public bool CanCarve => Ready && Entitled;
    public int RemainingCarves => remainingCarves;
    public float Progress {get;private set;}
    AudioSource scrape;
    bool hold;
    PlayerAttack owner;
    Health life;
    Vector3 origin;
    MonsterBrain monster;
    // A body that is not a MonsterBrain (the Sovereign) binds its own life and definition, and is not removed when carved.
    Health corpse;
    MonsterDefinition def;
    bool keep;
    float reach;
    public bool Hunted=>monster || corpse || TryGetComponent(out monster);
    public void Bind(Health body,MonsterDefinition data,float extraReach){corpse=body;def=data;keep=true;reach=extraReach;}
    bool Resolve()
    {
        if(corpse)return true;
        if(!TryGetComponent(out monster))return false;
        corpse=monster.Life;def=monster.data;
        return true;
    }
    bool Sight(Vector3 end,Transform other)
    {
        if(monster)return monster.Clear(end,other);
        var eye=transform.position+Vector3.up*.9f;
        foreach(var h in Physics.RaycastAll(eye,end-eye,(end-eye).magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!h.collider.transform.IsChildOf(transform) && !h.collider.transform.IsChildOf(other) && !h.collider.GetComponentInParent<LootItem>())return false;
        return true;
    }
    public bool Begin(PlayerAttack actor,bool requireHold=false)
    {
        if(owner || !Ready || !actor || !Resolve() || !corpse.IsDead)return false;
        // Interaction gate (section 37): nothing to take from a body no player ever hurt.
        if(!Entitled){KillCredit.Refused++;return false;}
        if(
            !actor.TryGetComponent(out life) || life.IsDead || !actor.GetComponent<CombatController>().CanInteract ||
            !InReach(actor))return false;
        hold=requireHold;
        AudioCuePlayer.Play("CarveStart",transform.position);
        scrape=AudioCuePlayer.Play("Scrape",transform.position,Bus.World,.21f,true);
        owner=actor;origin=owner.transform.position;
        life.DamageTaken+=Cancel;
        return true;
    }
    bool InReach(PlayerAttack actor)=>Vector3.Distance(transform.position,actor.transform.position)<=actor.attackRange+reach &&
        Sight(actor.transform.position+Vector3.up*.78f,actor.transform);
    void Cancel(int damage=0)
    {
        if(life)life.DamageTaken-=Cancel;
        if(scrape)scrape.Stop();
        scrape=null;
        if(owner && Progress<1)AudioCuePlayer.Play("Cancel",transform.position,Bus.World,.22f);
        owner=null;life=null;Progress=0;
    }
    void OnDisable()=>Cancel();
    void Update()
    {
        if(!owner){if(life)Cancel();return;}
        var combat=owner.GetComponent<CombatController>();
        if((hold && !(owner.TryGetComponent<NetworkTraveller>(out var peer)?peer.holding:ControlBindings.Held(ControlAction.Use))) || !owner.isActiveAndEnabled || life.IsDead || combat.MenuOpen || !combat.CanInteract ||
           (owner.transform.position-origin).magnitude>.38f || !InReach(owner)){Cancel();return;}
        Progress+=Time.deltaTime/Mathf.Max(.1f,def.carveSeconds);
        FxBeast.Carving(this,def);
        if(scrape)scrape.pitch=.85f+.27f*Progress;
        if(Progress<1)return;
        Cancel();
        // Reward gate (section 37): asked again at the moment of the grant, and a grant is laid once.
        var right=KillCredit.Of(Body);
        if(Hunted && (!right || !right.Eligible || right.granted)){KillCredit.Refused++;AudioCuePlayer.UI("Denied");return;}
        if(!CanCarve || !HarvestItems()){AudioCuePlayer.UI("Denied");return;}
        if(right)right.granted=true;
        remainingCarves=0;canCarve=false;
        AudioCuePlayer.PlayCarve(transform.position);FxBeast.Carved(transform.position);
        if(!keep)Destroy(gameObject);
    }
    public static int ShardsCarved;
    // A creature carved, with what it gave: for the journal.
    public static event System.Action<Carvable,MonsterDefinition,System.Collections.Generic.List<LootItemData>> CarvedOne;
    System.Collections.Generic.List<LootItemData> results;
    bool HarvestItems()
    {
        if(results==null)
        {
            results=new();
            foreach(var row in def.harvest)
                if(row.item && row.item.worldPrefab && (RunManager.Instance?RunManager.Instance.cycleNumber:1)>=row.firstCycle &&
                    (row.guaranteed || Random.value<row.chance*ThiefArts.Carver))
                    results.Add(row.item.Create(Random.Range(row.min,Mathf.Max(row.min,row.max)+1)));
            // Rarely, a creature of the dungeon has swallowed a Skill Shard.
            if(KistaWorld.Live && SkillShards.FromCreature(def.tribe,Random.value,new System.Random(Random.Range(0,int.MaxValue))) is ItemDefinition shard && shard.worldPrefab)
            {
                results.Add(shard.Create());ShardsCarved++;
            }
        }
        if(results.Count==0)return false;
        var locations=new System.Collections.Generic.List<Vector3>();
        foreach(var item in results)
        {
            var extent=item.definition.worldPrefab.GetComponent<BoxCollider>().size*.51f;
            bool placed=false;
            for(int i=0;i<48;i++)
            {
                var offset=Quaternion.Euler(0,(i*137)%360,0)*transform.forward*(def.radius+reach+.51f+.025f*i);
                var probe=transform.position+offset+Vector3.up*.52f;
                if(!Physics.Raycast(probe,Vector3.down,out var ground,1.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                   || ground.normal.y<.72f || ground.collider.GetComponentInParent<Health>() || ground.collider.GetComponentInParent<LootItem>())continue;
                var at=ground.point+Vector3.up*(extent.y+.04f);
                if(Physics.CheckBox(at,extent,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    || locations.Exists(a=>(a-at).magnitude<.68f) ||
                    !Sight(at,transform))continue;
                locations.Add(at);placed=true;break;
            }
            if(!placed)return false;
        }
        CarvedOne?.Invoke(this,def,results);
        for(int i=0;i<results.Count;i++)
        {
            var drop=Instantiate(results[i].definition.worldPrefab,locations[i],Quaternion.identity);
            var loot=drop.GetComponent<LootItem>();
            loot.SetData(results[i]);
            loot.Feedback(false);
            if(Debug.isDebugBuild)Debug.Log($"Harvest {results[i].itemName} x{results[i].quantity}");
        }
        return true;
    }
    void OnGUI()
    {
        if(owner)GUI.Box(new Rect(Screen.width*.5f-105,Screen.height*.65f,210,28),"Carving   "+Progress.ToString("P0"));
    }

    void Start()
    {
        remainingCarves = maxCarves;
    }

    public void EnableCarving()
    {
        canCarve = true;
        Debug.Log("Carving enabled on " + gameObject.name);
    }

    public void Carve()
    {
        if(Hunted)return;
        if (!canCarve)
        {
            Debug.Log("Cannot carve yet.");
            return;
        }

        if (remainingCarves <= 0) return;

        remainingCarves--;

        Debug.Log("Carved! Loot gained.");
        AudioCuePlayer.PlayCarve(transform.position);

        if (lootPrefab != null)
        {
            Vector3 spawnPosition = lootSpawnPoint != null
     ? lootSpawnPoint.position
     : transform.position + new Vector3(0, 2f, 0);

            GameObject loot = Instantiate(lootPrefab, spawnPosition, Quaternion.identity);

            Rigidbody rb = loot.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.AddForce(new Vector3(Random.Range(-1.2f, 1.2f), 2.5f, Random.Range(-1.2f, 1.2f)), ForceMode.Impulse);
            }
        }

        if (remainingCarves <= 0)
        {
            Destroy(gameObject);
        }
    }
}
