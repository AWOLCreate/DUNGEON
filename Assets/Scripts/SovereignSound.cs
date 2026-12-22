using System.Collections.Generic;
using UnityEngine;

// What is heard of him. The sounds are his own (Art/Sound/king.py), and each is played by the moment it is about, not by where its
// file begins: a cut is loudest where the blade is at its fastest, the stone rings as the point goes in, the knee is heard as it
// comes down. Those moments come with his clips (RoyalClip.heard, measured by the importer) and stretch as the blow does. What was
// begun for a moment that then never comes, because the blow was stopped, is taken back before it is heard. A horn warns of every
// blow that no guard will stop, and is silent again just before it lands. Nothing here decides anything in the fight.
public sealed partial class KistaSovereign
{
    [Header("Sound")]
    [Tooltip("The blue fire round the still blade, and round one at full speed.")] public Vector2 fireLevel=new(.10f,.50f);
    [Tooltip("The point on the stone, slow and fast.")] public Vector2 dragLevel=new(.22f,.85f);
    [Min(0),Tooltip("Metres a second his cape has to move before it is heard.")] public float capeFrom=2.6f;
    // Where on him a sound comes from.
    enum Spot{Feet,Breast,Helm,Guard,Blade,Tip}
    // One that is still to come, by the clock of the beat it belongs to: when its take starts, and when the thing happens.
    struct Cue{public string name;public float start,moment,gain,fade,within;public Spot spot;public Bus bus;public int rank;public bool exact,whole;}
    struct Sounded{public RoyalVoice voice;public float until,fade,within,from;public Spot spot;public bool exact;}
    readonly List<Cue> coming=new();
    readonly List<Sounded> sounded=new();
    // Not the game's own dice: what is heard must not change what he does.
    readonly System.Random dice=new(7);
    AudioSource fireLoop,dragLoop;
    Vector3 tipWas;float quick,skid,spared=-1,hurtAt,breathAt,capeAt,capeWas;bool stilled;
    // For the trials: how loud the fire and the dragging point are, how fast the point is, and how often the horn has blown.
    public float FireHeard=>fireLoop?fireLoop.volume:0;
    public float DragHeard=>dragLoop?dragLoop.volume:0;
    public float Quick=>quick;
    public int Warnings {get;private set;}
    // How much longer the horn blows.
    public float HornLeft=>hornTo>Age?hornTo-Age:0;
    float hornTo=-1;
    // In his second life there is an orchestra to be heard through: his boots and his plates fall harder.
    internal float Weight=>Stage==2?1.3f:1;

