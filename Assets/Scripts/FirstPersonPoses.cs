using System.Collections.Generic;
using UnityEngine;

// Where the hands are in the player's own view: how each kind of weapon is carried, guarded, run with and swung. View space, metres:
// x right, y up, z ahead, the eye at zero, seen through the view model's own lens (GameSettings.ViewLens, 54 degrees by default: at
// half a metre the picture is about .9 wide and .51 high).
// Presentation only. When a blow starts, when it can land and when it ends come from the combat clock; these say what it looks like.

// A pose: the weapon hand's grip and the way the weapon stands (up: toward its tip; front: its cutting edge), and the same for the
// off hand. For an empty hand up is the thumb's side and front the way the knuckles face.
public struct FirstPersonPose
{
    public Vector3 grip,off;public Quaternion turn,offTurn;
    // How far the hands are rolled round the weapon from where its edge puts them, degrees: a flat turned to a blow is held in the same fist.
    public float roll;
    public static Quaternion Turn(Vector3 up,Vector3 front)
    {
        up.Normalize();front=Vector3.ProjectOnPlane(front,up);
        if(front.sqrMagnitude<1e-5f)front=Vector3.ProjectOnPlane(Vector3.forward,up);
        return Quaternion.LookRotation(front.normalized,up);
    }
    public Vector3 Up=>turn*Vector3.up;
    public Vector3 Front=>turn*Vector3.forward;
    public static FirstPersonPose Mix(in FirstPersonPose a,in FirstPersonPose b,float t)
    {
        t=Mathf.Clamp01(t);
        return new FirstPersonPose{grip=Vector3.Lerp(a.grip,b.grip,t),off=Vector3.Lerp(a.off,b.off,t),turn=Quaternion.Slerp(a.turn,b.turn,t),offTurn=Quaternion.Slerp(a.offTurn,b.offTurn,t),roll=Mathf.Lerp(a.roll,b.roll,t)};
    }
    public FirstPersonPose Hand(Vector3 at,Vector3 up,Vector3 front){var p=this;p.grip=at;p.turn=Turn(up,front);return p;}
    public FirstPersonPose Rolled(float by){var p=this;p.roll=by;return p;}
    public FirstPersonPose Left(Vector3 at,Vector3 up,Vector3 front){var p=this;p.off=at;p.offTurn=Turn(up,front);return p;}
}

