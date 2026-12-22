using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The death screen, for every death: what went down with you by DeathRules (worn, carried, and the caravan's cargo),
// thing by thing, and what it was worth. Drawn in the game over screen's look (GameOverCutaway.cs): the slanted black band
// with its red edge, lapis and bone, and the character's own face before the ember sky (DeathPortrait.cs) beside it.
// DeathScreen.cs opens it and owns the button.
// Everything is a pure function of time and size through UiGuild's two backends, so a trial photographs what is played.
public static class LootLostCard
{
    public const string Title="YOU DIED";
    public const int Rows=6;
    // Alone: the expedition is over. Party: the others go on, the things lie on the body. Fallen: a whole party down, the host
    // brings it home.
    public enum Mode{Alone,Party,Fallen}
    public sealed class Data
    {
        public Mode mode;
        public string Reason=>mode==Mode.Party?"Your party fights on.":mode==Mode.Fallen?"No one is left standing.":"The dungeon keeps everything you brought.";
        public string ButtonLabel=>mode==Mode.Party?"KEEP WATCHING":"RETURN TO CAMP";
        public string Hint=>mode==Mode.Party?"ENTER  keep watching":"ENTER  return to camp";
        public string TotalLabel=>mode==Mode.Party?"AT RISK":"WORTH";
        public List<(string name,int count,int worth)> rows=new();
        public int moreThings,moreWorth,things,worth;
        public string also="",kept="";
    }
    // What its owner lost in falling, dearest first. In the dungeon only; elsewhere a fall costs nothing.
    public static Data From(Inventory bag,IEnumerable<LootItemData> cargo,string bonuses,Mode mode=Mode.Alone)
    {
        var d=new Data{mode=mode};
        var pack=new List<LootItemData>();
        if(bag)pack.AddRange(bag.items.Where(i=>i!=null && (i.equipped?DeathRules.equipment:DeathRules.carriedLoot)==OnDeath.Lost));
        // The others may still bring the cargo home.
        bool cargoGone=mode!=Mode.Party && DeathRules.caravanCargo==OnDeath.Lost;
        int loaded=0;
        if(cargoGone && cargo!=null)foreach(var i in cargo)if(i!=null){pack.Add(i);loaded+=Mathf.Max(1,i.quantity);}
        // The same thing carried in several stacks is one line.
        var all=pack.GroupBy(i=>i.itemName).Select(g=>(name:g.Key,count:g.Sum(i=>Mathf.Max(1,i.quantity)),worth:g.Sum(i=>Mathf.Max(0,i.value)*Mathf.Max(1,i.quantity)))).OrderByDescending(r=>r.worth).ThenBy(r=>r.name).ToList();
        d.things=all.Sum(r=>r.count);d.worth=all.Sum(r=>r.worth);
        int shown=all.Count<=Rows?all.Count:Rows-1;
        d.rows=all.Take(shown).ToList();
        d.moreThings=all.Skip(shown).Sum(r=>r.count);d.moreWorth=all.Skip(shown).Sum(r=>r.worth);
        if(d.things==0)d.rows.Add(("Nothing carried",0,0));
        int worn=bag?bag.items.Count(i=>i!=null && i.equipped):0,carried=bag?bag.items.Count(i=>i!=null && !i.equipped):0,gold=bag?bag.gold:0;
        string Pieces(int n)=>$"{n} piece{(n==1?"":"s")}";
        var kit=DeathRules.equipment==OnDeath.Lost && DeathRules.startingGear?StartingArmory.DayOneGear():new List<LootItemData>();
        string wake=kit.Count>0?"your starting gear: "+string.Join(", ",kit.Select(i=>i.itemName)):"";
        if(mode==Mode.Party)
        {
            d.also="Your things lie on your body. The party can take them, and keeps what it takes.";
            d.kept="Back at camp you wake at full health"+(gold>0?$" with your {gold:N0} gold":"")+(wake!=""?(gold>0?" and ":" with ")+wake:"")+"."+(DeathRules.caravanCargo==OnDeath.Lost?" If no one makes it back, the caravan's cargo is lost too.":"");
            return d;
        }
        var also=new List<string>();
        if(loaded>0)also.Add($"the caravan's cargo ({loaded} thing{(loaded==1?"":"s")}, counted above)");
        if(DeathRules.purchasedBonuses==OnDeath.Lost && !string.IsNullOrWhiteSpace(bonuses))also.Add("bought bonuses ("+bonuses.Trim().TrimEnd('.')+")");
        if(DeathRules.gold==OnDeath.Lost && gold>0)also.Add($"{gold:N0} gold");
        also.Add("the day");
        d.also="Also lost: "+string.Join(", ",also)+".";
        var kept=new List<string>();
        if(DeathRules.equipment!=OnDeath.Lost && worn>0)kept.Add($"what you wear ({Pieces(worn)})");
        if(DeathRules.carriedLoot!=OnDeath.Lost && carried>0)kept.Add($"what you carry ({Pieces(carried)})");
        if(DeathRules.gold!=OnDeath.Lost && gold>0)kept.Add($"{gold:N0} gold");
        if(!cargoGone)kept.Add("the caravan's cargo");
        kept.Add("everything you have learned");
        d.kept="Kept: "+string.Join(", ",kept)+". You wake at camp at full health"+(wake!=""?" in "+wake:"")+".";
        return d;
    }

    // ---- layout: one column of measured text on the left, the ember panel on the right ------------------------------------
    public sealed class Layout
    {
        public float W,H,s,bandY,bandHalf,titleSize,reasonSize,rowSize,rowH,totalSize,noteSize,buttonSize,hintSize,stripe,pad,artX;
        public Rect title,reason,panel,rows,total,note,button,hint,stack;
        public List<string> noteLines=new();
        public Data data;
        public Rect DrawnButton{get{float g=Mathf.Abs(GameOverCutaway.Lean)*button.height*.5f;return new Rect(button.x-g,button.y,button.width+2*g,button.height);}}
        public (string name,Rect rect)[] Items=>new[]{("title",title),("reason",reason),("rows",rows),("total",total),("note",note),("button",DrawnButton),("hint",hint)};
    }
    static Layout cached;
    public static Layout Measure(float W,float H,Data d)
    {
        if(cached!=null && cached.W==W && cached.H==H && cached.data==d)return cached;
        var L=new Layout{W=W,H=H,data=d};
        string Reason=d.Reason,ButtonLabel=d.ButtonLabel,Hint=d.Hint;
        float s=Mathf.Min(W/1920f,H/1080f);
        float rad=Mathf.Abs(GameOverCutaway.Tilt)*Mathf.Deg2Rad,sin=Mathf.Sin(rad),cos=Mathf.Cos(rad),tan=Mathf.Tan(rad);
        float left=Mathf.Round(W*.06f),safeH=H*.9f;
        int lines=d.rows.Count+(d.moreThings>0?1:0);
        for(int pass=0;pass<6;pass++)
        {
            float colW=Mathf.Round(Mathf.Min(W*.54f,1060*s)),cx=left+colW*.5f;
            float perPx=GameOverCutaway.HeavyWidth(Title,100)/100f;
            float titleSize=Mathf.Max(22,Mathf.Round(Mathf.Min(120*s,colW*.86f/Mathf.Max(.01f,perPx))));
            float tw=GameOverCutaway.HeavyWidth(Title,titleSize)+titleSize*Mathf.Abs(GameOverCutaway.Lean)*.74f,th=titleSize*.74f;
            float boxW=tw*cos+th*sin,boxH=tw*sin+th*cos;
            float half=Mathf.Round(Mathf.Max(th*.5f+20*s,32*s)),edge=Mathf.Max(2,Mathf.Round(8*s));
            float bandBlock=Mathf.Ceil(Mathf.Max(boxH,2*(half+edge)+colW*tan));
            float reasonSize=Mathf.Max(13,Mathf.Round(30*s)),reasonH=Mathf.Round(reasonSize*1.3f);
            // The reason fits the column at any size.
            float rw=GameOverCutaway.HeavyWidth(Reason,reasonSize)+reasonSize*Mathf.Abs(GameOverCutaway.Lean);
            if(rw>colW){reasonSize=Mathf.Max(10,Mathf.Floor(reasonSize*colW/rw));rw=GameOverCutaway.HeavyWidth(Reason,reasonSize)+reasonSize*Mathf.Abs(GameOverCutaway.Lean);}
            float pad=Mathf.Round(Mathf.Max(9,24*s)),stripe=Mathf.Max(3,Mathf.Round(8*s));
            float rowSize=Mathf.Max(13,Mathf.Round(27*s)),rowH=Mathf.Round(rowSize*1.5f);
            float totalSize=Mathf.Max(18,Mathf.Round(46*s)),totalH=Mathf.Round(totalSize*1.3f);
            float noteSize=Mathf.Max(12,Mathf.Round(20*s));
            float inner=colW-2*pad-stripe;
            var nl=new List<string>(UiGuild.Lines(d.also,noteSize,false,inner,2));
            nl.AddRange(UiGuild.Lines(d.kept,noteSize,false,inner,3));
            float noteH=nl.Count*UiGuild.LineHeight(noteSize),between=Mathf.Round(12*s);
            float rowsH=lines*rowH,panelH=pad+rowsH+between+totalH+between+noteH+pad;
            float buttonH=Mathf.Max(34,Mathf.Round(62*s)),buttonSize=Mathf.Round(buttonH*.42f),buttonW=GameOverCutaway.HeavyWidth(ButtonLabel,buttonSize)+80*s;
            float hintSize=Mathf.Max(11,Mathf.Round(17*s)),hintH=UiGuild.LineHeight(hintSize);
            float g1=Mathf.Round(12*s),g2=Mathf.Round(18*s),g3=Mathf.Round(26*s),g4=Mathf.Round(12*s);
            float total=bandBlock+g1+reasonH+g2+panelH+g3+buttonH+g4+hintH;
            if(total>safeH && pass<5){s*=safeH/total*.97f;continue;}
            float top=Mathf.Round((H-total)*.5f);
            L.s=s;L.titleSize=titleSize;L.bandHalf=half;L.reasonSize=reasonSize;L.rowSize=rowSize;L.rowH=rowH;L.totalSize=totalSize;
            L.noteSize=noteSize;L.buttonSize=buttonSize;L.hintSize=hintSize;L.stripe=stripe;L.pad=pad;L.noteLines=nl;
            L.bandY=top+bandBlock*.5f;
            L.title=new Rect(cx-boxW*.5f,L.bandY-boxH*.5f,boxW,boxH);
            float y=top+bandBlock+g1,x=left+stripe+pad;
            L.reason=new Rect(cx-rw*.5f,y,rw,reasonH);y+=reasonH+g2;
            L.panel=new Rect(left,y,colW,panelH);
            L.rows=new Rect(x,y+pad,inner,rowsH);
            L.total=new Rect(x,L.rows.yMax+between,inner,totalH);
            L.note=new Rect(x,L.total.yMax+between,inner,noteH);
            y+=panelH+g3;
            L.button=new Rect(Mathf.Round(cx-buttonW*.5f),y,Mathf.Round(buttonW),buttonH);y+=buttonH+g4;
            float hw=UiGuild.Width(Hint,hintSize);
            L.hint=new Rect(cx-hw*.5f,y,hw,hintH);
            L.stack=new Rect(left,top,colW,total);
            // Where the picture begins; on a wide screen the bar moves out to the picture's own edge (its face panel starts there).
            L.artX=Mathf.Max(left+colW+Mathf.Round(W*.05f),Mathf.Round(W-H*.545f));
            break;
        }
        return cached=L;
    }
    // Everything that would collide or leave the screen, or reach into the ember panel. Empty when clean.
    public static List<string> Problems(Layout L)
    {
        var bad=new List<string>();var items=L.Items;
        for(int i=0;i<items.Length;i++)
        {
            var r=items[i].rect;
            if(r.xMin<0 || r.yMin<0 || r.xMax>L.W || r.yMax>L.H)bad.Add(items[i].name+" off screen "+r);
            if(r.xMax>L.artX)bad.Add(items[i].name+" reaches into the picture");
            for(int j=i+1;j<items.Length;j++)if(r.Overlaps(items[j].rect))bad.Add(items[i].name+" overlaps "+items[j].name);
        }
        return bad;
    }

    // ---- drawing. t: seconds since the card opened; ready: the button can be pressed. ----------------------------------------
    public const float FaceAt=.18f,RowsAt=.42f,RowEvery=.06f;
    public static float TotalAt(Data d)=>RowsAt+RowEvery*(d.rows.Count+1)+.05f;
    public static void Draw(float t,float W,float H,Data d,bool ready)
    {
        var L=Measure(W,H,d);
        float s=L.s;
        UiGuild.Fill(new Rect(0,0,W,H),UiGuild.A(Color.Lerp(Color.black,GameOverCutaway.Deep,.55f),Mathf.Clamp01(t/.12f)));
        // The character's face slams in from the right before the ember sky, cut off by a slanted black bar with a red edge.
        float ka=GameOverCutaway.Slam(t-.05f,.1f);
        if(ka>=0)
        {
            float dx=(1-ka)*W*.5f,x=L.artX-H*.17f,w=W-x;
            UiGuild.Draw(new Rect(x+dx,0,w,H),DeathPortrait.Sky,new Rect(0,0,1,1),Color.white);
            UiGuild.Fill(new Rect(x+dx,0,w,H),UiGuild.A(Color.black,.18f));
            // The picture is as high as the screen, its middle over the middle of what the bar leaves open, cut at the screen's edge.
            float kf=GameOverCutaway.Slam(t-FaceAt,.12f);
            if(kf>=0 && DeathPortrait.Face is Texture face && face)
            {
                dx=(1-kf)*W*.5f;
                float fw=H*face.width/face.height,fx=(L.artX+W)*.5f+H*.02f-fw*.5f,shown=Mathf.Clamp01((W-fx-Mathf.Min(dx,0))/fw);
                UiGuild.Draw(new Rect(fx+dx,0,fw*shown,H),face,new Rect(0,0,shown,1),Color.white);
                dx=(1-ka)*W*.5f;
            }
            var keep=UiGuild.Matrix;var shear=Matrix4x4.identity;shear.m01=GameOverCutaway.Lean;
            UiGuild.Matrix=keep*Matrix4x4.Translate(new Vector3(0,H*.5f,0))*shear*Matrix4x4.Translate(new Vector3(0,-H*.5f,0));
            var back=Color.Lerp(Color.black,GameOverCutaway.Deep,.55f);
            UiGuild.Fill(new Rect(L.artX-H*.4f+dx,-2,H*.4f,H+4),back);
            UiGuild.Fill(new Rect(L.artX+dx,-2,Mathf.Round(22*s),H+4),Color.black);
            UiGuild.Fill(new Rect(L.artX+dx+Mathf.Round(22*s),-2,Mathf.Max(2,Mathf.Round(6*s)),H+4),GameOverCutaway.Red);
            UiGuild.Matrix=keep;
        }
        // The band, as on the game over screen, with its own word.
        float kb=GameOverCutaway.Slam(t-.1f,.1f);
        if(kb>=0)
        {
            float edge=Mathf.Max(2,Mathf.Round(8*s)),cx=L.stack.center.x,cy=L.bandY,off=(1-kb)*-W*1.4f;
            var keep=UiGuild.Matrix;
            UiGuild.Rotate(GameOverCutaway.Tilt,new Vector2(cx,cy));
            var band=new Rect(-W*.4f+off,cy-L.bandHalf,W*1.9f,L.bandHalf*2);
            UiGuild.Fill(band,Color.black);
            UiGuild.Fill(new Rect(band.x,band.y-edge,band.width,edge),GameOverCutaway.Red);
            UiGuild.Fill(new Rect(band.x,band.yMax,band.width,Mathf.Max(2,Mathf.Round(edge*.5f))),UiGuild.Bone);
            float kt=GameOverCutaway.Slam(t-.16f,.1f);
            if(kt>=0)
            {
                var inner=UiGuild.Matrix;
                UiGuild.Scale(1.45f-.45f*kt,new Vector2(cx,cy));
                GameOverCutaway.HeavyText(cx,cy-L.titleSize*.66f,Title,L.titleSize,UiGuild.Bone,0);
                UiGuild.Matrix=inner;
            }
            UiGuild.Matrix=keep;
        }
        float kr=GameOverCutaway.Slam(t-.26f);
        if(kr>=0)GameOverCutaway.HeavyText(L.reason.center.x-(1-kr)*W*.7f,L.reason.y,d.Reason,L.reasonSize,GameOverCutaway.Cyan,0);
        float kp=GameOverCutaway.Slam(t-.32f);
        if(kp>=0)
        {
            float dx=-(1-kp)*W*.7f;
            UiGuild.Fill(new Rect(L.panel.x+dx,L.panel.y,L.panel.width,L.panel.height),UiGuild.A(Color.black,.9f));
            UiGuild.Fill(new Rect(L.panel.x+dx,L.panel.y,L.stripe,L.panel.height),GameOverCutaway.Lapis);
        }
        // The things, dearest first, one after another.
        int n=d.rows.Count+(d.moreThings>0?1:0);
        for(int i=0;i<n;i++)
        {
            float k=GameOverCutaway.Slam(t-RowsAt-RowEvery*i);
            if(k<0)continue;
            bool rest=i==d.rows.Count;
            float x=L.rows.x-(1-k)*W*.5f,y=L.rows.y+i*L.rowH+Mathf.Round((L.rowH-UiGuild.LineHeight(L.rowSize))*.5f);
            int worth=rest?d.moreWorth:d.rows[i].worth;
            string what=rest?$"and {d.moreThings:N0} more":d.rows[i].name+(d.rows[i].count>1?$"  x{d.rows[i].count}":"");
            string gold=worth>0?$"{worth:N0}g":"-";
            float gw=UiGuild.Width(gold,L.rowSize,true);
            UiGuild.Text(x,y,UiGuild.Fit(what,L.rowSize,!rest,L.rows.width-gw-24*s),L.rowSize,rest?UiGuild.Silver:UiGuild.Bone,!rest);
            UiGuild.Text(x+L.rows.width,y,gold,L.rowSize,rest?UiGuild.Silver:UiGuild.Bone,true,1);
            if(i<n-1)UiGuild.Fill(new Rect(x,L.rows.y+(i+1)*L.rowH-1,L.rows.width,1),UiGuild.A(UiGuild.Silver,.16f));
        }
        float at=TotalAt(d),kw=GameOverCutaway.Slam(t-at,.1f);
        if(kw>=0)
        {
            UiGuild.Fill(new Rect(L.total.x,L.total.y-Mathf.Round(6*s),L.total.width*Mathf.Clamp01(kw),Mathf.Max(2,Mathf.Round(3*s))),GameOverCutaway.Red);
            GameOverCutaway.HeavyText(L.total.x+L.totalSize*.12f,L.total.y+Mathf.Round(L.totalSize*.294f),d.TotalLabel,L.totalSize*.7f,GameOverCutaway.Cyan,-1);
            // Counted up in a third of a second.
            int worth=Mathf.RoundToInt(d.worth*Mathf.Clamp01((t-at)/.35f));
            GameOverCutaway.HeavyText(L.total.xMax-L.totalSize*.15f,L.total.y,$"{worth:N0}g",L.totalSize,UiGuild.Sun,1);
        }
        float kn=GameOverCutaway.Slam(t-at-.12f);
        if(kn>=0)
        {
            float lh=UiGuild.LineHeight(L.noteSize),dx=-(1-kn)*W*.5f;
            for(int i=0;i<L.noteLines.Count;i++)UiGuild.Text(L.note.x+dx,L.note.y+i*lh,L.noteLines[i],L.noteSize,UiGuild.Silver);
        }
        float kc=GameOverCutaway.Slam(t-at-.2f);
        if(kc>=0)
        {
            GameOverCutaway.Plate(new Rect(L.button.x-(1-kc)*W*.6f,L.button.y,L.button.width,L.button.height),true,ready,d.ButtonLabel,L.buttonSize);
            UiGuild.Text(L.hint.x,L.hint.y,d.Hint,L.hintSize,UiGuild.A(UiGuild.Silver,ready?.9f:.4f));
        }
    }
}
