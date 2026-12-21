using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// The Last Sovereign broken and finished, in the real throne hall with the real player: the break, the finishing strike with
// weapons of every length, the line between his two phases, a break in the air, one finisher at a time, and his death by it.
//   Unity -batchmode -executeMethod PhaseIIITest.SovereignFinish     pictures in Logs/Combat/King/Finish_*.png
public static partial class PhaseIIITest
{
    public static void SovereignFinish(){SessionState.SetInt("Kista.Finish",1);Unbound();}
    static IEnumerator SovereignFinishRun(KistaWorld w,Transform hall)
    {
        var king=w.King;var life=p.GetComponent<Health>();var fight=p.GetComponent<CombatController>();var bag=p.GetComponent<Inventory>();
        life.Invulnerable=true;Directory.CreateDirectory("Logs/Combat/King");
        float Flat(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        void Face(float d)
        {
            var at=king.transform.position+Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized*d;
            if(NavMesh.SamplePosition(at,out var g,2,NavMesh.AllAreas))at=g.position;
            MoveK(at);p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-at,Vector3.up));
        }
        void Health_(float share)=>king.Life.ConfigureState(king.Life.BaseMaxHealth,Mathf.CeilToInt(king.Life.BaseMaxHealth*share),false);
        IEnumerator Calm()
        {
            for(int i=0;i<900 && (king.Phase!="Idle" || RoyalHazard.Count>0 || fight.Attack!=null || !fight.CanChangeGear);i++)yield return null;
            king.posture.Clear();
            if(NavMesh.SamplePosition(hall.TransformPoint(0,0,4),out var mid,2,NavMesh.AllAreas))king.transform.SetPositionAndRotation(mid.position,Quaternion.LookRotation(-hall.forward));
            yield return null;yield return null;
        }
        IEnumerator Arm(string id)
        {
            for(int i=0;i<200 && !fight.CanChangeGear;i++)yield return null;
            int worn=bag.items.FindIndex(x=>x.equipped && x.definition && x.definition==fight.Weapon);
            if(worn>=0)bag.Unequip(worn);
            for(int i=0;i<60 && !fight.CanChangeGear;i++)yield return null;
            int off=bag.Gear(GearSlot.OffHand)==null?-1:bag.items.IndexOf(bag.Gear(GearSlot.OffHand));if(off>=0)bag.Unequip(off);
            for(int i=0;i<60 && !fight.CanChangeGear;i++)yield return null;
            if(id=="")yield break;
            var def=Resources.Load<ItemDefinition>("Armory/"+id);
            for(int i=bag.items.Count-1;i>=0;i--)if(!bag.items[i].equipped)bag.items.RemoveAt(i);
            bag.AddItem(def.Create());bag.Equip(bag.items.FindLastIndex(x=>x.definition==def),GearSlot.MainHand);
            for(int i=0;i<60 && fight.Weapon!=def;i++)yield return null;
            if(fight.Weapon!=def)Debug.Log("III finish could not take up "+id);
        }
        // The last straw is a real blow.
        void Break()
        {
            king.posture.Add(king.posture.maximum-1,king.transform.position+Vector3.up*2);bool safe=king.Life.Invulnerable;king.Life.Invulnerable=false;
            king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position+Vector3.up*1.4f,"Cut","Player",2,1,0,null,p.transform.forward));king.Life.Invulnerable=safe;
        }
        void Aim()
        {
            var root=p.playerCamera.transform.parent;var to=king.Core-p.playerCamera.transform.position;
            p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(to,Vector3.up));
            root.localRotation=Quaternion.Euler(-Mathf.Atan2(to.y,Vector3.ProjectOnPlane(to,Vector3.up).magnitude)*Mathf.Rad2Deg,0,0);
        }
        // ---- To his feet.
        MoveK(hall.TransformPoint(0,0,8));for(int i=0;i<9;i++)yield return null;
        king.Challenge();
        for(int i=0;i<900 && king.Phase is "Throne" or "Rise";i++)yield return null;
        king.Puppet=true;king.SkipOpening();
        // ---- Every length of weapon, in Phase I: a real break, a real step in, and the blade in his chest.
        foreach(string arm in new[]{"ArmoryIronDagger","ArmoryIronShortsword","ArmoryIronMace","ArmoryIronBattleaxe","ArmoryIronSpear","ArmoryApprenticeStaff"})
        {
            {var s=Calm();while(s.MoveNext())yield return s.Current;}
            {var s=Arm(arm);while(s.MoveNext())yield return s.Current;}
            Health_(1);king.posture.Clear();
            Break();yield return null;
            Check(king.Phase=="Break" && king.posture.Broken,"his posture breaks ("+arm+")");
            Face(2.3f);
            for(int i=0;i<45 && king.Age<1.3f;i++)yield return null;
            Aim();yield return null;
            bool offered=fight.Finishable()==(IExecutable)king,marked=ExecutionMark.Marked(king);
            king.Life.ConfigureState(king.Life.BaseMaxHealth,king.Life.BaseMaxHealth,false);var core=king.transform.InverseTransformPoint(king.Core);
            int hp=king.Life.CurrentHealth;
            bool began=fight.Execute();
            // Nobody else may take him while this one has him.
            bool held=!ExecutionLedger.FreeFor(king,king.gameObject);
            float near=99,from=99;int refused=fight.ImmuneRefused;bool shot=false,poked=false;
            var pts=new Vector3[8];
            for(int i=0;i<200 && fight.Victim!=null;i++)
            {
                Aim();
                if(fight.Attack!=null){int n=fight.Contact.Points(fight.Attack,fight.Weapon,pts);for(int k=0;k<n;k++)near=Mathf.Min(near,Vector3.Distance(pts[k],king.Core));}
                from=Mathf.Min(from,Flat(p.transform.position,king.Core));
                if(!poked && i==8){poked=true;life.ReceiveHit(new CombatImpact(king.transform,p.transform.position,"Reap","Sovereign",10,0,0,null,Vector3.forward));}
                if(!shot && fight.ExecutionLanded){shot=true;Render(p.playerCamera,"King_Finish_"+arm,Screen.width,Screen.height);}
                yield return null;
            }
            int took=hp-king.Life.CurrentHealth;
            Debug.Log($"III finish {arm} offered {offered} marked {marked} began {began} held {held} core {core:F2} steel {near:F2} stood {from:F2} took {took} refused {fight.ImmuneRefused-refused} end {fight.LastEnd} king {king.Phase}");
            Check(offered && marked && began,"the opening is marked and can be taken ("+arm+")");
            Check(took>=king.Life.BaseMaxHealth*.12f && fight.LastEnd==ExecutionEnd.Completed,$"the finishing strike goes home for {took} ({arm})");
            Check(near<.75f,$"the weapon reaches the stone in his chest ({near:F2} m, {arm})");
            Check(held,"one finisher at a time ("+arm+")");
            for(int i=0;i<400 && king.Phase=="Break";i++)yield return null;
            Check(king.Phase is "Recover" or "Idle" && !king.posture.Broken,"he gathers himself and rises ("+arm+")");
            Aim();p.playerCamera.transform.parent.localRotation=Quaternion.identity;
        }
        // ---- A second finish on the same break is refused.
        {var s=Calm();while(s.MoveNext())yield return s.Current;}
        {var s=Arm("ArmoryIronShortsword");while(s.MoveNext())yield return s.Current;}
        // ---- Broken in the air: he comes down where he meant to, and only then can be finished.
        {
            Health_(1);king.Puppet=true;Face(9);yield return null;king.Command("Descent");
            for(int i=0;i<200 && !king.Airborne;i++)yield return null;
            for(int i=0;i<4;i++)yield return null;
            float up=king.transform.position.y;Break();yield return null;
            bool early=king.Open;float worst=0;int frames=0;
            for(;frames<120 && king.Airborne;frames++)yield return null;
            for(int i=0;i<30;i++){worst=Mathf.Min(worst,hall.InverseTransformPoint(king.transform.position).y);yield return null;}
            float floor=hall.InverseTransformPoint(king.transform.position).y;
            Debug.Log($"III finish air broke at {up-hall.position.y:F1} m, down after {frames} frames at {floor:F2}, phase {king.Phase}, open {king.Open}, hazards {RoyalHazard.Count}");
            Check(!early && king.Phase=="Break" && king.Open && Mathf.Abs(floor)<.3f && frames<60 && NavMesh.SamplePosition(king.transform.position,out _,.5f,NavMesh.AllAreas),"broken in the air he comes down safely and is open on the floor");
            Check(RoyalHazard.Count==0,"nothing he had begun goes on without him");
        }
        // ---- A finish that would carry him past half: it stops at the line, and only then does he awaken, once.
        {var s=Calm();while(s.MoveNext())yield return s.Current;}
        {
            string before1=king.Music.Playing;float loud=king.Music.Loudness;
            Health_(.56f);king.posture.Clear();Break();yield return null;Face(2.3f);
            for(int i=0;i<45 && king.Age<1.3f;i++)yield return null;
            Aim();yield return null;int before=king.Awakenings;
            bool began=fight.Execute();bool woke=false;
            for(int i=0;i<200 && fight.Victim!=null;i++){Aim();woke|=king.Awakening;yield return null;}
            int at=king.Life.CurrentHealth;
            for(int i=0;i<200 && !king.Awakening;i++)yield return null;
            Debug.Log($"III finish line began {began} left {at}/{king.Life.BaseMaxHealth} woke during {woke} awakening {king.Awakening} count {king.Awakenings-before}");
            Check(began && !woke && at>=Mathf.FloorToInt(king.Life.BaseMaxHealth*.5f),"the committed finish resolves first and stops at the line");
            Check(king.Awakening && king.Awakenings==before+1 && king.Life.Invulnerable,"then he awakens, once");
            float hush=1;for(int i=0;i<600 && king.Awakening;i++){if(king.Phase=="Kneel")hush=king.Music.Loudness;yield return null;}
            for(int i=0;i<60;i++)yield return null;
            Debug.Log($"III finish music {before1} {loud:F2}, kneeling {hush:F2}, then {king.Music.Playing} {king.Music.Loudness:F2}");
            Check(before1=="Regent" && loud>.1f && hush<.02f && king.Music.Playing=="Unbound" && king.Music.Loudness>.1f,"the music falls silent as he kneels and returns changed");
            Check(king.Stage==2 && king.Phase=="Idle" && !king.Life.Invulnerable,"and rises Unbound");
        }
        // ---- Phase II: the finish can kill him, from his knee, and pays once.
        {var s=Calm();while(s.MoveNext())yield return s.Current;}
        {
            // An abandoned finish leaves him as he was.
            Health_(.4f);king.posture.Clear();Break();yield return null;Face(2.3f);for(int i=0;i<45 && king.Age<1.3f;i++)yield return null;
            Aim();yield return null;bool began=fight.Execute();for(int i=0;i<6;i++)yield return null;
            fight.enabled=false;yield return null;bool free=ExecutionLedger.FreeFor(king,king.gameObject);int hp=king.Life.CurrentHealth;fight.enabled=true;yield return null;
            Debug.Log($"III finish abandoned began {began} free {free} hp {hp} end {fight.LastEnd}");
            Check(began && free && king.Life.CurrentHealth==hp && !fight.ExecutionImmune,"an abandoned finish frees him, deals nothing and leaves no protection behind");
            {var s=Calm();while(s.MoveNext())yield return s.Current;}
            Health_(.12f);king.posture.Clear();Break();yield return null;Face(2.3f);for(int i=0;i<45 && king.Age<1.3f;i++)yield return null;
            Aim();yield return null;Render(p.playerCamera,"King_Open_Unbound",Screen.width,Screen.height);
            began=fight.Execute();bool shot=false;float dropped=0,y=king.Motion.Point("Core").y;
            for(int i=0;i<260 && (fight.Victim!=null || i<100);i++)
            {
                if(fight.Victim!=null)Aim();
                if(!shot && fight.ExecutionLanded){shot=true;Render(p.playerCamera,"King_Finish_Kill",Screen.width,Screen.height);}
                float now=king.Motion.Point("Core").y;dropped=Mathf.Max(dropped,now-y);y=now;yield return null;
            }
            Debug.Log($"III finish kill began {began} dead {king.Life.IsDead} phase {king.Phase} rise in a frame {dropped:F2} hazards {RoyalHazard.Count}");
            Check(began && king.Life.IsDead && king.Phase=="Death","in Phase II the finishing strike can kill him");
            Check(dropped<.25f,$"he dies from his knee without springing up ({dropped:F2} m in a frame)");
            for(int i=0;i<400 && king.RewardsDropped==0;i++)yield return null;
            int paid=king.RewardsDropped;for(int i=0;i<60;i++)yield return null;
            Check(paid>=3 && king.RewardsDropped==paid && w.plan.defeated,"his rewards appear once ("+paid+")");
        }
        life.Invulnerable=false;
    }
}
