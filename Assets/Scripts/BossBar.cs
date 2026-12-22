using System.Collections.Generic;
using UnityEngine;

// The boss bar: one template for every boss with a hall, wide and thin and low in the middle of the screen, shown to
// whoever stands in the hall with him. BossLook gives it his colours and his likeness; this file reads the fight, keeps
// the bar's own clock, and draws it.
// In a fight it is quiet: who he is and what he has left. His second name shows as he enters and as he turns; the posture
// line only when it is worth pressing (half full, or broken). The bold shapes belong to three moments: the entrance, the
// turn at half his life, and his fall, when the bar is cut in two.
// Nothing here decides anything: health, halves of the fight and who is inside are read from the bosses and the plan.
[DefaultExecutionOrder(-49)]
public sealed class BossBar:MonoBehaviour
{
    public static readonly Color Black=UiGuild.Hex(0x0B0B10),White=UiGuild.Hex(0xFFF6E4);
    // What the fight says this frame.
    public struct Card
    {
        public bool here,fallen;
        public Object who;
        public BossLook look;
        public string title,second;
        public float health,posture;
        public bool broken;
        public int stage;
    }
    public static BossBar Live {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(Live)return;
        var o=new GameObject("Boss bar");DontDestroyOnLoad(o);Live=o.AddComponent<BossBar>();
    }

    // ---- reading the fight ----
    static Object variantOf;static BossVariants.Variant variant;
    static BossVariants.Variant VariantOf(Component boss)
    {
        if(variantOf==boss)return variant;
        variantOf=boss;var v=boss.GetComponent<BossVariant>();variant=v?v.Variant:null;
        return variant;
    }
    public static Card Read()
    {
        var c=new Card();
        var w=KistaWorld.Live;
        if(!w || w.plan==null || w.plan.boss<0 || w.plan.boss>=w.Rooms.Length)return c;
        c.fallen=w.plan.defeated;
        var me=DungeonParty.Local<PlayerAttack>();
        bool inside=me && !DungeonParty.Local<Health>().IsDead && w.InHall(me.transform.position,-2);
        if(w.Colossus)
        {
            var b=w.Colossus;c.who=b;c.look=BossLook.Colossus;
            bool up=b.Now is IronColossus.Phase.Rising or IronColossus.Phase.Fighting or IronColossus.Phase.Breaching or IronColossus.Phase.Uncontained;
            c.here=inside && up && b.Brain.Life!=null;
            if(!c.here)return c;
            var v=VariantOf(b);
            c.title=v?.name??IronColossus.Title;
            // His name alone until he has started again: the rest would give it away.
            bool named=b.Now==IronColossus.Phase.Uncontained || b.Now==IronColossus.Phase.Breaching && b.BreachTime>=6.8f;
            c.stage=named?2:1;c.second=named?v?.title??IronColossus.Subtitle:"";
            c.health=b.Brain.Life.HealthPercent;
            var p=b.Brain.posture;c.broken=p.Broken;c.posture=p.maximum>0?p.Value/p.maximum:0;
            if(p.Broken)c.posture=Mathf.Clamp01((p.Until-Time.time)/Mathf.Max(.1f,p.duration));
            return c;
        }
        if(w.Bishop)
        {
            var b=w.Bishop;c.who=b;c.look=BossLook.Bishop;
            // The bar steps aside for the scene in which the shell opens, and comes back as his.
            bool up=b.Now is SeaBishop.Phase.Rising or SeaBishop.Phase.Chapel or SeaBishop.Phase.Bishop;
            c.here=inside && up && b.Life!=null;
            if(!c.here)return c;
            bool risen=b.Now==SeaBishop.Phase.Bishop;var v=VariantOf(b);
            c.title=v?.name??(risen?SeaBishop.RisenTitle:SeaBishop.Title);
            c.stage=risen?2:1;c.second=v?.title??(risen?SeaBishop.RisenSubtitle:SeaBishop.Subtitle);
            c.health=b.Life.HealthPercent;
            var p=b.Brain.posture;c.broken=p.Broken;c.posture=p.maximum>0?p.Value/p.maximum:0;
            if(p.Broken)c.posture=Mathf.Clamp01((p.Until-Time.time)/Mathf.Max(.1f,p.duration));
            return c;
        }
        // The King, or a guest's copy of him.
        var k=w.Boss;
        c.who=w.King?w.King:w;c.look=BossLook.King;c.here=inside && k.shown;
        if(!c.here)return c;
        var kind=w.King?VariantOf(w.King):null;
        c.title=kind?.name??k.title;c.stage=k.stage==2?2:1;
        c.second=kind?.title??(c.stage==2?"The Unbound Sovereign":"The Forgotten King");
        c.health=k.health;c.broken=k.broken;c.posture=k.broken?1:k.posture;
        if(k.broken && w.King){var p=w.King.posture;c.posture=Mathf.Clamp01((p.Until-Time.time)/Mathf.Max(.1f,p.duration));}
        return c;
    }

