using UnityEngine;
using System.Collections;
using System.Linq;
using StarterAssets;

public static partial class PhaseIIITest
{
    static IEnumerator RushChecks()
    {
        p.GetComponent<ThirdPersonAnimationTest>().SetThirdPerson(true);
        var input=p.GetComponent<StarterAssetsInputs>();
        var motor=p.GetComponent<CharacterController>();
        var sword=Object.FindObjectsByType<LootItem>().First(x=>x.definition && x.definition.weapon==WeaponClass.Sword);
        Check(bag.Collect(sword),"sword in pack");
        input.SprintInput(true);
        foreach(var stick in new[]{Vector2.zero,Vector2.down,Vector2.right})
        {
            PlacePlayer(new Vector3(-4,.13f,-6));
            input.MoveInput(stick);
            for(int i=0;i<15;i++)yield return null;
            // Sprint held without forward travel never rushes. Since M7 the feet choose a repositioning strike instead.
            string expected=stick==Vector2.zero?"Jab":stick==Vector2.down?"RetreatJab":"StepHookR";
            Check(c.Request(false) && !c.Rushing && c.Momentum==0 && c.Attack.clip==expected,"no forward momentum "+stick+" "+c.Attack?.clip);
            input.MoveInput(Vector2.zero);
            while(!c.CanInteract)yield return null;
        }
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=new Vector3(-4,1,-4);
        wall.transform.localScale=new Vector3(4,3,.25f);
        PlacePlayer(new Vector3(-4,.13f,-6));
        input.MoveInput(Vector2.up);
        for(int i=0;i<32;i++)yield return null;
        Check(motor.velocity.z<.2f && c.Request(false) && !c.Rushing,"wall does not confer momentum");
        input.MoveInput(Vector2.zero);
        wall.SetActive(false);
        while(!c.CanInteract)yield return null;
        foreach(var name in new[]{"Superman","Drive","RunCut","Lunge"})
        {
            if(name=="RunCut")Check(bag.Equip(0,GearSlot.MainHand),"equip");
            bool heavy=name=="Drive" || name=="Lunge";
            while(!c.CanInteract || c.Stamina<70)yield return null;
            PlacePlayer(new Vector3(0,.12f,-16));
            input.MoveInput(Vector2.up);
            for(int i=0;i<21;i++)yield return null;
            float before=c.Stamina;
            Check(c.Request(heavy) && c.Rushing && c.Attack.clip==name,"selected "+name+" velocity "+motor.velocity);
            var attack=c.Attack;
            if(attack==null)yield break;
            Check(c.Momentum>.8f && Mathf.Approximately(c.Stamina,before-attack.stamina),"measured velocity and single charge "+name);
            Check(DungeonGait.HasPose(c.DeepClip) && DungeonGait.HasPose(c.AimClip) && DungeonGait.HasPose("High_"+name),"aim bank "+name);
            int frame=0;
            float[] marks={.08f,.24f,.46f,.63f,.74f};
            bool chained=false;
            float activeSpeed=0;
            while(c.Attack==attack)
            {
                if(c.Phase==CombatPhase.Active)activeSpeed=Mathf.Max(activeSpeed,c.Momentum);
                if(frame<marks.Length && c.Progress>=marks[frame])
                {
                    var center=p.transform.position+Vector3.up*(c.Weapon?1.08f:.88f);
                    CombatLabCheck.Capture(p.playerCamera,"Hunt/"+name+frame,center,112,c.Weapon?1.4f:1.07f);
                    if(frame==2)CombatLabCheck.Capture(p.playerCamera,"Hunt/"+name+"Front",center,160,1.25f);
                    frame++;
                }
                if(!heavy && !chained && c.Progress>=.54f)chained=c.Request(false);
                yield return null;
            }
            Check(activeSpeed>0 && activeSpeed<=1,"contact speed bounded "+name+" "+activeSpeed);
            if(!heavy)Check(chained && c.ComboIndex==1 && !c.Rushing,"rush into combo "+name);
            input.MoveInput(Vector2.zero);
            while(!c.CanInteract)yield return null;
            while(c.Stamina<70)yield return null;
            PlacePlayer(new Vector3(0,.12f,-16));
            input.MoveInput(Vector2.up);
            for(int i=0;i<21;i++)yield return null;
            Check(c.Request(heavy) && c.Attack==attack,"repeat "+name);
            var dummy=new GameObject("Rush contact "+name);
            var target=dummy.AddComponent<Health>();
            target.ConfigureState(1000,1000,false);
            float duration=attack.duration/(c.Weapon?c.Weapon.speed:1);
            float offset=name=="Drive"?.45f:c.Weapon?1.21f:.75f;
            dummy.transform.position=p.transform.position+Vector3.up*.96f+
                p.transform.forward*(offset+6*attack.movement*duration*.42f);
            for(int j=0;j<2;j++)dummy.AddComponent<BoxCollider>().size=new Vector3(.72f,1.34f,.34f);
            Physics.SyncTransforms();
            int start=c.Confirmed;
            while(c.Attack!=null)yield return null;
            Check(c.Confirmed==start+1 && target.CurrentHealth<1000,"one hit across two colliders "+name+" damage "+(1000-target.CurrentHealth));
            dummy.SetActive(false);
            input.MoveInput(Vector2.zero);
            for(int j=0;j<15;j++)yield return null;
        }
        input.SprintInput(false);
    }
}
