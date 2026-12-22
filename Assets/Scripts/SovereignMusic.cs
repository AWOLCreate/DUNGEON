using UnityEngine;

// The music of his fight, in five stages that only ever go forward: two slow ones while he is the Forgotten King, three at twice the
// pace once he is Unbound. Which one plays is read off his life; a change waits for the next bar line, with a stroke of iron laid over
// the join. He gets up to a piece of its own, and kneels, breaks open and rises again to another; each hands over to the stage after it
// at the moment he stands. There is a last piece for his death, and silence before, after and outside. Everything is timed on the
// sound card's clock, never on frames. The music steps back for what the player has to hear: his horn, and his sword on the stone. It
// follows the music volume in the settings. The files and their numbers come with Art/Sound/SovereignMusic/CUE_SHEET.md.
public sealed class SovereignMusic : MonoBehaviour
{
    [Range(0,1)] public float level=.55f;
    [Tooltip("How loud each stage is, as a share of the level.")]
    public float[] stageLevel={.65f,.72f,.86f,.90f,.90f};
    public float riseLevel=.57f,turnLevel=.80f,deathLevel=.72f;
    public float[] switchLevel={.43f,.61f};
    // One reason to step back: how far (dB), how fast down, how long it stays, how fast back (seconds).
    [System.Serializable] public sealed class Dip
    {
        public float depth,down,hold,back;
        internal double from=-1,until;internal float now;
        public Dip(float depth,float down,float hold,float back){this.depth=depth;this.down=down;this.hold=hold;this.back=back;}
        internal void Ask(double at){from=at;until=at+hold;}
        internal void Step(double at,float dt)
        {
            bool held=at>=from && at<until;now=Mathf.MoveTowards(now,held?depth:0,depth*dt/Mathf.Max(.001f,held?down:back));
        }
    }
    // The warning lasts as long as his horn does; a blow as long as the stone needs to be heard over the last stage.
    public Dip warning=new(10,.05f,0,.25f),blow=new(6,.03f,.27f,.35f);
    static readonly string[] names={"Stage1_ForgottenKing","Stage2_OldBlade","Stage3_Unbound","Stage4_DeadGuard","Stage5_Coronation"};
    // The stroke in a switch file lands this long after its start; a change is asked for at least this much before that. How far into his
    // rising and his awakening the stage after it comes in: the length of those two scenes.
    const double Strike=1,Early=.1,RiseJoin=4.09,TurnJoin=4.49;
    enum Part{Silent,Rising,First,Turning,Second,Over}
    KistaSovereign him;
    readonly AudioClip[] stages=new AudioClip[5],switches=new AudioClip[2];
    AudioClip rise,turn,ending;
    // The two decks the stages take turns on, the stroke over them, and his three scenes.
    readonly AudioSource[] deck=new AudioSource[2];
    AudioSource over,piece;
    // How loud each is before the level, the settings, the dips, and whether anyone is there to hear it.
    readonly float[] share=new float[2],whole=new float[2];
    float pieceShare,overShare,there,enter=1,away=.3f,pieceAway;
    int on,next,loaded;
    double loopFrom,beatFrom=-1,changeAt=-1,overFrom,last,loadAt,pieceFrom,joinAt=-1,joinAfter,stoppedAt;
    bool held,rang,laid,horn;
    Part was;
    // 1 to 5, or 0 while no stage is playing.
    public int Stage {get;private set;}
    public int Changes {get;private set;}
    // The stage that is waiting for its bar line, or for the end of his scene; or 0.
    public int Waiting=>changeAt>=0 || joinAt>=0?next:0;
    // How far from a bar line the last change came in, in seconds.
    public double OffBar {get;private set;}
    public bool Whole {get{foreach(var c in stages)if(!c)return false;return rise && turn && ending && switches[0] && switches[1];}}
    public string Playing=>Stage>0?names[Stage-1]:piece && piece.clip && (piece.isPlaying || held)?piece.clip.name:"";
    public float Loudness=>deck[0]?Mathf.Max(Of(deck[0]),Of(deck[1]),Of(over),Of(piece)):0;
    static float Of(AudioSource s)=>s.isPlaying?s.volume:0;
    // How far it has stepped back now, in dB; and 0 to 1, how far into a warning it is. His blue fire draws in with it.
    public float Dipped=>Mathf.Max(warning.now,blow.now);
    public float Warned=>warning.now/Mathf.Max(.01f,warning.depth);
    // For the trials: when the stage began to be counted, and everything that is playing.
    public double Clock=>beatFrom>=0 && AudioSettings.dspTime>=beatFrom?AudioSettings.dspTime-beatFrom:-1;
    public AudioSource[] Sources=>new[]{deck[0],deck[1],over,piece};
    public static double Bar(int stage)=>stage>2?67500/48000.0:135000/48000.0;
    public static int StageOf(float health,float threshold,bool second)
    {
        if(second){float h=health/Mathf.Max(.01f,threshold);return h>.7f?3:h>.36f?4:5;}
        return (health-threshold)/Mathf.Max(.01f,1-threshold)>.5f?1:2;
    }
    public static SovereignMusic Under(KistaSovereign k)
    {
        // Beside him, not on him: his last piece may outlast his body.
        var o=new GameObject("Sovereign music");o.transform.SetParent(k.transform.parent,false);
        var m=o.AddComponent<SovereignMusic>();m.him=k;
        for(int i=0;i<5;i++)m.stages[i]=Find(names[i]);
        m.switches[0]=Find("Switch_Old");m.switches[1]=Find("Switch_Unbound");m.rise=Find("Rise");m.turn=Find("Awakening");m.ending=Find("Death");
        for(int i=0;i<2;i++)m.deck[i]=m.Source(true);
        m.over=m.Source(false);m.piece=m.Source(false);m.last=AudioSettings.dspTime;m.was=m.Now();
        AudioCuePlayer.Played+=m.Heard;
        return m;
    }
    static AudioClip Find(string name)=>Resources.Load<AudioClip>("Kista/Sovereign/Music/"+name);
    AudioSource Source(bool loop)
    {
        var s=gameObject.AddComponent<AudioSource>();
        s.loop=loop;s.playOnAwake=false;s.spatialBlend=0;s.volume=0;s.priority=8;s.reverbZoneMix=0;
        s.outputAudioMixerGroup=AudioCuePlayer.Route(Bus.Master);return s;
    }
    void OnDestroy(){AudioCuePlayer.Played-=Heard;}