    // ---- the bar's own clock (it stands still while the game is paused) ----
    public enum Moment { Away, Fight, Leaving, Falling }
    public Moment Now {get;private set;}
    public const float EnterTime=1.25f,LeaveTime=.22f,FallTime=1.9f,SecondFor=4.5f;
    float clock,began,stageAt=-99,hitAt=-99,hitBy,secondAt=-99,chip,chipFrom,postureShown;
    Card card;
    // What is drawn: his health as shown, and the part just lost, which follows it down.
    public float Shown {get;private set;}
    public float Chip=>chip;
    public string Title=>Now==Moment.Away?"":card.title;
    public int Stage=>card.stage;
    public float Posture=>postureShown;
    // His second name is on the screen.
    public bool Naming=>Now==Moment.Fight && clock-secondAt<SecondFor && !string.IsNullOrEmpty(card.second);
    public static bool Showing=>Live && Live.Now!=Moment.Away;
    public Rect Drawn {get;private set;}
    void Update()=>Step(Read(),Time.deltaTime);
    public void Step(Card c,float dt)
    {
        clock+=dt;
        if(Now!=Moment.Away && (!card.who || c.who && c.who!=card.who))Now=Moment.Away;
        if(c.here && Now is Moment.Away or Moment.Leaving)
        {
            Now=Moment.Fight;began=clock;secondAt=clock+.5f;stageAt=hitAt=-99;
            card=c;Shown=chip=c.health;postureShown=0;
        }
        else if(!c.here && Now==Moment.Fight)
        {
            Now=c.fallen?Moment.Falling:Moment.Leaving;began=clock;
            if(c.fallen){hitAt=clock;hitBy=1;chip=Mathf.Max(chip,Shown);Shown=0;}
        }
        if(Now==Moment.Leaving && clock-began>LeaveTime || Now==Moment.Falling && clock-began>FallTime)Now=Moment.Away;
        if(Now!=Moment.Fight)return;
        if(c.stage>card.stage){stageAt=clock;secondAt=clock+.25f;}
        if(c.health<Shown-.0005f)
        {
            hitBy=Mathf.Clamp01((Shown-c.health)*12);hitAt=clock;chipFrom=clock+.5f;
        }
        card=c;Shown=c.health;
        if(chip<Shown)chip=Shown;
        else if(clock>=chipFrom)chip=Mathf.MoveTowards(chip,Shown,dt*Mathf.Max(.12f,(chip-Shown)*5));
        // The posture line comes and goes as a whole; it does not follow every small press.
        bool worth=c.broken || c.posture>=.5f;
        postureShown=Mathf.MoveTowards(postureShown,worth?1:0,dt*6);
    }

    // ---- where it stands ----
    // The ability slots, and the marks that rise over them, end here (AbilityCaster.Bar, laid from the bottom centre).
    const float SlotsTop=180,Thick=20,Long=1120;
    struct Place{public float u,x,mid,length;}
    static Place At(float w,float h)
    {
        float k=Mathf.Max(1,h/1080f)*GameSettings.Scale;
        // The size of the bar follows the screen; the text size setting moves only its letters.
        float u=Mathf.Max(.5f,Mathf.Min(h/1080f,w/1500f));
        var p=new Place{u=u,length=Long*u};
        // His likeness hangs over the left end: the whole of it is centred, not the line alone.
        p.x=w*.5f-p.length*.5f+34*u;p.mid=h-SlotsTop*k-(Thick*.5f+15)*u;
        return p;
    }
    // The highest line it reaches: words that share the middle of the screen stand above this while a boss is here.
    public static float Top(float w,float h){var p=At(w,h);return p.mid-138*p.u;}
    // For a line of text `tall` pixels high that would otherwise stand at y.
    public static float Above(float y,float tall)=>Showing?Mathf.Min(y,Top(Screen.width,Screen.height)-tall-6):y;

