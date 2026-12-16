using System.Linq;
using UnityEngine;

// F6, development builds and the editor only. Everything here works on a separate sandbox character:
// entering the sandbox switches the game to another save slot, so nothing granted here reaches the real character.
public sealed class SkillDebugPanel : MonoBehaviour
{
    public static bool Allowed=>Debug.isDebugBuild;
    bool open;
    Vector2 scroll;
    string said="";
    string lastCampaign;
    int shardIndex;
    CombatController combat;
    AbilityCaster caster;
    Inventory bag;
    public bool IsOpen=>open;
    public string Said=>said;

    void Awake()
    {
        combat=GetComponent<CombatController>();caster=GetComponent<AbilityCaster>();bag=GetComponent<Inventory>();
        if(!Allowed)enabled=false;
    }
    void OnDestroy()
    {
        // Never leave the game reading the sandbox once the player is gone.
        if(CharacterSkills.Sandbox)CharacterSkills.UseStore(CharacterSkills.ProductionKey);
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.F6) && !ExpeditionTable.Reading)open=!open;   // F6 at the expedition table is its rank toggle
        if(open)Cursor.lockState=CursorLockMode.None;
    }

    public void EnterSandbox()
    {
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);
        said="Sandbox character. Nothing here touches your real one.";
    }
    public void LeaveSandbox()
    {
        CharacterSkills.UseStore(CharacterSkills.ProductionKey);
        said="Back to the real character.";
    }
    public void ClearSandbox()
    {
        if(!CharacterSkills.Sandbox)return;
        CharacterSkills.ResetCharacter();
        said="Sandbox character cleared.";
    }
    public void LearnAll()
    {
        if(!CharacterSkills.Sandbox)return;
        if(CharacterSkills.Preset==StartingPreset.None)CharacterSkills.ChoosePreset(StartingPreset.Mage,null,out _);
        foreach(var a in AbilityLibrary.All)if(a.unavailable==null)CharacterSkills.Learn(a.id,out _);
        said="Every available ability learned.";
    }
    public void Learn(AbilityDefinition a)
    {
        if(!CharacterSkills.Sandbox)return;
        if(CharacterSkills.Preset==StartingPreset.None)CharacterSkills.ChoosePreset(StartingPreset.Mage,null,out _);
        CharacterSkills.Learn(a.id,out _);
        said="Learned "+a.displayName;
    }
    public void Refill()
    {
        if(combat)combat.RefillReserves();
        if(caster)caster.ResetCooldowns();
        said="Stamina and mana full, cooldowns reset.";
    }
    public void GrantPoints(int n)
    {
        if(!CharacterSkills.Sandbox)return;
        CharacterSkills.AwardCampaign("debug-"+System.Guid.NewGuid().ToString("N"),n,out said);
    }
    public void SimulateCampaign()
    {
        if(!CharacterSkills.Sandbox)return;
        lastCampaign="debug-campaign-"+System.Guid.NewGuid().ToString("N");
        CharacterSkills.AwardCampaign(lastCampaign,CharacterProgress.CampaignReward,out said);
    }
    public bool RepeatCampaign()
    {
        if(!CharacterSkills.Sandbox || lastCampaign==null){said="Simulate a campaign first.";return false;}
        bool granted=CharacterSkills.AwardCampaign(lastCampaign,CharacterProgress.CampaignReward,out said);
        said=(granted?"BUG: rewarded twice. ":"Refused as expected: ")+said;
        return granted;
    }
    public GameObject SpawnShard()
    {
        var all=SkillShards.All;
        if(all.Count==0){said="No shard items found.";return null;}
        var def=all[shardIndex++%all.Count];
        if(!def.worldPrefab){said="Shard has no world prefab.";return null;}
        var at=transform.position+transform.forward*1.4f+Vector3.up*.8f;
        var drop=Instantiate(def.worldPrefab,at,Quaternion.identity);
        drop.name="debug shard "+def.displayName;
        drop.GetComponent<LootItem>().SetData(def.Create());
        said="Spawned "+def.displayName;
        return drop;
    }
    // What each equipped ability needs, and whether it is met right now.
    string Requirements()=>string.Join("\n",Enumerable.Range(0,CharacterSkills.Slots).Select(i=>
    {
        var a=AbilityLibrary.Get(CharacterSkills.Slot(i));
        if(a==null)return $"{i+1}: empty";
        string why=caster?caster.Unusable(a):null;
        return $"{i+1}: {a.displayName} needs {a.Requirement}: {why??"ready"}";
    }));

    void OnGUI()
    {
        if(!open)return;
        GUILayout.BeginArea(new Rect(Screen.width-390,60,370,Mathf.Min(640,Screen.height-80)),GUI.skin.box);
        GUILayout.Label("<b>Skill & progression debug (F6)</b>");
        GUILayout.Label(CharacterSkills.Sandbox?"Using the SANDBOX character":"Using the REAL character: grants are off");
        if(!CharacterSkills.Sandbox){if(GUILayout.Button("Enter sandbox"))EnterSandbox();}
        else
        {
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Leave sandbox"))LeaveSandbox();
            if(GUILayout.Button("Clear sandbox"))ClearSandbox();
            GUILayout.EndHorizontal();
        }
        GUILayout.Label($"Preset {CharacterSkills.Preset}   points {CharacterProgress.Unspent} unspent / {CharacterProgress.Earned} earned");
        if(GUILayout.Button("Refill stamina and mana, reset cooldowns"))Refill();
        if(GUILayout.Button("Spawn the next Skill Shard in front"))SpawnShard();
        GUI.enabled=CharacterSkills.Sandbox;
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("+5 points"))GrantPoints(5);
        if(GUILayout.Button("Simulate campaign"))SimulateCampaign();
        if(GUILayout.Button("Repeat it"))RepeatCampaign();
        GUILayout.EndHorizontal();
        if(GUILayout.Button("Learn every ability"))LearnAll();
        scroll=GUILayout.BeginScrollView(scroll,GUILayout.Height(190));
        foreach(var a in AbilityLibrary.All)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{a.displayName} ({a.category}, {a.price}g)",GUILayout.Width(250));
            GUI.enabled=CharacterSkills.Sandbox && a.unavailable==null && !CharacterSkills.Knows(a.id);
            if(GUILayout.Button(CharacterSkills.Knows(a.id)?"known":"learn"))Learn(a);
            GUI.enabled=CharacterSkills.Sandbox;
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        GUI.enabled=true;
        GUILayout.Label("Equipment requirements:\n"+Requirements());
        GUILayout.Label(said);
        GUILayout.EndArea();
    }
}
