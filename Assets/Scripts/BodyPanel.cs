using UnityEngine;
using UnityEngine.InputSystem;

// Searching a fallen party member (FallenBody): what they carried on the left, the chosen thing and what can be done with
// it on the right, drawn in the pack's own language (UiGuild). It only asks: the host moves the items, here through
// FallenBody.Take, from a guest through DungeonParty.AskToTake. It closes by itself when the body is out of reach, the
// fallen player gets up or leaves, or the one searching falls.
public sealed class BodyPanel : MonoBehaviour
{
    const int Columns=6,PerPage=24;
    const float Inset=72,CellSize=84,Gap=6,PadL=30,PadR=26,RightW=440,Needs=1500,High=640;
    const float LeftW=Columns*CellSize+(Columns-1)*Gap+PadL*2;
    public enum Act{Take,TakeOne,TakeAll}

    PlayerAttack me,body;
    Inventory mine,theirs;
    CombatController combat;
    string owner="";
    bool open;
    public bool IsOpen=>open;
    public PlayerAttack Body=>body;
    public LootItemData Chosen=>chosen;
    public string Notice=>notice;
    LootItemData chosen;
    int selected,page,row,zone,openedFrame=-1;static int closedFrame=-1;
    string notice="";UiGuild.Tone tone;float noticeAt=-9,openedAt=-9,clickedAt=-9;
    CursorLockMode savedLock;bool savedVisible;
    Vector2 lastPointer;
    readonly System.Collections.Generic.List<(Act act,UiGuild.Row row)> rows=new();

    // The use key on a fallen player: true when the press was about a body.
    public static bool TryOpen(PlayerAttack looter)
    {
        if(!looter)return false;
        if(Time.frameCount==closedFrame)return true;   // the press that closed it does not open it again
        if(!looter.TryGetCenterHit(out var hit))return false;
        var body=FallenBody.Of(hit.collider,looter);
        if(!body)return false;
        (looter.GetComponent<BodyPanel>()??looter.gameObject.AddComponent<BodyPanel>()).Open(body);
        return true;
    }
    public static string Prompt(Collider hit,PlayerAttack looter)
    {
        var body=FallenBody.Of(hit,looter);
        if(!body)return null;
        bool empty=body.GetComponent<Inventory>().items.Count==0;
        return $"{ControlBindings.Label(ControlAction.Use)}  Search {DungeonParty.NameOf(body)}{(empty?"  (nothing left)":"")}";
    }
    public bool Open(PlayerAttack fallen)
    {
        me=GetComponent<PlayerAttack>();mine=GetComponent<Inventory>();combat=GetComponent<CombatController>();
        useGUILayout=false;
        if(open || !combat || combat.MenuOpen || !FallenBody.InReach(me,fallen) || !combat.TryOpenMenu())return false;
        body=fallen;theirs=fallen.GetComponent<Inventory>();owner=DungeonParty.NameOf(fallen);
        open=true;combat.MenuOpen=true;
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        notice="";chosen=null;selected=page=row=zone=0;clickedAt=-9;
        openedAt=UiGuild.Now;openedFrame=Time.frameCount;
        AudioCuePlayer.UI("PackOpen");
        Sync();
        return true;
    }
    public void Close()
    {
        if(!open)return;
        open=false;body=null;theirs=null;chosen=null;closedFrame=Time.frameCount;
        if(combat)combat.MenuOpen=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        AudioCuePlayer.UI("PackClose");
    }
    void OnDisable()=>Close();
    // The host's answer to a guest.
    public void Hear(string text,bool good)
    {
        notice=text??"";tone=good?UiGuild.Tone.Plain:UiGuild.Tone.Refused;noticeAt=UiGuild.Now;
        AudioCuePlayer.UI(good?"Pickup":"Denied",.26f);
    }

