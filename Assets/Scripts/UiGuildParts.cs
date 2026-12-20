using UnityEngine;

// The shared controls of the guild seal language (see UiGuild.cs). Each draws from the authored marks and live text, and
// reports a click when it is a control. Rest is bone on a local ink field; a pointer adds a small notch; the focus of
// keys or pad lays the sun pennant BEHIND the word and turns the word to ink; a press squeezes; a commit takes a seal.
public static partial class UiGuild
{
    // ---- fields ---------------------------------------------------------------------------------------------------------
    // The local ink field a menu sits on: hand-cut corners, a soft shadow that fades toward the world, no frame.
    // lean: the edge that faces the world is cut on a slant (units of width at the top), +right edge, -left edge.
    public static void Field(Rect r,float u,float alpha=.9f,float lean=0)
    {
        r=Snap(r);
        Sliced(new Rect(r.x-18*u,r.y-14*u,r.width+36*u,r.height+36*u),"shadow",40,44*u,A(Ink,.5f*alpha));
        var ink=A(Ink,alpha);
        Sliced(r,"field",24,24*u,ink);
        Sliced(r,"field_edge",24,24*u,A(Silver,.16f*alpha));
    }
    // A tapered lance rule.
    public static void Rule(float x,float y,float width,float u,Color c,bool flip=false)=>Draw(new Rect(Mathf.Round(x),Mathf.Round(y),Mathf.Round(width),Mathf.Max(3,Mathf.Round(5*u))),"rule",c,flip);

    // ---- page heading -----------------------------------------------------------------------------------------------------
    // A short lapis brush behind the first letters, an emblem, the title. Returns the title's right edge.
    public static float Heading(float x,float y,string title,string emblem,float size,float u)
    {
        var old=Matrix;
        var slash=new Rect(x-34*u,y+size*.12f,size*5.2f,size*.95f);
        Rotate(-9,new Vector2(slash.x+slash.width*.3f,slash.center.y));
        Draw(slash,"slash",Lapis);
        Matrix=old;
        float at=x;
        if(emblem!=null){Draw(Snap(new Rect(x,y+size*.14f,size*.98f,size*.98f)),emblem,Bone);at+=size*1.22f;}
        return at+Text(at,y,title,size,Bone,true);
    }
    // A small letterspaced section label (silver), for a group inside a field.
    public static void Label(float x,float y,string text,float size,Color c)
    {
        float at=x;
        foreach(char ch in text){string s=ch.ToString();Text(at,y,s,size,c,true);at+=Width(s,size,true)+size*.13f;}
    }

    // ---- focus ------------------------------------------------------------------------------------------------------------
    // The sun pennant: a painted stroke with a stable centre; it tilts a little, the word on it does not.
    public static void Pennant(Rect r,float u,float squeeze=0,Color? tint=null)
    {
        var old=Matrix;
        var p=new Rect(r.x-16*u+squeeze*5*u,r.y-3*u+squeeze*2*u,r.width+54*u-squeeze*10*u,r.height+6*u-squeeze*4*u);
        Rotate(-1.4f,p.center);
        Stroke(p,"pennant",150,170,tint??Sun);
        Matrix=old;
    }
    // Selection corners for a slot or a picture: four cut brackets, never a full box.
    public static void Corners(Rect r,float u,Color c,float size=15)
    {
        float s=Mathf.Round(size*u);r=Snap(r);
        Draw(new Rect(r.x,r.y,s,s),"corner",c);
        Draw(new Rect(r.xMax-s,r.y,s,s),"corner",c,true);
        Draw(new Rect(r.x,r.yMax-s,s,s),"corner",c,false,true);
        Draw(new Rect(r.xMax-s,r.yMax-s,s,s),"corner",c,true,true);
    }
    // A committed choice takes the guild's seal: it lands a little large and settles (180-260 ms), then fades.
    public static void Stamp(Vector2 centre,float size,float at,Color c)
    {
        float life=Now-at;
        if(life<0 || life>1.1f)return;
        float k=EaseOut(Go(at,StampTime)),s=size*(ReducedMotion?1:Mathf.Lerp(1.5f,1,k)),fade=Mathf.Clamp01((1.1f-life)/.35f);
        var old=Matrix;
        Rotate(-12,centre);
        Draw(new Rect(centre.x-s*.5f,centre.y-s*.5f,s,s),"stamp",A(c,Mathf.Min(k*1.5f,1)*fade));
        Matrix=old;
    }

