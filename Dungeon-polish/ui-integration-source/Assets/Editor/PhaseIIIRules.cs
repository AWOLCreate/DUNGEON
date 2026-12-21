using UnityEngine;
using StarterAssets;
using System.Collections;
using System.Linq;

public static partial class PhaseIIITest
{
    public static void DefenseLab()=>Begin("rules",PhaseIIIBuild.Court);
    static IEnumerator Rules()
    {
        mob=Pack().First();
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=new Vector3(0,1,-3);
        wall.transform.localScale=new Vector3(8,2.2f,.4f);
        Object.FindAnyObjectByType<HuntArena>().Select(0);
        for(int i=0;i<3;i++)yield return null;
        mob=Pack().First();
        bool walked=false,saw=false;
        for(int i=0;i<78;i++)
        {
            saw|=mob.Target!=null;
            walked|=mob.State==HuntState.Patrol && Vector3.Distance(mob.Origin,mob.transform.position)>.15f;
            yield return null;
        }
        Check(!saw && walked,"walked patrol without seeing through wall");
        // A patrol can turn away during the occlusion test. Put the player
        // inside the cone before testing the independent line-of-sight gate.
        mob.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(
            p.transform.position-mob.transform.position,Vector3.up));
        wall.SetActive(false);
        for(int i=0;i<21;i++)yield return null;
        Check(mob.Target && mob.Seen,"acquire");
        wall.SetActive(true);
        for(int i=0;i<13;i++)yield return null;
        Check(!mob.Seen && mob.State==HuntState.Investigate,"lost sight");
        for(int i=0;i<121;i++)yield return null;
        Check(!mob.Target,"leash after occlusion "+mob.State);
        wall.SetActive(false);
        mob.enabled=false;
        var actor=mob.transform;
        actor.position=p.transform.position+p.transform.forward*2.5f;
        var attack=new MonsterStrike{damage=9,id="test"};
        void Hit()=>hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,attack.id,"trial",9,0,0,attack));
        int before=hp.CurrentHealth;
        Vector3 front=actor.position;
        foreach(var pair in new[]{(GuardSector.High,Vector3.down),(GuardSector.Low,Vector3.up),
            (GuardSector.Left,p.transform.right),(GuardSector.Right,-p.transform.right)})
        {
            c.Guard(true,pair.Item1);
            Check(c.ResolveIncoming(5,front,0,0,true,pair.Item2)<5,"aligned "+pair.Item1);
            Check(c.ResolveIncoming(5,front,0,0,true,-pair.Item2)==5 && !c.Guarding,"opposing "+pair.Item1);
        }
        for(int i=0;i<23;i++)yield return null;
        c.SetGuardInput(true);
        Check(c.Deflecting,"guard edge opens");
        c.SetGuardInput(false);
        c.SetGuardInput(true);
        Check(c.Guarding && !c.Deflecting,"tap cannot refresh");
        for(int i=0;i<25;i++){c.SetGuardInput(true);yield return null;}
        Check(c.Guarding && !c.Deflecting,"held guard stays ordinary");
        c.SetGuardInput(false);
        Check(c.Guard(true),"empty hand");
        c.Guard(false);
        Hit();
        Check(hp.CurrentHealth==before-9 && !c.Deflecting,"released before impact");
        for(int i=0;i<23;i++)yield return null;
        c.Guard(true);
        for(int i=0;i<9;i++)yield return null;
        Hit();
        Check(hp.CurrentHealth<before-9 && hp.CurrentHealth>before-18 && !c.Deflecting,"early guard reduces damage");
        c.Guard(false);
        before=hp.CurrentHealth;
        for(int i=0;i<23;i++)yield return null;
        c.Guard(true);
        for(int i=0;i<3;i++)yield return null;
        actor.position=p.transform.position-p.transform.forward*2.5f;
        Hit();
        Check(hp.CurrentHealth==before-9,"rear hit");
        actor.position=p.transform.position+p.transform.forward*2.5f;
        for(int i=0;i<23;i++)yield return null;
        attack.defense=Defense.None;attack.blockable=false;
        c.Guard(true);
        for(int i=0;i<3;i++)yield return null;
        Hit();
        Check(hp.CurrentHealth==before-18,"unparryable");
        for(int i=0;i<23;i++)yield return null;
        attack.defense=Defense.WeaponOnly;attack.blockable=true;
        c.Guard(true);
        for(int i=0;i<3;i++)yield return null;
        Hit();
        Check(hp.CurrentHealth<before-18 && hp.CurrentHealth>before-27 && c.Deflections==0,"weapon-only cannot be deflected bare handed");
        c.Guard(false);
        before=hp.CurrentHealth;
        for(int i=0;i<23;i++)yield return null;
        var sword=Items().First(x=>x.definition && x.definition.weapon==WeaponClass.Sword);
        Check(bag.Collect(sword) && bag.Equip(0,GearSlot.MainHand) && !c.Guard(true),"draw lock");
        for(int i=0;i<12;i++)yield return null;
        var input=p.GetComponent<StarterAssetsInputs>();
        input.MoveInput(Vector2.right);
        var cam=p.playerCamera;
        var q=cam.transform.rotation;
        float lens=cam.fieldOfView;
        c.Guard(true);
        for(int i=0;i<3;i++)yield return null;
        Hit();
        Check(hp.CurrentHealth==before && c.Deflections==1 && Mathf.Abs(cam.fieldOfView-lens)<.01f &&
            Quaternion.Angle(q,cam.transform.rotation)<.1f,"moving sword defense and stable camera");
        input.MoveInput(Vector2.zero);
        Hit();
        Check(hp.CurrentHealth==before-9 && !c.Deflecting,"one attack consumed");
        for(int i=0;i<23;i++)yield return null;
        Check(bag.Unequip(0),"unequip");
        for(int i=0;i<12;i++)yield return null;
        attack.defense=Defense.Either;
        c.SetGuardInput(true);
        bool once=c.Deflecting;
        for(int i=0;i<3;i++)yield return null;
        Hit();
        Check(once && c.Deflections==2 && !c.Guard(true),"back to boxing");
        for(int i=0;i<9;i++)yield return null;
        Check(c.Guarding && !c.Deflecting && c.RiposteUntil>Time.time,"held after perfect returns to ordinary guard");
        c.SetGuardInput(false);
        c.Request(false);
        // Since M9 this press, made inside the riposte window, throws the riposte; its recovery arrives on its own clock.
        for(int i=0;i<20 && c.Phase!=CombatPhase.Recovery;i++)yield return null;
        Check(c.Phase==CombatPhase.Recovery && !c.Guard(true),"attack recovery");
        for(int i=0;i<16;i++)yield return null;
        hp.ReceiveHit(1,actor.position,1.2f);
        Check(c.Phase==CombatPhase.Stagger && !c.Guard(true),"stagger lock");
        for(int i=0;i<22;i++)yield return null;
        var motor=p.GetComponent<FirstPersonController>();
        motor.CrouchInput(true);
        for(int i=0;i<7;i++)yield return null;
        Check(motor.IsLow && !c.Guard(true),"low lock");
        motor.CrouchInput(false);
        input.MoveInput(Vector2.up); input.SprintInput(true);
        for(int i=0;i<26;i++)yield return null;
        motor.CrouchInput(true);yield return null;
        Check(motor.Sliding && !c.Guard(true),"slide lock");
        input.MoveInput(Vector2.zero);input.SprintInput(false);
        var pile=Object.Instantiate(Resources.Load<ItemDefinition>("Hunt/Thick").worldPrefab);
        pile.GetComponent<LootItem>().quantity=6;
        Check(!bag.Collect(pile.GetComponent<LootItem>()) && pile.activeSelf,"weight rejection");
        var ore=Resources.Load<ItemDefinition>("Hunt/Crude");
        Check(bag.AddItem(ore.Create(2)) && bag.AddItem(ore.Create(2)) && bag.items.Last().quantity==4,"material stack");
    }
}
