using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The two ways of fighting with the fists (CombatMoveset.both and .one; CombatController.RefreshGear picks):
//  - MovesFistBoth, MovesClawsBoth: the cestus and the claws while the left hand is free. Left and right blows in turn, each landing
//    with the weapon on its own fist. The bare fists and the gauntlet have had such a set all along (Boxing).
//  - MovesFist, MovesClaws, BoxingRight: while the left hand holds something of its own. Right-hand blows only, the ones for a
//    direction, a step or a crouch included.
// A string of blows of one set takes as long, costs as much and hurts as much, blow for blow, as the other's.
// Run: GripArmsBuild.FistStyles (batch), after BuildFive if that is ever run again.
public static partial class GripArmsBuild
{
    public static void FistStyles()
    {
        var boxing=Load("Boxing");
        Pair("MovesFist","fist.",new[]{new S("PairJab","Jab",.42f,.95f,6.5f,.31f,.56f),new S("PairCross","Cross",.46f,1.05f,7.5f,.31f,.56f),
            new S("PairBody","BodyShot",.54f,1.15f,8.5f,.33f,.57f),new S("PairOverhand","Overhand",.58f,1.2f,9.5f,.34f,.58f)});
        Pair("MovesClaws","claws.",new[]{new S("PairRakeL","Hook",.42f,1,6,.31f,.56f),new S("PairRakeR","RightHook",.43f,1.03f,6,.31f,.56f),
            new S("PairSlipL","SlipHookL",.45f,1.08f,6.3f,.32f,.56f),new S("PairGouge","Uppercut",.51f,1.22f,7,.33f,.57f)});
        var right=Asset<CombatMoveset>(Dir+"BoxingRight.asset");
        EditorUtility.CopySerialized(boxing,right);right.name="BoxingRight";right.one=right.both=null;
        var hook=Copy(boxing.moves.First(a=>a.clip=="RightHook"));var led=boxing.combo.First(a=>a.clip=="Hook");
        hook.id="dungeon.RightHookString";hook.context=led.context;hook.direction=AttackDirection.None;hook.duration=led.duration;hook.damageScale=led.damageScale;hook.stamina=led.stamina;hook.morphs=null;
        hook.buffer=led.buffer;hook.chain=led.chain;hook.active=led.active;
        right.combo=new[]{Copy(boxing.combo.First(a=>a.clip=="Cross")),hook,Copy(boxing.combo.First(a=>a.clip=="Uppercut"))};
        foreach(var a in right.combo)a.morphs=null;right.heavy.morphs=null;
        RightOnly(right);boxing.one=right;EditorUtility.SetDirty(boxing);Sound(right);
        AssetDatabase.SaveAssets();
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    static void Pair(string name,string prefix,S[] combo)
    {
        var one=Load(name);var both=Asset<CombatMoveset>(Dir+name+"Both.asset");
        // Made from the set as it was before its left-hand blows were taken out: run twice, the pair already has them.
        if(both.moves==null || both.moves.Length==0)EditorUtility.CopySerialized(one,both);
        both.name=name+"Both";both.one=both.both=null;
        // As much of everything, a blow, as the set for the right hand.
        float D(Func<AttackDefinition,float> of)=>one.combo.Average(of);
        float duration=D(a=>a.duration)/combo.Average(s=>s.duration),damage=D(a=>a.damageScale)/combo.Average(s=>s.damage),cost=D(a=>a.stamina)/combo.Average(s=>s.stamina);
        both.combo=combo.Select(s=>
        {
            var a=Strike(one.combo[0],prefix,s,false);a.duration*=duration;a.damageScale*=damage;a.stamina*=cost;a.morphs=null;
            a.source=LeftClips.Contains(s.clip)?StrikeSource.LeftHand:StrikeSource.Equipped;return a;
        }).ToArray();
        both.heavy=Copy(one.heavy);both.heavy.id=prefix+"PairHaymaker";both.heavy.clip="Haymaker";
        Sound(both);
        RightOnly(one);one.one=null;one.both=both;Sound(one);
    }
    static readonly HashSet<string> LeftClips=new(){"Jab","Hook","BodyShot","RisingPower","RetreatJab","StepHookL","SlipHookL"};
    // The same blow for the same moment, thrown by the right hand.
    static readonly Dictionary<string,string> Rights=new()
        {["Hook"]="BackCross",["BodyShot"]="StepInUppercut",["RisingPower"]="RisingUppercut",["RetreatJab"]="BackCross",["StepHookL"]="RightHook",["SlipHookL"]="SlipHookR"};
    static void RightOnly(CombatMoveset m)
    {
        var renamed=new Dictionary<string,string>();
        var blow=m.combo[0].source;
        foreach(var a in m.moves)
        {
            if(a==null || a.source!=StrikeSource.LeftHand)continue;
            string id=a.id+"Right";renamed[a.id]=id;a.id=id;a.clip=Rights[a.clip];a.source=blow;
        }
        foreach(var a in All(m))if(a.morphs!=null)a.morphs=a.morphs.Select(x=>renamed.TryGetValue(x,out var n)?n:x).ToArray();
    }
    static void Sound(CombatMoveset m)
    {
        m.Normalize();EditorUtility.SetDirty(m);
        var bad=All(m).Where(a=>!a.Valid).Select(a=>a.id+"("+a.clip+")").ToArray();
        var twice=All(m).GroupBy(a=>a.id).Where(g=>g.Count()>1).Select(g=>g.Key).ToArray();
        if(!m.Valid || bad.Length>0 || twice.Length>0)throw new Exception($"Moveset {m.name} is not valid: {string.Join(", ",bad)} {string.Join(", ",twice)}");
        Debug.Log($"GRIPARMS moveset {m.name}: {string.Join(" ",m.combo.Select(a=>$"{a.clip}@{a.duration:0.00}x{a.damageScale:0.00} {a.source}"))}, heavy {m.heavy.clip}, {All(m).Count()} strikes, left {All(m).Count(a=>a.source==StrikeSource.LeftHand)}");
    }
}