    static bool Covered()
    {
        if(DeathScreen.Showing || ExpeditionJournal.Open || DungeonParty.Menu || ExpeditionTable.Reading || SettingsMenu.Live && SettingsMenu.Live.Open)return true;
        var c=DungeonParty.Local<CombatController>();
        return c && c.MenuOpen;
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || Now==Moment.Away || Covered())return;
        GUI.depth=8;
        Paint(Screen.width,Screen.height);
    }
    // A trial's picture: the bar as it stands now, over whatever is in the texture already.
    public void PaintTo(RenderTexture on){UiGuild.Begin(on);Paint(on.width,on.height);UiGuild.End();}
    public void Paint(float w,float h)
    {
        if(Now==Moment.Away || !BossInk.Begin(w,h))return;
        try
        {
            var p=At(w,h);float t=clock-began;
            bool still=UiGuild.ReducedMotion;
            if(Now==Moment.Leaving)
            {
                float k=Mathf.Clamp01(t/LeaveTime);
                BossInk.Alpha=1-k;if(!still)BossInk.Piece.o=new Vector2(60*k*k*p.u,0);
                Whole(p,99);
            }
            else if(Now==Moment.Falling)Fall(p,t,still);
            else
            {
                if(still)BossInk.Alpha=Mathf.Clamp01(t/.2f);
                // A blow shakes the whole of it for a moment, a heavy one more.
                float s=clock-hitAt;
                if(!still && s<.18f){float f=(1-s/.18f)*(1.5f+5*hitBy)*p.u;BossInk.Piece.o=new Vector2(Mathf.Sin(s*150)*f,Mathf.Cos(s*118)*f*.6f);}
                Whole(p,still?99:t);
            }
        }
        finally{BossInk.End();Drawn=BossInk.Bounds;}
    }

    // ---- his fall: the last of it goes, one bright line runs along the bar, and the two halves slide apart ----
    void Fall(Place p,float t,bool still)
    {
        if(still){BossInk.Alpha=1-Mathf.Clamp01((t-.9f)/.3f);Whole(p,99);return;}
        const float cut=.42f;
        var a=new Vector2(p.x-60*p.u,p.mid+44*p.u);var b=new Vector2(p.x+p.length+40*p.u,p.mid-30*p.u);
        var along=(b-a).normalized;var up=new Vector2(along.y,-along.x);
        if(t<cut)Whole(p,99);
        else
        {
            float k=t-cut,open=1-Mathf.Pow(1-Mathf.Clamp01(k/.3f),3),go=Mathf.Clamp01((k-.55f)/(FallTime-cut-.55f));
            foreach(int side in new[]{1,-1})
            {
                BossInk.Alpha=1-go*go;
                BossInk.Piece=BossInk.Move.About((a+b)*.5f,side*-1.1f*(open+go),1,(along*side*26*(open+1.6f*go)+up*side*(7*open+26*go*go))*p.u);
                BossInk.Cut(a,up*side);Whole(p,99);BossInk.Uncut();
            }
            BossInk.Piece=BossInk.Move.None;BossInk.Alpha=1;
        }
        // The stroke itself.
        float q=(t-cut+.09f)/.34f;
        if(q>0 && q<1)
        {
            float head=UiGuild.EaseOut(Mathf.Clamp01(q*2.2f)),tail=Mathf.Clamp01(q*1.5f-.5f),thick=5*p.u*(1-q);
            var from=Vector2.Lerp(a,b,tail)-along*60*p.u;var to=Vector2.Lerp(a,b,head)+along*60*p.u;var mid=(from+to)*.5f;
            BossInk.Quad(from,mid+up*thick,to,mid-up*thick,White);
        }
    }

    // ---- the bar ----
    static readonly Vector2[] track=new Vector2[8];
    static readonly Vector2[] moved=new Vector2[16];
    static readonly Vector2[] star=new Vector2[22];
    // t: seconds since it entered (a large number: long since).
    void Whole(Place p,float t)
    {
        var look=card.look;float u=p.u;int cuts=BossInk.Cuts;
        int stage=card.stage;
        float turn=clock-stageAt;bool moving=!UiGuild.ReducedMotion;
        // The turn: a bright slash crosses the bar and his new colours follow behind it.
        float sweep=moving && Now==Moment.Fight?Mathf.Clamp01(turn/.45f):1;
        Color life=look.life[stage>1?1:0],was=look.life[0];
        // Nearly done: the colour beats, slowly.
        if(Shown<=.2f && Shown>0 && moving)life=Color.Lerp(life,White,.16f+.16f*Mathf.Sin(clock*5));

        // It shoots out of him from left to right; he lands first.
        float draw=UiGuild.EaseOut(Mathf.Clamp01((t-.1f)/.32f));
        float x0=p.x+look.from*u,x1=p.x+p.length,half=Thick*.5f*u,y=p.mid;
        float end=Mathf.Lerp(x0,x1+70*u,draw);
        bool drawing=draw<1;
        if(moving)Burst(p,t,turn,life);
        if(drawing)BossInk.Cut(new(end,y),new(-1,-.45f));
        int n=0;
        if(look.blade)
        {
            track[n++]=new(x0,y-half);track[n++]=new(x1-34*u,y-half);track[n++]=new(x1+16*u,y+half*.35f);track[n++]=new(x1-14*u,y+half);track[n++]=new(x0,y+half);
        }
        else
        {
            track[n++]=new(x0,y-half);track[n++]=new(x1,y-half);track[n++]=new(x1,y+half);track[n++]=new(x0,y+half);
        }
        var heart=new Vector2((x0+x1)*.5f,y);
        // One coloured edge under the black, off to the lower right: the slant that ties the bar to his name.
        BossInk.Quad(new(x0+30*u,y+half),new(x0+p.length*.46f,y+half),new(x0+p.length*.40f,y+half+9*u),new(x0+44*u,y+half+7*u),UiGuild.A(look.trim[stage>1?1:0],1-postureShown));
        Name(p,look,stage,t);
        BossInk.Shape(track,n,Black,heart,4.5f*u);
        BossInk.Shape(track,n,UiGuild.Hex(0x2A2A33),heart);
        // What was just lost, then what is left. Both are the track itself, cut along a slant.
        float fill=Mathf.Clamp01((t-.35f)/.75f);fill=t<EnterTime?UiGuild.EaseOut(fill):1;
        float left=Mathf.Min(Shown,fill),lost=Mathf.Min(chip,fill);
        if(Now==Moment.Falling)lost=chip*(1-UiGuild.EaseOut(Mathf.Clamp01((clock-began)/.38f)));
        float X(float part)=>Mathf.Lerp(x0,x1+(look.blade?16:0)*u+half*.45f,part);
        void Part(float part,Color c)
        {
            if(part<=.0005f)return;
            int keep=BossInk.Cuts;BossInk.Cut(new(X(part),y),new(-1,-.45f));
            BossInk.Shape(track,n,c,heart);
            // A lighter upper edge: a blade's, or the glow on iron.
            BossInk.Quad(new(x0,y-half),new(x1-(look.blade?34*u:0),y-half),new(x1-(look.blade?22*u:0),y-half+4*u),new(x0,y-half+4*u),UiGuild.A(White,.24f*c.a));
            BossInk.Uncut(keep);
        }
        if(lost>left+.001f)Part(lost,White);
        if(sweep<1)
        {
            float at=Mathf.Lerp(x0-60*u,x1+90*u,sweep);
            Part(left,was);
            int keep=BossInk.Cuts;BossInk.Cut(new(at,y),new(-1,-.45f));Part(left,life);BossInk.Uncut(keep);
            BossInk.Slip(new Rect(at-22*u,y-half-7*u,34*u,Thick*u+14*u),14*u,White);
        }
        else Part(left,life);
        // The place his health ends at, marked in white so it can be read at a glance.
        if(left>.004f && left<.996f)
        {
            float x=X(left);
            BossInk.Quad(new(x-1.5f*u+half*.45f,y-half),new(x+1.5f*u+half*.45f,y-half),new(x+1.5f*u-half*.45f,y+half),new(x-1.5f*u-half*.45f,y+half),White);
        }
        // A blow lights the bar for two frames.
        float blow=clock-hitAt;
        if(blow<.07f && moving)Part(left,UiGuild.A(White,.55f));
        if(!look.blade)
        {
            // The iron cap on the far end.
            float x=x1-1*u;
            BossInk.Quad(new(x,y-15*u),new(x+13*u,y-13*u),new(x+13*u,y+13*u),new(x,y+15*u),Black,4*u);
            BossInk.Quad(new(x,y-15*u),new(x+13*u,y-13*u),new(x+13*u,y+13*u),new(x,y+15*u),look.mid);
            BossInk.Quad(new(x,y-15*u),new(x+13*u,y-13*u),new(x+13*u,y-6*u),new(x,y-6*u),look.light);
        }
        // Posture: a thin line under the bar that closes on the middle, shown when it matters.
        if(postureShown>0 && Now==Moment.Fight)
        {
            float py=y+half+12.5f*u,cx=(p.x+x1)*.5f,wide=p.length*.36f*postureShown,th=2.5f*u;
            float at=wide*Mathf.Clamp01(card.posture);
            BossInk.Slip(new Rect(cx-wide,py-th,wide*2,th*2),2*u,Black,2*u);
            BossInk.Slip(new Rect(cx-at,py-th,at*2,th*2),2*u,card.broken?White:card.posture>=.8f?UiGuild.Ember:UiGuild.Sun);
        }
        BossInk.Uncut(cuts);
        Likeness(p,look,stage,t,turn,life,moving);
    }

    // The burst behind him, only as he arrives and as he turns.
    void Burst(Place p,float t,float turn,Color life)
    {
        float u=p.u,since=Mathf.Min(t,turn);
        if(since>=.7f || Now!=Moment.Fight)return;
        float open=UiGuild.EaseOut(Mathf.Clamp01(since/.14f)),shut=Mathf.Clamp01((since-.38f)/.32f);
        var c=new Vector2(p.x-58*u,p.mid-42*u);
        for(int i=0;i<star.Length;i++)
        {
            float a=i*Mathf.PI*2/star.Length+since*.35f,r=(i%2==0?92+((i*37)%5)*10:50)*u*open*(1-shut);
            star[i]=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
        }
        BossInk.Shape(star,star.Length,Black,c,6*u*(1-shut));
        BossInk.Shape(star,star.Length,life,c);
    }
    // Him, in front of the bar's left end.
    void Likeness(Place p,BossLook look,int stage,float t,float turn,Color life,bool moving)
    {
        float u=p.u;
        var foot=new Vector2(p.x-50*u,p.mid+19*u);
        // He comes in large and lands. At the turn he starts forward again.
        float land=Mathf.Clamp01(t/.16f),scale=Mathf.Lerp(1.55f,1,UiGuild.EaseOut(land));
        if(moving && turn<.4f)scale+=.13f*(1-UiGuild.EaseOut(turn/.4f));
        var keep=BossInk.Local;float alpha=BossInk.Alpha;
        BossInk.Alpha=alpha*land;
        var into=BossInk.Move.About(foot,0,scale);
        BossInk.Local=into;
        // The black around him first, so that no part's edge cuts across another.
        foreach(var part in look.parts)if(part.mass && part.In(stage) && !(part.from>1 && !look.whole && Now==Moment.Falling))Lay(part,Black,4.5f*u);
        foreach(var part in look.parts)if(part.In(stage) && !(part.from>1 && !look.whole && Now==Moment.Falling))Lay(part,Now==Moment.Falling && part.tone is BossLook.Tone.Glow or BossLook.Tone.Life?look.dark:look.Of(part.tone,stage,life),0);
        BossInk.Local=keep;BossInk.Alpha=alpha;
        void Lay(BossLook.Part part,Color c,float grow)
        {
            for(int i=0;i<part.p.Length;i++)moved[i]=new(p.x+part.p[i].x*u,p.mid+part.p[i].y*u);
            BossInk.Shape(moved,part.p.Length,c,new(p.x+part.heart.x*u,p.mid+part.heart.y*u),grow);
        }
    }

    // ---- his name ----
    static readonly HashSet<string> small=new(){"THE","OF"};
    static string raised,raisedFrom;static string[] words;
    void Name(Place p,BossLook look,int stage,float t)
    {
        float u=p.u;
        if(raisedFrom!=card.title){raisedFrom=card.title;raised=(card.title??"").ToUpperInvariant();words=raised.Split(' ');}
        float size=Mathf.Min(GameSettings.Scale,1.3f);
        int big=Mathf.Max(12,Mathf.RoundToInt(38*u*size)),low=Mathf.Max(9,Mathf.RoundToInt(21*u*size)),sub=Mathf.Max(10,Mathf.RoundToInt(20*u*size));
        string second=(card.second??"").ToUpperInvariant();
        BossInk.Ask(raised,big);BossInk.Ask(raised,low);BossInk.Ask(second,sub);
        const float lean=.2f;float gap=big*.22f,track=big*.035f;
        float wide=-gap;
        foreach(var w in words){int px=small.Contains(w)?low:big;wide+=BossInk.Wide(w,px)+w.Length*track+gap;}
        float cap=BossInk.Cap(big),x=p.x+34*u,line=p.mid-Thick*.5f*u-12*u,top=line-cap;
        // The black it stands on is one piece with the bar.
        float show=UiGuild.EaseOut(Mathf.Clamp01((t-.22f)/.2f));
        if(show<=0)return;
        int cuts=BossInk.Cuts;
        float left=p.x-10*u,right=x+wide+26*u;
        BossInk.Quad(new(left,top-7*u),new(Mathf.Lerp(left,right+12*u,show),top-10*u),new(Mathf.Lerp(left,right-6*u,show),p.mid-4*u),new(left,p.mid-4*u),UiGuild.A(Black,.94f));
        var keep=BossInk.Local;float alpha=BossInk.Alpha;int k=0;
        foreach(var w in words)
        {
            bool minor=small.Contains(w);int px=minor?low:big;var ink=minor?look.trim[stage>1?1:0]:White;
            foreach(char ch in w)
            {
                float step=BossInk.Step(ch,px);
                float a=Mathf.Clamp01((t-.3f-k*.018f)/.12f);k++;
                if(a>0)
                {
                    // Every letter is struck into place; once down it stands in one clean slanted line.
                    float e=UiGuild.EaseOut(a);var at=new Vector2(x+step*.5f,line-cap*.5f);
                    var m=BossInk.Move.About(at,(1-e)*(k%2==0?16:-13),1+(1-e)*1.1f);
                    // The slant, about the line they stand on.
                    m.o+=m.y*0;var s=new BossInk.Move{x=m.x,y=m.y-m.x*lean,o=m.o+m.x*(lean*line)};
                    BossInk.Local=s;BossInk.Alpha=alpha*a;
                    BossInk.Letter(ch,px,x,line,ink);
                }
                x+=step+track;
            }
            x+=gap;
        }
        BossInk.Local=keep;BossInk.Alpha=alpha;
        // His second name, a coloured slip beside the first, for as long as it takes to read.
        float s0=clock-secondAt;
        if(second=="" || Now!=Moment.Fight || s0<0 || s0>SecondFor)return;
        float inn=UiGuild.EaseOut(Mathf.Clamp01(s0/.18f)),gone=Mathf.Clamp01((s0-SecondFor+.2f)/.2f);
        float ww=BossInk.Wide(second,sub),sc=BossInk.Cap(sub),sy=p.mid-Thick*.5f*u-14*u;
        float sx=right+26*u+(UiGuild.ReducedMotion?0:(1-inn)*50*u);
        BossInk.Alpha=alpha*inn*(1-gone);
        BossInk.Slip(new Rect(sx,sy-sc-7*u,ww+22*u,sc+14*u),7*u,Black,4*u);
        BossInk.Slip(new Rect(sx,sy-sc-7*u,ww+22*u,sc+14*u),7*u,look.trim[stage>1?1:0]);
        BossInk.Local=new BossInk.Move{x=new(1,0),y=new(-lean,1),o=new(lean*sy,0)};
        BossInk.Line(second,sub,sx+13*u,sy,Black);
        BossInk.Local=keep;BossInk.Alpha=alpha;BossInk.Uncut(cuts);
    }
}