    // ---- action row -------------------------------------------------------------------------------------------------------
    public struct Row
    {
        public string label,icon,why,note;     // why: the exact reason it cannot be done now (it stays legible); note: a quiet right-hand datum
        public bool focused,danger,glided;  // glided: the caller has laid the pennant (it travels between rows)
    }
    // One action in a list. The hit region is the clean rectangle; the pennant and notch are drawn around it.
    public static bool Action(int id,Rect r,Row row,float size,float u)
    {
        bool off=!string.IsNullOrEmpty(row.why),over=Over(r) && !Offscreen || Staged && Over(r);
        float squeeze=Squeeze(id);
        float tx=r.x+10*u+squeeze*3*u,ty=r.y+(r.height-LineHeight(size))*.5f;
        var word=off?A(Silver,.62f):row.danger?Ember:Bone;
        if(row.focused)
        {
            if(!row.glided)Pennant(r,u,squeeze,off?A(Silver,.55f):row.danger?Ember:Sun);
            word=Ink;
        }
        else if(over)Draw(new Rect(r.x-9*u,r.y+r.height*.5f-7*u,10*u,14*u),"tip",off?A(Silver,.6f):row.danger?Ember:Sun);
        if(row.icon!=null){float s=Mathf.Round(size*.92f);Draw(new Rect(Mathf.Round(tx),Mathf.Round(r.y+(r.height-s)*.5f),s,s),row.icon,word);tx+=s+8*u;}
        Text(tx,ty,Fit(row.label,size,true,r.xMax-tx-6*u),size,word,true);
        if(!string.IsNullOrEmpty(row.note))Text(r.xMax-8*u,ty+size*.12f,row.note,size*.78f,row.focused?A(Ink,.85f):Silver,false,1);
        return Click(id,r);
    }

    // ---- tab --------------------------------------------------------------------------------------------------------------
    // The active tab keeps its own underline (a lapis rule); focus still uses the pennant. Returns the width used.
    public static float Tab(int id,float x,float y,string label,bool active,bool focused,float size,float u,out bool clicked)
    {
        float w=Width(label,size,true);
        var r=new Rect(x-6*u,y-4*u,w+12*u,LineHeight(size)+12*u);
        if(focused)Pennant(new Rect(x-4*u,y,w+8*u,LineHeight(size)),u,Squeeze(id));
        Text(x,y,label,size,focused?Ink:active?Bone:A(Silver,.8f),true);
        if(active)Rule(x-2*u,y+LineHeight(size)+3*u,w+4*u,u,Lapis);
        else if(Over(r) && !focused)Draw(new Rect(x+w*.5f-5*u,y+LineHeight(size)+2*u,10*u,6*u),"notch",Sun);
        clicked=Click(id,r);
        return w;
    }

    // ---- stepper ------------------------------------------------------------------------------------------------------------
    // label   <  value  >   with the value column held still. Returns -1, 0 or +1.
    public static int Stepper(int id,Rect r,string label,string value,bool canLess,bool canMore,bool focused,float size,float u)
    {
        float ty=r.y+(r.height-LineHeight(size))*.5f,arrow=Mathf.Round(size*.8f),col=r.width*.46f;
        if(focused)Pennant(new Rect(r.x,r.y,col-12*u,r.height),u);
        Text(r.x+10*u,ty,Fit(label,size,true,col-24*u),size,focused?Ink:Bone,true);
        var less=new Rect(r.x+col,r.y,arrow+14*u,r.height);var more=new Rect(r.xMax-arrow-14*u,r.y,arrow+14*u,r.height);
        Draw(new Rect(less.x+7*u-Squeeze(id*3+1)*3*u,r.y+(r.height-arrow)*.5f,arrow,arrow),"arrow",canLess?(Over(less)?Sun:Bone):A(Silver,.3f),true);
        Draw(new Rect(more.x+7*u+Squeeze(id*3+2)*3*u,r.y+(r.height-arrow)*.5f,arrow,arrow),"arrow",canMore?(Over(more)?Sun:Bone):A(Silver,.3f));
        Text((less.xMax+more.x)*.5f,ty,Fit(value,size,false,more.x-less.xMax-8*u),size,Bone,false,0);
        int step=0;
        if(Click(id*3+1,less) && canLess)step=-1;
        if(Click(id*3+2,more) && canMore)step=1;
        return step;
    }