// How a family of weapons is handled. One of these serves every weapon of the family; ViewHandlings.Of picks it from the moveset.
public sealed class ViewHandling
{
    public string name;
    public FirstPersonPose low,ready,guard,sprint;
    // Both hands on it; how far apart along it (positive: the off hand is nearer the butt); the off hand leads (a spear).
    public bool joined,pair,bow,fists;
    public float gap=.10f;
    // Where on the held part the weapon hand sits: metres down from its upper end, or up from its lower end when negative. NaN: where the body has it.
    public float seat=float.NaN;
    // How the handle slants across each palm, how far each hand is rolled round it, and the thickest a handle is shown.
    public float slant=6,offSlant=6,roll,offRoll,most=.0175f;
    // The furthest it may come to slant as the weapon is reached out with.
    public float lay=24;
    // 0 a dagger, 1 the heaviest: how much it lags, how deep it winds up, how long it takes to settle.
    public float weight=.35f;
    // A swing's hand travel (metres) and how far ahead it reaches when it lands.
    public float arc=.21f,reach=.10f;
    // Blade length ahead at the middle of a swing, as a lean up (degrees), so the blow is seen crossing the view and not end on.
    public float rise=14;
}
public static class ViewHandlings
{
    static FirstPersonPose P(float x,float y,float z,float ux,float uy,float uz,float fx,float fy,float fz)
        =>new FirstPersonPose{off=new Vector3(-.27f,-.46f,.30f),offTurn=FirstPersonPose.Turn(new Vector3(.25f,.75f,.5f),new Vector3(.2f,-.5f,.85f))}.Hand(new Vector3(x,y,z),new Vector3(ux,uy,uz),new Vector3(fx,fy,fz));
    static FirstPersonPose L(this FirstPersonPose p,float x,float y,float z,float ux,float uy,float uz,float fx,float fy,float fz)
        =>p.Left(new Vector3(x,y,z),new Vector3(ux,uy,uz),new Vector3(fx,fy,fz));
    public static readonly ViewHandling
    Sword=new(){name="sword",weight=.35f,arc=.22f,seat=.050f,
        low=P(.225f,-.232f,.47f, -.14f,.50f,.86f, -.62f,-.62f,.38f),
        ready=P(.200f,-.176f,.47f, -.20f,.83f,.52f, -.74f,-.42f,.42f),
        guard=P(.185f,-.125f,.43f, -.80f,.54f,.26f, -.10f,-.72f,.62f).L(-.20f,-.24f,.36f, .35f,.85f,.1f, .25f,.35f,.9f).Rolled(42),
        sprint=P(.235f,-.205f,.44f, -.34f,.34f,.88f, -.45f,-.85f,.2f)},
    Rapier=new(){name="rapier",weight=.2f,arc=.17f,reach=.12f,seat=.048f,slant=9,lay=32,rise=6,
        low=P(.225f,-.255f,.48f, -.12f,.34f,.93f, -.45f,-.85f,.2f),
        ready=P(.19f,-.195f,.485f, -.20f,.77f,.60f, -.55f,-.75f,.25f),
        guard=P(.18f,-.10f,.44f, -.62f,.62f,.48f, .1f,-.5f,.85f).L(-.20f,-.24f,.36f, .35f,.85f,.1f, .25f,.35f,.9f),
        sprint=P(.235f,-.21f,.45f, -.28f,.28f,.92f, -.35f,-.9f,.1f)},
    Dagger=new(){name="dagger",weight=.08f,arc=.23f,reach=.12f,seat=.046f,most=.0145f,
        low=P(.225f,-.245f,.44f, -.30f,.55f,.78f, -.6f,-.6f,.3f),
        ready=P(.185f,-.176f,.45f, -.34f,.76f,.55f, -.68f,-.45f,.45f),
        guard=P(.12f,-.10f,.40f, -.78f,.60f,.16f, .3f,.15f,.94f).L(-.18f,-.20f,.36f, .35f,.85f,.1f, .25f,.35f,.9f),
        sprint=P(.225f,-.205f,.41f, -.30f,.42f,.86f, -.5f,-.8f,.2f)},
    Pair=new(){name="pair",pair=true,weight=.1f,arc=.21f,reach=.12f,seat=.046f,most=.0145f,
        low=P(.225f,-.245f,.44f, -.28f,.55f,.78f, -.6f,-.6f,.3f).L(-.225f,-.255f,.42f, .28f,.55f,.78f, .6f,-.6f,.3f),
        ready=P(.19f,-.179f,.43f, -.32f,.77f,.55f, -.68f,-.45f,.45f).L(-.185f,-.186f,.47f, .32f,.76f,.57f, .68f,-.45f,.45f),
        guard=P(.095f,-.10f,.40f, -.66f,.74f,.12f, .35f,.15f,.92f).L(-.095f,-.115f,.42f, .66f,.74f,.12f, -.35f,.15f,.92f),
        sprint=P(.225f,-.205f,.40f, -.28f,.60f,.75f, -.5f,-.8f,.2f).L(-.225f,-.215f,.43f, .28f,.64f,.71f, .5f,-.8f,.2f)},
    Blunt=new(){name="blunt",weight=.5f,arc=.24f,seat=float.NaN,slant=5,rise=22,most=.0165f,
        low=P(.24f,-.262f,.47f, .02f,.62f,.78f, -.55f,-.62f,.5f),
        ready=P(.215f,-.195f,.47f, .02f,.86f,.51f, -.62f,-.38f,.66f),
        guard=P(.175f,-.125f,.42f, -.72f,.66f,.20f, .30f,.05f,.95f).L(-.20f,-.24f,.36f, .35f,.85f,.1f, .25f,.35f,.9f),
        sprint=P(.24f,-.21f,.44f, -.20f,.52f,.83f, -.4f,-.8f,.3f)},
    TwoSword=new(){name="twosword",joined=true,weight=.5f,gap=.10f,seat=.052f,arc=.20f,offRoll=18,
        low=P(.130f,-.225f,.46f, -.14f,.50f,.86f, -.66f,-.62f,.30f),
        ready=P(.120f,-.170f,.46f, -.16f,.82f,.55f, -.74f,-.46f,.42f),
        guard=P(.160f,-.090f,.43f, -.84f,.48f,.26f, -.10f,-.70f,.64f).Rolled(40),
        sprint=P(.165f,-.195f,.44f, .26f,.66f,.70f, -.75f,-.1f,.55f)},
    Great=new(){name="great",joined=true,weight=.85f,gap=.115f,seat=.055f,arc=.22f,offRoll=18,most=.0185f,rise=16,
        low=P(.130f,-.225f,.48f, -.12f,.50f,.86f, -.70f,-.55f,.45f),
        ready=P(.125f,-.165f,.49f, -.18f,.80f,.57f, -.76f,-.30f,.55f),
        guard=P(.170f,-.085f,.44f, -.85f,.46f,.26f, -.10f,-.66f,.68f).Rolled(36),
        sprint=P(.170f,-.195f,.45f, .34f,.70f,.63f, -.75f,-.05f,.6f)},
    Haft=new(){name="haft",joined=true,weight=.8f,gap=.17f,arc=.22f,slant=5,offRoll=20,most=.0175f,rise=22,
        low=P(.155f,-.185f,.49f, -.20f,.54f,.82f, -.60f,-.52f,.55f),
        ready=P(.145f,-.125f,.50f, -.24f,.78f,.58f, -.66f,-.34f,.68f),
        guard=P(.205f,-.105f,.50f, -.80f,.40f,.44f, .40f,-.02f,.92f),
        sprint=P(.20f,-.205f,.44f, .08f,.66f,.75f, -.7f,-.05f,.7f)},
    Spear=new(){name="spear",joined=true,weight=.5f,gap=-.25f,seat=-.20f,arc=.155f,reach=.14f,slant=10,offSlant=10,lay=27,roll=-42,offRoll=-128,most=.0160f,rise=4,
        low=P(.225f,-.225f,.33f, -.38f,.16f,.91f, -.1f,-.98f,.15f),
        ready=P(.215f,-.180f,.33f, -.36f,.17f,.92f, -.1f,-.98f,.15f),
        guard=P(.190f,-.155f,.36f, -.76f,.42f,.48f, .1f,-.7f,.7f),
        sprint=P(.24f,-.22f,.32f, -.22f,.55f,.80f, -.2f,-.8f,.5f)},
    SpearOne=new(){name="spearone",weight=.45f,arc=.16f,reach=.15f,slant=8,lay=26,roll=-15,most=.0160f,rise=5,
        low=P(.235f,-.235f,.44f, -.16f,.20f,.96f, -.1f,-.98f,.15f),
        ready=P(.225f,-.185f,.44f, -.14f,.18f,.97f, -.1f,-.98f,.15f),
        guard=P(.21f,-.12f,.42f, -.62f,.60f,.50f, .1f,-.6f,.8f).L(-.20f,-.24f,.36f, .35f,.85f,.1f, .25f,.35f,.9f),
        sprint=P(.25f,-.23f,.42f, -.18f,.60f,.78f, -.2f,-.8f,.5f)},
    Staff=new(){name="staff",weight=.4f,arc=.20f,slant=5,lay=21,most=.0165f,rise=20,
        low=P(.255f,-.225f,.50f, -.14f,.60f,.79f, -.55f,-.6f,.5f),
        ready=P(.235f,-.175f,.50f, -.22f,.76f,.61f, -.55f,-.55f,.6f),
        guard=P(.19f,-.12f,.47f, -.66f,.55f,.51f, .3f,-.3f,.9f).L(-.20f,-.22f,.38f, .35f,.85f,.1f, .25f,.35f,.9f),
        sprint=P(.26f,-.22f,.44f, .02f,.62f,.78f, -.5f,-.5f,.6f)},
    StaffTwo=new(){name="stafftwo",joined=true,weight=.5f,gap=.34f,arc=.20f,slant=5,offRoll=20,most=.0165f,rise=20,
        low=P(.17f,-.175f,.49f, -.18f,.60f,.78f, -.6f,-.5f,.5f),
        ready=P(.155f,-.125f,.50f, -.27f,.62f,.74f, -.6f,-.45f,.6f),
        guard=P(.205f,-.105f,.50f, -.78f,.44f,.45f, .36f,-.1f,.92f),
        sprint=P(.20f,-.17f,.44f, .08f,.64f,.76f, -.6f,-.3f,.65f)},
    Bow=new(){name="bow",bow=true,weight=.25f,slant=6,most=.0165f,arc=.18f,
        low=P(.215f,-.225f,.50f, -.28f,.90f,.34f, .52f,-.15f,.84f),
        ready=P(.197f,-.177f,.52f, -.20f,.95f,.22f, .50f,-.10f,.86f),
        guard=P(.12f,-.10f,.50f, -.35f,.93f,.10f, 0,-.1f,.99f),
        sprint=P(.24f,-.205f,.47f, -.45f,.70f,.55f, .45f,-.35f,.8f)},
    Crossbow=new(){name="crossbow",joined=true,bow=true,weight=.55f,gap=-.22f,seat=float.NaN,slant=12,offSlant=10,roll=-48,offRoll=-138,most=.018f,arc=.14f,
        low=P(.150f,-.215f,.32f, -.22f,.12f,.96f, 0,-1,.1f),
        ready=P(.135f,-.170f,.33f, -.16f,.10f,.98f, 0,-1,.1f),
        guard=P(.12f,-.17f,.34f, -.45f,.45f,.77f, 0,-1,.4f),
        sprint=P(.19f,-.23f,.34f, -.55f,.35f,.76f, -.1f,-.9f,.4f)},
    Fists=new(){name="fists",fists=true,weight=.05f,arc=.2f,reach=.2f,most=.016f,
        low=P(.225f,-.247f,.45f, -.55f,.62f,.45f, -.25f,-.35f,.9f).L(-.230f,-.256f,.45f, .55f,.62f,.45f, .25f,-.35f,.9f),
        ready=P(.153f,-.166f,.38f, -.88f,.44f,-.16f, -.14f,.56f,.80f).L(-.140f,-.150f,.43f, .88f,.44f,-.16f, .14f,.56f,.80f),
        guard=P(.105f,-.115f,.34f, -.84f,.50f,-.22f, -.12f,.66f,.72f).L(-.105f,-.108f,.38f, .84f,.50f,-.22f, .12f,.66f,.72f),
        sprint=P(.19f,-.205f,.41f, -.35f,.90f,.1f, -.2f,.1f,.95f).L(-.19f,-.21f,.41f, .35f,.90f,.1f, .2f,.1f,.95f)},
    // A pickaxe: held low on its haft like a mace, however the body holds it.
    Pick=new(){name="pick",weight=.45f,arc=.2f,reach=.12f,seat=-.12f,slant=6,most=.0165f,
        low=P(.225f,-.265f,.44f, -.42f,.72f,.55f, -.35f,-.35f,.85f),
        ready=P(.205f,-.225f,.46f, -.36f,.80f,.48f, -.40f,-.30f,.86f),
        guard=P(.17f,-.20f,.44f, -.72f,.62f,.30f, .1f,.0f,.98f),
        sprint=P(.23f,-.25f,.43f, -.45f,.68f,.58f, -.35f,-.35f,.85f)},
    // Things carried in the hand that are not swung as a rule: a wand, a chime, a symbol, an orb, a book.
    Charm=new(){name="charm",weight=.1f,slant=6,lay=22,most=.014f,arc=.18f,reach=.13f,
        low=P(.225f,-.245f,.46f, -.16f,.60f,.78f, -.55f,-.6f,.4f),
        ready=P(.195f,-.176f,.47f, -.18f,.80f,.57f, -.62f,-.45f,.5f),
        guard=P(.13f,-.10f,.42f, -.52f,.82f,.2f, .1f,.1f,.98f).L(-.18f,-.20f,.36f, .35f,.85f,.1f, .25f,.35f,.9f),
        sprint=P(.23f,-.21f,.44f, -.2f,.50f,.85f, -.45f,-.7f,.4f)};