    // ---- What is to be heard, and when.
    // At that moment, by the clock of the beat. Taken back if the beat ends before it.
    void Expect(string cue,float moment,float gain,Spot spot,Bus bus=Bus.Attacks,int rank=60,float within=0)
        =>coming.Add(new Cue{name=cue,start=moment-RoyalVoice.Lead(cue),moment=moment,gain=gain,fade=.05f,spot=spot,bus=bus,rank=rank,within=within});
    // One that lasts only as long as he does this, and keeps its own pitch, because the scene is timed to it.
    void Whole(string cue,float moment,float gain,Spot spot,Bus bus,int rank,float fade,float within=0)
        =>coming.Add(new Cue{name=cue,start=moment-RoyalVoice.Lead(cue),moment=moment,gain=gain,fade=fade,spot=spot,bus=bus,rank=rank,within=within,exact=true,whole=true});
    // He does something else now. What was only beginning is not finished.
    void LeaveOff()
    {
        coming.Clear();hornTo=-1;
        foreach(var s in sounded)if(Age<s.until)s.voice.Leave(s.fade);
        sounded.Clear();
    }
    // When in the beat an authored moment of its clip comes (ClipTime, the other way round).
    float AgeOf(RoyalClip c,float at)
    {
        if(Attack==null || c.startup<=0)return at;
        if(at<=c.startup)return at/c.startup*Attack.startup;
        if(at<=c.startup+c.active)return Attack.startup+(at-c.startup)/Mathf.Max(.001f,c.active)*Attack.active;
        return Attack.startup+Attack.active+Mathf.InverseLerp(c.startup+c.active,c.length,at)*Attack.recovery;
    }
    void Sounding(RoyalBeat beat)
    {
        var clip=book.Clip(beat.clip);
        if(clip==null)return;
        float peak=-9;
        if(Attack!=null)
        {
            bool heavy=!Attack.blockable || Attack.damage>=24;
            if(!Attack.blockable)Horn();
            if(Attack.startup>=.5f)Expect("KingPlates",.04f,.58f*Weight,Spot.Breast,Bus.Footfalls,110);
            // The cut itself: the fastest moment of the blade while it can strike.
            if(beat.motion is RoyalMotion.Stand or RoyalMotion.Leap or RoyalMotion.Fracture || beat.motion==RoyalMotion.Cast && Attack.id.StartsWith("Wave"))
            {
                RoyalHeard main=null;
                foreach(var h in clip.heard)
                {
                    float t=AgeOf(clip,h.at);
                    if(!h.floor && t>=Attack.startup-.12f && t<=Attack.startup+Attack.active+.1f && (main==null || h.force>main.force)){main=h;peak=t;}
                }
                if(main!=null)Expect(main.thrust>.75f?"KingThrust":heavy?"KingCleave":"KingSwing",peak,Mathf.Lerp(.85f,1,Mathf.InverseLerp(50,100,main.force)),Spot.Blade,Bus.Attacks,24);
                if(heavy && dice.NextDouble()<.6)Expect("KingEffort",Mathf.Max(peak,Attack.startup),.5f,Spot.Helm,Bus.Voices,100);
            }
        }
        if(beat.motion is not (RoyalMotion.Channel or RoyalMotion.Rush))Strays(clip,peak,beat.motion is RoyalMotion.Leap or RoyalMotion.Fracture or RoyalMotion.Cast);
        // Boots, where a step written into the movement ends.
        if(beat.motion!=RoyalMotion.Leap && !beat.clip.StartsWith("Procession") && clip.steps!=null)
            foreach(var s in clip.steps)Expect("KingStep",AgeOf(clip,s.end)-.03f,.55f*Weight,Spot.Feet,Bus.Footfalls,80);
        if(beat.motion==RoyalMotion.Stance)Expect("KingGuard",book.guardFrom,.9f,Spot.Guard,Bus.Attacks,30);
        if(beat.motion==RoyalMotion.Channel)Whole("KingCrown",Attack.startup,1,Spot.Guard,Bus.Attacks,14,.35f,7);
        if(Attack!=null && Attack.id=="Echo")Whole("KingSalute",0,.75f,Spot.Helm,Bus.Voices,16,.3f,8);
    }
    // The rest of a movement: the blade turned over or drawn back, and its point brushing the floor. 'planted': the great blow on the
    // stone has a sound of its own, and it is played where it happens.
    void Strays(RoyalClip clip,float peak,bool planted)
    {
        if(clip.heard==null)return;
        foreach(var h in clip.heard)
        {
            float t=AgeOf(clip,h.at);
            if(h.floor)
            {
                bool inside=Attack!=null && t>=Attack.startup-.05f && t<=Attack.startup+Attack.active+.15f;
                if(inside && planted)continue;
                if(inside && h.force>15)Expect("KingStone",t,Mathf.Lerp(.6f,1,Mathf.InverseLerp(20,70,h.force)),Spot.Tip,Bus.Attacks,16);
                else Expect("KingTouch",t,Mathf.Lerp(.16f,.5f,Mathf.InverseLerp(4,35,h.force)),Spot.Tip,Bus.Attacks,70);
            }
            else if(h.force>18 && t>settle+.08f && Mathf.Abs(t-peak)>.28f)Expect("KingSwing",t,Mathf.Lerp(.12f,.32f,Mathf.InverseLerp(18,100,h.force)),Spot.Blade,Bus.Attacks,90);
        }
    }
    // The longest horn there is time for. It stops just before the blow lands. It comes from where he is, but always from so near that
    // no distance and no pillar takes anything off it.
    void Horn()
    {
        float room=Attack.startup+.02f;
        var (cue,length)=room>=1.75f?("KingWarnLong",1.75f):room>=1.3f?("KingWarnMid",1.3f):("KingWarnShort",.95f);
        coming.Add(new Cue{name=cue,start=Attack.startup-length,moment=Attack.startup,gain=1,fade=.12f,spot=Spot.Breast,bus=Bus.Voices,rank=4,within=1.5f,exact=true,whole=true});
        hornTo=Attack.startup;Warnings++;
    }
    // Everything he does that is not a beat of an attack.
    void Manner(string name)
    {
        switch(name)
        {
            case "Rise":
                Whole("KingRise",0,.95f,Spot.Helm,Bus.Voices,6,.3f,8);
                Expect("KingDraw",2.58f,.8f,Spot.Tip,Bus.Attacks,30,12);
                Expect("KingStep",3.28f,1,Spot.Feet,Bus.Footfalls,40,12);Expect("KingStep",3.65f,.7f,Spot.Feet,Bus.Footfalls,60,12);
                break;
            case "Kneel":
                Expect("KingPlant",.89f,.9f,Spot.Tip,Bus.Attacks,12,8);Expect("KingKneel",.99f,1,Spot.Feet,Bus.Footfalls,20,8);
                break;
            case "Awaken":
                Expect("KingCrawl",1.06f,.8f,Spot.Breast,Bus.Voices,14,6);Expect("KingIgnite",1.06f,1,Spot.Breast,Bus.Voices,5,8);
                Expect("KingDraw",2.21f,.8f,Spot.Tip,Bus.Attacks,30,10);Expect("KingStep",2.78f,.9f,Spot.Feet,Bus.Footfalls,40,10);
                break;
            case "Break":
                // The take has the plates, the knee and the point in it: his knee comes down at .55.
                Expect("KingArmor",0,.7f,Spot.Breast,Bus.Combat,20);Expect("KingBreak",.21f,1,Spot.Breast,Bus.Combat,10,8);
                Whole("KingBreath",1.1f,.5f,Spot.Helm,Bus.Voices,90,.35f);
                break;
            case "Recover":Expect("KingPlates",.3f,.6f*Weight,Spot.Breast,Bus.Footfalls,90);Expect("KingStep",.85f,.7f*Weight,Spot.Feet,Bus.Footfalls,80);break;
            case "Recoil":Expect("KingPlates",0,.65f*Weight,Spot.Breast,Bus.Footfalls,60);Strays(book.Clip(name),-9,false);break;
            case "Hit":Expect("KingPlates",0,.5f*Weight,Spot.Breast,Bus.Footfalls,90);break;
            case "Death":Whole("KingDeath",0,1,Spot.Breast,Bus.Voices,2,.5f,8);break;
        }
    }
    // A blow that cost him something. Not one he took on the guard, nor one his armour threw off: those have their own.
    void Wounded(CombatImpact hit)
    {
        if(Time.time==spared || Time.time-hurtAt<.12f)return;
        hurtAt=Time.time;
        RoyalVoice.Say("KingHurt",hit.point,Mathf.Lerp(.35f,.85f,Mathf.InverseLerp(6,45,hit.damage)),Bus.Combat,50);
    }

