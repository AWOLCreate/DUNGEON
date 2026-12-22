using System.Collections.Generic;
using UnityEngine;

// What a weapon does, by how it does it: an edge opens a line and throws a fan along the swing, a point drives a narrow jet, a
// weight crushes and throws everything out ("cut_", "stab_", "crush_" and what was struck). And the rest of a weapon's life: drawn,
// charged, met by another, turned by a guard, broken, loosed, and the end it puts to something (one for each family).
public static class FxArms
{
    static readonly Color Stone=new(.62f,.59f,.54f);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        ends.Clear();
        ExecutionLedger.Committed-=Committed;ExecutionLedger.Committed+=Committed;
        ExecutionLedger.Impacted-=Impacted;ExecutionLedger.Impacted+=Impacted;
    }
    public static string Way(AttackDefinition a,ItemDefinition w)
    {
        if(!w || CombatController.IsShieldCharge(a))return "crush_";
        if(w.weapon==WeaponClass.Bow || a!=null && a.direction==AttackDirection.Thrust)return "stab_";
        return w.weapon is WeaponClass.Mace or WeaponClass.Hammer?"crush_":"cut_";
    }
    static string Kind(string matter)=>matter switch{"stone"=>"hide","metal"=>"iron","wood"=>"timber","chitin"=>"shell",_=>matter};
    // A wound: it opens toward whoever struck, and along the way the blade was going.
    public static bool Wound(CombatController by,Health target,Vector3 at,Color tint,bool heavy)
    {
        if(!Fx.On)return false;
        string way=Way(by.Attack,by.Weapon),kind=Kind(CombatController.Matter(target));
        var f=by.transform.forward;var side=by.transform.right*(by.Attack!=null && by.Attack.direction==AttackDirection.Left?-1:by.Attack!=null && by.Attack.direction==AttackDirection.Right?1:Fx.R01()<.5f?-1:1);
        var to=way=="cut_"?side*.9f-f*.3f+Vector3.up*.2f:way=="stab_"?-f*.95f+side*.15f+Vector3.up*.22f:-f*.5f+Vector3.up*.35f;
        if(by.Attack!=null && by.Attack.direction==AttackDirection.High && way=="cut_")to=Vector3.down*.4f-f*.6f+side*.3f;
        return Fx.Play(way+kind,at,tint,to,heavy?1.3f:1,heavy?1.4f:1);
    }
    // The ground and the walls. True when it was drawn.
    public static bool Surface(string material,Vector3 at,Vector3 way,float size)=>material switch
    {
        "Metal"=>Fx.Play("metal",at,Stone,way,size),"Wood"=>Fx.Play("wood",at,Stone,way,size),
        "Dirt"=>Fx.Play("strike_earth",at,new Color(.50f,.40f,.29f),way,size),"Sand"=>Fx.Play("strike_sand",at,new Color(.80f,.68f,.46f),way,size),
        "Gravel"=>Fx.Play("strike_gravel",at,new Color(.56f,.54f,.50f),way,size),"Grass"=>Fx.Play("strike_grass",at,new Color(.34f,.46f,.18f),way,size),
        "Water"=>Fx.Play("strike_water",at,new Color(.62f,.75f,.85f),Vector3.up*.4f,size),_=>Fx.Play("stone",at,Stone,way,size)
    };
    public static bool Clash(Vector3 at,ClashResult r,Vector3 way)=>Fx.Play(r==ClashResult.Won?"clash_won":r==ClashResult.Lost?"clash_lost":"clash_even",at,r==ClashResult.Lost?new Color(1,.5f,.3f):new Color(1,.85f,.55f),way);
    public static bool Block(CombatController c,Vector3 dir)=>Fx.Play(c.Shielded || !c.Weapon?"block_shield":"block_blade",Guard(c,dir),new Color(1,.9f,.7f),dir*.8f+Vector3.up*.2f);
    public static void Broken(CombatController c,Vector3 dir)=>Fx.Play("guard_broken",Guard(c,dir),new Color(1,.35f,.2f),dir);
    // Between the eyes and what came at them, a little low, so that what comes next can still be seen.
    // On the guarding blade, where the player sees it: the sparks fly from the steel and not from the air below it.
    static Vector3 Guard(CombatController c,Vector3 dir)=>FxCast.Own(c,out var eye)?!c.Shielded && c.Weapon && c.Contact!=null && FirstPersonViewModel.OnBlade(c.Contact.Model,Mathf.Lerp(c.Weapon.sweepStart,c.Weapon.sweepEnd,.28f),out var steel)?eye.position+(steel-eye.position).normalized*.85f:eye.position+dir*.85f+Vector3.down*.3f:c.transform.position+Vector3.up*1.15f+dir*.5f;
    public static void Gather(CombatController c)
    {
        var e=Fx.On?Fx.Get("charge_gather"):null;if(e==null)return;
        for(int n=Fx.Owed(c,e.rate*(1+c.ChargeLevel*.6f));n>0;n--)Fx.Play(e.name,FxCast.Edge(c,Fx.R(.35f,1)),e.Tint);
    }
    public static void Charged(CombatController c,int level)=>Fx.Play(level>=2?"charge_full":"charge_half",FxCast.Edge(c,.7f),level>=2?new Color(1,.62f,.25f):new Color(1,.8f,.5f));
    public static void Drawn(CombatController c,bool away){if(c)Fx.Play(away?"sheathe":"draw_steel",FxCast.Edge(c,.5f),new Color(.85f,.92f,1));}
    public static void Snapped(Component who)=>Fx.Play("weapon_broken",FxCast.At("front",who),new Color(.85f,.85f,.9f),Vector3.up*.3f);
    public static void Feint(CombatController c)=>Fx.Play("feint",FxCast.At("front",c),new Color(.8f,.86f,1),c.transform.forward*.4f);
    // A heavy swing is felt on the floor: once, as it is let go.
    public static void Swung(CombatController c){if(c.Weapon && !c.Airborne)Fx.Play("swing_heavy",c.transform.position+Vector3.up*.05f+c.transform.forward*.6f,new Color(.6f,.56f,.5f));}
    public static void Opening(Transform foe,float height)=>Fx.Play("riposte_open",FxCast.Near(foe.position+Vector3.up*height*.62f,.5f),new Color(1,.9f,.6f));

    // ---- Finishing strikes
    static readonly Dictionary<CombatController,ExecutionFamily> ends=new();
    static void Committed(CombatController c,IExecutable t,ExecutionVariant v){if(!c)return;ends[c]=v.family;Fx.Play("finish_begin",FxCast.At("front",c),new Color(1,.86f,.6f),c.transform.forward);}
    static void Impacted(CombatController c,IExecutable t,int amount,bool killed)
    {
        if(!c || !ExecutionLedger.Exists(t))return;
        ends.TryGetValue(c,out var family);ends.Remove(c);
        var at=FxCast.Near(t.Core,t.Radius*.9f);var f=c.transform.forward;float size=Mathf.Clamp(t.Height/1.8f,.8f,1.6f);
        Fx.Play("finish_"+family,at,new Color(1,.86f,.6f),c.transform.right*(Fx.R01()<.5f?-.6f:.6f)-f*.5f+Vector3.up*.3f,size);
        if(killed)Fx.Play("finish_kill",at,new Color(1,.80f,.42f),default,size);
    }
}
