using UnityEngine;

// What a caption says for a sound (Settings > Accessibility > Captions). Creature voices play on the Voices bus and their
// attacks on the Attacks bus, under Monsters, so a filter on the Monsters bus itself captioned none of them; and every
// door, lever and trap read "A sound". Returns null for a sound that gets no caption (the player's own swings and steps).
public static class SoundCaptions
{
    static readonly (string key,string text)[] Named=
    {
        ("FurnaceWarning","The furnace builds"),("DeepcrawlerWarn","Something stirs overhead"),("ColossusSnap","The hammer's shutters snap open"),("ColossusKnock","A knock from inside the furnace"),("ColossusChain","A chain jumps"),("ColossusScrape","Iron grinds on stone"),
        ("SentinelWake","A sentinel wakes"),("MimicReveal","A chest bares its teeth"),("MimicCreak","A chest creaks"),
        ("Warning","Warning"),("Collapse","Rock giving way"),("Quake","The ground shakes"),("Growl","A growl"),("Roar","A roar"),
        ("Screech","A screech"),("Burrow","Digging in the rock"),("Alarm","An alarm"),
        ("Arise","The Sovereign rises"),("Funeral","A funeral bell"),("Toll","A bell tolls"),("Decree","An unblockable decree"),
        ("SovereignLeap","The Sovereign leaps"),("Brace","The Sovereign braces"),("Sweep","A sweeping blow"),("Break","The ground breaks"),
        ("Primed","Something primes"),("Trap","A trap springs"),("Portcullis","A gate grinds"),("Door","A door"),("Lever","A lever"),
        ("LiftWinch","A winch turns"),("EngineStart","An engine starts"),("Groan","Timbers groan"),("Draft","A draught"),
        ("Heavy","Something heavy"),("Smash","A crash"),("Scrape","Steel scrapes"),
    };
    static readonly string[] Creature={"A scavenger","A hound","A brute","A crystalback","A burrower","A sentinel","A deepcrawler","A mimic","The Colossus"};
    public static string Describe(string key,Bus bus)
    {
        if(string.IsNullOrEmpty(key))return null;
        foreach(var (k,t) in Named)if(key.Contains(k))return t;
        // A creature's own voice: <Tribe>Alert, Idle, Hurt, Death or Stun.
        var tribes=System.Enum.GetNames(typeof(Tribe));
        for(int i=0;i<tribes.Length;i++)
            if(key.StartsWith(tribes[i]))
            {
                string rest=key.Substring(tribes[i].Length);
                string verb=rest switch{"Alert"=>i==1?"bays":"calls out","Idle"=>"nearby","Hurt"=>"is hurt","Death"=>"falls","Stun"=>"reels","Step"=>null,_=>"makes a sound"};
                return verb==null?null:$"{Creature[i]} {verb}";
            }
        if(bus==Bus.Attacks)return "Attack: "+Spaced(key);
        if(bus==Bus.Voices || bus==Bus.Monsters)return "A creature";
        if(bus==Bus.Environment)return key=="Climb"?null:"A sound";
        return null;
    }
    static string Spaced(string key)
    {
        var sb=new System.Text.StringBuilder();
        foreach(char c in key){if(c=='_' || char.IsDigit(c))break;if(char.IsUpper(c) && sb.Length>0)sb.Append(' ');sb.Append(char.ToLower(c));}
        return sb.ToString();
    }
}