    // ---- What it steps back for ----
    void Heard(string cue,Bus bus,AudioSource s)
    {
        // His scenes are written round their own noises.
        if(was is not (Part.First or Part.Second))return;
        double now=AudioSettings.dspTime;
        switch(cue)
        {
            case "KingWarnShort":case "KingWarnMid":case "KingWarnLong":warning.Ask(now);horn=true;break;
            case "KingStone":case "KingPlant":case "KingLand":warning.until=now;blow.Ask(now);break;
            // Its loudest moment is this far into it.
            case "KingCleave":blow.Ask(now+RoyalVoice.Lead(cue)-.12);break;
        }
    }

    // ---- Every frame ----
    Part Now()
    {
        if(!him || him.Life.IsDead)return Part.Over;
        return him.Phase switch{"Throne"=>Part.Silent,"Rise"=>Part.Rising,"Kneel" or "Awaken"=>Part.Turning,_=>him.Stage==2?Part.Second:Part.First};
    }
    void Update()
    {
        double now=AudioSettings.dspTime;float dt=Mathf.Clamp((float)(now-last),0,.1f);last=now;
        var part=Now();
        if(part!=was){var from=was;was=part;Turn(from,part);}
        Load(part,now);
        bool present=Present();
        // Outside it runs on unheard, so that whoever comes back finds the right stage and the right bar.
        there=Mathf.MoveTowards(there,present?1:0,dt/(present?.8f:1));
        Hold(now);
        if(joinAt>=0 && !held && now>=joinAt){on=1-on;loopFrom=beatFrom=joinAt;Stage=next;joinAt=-1;enter=1;}
        if(part is Part.First or Part.Second && joinAt<0)
        {
            int want=StageOf(him.Life.HealthPercent,him.awakeningThreshold,part==Part.Second);
            if(Stage==0)Begin(want,now);else if(want>Stage)Ask(want,now);
        }
        if(changeAt>=0 && now>=changeAt)Change();
        Recover(now);
        // Back again by the time the horn ends, so that the blow falls into the full weight of the music. If the blow was broken off, at once.
        if(horn){float left=him?him.HornLeft:0;warning.until=now+left-warning.back;horn=left>0;}
        warning.Step(now,dt);blow.Step(now,dt);
        enter=Mathf.MoveTowards(enter,1,dt/.6f);
        int off=1-on;
        if(changeAt<0 && joinAt<0)share[off]=Mathf.MoveTowards(share[off],0,whole[off]*dt/.4f);
        if(Stage==0)share[on]=Mathf.MoveTowards(share[on],0,whole[on]*dt/away);
        if(!laid)overShare=Mathf.MoveTowards(overShare,0,dt);
        if(pieceAway>0)pieceShare=Mathf.MoveTowards(pieceShare,0,dt/pieceAway);
        float full=level*AudioCuePlayer.MusicLevel*there*Mathf.Pow(10,-Dipped/20);
        for(int i=0;i<2;i++){deck[i].volume=share[i]*full*enter;if(share[i]<=0 && deck[i].isPlaying)deck[i].Stop();}
        over.volume=overShare*full;if(overShare<=0 && over.isPlaying)over.Stop();
        piece.volume=pieceShare*full;if(pieceShare<=0 && piece.isPlaying)piece.Stop();
        if(!him && share[on]<=0 && !piece.isPlaying)Destroy(gameObject);
    }
    bool Present()
    {
        var me=DungeonParty.Local<PlayerAttack>();
        if(!me || !me.TryGetComponent<Health>(out var life) || life.IsDead)return false;
        // His last piece is heard out wherever they walk then: the hall is open.
        return rang || him && him.Inside(me.transform.position,-2);
    }
    void Turn(Part from,Part to)
    {
        switch(to)
        {
            case Part.Rising:Halt(.3f);if(Present())there=1;Play(rise,riseLevel,RiseJoin,1);break;
            // One breath, and the stage is gone: he is on his knee.
            case Part.Turning:Halt(.12f);warning.until=blow.until=0;horn=false;Play(turn,turnLevel,TurnJoin,3);break;
            case Part.Over:
                Halt(.3f);
                // For whoever is there to see it. A king found dead has not just died.
                if(from!=Part.Silent && him && Present()){rang=true;Play(ending,deathLevel);}else pieceAway=.3f;
                break;
            // Nobody was left, and he sits again.
            case Part.Silent:Halt(1);pieceAway=1;break;
        }
    }
    // A scene, and the stage that comes in under its end.
    void Play(AudioClip clip,float loud,double join=0,int stage=0)
    {
        piece.Stop();piece.clip=clip;pieceShare=loud;pieceAway=0;held=false;joinAfter=join;next=stage;
        From(0,AudioSettings.dspTime+.03);
    }
    void From(double into,double at)
    {
        pieceFrom=at-into;if(piece.clip)piece.timeSamples=(int)(into*piece.clip.frequency);piece.PlayScheduled(at);
        if(joinAfter>0){joinAt=pieceFrom+joinAfter;Put(1-on,next,joinAt);}
    }
    // A scene goes with his body: when the game is held, so are its music and the stage that waits for its end.
    void Hold(double now)
    {
        bool hold=Time.timeScale<=0 && joinAt>=0;
        if(hold==held)return;
        held=hold;
        if(hold){stoppedAt=System.Math.Max(0,now-pieceFrom);piece.Stop();deck[1-on].Stop();}
        else From(stoppedAt,now+.03);
    }
    // The stage goes, and what was waiting for the bar never comes.
    void Halt(float seconds)
    {
        if(changeAt>=0 || joinAt>=0){deck[1-on].Stop();share[1-on]=0;changeAt=joinAt=-1;}
        laid=held=false;if(AudioSettings.dspTime<overFrom){over.Stop();overShare=0;}
        Stage=0;beatFrom=-1;away=seconds;
    }
    // Into the middle of things, with no scene before it.
    void Begin(int stage,double now)
    {
        // A hair ahead, so that the count and the first sample agree.
        Stage=stage;loopFrom=beatFrom=now+.02;enter=0;
        on=1-on;Put(on,stage,loopFrom);
    }
    void Put(int d,int stage,double at)
    {
        var s=deck[d];s.Stop();s.clip=stages[stage-1];s.timeSamples=0;share[d]=whole[d]=stageLevel[stage-1];s.PlayScheduled(at);
    }
    void Ask(int stage,double now)
    {
        if(changeAt>=0)
        {
            // Already waiting for the bar: what comes in there is where he is by then.
            if(stage!=next && changeAt-now>.2){next=stage;Put(1-on,stage,changeAt);}
            return;
        }
        if(share[1-on]>0)return;
        double bar=Bar(Stage);
        next=stage;changeAt=loopFrom+System.Math.Ceiling((now+Strike+Early-loopFrom)/bar)*bar;
        Put(1-on,stage,changeAt);
        int kind=stage>3?1:0;overFrom=changeAt-Strike;laid=true;overShare=switchLevel[kind];
        over.Stop();over.clip=switches[kind];over.timeSamples=0;over.PlayScheduled(overFrom);
    }
    void Change()
    {
        double bar=Bar(Stage),bars=(changeAt-beatFrom)/bar;OffBar=System.Math.Abs(bars-System.Math.Round(bars))*bar;
        on=1-on;loopFrom=beatFrom=changeAt;Stage=next;changeAt=-1;Changes++;
    }
    // A sound card taken away and given back stops everything: the stage goes on from where the count is.
    void Recover(double now)
    {
        var s=deck[on];
        if(Stage==0 || now<loopFrom+.3 || s.isPlaying || !s.clip)return;
        s.Play();s.timeSamples=(int)((now-loopFrom)*s.clip.frequency%s.clip.samples);
    }
    // Ten files. The first two are read while he sits, the rest one at a time as he gets to his feet, so that none of them is read in
    // the middle of a blow.
    void Load(Part part,double now)
    {
        if(loaded>=(part==Part.Silent?2:10) || part==Part.Over || now<loadAt)return;
        var c=loaded switch{0=>rise,1=>stages[0],2=>turn,3=>stages[1],4=>switches[0],5=>stages[2],6=>stages[3],7=>switches[1],8=>stages[4],_=>ending};
        loadAt=now+.25;loaded++;if(c && c.loadState==AudioDataLoadState.Unloaded)c.LoadAudioData();
    }
}
