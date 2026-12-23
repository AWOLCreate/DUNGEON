using System.Collections.Generic;
using UnityEngine;

// The pack's drawing and pointer handling (see InventoryPanel.cs). Laid out in units of the 1920 x 1080 reference canvas:
// a pack field about 31% wide on the left, a 23% field for the hands and the chosen item on the right, the middle open.
// Paint is also called by the trials into a render texture (UiGuild.Begin), where there is no IMGUI.
public sealed partial class InventoryPanel
{
    const float Inset=72,CellSize=84,Gap=6,PadL=30,PadR=26,RightW=440,Needs=1500;
    const float LeftW=Columns*CellSize+(Columns-1)*Gap+PadL*2;
    UiGuild.Glide glide;
    LootItemData pressed;
    Vector2 lastPointer;
    float hoverSince;
    int hoverSlot=-1;
    readonly Rect[] handRects=new Rect[2];
    readonly List<(Rect rect,LootItemData item)> wornRects=new();
    readonly List<Rect> actionRects=new();
    // Where action row i was last drawn (for the trials and the capture driver).
    public Rect ActionRect(int i)=>i>=0 && i<actionRects.Count?actionRects[i]:default;
    Rect leftField,rightField,lessRect,moreRect;
    string detailFor;LootItemData detailItem;int detailRevision=-1;
    string loadLine;int loadRevision=-1;float loadWalk=-1;

    // Where things are, for the trials: the two fields and a slot of the visible page.
    public Rect LeftField=>leftField;
    public Rect RightField=>rightField;
    public Rect HandRect(GearSlot slot)=>handRects[slot==GearSlot.OffHand?1:0];
    public Rect PagerRect(bool more)=>more?moreRect:lessRect;
    public static float UnitFor(float w,float h)=>UiGuild.Unit(w,h,Needs);
    public Rect Cell(int k,float w,float h)
    {
        float u=UnitFor(w,h);var f=Left(w,h,u,0);
        return new Rect(f.x+PadL*u+k%Columns*(CellSize+Gap)*u,f.y+88*u+k/Columns*(CellSize+Gap)*u,CellSize*u,CellSize*u);
    }
    float LeftHeight(float u)=>(88+4*CellSize+3*Gap+14+30+10+30+4+24+8+18)*u+UiGuild.LineHeight(18*u)*2;
    Rect Left(float w,float h,float u,float slide)
    {
        float lh=LeftHeight(u);
        // A little below centre: the vitals and the clock keep the top-left corner of the screen to themselves.
        return UiGuild.Snap(new Rect(Inset*u-slide,Mathf.Max(8*u,Mathf.Min((h-lh)*.5f+34*u,h-lh-8*u)),LeftW*u,lh));
    }