    // ---- compact meter --------------------------------------------------------------------------------------------------------
    // A lance-shaped bar. fill 0..1; after (when >=0) previews a change: the part that would go is hatched ember, a part
    // that would be gained is malachite. marks are thresholds drawn as small cuts.
    public static void Meter(Rect r,float fill,Color c,float u,float after=-1,float[] marks=null)
    {
        r=Snap(r);
        float tip=Mathf.Round(r.height*.6f),body=r.width-tip;
        Fill(new Rect(r.x,r.y,body,r.height),A(Bone,.13f));
        Draw(new Rect(r.x+body,r.y,tip,r.height),"tip",A(Bone,.13f));
        fill=Mathf.Clamp01(fill);
        float w=Mathf.Round(body*fill);
        if(after>=0)
        {
            after=Mathf.Clamp01(after);float w2=Mathf.Round(body*after);
            if(w2<w){Fill(new Rect(r.x,r.y,w2,r.height),c);Fill(new Rect(r.x+w2,r.y,w-w2,r.height),A(Ember,.5f));Fill(new Rect(r.x+w2,r.y,Mathf.Max(2,2*u),r.height),Ink);}
            else{Fill(new Rect(r.x,r.y,w,r.height),c);Fill(new Rect(r.x+w,r.y,w2-w,r.height),A(Malachite,.6f));}
        }
        else
        {
            Fill(new Rect(r.x,r.y,w,r.height),c);
            if(fill>=1)Draw(new Rect(r.x+body,r.y,tip,r.height),"tip",c);
        }
        if(marks!=null)foreach(float m in marks)if(m>0 && m<1)Fill(new Rect(r.x+Mathf.Round(body*m),r.y,Mathf.Max(1,Mathf.Round(1.5f*u)),Mathf.Round(r.height*.45f)),A(Ink,.9f));
    }