    static bool K(Key k){var kb=Keyboard.current;return kb!=null && GameKeys.Pressed(kb[k]);}
    void Update()
    {
        if(!open)return;
        // Closed by its owner (the party panel), or there is no longer a body here to search.
        if(!combat.MenuOpen){open=false;body=null;theirs=null;return;}
        if(combat.Phase==CombatPhase.Disabled || !body || !theirs || !FallenBody.InReach(me,body)){Close();return;}
        Sync();
        if(Time.frameCount==openedFrame || DungeonParty.Menu)return;    // the press that opened it is not also an answer
        var pad=Gamepad.current;
        if(K(Key.Escape) || ControlBindings.Pressed(ControlAction.Inventory) || ControlBindings.Down(ControlAction.Use) || pad!=null && GameKeys.Pressed(pad.buttonEast)){Close();return;}
        if(ControlBindings.Down(ControlAction.PickUp)){Do(Act.Take);return;}
        int dx=(K(Key.RightArrow) || pad!=null && GameKeys.Pressed(pad.dpad.right)?1:0)-(K(Key.LeftArrow) || pad!=null && GameKeys.Pressed(pad.dpad.left)?1:0);
        int dy=(K(Key.DownArrow) || pad!=null && GameKeys.Pressed(pad.dpad.down)?1:0)-(K(Key.UpArrow) || pad!=null && GameKeys.Pressed(pad.dpad.up)?1:0);
        bool accept=K(Key.Enter) || K(Key.NumpadEnter) || K(Key.Space) || pad!=null && GameKeys.Pressed(pad.buttonSouth);
        if(K(Key.Tab) || pad!=null && GameKeys.Pressed(pad.buttonNorth)){zone=1-zone;row=0;AudioCuePlayer.UI("Hover",.075f);return;}
        int count=theirs.items.Count;
        if(count==0)return;
        if(zone==1)
        {
            if(dx<0)zone=0;
            else if(dy!=0)row=(row+dy+rows.Count)%rows.Count;
            else if(accept && row<rows.Count)Do(rows[row].act);
            if(dx<0 || dy!=0)AudioCuePlayer.UI("Hover",.075f);
            return;
        }
        if(accept){Do(Act.Take);return;}
        if(dx==0 && dy==0)return;
        int next=selected+dx+dy*Columns;
        if(dx>0 && (selected%Columns==Columns-1 || next>=count)){zone=1;row=0;}
        else if(next>=0 && next<count && (dx==0 || next/Columns==selected/Columns))Select(next);
        else return;
        AudioCuePlayer.UI("Hover",.075f);
    }

    // The chosen item is kept by identity; when it is gone (taken, or a guest's copy of the list was replaced) whatever is
    // now in its place is chosen.
    void Sync()
    {
        rows.Clear();
        if(!theirs)return;
        int count=theirs.items.Count,at=chosen!=null?theirs.items.IndexOf(chosen):-1;
        if(at<0)at=InventoryPanel.Inherit(Mathf.Max(0,selected),count);
        chosen=count>0?theirs.items[at]:null;
        if(at!=selected)page=at/PerPage;
        selected=at;
        page=Mathf.Clamp(page,0,Pages-1);
        if(chosen==null){zone=0;return;}
        string busy=DungeonParty.Guest?null:WhyNot(chosen);
        rows.Add((Act.Take,new UiGuild.Row{label=chosen.quantity>1?"Take the stack":"Take",icon="icon_pack",note=chosen.quantity>1?chosen.quantity.ToString():null,why=busy}));
        if(chosen.quantity>1)rows.Add((Act.TakeOne,new UiGuild.Row{label="Take one",icon="icon_pack",why=busy}));
        bool loose=theirs.items.Exists(i=>!i.equipped);
        rows.Add((Act.TakeAll,new UiGuild.Row{label="Take all not worn",icon="act_merge",why=loose?null:"Only what they wear is left."}));
        row=Mathf.Clamp(row,0,rows.Count-1);
    }
    int Pages=>theirs?Mathf.Max(1,Mathf.CeilToInt(theirs.items.Count/(float)PerPage)):1;
    string WhyNot(LootItemData item)
    {
        var one=item.Clone();one.quantity=1;
        if(mine.CanAddItem(one))return null;
        return mine.currentWeight+item.weight>mine.MaxWeight+.0001f?"Too heavy. Drop some weight first.":"No free slot in your pack.";
    }
    public void Select(int index){if(theirs && index>=0 && index<theirs.items.Count){chosen=theirs.items[index];selected=index;page=index/PerPage;Sync();}}
    public bool Do(Act act)
    {
        if(!open)return false;
        Sync();
        if(chosen==null || !FallenBody.InReach(me,body))return false;
        int index=act==Act.TakeAll?-1:selected,count=act==Act.TakeOne?1:chosen.quantity;
        if(DungeonParty.Guest)
        {
            bool asked=DungeonParty.AskToTake(body,index,count);
            if(!asked)Hear("Busy, try again.",false);
            return asked;
        }
        int got=FallenBody.Take(mine,theirs,index,count,out var said);
        Hear(said,got>0);
        if(got>0)
        {
            DungeonParty.TellFallen(body,DungeonParty.LocalName,said);
            GetComponent<LiveCharacterAnimation>()?.PlayAction("Pickup");
        }
        Sync();
        return got>0;
    }

