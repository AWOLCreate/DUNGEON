using UnityEngine;

// The music of his fight, in six stages that only ever go forward: three slow ones while his furnace is cold, three at twice
// the pace once he has started again. Which one plays is read off his life; a change waits for the next bar line, with a
// blow of its own laid over the join. A piece for the restart, a piece for his death, and silence before, after and outside.
// Everything is timed on the sound card's clock, never on frames. The music steps back for what the player has to hear:
// his warnings, his blows, and the hiss that says he is open. It follows the music volume in the settings.
// The files and their numbers come with Art/Sound/ColossusMusic/CUE_SHEET.md.
public sealed class IronColossusMusic : MonoBehaviour
{
    [Range(0,1)] public float level=.55f;
    [Tooltip("How loud each stage is, as a share of the level.")]
    public float[] stageLevel={.52f,.56f,.76f,.92f,.94f,1};
    public float restartLevel=.69f,deathLevel=.87f;
    public float[] switchLevel={.28f,.55f};
    // One reason to step back: how far (dB), how fast down, how long it stays, how fast back (seconds).
    [System.Serializable] public sealed class Dip
    {
        public float depth,down,hold,back;
        internal double until;internal float now;
        public Dip(float depth,float down,float hold,float back){this.depth=depth;this.down=down;this.hold=hold;this.back=back;}
        internal void Step(double at,float dt)
        {
            bool held=at<until;now=Mathf.MoveTowards(now,held?depth:0,depth*dt/Mathf.Max(.001f,held?down:back));
        }
    }
    // Short, because in the second half he hardly stops: longer ones had the music down for more than half of the time.
    public Dip warning=new(10,.05f,.38f,.25f),blow=new(6,.015f,.12f,.35f),open=new(5,.1f,.8f,.6f),death=new(3,.02f,.5f,1);
    static readonly string[] names={"Stage1_ColdIron","Stage2_TheMen","Stage3_FullMarch","Stage4_FurnaceLit","Stage5_Overrun","Stage6_LastHeat"};
    // The blow in a switch file lands this long after its start; a change is asked for at least this much before that.
    const double Strike=1,Early=.1;
    IronColossus him;
    readonly AudioClip[] stages=new AudioClip[6],switches=new AudioClip[2];
    AudioClip restart,ending;
    // The two decks the stages take turns on, the switch over them, and the restart and his end.
    readonly AudioSource[] deck=new AudioSource[2];
    AudioSource over,piece;
    // How loud each is before the level, the settings, the dips, and whether anyone is there to hear it.
    readonly float[] share=new float[2],whole=new float[2];
    float pieceShare,overShare,there,enter;
    int on,next,loaded;
    double loopFrom,beatFrom=-1,changeAt=-1,overFrom,last,loadAt;
    bool held,rang,laid;
    IronColossus.Phase was;
    // 1 to 6, or 0 while no stage is playing.
    public int Stage {get;private set;}
    public int Changes {get;private set;}
    // The stage that is waiting for its bar line, or 0.
    public int Waiting=>changeAt>=0?next:0;
    // How far from a bar line the last change came in, in seconds.
    public double OffBar {get;private set;}
    public bool Whole {get{foreach(var c in stages)if(!c)return false;return restart && ending && switches[0] && switches[1];}}
    public string Playing=>Stage>0?names[Stage-1]:piece && piece.clip && (piece.isPlaying || held)?piece.clip.name:"";
    public float Loudness=>deck[0]?Mathf.Max(Of(deck[0]),Of(deck[1]),Of(over),Of(piece)):0;
    static float Of(AudioSource s)=>s.isPlaying?s.volume:0;
    // How far it has stepped back now, in dB.
    public float Dipped=>Mathf.Max(Mathf.Max(warning.now,blow.now),Mathf.Max(open.now,death.now));
    // 0 to 1: how far into a warning it is. His engine and his fire draw in with it.
    public float Warned=>warning.now/Mathf.Max(.01f,warning.depth);
    // Seconds since this half of the fight began to be counted, for his engine; below nothing when there is no music.
    // Changes come on bar lines, so the count goes straight through them.
    public double Clock=>beatFrom>=0 && AudioSettings.dspTime>=beatFrom?AudioSettings.dspTime-beatFrom:-1;
    // For the trials: everything that is playing.
    public AudioSource[] Sources=>new[]{deck[0],deck[1],over,piece};
    static double Bar(int stage)=>stage>3?2:4;
    public static int StageOf(float health,float breach,bool second)
    {
        if(second){float h=health/Mathf.Max(.01f,breach);return h>.72f?4:h>.44f?5:6;}
        float f=(health-breach)/Mathf.Max(.01f,1-breach);return f>2/3f?1:f>1/3f?2:3;
    }
    public static IronColossusMusic Under(IronColossus c)
    {
        // Beside him, not on him: his last piece may outlast his body.
        var o=new GameObject("Colossus music");o.transform.SetParent(c.transform.parent,false);
        var m=o.AddComponent<IronColossusMusic>();m.him=c;m.was=c.Now;
        for(int i=0;i<6;i++)m.stages[i]=Find(names[i]);
        m.switches[0]=Find("Switch_Cold");m.switches[1]=Find("Switch_Hot");m.restart=Find("Restart");m.ending=Find("Death");
        for(int i=0;i<2;i++)m.deck[i]=m.Source(true);
        m.over=m.Source(false);m.piece=m.Source(false);m.last=AudioSettings.dspTime;
        AudioCuePlayer.Played+=m.Heard;
        return m;
    }
    static AudioClip Find(string name)=>Resources.Load<AudioClip>("World/Hollowdeep/Creatures/Colossus/Music/"+name);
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
        // The restart's piece is written round his noises.
        if(!him || him.Now==IronColossus.Phase.Breaching)return;
        double now=AudioSettings.dspTime;
        switch(cue)
        {
            case "ColossusWhine":warning.until=now+warning.hold;break;
            // The crimson warning every creature shares: only when it is his.
            case "Warning":if(s && (s.transform.position-him.transform.position).sqrMagnitude<64)warning.until=now+warning.hold;break;
            case "ColossusImpact":warning.until=now;blow.until=now+blow.hold;break;
            case "ColossusSteam":open.until=now+open.hold;break;
            case "ColossusDeath":death.until=now+death.hold;break;
        }
    }

    // ---- Every frame ----
    void Update()
    {
        double now=AudioSettings.dspTime;float real=Mathf.Max(0,(float)(now-last)),dt=Mathf.Min(real,.1f);last=now;
        var phase=!him || him.Brain.Life.IsDead?IronColossus.Phase.Fallen:him.Now;
        if(phase!=was){Turn(was,phase);was=phase;}
        Load(phase,now);
        bool present=Present();
        // Outside it runs on unheard, so that whoever comes back finds the right stage and the right bar.
        there=Mathf.MoveTowards(there,present?1:0,dt/(present?.8f:1));
        if(phase is IronColossus.Phase.Fighting or IronColossus.Phase.Uncontained)
        {
            bool second=phase==IronColossus.Phase.Uncontained;int want=StageOf(him.Brain.Life.HealthPercent,him.breachAt,second);
            if(Stage==0)Begin(want,now,second?1:0);else if(want>Stage)Ask(want,now);
        }
        // Both boots are down: the second half starts on that.
        else if(phase==IronColossus.Phase.Breaching && Stage==0 && him.BreachTime>=6.8f)Begin(StageOf(him.Brain.Life.HealthPercent,him.breachAt,true),now,1);
        if(changeAt>=0 && now>=changeAt)Change();
        Recover(now);
        // The restart goes with his body: when the game is held, so is its piece.
        bool hold=Time.timeScale<=0 && piece.clip==restart && (held || piece.isPlaying);
        if(hold!=held){held=hold;if(hold)piece.Pause();else piece.UnPause();}
        warning.Step(now,dt);blow.Step(now,dt);open.Step(now,dt);death.Step(now,dt);
        enter=Mathf.MoveTowards(enter,1,dt/.6f);
        int off=1-on;
        if(changeAt<0)share[off]=Mathf.MoveTowards(share[off],0,whole[off]*dt/.4f);
        // By the clock and not by the frame: he falls in a slow moment, and the stage would linger under his last piece.
        if(Stage==0)share[on]=Mathf.MoveTowards(share[on],0,whole[on]*real/(phase==IronColossus.Phase.Fallen?.3f:.5f));
        if(!laid)overShare=Mathf.MoveTowards(overShare,0,dt);
        float full=level*AudioCuePlayer.MusicLevel*there*Mathf.Pow(10,-Dipped/20);
        for(int i=0;i<2;i++){deck[i].volume=share[i]*full*enter;if(share[i]<=0 && deck[i].isPlaying)deck[i].Stop();}
        over.volume=overShare*full;if(overShare<=0 && over.isPlaying)over.Stop();
        piece.volume=pieceShare*full;
        if(!him && share[on]<=0 && !piece.isPlaying)Destroy(gameObject);
    }
    bool Present()
    {
        var me=DungeonParty.Local<PlayerAttack>();
        if(!me || !me.TryGetComponent<Health>(out var life) || life.IsDead)return false;
        // His last piece is heard out wherever they walk then: the hall is open.
        return rang || him && him.World && him.World.InHall(me.transform.position,-2);
    }
    void Turn(IronColossus.Phase from,IronColossus.Phase to)
    {
        bool fought=from is IronColossus.Phase.Fighting or IronColossus.Phase.Breaching or IronColossus.Phase.Uncontained;
        if(to==IronColossus.Phase.Breaching){Halt();Play(restart,restartLevel);}
        else if(to==IronColossus.Phase.Fallen && fought)
        {
            Halt();
            // For whoever is there to see it. A boss found dead in a saved expedition has not just died.
            if(him && Present()){rang=true;Play(ending,deathLevel);}else piece.Stop();
        }
    }
    void Play(AudioClip clip,float loud){piece.Stop();held=false;piece.clip=clip;pieceShare=loud;piece.timeSamples=0;piece.Play();}
    // The stage goes, and what was waiting for the bar never comes.
    void Halt()
    {
        if(changeAt>=0){deck[1-on].Stop();share[1-on]=0;changeAt=-1;}
        laid=false;if(AudioSettings.dspTime<overFrom){over.Stop();overShare=0;}
        Stage=0;beatFrom=-1;
    }
    void Begin(int stage,double now,float heard)
    {
        // A hair ahead, so that the count and the first sample agree.
        Stage=stage;loopFrom=beatFrom=now+.02;enter=heard;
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
        on=1-on;loopFrom=changeAt;Stage=next;changeAt=-1;Changes++;
    }
    // A sound card taken away and given back stops everything: the stage goes on from where the count is.
    void Recover(double now)
    {
        var s=deck[on];
        if(Stage==0 || now<loopFrom+.3 || s.isPlaying || !s.clip)return;
        s.Play();s.timeSamples=(int)((now-loopFrom)*s.clip.frequency%s.clip.samples);
    }
    // Ten files, one at a time while he gets to his feet, so that none of them is read in the middle of a blow.
    void Load(IronColossus.Phase phase,double now)
    {
        if(loaded>=10 || phase is IronColossus.Phase.Dormant or IronColossus.Phase.Fallen || now<loadAt)return;
        var c=loaded<6?stages[loaded]:loaded<8?switches[loaded-6]:loaded==8?restart:ending;
        loadAt=now+.25;loaded++;if(c && c.loadState==AudioDataLoadState.Unloaded)c.LoadAudioData();
    }
}
