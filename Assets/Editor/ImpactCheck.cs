using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Audio pass 2: a landed weapon hit sounds like its weapon and the body it lands on.
//   -executeMethod ImpactCheck.Run     prints "IMPACT results N checks, M failures"
public static class ImpactCheck
{
    static int checks,fails;
    static void Ok(bool pass,string what){checks++;if(!pass)fails++;Debug.Log((pass?"IMPACT ok ":"IMPACT FAIL ")+what);}
    public static void Run()
    {
        var clips=Resources.LoadAll<AudioClip>("Resonance").Select(c=>c.name).ToArray();
        int Takes(string key)=>clips.Count(n=>n.StartsWith(key+"_") && int.TryParse(n.Substring(key.Length+1),out _));
        var sword=ScriptableObject.CreateInstance<ItemDefinition>();
        AttackDefinition A(string cue)=>new AttackDefinition{id="test",clip="Cut",swingCue=cue};
        var families=new[]{("AxeSwing","Chop"),("AxeHeavy","Chop"),("MaulSwing","Thud"),("MaulHeavy","Thud"),("SpearThrust","Pierce"),
            ("SpearLunge","Pierce"),("DaggerSlash","Pierce"),("GreatswordSwing","Slash"),("","Slash")};
        foreach(var (cue,want) in families)
        {
            var got=CombatController.Wound(A(cue),sword,false,false);
            Ok(got==want,$"a {(cue==""?"sword":cue)} hit plays {want} ({got})");
        }
        Ok(CombatController.Wound(A(""),sword,true,false)=="Heavy","a heavy sword blow plays Heavy");
        Ok(CombatController.Wound(A(""),sword,false,true)=="Fatal","a sword's killing blow plays Fatal");
        Ok(CombatController.Wound(A("MaulSwing"),sword,false,true)=="Thud","a maul's killing blow stays a thud (with Fatal under it)");
        Ok(CombatController.Wound(A("AxeSwing"),null,false,false)=="Punch","a fist punches whatever the move's name");
        foreach(var key in new[]{"Chop","Thud","Pierce","Slash","Heavy","Fatal","Punch"})Ok(Takes(key)>=3,$"{key} has three takes or more ({Takes(key)})");
        foreach(Tribe t in Enum.GetValues(typeof(Tribe)))
            if(CombatController.Hide(t) is var (hide,gain))Ok(Takes(hide)>=3 && gain>0 && gain<.5f,$"{t}'s hide sounds as {hide} under the wound ({Takes(hide)} takes, gain {gain})");
        // Mix levels: the per-take trims (Art/Sound/trim.py) name real takes and stay within their caps.
        var trims=Resources.Load<TextAsset>("Resonance/Trims");
        var rows=trims?trims.text.Split('\n').Select(l=>l.Trim().Split(' ')).Where(w=>w.Length==2).ToArray():new string[0][];
        var names=new System.Collections.Generic.HashSet<string>(clips);
        Ok(rows.Length>50,$"the trim table loads ({rows.Length} takes)");
        Ok(rows.All(w=>names.Contains(w[0])),"every trimmed take is a clip in the bank: "+string.Join(", ",rows.Where(w=>!names.Contains(w[0])).Select(w=>w[0]).Take(5)));
        Ok(rows.All(w=>float.TryParse(w[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var db) && db>=-6.01f && db<=3.01f && Mathf.Abs(db)>=.99f),"every trim is between 6 dB down and 3 dB up, and 1 dB or more");
        UnityEngine.Object.DestroyImmediate(sword);
        Debug.Log($"IMPACT results {checks} checks, {fails} failures");
        if(Application.isBatchMode)EditorApplication.Exit(fails>0?1:0);
    }
}