    // ---- icon slot ------------------------------------------------------------------------------------------------------------
    [System.Flags]public enum Slot{None=0,Selected=1,Hover=2,Target=4,Refused=8,Equipped=16,Stowed=32,Worn=64,Broken=128,Unknown=256,Locked=512,Source=1024,Dim=2048}
    // One slot of a grid: the item's own picture is the primary read; quantity sits at the lower right, the equipped or
    // stowed mark at the upper left, wear at the lower left. An empty slot recedes.
    public static void IconSlot(Rect r,Texture icon,int quantity,Slot state,float u,Color? grade=null,string stand="icon_unknown")
    {
        r=Snap(r);
        bool empty=!icon && (state&(Slot.Unknown|Slot.Locked))==0;
        // Wells are their own dark colours, never a pale wash: a wash over ink goes muddy in a linear frame.
        Sliced(r,"slot",8,8*u,empty?A(Well,.5f):(state&Slot.Hover)!=0?WellHot:A(Well,.96f));
        if(empty && (state&Slot.Hover)!=0)Sliced(r,"slot_edge",8,8*u,A(Silver,.35f));
        if((state&Slot.Target)!=0)Sliced(r,"slot",8,8*u,A(Sun,.2f));
        if((state&Slot.Refused)!=0)Sliced(r,"slot",8,8*u,A(Ember,.22f));
        float pad=Mathf.Round(r.width*.07f);
        var art=new Rect(r.x+pad,r.y+pad,r.width-pad*2,r.height-pad*2);
        float dim=(state&(Slot.Source|Slot.Dim))!=0?.35f:1;
        if(icon)Draw(art,icon,new Rect(0,0,1,1),new Color(1,1,1,dim));
        else if((state&Slot.Locked)!=0)Draw(Inset(art,r.width*.12f),"icon_locked",A(Silver,.35f));
        else if((state&Slot.Unknown)!=0)Draw(Inset(art,r.width*.1f),stand,A(Silver,.8f*dim));
        float m=Mathf.Round(r.width*.27f);
        if((state&Slot.Stowed)!=0)Draw(new Rect(r.x+3*u,r.y+2*u,m,m),"mark_stowed",Silver);
        else if((state&Slot.Equipped)!=0)Draw(new Rect(r.x+3*u,r.y+2*u,m,m),"mark_equipped",Lapis);
        if((state&Slot.Broken)!=0)Draw(new Rect(r.x+3*u,r.yMax-m-3*u,m,m),"mark_broken",Ember);
        else if((state&Slot.Worn)!=0)Draw(new Rect(r.x+3*u,r.yMax-m-3*u,m,m),"mark_worn",Ember);
        if(grade.HasValue)Draw(new Rect(r.xMax-m*.62f-3*u,r.y+3*u,m*.62f,m*.62f),"diamond_solid",grade.Value);
        if(quantity>1)
        {
            float size=Mathf.Round(r.width*.25f);string q=quantity.ToString();
            float w=Width(q,size,true);
            Sliced(new Rect(r.xMax-w-9*u,r.yMax-size*1.25f-2*u,w+8*u,size*1.25f),"slot",8,5*u,A(Ink,.82f));
            Text(r.xMax-5*u,r.yMax-size*1.25f-2*u,q,size,Bone,true,1);
        }
        if((state&Slot.Selected)!=0)Corners(r,u,Sun,Mathf.Max(11,r.width/u*.2f));
        else if((state&Slot.Hover)!=0)Draw(new Rect(r.xMax-9*u,r.y,9*u,9*u),"notch",A(Sun,.9f),true);
    }
    public static Rect Inset(Rect r,float by)=>new(r.x+by,r.y+by,r.width-by*2,r.height-by*2);

    // ---- price and signed change ------------------------------------------------------------------------------------------
    // Coin and figure. short: the purse cannot pay it (ember, with a warning cut, never colour alone). Returns the width.
    public static float Price(float x,float y,int amount,float size,float u,bool cannotPay=false,int anchor=-1)
    {
        string text=amount.ToString("N0");
        float coin=Mathf.Round(size*.95f),w=coin+5*u+Width(text,size,true)+(cannotPay?coin+4*u:0);
        float at=anchor<0?x:anchor==0?x-w*.5f:x-w;
        if(cannotPay){Draw(new Rect(at,y+size*.16f,coin,coin),"sign_cost",Ember);at+=coin+4*u;}
        Draw(new Rect(Mathf.Round(at),Mathf.Round(y+size*.16f),coin,coin),"icon_gold",cannotPay?Ember:Sun);
        Text(at+coin+5*u,y,text,size,cannotPay?Ember:Bone,true);
        return w;
    }
    // A gain (malachite, up arrow, plus) or a cost (ember, warning cut, minus), always with the wording.
    public static float Change(float x,float y,float amount,string unit,float size,float u,int anchor=-1)
    {
        bool gain=amount>=0;
        string text=(gain?"+":"-")+Mathf.Abs(amount).ToString("0.#")+(string.IsNullOrEmpty(unit)?"":" "+unit);
        float mark=Mathf.Round(size*.8f),w=mark+4*u+Width(text,size,true);
        float at=anchor<0?x:anchor==0?x-w*.5f:x-w;
        Draw(new Rect(Mathf.Round(at),Mathf.Round(y+size*.22f),mark,mark),gain?"sign_gain":"sign_cost",gain?Malachite:Ember);
        Text(at+mark+4*u,y,text,size,gain?Malachite:Ember,true);
        return w;
    }
    // before -> after on one baseline, the label first. better: +1 the change helps, -1 it hurts, 0 neither.
    public static void Compare(Rect r,string label,string before,string after,int better,float size,float u)
    {
        float ty=r.y+(r.height-LineHeight(size))*.5f;
        Text(r.x,ty,Fit(label,size,false,r.width*.45f),size,Silver);
        float wa=Width(after,size,true),arrow=Mathf.Round(size*.7f);
        var c=better>0?Malachite:better<0?Ember:Bone;
        Text(r.xMax,ty,after,size,c,true,1);
        if(better!=0)Draw(new Rect(r.xMax-wa-arrow-4*u,ty+size*.26f,arrow,arrow),better>0?"sign_gain":"sign_cost",c);
        float ax=r.xMax-wa-(better!=0?arrow+8*u:0)-arrow-6*u;
        Draw(new Rect(ax,ty+size*.3f,arrow,arrow),"arrow",A(Silver,.7f));
        Text(ax-6*u,ty,before,size,A(Bone,.75f),false,1);
    }