    public void Paint(float w,float h)
    {
        Sync();
        float u=UnitFor(w,h);
        // Opening: masked in from each owner edge, settling 14 units; the first frame already shows and already answers.
        float k=open?UiGuild.EaseOut(UiGuild.Go(openedAt,UiGuild.OpenTime)):1;
        UiGuild.Alpha=open?Mathf.Lerp(.4f,1,UiGuild.Go(openedAt,UiGuild.OpenTime*.7f,true)):1-UiGuild.Go(closedAt,UiGuild.CloseTime);
        float slide=Mathf.Round((1-k)*14*u);
        var e=Event.current;
        bool live=!UiGuild.Offscreen && !UiGuild.Passive && e!=null;
        var pointer=UiGuild.Pointer;
        bool pointerMoved=(pointer-lastPointer).sqrMagnitude>1;
        if(e!=null && e.type==EventType.Repaint || UiGuild.Offscreen)lastPointer=pointer;

        float tS=Mathf.Max(12,18*u),tB=22*u;
        int count=bag.items.Count;
        var drops=Rows();
        float previewLoad=-1;
        if(zone==1 && actionFocus<drops.Count && drops[actionFocus].loadAfter>=0 && drops[actionFocus].why==null)previewLoad=drops[actionFocus].loadAfter;

        // ---------------------------------------------------------------- the pack (left)
        var L=leftField=Left(w,h,u,slide);
        UiGuild.Field(L,u,.94f);
        float x0=L.x+PadL*u,gx=x0,gy=L.y+88*u,gw=LeftW*u-PadL*2*u;
        UiGuild.Heading(x0,L.y+22*u,Title,"icon_pack",38*u,u);
        UiGuild.Price(L.xMax-PadL*u,L.y+30*u,bag.gold,26*u,u,false,1);
        int dragIndex=dragged!=null?bag.items.IndexOf(dragged):-1,moveIndex=moving!=null?bag.items.IndexOf(moving):-1;
        int over=-1;
        var rules=CombatTuning.Live;
        for(int c=0;c<PerPage;c++)
        {
            int i=c+page*PerPage;
            var cell=UiGuild.Snap(new Rect(gx+c%Columns*(CellSize+Gap)*u,gy+c/Columns*(CellSize+Gap)*u,CellSize*u,CellSize*u));
            var item=i<count?bag.items[i]:null;
            bool hot=UiGuild.Over(cell);
            if(hot)over=i;
            var state=UiGuild.Slot.None;
            if(i>=Mathf.Max(bag.capacity,count))state|=UiGuild.Slot.Locked;
            if(item!=null)
            {
                if(i==selected)state|=UiGuild.Slot.Selected;
                if(item==dragged && dragging || item==moving)state|=UiGuild.Slot.Source;
                if(item.equipped)state|=item.sheathed?UiGuild.Slot.Stowed:UiGuild.Slot.Equipped;
                if(item.definition && item.definition.durability>0 && rules.durability && item.wear>0)
                {
                    float cond=bag.Condition(item);
                    if(cond<=0)state|=UiGuild.Slot.Broken;else if(cond<=rules.wornAt)state|=UiGuild.Slot.Worn;
                }
                if(!UiGuild.Picture(item.definition))state|=UiGuild.Slot.Unknown;
                if(hot && (dragging && i!=dragIndex || moving!=null && i!=moveIndex))state|=UiGuild.Slot.Target;
            }
            if(hot && !dragging && (item!=null || moving!=null))state|=UiGuild.Slot.Hover;
            if(i==refusedSlot && UiGuild.Now-refusedAt<.6f)state|=UiGuild.Slot.Refused;
            UiGuild.IconSlot(cell,item!=null?UiGuild.Picture(item.definition):null,item!=null?item.quantity:0,state,u,item!=null && item.grade>0?EnchantTuning.Colour(item):null,Stand(item));
            // A thing with no picture of its own still says what it is.
            if(item!=null && !item.definition && item.quantity<=1)
            {
                float tn=Mathf.Max(11,13*u),room=cell.width-8*u-(item.quantity>1?cell.width*.25f+UiGuild.Width(item.quantity.ToString(),cell.width*.25f,true):0);
                UiGuild.Text(cell.x+4*u,cell.yMax-UiGuild.LineHeight(tn)-3*u,UiGuild.Fit(item.itemName,tn,false,room),tn,UiGuild.A(UiGuild.Bone,.85f));
            }
            if(item!=null && item==sealedItem)UiGuild.Stamp(cell.center,cell.width*.78f,sealAt,UiGuild.Bone);
            if(live && e.type==EventType.MouseDown && e.button==0 && hot)
            {
                if(moving!=null)MoveTo(i);
                else if(item!=null){Select(i);pressed=item;down=UiGuild.Pointer;AudioCuePlayer.UI("Select",.18f);}
                zone=0;
                e.Use();
            }
        }
        if(live && e.type==EventType.MouseDrag && pressed!=null && !dragging && (down-UiGuild.Pointer).sqrMagnitude>36)
            DragBegin(bag.items.IndexOf(pressed));
        // Hover: a small sound once per slot, and after a moment the name.
        if(over!=hoverSlot){hoverSlot=over;hoverSince=UiGuild.Now;if(over>=0 && over<count && live && e.type==EventType.Repaint)AudioCuePlayer.UI("Hover",.075f);}

        float py=gy+(4*CellSize+3*Gap+14)*u;
        int pages=PageCount;
        lessRect=UiGuild.PagerLess(x0,py,tB,u);moreRect=UiGuild.PagerMore(x0,py,page,pages,tB,u);
        int step=UiGuild.Pager(410,x0,py,page,pages,tB,u);
        if(step!=0)Turn(step);
        // Carrying an item to another page: rest on an arrow for a moment and the page turns under it.
        if(dragging && (UiGuild.Over(lessRect) || UiGuild.Over(moreRect)))
        {
            if(flipAt<0)flipAt=UiGuild.Now;
            else if(UiGuild.Now-flipAt>.45f){Turn(UiGuild.Over(moreRect)?1:-1);flipAt=UiGuild.Now;}
        }
        else flipAt=-1;
        UiGuild.Text(L.xMax-PadL*u,py+2*u,$"{count} / {bag.capacity} slots",tS,UiGuild.Silver,false,1);

        // Load: always in view; a drop under the focus shows what it would leave before it is done.
        float ly=py+40*u,max=Mathf.Max(.01f,bag.MaxWeight);
        bool full=bag.currentWeight>=max-.0001f;
        UiGuild.Draw(UiGuild.Snap(new Rect(x0,ly,26*u,26*u)),"icon_load",full?UiGuild.Ember:UiGuild.Bone);
        string figure=previewLoad>=0?$"{previewLoad:0.#} / {bag.MaxWeight:0.#} lb":$"{bag.currentWeight:0.#} / {bag.MaxWeight:0.#} lb";
        float fw=UiGuild.Text(L.xMax-PadL*u,ly,figure,tB,full && previewLoad<0?UiGuild.Ember:UiGuild.Bone,true,1);
        if(previewLoad>=0)
        {
            float ax=L.xMax-PadL*u-fw-22*u;
            UiGuild.Draw(new Rect(ax,ly+7*u,15*u,15*u),"arrow",UiGuild.Silver);
            fw+=24*u+UiGuild.Text(ax-5*u,ly,$"{bag.currentWeight:0.#}",tB,UiGuild.A(UiGuild.Bone,.7f),false,1)+5*u;
        }
        UiGuild.Meter(new Rect(x0+36*u,ly+7*u,gw-36*u-fw-16*u,13*u),bag.currentWeight/max,full?UiGuild.Ember:UiGuild.Bone,u,previewLoad>=0?previewLoad/max:-1,NearLimit);
        // Section 30: what the load and any injury leave of walking speed, updated as items are dropped.
        if(TryGetComponent<WeightMovement>(out var feet))
        {
            if(e==null || e.type==EventType.Repaint)feet.Apply();
            if(loadRevision!=bag.Revision || !Mathf.Approximately(loadWalk,feet.Walk))
            {
                loadRevision=bag.Revision;loadWalk=feet.Walk;
                loadLine=$"{InjuryRules.LoadNames[feet.LoadBand]}, {feet.LoadShare*100:0}% of the limit   walking {feet.Walk:0.00} m/s"+(feet.LoadFactor<1?$" (load {feet.LoadFactor*100:0}%)":"")+(feet.InjuryFactor<1?$"   injury {feet.InjuryFactor*100:0}%":"");
            }
            UiGuild.Text(x0+36*u,ly+32*u,UiGuild.Fit(loadLine,tS,false,gw-36*u),tS,UiGuild.Silver);
        }
        UiGuild.Notice(new Rect(x0,ly+62*u,gw,UiGuild.LineHeight(tS)*2),notice,noticeTone,noticeAt,tS,u);

        // ---------------------------------------------------------------- the hands and the chosen item (right)
        float rx=w-Inset*u-RightW*u+slide,ry=L.y;
        UiGuild.Dry=true;
        float bottom;
        try{bottom=Right(rx,ry,u,w,h,false,pointerMoved);}
        finally{UiGuild.Dry=false;}
        // As tall as what it holds; when that is more than the room below the pack's top edge, it starts higher instead of
        // running off the bottom of the screen.
        float rh=Mathf.Max(bottom-ry,Mathf.Min(L.height,360*u));
        ry=Mathf.Round(Mathf.Max(8*u,Mathf.Min(ry,h-8*u-rh)));
        var R=rightField=UiGuild.Snap(new Rect(rx,ry,RightW*u,rh));
        UiGuild.Field(R,u,.94f);
        Right(rx,ry,u,w,h,live,pointerMoved);

        // ---------------------------------------------------------------- over both: the carried item, the name tag
        if(dragging && dragged!=null)
        {
            float s=60*u;
            var ghost=new Rect(pointer.x-s*.3f,pointer.y-s*.3f,s,s);
            if(UiGuild.Picture(dragged.definition))UiGuild.Draw(ghost,dragged.definition.icon,new Rect(0,0,1,1),new Color(1,1,1,.92f));
            else UiGuild.Draw(ghost,Stand(dragged),UiGuild.A(UiGuild.Bone,.9f));
            UiGuild.Tooltip(new Rect(pointer.x,pointer.y+s*.8f,1,1),dragged.itemName,null,tS,u,w,h);
        }
        else if(over>=0 && over<count && UiGuild.Now-hoverSince>.18f && moving==null)
        {
            var item=bag.items[over];
            UiGuild.Tooltip(Cell(over-page*PerPage,w,h),item.itemName,item.quantity>1?$"{item.quantity} in this stack   {item.TotalWeight:0.#} lb":$"{item.TotalWeight:0.#} lb",tS,u,w,h);
        }

        // ---------------------------------------------------------------- releases and cancels
        if(live)
        {
            if(e.rawType==EventType.MouseUp && e.button==0)
            {
                if(dragging)
                {
                    var at=UiGuild.Pointer;
                    int cellAt=-1;
                    for(int c=0;c<PerPage;c++)if(Cell(c,w,h).Contains(at))cellAt=c+page*PerPage;
                    if(cellAt>=0)DragOnSlot(cellAt);
                    else if(handRects[0].Contains(at))DragOnHand(GearSlot.MainHand);
                    else if(handRects[1].Contains(at))DragOnHand(GearSlot.OffHand);
                    else DragCancel();      // released outside every target: nothing happens
                }
                pressed=null;
            }
            // The other mouse button lets go of whatever is being carried or moved.
            if(e.type==EventType.MouseDown && e.button==1 && (dragging || moving!=null)){DragCancel();moving=null;Say("",UiGuild.Tone.Plain);pressed=null;rowsFor=-1;e.Use();}
            // A click outside both fields cancels a pending move; it never reaches the world behind (the menu owns input).
            if(e.type==EventType.MouseDown && e.button==0 && !L.Contains(UiGuild.Pointer) && !R.Contains(UiGuild.Pointer))
            {
                if(moving!=null){moving=null;Say("",UiGuild.Tone.Plain);rowsFor=-1;}
                e.Use();
            }
            UiGuild.Release();
        }
        UiGuild.Alpha=1;
    }
    static readonly float[] NearLimit={.9f};
    // What stands in a slot when an item has no picture of its own (or an empty one): what kind of thing it is, by where it
    // is worn or held; the guild's blank lozenge only for a thing the catalogue does not know at all.
    internal static string Stand(LootItemData item)=>item==null || !item.definition?"icon_unknown":item.definition.slot switch
    {
        GearSlot.MainHand=>"icon_main",GearSlot.OffHand=>"icon_off",GearSlot.Head=>"gear_head",GearSlot.Chest=>"gear_chest",
        GearSlot.Legs=>"gear_legs",GearSlot.Hands=>"gear_hands",GearSlot.Feet=>"gear_feet",
        GearSlot.Accessory1 or GearSlot.Accessory2=>"gear_trinket",_=>"icon_unknown"
    };