    // What the other hand carries.
    public static readonly FirstPersonPose
        ShieldLow=default(FirstPersonPose).Left(new Vector3(-.285f,-.270f,.47f),new Vector3(.10f,.97f,-.1f),new Vector3(-.42f,.0f,.90f)),
        ShieldReady=default(FirstPersonPose).Left(new Vector3(-.275f,-.235f,.47f),new Vector3(.12f,.98f,-.06f),new Vector3(-.30f,.05f,.95f)),
        ShieldGuard=default(FirstPersonPose).Left(new Vector3(-.165f,-.215f,.49f),new Vector3(.10f,.92f,.37f),new Vector3(-.06f,-.36f,.93f)),
        ShieldBash=default(FirstPersonPose).Left(new Vector3(-.03f,-.095f,.66f),new Vector3(.05f,.97f,.20f),new Vector3(.05f,-.12f,.99f)),
        Torch=default(FirstPersonPose).Left(new Vector3(-.255f,-.190f,.50f),new Vector3(-.06f,.97f,.22f),new Vector3(.45f,-.1f,.88f)),
        Lantern=default(FirstPersonPose).Left(new Vector3(-.255f,-.045f,.50f),new Vector3(.95f,.10f,.10f),new Vector3(.05f,.12f,.98f)),
        CharmLeft=default(FirstPersonPose).Left(new Vector3(-.215f,-.165f,.47f),new Vector3(.12f,.86f,.48f),new Vector3(.55f,-.30f,.75f));