    // ---- Every frame, after he has moved.
    Vector3 Where(Spot spot,float within)
    {
        var at=spot switch
        {
            Spot.Feet=>transform.position,Spot.Breast=>motion.Point("Core"),Spot.Helm=>motion.Point("Visor"),Spot.Guard=>motion.Point("Guard"),Spot.Tip=>motion.Point("Tip"),
            _=>Vector3.Lerp(motion.Point("HandR"),motion.Point("Tip"),.65f)
        };
        return within>0?RoyalVoice.Near(at,within):at;
    }
    void LateUpdate()
    {
        RoyalVoice.Tick(Time.unscaledDeltaTime);RoyalVoice.Floor=transform.position.y-air;
        if(motion==null || !fireLoop)return;
        // The game is held: what he was in the middle of is held with him.
        bool still=Time.timeScale<=0;
        if(still!=stilled)
        {
            stilled=still;foreach(var s in sounded)s.voice.Hold(still);
            if(still){fireLoop.Pause();dragLoop.Pause();}else{fireLoop.UnPause();dragLoop.UnPause();}
        }
        if(still || Time.deltaTime<=0)return;
        for(int i=0;i<coming.Count;i++)
        {
            var c=coming[i];
            if(Age<c.start)continue;
            coming.RemoveAt(i--);
            float lead=c.moment-c.start,late=Age-c.start;
            // The game stood still, or he was found like this: its time is past.
            if(late>lead+.9f)continue;
            sounded.Add(new Sounded{voice=RoyalVoice.Say(c.name,Where(c.spot,c.within),c.gain,c.bus,c.rank,Mathf.Min(late,lead-.02f),c.exact),until=c.whole?float.MaxValue:c.moment-.03f,fade=c.fade,within=c.within,spot=c.spot,from=c.start,exact=c.exact});
        }
        for(int i=sounded.Count-1;i>=0;i--)
        {
            var s=sounded[i];
            if(!s.voice.On){sounded.RemoveAt(i);continue;}
            if(s.exact)s.voice.Keep(Age-s.from);
            // What the point struck stays where it was struck; the rest goes with him.
            if(s.within>0 || s.spot is not (Spot.Tip or Spot.Feet))s.voice.At(Where(s.spot,s.within));
        }
        var tip=motion.Point("Tip");float speed=Mathf.Min(140,Vector3.Distance(tip,tipWas)/Time.deltaTime);tipWas=tip;
        quick=Mathf.Lerp(quick,speed,1-Mathf.Exp(-Time.deltaTime*(speed>quick?28:7)));
        // What scrapes is heard only as long as it moves: a blade that is stuck in the stone is silent at once.
        skid=Mathf.Lerp(skid,Mathf.Min(speed,14),1-Mathf.Exp(-Time.deltaTime*30));
        Loops(tip);
        Breathe();
        Billow();
    }
    void Loops(Vector3 tip)
    {
        float burn=0;
        if(Unbound && !Life.IsDead)
        {
            burn=Mathf.Lerp(fireLevel.x,fireLevel.y,Mathf.InverseLerp(3,45,quick));
            // Low after the last ring of the Coronation, and drawn in while the horn blows.
            if(Phase=="Coronation" && Opening)burn*=.35f;
            if(Music)burn*=Mathf.Lerp(1,.5f,Music.Warned);
        }
        Ride(fireLoop,burn,.35f,Life.IsDead?2.4f:.9f);
        fireLoop.pitch=Mathf.Lerp(.96f,1.1f,Mathf.InverseLerp(3,60,quick));
        bool advancing=Now!=null && (Now.motion==RoyalMotion.Drag && Age>.35f || Now.motion==RoyalMotion.Rush);
        bool scrapes=!Life.IsDead && Phase!="Throne" && !Awakening && skid>1 && (advancing || tip.y-(transform.position.y-air)<.07f);
        Ride(dragLoop,scrapes?Mathf.Lerp(dragLevel.x,dragLevel.y,Mathf.InverseLerp(1,12,skid)):0,.12f,.16f);
        dragLoop.pitch=Mathf.Lerp(.92f,1.08f,Mathf.InverseLerp(1,12,skid));
    }
    static void Ride(AudioSource s,float to,float up,float down)
    {
        if(!s.clip)return;
        if(to>0 && !s.isPlaying && s.volume<=0)s.Play();
        s.volume=Mathf.MoveTowards(s.volume,to,Time.deltaTime/(to>s.volume?up:down));
        if(to<=0 && s.volume<=0 && s.isPlaying)s.Stop();
    }
    // Slow, and only when he has a moment for it. More often as he comes to his end.
    void Breathe()
    {
        float rest=next-Time.time;
        if(Phase!="Idle" || Act!=null || Life.IsDead || Time.time<breathAt || rest<1 && rest>-2)return;
        breathAt=Time.time+Mathf.Lerp(4.6f,9,(float)dice.NextDouble())*Mathf.Lerp(.7f,1,Life.HealthPercent);
        Whole("KingBreath",Age,.34f,Spot.Helm,Bus.Voices,120,.35f);
    }
    // The weight of the cloth, when it is thrown.
    void Billow()
    {
        if(!Cape || Phase=="Throne")return;
        float v=Cape.Speed,rise=v-capeWas;capeWas=Mathf.Lerp(capeWas,v,1-Mathf.Exp(-Time.deltaTime*5));
        if(v<capeFrom || rise<capeFrom*.35f || Time.time<capeAt)return;
        capeAt=Time.time+.6f;
        RoyalVoice.Say("KingCape",Vector3.Lerp(transform.position,motion.Point("Core"),.6f)-transform.forward*.5f,Mathf.Lerp(.3f,.75f,Mathf.InverseLerp(capeFrom,capeFrom*3,v)),Bus.Footfalls,130);
    }