    // ---- binding glyph ------------------------------------------------------------------------------------------------------
    // A key cap with the bound key's own name, then (optionally) what it does. Returns the width used.
    public static float Key(float x,float y,string key,string does,float size,float u,Color? word=null)
    {
        float h=Mathf.Round(size*1.34f),kw=Mathf.Max(h,Width(key,size*.86f,true)+12*u);
        var cap=Snap(new Rect(x,y+(LineHeight(size)-h)*.5f,kw,h));
        Sliced(cap,"keycap_fill",8,7*u,A(Bone,.94f));

        Text(cap.center.x,cap.y+(h-LineHeight(size*.86f))*.5f,key,size*.86f,Ink,true,0);
        float w=kw;
        if(!string.IsNullOrEmpty(does))w+=7*u+Text(x+kw+7*u,y,does,size,word??Silver);
        return w;
    }
    public static string KeyName(KeyCode k)=>k switch
    {
        KeyCode.Escape=>"Esc",KeyCode.Return=>"Enter",KeyCode.LeftShift or KeyCode.RightShift=>"Shift",KeyCode.LeftControl or KeyCode.RightControl=>"Ctrl",
        KeyCode.Mouse0=>"LMB",KeyCode.Mouse1=>"RMB",KeyCode.Mouse2=>"MMB",KeyCode.Space=>"Space",KeyCode.Tab=>"Tab",
        >=KeyCode.Alpha0 and <=KeyCode.Alpha9=>((int)k-(int)KeyCode.Alpha0).ToString(),
        _=>k.ToString()
    };

    // ---- scroll and page cues ---------------------------------------------------------------------------------------------
    // More lies above or below a list: chevrons at the edge that has more (they breathe unless motion is reduced).
    public static void ScrollCue(Rect list,bool above,bool below,float u)
    {
        float s=Mathf.Round(16*u),bob=ReducedMotion?0:Mathf.Sin(Now*4)*2*u;
        if(above)Draw(new Rect(list.center.x-s*.5f,list.y-s*.4f-bob,s,s),"chevrons",A(Bone,.8f),false,true);
        if(below)Draw(new Rect(list.center.x-s*.5f,list.yMax-s*.6f+bob,s,s),"chevrons",A(Bone,.8f));
    }
    // Pages of a grid: lance arrows either side of "2 / 3". Returns -1, 0 or +1.
    public static int Pager(int id,float x,float y,int page,int pages,float size,float u)
    {
        float a=Mathf.Round(size*.95f),lh=LineHeight(size);
        bool can=pages>1;
        var less=new Rect(x,y-3*u,a+10*u,lh+6*u);
        string text=$"{page+1} / {Mathf.Max(1,pages)}";
        float w=Width(text,size,true);
        var more=new Rect(x+a+10*u+w+12*u,y-3*u,a+10*u,lh+6*u);
        Draw(new Rect(less.x+2*u-Squeeze(id*3+1)*3*u,y+(lh-a)*.5f,a,a),"arrow",can && page>0?(Over(less)?Sun:Bone):A(Silver,.25f),true);
        Text(x+a+16*u,y,text,size,can?Bone:A(Silver,.5f),true);
        Draw(new Rect(more.x+8*u+Squeeze(id*3+2)*3*u,y+(lh-a)*.5f,a,a),"arrow",can && page<pages-1?(Over(more)?Sun:Bone):A(Silver,.25f));
        int step=0;
        if(Click(id*3+1,less) && page>0)step=-1;
        if(Click(id*3+2,more) && page<pages-1)step=1;
        return step;
    }
    public static Rect PagerLess(float x,float y,float size,float u)=>new(x,y-3*u,Mathf.Round(size*.95f)+10*u,LineHeight(size)+6*u);
    public static Rect PagerMore(float x,float y,int page,int pages,float size,float u)
    {
        float a=Mathf.Round(size*.95f);
        return new Rect(x+a+10*u+Width($"{page+1} / {Mathf.Max(1,pages)}",size,true)+12*u,y-3*u,a+10*u,LineHeight(size)+6*u);
    }

