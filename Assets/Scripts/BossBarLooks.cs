using System.Collections.Generic;
using UnityEngine;

// What makes the shared boss bar (BossBar.cs) one boss's own: his colours in each half of the fight, his likeness at the
// bar's left end, and the shape the bar takes as it grows out of him. A new boss needs one more entry here.
// The likeness is drawn, not photographed: flat shapes in reference units (a 1080-line screen), measured from the middle
// of the bar's left end, x right and y down. It stays sharp at every size and can be cut with the rest of the bar.
public sealed class BossLook
{
    public enum Tone { Ink, Dark, Mid, Light, Trim, Glow, Life, Gold }
    public sealed class Part{public Tone tone;public Vector2[] p;public Vector2 heart;public bool mass;public int from=1,until=2;public bool In(int stage)=>(stage>1?2:1)>=from && (stage>1?2:1)<=until;}
    // Health, the colour beside it, and what burns in him: before and after his turn.
    public Color[] life,trim,glow;
    public Color dark,mid,light,gold;
    public List<Part> parts=new();
    // Where the bar proper starts, and how it ends: king, a blade's point; colossus, an iron cap.
    public float from;
    public bool blade;
    // Its second likeness is a body of its own, and falls with him; the others only lose what burned on them.
    public bool whole;
    public Color Of(Tone t,int stage,Color hot)
    {
        int i=stage>1?1:0;
        return t switch{Tone.Ink=>BossBar.Black,Tone.Dark=>dark,Tone.Mid=>mid,Tone.Light=>light,Tone.Trim=>trim[i],Tone.Glow=>glow[i],Tone.Gold=>gold,_=>hot};
    }
    // mass: part of his outline, which gets the black edge.
    BossLook Add(Tone t,bool mass,params float[] xy)
    {
        var p=new Vector2[xy.Length/2];var c=Vector2.zero;
        for(int i=0;i<p.Length;i++){p[i]=new(xy[i*2],xy[i*2+1]);c+=p[i];}
        parts.Add(new Part{tone=t,p=p,heart=c/p.Length,mass=mass});return this;
    }
    // The same shape on his other side.
    BossLook Both(float middle,Tone t,bool mass,params float[] xy)
    {
        Add(t,mass,xy);
        var o=(float[])xy.Clone();for(int i=0;i<o.Length;i+=2)o[i]=2*middle-o[i];
        return Add(t,mass,o);
    }
    // The pair just added is his only from this half of the fight on.
    void Late(int stage){parts[^1].from=parts[^2].from=stage;}
    static Color[] Two(int a,int b)=>new[]{UiGuild.Hex(a),UiGuild.Hex(b)};

