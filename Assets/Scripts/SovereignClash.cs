using UnityEngine;

// A weapon that meets the Sovereign's own swing. The rule is the one creatures use (CombatClash): the two moving weapons
// have to touch, once per swing, and the stronger blow goes on. His guardable cuts carry a clash strength in Regent.asset;
// a charged heavy can stop one, a light cut is thrown aside, and a blow that cannot be guarded cannot be met at all.
public sealed partial class CombatController
{
    internal static bool Meet(KistaSovereign king,Vector3 fromHand,Vector3 fromTip,Vector3 hand,Vector3 tip,out float weight)
    {
        weight=0;
        var rules=CombatTuning.Live;var blow=king.Attack;
        if(!rules.clashes || DungeonParty.Guest || blow==null || !blow.blockable || blow.clash<=0)return false;
        foreach(var body in RoyalHazard.Party())
        {
            if(!body.TryGetComponent<CombatController>(out var c) || c.Attack==null || c.Phase!=CombatPhase.Active || c.clashedSequence==c.Sequence ||
               c.Attack.ClashStrength<=0 || c.Contact.Struck(king.Life))continue;
            var apart=Vector3.ProjectOnPlane(king.transform.position-c.transform.position,Vector3.up);
            if(Vector3.Angle(c.transform.forward,apart)>rules.clashArc)continue;
            int n=c.Contact.Points(c.Attack,c.Weapon,edge);
            if(n==0)continue;
            float gap=Mathf.Min(Between(edge[0],edge[n-1],hand,tip,out var point),Between(edge[0],edge[n-1],(fromHand+hand)*.5f,(fromTip+tip)*.5f,out _));
            if(gap>c.Attack.radius+rules.clashReach+.14f)continue;
            c.clashedSequence=c.Sequence;
            float mine=c.ClashStrength,theirs=blow.clash;
            var result=Mathf.Abs(mine-theirs)<rules.clashMargin?ClashResult.Equal:mine>theirs?ClashResult.Won:ClashResult.Lost;
            c.Clashes++;c.LastClash=result;
            AudioCuePlayer.Play(c.Weapon?"ClashSteel":"ClashFist",point,Bus.Combat,.75f,false,18);RoyalVoice.Say("KingArmor",point,.5f*king.Weight,Bus.Combat,60);
            HuntCue.Burst(point,new Color(.75f,.92f,1),result==ClashResult.Lost?12:22,Vector3.up*.3f);
            c.WearWeapon(rules.wearClash);c.Stop(rules.stopClash);
            c.Signal(result==ClashResult.Equal?"Clash":result==ClashResult.Won?"Clash won":"Overpowered");
            if(result!=ClashResult.Won)
            {
                c.Timed(CombatPhase.Recoil,result==ClashResult.Lost?rules.clashHeavyRecoil:rules.clashRecoil,c.Family+"Recoil");
                c.blocking=false;
            }
            if(result==ClashResult.Lost)continue;
            weight=result==ClashResult.Won?.9f:.55f;
            return true;
        }
        return false;
    }
}
