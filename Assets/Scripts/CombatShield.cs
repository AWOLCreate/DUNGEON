using UnityEngine;

// Section 10, suitable shield: one hand blocks and bashes as before; braced in both hands (the off-hand grip, Shift + the
// grip key) the shield becomes a braced defence with its own set (MovesShieldBrace / MovesTowerBrace): a held stance and
// guard pose, a wider block arc, a steadier guard (the set's block effort and pressure), the shield's braced guard
// profile on its block share and a slower gait. The set's strikes are a deliberate shield charge: a short committed rush
// (ShieldBrace drives the body), posture pressure on contact, and the shield still covering the front while it runs.
// The main weapon is stowed while both hands are on the shield (HandGrip's off-hand path), so nothing else is swung.
public sealed partial class CombatController
{
    // The shield held in both hands right now, or null.
    public ItemDefinition BracedShield {get;private set;}
    public bool Braced=>BracedShield;
    // Guarding with a shield on the off arm (not braced in both hands): the shield is raised and the weapon kept ready,
    // so the pose (DungeonGait) raises the shield arm instead of putting the weapon up as a block.
    public bool ShieldGuarding=>Guarding && Shielded && !Braced;
    // A bow cannot guard (2026-12-21): with one in hand the guard key aims.
    public bool CannotGuard=>Weapon && Weapon.weapon==WeaponClass.Bow;
    // The braced profile of the shield (guard and gait), read once per gear change.
    GripProfile braceProfile;
    static ItemDefinition BraceOf(Inventory bag)
    {
        var off=bag?bag.Gear(GearSlot.OffHand):null;
        return off!=null && off.twoHands && !off.sheathed && Grips.Braceable(off.definition) && !bag.Broken(GearSlot.OffHand)?off.definition:null;
    }
    // Called by RefreshGear: the braced set replaces the bare-handed one while the shield is held in both hands.
    CombatMoveset BraceStyle(ItemDefinition shield)
    {
        BracedShield=shield;
        braceProfile=shield?Grips.Profile(shield,true):null;
        if(shield)ShieldBrace.Of(this);
        return shield && braceProfile!=null && braceProfile.moveset?braceProfile.moveset:null;
    }
    // Gait factor while braced (the profile's movement; GripTuning brace rows by default).
    float BraceMove=>Braced && braceProfile!=null && braceProfile.movement>0?braceProfile.movement:1;
    // The shield's block share is multiplied by its braced guard profile while it is raised in both hands.
    float BraceGuard=>Braced && braceProfile!=null && braceProfile.guard>0?braceProfile.guard:1;
    // A shield charge is a strike of the braced set.
    public static bool IsShieldCharge(AttackDefinition a)=>a!=null && a.id!=null && a.id.StartsWith("brace.");
    public bool ShieldCharging=>Braced && IsShieldCharge(Attack);
    // The shield's braced profile scales the charge's posture pressure (GripTuning brace rows by default).
    float ChargePressure=>ShieldCharging && braceProfile!=null && braceProfile.posture>0?braceProfile.posture:1;
    // While the charge runs the shield still covers the front (the guard rule of a deliberate charge).
    bool ShieldCovers=>ShieldCharging && Phase!=CombatPhase.Recovery;
    // Casting contract: CastingContext.Changed is raised on every change of what the hands hold or how (equip, unequip,
    // drop, break, grip, brace), once, from the gear refresh every such change goes through.
    string handSig;
    void NoteHands()
    {
        var m=bag?bag.Gear(GearSlot.MainHand):null;var o=bag?bag.Gear(GearSlot.OffHand):null;
        string Of(LootItemData i,GearSlot s)=>i==null?"-":$"{i.definition?.id}:{i.twoHands}:{i.sheathed}:{bag.Broken(s)}";
        var sig=Of(m,GearSlot.MainHand)+"|"+Of(o,GearSlot.OffHand);
        if(sig==handSig)return;
        bool first=handSig==null;handSig=sig;
        // A conduit that steers its projectiles (the orb) gets the steering watcher; it idles while nothing steers.
        if(!pawn && !GetComponent<OrbSteer>() && (m!=null && OrbSteer.Steers(m.definition,true) || o!=null && OrbSteer.Steers(o.definition,true) || m!=null && OrbSteer.Steers(m.definition,false) || o!=null && OrbSteer.Steers(o.definition,false)))OrbSteer.Of(this);
        if(!first)CastingContext.RaiseChanged(this);
    }
    // ShieldBrace's push: a velocity added to the body, decaying like any other impulse.
    public void Shove(Vector3 velocity){if(!pawn)impulse+=velocity;}
    // Ends what is left of a push along one direction (the shield charge stops on what it meets).
    public void StopShove(Vector3 along){float d=Vector3.Dot(impulse,along);if(d>0)impulse-=along*d;}
}