    // The Last Sovereign: the crowned helm over his pauldrons, and the bar is his sword, drawn out from its guard.
    static BossLook MakeKing()
    {
        const float m=-58;
        var k=new BossLook{life=Two(0xE0202F,0x2B7BFF),trim=Two(0xF4B52E,0x8FE3FF),glow=Two(0x8FDCFF,0xF2FDFF),gold=UiGuild.Hex(0xF4B52E),
            dark=UiGuild.Hex(0x152052),mid=UiGuild.Hex(0x2744A4),light=UiGuild.Hex(0x5C82EA),from=14,blade=true};
        // Pauldrons, breastplate, collar.
        k.Both(m,Tone.Mid,true,-120,19,-119,-4,-107,-18,-91,-22,-79,-13,-76,19);
        k.Add(Tone.Light,false,-32,-19,-25,-22,-9,-18,2,-6,-14,-11);
        k.Add(Tone.Dark,true,-88,19,-87,-4,-76,-10,-40,-10,-29,-4,-28,19);
        k.Both(m,Tone.Gold,false,-91,-22,-86,-18,-83,19,-88,19);
        // The helm: a faceplate closed to a point, eyes cut on the slant.
        k.Add(Tone.Mid,true,-81,-62,-35,-62,-36,-34,-41,-7,-75,-7,-80,-34);
        k.Add(Tone.Light,false,-58,-62,-35,-62,-36,-34,-58,-14);
        k.Both(m,Tone.Ink,false,-80,-55,-58,-45,-58,-35,-79,-43);
        k.Both(m,Tone.Glow,false,-77,-50.5f,-61,-43,-62,-38,-73,-43.5f);
        k.Both(m,Tone.Gold,false,-81,-60,-58,-50,-58,-45,-81,-55);
        k.Both(m,Tone.Gold,false,-81,-36,-58,-16,-58,-9,-80,-29);
        k.Add(Tone.Gold,false,-60,-48,-56,-48,-56.5f,-13,-59.5f,-13);
        // The crown.
        k.Both(m,Tone.Gold,true,-87,-68,-97,-102,-75,-68);
        k.Both(m,Tone.Gold,true,-79,-68,-75,-90,-67,-68);
        k.Add(Tone.Gold,true,-65,-68,-67,-90,-58,-121,-49,-90,-51,-68);
        k.Add(Tone.Gold,true,-85,-58,-88,-71,-28,-71,-31,-58);
        k.Add(Tone.Life,false,-58,-81,-51,-67,-58,-53,-65,-67);
        // The guard of the sword.
        k.Add(Tone.Gold,true,3,-19,11,-23,15,-10,15,10,9,23,2,19);
        return k;
    }
    // The Iron Colossus: the domed head between two stacks and two slabs of shoulder, and the bar is what burns in him,
    // poured out of the furnace in his chest.
    static BossLook MakeColossus()
    {
        const float m=-60;
        var c=new BossLook{life=Two(0xD9481C,0xFF6A12),trim=Two(0xB9AFA0,0xFFCC2E),glow=Two(0x6E6459,0xFFE27A),gold=UiGuild.Hex(0xA8622E),
            dark=UiGuild.Hex(0x1F1B1B),mid=UiGuild.Hex(0x443C3A),light=UiGuild.Hex(0x85776C),from=8};
        // The stacks burn once he has started again.
        c.Both(m,Tone.Life,true,-108,-98,-122,-116,-112,-114,-111,-132,-100,-118,-94,-124,-92,-104);c.Late(2);
        c.Both(m,Tone.Glow,false,-104,-98,-111,-110,-104,-109,-102,-119,-97,-110,-95,-103);c.Late(2);
        c.Both(m,Tone.Mid,true,-94,-42,-107,-95,-92,-101,-77,-50);
        c.Both(m,Tone.Light,true,-111,-94,-89,-104,-86,-96,-108,-86);
        c.Both(m,Tone.Mid,true,-125,19,-129,-12,-119,-34,-104,-42,-91,-36,-86,19);
        c.Both(m,Tone.Light,false,-126,-13,-117,-33,-104,-40,-92,-35,-99,-27,-106,-29,-110,-20,-117,-22,-120,-10);
        // The dome and its rim, the visor under it.
        c.Add(Tone.Dark,true,-82,-44,-38,-44,-41,-22,-79,-22);
        c.Add(Tone.Glow,false,-77,-38,-43,-38,-44,-30,-76,-30);
        c.Add(Tone.Mid,true,-84,-46,-82,-62,-74,-75,-60,-80,-46,-75,-38,-62,-36,-46);
        c.Add(Tone.Light,false,-58,-79,-47,-74,-39,-62,-37,-46,-54,-46,-54,-64);
        c.Add(Tone.Gold,true,-90,-49,-30,-49,-31,-41,-89,-41);
        // The furnace, open toward the bar: the bar is what burns in it.
        c.Add(Tone.Light,true,-90,-21,-30,-21,-30,20,-90,20);
        c.Add(Tone.Ink,false,-84,-15,-30,-15,-30,14,-84,14);
        c.Add(Tone.Life,false,-82,-12,-24,-12,2,-10,17,-10,17,10,2,10,-24,12,-82,12);
        foreach(float x in new[]{-73f,-62f,-51f,-40f})c.Add(Tone.Ink,false,x-1.8f,-15,x+1.8f,-15,x+1.8f,14,x-1.8f,14);
        return c;
    }
    // The Drowned Cathedral's. First the Walking Chapel: a crab under half a rose window, claws up. Then who was in it: the
    // Sea Bishop, a finned head in a drowned mitre. The bar is the water he keeps.
    static BossLook MakeBishop()
    {
        const float m=-60;
        var b=new BossLook{life=Two(0x12A594,0xF07A28),trim=Two(0xE2B04A,0x7FF0DC),glow=Two(0x8CFFE6,0x8CFFE6),gold=UiGuild.Hex(0xD9A23C),whole=true,
            dark=UiGuild.Hex(0x33130F),mid=UiGuild.Hex(0x8E3A22),light=UiGuild.Hex(0xC9683A),from=10};
        // The window on its back: a stone arch, and the panes in it.
        b.Add(Tone.Light,true,-92,-40,-92,-78,-82,-100,-60,-112,-38,-100,-28,-78,-28,-40);
        b.Add(Tone.Ink,false,-86,-40,-86,-76,-78,-94,-60,-104,-42,-94,-34,-76,-34,-40);
        for(int i=0;i<5;i++)
        {
            float a=(-165+i*30)*Mathf.Deg2Rad,e=(-165+(i+1)*30)*Mathf.Deg2Rad-.09f;

            b.Add(i%2==0?Tone.Life:Tone.Gold,false,m+Mathf.Cos(a)*9,-70+Mathf.Sin(a)*9,m+Mathf.Cos(a)*24,-70+Mathf.Sin(a)*29,m+Mathf.Cos(e)*24,-70+Mathf.Sin(e)*29,m+Mathf.Cos(e)*9,-70+Mathf.Sin(e)*9);
        }
        b.Add(Tone.Glow,false,-60,-76,-54,-70,-60,-64,-66,-70);
        // Legs, claws, shell.
        b.Both(m,Tone.Dark,true,-98,-6,-128,4,-134,20,-122,20,-118,11,-94,8);
        b.Both(m,Tone.Mid,true,-88,-22,-112,-34,-120,-28,-116,-16,-90,-6);
        b.Both(m,Tone.Mid,true,-114,-26,-130,-42,-128,-66,-117,-76,-119,-58,-112,-52,-106,-66,-100,-50,-104,-34);
        b.Both(m,Tone.Light,false,-126,-44,-125,-62,-119,-69,-121,-56,-115,-46,-117,-36);
        b.Add(Tone.Mid,true,-100,-12,-94,-32,-78,-44,-42,-44,-26,-32,-20,-12,-34,10,-60,19,-86,10);
        b.Add(Tone.Light,false,-92,-28,-78,-41,-42,-41,-28,-28,-44,-34,-76,-34);
        b.Add(Tone.Dark,false,-84,-6,-36,-6,-42,8,-60,14,-78,8);
        foreach(float x in new[]{-76f,-66f,-54f,-44f})b.Add(Tone.Light,false,x-4,-6,x+4,-6,x,4);
        b.Both(m,Tone.Glow,false,-83,-24,-73,-26,-71,-18,-79,-14);
        foreach(var p in b.parts)p.until=1;
        int second=b.parts.Count;
        // The Sea Bishop: fins, face, mitre, collar.
        b.Both(m,Tone.Life,true,-80,-44,-116,-66,-108,-48,-120,-38,-106,-30,-112,-14,-82,-22);
        b.Both(m,Tone.Light,false,-82,-40,-106,-58,-96,-42,-82,-34);
        b.Both(m,Tone.Mid,true,-60,19,-122,19,-116,-2,-84,-14,-60,-8);
        b.Add(Tone.Gold,true,-90,-10,-60,2,-30,-10,-32,2,-60,17,-88,2);
        b.Add(Tone.Light,true,-82,-56,-38,-56,-38,-30,-48,-8,-60,0,-72,-8,-82,-30);
        b.Add(Tone.Mid,false,-60,-56,-38,-56,-38,-30,-48,-8,-60,0);
        b.Both(m,Tone.Ink,false,-79,-42,-63,-36,-65,-27,-77,-31);
        b.Both(m,Tone.Glow,false,-76,-38.5f,-66,-34,-67,-30,-75,-33);
        b.Add(Tone.Ink,false,-69,-15,-51,-15,-54,-10,-66,-10);
        b.Add(Tone.Dark,true,-86,-54,-90,-88,-60,-128,-30,-88,-34,-54);
        b.Add(Tone.Gold,false,-82,-62,-85,-86,-60,-119,-60,-108,-77,-84,-75,-62);
        b.Add(Tone.Gold,false,-38,-62,-35,-86,-60,-119,-60,-108,-43,-84,-45,-62);
        b.Add(Tone.Gold,false,-63,-104,-57,-104,-57,-66,-63,-66);
        b.Add(Tone.Gold,false,-71,-90,-49,-90,-49,-84,-71,-84);
        b.Add(Tone.Gold,true,-88,-64,-32,-64,-34,-52,-86,-52);
        b.Add(Tone.Glow,false,-60,-63,-54,-58,-60,-53,-66,-58);
        for(int i=second;i<b.parts.Count;i++)b.parts[i].from=2;
        return b;
    }
    static BossLook king,colossus,bishop;
    public static BossLook Bishop=>bishop??=MakeBishop();
    public static BossLook King=>king??=MakeKing();
    public static BossLook Colossus=>colossus??=MakeColossus();
}
