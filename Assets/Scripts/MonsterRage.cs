using UnityEngine;

// Phase IX section 16, the Grave Brute's last two behaviours.
// Rage: badly hurt (30% health or less), a Brute roars once. For the roar it starts no blow, an opening for a careful
// player to step back, bind a wound or line up a heavy one. After it, it comes faster and strikes again sooner, and
// its blows land harder. It is telegraphed (the roar, the shout every creature nearby hears) and it never stacks.
// Hoard: a Brute's den in Kista keeps the room's richest spoil as its hoard. Taking the hoard from under it, the
// Brute forgets its ground: it comes for the thief as far as its leash allows, as if it had been struck. Leaving the
// hoard alone, or killing the Brute first, is the safe way to have it.
public sealed partial class MonsterBrain
{
    public static bool Raging=true;
    public static float RageAt=.3f,RageRoar=1.2f,RageSpeed=1.2f,RageCooldown=.6f,RageDamage=1.2f;
    public bool Enraged {get;private set;}
    public float EnragedAt {get;private set;}=-1;
    public int Rages {get;private set;}
    // The hoard this creature guards (KistaWorld gives a Brute's den one) and where it lay.
    public LootItem Hoard;
    Vector3 hoardSpot;bool hoardSet;
    public int HoardsTaken {get;private set;}
    bool Roaring=>Enraged && Time.time-EnragedAt<RageRoar;
    float RageSpeedFactor=>Enraged && !Roaring?RageSpeed:1;
    float RageCooldownFactor=>Enraged?RageCooldown:1;
    float RageDamageFactor=>Enraged?RageDamage:1;
    void TemperTick()
    {
        if(Life.IsDead)return;
        if(Raging && !Enraged && data.tribe==Tribe.Brute && Life.CurrentHealth>0 && Life.CurrentHealth<=Life.maxHealth*RageAt)
        {
            Enraged=true;EnragedAt=Time.time;Rages++;
            Voice("Alert",.75f);
            Stimulus.Emit(Eye,transform,NoiseKind.Shout);
            // The roar: no new blow until it is over.
            if(data.attacks!=null)foreach(var a in data.attacks)if(a!=null)reuse[a]=Mathf.Max(reuse.TryGetValue(a,out var until)?until:0,Time.time+RageRoar);
        }
        if(Hoard && !hoardSet){hoardSpot=Hoard.transform.position;hoardSet=true;}
        if(hoardSet && (!Hoard || Hoard.Claimed || (Hoard.transform.position-hoardSpot).sqrMagnitude>2.5f*2.5f))
        {
            hoardSet=false;Hoard=null;HoardsTaken++;
            Health thief=null;float best=30*30;
            foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude))
                if(p.TryGetComponent<Health>(out var h) && !h.IsDead && (p.transform.position-hoardSpot).sqrMagnitude<best){best=(p.transform.position-hoardSpot).sqrMagnitude;thief=h;}
            if(thief)
            {
                Choose(thief,8);Seen=true;Provoked=true;stung=true;warned=true;
                Voice("Alert",.7f);
                Stimulus.Emit(Eye,transform,NoiseKind.Shout);
                if(State!=HuntState.Pursue && !Committed)Enter(HuntState.Pursue);
            }
        }
    }
}
