using System.Collections.Generic;
using UnityEngine;

// What a body feels: the ground under it, what has taken hold of it (every status has a moment it begins and a look while it
// lasts), its breath, its wounds and their mending, what it picks up, and what it learns.
public static class FxBody
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        AbilityMastery.LevelRaised-=Raised;AbilityMastery.LevelRaised+=Raised;
        GuildStanding.Promoted-=Promoted;GuildStanding.Promoted+=Promoted;
    }
    static Component Me=>DungeonParty.Local<PlayerAttack>();
    static void Raised(string id,int level){var a=AbilityLibrary.Get(id);if(Me)Feet("mastery_up",Me,a!=null?a.tint:Color.white);}
    static void Promoted(GuildStanding.Rank r){if(Me)Feet("promoted",Me,new Color(1,.82f,.35f));}
    public static void Learned(AbilityDefinition a){if(Me)Feet("skill_learned",Me,a!=null?a.tint:Color.white);}
    // A circle opens at the feet; the eyes of the one it opens round are above it.
    static void Feet(string name,Component who,Color tint)=>Fx.Play(name,who.transform.position+Vector3.up*.08f+FxCast.Flat(who.transform.forward)*(FxCast.Own(who,out _)?1.4f:0),tint);

    // ---- The ground
    static Color Ground(string m)=>m switch{"Dirt"=>new(.52f,.42f,.31f),"Gravel"=>new(.56f,.54f,.50f),"Wood"=>new(.66f,.54f,.40f),"Grass"=>new(.34f,.46f,.18f),"Metal"=>new(1,.75f,.4f),"Water"=>new(.62f,.75f,.85f),"Sand"=>new(.80f,.68f,.46f),_=>new(.60f,.57f,.52f)};
    public static bool Step(string material,Vector3 foot,Vector3 v,float speed)
    {
        // Only a run raises dust; water answers any foot.
        if(speed<=4 && material!="Water")return Fx.On;
        return Fx.Play("step_"+material,foot+Vector3.up*.02f,Ground(material),-v*.12f,speed>4?1:.75f);
    }
    public static bool Land(string material,Vector3 at,float fall)=>Fx.Play("land_"+material,at+Vector3.up*.05f,Ground(material),default,Mathf.Lerp(.55f,1.4f,Mathf.InverseLerp(1.65f,11,fall)),Mathf.Lerp(.4f,1.4f,Mathf.InverseLerp(1.65f,11,fall)));
    public static bool Slide(string material,Vector3 at,Vector3 forward)=>Fx.Play(material=="Water"?"slide_wet":material is "Dirt" or "Sand" or "Gravel" or "Grass"?"slide_loose":"slide_hard",at+Vector3.up*.04f,Ground(material),forward);
    public static void Jump(Vector3 at)=>Fx.Play("jump",at+Vector3.up*.04f,Ground("Stone"));
    public static void Dodge(Component who,Vector3 heading){if(Fx.On)Fx.Play("dodge",who.transform.position+Vector3.up*.06f,new Color(.62f,.58f,.52f),-heading*.8f);}
    public static bool Slipped(Component who)=>Fx.Play("dodge_perfect",FxCast.At("body",who),new Color(.78f,.93f,1));

    // ---- What has hold of it
    static Vector2 Girth(StatusBearer b)=>b.TryGetComponent<MonsterBrain>(out var m) && m.data?new Vector2(m.data.height,Mathf.Max(.28f,m.data.radius)):new Vector2(1.8f,.36f);
    static float Up(StatusBearer b)=>b.TryGetComponent<MonsterBrain>(out var m) && m.data?m.data.aloft:0;
    public static void Gain(StatusBearer b,StatusDefinition s)
    {
        if(!Fx.On)return;
        var g=Girth(b);Fx.Play("gain_"+s.kind,FxCast.At("body",b,g.x,g.y)+Vector3.up*Up(b),s.colour,default,Mathf.Clamp(g.x/1.7f,.7f,1.8f));
    }
    // Each frame for each of them.
    static readonly Dictionary<(int,StatusKind),object> askers=new();
    public static void Carry(StatusBearer b,StatusDefinition s,int stacks)
    {
        var e=Fx.Get("has_"+s.kind);if(e==null)return;
        var cam=Camera.main;if(cam && (cam.transform.position-b.transform.position).sqrMagnitude>900)return;
        var key=(b.GetInstanceID(),s.kind);if(!askers.TryGetValue(key,out var who))askers[key]=who=new object();
        var g=Girth(b);bool own=FxCast.Own(b,out _);
        float rate=e.rate*(1+.4f*(stacks-1))*(own?.6f:Mathf.Clamp(g.x*g.y/.6f,.7f,2.6f));
        for(int n=Fx.Owed(who,rate,3);n>0;n--)Fx.Play(e.name,FxCast.Skin(b,g.x,g.y*1.08f)+Vector3.up*Up(b),s.colour,default,own?.55f:Mathf.Clamp(g.x/1.7f,.7f,1.6f));
    }
    public static void Leave(StatusBearer b,StatusKind k){if(askers.Remove((b.GetInstanceID(),k),out var who))Fx.Forget(who);}
    public static void React(StatusBearer b,string name)
    {
        var e=Fx.Get("react_"+name);if(e==null)return;
        var g=Girth(b);Fx.Play(e.name,FxCast.At("body",b,g.x,g.y)+Vector3.up*Up(b),e.Tint,default,Mathf.Clamp(g.x/1.7f,.7f,1.8f));
    }
    public static bool Shattered(Vector3 at,Vector3 way)=>Fx.Play("react_Shattered",at,new Color(.6f,.9f,1),-way);
    public static void Cleansed(StatusBearer b)=>Fx.Play("cleansed",FxCast.At("body",b),new Color(.8f,.95f,1));

    // ---- Hurt and mended
    public static void Hurt(Vector3 at,Vector3 way,int amount)=>Fx.Play(amount>=14?"hurt_heavy":"hurt_light",at,Color.white,way,Mathf.Lerp(.8f,1.25f,Mathf.InverseLerp(3,30,amount)));
    public static void Warded(Component who)=>Fx.Play("ward_hit",FxCast.At("front",who),new Color(1,.93f,.6f));
    static float healedAt=-9;
    public static void Healed(Health h,int amount,bool ticking)
    {
        if(!Fx.On || amount<4 || ticking || FxCast.Mending || Time.time<healedAt+.4f || !h.TryGetComponent<CombatController>(out _))return;
        healedAt=Time.time;Fx.Play("healed",FxCast.At("body",h),new Color(.45f,1,.6f));
    }
    public static void Refreshed(Component who)=>Fx.Play("refreshed",FxCast.At("body",who),new Color(.5f,.8f,1));
    public static void Fallen(Health h){if(h.TryGetComponent<CombatController>(out _))Fx.Play("fallen",h.transform.position+Vector3.up*.1f,Color.white);}
    public static void Revived(Health h){if(Application.isPlaying && h.TryGetComponent<CombatController>(out _))Fx.Play("revived",FxCast.At("body",h),new Color(1,.93f,.6f));}
    public static void Winded(Component who)=>Fx.Play("winded",FxCast.At("mouth",who),new Color(.75f,.78f,.8f),who.transform.forward*.6f);
    public static void Bandaging(Component who){var e=Fx.On?Fx.Get("bandage"):null;if(e!=null)for(int n=Fx.Owed(who,e.rate);n>0;n--)Fx.Play(e.name,FxCast.At("chest",who),e.Tint);}
    public static void Bandaged(Component who)=>Fx.Play("bandage_done",FxCast.At("body",who),new Color(.45f,1,.6f));

    // ---- Breath: hard after a run, white where it is cold.
    static readonly Dictionary<Component,(float next,float hard)> lungs=new();
    static bool Cold(string place)=>place is "throne" or "hollows" or "below" or "abyss";
    public static void Breathe(Component who,float speed,bool low)
    {
        if(!Fx.On)return;
        if(lungs.Count>24)lungs.Clear();   // those of scenes long gone
        lungs.TryGetValue(who,out var l);
        l.hard=Mathf.MoveTowards(l.hard,speed>4.5f?1:0,Time.deltaTime*(speed>4.5f?.22f:.12f));
        if(Time.time>=l.next)
        {
            bool cold=WorldMood.Live && Cold(WorldMood.Live.Place);
            if(cold || l.hard>.45f)Fx.Play(cold?"breath_cold":"breath_run",FxCast.At("mouth",who),cold?new Color(.86f,.92f,1):new Color(.82f,.84f,.88f),who.transform.forward*.5f+Vector3.down*.1f,low?.7f:1);
            l.next=Time.time+Mathf.Lerp(3.2f,1.0f,l.hard)*Fx.R(.9f,1.15f);
        }
        lungs[who]=l;
    }

    // ---- Things. A find is as bright as it is rare; nothing shines before it is taken (a glint marks a baited thing).
    static Color Gleam(LootItemData d)=>EnchantTuning.Live.Tier((Rarity)Mathf.Clamp(d?.grade??0,0,5)).colour;
    public static bool Took(LootItemData d,Vector3 at,bool coin)
    {
        if(coin)return Fx.Play("take_gold",at,new Color(1,.8f,.32f));
        return Fx.Play("take_"+(Rarity)Mathf.Clamp(d?.grade??0,0,5),at,Gleam(d));
    }
    public static void Settled(Vector3 at,float hard){if(hard>1.6f)Fx.Play("put_down",at,Ground("Stone"),default,Mathf.Clamp(hard*.35f,.6f,1.3f));}
    public static void Wore(Component who)=>Fx.Play("wear_armour",FxCast.At("body",who),new Color(.85f,.85f,.9f));
}
