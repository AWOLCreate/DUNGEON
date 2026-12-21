using System.Collections.Generic;
using UnityEngine;

// Section 37, the corpse rule. A creature's body gives a harvest only if that individual lost health to damage a player
// (or something a player owns: a spell, an arrow, a summon, a wound that keeps ticking) dealt during its current life.
// Any positive applied amount counts; a miss, a block for nothing, standing near or watching it die does not.
//
// How the record is kept. Health raises Health.Lost(body, amount, dealer) for health actually lost, before death is
// processed, so the lethal blow is counted. KillCredit resolves the dealer to a player (Owner) and writes the amount on the
// body's own HarvestRight, the single authority Carvable asks, both when a carve begins and again when the reward is laid.
// The record belongs to one life: it is wiped when the body lives again after dying (Health.Revived after a death, or a
// pooled body switched back on), and never by healing.
[DisallowMultipleComponent]
public sealed class HarvestRight : MonoBehaviour
{
    // Which life of this body the numbers belong to (1 for the first).
    public int life=1;
    // Health lost this life to player-attributed damage, and to everything else.
    public int playerDamage,otherDamage;
    // Names for the audit trail and the population record: first player to draw blood, last dealer of any damage.
    public string firstBy="",lastBy="";
    // Whether the blow that killed it was a player's (not needed for the right; kept for reports).
    public bool playerKill;
    // The harvest has been laid: nothing can lay it twice.
    public bool granted;
    public bool Eligible=>playerDamage>0;
    Health body;
    bool died;
    void Awake()
    {
        body=GetComponent<Health>();
        if(!body)return;
        body.Died+=OnDied;body.Revived+=OnRevived;
    }
    void OnDestroy(){if(body){body.Died-=OnDied;body.Revived-=OnRevived;}}
    void OnDied(){died=true;}
    // Healed back to full while alive is the same life; only rising after a death is a new one.
    void OnRevived(){if(died)NewLife();}
    // A pooled body brought back: a body switched on again after it died starts clean.
    void OnEnable(){if(died && body && !body.IsDead)NewLife();}
    public void NewLife()
    {
        life++;playerDamage=otherDamage=0;firstBy=lastBy="";playerKill=false;granted=false;died=false;
        KillCredit.Cleared++;
    }
    // Section 37.13: the record as it was saved, for the same life of the same body.
    public void Restore(int savedLife,int player,int other,string first,string last,bool kill,bool given,bool dead)
    {
        life=savedLife;playerDamage=player;otherDamage=other;firstBy=first??"";lastBy=last??"";playerKill=kill;granted=given;died=dead;
    }
    internal void Note(int amount,Transform owner,Transform dealer,bool lethal)
    {
        if(owner)
        {
            playerDamage+=amount;
            if(firstBy.Length==0)firstBy=owner.name;
        }
        else otherDamage+=amount;
        lastBy=dealer?dealer.name:"environment";
        if(lethal)playerKill=owner;
    }
}


public static class KillCredit
{
    // Counters the trials read.
    public static int Credited {get;private set;}
    public static int Uncredited {get;private set;}
    public static int Refused {get;internal set;}
    public static int Cleared {get;internal set;}
    static readonly Dictionary<Health,(Transform who,float when)> recent=new();
    static bool hooked;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){hooked=false;recent.Clear();Credited=Uncredited=Refused=Cleared=0;Hook();}
    static void Hook()
    {
        if(hooked)return;hooked=true;
        Health.Lost-=OnLost;Health.Lost+=OnLost;
    }
    // The player behind a dealer: the player's own body or anything under it, or whatever a player owns. Null for creatures,
    // traps, hazards and anything nobody owns.
    public static Transform Owner(Transform dealer)
    {
        // A trap's blow is the world's, whoever armed or tripped it (TrapDamage.PlayerCredit is always false).
        if(!dealer || TrapDamage.Current!=null)return null;
        var p=dealer.GetComponentInParent<PlayerAttack>();
        if(p)return p.transform;
        var mark=dealer.GetComponentInParent<PlayerOwned>();
        if(mark && mark.owner)return Owner(mark.owner)??mark.owner;
        return null;
    }
    static void OnLost(Health body,int amount,Transform dealer)
    {
        if(!body || amount<=0 || DungeonParty.Guest)return;
        // Only bodies that can be carved keep a record.
        if(!body.TryGetComponent<MonsterBrain>(out _) && !body.TryGetComponent<Carvable>(out _) && !body.TryGetComponent<KistaSovereign>(out _))return;
        var owner=Owner(dealer);
        if(!body.TryGetComponent<HarvestRight>(out var right))right=body.gameObject.AddComponent<HarvestRight>();
        right.Note(amount,owner,dealer,body.CurrentHealth<=0);
        if(owner){Credited++;recent[body]=(owner,Time.time);}
        else Uncredited++;
        if(recent.Count>256)Prune();
    }
    static void Prune()
    {
        var gone=new List<Health>();
        foreach(var k in recent)if(!k.Key || Time.time-k.Value.when>5)gone.Add(k.Key);
        foreach(var k in gone)recent.Remove(k);
    }
    // The player whose blow took health from this body within the last second: a wound that blow opened is theirs.
    public static Transform RecentStriker(Health body)
    {
        Hook();
        return body && recent.TryGetValue(body,out var r) && r.who && Time.time-r.when<=1?r.who:null;
    }
    public static HarvestRight Of(Component body)
    {
        if(!body)return null;
        var h=body as Health??body.GetComponentInParent<Health>();
        return h && h.TryGetComponent<HarvestRight>(out var r)?r:null;
    }
    // The one question the reward source asks.
    public static bool Eligible(Component body){var r=Of(body);return r && r.Eligible;}
    public static int PlayerDamage(Component body){var r=Of(body);return r?r.playerDamage:0;}
    // A pooled body about to be used again.
    public static void NewLife(Component body){var r=Of(body);if(r)r.NewLife();}
    // Scope for a player-owned device that damages without a blow (TakeDamage): using(KillCredit.By(owner)){...}
    public readonly struct Scope:System.IDisposable
    {
        readonly Transform outer;
        public Scope(Transform dealer){outer=Health.Dealer;Health.Dealer=dealer;}
        public void Dispose(){Health.Dealer=outer;}
    }
    public static Scope By(Transform dealer)=>new(dealer);
    // The same for damage that must never be credited whatever is around it (a trap springing inside someone's blow).
    public static Scope Environment()=>new(null);
}
