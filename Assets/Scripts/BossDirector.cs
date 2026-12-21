using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase VIII+ item 98: picks a boss's next ability from a table instead of a fixed loop.
// Every option says which phase it belongs to, the range it works at, its cooldown and its recovery. The director
// weighs range fit, how recently each was used, how many hazards are already out, and party size; it refuses an
// ultimate twice in a row and forces a longer breath after a run of abilities. Nothing here is Sovereign-specific.
public sealed class BossDirector
{
    public sealed class Option
    {
        public string id;
        public int phase=2;
        public float min,max=99,cooldown=6,weight=1,recovery=.7f;
        // Leaves something on the floor that outlives the swing.
        public bool hazard;
        // How many floor hazards one use leaves, so the cap is never overshot by a single ability.
        public int adds=1;
        public bool ultimate;
        // Only worth choosing when more than one player is present.
        public bool party;
    }
    public readonly List<Option> options=new();
    public int maxHazards=4;
    public int burst=3;
    public float breath=1.6f;
    readonly Dictionary<string,float> ready=new();
    readonly List<string> recent=new();
    readonly Dictionary<Health,int> aimed=new();
    int run;
    public string Last=>recent.Count>0?recent[^1]:"";
    public IReadOnlyList<string> Recent=>recent;
    public int Chosen {get;private set;}
    // Seconds the boss should wait after the chosen ability finishes.
    public float Recovery {get;private set;}
    public Option Add(string id,int phase,float min,float max,float cooldown,float weight,float recovery=.7f)
    {
        var o=new Option{id=id,phase=phase,min=min,max=max,cooldown=cooldown,weight=weight,recovery=recovery};
        options.Add(o);return o;
    }
    public bool Ready(string id)=>!ready.TryGetValue(id,out var t) || Time.time>=t;
    // Written down as chosen without being weighed: a scripted first move.
    public void Note(string id,float cooldown){ready[id]=Time.time+cooldown;Remember(id);}
    void Remember(string id){recent.Add(id);if(recent.Count>4)recent.RemoveAt(0);run++;}
    // allow: whether an option can be done at all from here. lean: how much more or less it suits this moment.
    public Option Choose(int phase,float distance,int hazards,int party,System.Func<Option,bool> allow=null,System.Func<Option,float> lean=null)
    {
        Option best=null;float top=0;
        bool lastUltimate=recent.Count>0 && options.Any(o=>o.id==recent[^1] && o.ultimate);
        foreach(var o in options)
        {
            if(o.phase!=phase && o.phase!=0 || distance<o.min || distance>o.max || !Ready(o.id))continue;
            if(o.hazard && hazards+Mathf.Max(1,o.adds)>maxHazards)continue;
            if(o.ultimate && lastUltimate)continue;
            if(o.party && party<2)continue;
            if(allow!=null && !allow(o))continue;
            float score=o.weight;
            int seen=recent.LastIndexOf(o.id);
            if(seen>=0)score*=seen==recent.Count-1?.15f:.45f;
            if(o.hazard)score*=1-.2f*hazards;
            // Prefer options whose range this distance sits in the middle of.
            float mid=(o.min+Mathf.Min(o.max,24))*.5f,span=Mathf.Max(1,(Mathf.Min(o.max,24)-o.min)*.5f);
            score*=1.15f-.3f*Mathf.Clamp01(Mathf.Abs(distance-mid)/span);
            if(lean!=null)score*=lean(o);
            score*=Random.Range(.8f,1.2f);
            if(score>top){top=score;best=o;}
        }
        if(best==null)return null;
        Chosen++;
        ready[best.id]=Time.time+best.cooldown;
        Remember(best.id);
        Recovery=best.recovery;
        if(run>=burst){Recovery=Mathf.Max(Recovery,breath);run=0;}
        return best;
    }
    // Who to aim at: the living player aimed at least so far, nearer ones breaking ties.
    public Health Aim(Vector3 from,IEnumerable<Health> players)
    {
        Health best=null;float top=float.PositiveInfinity;
        foreach(var h in players)
        {
            if(!h || h.IsDead)continue;
            aimed.TryGetValue(h,out int n);
            float score=n*6+Vector3.Distance(from,h.transform.position);
            if(score<top){top=score;best=h;}
        }
        if(best)aimed[best]=aimed.TryGetValue(best,out int m)?m+1:1;
        return best;
    }
    public int AimedAt(Health h)=>aimed.TryGetValue(h,out int n)?n:0;
}