    static readonly Dictionary<string,ViewHandling> byStyle=new()
    {
        ["Sword"]=Sword,["MovesLongsword"]=Sword,["MovesKatana"]=Sword,["MovesBastard"]=Sword,["MovesEmberOne"]=Sword,
        ["MovesDaggerOne"]=Dagger,["MovesDagger"]=Pair,["MovesAxeOne"]=Blunt,["MovesHammerOne"]=Blunt,["MovesMace"]=Blunt,
        ["MovesSwordTwo"]=TwoSword,["MovesBastardTwo"]=TwoSword,["MovesLongswordTwo"]=TwoSword,["MovesKatanaTwo"]=TwoSword,["MovesEmberTwo"]=TwoSword,
        ["MovesGreatsword"]=Great,["MovesZweihander"]=Great,["MovesColossal"]=Great,
        ["MovesBattleaxe"]=Haft,["MovesWarhammer"]=Haft,["MovesMaceTwo"]=Haft,["MovesScythe"]=Haft,
        ["MovesSpear"]=Spear,["MovesSpearOne"]=SpearOne,["MovesStaff"]=Staff,["MovesStaffTwo"]=StaffTwo,
        ["MovesLongbow"]=Bow,["MovesCrossbow"]=Crossbow,["MovesFist"]=Fists,["MovesClaws"]=Fists,["Boxing"]=Fists,["MovesFistBoth"]=Fists,["MovesClawsBoth"]=Fists,["BoxingRight"]=Fists,
    };
    // Asked every frame: the answer is kept until the style, the weapon or the grip changes (a name is a new string each time it is read).
    static (Object style,ItemDefinition weapon,bool two) askedOf;static ViewHandling answer;
    public static ViewHandling Of(CombatController c)
    {
        var asked=((Object)c.Style,c.Weapon,c.HeldTwoHanded);
        if(answer!=null && ReferenceEquals(asked.Item1,askedOf.style) && ReferenceEquals(asked.Item2,askedOf.weapon) && asked.Item3==askedOf.two)return answer;
        askedOf=asked;return answer=Find(c);
    }
    static ViewHandling Find(CombatController c)
    {
        var w=c.Weapon;string style=c.Style?c.Style.name:"";
        if(!w)return Fists;
        if(w.conduit is ConduitKind.Wand or ConduitKind.Orb or ConduitKind.Grimoire or ConduitKind.Seal or ConduitKind.Chime or ConduitKind.Talisman or ConduitKind.Relic)return Charm;
        // The brace sets keep the weapon hand beside a shield held in both arms.
        if(style.EndsWith("Brace"))return Sword;
        if(w.equippedModel && w.equippedModel.name.Contains("Rapier") && !c.HeldTwoHanded)return Rapier;
        if(w.name.StartsWith("Pick"))return c.HeldTwoHanded?Haft:Pick;
        if(byStyle.TryGetValue(style,out var h))return h;
        return w.weapon switch
        {
            WeaponClass.Dagger=>w.paired?Pair:Dagger,WeaponClass.Greatsword=>Great,WeaponClass.Mace=>c.HeldTwoHanded?Haft:Blunt,WeaponClass.Axe or WeaponClass.Hammer=>c.HeldTwoHanded?Haft:Blunt,
            WeaponClass.Polearm=>c.HeldTwoHanded?Spear:SpearOne,WeaponClass.Bow=>Bow,_=>c.HeldTwoHanded?TwoSword:Sword
        };
    }
}