    // ---- tooltip --------------------------------------------------------------------------------------------------------------
    // A small ink tag beside what it names; it never covers its subject and stays on the screen.
    public static void Tooltip(Rect subject,string title,string line,float size,float u,float screenW,float screenH)
    {
        float w=Mathf.Max(Width(title,size,true),string.IsNullOrEmpty(line)?0:Width(line,size*.84f))+22*u;
        float h=LineHeight(size)+(string.IsNullOrEmpty(line)?0:LineHeight(size*.84f))+12*u;
        float x=subject.center.x-w*.5f,y=subject.y-h-6*u;
        if(y<4*u)y=subject.yMax+6*u;
        x=Mathf.Clamp(x,4*u,screenW-w-4*u);y=Mathf.Min(y,screenH-h-4*u);
        var r=Snap(new Rect(x,y,w,h));
        Sliced(r,"slot",8,7*u,A(Ink,.96f));
        Sliced(r,"slot_edge",8,7*u,A(Bone,.3f));
        Text(r.x+11*u,r.y+5*u,title,size,Bone,true);
        if(!string.IsNullOrEmpty(line))Text(r.x+11*u,r.y+5*u+LineHeight(size),line,size*.84f,Silver);
    }

    // ---- short notice ---------------------------------------------------------------------------------------------------------
    public enum Tone{Plain,Gain,Refused}
    // One line of feedback inside a field: a refusal carries the warning cut and stays long enough to read.
    public static void Notice(Rect r,string text,Tone tone,float since,float size,float u)
    {
        if(string.IsNullOrEmpty(text))return;
        float a=EaseOut(Go(since,.12f,true));
        var c=tone==Tone.Refused?Ember:tone==Tone.Gain?Malachite:Bone;
        float mark=Mathf.Round(size*.9f),x=r.x;
        if(tone!=Tone.Plain){Draw(new Rect(x,r.y+size*.2f,mark,mark),tone==Tone.Refused?"sign_cost":"sign_gain",A(c,a));x+=mark+6*u;}
        var lines=Lines(text,size,false,r.xMax-x,2);
        for(int i=0;i<lines.Count;i++)Text(x,r.y+i*LineHeight(size),lines[i],size,A(c,a));
    }

    // ---- confirmation ---------------------------------------------------------------------------------------------------------
    // A deliberate choice: what will happen in plain words, the safe answer first and focused. Returns 1 safe, 2 commit.
    public static int Confirm(int id,Rect r,string title,string body,string safe,string commit,int focus,float size,float u)
    {
        Field(r,u,.96f);
        float x=r.x+26*u,y=r.y+20*u;
        Text(x,y,title,size*1.25f,Bone,true);y+=LineHeight(size*1.25f)+6*u;
        Rule(x,y,r.width-52*u,u,A(Silver,.5f));y+=12*u;
        y+=Block(new Rect(x,y,r.width-52*u,200*u),body,size*.86f,Silver)+14*u;
        float rh=LineHeight(size)+12*u;
        int result=0;
        if(Action(id*3+1,new Rect(x,y,r.width-52*u,rh),new Row{label=safe,focused=focus==0},size,u))result=1;
        if(Action(id*3+2,new Rect(x,y+rh+6*u,r.width-52*u,rh),new Row{label=commit,focused=focus==1,danger=true,icon="sign_cost"},size,u))result=2;
        return result;
    }
    public static float ConfirmHeight(string body,float width,float size,float u)=>
        20*u+LineHeight(size*1.25f)+18*u+LineCount(body,size*.86f,false,width-52*u)*LineHeight(size*.86f)+14*u+(LineHeight(size)+12*u)*2+6*u+22*u;
}
