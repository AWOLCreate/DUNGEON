using UnityEngine;
using System.Collections;
using System.Linq;
using UnityEditor;
using Object=UnityEngine.Object;

public static partial class PhaseIIITest
{
    public static void Elevation()=>Begin("elevation",PhaseIIIBuild.Court);
    static IEnumerator ElevationRun()
    {
        foreach(var actor in Pack())actor.gameObject.SetActive(false);
        foreach(var nest in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))nest.enabled=false;
        var ctrl=p.GetComponent<CharacterController>();
        ctrl.enabled=false;
        p.transform.SetPositionAndRotation(new Vector3(0,.14f,-5),Quaternion.identity);
        ctrl.enabled=true;
        var look=p.playerCamera.transform.parent;
        var cam=p.GetComponent<ThirdPersonAnimationTest>();
        var motor=p.GetComponent<StarterAssets.FirstPersonController>();
        Check(bag.Collect(Items().First(x=>x.definition && x.definition.weapon==WeaponClass.Sword)),"collect");
        yield return null;
        motor.enabled=false;
        cam.SetThirdPerson(true);
        foreach(bool blade in new[]{false,true})
        {
            if(blade)Check(bag.Equip(0,GearSlot.MainHand),"draw");
            for(int i=0;i<14;i++)yield return null;
            var origin=p.transform.position;
            mob=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Hound").prefab,new Vector3(0,0,origin.z+(blade?1.65f:1.26f)),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
            yield return null;
            mob.enabled=false;
            look.localRotation=Quaternion.Euler(38,0,0);
            int health0=mob.Life.CurrentHealth;
            Check(c.Request(false),"attack");
            int f=0;
            while(c.Attack!=null)
            {
                Snap((blade?"Sword":"Fist")+(f++).ToString("D2"),1.28f);
                yield return null;
            }
            Debug.Log("IV aim "+blade+" damage "+(health0-mob.Life.CurrentHealth));
            Check(health0>mob.Life.CurrentHealth,"low hit");
            mob.gameObject.SetActive(false);
        }
    }
}