    // ---- The two that run.
    static AnimationCurve carry;
    static AnimationCurve Carry()
    {
        // Full within five metres, then as sound falls in air, and nothing at all past the hall.
        if(carry!=null)return carry;
        var k=new Keyframe[21];for(int i=0;i<k.Length;i++){float x=i/20f,d=x*44,v=d<=5?1:5/d;if(x>.7f)v*=Mathf.SmoothStep(1,0,(x-.7f)/.3f);k[i]=new Keyframe(x,v);}
        carry=new AnimationCurve(k);for(int i=0;i<k.Length;i++)carry.SmoothTangents(i,0);return carry;
    }
    AudioSource Loop(string name,string joint)
    {
        var o=new GameObject("Sound of "+name);o.transform.SetParent(motion.Joint(joint),false);
        var s=o.AddComponent<AudioSource>();s.clip=Resources.Load<AudioClip>("Kista/Sovereign/Sound/"+name);
        s.loop=true;s.playOnAwake=false;s.volume=0;s.spatialBlend=1;s.spread=60;s.dopplerLevel=0;s.priority=20;s.maxDistance=44;s.rolloffMode=AudioRolloffMode.Custom;s.SetCustomCurve(AudioSourceCurveType.CustomRolloff,Carry());
        s.outputAudioMixerGroup=AudioCuePlayer.Route(Bus.Monsters);return s;
    }
    void SoundReady(){fireLoop=Loop("KingFire","Guard");dragLoop=Loop("KingDrag","Tip");tipWas=motion.Point("Tip");}
}