    void OnGUI()
    {
        if(!open || !combat || !combat.MenuOpen || DungeonParty.Menu || !body || !theirs)return;
        GUI.depth=-200;
        try{Paint(Screen.width,Screen.height);}
        finally{UiGuild.Alpha=1;}
    }
    // Also called by the trial into a render texture, as the pack is.
    public void Paint(float w,float h)
    {
        Sync();
        float u=UiGuild.Unit(w,h,Needs),slide=Mathf.Round((1-UiGuild.EaseOut(UiGuild.Go(openedAt,UiGuild.OpenTime)))*14*u);
        UiGuild.Alpha=Mathf.Lerp(.4f,1,UiGuild.Go(openedAt,UiGuild.OpenTime*.7f,true));
        var e=Event.current;
        bool live=!UiGuild.Offscreen && e!=null;
        var pointer=UiGuild.Pointer;bool moved=(pointer-lastPointer).sqrMagnitude>1;
        if(e==null || e.type==EventType.Repaint)lastPointer=pointer;
        float tS=Mathf.Max(12,18*u),tB=22*u,tA=27*u,high=High*u;
        float top=Mathf.Round(Mathf.Max(8*u,Mathf.Min((h-high)*.5f+34*u,h-high-8*u)));

        // ---- the body's pack (left)
        var L=UiGuild.Snap(new Rect(Inset*u-slide,top,LeftW*u,high));
        UiGuild.Field(L,u,.94f);
        float x0=L.x+PadL*u,gy=L.y+88*u,gw=L.width-PadL*2*u;
        UiGuild.Heading(x0,L.y+22*u,UiGuild.Fit(owner,38*u,true,gw-60*u),"icon_pack",38*u,u);
        int count=theirs.items.Count,over=-1;
        for(int c=0;c<PerPage;c++)
        {
            int i=c+page*PerPage;
            var cell=UiGuild.Snap(new Rect(x0+c%Columns*(CellSize+Gap)*u,gy+c/Columns*(CellSize+Gap)*u,CellSize*u,CellSize*u));
            var item=i<count?theirs.items[i]:null;
            var state=UiGuild.Slot.None;
            if(item!=null)
            {
                if(UiGuild.Over(cell)){over=c;state|=UiGuild.Slot.Hover;}
                if(i==selected)state|=UiGuild.Slot.Selected;
                if(item.equipped)state|=item.sheathed?UiGuild.Slot.Stowed:UiGuild.Slot.Equipped;
                float cond=theirs.Condition(item);
                if(cond<=0)state|=UiGuild.Slot.Broken;else if(cond<=CombatTuning.Live.wornAt)state|=UiGuild.Slot.Worn;
                if(!UiGuild.Picture(item.definition))state|=UiGuild.Slot.Unknown;
            }
            UiGuild.IconSlot(cell,item!=null?UiGuild.Picture(item.definition):null,item!=null?item.quantity:0,state,u,item!=null && item.grade>0?EnchantTuning.Colour(item):null,InventoryPanel.Stand(item));
            if(live && item!=null && e.type==EventType.MouseDown && e.button==0 && cell.Contains(pointer))
            {
                // A second click on the same thing takes it.
                bool again=item==chosen && UiGuild.Now-clickedAt<.35f;
                clickedAt=again?-9:UiGuild.Now;
                zone=0;Select(i);AudioCuePlayer.UI("Select",.18f);
                e.Use();
                if(again){Do(Act.Take);return;}
            }
        }
        float py=gy+(4*CellSize+3*Gap+14)*u;
        int step=UiGuild.Pager(810,x0,py,page,Pages,tB,u);
        if(step!=0){int to=Mathf.Clamp(page+step,0,Pages-1);if(to!=page)Select(Mathf.Min(to*PerPage,count-1));}
        UiGuild.Text(L.xMax-PadL*u,py+2*u,count==1?"1 item":count+" items",tS,UiGuild.Silver,false,1);
        // My own room, since that is what decides how much can be taken.
        float ly=py+42*u,max=Mathf.Max(.01f,mine.MaxWeight);
        float would=chosen!=null && zone==1 && row<rows.Count && rows[row].act!=Act.TakeAll && rows[row].row.why==null?mine.currentWeight+chosen.weight*(rows[row].act==Act.TakeOne?1:chosen.quantity):-1;
        bool full=mine.currentWeight>=max-.0001f || would>max+.0001f;
        UiGuild.Label(x0,ly,"YOUR LOAD",Mathf.Max(11,15*u),UiGuild.A(UiGuild.Silver,.8f));
        UiGuild.Text(L.xMax-PadL*u,ly-4*u,$"{mine.items.Count} / {mine.capacity} slots     {(would>=0?would:mine.currentWeight):0.#} / {mine.MaxWeight:0.#} lb",tS,full?UiGuild.Ember:UiGuild.Bone,false,1);
        UiGuild.Meter(new Rect(x0,ly+26*u,gw,13*u),mine.currentWeight/max,full?UiGuild.Ember:UiGuild.Bone,u,would>=0?would/max:-1);
        UiGuild.Notice(new Rect(x0,ly+54*u,gw,UiGuild.LineHeight(tS)*2),notice,tone,noticeAt,tS,u);

        // ---- the chosen thing (right)
        var R=UiGuild.Snap(new Rect(w-Inset*u-RightW*u+slide,top,RightW*u,high));
        UiGuild.Field(R,u,.94f);
        float rx=R.x+PadR*u,cw=R.width-PadR*2*u,cy=R.y+26*u;
        if(chosen==null)
        {
            UiGuild.Text(rx,cy,"Nothing is left.",tB,UiGuild.Bone,true);
        }
        else
        {
            var item=chosen;var def=item.definition;
            float pic=70*u,nx=rx+pic+14*u,nw=cw-pic-14*u,ny=cy;
            var pr=UiGuild.Snap(new Rect(rx,cy,pic,pic));
            if(UiGuild.Picture(def))UiGuild.Draw(pr,def.icon,new Rect(0,0,1,1),Color.white);
            else UiGuild.Draw(UiGuild.Inset(pr,6*u),InventoryPanel.Stand(item),UiGuild.A(UiGuild.Silver,.9f));
            ny+=UiGuild.Block(new Rect(nx,ny,nw,200*u),item.itemName,tA,item.grade>0?EnchantTuning.Colour(item):UiGuild.Bone,true,2);
            UiGuild.Text(nx,ny,item.equipped?"Worn by the fallen":item.quantity>1?$"{item.quantity} in this stack":"In their pack",tS,UiGuild.Silver);ny+=UiGuild.LineHeight(tS);
            if(def && def.durability>0 && CombatTuning.Live.durability && item.wear>0)
            {
                float c=theirs.Condition(item);
                UiGuild.Text(nx,ny,c<=0?"Broken: half strength":$"Condition {Mathf.CeilToInt(c*100)}%",tS,c<=CombatTuning.Live.wornAt?UiGuild.Ember:UiGuild.Silver);ny+=UiGuild.LineHeight(tS);
            }
            cy=Mathf.Max(cy+pic,ny)+10*u;
            UiGuild.Draw(UiGuild.Snap(new Rect(rx,cy+3*u,20*u,20*u)),"icon_load",UiGuild.Silver);
            UiGuild.Text(rx+27*u,cy,item.quantity>1?$"{item.TotalWeight:0.#} lb  ({item.weight:0.#} each)":$"{item.TotalWeight:0.#} lb",tB,UiGuild.Bone);
            UiGuild.Price(rx+cw,cy,item.TotalValue,tB,u,false,1);
            cy+=UiGuild.LineHeight(tB)+8*u;
            string brief=WeaponScaling.Brief(item,mine);
            cy+=UiGuild.Block(new Rect(rx,cy,cw,300*u),(item.grade>0?EnchantTuning.Describe(item):def?def.description:"Dungeon salvage")+(brief!=""?"\n"+brief:""),tS,UiGuild.Silver,false,5)+16*u;
            UiGuild.Rule(rx,cy,cw,u,UiGuild.A(UiGuild.Sun,.9f));cy+=18*u;
            for(int i=0;i<rows.Count;i++)
            {
                var r=rows[i].row;
                var rr=new Rect(rx-6*u,cy,cw+12*u,40*u);
                if(live && moved && e.type==EventType.Repaint && UiGuild.Over(rr) && !(zone==1 && row==i)){zone=1;row=i;AudioCuePlayer.UI("Hover",.075f);}
                r.focused=zone==1 && row==i;
                if(UiGuild.Action(820+i,rr,r,tA,u)){zone=1;row=i;Do(rows[i].act);return;}
                cy+=40*u;
                if(r.why!=null)cy+=UiGuild.Block(new Rect(rx+10*u,cy-3*u,cw-10*u,100*u),r.why,tS*.9f,UiGuild.A(UiGuild.Ember,.95f),false,2);
                cy+=2*u;
            }
        }
        float ky=R.yMax-UiGuild.LineHeight(tS)-22*u,kx=rx;
        UiGuild.Rule(rx,ky-14*u,cw,u,UiGuild.A(UiGuild.Silver,.35f));
        kx+=UiGuild.Key(kx,ky,ControlBindings.Label(ControlAction.PickUp),"Take",tS,u,UiGuild.Bone)+18*u;
        UiGuild.Key(kx,ky,"Esc","Close",tS,u);
        if(over>=0)
        {
            var item=theirs.items[over+page*PerPage];
            var cell=new Rect(x0+over%Columns*(CellSize+Gap)*u,gy+over/Columns*(CellSize+Gap)*u,CellSize*u,CellSize*u);
            UiGuild.Tooltip(cell,item.itemName,$"{item.TotalWeight:0.#} lb",tS,u,w,h);
        }
        if(live)
        {
            if(e.type==EventType.MouseDown)e.Use();     // the menu owns the mouse: nothing reaches the world behind
            UiGuild.Release();
        }
        UiGuild.Alpha=1;
    }
}
