using UnityEngine;

// What a creature is heard doing. Every kind has sounds of its own, and so has every blow it throws: one while it winds up
// ("HoundBite") and one as it lets go ("HoundBiteHit"), so a blow that was stopped is never heard landing. They are made by
// Art/Sound/Beasts, and found by name: without one, what the creature borrowed before is played. Nothing here decides anything in a fight.
public sealed partial class MonsterBrain
{
    // A variant's own calls ("AlphaHound"), when it has them (CreatureVariants).
    [System.NonSerialized] public string calls="";
    string Tongue=>kinName??=data.tribe.ToString();
    string kinName;AudioClip warningClip;
    bool Owns(string what)=>AudioCuePlayer.Has(Tongue+what);
    // A variant whose own body strikes at other times than its kin's has sounds of its own for those blows ("AncientBruteSmash").
    string Apart(string what)=>calls.Length>0 && AudioCuePlayer.Has(calls+what)?calls+what:null;
    // A boss's blows carry its name already ("ColossusHammer").
    string Struck(string id)=>Apart(id+"Hit") ?? (Owns(id+"Hit")?Tongue+id+"Hit":id.StartsWith(Tongue) && AudioCuePlayer.Has(id+"Hit")?id+"Hit":null);
    AudioSource Call(string cue,float gain,int rank)
    {
        bool own=calls.Length>0 && AudioCuePlayer.Has(calls+cue);
        var said=AudioCuePlayer.Play((own?calls:data.Voice)+cue,Eye,Bus.Voices,gain,false,rank);
        if(said && !own && voicePitch!=1)said.pitch*=voicePitch;
        return said;
    }
    // from: how far into the wind-up it already is, for a blow that grows out of another. Below nothing: so long until it begins, when
    // the way over from the last blow is longer than the wind-up; its sound waits as long, or it would be over before the blow comes.
    AudioSource SoundWindUp(MonsterStrike s,float from=0)
    {
        AudioSource a;string apart=Apart(s.id);
        if(apart!=null || Owns(s.id))
        {
            a=AudioCuePlayer.Play(apart ?? Tongue+s.id,Eye,Bus.Attacks,.64f,false,25);
            if(a && from>.02f && a.clip)a.time=Mathf.Min(from,a.clip.length-.05f);
            // A bigger one of its kind sounds it, but not so slow that the warning is late.
            if(a && apart==null && voicePitch!=1)a.pitch*=Mathf.Lerp(1,voicePitch,.5f);
        }
        else
        {
            a=AudioCuePlayer.Play(s.id,Eye,Bus.Attacks,.64f,false,25,s.cue);
            // The Cathedral's blows are one sound from the first breath to the landing, timed to the blow.
            if(a && from>.02f && a.clip && a.clip.length>s.startup)a.time=Mathf.Min(from,a.clip.length-.05f);
        }
        if(a && from<-.02f){a.Stop();a.PlayDelayed(-from);}
        warningClip=a?a.clip:null;
        return a;
    }
    // The blow is let go. False: it has no sound of its own.
    bool LetGo(MonsterStrike s)
    {
        var cue=Struck(s.id);if(cue==null)return false;
        var at=!string.IsNullOrEmpty(s.socket) && motion!=null?motion.Joint(s.socket):null;
        // From a little above the floor: what the ear cannot see is muffled, and the lip of a stone is not a wall.
        var p=at?at.position:Eye;p.y=Mathf.Max(p.y,Pos.y+.45f);
        var a=AudioCuePlayer.Play(cue,p,Bus.Attacks,.64f,false,24);
        if(a && Apart(s.id+"Hit")==null && voicePitch!=1)a.pitch*=Mathf.Lerp(1,voicePitch,.5f);
        return true;
    }
    // A hop, a feint, a threat.
    void Capering(MonsterAntic a)
    {
        if(Owns(a.id)){var said=AudioCuePlayer.Play(Tongue+a.id,Eye,Bus.Voices,.5f,false,74);if(said && voicePitch!=1)said.pitch*=Mathf.Lerp(1,voicePitch,.5f);nextVoice=Time.time+6;}
        else if(Owns("Dodge"))AudioCuePlayer.Play(Tongue+"Dodge",Pos+Vector3.up*(data.aloft+.45f),Bus.Footfalls,.45f,false,120);
        else if(a.seconds>1)Voice("Alert",.3f);
    }
    // What flies has no footfall: it is heard at the top of every beat of its wings.
    float wingWas,wingTrend,nextWing;
    void Wings()
    {
        if(data.aloft<=0 || Life.IsDead || !Owns("Step"))return;
        var tip=motion.Joint("WingTipL");if(!tip)return;
        float h=tip.position.y-Pos.y,dy=h-wingWas;
        if(wingTrend>0 && dy<=0 && Time.time>nextWing){AudioCuePlayer.Play(Tongue+"Step",Eye,Bus.Footfalls,.26f,false,170);nextWing=Time.time+.11f;}
        wingWas=h;if(dy!=0)wingTrend=dy;
    }
}