    string Detail(LootItemData item)
    {
        if(detailItem==item && detailRevision==bag.Revision)return detailFor;
        detailItem=item;detailRevision=bag.Revision;
        var def=item.definition;
        // An enchanted thing says what its enchantments do in place of the long description.
        // Weapons show the damage the character would deal with them now, and every worn thing its condition (WeaponScaling.Brief).
        string brief=WeaponScaling.Brief(item,bag);
        return detailFor=(item.grade>0?EnchantTuning.Describe(item):def?def.description:"Dungeon salvage")+(DamageKinds.Line(item) is {Length:>0} resists?"\n"+resists:"")+(item.equipped && def && def.category==ItemKind.Armor && DamageKinds.Worn(bag) is {Length:>0} all?"\nAll you wear: "+all.ToLowerInvariant()+".":"")+(brief!=""?"\n"+brief:"")+EquipmentSets.Line(bag,def);
    }
    string HandState(LootItemData item)=>item==null?"":item.sheathed?"stowed":item.twoHands || Grips.MustTwoHand(item.definition) && !item.definition.paired?"two hands":"";

    // The right field's contents from the top down; returns where they end. Drawn twice: once dry to learn its height.
    float Right(float x,float y,float u,float w,float h,bool live,bool pointerMoved)
    {
        var e=Event.current;
        float tS=Mathf.Max(12,18*u),tB=22*u,tA=27*u,x0=x+PadR*u,cw=(RightW-PadR*2)*u;
        float cy=y+20*u;
        UiGuild.Label(x0,cy,HandsLabel,Mathf.Max(11,15*u),UiGuild.A(UiGuild.Silver,.8f));
        cy+=28*u;
        var main=bag.Gear(GearSlot.MainHand);var offItem=bag.Gear(GearSlot.OffHand);
        for(int n=0;n<2;n++)
        {
            var slot=n==0?GearSlot.MainHand:GearSlot.OffHand;
            var item=n==0?main:offItem;
            var hr=UiGuild.Snap(new Rect(x0-8*u,cy,cw+16*u,42*u));
            if(!UiGuild.Dry)handRects[n]=hr;
            bool hot=UiGuild.Over(hr);
            if(dragging)
            {
                // Valid targets show before the pointer reaches them; a hand that will not take it says so under the pointer.
                bool fits=Fits(dragged,slot);
                if(fits){UiGuild.Sliced(hr,"slot",8,8*u,UiGuild.A(UiGuild.Sun,hot?.3f:.14f));UiGuild.Corners(hr,u,UiGuild.Sun,11);}
                else if(hot)UiGuild.Sliced(hr,"slot",8,8*u,UiGuild.A(UiGuild.Ember,.2f));
            }
            else if(hot && item!=null)UiGuild.Sliced(hr,"slot",8,8*u,UiGuild.A(UiGuild.Bone,.07f));
            if((int)slot==refusedHand && UiGuild.Now-refusedAt<.6f)UiGuild.Sliced(hr,"slot",8,8*u,UiGuild.A(UiGuild.Ember,.28f));
            UiGuild.Draw(UiGuild.Snap(new Rect(x0,cy+8*u,26*u,26*u)),n==0?"icon_main":"icon_off",item!=null?UiGuild.Bone:UiGuild.A(UiGuild.Silver,.45f));
            float ty=cy+(42*u-UiGuild.LineHeight(tB))*.5f;
            string state=HandState(item);
            // A weapon held in both hands occupies the other hand too: it is not "empty".
            string name=item!=null?item.itemName:n==1 && main!=null && main.twoHands && !main.sheathed?"with the main hand":n==0 && offItem!=null && offItem.twoHands && !offItem.sheathed?"with the off hand":"Empty";
            float sw=state.Length>0?UiGuild.Width(state,tS)+30*u:0;
            UiGuild.Text(x0+36*u,ty,UiGuild.Fit(name,tB,item!=null,cw-36*u-sw),tB,item!=null?UiGuild.Bone:UiGuild.A(UiGuild.Silver,.55f),item!=null);
            if(state.Length>0)
            {
                UiGuild.Text(x0+cw,ty+3*u,state,tS,UiGuild.Silver,false,1);
                if(item.sheathed)UiGuild.Draw(new Rect(x0+cw-UiGuild.Width(state,tS)-24*u,ty+3*u,19*u,19*u),"mark_stowed",UiGuild.Silver);
            }
            if(item!=null && !dragging && UiGuild.Click(500+n,hr)){Select(bag.items.IndexOf(item));zone=0;AudioCuePlayer.UI("Select",.18f);}
            cy+=44*u;
        }
        // What is worn: the real armour and accessory slots that hold something.
        if(!UiGuild.Dry)wornRects.Clear();
        float wx=x0;bool any=false;
        foreach(var item in bag.items)
        {
            if(!item.equipped || !item.definition || item.definition.slot<GearSlot.Head)continue;
            var wr=UiGuild.Snap(new Rect(wx,cy+2*u,42*u,42*u));
            var st=UiGuild.Slot.None;
            if(item==chosen)st|=UiGuild.Slot.Selected;
            if(UiGuild.Over(wr))st|=UiGuild.Slot.Hover;
            if(!UiGuild.Picture(item.definition))st|=UiGuild.Slot.Unknown;
            var rules=CombatTuning.Live;
            if(item.definition.durability>0 && rules.durability && item.wear>0){float c=bag.Condition(item);if(c<=0)st|=UiGuild.Slot.Broken;else if(c<=rules.wornAt)st|=UiGuild.Slot.Worn;}
            UiGuild.IconSlot(wr,UiGuild.Picture(item.definition),0,st,u,null,Stand(item));
            if(!dragging && UiGuild.Click(520+(int)item.definition.slot,wr)){Select(bag.items.IndexOf(item));zone=0;AudioCuePlayer.UI("Select",.18f);}
            wx+=48*u;any=true;
        }
        if(any)cy+=52*u;
        cy+=4*u;
        UiGuild.Rule(x0,cy,cw,u,UiGuild.A(UiGuild.Sun,.9f));
        cy+=16*u;
        if(chosen==null)
        {
            UiGuild.Text(x0,cy,"The pack is empty.",tB,UiGuild.Bone,true);cy+=UiGuild.LineHeight(tB)+4*u;
            cy+=UiGuild.Block(new Rect(x0,cy,cw,200*u),"What you pick up, buy or are handed appears here.",tS,UiGuild.Silver)+10*u;
        }
        else
        {
            var item=chosen;var def=item.definition;
            // The chosen item: its own picture, its name, how many, what the stack weighs and is worth.
            float pic=70*u;
            var pr=UiGuild.Snap(new Rect(x0,cy,pic,pic));
            if(UiGuild.Picture(def))UiGuild.Draw(pr,def.icon,new Rect(0,0,1,1),Color.white);
            else UiGuild.Draw(UiGuild.Inset(pr,6*u),Stand(item),UiGuild.A(UiGuild.Silver,.9f));
            float nx=x0+pic+14*u,nw=cw-pic-14*u,ny=cy;
            ny+=UiGuild.Block(new Rect(nx,ny,nw,200*u),item.itemName,tA,item.grade>0?EnchantTuning.Colour(item):UiGuild.Bone,true,2);
            string held=item.equipped?(item.sheathed?"Equipped, stowed":"Equipped")+(HandState(item)=="two hands"?", two hands":""):item.quantity>1?$"{item.quantity} in this stack":"In the pack";
            UiGuild.Text(nx,ny,held,tS,item.equipped?UiGuild.Bone:UiGuild.Silver);ny+=UiGuild.LineHeight(tS);
            if(item.definition && item.definition.durability>0 && CombatTuning.Live.durability)
            {
                float c=bag.Condition(item);
                string cond=c<=0?"Broken: half strength":c<=CombatTuning.Live.wornAt?$"Worn {Mathf.CeilToInt(c*100)}%":$"Condition {Mathf.CeilToInt(c*100)}%";
                float cx=nx;
                if(c<=CombatTuning.Live.wornAt){UiGuild.Draw(new Rect(nx,ny+2*u,17*u,17*u),c<=0?"mark_broken":"mark_worn",UiGuild.Ember);cx+=22*u;}
                UiGuild.Text(cx,ny,cond,tS,c<=CombatTuning.Live.wornAt?UiGuild.Ember:UiGuild.Silver);ny+=UiGuild.LineHeight(tS);
            }
            cy=Mathf.Max(cy+pic,ny)+10*u;
            // Unit and total are told apart.
            UiGuild.Draw(UiGuild.Snap(new Rect(x0,cy+3*u,20*u,20*u)),"icon_load",UiGuild.Silver);
            UiGuild.Text(x0+27*u,cy,item.quantity>1?$"{item.TotalWeight:0.#} lb  ({item.weight:0.#} each)":$"{item.TotalWeight:0.#} lb",tB,UiGuild.Bone);
            float vw=UiGuild.Price(x0+cw,cy,item.TotalValue,tB,u,false,1);
            if(item.quantity>1)UiGuild.Text(x0+cw-vw-8*u,cy+3*u,$"({item.value} each)",tS,UiGuild.Silver,false,1);
            cy+=UiGuild.LineHeight(tB)+8*u;
            // Details: three lines at rest; the rest on request, in place (no camera, no new view).
            string full=Detail(item);
            int linesAll=UiGuild.LineCount(full,tS,false,cw);
            cy+=UiGuild.Block(new Rect(x0,cy,cw,600*u),full,tS,UiGuild.Silver,false,details?99:3);
            if(linesAll>3)
            {
                string more=details?"Less":"More detail";
                var mr=new Rect(x0-4*u,cy+2*u,UiGuild.Width(more,tS,true)+34*u,UiGuild.LineHeight(tS)+6*u);
                UiGuild.Draw(new Rect(x0,cy+7*u,13*u,13*u),"chevrons",UiGuild.Over(mr)?UiGuild.Sun:UiGuild.Bone,false,details);
                UiGuild.Text(x0+19*u,cy+4*u,more,tS,UiGuild.Over(mr)?UiGuild.Sun:UiGuild.Bone,true);
                if(UiGuild.Click(600,mr))Do(PackAct.Details);
                cy+=UiGuild.LineHeight(tS)+10*u;
            }
            // Beside what it would replace: worn or held figure, arrow, this one's; the mark and colour say which way it goes.
            var vs=Comparison();
            if(vs.Count>0)
            {
                cy+=8*u;
                float tC=Mathf.Max(11,15*u);
                UiGuild.Label(x0,cy,VersusLabel,tC,UiGuild.A(UiGuild.Silver,.8f));
                UiGuild.Text(x0+cw,cy-3*u,UiGuild.Fit(ComparedWith.itemName,tS,false,cw*.52f),tS,UiGuild.Bone,false,1);
                cy+=26*u;
                foreach(var v in vs){UiGuild.Compare(new Rect(x0,cy,cw,25*u),v.label,v.worn,v.chosen,v.better,tS,u);cy+=25*u;}
                cy+=2*u;
            }
            cy+=8*u;
            // Actions: only the ones that apply, beside the selection. Disposal stands apart from the harmless ones.
            var list=Rows();
            float rowH=40*u;bool apart=false;
            if(!UiGuild.Dry)actionRects.Clear();
            Rect focusRect=default;bool hasFocus=false;
            float scan=cy;
            for(int i=0;i<list.Count;i++)
            {
                if(list[i].danger && !apart){apart=true;scan+=18*u;}
                if(zone==1 && actionFocus==i){focusRect=new Rect(x0-6*u,scan,cw+12*u,rowH);hasFocus=true;}
                scan+=rowH+(list[i].why!=null?UiGuild.LineHeight(tS*.9f)*Mathf.Min(2,UiGuild.LineCount(list[i].why,tS*.9f,false,cw-10*u)):0)+2*u;
            }
            if(hasFocus && !UiGuild.Dry)
            {
                var row=list[actionFocus];
                UiGuild.Pennant(glide.To(focusRect),u,UiGuild.Squeeze(700+actionFocus),row.why!=null?UiGuild.A(UiGuild.Silver,.55f):row.danger?UiGuild.Ember:UiGuild.Sun);
            }
            else if(!UiGuild.Dry && zone!=1)glide.Reset();
            apart=false;
            for(int i=0;i<list.Count;i++)
            {
                var row=list[i];
                if(row.danger && !apart)
                {
                    apart=true;
                    UiGuild.Rule(x0,cy+7*u,cw*.55f,u,UiGuild.A(UiGuild.Ember,.7f));
                    cy+=18*u;
                }
                var rr=new Rect(x0-6*u,cy,cw+12*u,rowH);
                if(!UiGuild.Dry)actionRects.Add(rr);
                // One focus: the pointer takes it when it moves onto a row, keys and pad move it otherwise.
                if(live && pointerMoved && UiGuild.Over(rr) && !dragging && e.type==EventType.Repaint && !(zone==1 && actionFocus==i)){zone=1;actionFocus=i;AudioCuePlayer.UI("Hover",.075f);}
                bool focused=zone==1 && actionFocus==i;
                if(UiGuild.Action(700+i,rr,new UiGuild.Row{label=row.label,icon=row.icon,why=row.why,note=row.note,danger=row.danger,focused=focused,glided=true},tA,u) && !dragging)
                {
                    zone=1;actionFocus=i;
                    Do(row.act);
                    return cy;      // the list has changed under the pass; the next pass draws it
                }
                cy+=rowH;
                // The reason an action is unavailable, in full (two lines if it needs them), never cut short.
                if(row.why!=null)cy+=UiGuild.Block(new Rect(x0+10*u,cy-3*u,cw-10*u,100*u),row.why,tS*.9f,UiGuild.A(UiGuild.Ember,.95f),false,2);
                cy+=2*u;
            }
        }
        // Keys: the real bindings, as glyphs. The second line is what the same hands do with the pack closed.
        cy+=10*u;
        UiGuild.Rule(x0,cy,cw,u,UiGuild.A(UiGuild.Silver,.35f));
        cy+=14*u;
        float kx=x0;
        kx+=UiGuild.Key(kx,cy,"I","Close",tS,u,UiGuild.Bone)+18*u;
        kx+=UiGuild.Key(kx,cy,"Esc","Back",tS,u)+18*u;
        UiGuild.Key(kx,cy,"Tab","Actions",tS,u);
        cy+=UiGuild.LineHeight(tS)+12*u;
        float tK=Mathf.Max(12,17*u);
        kx=x0;
        kx+=UiGuild.Key(kx,cy,"Q",DrawWords,tK,u)+14*u;
        UiGuild.Key(kx,cy,"G","Drop one",tK,u);
        cy+=UiGuild.LineHeight(tK)+8*u;
        UiGuild.Key(x0,cy,UiGuild.KeyName(GripBindings.Key),GripWords+"  (Shift: off hand)",tK,u);
        cy+=UiGuild.LineHeight(tK)+6*u;
        if(UnityEngine.InputSystem.Gamepad.current!=null)
        {
            UiGuild.Text(x0,cy,UiGuild.Fit($"Pad: {GripBindings.PadName(false)} two hands, {GripBindings.PadName(true)} off hand",tK,false,cw),tK,UiGuild.Silver);
            cy+=UiGuild.LineHeight(tK)+6*u;
        }
        return cy+14*u;
    }
}