// One sound that has been played, kept hold of: it can go with what makes it, or be let go before its time. The voice it was given
// belongs to a pool (AudioCuePlayer) and may be another's by then, so it is only touched while it still plays this take.
public struct RoyalVoice
{
    AudioSource source;AudioClip take;
    public bool On=>source && take && source.clip==take && source.isPlaying;
    // Seconds into each take at which the thing it is the sound of happens (Art/Sound/king.py). Those not named begin with it.
    public static float Lead(string cue)=>cue switch
    {
        "KingSwing"=>.30f,"KingCleave"=>.40f,"KingThrust"=>.20f,"KingDraw"=>.43f,"KingGuard"=>.16f,"KingEffort"=>.15f,"KingLeap"=>.17f,"KingKneel"=>.30f,"KingCrawl"=>1.05f,
        "KingIgnite"=>.04f,"KingCrown"=>1.70f,"KingForm"=>1,"KingFall"=>.16f,"KingSlab"=>.10f,"KingSettle"=>.36f,"KingRanks"=>.78f,_=>0
    };
    // 'into': how much of the take is already past. 'exact': its own pitch, where a scene is timed to it.
    public static RoyalVoice Say(string cue,Vector3 at,float gain,Bus bus=Bus.Attacks,int rank=60,float into=0,bool exact=false)
    {
        var s=AudioCuePlayer.Play(cue,Above(at),bus,gain,false,rank);
        if(!s)return default;
        if(exact)s.pitch=1;
        if(into>.005f && s.clip && into<s.clip.length-.05f)s.time=into;
        return new RoyalVoice{source=s,take=s.clip};
    }
    // The floor he fights on. What is heard of the floor is played from a little above it: the lip of a stone is not a wall, and what
    // the ear cannot see is muffled (AudioCuePlayer).
    public static float Floor=float.NegativeInfinity;
    static Vector3 Above(Vector3 p){p.y=Mathf.Max(p.y,Floor+.45f);return p;}
    public void At(Vector3 p){if(On)source.transform.position=Above(p);}
    // A sound that a scene is timed to stays with it when the game has stumbled.
    public void Keep(float at){if(On && at>0 && at<take.length-.1f && Mathf.Abs(source.time-at)>.12f)source.time=at;}
    public void Hold(bool on){if(!source || source.clip!=take)return;if(on)source.Pause();else source.UnPause();}
    public void Leave(float seconds){if(On)leaving.Add((this,source.volume/Mathf.Max(.01f,seconds)));}
    static readonly List<(RoyalVoice voice,float rate)> leaving=new();
    public static void Tick(float dt)
    {
        for(int i=leaving.Count-1;i>=0;i--)
        {
            var (v,rate)=leaving[i];
            if(v.On){v.source.volume-=rate*dt;if(v.source.volume>0)continue;v.source.Stop();}
            leaving.RemoveAt(i);
        }
    }
    // The same way off, and never further than this: for what must be heard wherever the player stands in the hall.
    public static Vector3 Near(Vector3 at,float most)
    {
        var ear=Camera.main;if(!ear)return at;
        var way=at-ear.transform.position;float far=way.magnitude;
        return far<=most?at:ear.transform.position+way*(most/far);
    }
}