// What a strike looks like. A cut is an arc: the way the point travels across the view, how far back it is wound and how far through it
// goes. The blade's line and its edge both come from the arc, so the edge always leads. Named by the body's clip, so every moveset has
// its strikes here, whatever weapon it is for.
public readonly struct FirstPersonMove
{
    public enum Kind{Cut,Thrust,Punch,Bash,Kick,Body}
    public readonly Kind kind;
    // The way the point travels as the blow lands, degrees on the screen: 0 right, 90 up, 180 left, 270 down.
    public readonly float way,back,through;
    // Where the middle of the arc is, off the usual place; a punch's or thrust's curve to the side.
    public readonly float x,y,curl;
    public readonly bool left;
    public FirstPersonMove(Kind kind,float way,float back=95,float through=85,float x=0,float y=0,float curl=0,bool left=false){this.kind=kind;this.way=way;this.back=back;this.through=through;this.x=x;this.y=y;this.curl=curl;this.left=left;}

    static FirstPersonMove C(float way,float back=95,float through=85,float x=0,float y=0)=>new(Kind.Cut,way,back,through,x,y);
    static FirstPersonMove T(float x=0,float y=0,float curl=0)=>new(Kind.Thrust,0,0,0,x,y,curl);
    static FirstPersonMove F(bool left,float way,float curl,float y=0)=>new(Kind.Punch,way,0,0,0,y,curl,left);
    public static readonly Dictionary<string,FirstPersonMove> Table=new()
    {
        ["Cut"]=C(222),["ReturnCut"]=C(30),["Sweep"]=C(181,105,95,0,-.03f),["Cleave"]=C(256,120,62),
        ["SlashR"]=C(182),["SlashL"]=C(7),["Chop"]=C(254,112,60),["RisingCut"]=C(118,95,75,0,-.02f),["LowSweep"]=C(182,100,90,0,-.08f),
        ["Undercut"]=C(124,90,80,0,-.05f),["SwordFinisher"]=C(245,125,80),["StepSweepR"]=C(12,100,90),["StepSweepL"]=C(180,100,90),
        ["SlideCut"]=C(181,95,90,0,-.07f),["SideCutR"]=C(182),["SideCutL"]=C(9),["RunCut"]=C(217,110,85),["RiposteCut"]=C(229,85,85),
        ["RetreatCut"]=C(217,85,80),["PunishCut"]=C(235,110,75),["DownStrike"]=C(280,100,56),["BackSlash"]=C(128,100,92),["AirCleave"]=C(278,108,60),
        ["TwoOverhead"]=C(257,125,60),["TwoDiagonal"]=C(222,115,82),["TwoRising"]=C(38,100,82,0,-.03f),["TwoPlunge"]=T(0,-.02f),["TwoWheel"]=C(186,115,95),["TwoWheelBack"]=C(-10,105,95),["TwoCrush"]=C(260,130,62),["StaffJab"]=T(),["StaffSwingR"]=C(187,100,88),["StaffSwingL"]=C(-14,95,88),["StaffSweep"]=C(182,100,90,0,-.07f),["StaffDrive"]=T(0,.02f),["TwoFlow"]=C(188,105,95),
        ["Stab"]=T(),["Lunge"]=T(0,.01f,.6f),["LungeThrust"]=T(0,.01f,1),
        ["Jab"]=F(true,0,0),["Cross"]=F(false,0,0),["Hook"]=F(true,0,.26f),["RightHook"]=F(false,180,.26f),["Uppercut"]=F(false,90,.24f),["Haymaker"]=F(false,200,.32f),
        ["Overhand"]=F(false,270,.24f),["StepInUppercut"]=F(false,90,.24f),["StepHookR"]=F(false,180,.26f),["StepHookL"]=F(true,0,.26f),["SlipHookR"]=F(false,180,.24f),
        ["SlipHookL"]=F(true,0,.24f),["RisingUppercut"]=F(false,90,.28f),["RisingPower"]=F(true,90,.30f),["RiposteCross"]=F(false,0,0),["RetreatJab"]=F(true,0,0),
        ["DivePunch"]=F(false,270,.22f),["Counterpunch"]=F(false,0,.05f),["BoxFinisher"]=F(false,225,.3f),["BodyShot"]=F(true,0,.12f,-.12f),["BackCross"]=F(false,180,.12f),
        ["AirSmash"]=F(false,270,.29f),["Superman"]=F(false,250,.12f),["SlideKick"]=new(Kind.Kick,0),["Drive"]=new(Kind.Bash,0),["ShieldCharge"]=new(Kind.Bash,0),
    };
    public static FirstPersonMove Of(AttackDefinition a)
    {
        if(a.context==AttackContext.Execution)return new(Kind.Body,0);
        if(a.clip!=null && Table.TryGetValue(a.clip,out var m))return m;
        if(a.source is StrikeSource.LeftFoot or StrikeSource.RightFoot)return new(Kind.Kick,0);
        if(a.source==StrikeSource.RightShoulder)return new(Kind.Bash,0);
        if(a.source!=StrikeSource.Equipped)return F(a.source==StrikeSource.LeftHand,0,0);
        return new(Kind.Body,0);
    }
    // A value through a blow, by its own beats: rest, wound up, about to land, the middle of the blow, its end, carried through, let go.
    // Monotone between beats (Fritsch and Carlson), so nothing overshoots that was not asked to.
    public static float Run(float t,float[] at,float[] v)
    {
        int n=at.Length;if(t<=at[0])return v[0];if(t>=at[n-1])return v[n-1];
        int i=0;while(i<n-2 && t>at[i+1])i++;
        float D(int k)=>(v[k+1]-v[k])/Mathf.Max(1e-4f,at[k+1]-at[k]);
        float M(int k){if(k==0 || k==n-1)return 0;float a=D(k-1),b=D(k);return a*b<=0?0:2*a*b/(a+b);}
        float h=at[i+1]-at[i],s=(t-at[i])/Mathf.Max(1e-4f,h),s2=s*s,s3=s2*s;
        return v[i]*(2*s3-3*s2+1)+M(i)*h*(s3-2*s2+s)+v[i+1]*(-2*s3+3*s2)+M(i+1)*h*(s3-s2);
    }
    static readonly float[] at=new float[7],v=new float[7];
    static void Beats(AttackDefinition a)
    {
        at[0]=0;at[1]=a.active.x*.70f;at[2]=a.active.x;at[3]=(a.active.x+a.active.y)*.5f;at[4]=a.active.y;at[5]=Mathf.Lerp(a.active.y,Mathf.Max(a.chain.x,a.active.y+.05f),.6f);at[6]=1;
    }
    static float Run(float t,float a0,float a1,float a2,float a3,float a4,float a5,float a6){v[0]=a0;v[1]=a1;v[2]=a2;v[3]=a3;v[4]=a4;v[5]=a5;v[6]=a6;return Run(t,at,v);}
    // The pose of a blow at a moment of it. charge: how long it has been held back (0 to 1).
    public FirstPersonPose At(ViewHandling h,AttackDefinition a,float t,float charge)
    {
        Beats(a);
        var pose=h.ready;float heavy=a.heavy?1:0;
        float deep=1+.10f*heavy+.12f*charge;
        switch(kind)
        {
            case Kind.Cut:
            {
                float w=way*Mathf.Deg2Rad;var travel=new Vector3(Mathf.Cos(w),Mathf.Sin(w),0);
                float back=this.back*deep*Mathf.Lerp(.92f,1.06f,h.weight),through=this.through*Mathf.Lerp(.76f,.84f,h.weight)*(travel.y<0?1-.5f*travel.y*travel.y:1)*(travel.x>0 && !h.joined?1-.4f*travel.x:1);
                float turn=Run(t,-back*.45f,-back,-back*.60f,0,through*.46f,through*(h.joined?.80f:.72f),through*(h.joined?.5f:.45f));
                // A backhand is led by the hand: the arm opens from the elbow and the blade trails it, coming level with it only as it ends.
                float open=travel.x>0?travel.x*(h.joined?.55f:1):0;
                turn=Mathf.Lerp(turn,Run(t,-back*.45f,-back,-back*.72f,-30,through*.18f,through*(h.joined?.45f:.62f),through*(h.joined?.2f:.5f)),open);
                // The hand goes ahead of the point on the way in and is overtaken by it: weight at the end of an arm.
                float hand=Mathf.Lerp(Run(t,-.35f,-1,-.42f,.12f,.62f,.86f,.72f),Run(t,-.35f,-1,-.30f,.40f,.95f,1.15f,.95f),open);
                float ahead=Run(t,0,-.55f,.45f,1,.75f,.30f,.15f);
                var fwd=(Quaternion.AngleAxis(-h.rise*Mathf.Abs(travel.x),Vector3.right)*Vector3.forward);
                fwd=Vector3.ProjectOnPlane(fwd,travel).normalized;
                // A blow from above comes down across the view, not straight away behind the hands: it is seen as it lands.
                float steep=Mathf.Clamp01((-travel.y-.5f)*2.2f);
                if(steep>0){turn-=Run(t,0,0,8,17,17,10,0)*steep;fwd=Vector3.ProjectOnPlane(Quaternion.AngleAxis(-24*steep,Vector3.up)*fwd,travel).normalized;}
                float r=turn*Mathf.Deg2Rad;
                // Wound up it stands clear of the picture's lower edge; carried through it comes round level, so the blade and not its pommel
                // is what is seen. The edge is the way the arc itself goes, wherever it has been bent.
                float side=Mathf.Abs(travel.x)*(1-Mathf.Clamp01(travel.y*2));
                Vector3 Way(float w)
                {
                    var to=travel;
                    if(w>0)to.y*=Mathf.Lerp(1,Mathf.Lerp(.36f,.75f,Mathf.Pow(travel.y,4)),Mathf.SmoothStep(0,1,w/Mathf.Max(.2f,through*.0125f)));
                    // A cut from below is drawn back beside the hip, not behind it.
                    else if(to.y>0)to.y*=.45f;
                    else to.y-=.38f*side*Mathf.SmoothStep(0,1,-w/Mathf.Max(.2f,back*.0175f));
                    return (fwd*Mathf.Cos(w)+to*Mathf.Sin(w)).normalized;
                }
                var up=Way(r);var edge=Way(r+.03f)-Way(r-.03f);
                float middle=h.joined?.03f:.055f;
                var centre=new Vector3(middle+x+.055f*steep,-.155f+y+.035f*steep,.45f+.03f*steep);
                pose.grip=centre+new Vector3(travel.x*h.arc*hand,travel.y*h.arc*(hand<0?travel.y>0?.38f:.95f:.46f)*hand,h.reach*ahead);
                if(hand<0)pose.grip.y-=.055f*side*hand;
                // The hands are carried on with the blade as it lands: the forearm comes round behind it, where the wrist alone would have to bend.
                pose.grip+=new Vector3(travel.x*.05f,travel.y*.03f,0)*Run(t,0,0,0,.25f,1,.8f,.15f);
                // A forehand folds across the body as it runs out: the hand ends before the other shoulder, the blade out to that side.
                if(!h.joined && travel.x<0)pose.grip+=new Vector3(-.05f,.03f,-.03f)*(-travel.x*Run(t,0,0,0,0,.2f,1,.25f));
                // A backhand opens the whole arm to its own side: the wrist cannot follow the blade round by itself.
                if(!h.joined && travel.x>0){float w1=travel.x*Run(t,0,0,.35f,1,1,1,.3f);pose.grip+=new Vector3(.07f,-.01f,-.13f)*w1+new Vector3(.04f,0,0)*(travel.x*Run(t,0,0,0,.2f,.8f,1,.3f));}
                if(hand<0 && travel.y>0)pose.grip.y-=.075f*hand;
                // A hand wound up beside the head is kept out to its own side, clear of the face.
                if(!h.joined && hand<0)pose.grip.x=Mathf.Max(pose.grip.x,.06f-.1f*hand*(1-Mathf.Abs(travel.x)));
                // Two hands bring an overhead blow right down before them: the arms go out at the foot of the picture and the weapon is seen over them.
                if(h.joined && travel.y<-.5f && hand>.12f)pose.grip+=new Vector3(0,-.040f,.02f)*(-travel.y*Mathf.Clamp01((hand-.12f)/.7f));
                // As the blow runs out the forearm turns the edge down again: held sideways to the end, the hand is folded double on it.
                float ease=Run(t,0,0,0,0,.08f,Mathf.Lerp(.36f,.66f,h.weight*2.8f),.96f)*(h.joined?Mathf.Clamp01((travel.x-.3f)*1.6f):1);
                if(ease>0)
                {
                    var rest=h.ready.turn*Vector3.forward;float over=Vector3.SignedAngle(Vector3.ProjectOnPlane(edge,up),Vector3.ProjectOnPlane(rest,up),up);
                    edge=Quaternion.AngleAxis(Mathf.Clamp(over,-85,85)*Mathf.InverseLerp(178,140,Mathf.Abs(over))*ease,up)*edge;
                }
                pose.turn=FirstPersonPose.Turn(up,edge);
                if(!h.joined && !h.pair)pose=Balance(pose,hand);
                break;
            }
            case Kind.Thrust:
            {
                float push=Run(t,-.2f,-1,.15f,.92f,1,.55f,.1f);
                var from=h.ready.grip;var to=new Vector3(h.joined?.135f:.10f,-.135f+y,h.ready.grip.z+.02f+h.reach);
                // Low on its own side, the point on the middle of the view: the shaft is seen going out to what it strikes.
                var aim=(new Vector3(x*.4f,y+.01f,1.55f)-Vector3.Lerp(from,to,.6f)).normalized;
                pose.grip=push>=0?Vector3.Lerp(from,to,push):from+new Vector3(.03f,.03f,-.13f)*-push*deep;
                float line=Run(t,.25f,.85f,1,1,1,.7f,.1f);
                // A lunge starts from the hip and goes further than a stab.
                if(curl>0)pose.grip+=push>=0?new Vector3(.02f,-.050f,-.03f)*(curl*(1-push))+new Vector3(-.01f,.012f,.055f)*(curl*push):new Vector3(.02f,-.050f,-.03f)*curl*(1+push*.2f);
                var held=h.ready;
                pose.turn=Quaternion.Slerp(held.turn,FirstPersonPose.Turn(aim,Vector3.down+new Vector3(-.5f,0,0)),line);
                if(!h.joined && !h.pair)pose=Balance(pose,-push*.6f);
                break;
            }
            case Kind.Punch:
            {
                float push=Run(t,-.2f,-.75f,.25f,1,.95f,.40f,.05f),bow=Run(t,.1f,.65f,.95f,.35f,-.25f,-.45f,-.1f);
                float s=left?-1:1;float w=way*Mathf.Deg2Rad;var travel=new Vector3(Mathf.Cos(w),Mathf.Sin(w),0);
                var from=left?h.ready.off:h.ready.grip;var to=new Vector3(s*.025f,-.052f+y,.624f);
                var p=push>=0?Vector3.Lerp(from,to,push):from+new Vector3(s*.03f,-.01f,-.12f)*-push*deep;
                p-=travel*(curl*bow);
                // A straight turns over as it lands; a hook keeps its thumb up; an uppercut's palm faces back.
                var up=curl<.1f?new Vector3(-s,.12f,0):Mathf.Abs(travel.y)>.8f && travel.y>0?new Vector3(s*.9f,.2f,-.3f):new Vector3(-s*.25f,.95f,-.1f);
                // The knuckles go where the forearm points: a fist is struck with a straight wrist.
                var fore=(p-new Vector3(s*.19f,-.33f,.02f)).normalized;
                var front=curl<.1f?fore:Mathf.Abs(travel.y)>.8f?travel*.7f*Mathf.Clamp01(1-bow)+fore:Vector3.forward*(.35f+.5f*Mathf.Clamp01(bow))+travel*.8f*Mathf.Clamp01(1-bow*.6f);
                var other=left?h.ready.grip:h.ready.off;other=Vector3.Lerp(other,left?h.guard.grip:h.guard.off,Mathf.Clamp01(push)*.8f);
                if(left){pose.off=p;pose.offTurn=Quaternion.Slerp(h.ready.offTurn,FirstPersonPose.Turn(up,front),Mathf.Clamp01(Mathf.Abs(push)*1.3f));pose.grip=other;pose.turn=Quaternion.Slerp(h.ready.turn,h.guard.turn,Mathf.Clamp01(push)*.8f);}
                else{pose.grip=p;pose.turn=Quaternion.Slerp(h.ready.turn,FirstPersonPose.Turn(up,front),Mathf.Clamp01(Mathf.Abs(push)*1.3f));pose.off=other;pose.offTurn=Quaternion.Slerp(h.ready.offTurn,h.guard.offTurn,Mathf.Clamp01(push)*.8f);}
                break;
            }
            case Kind.Bash:
            {
                float push=Run(t,-.1f,-.8f,.4f,1,.9f,.4f,.05f);
                pose=FirstPersonPose.Mix(h.ready,h.guard,.8f);
                pose.grip+=new Vector3(0,.01f,.16f)*push;pose.off+=new Vector3(0,.01f,.16f)*push;
                break;
            }
            case Kind.Kick:
            {
                float k=Run(t,0,.6f,1,1,.9f,.5f,0);
                pose=FirstPersonPose.Mix(h.ready,h.guard,k*.55f);pose.grip+=new Vector3(.05f,-.02f,-.05f)*k;pose.off+=new Vector3(-.05f,.02f,-.05f)*k;
                break;
            }
        }
        return pose;
    }
    // The empty hand answers the armed one: out as the blow winds up, drawn back to the chest as it goes through.
    static FirstPersonPose Balance(FirstPersonPose p,float hand)
    {
        float k=Mathf.Clamp01(-hand);
        p.off=Vector3.Lerp(p.off,new Vector3(-.23f,-.235f,.40f),k*.9f);
        p.offTurn=Quaternion.Slerp(p.offTurn,FirstPersonPose.Turn(new Vector3(.45f,.85f,0),new Vector3(.15f,.35f,.92f)),k*.9f);
        return p;
    }
}
