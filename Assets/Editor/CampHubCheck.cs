using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase VIII+ items 101/102: the camp hub and its stations, in Play Mode in CampScene.
//   Unity -batchmode -executeMethod SkillsCheck.CampStations
public static partial class SkillsCheck
{
    public static void CampStations()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetString(Key,"hub");
        EditorApplication.EnterPlaymode();
    }
    static void HubShot(string name,Vector3 at,Vector3 look)
    {
        var cam=new GameObject("Observer").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=62;
        cam.transform.SetPositionAndRotation(at,Quaternion.LookRotation(look-at));
        CombatLabCheck.Capture(cam,"Hunt/Camp"+name,at,999,1);
        Object.Destroy(cam.gameObject);
    }
    static IEnumerator Hub()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var cc=p.GetComponent<CharacterController>();
        var fight=p.GetComponent<CombatController>();
        var life=p.GetComponent<Health>();
        var skills=p.GetComponent<SkillsPanel>();
        var pack=p.GetComponent<InventoryPanel>();
        void Put(Vector3 at){cc.enabled=false;p.transform.position=at+Vector3.up*.2f;cc.enabled=true;}
        for(int i=0;i<30;i++)yield return null;
        var hub=CampHub.Current;
        Ok(hub,"the camp hub is built");
        if(!hub)yield break;
        HubShot("Overview",new Vector3(9,11,-9),new Vector3(-2,0,5));
        HubShot("Stations",new Vector3(1.5f,2.6f,-6.5f),new Vector3(-1,1,2));
        HubShot("Yard",new Vector3(-3.5f,3.2f,5),new Vector3(-10,1,11));
        Ok(hub.Stations.Count==5 && System.Enum.GetValues(typeof(CampPost)).Cast<CampPost>().All(k=>hub.Stations.Count(s=>s.kind==k)==1),"five stations, one of each kind");
        Ok(ExpeditionTable.Current,"the Expedition Table still stands");
        var spots=hub.Stations.Select(s=>s.transform.position).Append(ExpeditionTable.Current.transform.position).ToList();
        float nearest=99;
        for(int i=0;i<spots.Count;i++)for(int j=i+1;j<spots.Count;j++)nearest=Mathf.Min(nearest,Vector3.Distance(spots[i],spots[j]));
        Ok(nearest>2,$"stations stand apart ({nearest:F1} m at the closest)");
        Ok(hub.Stations.All(s=>!string.IsNullOrEmpty(s.GetPromptText()) && s.GetPromptText().StartsWith("Click")),"every station explains itself when looked at");
        // Reaching each station on foot: a clear line from the spawn side at chest height hits the station itself.
        foreach(var s in hub.Stations)
        {
            var box=s.GetComponent<BoxCollider>();
            var target=s.transform.TransformPoint(box.center);
            var from=Vector3.MoveTowards(target,new Vector3(0,target.y,2),2.2f);from.y=1.5f;
            bool seen=Physics.Raycast(from,(target-from).normalized,out var hit,3.2f,~0,QueryTriggerInteraction.Ignore) && hit.collider==box;
            Ok(seen,$"{s.title} can be clicked from {Vector3.Distance(from,target):F1} m");
        }

        // The camp cannot be walked off.
        Ok(hub.Walls==4,"four palisade walls");
        foreach(var dir in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right,new Vector3(1,0,1).normalized,new Vector3(-1,0,-1).normalized})
        {
            Put(new Vector3(0,0,-.6f));
            yield return null;
            for(int i=0;i<140;i++){cc.Move(dir*.3f+Vector3.down*.05f);if(i%20==0)yield return null;}
            for(int i=0;i<15;i++)yield return null;
            var at=p.transform.position;
            bool inside=Mathf.Abs(at.x-CampHub.Centre.x)<CampHub.Extent.x && Mathf.Abs(at.z-CampHub.Centre.z)<CampHub.Extent.z && at.y>-.5f;
            Ok(inside,$"walking {dir} stops inside the camp at {at}");
        }
        Put(new Vector3(10.5f,0,-6));
        for(int i=0;i<25;i++)yield return null;
        Ok(cc.isGrounded && Mathf.Abs(p.transform.position.y)<.35f,$"there is ground beyond the old platform ({p.transform.position.y:F2})");

        // Stations open the right pages.
        CampStation Post(CampPost k)=>hub.Stations.First(s=>s.kind==k);
        Put(new Vector3(0,0,-.6f));
        for(int i=0;i<10;i++)yield return null;
        Post(CampPost.Muster).Press(p);yield return null;
        Ok(skills.IsOpen && CharacterSkills.Preset==StartingPreset.None,"the Muster Roll opens the preset choice for a new character");
        CharacterSkills.ChoosePreset(StartingPreset.Knight,p.GetComponent<Inventory>(),out var said);
        skills.Close();yield return null;
        Ok(Post(CampPost.Muster).GetPromptText().Contains("Knight"),$"after choosing, the Muster Roll names the preset ({said})");
        Post(CampPost.Muster).Press(p);yield return null;
        Ok(skills.IsOpen,"and opens the character sheet");
        skills.Close();yield return null;
        Post(CampPost.Tome).Press(p);yield return null;
        Ok(skills.IsOpen,"the Campaign Tome opens Skills & Magic");
        skills.Close();yield return null;
        Ok(!fight.MenuOpen,"closing frees the controls");
        Post(CampPost.Quartermaster).Press(p);yield return null;
        Ok(fight.MenuOpen && !skills.IsOpen,"the Quartermaster's Chest opens the pack");
        pack.Close();yield return null;
        Post(CampPost.Bell).Press(p);yield return null;
        Ok(ExpeditionTable.Reading,"alone, the Muster Bell goes straight to the expedition map");
        pack.Close();yield return null;
        Ok(DungeonParty.RosterText.Contains("solo"),$"the roll lists the lone player ({DungeonParty.RosterText})");

        // Striking dummy: a real swing, a number, and it is whole again.
        var dummy=hub.Dummy;
        var dummyLife=dummy.GetComponent<Health>();
        var stand=dummy.transform.position+Vector3.back*1.05f;
        Put(stand);
        p.transform.rotation=Quaternion.LookRotation(Vector3.forward);
        for(int i=0;i<8;i++)yield return null;
        fight.Request(false);
        for(int i=0;i<60 && dummy.Hits==0;i++)yield return null;
        Ok(dummy.Hits==1 && dummy.Last>0,$"a real strike lands on the dummy ({dummy.Last} damage)");
        yield return null;yield return null;
        Ok(dummyLife.CurrentHealth==dummyLife.maxHealth && !dummyLife.IsDead,"the dummy is whole again at once");
        HubShot("Dummy",stand+new Vector3(2.2f,1.9f,-2.4f),dummy.transform.position+Vector3.up);
        for(int i=0;i<40;i++)yield return null;

        // Sparring.
        life.RestoreFullHealth();
        int loot=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Length;
        Put(CampHub.YardCentre+new Vector3(3,0,0));
        for(int i=0;i<5;i++)yield return null;
        Ok(!CampHub.Sparring && hub.Next==Tribe.Scavenger,"no bout until the bell is rung");
        life.TakeDamage(Mathf.CeilToInt(life.maxHealth*.6f));
        Ok(!hub.Ring() && !hub.BoutActive,$"a badly hurt player cannot start a bout ({hub.LastBout})");
        life.RestoreFullHealth();
        life.TakeDamage(10);
        int before=life.CurrentHealth;
        Post(CampPost.Sparring).Press(p);
        for(int i=0;i<4;i++)yield return null;
        var partner=hub.Pack.FirstOrDefault();
        Ok(hub.BoutActive && partner && partner.data.tribe==Tribe.Scavenger && partner.GetComponent<Carvable>().Barren,"the Sparring Bell calls a Scavenger with nothing to harvest");
        Ok(CampHub.Sparring,"abilities are allowed during a bout");
        Ok(partner && UnityEngine.AI.NavMesh.SamplePosition(partner.transform.position,out _,.6f,UnityEngine.AI.NavMesh.AllAreas),"the partner stands on walkable ground");
        // Let it fight: it should come for the player and land something or be guarded.
        float gap0=partner?Vector3.Distance(partner.transform.position,p.transform.position):0,gap=gap0;int lowest=before;
        for(int i=0;i<420 && hub.BoutActive && life.CurrentHealth==before;i++)
        {
            if(partner)gap=Mathf.Min(gap,Vector3.Distance(partner.transform.position,p.transform.position));
            lowest=Mathf.Min(lowest,life.CurrentHealth);
            yield return null;
        }
        if(hub.BoutActive)HubShot("Bout",p.transform.position+new Vector3(3.2f,2.2f,-3.2f),p.transform.position+Vector3.up);
        Debug.Log($"SK hub bout gap {gap0:F1}->{gap:F1} hp {before}->{life.CurrentHealth}");
        Ok(gap<gap0-1 || life.CurrentHealth<before,"the partner closes in and fights");
        // Yield: wounds from sparring do not last.
        if(hub.BoutActive)life.TakeDamage(Mathf.Max(1,life.CurrentHealth-Mathf.FloorToInt(life.maxHealth*.4f)));
        for(int i=0;i<5;i++)yield return null;
        Ok(!hub.BoutActive && !partner,"dropping to 45% ends the bout and the partner leaves");
        Ok(life.CurrentHealth>=before-1 && life.CurrentHealth<=before && !life.IsDead,$"health is back to what it was when the bell rang ({before} -> {life.CurrentHealth})");
        // Winning.
        Ok(hub.Next==Tribe.Hound,"the next partner is a Hound");
        life.RestoreFullHealth();
        Ok(hub.Ring() && hub.BoutActive,"the bell starts the next bout");
        yield return null;
        var hound=hub.Pack.FirstOrDefault();
        Ok(hound && hound.data.tribe==Tribe.Hound,"a Hound answers");
        if(hound)hound.Life.TakeDamage(99999);
        for(int i=0;i<20;i++)yield return null;
        Ok(hound && hound.Life.IsDead && !hound.GetComponent<Carvable>().CanCarve && !hound.GetComponent<Carvable>().Begin(p),"a beaten partner cannot be carved");
        for(int i=0;i<150 && hub.BoutActive;i++)yield return null;
        Ok(!hub.BoutActive && hub.LastBout.StartsWith("Bout won"),$"beating the partner ends the bout ({hub.LastBout})");
        for(int i=0;i<10;i++)yield return null;
        Ok(Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Length==loot && !Object.FindObjectsByType<Carvable>(FindObjectsSortMode.None).Any(c=>c.CanCarve),"sparring leaves no loot and no carcass");
        Ok(hub.Ring() && hub.Pack.FirstOrDefault()?.data.tribe==Tribe.Brute,"then a Brute");
        Ok(hub.Ring() && !hub.BoutActive,"ringing during a bout ends it");
        for(int i=0;i<5;i++)yield return null;
        Ok(!CampHub.Sparring,"abilities are for the dungeon again once the yard is empty");
    }
}
