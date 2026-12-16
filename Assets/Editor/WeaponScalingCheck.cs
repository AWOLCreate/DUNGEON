using System.Collections;
using System.Linq;
using UnityEngine;

// Progression spec section 60: weapon scaling validation. Runs on a scratch character so the real one is never touched.
//   Unity -batchmode -executeMethod PhaseIIITest.Scaling     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Scaling()=>Begin("scaling",CombatLabBuild.Scene);
    const string ScalingStore="Dungeon.ScalingCheck.Character";
    static ItemDefinition Made(string name,int dmg,ScaleGrade s,ScaleGrade d,ScaleGrade i=ScaleGrade.None,ScaleGrade f=ScaleGrade.None)
    {
        var w=ScriptableObject.CreateInstance<ItemDefinition>();
        w.name=w.id=w.displayName=name;w.damage=dmg;w.weapon=WeaponClass.Sword;w.slot=GearSlot.MainHand;w.category=ItemKind.Weapon;
        w.scaled=true;w.strScale=s;w.dexScale=d;w.intScale=i;w.faithScale=f;
        return w;
    }
    static IEnumerator ScalingRun()
    {
        string was=CharacterSkills.StorageKey;
        PlayerPrefs.DeleteKey(ScalingStore);CharacterSkills.UseStore(ScalingStore);
        try{var run=ScalingSteps();while(run.MoveNext())yield return run.Current;}
        finally{PlayerPrefs.DeleteKey(ScalingStore);CharacterSkills.UseStore(was);}
    }
    static IEnumerator ScalingSteps()
    {
        // 4. The grades give the expected share.
        var want=new[]{(ScaleGrade.S,1f),(ScaleGrade.A,.85f),(ScaleGrade.B,.65f),(ScaleGrade.C,.45f),(ScaleGrade.D,.25f),(ScaleGrade.E,.10f),(ScaleGrade.None,0f)};
        Check(want.All(x=>Mathf.Approximately(WeaponScaling.Coefficient(x.Item1),x.Item2)),"grades S to E give 100, 85, 65, 45, 25 and 10 percent, None nothing");
        // The spec's worked example: a B/B longsword of 30 with +10 Strength and +6 Dexterity bonuses is 40.4.
        var longsword=Made("Test Longsword",30,ScaleGrade.B,ScaleGrade.B);
        var ex=WeaponScaling.Damage(longsword,10,6,0,0,30);
        Check(Mathf.Abs(ex.Total-40.4f)<.001f && Mathf.Abs(ex.str-6.5f)<.001f && Mathf.Abs(ex.dex-3.9f)<.001f,$"a B/B longsword of 30 with +10 STR and +6 DEX bonuses deals 40.4 ({ex.Total:0.000})");
        // 5. No grade, no contribution.
        var pure=Made("Test Greatsword",40,ScaleGrade.S,ScaleGrade.None);
        Check(WeaponScaling.Damage(pure,0,9,0,0,40).Total==40,"a weapon with no Dexterity scaling gets nothing from Dexterity");
        // 1, 2, 6. Strength and Dexterity swords answer to their own builds.
        var broad=Made("Test Broadsword",26,ScaleGrade.A,ScaleGrade.E);
        var katana=Made("Test Katana",26,ScaleGrade.D,ScaleGrade.A);
        float Str12=CharacterStats.PhysicalDamage(12),Dex12=CharacterStats.FinesseDamage(12);
        float bs=WeaponScaling.Damage(broad,Str12,0,0,0,26).Total,bd=WeaponScaling.Damage(broad,0,Dex12,0,0,26).Total;
        float ks=WeaponScaling.Damage(katana,Str12,0,0,0,26).Total,kd=WeaponScaling.Damage(katana,0,Dex12,0,0,26).Total;
        Check(bs>bd+5 && kd>ks+4 && bs>ks && kd>bd,$"a Strength sword rewards Strength and a Dexterity sword Dexterity (broadsword {bs:0.0}/{bd:0.0}, katana {ks:0.0}/{kd:0.0} for 12 STR/12 DEX)");
        // 3, 7, 8. A hybrid rewards a hybrid build, but does not beat a specialist at its own build.
        float H(int s,int d,ItemDefinition w)=>WeaponScaling.Damage(w,CharacterStats.PhysicalDamage(s),CharacterStats.FinesseDamage(d),0,0,w.damage).Total;
        var heavy=Made("Test Heavy",30,ScaleGrade.S,ScaleGrade.None);var finesse=Made("Test Fine",30,ScaleGrade.None,ScaleGrade.S);
        Check(H(6,6,longsword)>H(6,6,heavy) && H(6,6,longsword)>H(6,6,finesse),$"the longsword is best for a 6/6 hybrid ({H(6,6,longsword):0.0} against {H(6,6,heavy):0.0} and {H(6,6,finesse):0.0})");
        Check(H(12,0,heavy)>H(6,6,longsword) && H(0,12,finesse)>H(6,6,longsword)*0.95f && H(12,0,heavy)>H(12,0,longsword),
            $"a hybrid does not outdo a specialist with the same points (STR S {H(12,0,heavy):0.0}, DEX S {H(0,12,finesse):0.0}, hybrid {H(6,6,longsword):0.0})");
        // 12. Magic scaling is a flat curve of its own, never the ability percentage.
        var rune=Made("Test Runeblade",24,ScaleGrade.None,ScaleGrade.None,ScaleGrade.A);
        float inte=WeaponScaling.Damage(rune,0,0,40,0,24).intel;
        Check(inte>0 && inte<=WeaponScaling.MindCap && inte<CharacterStats.ArcanePower(40)*100*.5f,$"Intelligence adds flat damage on its own curve, not the +{CharacterStats.ArcanePower(40):P0} ability bonus ({inte:0.0} at 40 INT)");
        var staff=Resources.Load<ItemDefinition>("Loadout/Staff");
        Check(staff && WeaponScaling.Of(staff).intel!=ScaleGrade.None && staff.arcane>0,$"the staff scales with Intelligence and still strengthens arcane abilities ({WeaponScaling.Of(staff)}, +{staff.arcane:P0} arcane)");

        // 10, 11. In play: attributes and the weapon in hand change the damage combat uses, and the tooltip says the same.
        CharacterSkills.AwardCampaign("scaling-check",20,out _);
        yield return null;
        var sword=Resources.Load<ItemDefinition>("Loadout/Wayfarer");
        var dagger=Resources.Load<ItemDefinition>("Loadout/Dagger");
        bool Hold(ItemDefinition def)
        {
            if(!bag.items.Any(i=>i.definition==def && !i.equipped) && !bag.AddItem(def.Create()))return false;
            int at=bag.items.FindLastIndex(i=>i.definition==def);
            return at>=0 && bag.Equip(at,GearSlot.MainHand);
        }
        Check(Hold(sword),"the Wayfarer in hand");
        for(int i=0;i<5;i++)yield return null;
        float bare=c.AttributeDamage;
        CharacterSkills.Allocate(new[]{8,0,0,0,0,0,0},out _);
        for(int i=0;i<3;i++)yield return null;
        float strong=c.AttributeDamage;
        Check(strong>bare+5,$"more Strength raises the sword's damage in combat ({bare:0.0} to {strong:0.0})");
        string tip=WeaponScaling.Describe(sword);
        float tipTotal=WeaponScaling.ForCharacter(sword).Total;
        Check(Mathf.Abs(tipTotal-(sword.damage+c.AttributeDamage))<.01f && tip.Contains($"Total Damage: {tipTotal:0.0}"),$"the tooltip shows the damage combat uses ({tipTotal:0.0}; {tip.Replace("\n"," / ")})");
        // A change of weapon waits for the last one to settle.
        bool held=false;for(float until=Time.time+4;!held && Time.time<until;){held=Hold(dagger);if(!held)yield return null;}
        Check(held,"the Twin Fangs in hand");
        for(int i=0;i<5;i++)yield return null;
        float onDagger=c.AttributeDamage;
        Check(onDagger<strong*.5f,$"changing weapon changes the scaling: Strength does little for the daggers ({strong:0.0} on the sword, {onDagger:0.0} on the daggers)");
        CharacterSkills.Allocate(new[]{0,8,0,0,0,0,0},out _);
        for(int i=0;i<3;i++)yield return null;
        Check(c.AttributeDamage>onDagger+4,$"Dexterity raises the daggers' damage ({onDagger:0.0} to {c.AttributeDamage:0.0})");
    }
}
