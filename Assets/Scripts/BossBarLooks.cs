using System.Collections.Generic;
using UnityEngine;

// What makes the shared boss bar (BossBar.cs) one boss's own: his colours in each half of the fight, his likeness at the
// bar's left end, and the shape the bar takes as it grows out of him. A new boss needs one more entry here.
// The likeness is drawn, not photographed: flat shapes in reference units (a 1080-line screen), measured from the middle
// of the bar's left end, x right and y down. It stays sharp at every size and can be cut with the rest of the bar.
public sealed class BossLook
{
    public enum Tone { Ink, Dark, Mid, Light, Trim, Glow, Life, Gold }
    public sealed class Part{public Tone tone;public Vector2[] p;public Vector2 heart;public bool mass;public int from=1;}
    // Health, the colour beside it, and what burns in him: before and after his turn.
    public Color[] life,trim,glow;
    public Color dark,mid,light,gold;
    public List<Part> parts=new();
    // Where the bar proper starts, and how it ends: king, a blade's point; colossus, an iron cap.
    public float from;
    public bool blade;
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
    static BossLook king,colossus;
    public static BossLook King=>king??=MakeKing();
    public static BossLook Colossus=>colossus??=MakeColossus();
}
