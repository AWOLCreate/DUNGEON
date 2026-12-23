using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 2026-12-23, the person: the wrists are to be in natural positions through every first-person animation. How far each wrist is bent, and
// which way, on every frame of everything a hand does while it is in the picture; and a picture of the worst moment of each.
//   sp.ps1 -Method FirstPersonSheet.Wrists -Extra '-shard','0/3','-tag','w1'     (-kits, -only, -states as FirstPersonSheet.Run)
//     -all    pictures of every movement's worst moment, not only of those past what a wrist does easily
// A wrist folds toward the palm and back a long way, but tips sideways only a little: further to the little finger's side than the thumb's.
// "Strain" is the bend against those four, 1 at the limit of what is easy. Prints WRISTS lines, worst first, and Logs/FirstPerson/<tag>_wrists_<n>.png.
public static partial class FirstPersonSheet
{
    static bool wrists;static string doing="",holding="";
    sealed class Seen{public float strain,flex,side,twist,progress;public int frames,past;public Texture2D shot;public string what,kit;public int hand;}
    static readonly Dictionary<string,Seen> seen=new();
    public static void Wrists()=>Begin("wrists");
    static void See()
    {
        var vm=Vm;if(!vm || vm.Arms==null || !vm.isActiveAndEnabled || !vm.Arms.Skin.enabled || holding=="" || doing=="")return;
        var at=c.Attack;string what=doing+(at!=null?" "+at.clip:"");
        for(int h=0;h<2;h++)
        {
            var a=vm.Arms.Of(h);var v=own.WorldToViewportPoint(vm.Arms.Bones[a.hand].position);
            if(v.z<=0 || v.x<0 || v.x>1 || v.y<0 || v.y>1)continue;
            float twist=a.rolled,s=FirstPersonArms.Strain(a,a.wristAt-a.elbowAt,a.handTurn,out var flex,out var side);string key=holding+"|"+(at!=null?at.clip+(c.HeldTwoHanded?"2":""):doing)+"|"+h;
            if(!seen.TryGetValue(key,out var w))seen[key]=w=new Seen{what=what,kit=holding,hand=h};
            w.frames++;if(s>1)w.past++;
            if(s<=w.strain)continue;
            bool picture=(s>1 || Flag("-all")) && (w.shot==null || s>w.strain*1.03f);
            (w.strain,w.flex,w.side,w.twist,w.progress,w.what)=(s,flex,side,twist,at!=null?c.Progress:0,what);
            if(!picture)continue;
            var keep=own.targetTexture;own.targetTexture=full;own.Render();own.targetTexture=keep;
            Graphics.Blit(full,small);Graphics.Blit(small,cell);if(w.shot)UnityEngine.Object.Destroy(w.shot);w.shot=Read(cell);
        }
    }
    static IEnumerable<object> Wrists(string[] kits)
    {
        // Each way of fighting once: the first weapon that has it, in each grip it allows.
        var done=new HashSet<string>();var shard=Arg("-shard","0/1").Split('/').Select(int.Parse).ToArray();int turn=0;
        var states=Arg("-states","idle,guard,parry,light,light2,light3,light4,heavy,charge,air,special,dodge,hurt,draw,sheathe,sprint,walk,crouch,acts,casts").Split(',');
        bool some=Arg("-kits")!=null || Arg("-only")!=null;wrists=true;
        foreach(var kit in kits)
        {
            holding=doing="";
            foreach(var _ in Kit(kit.Split('+',StringSplitOptions.RemoveEmptyEntries)))yield return null;
            for(int grip=0;grip<2;grip++)
            {
                if(grip==1)
                {
                    var e=bag.items.FirstOrDefault(i=>i.equipped && i.definition && i.definition.slot!=GearSlot.OffHand && i.definition.category==ItemKind.Weapon);
                    if(e==null || kit.Contains('+') || Grips.Rule(e.definition)!=HandRule.Versatile)break;
                    bool was=c.HeldTwoHanded;e.twoHands=!was;e.gripSet=true;bag.GripCommit();foreach(var _ in Wait(1.2f))yield return null;foreach(var _ in Free())yield return null;
                    if(c.HeldTwoHanded==was)break;
                }
                string way=(c.Style?c.Style.name:"-")+"/"+Vm.Held.name+"/"+c.HeldTwoHanded+(kit.Contains('+')?kit:"");
                if(!some && !done.Add(way))continue;
                if(turn++%shard[1]!=shard[0])continue;
                holding=(kit==""?"BareHands":kit.Replace("Armory","").Replace("Conduit",""))+(c.HeldTwoHanded?" 2H":"")+" ["+Vm.Held.name+"]";
                var arts=WeaponArts.Of(c);bool bow=arts && arts.HoldsBow;
                foreach(var state in bow?states.Select(s=>s=="light"?"draw":s=="heavy"?"aim":s).Where(s=>s is not ("guard" or "parry" or "light2" or "light3" or "light4" or "charge" or "air" or "special")).Distinct().ToArray():states)
                {
                    if((state is "acts" or "casts") && turn>shard[1]*2 && !some)continue;       // the hands do these alike with any weapon
                    doing=state;foreach(var _ in State(holding,state,bow?arts:null))yield return null;
                    doing="after "+state;Home();foreach(var _ in Free())yield return null;foreach(var _ in Wait(.3f))yield return null;
                }
                doing="";
            }
        }
        wrists=false;var all=seen.Values.OrderByDescending(w=>w.strain).ToArray();
        foreach(var w in all)if(w.strain>.8f || Flag("-all"))Debug.Log(string.Format(CultureInfo.InvariantCulture,"WRISTS {0} {1:0.00} {2} {3} {4} {5:0.00}: {6:0} {7}, {8:0} to the {9}, forearm rolled {10:0}; past it in {11} of {12} frames",w.strain>1?"PAST":"near",
            w.strain,w.kit,w.hand==0?"left":"right",w.what,w.progress,Mathf.Abs(w.flex),w.flex>0?"to the palm":"back",Mathf.Abs(w.side),w.side>0?"thumb":"little finger",w.twist,w.past,w.frames));
        var pictures=all.Where(w=>w.shot).ToArray();
        for(int page=0;page*28<pictures.Length && page<6;page++)
        {
            var cells=pictures.Skip(page*28).Take(28).ToArray();int rows=(cells.Length+3)/4;var sheet=new Texture2D(Cw*4,Ch*rows,TextureFormat.RGB24,false);sheet.SetPixels32(new Color32[sheet.width*sheet.height]);
            for(int i=0;i<cells.Length;i++)
            {
                var w=cells[i];Label(w.shot,string.Format(CultureInfo.InvariantCulture,"{0:0.0} {1} {2} {3} {4:0.00}",w.strain,w.hand==0?"L":"R",w.kit.Split('[')[0].Trim(),w.what.Split(' ')[^1],w.progress));
                sheet.SetPixels32(i%4*Cw,(rows-1-i/4)*Ch,Cw,Ch,w.shot.GetPixels32());
            }
            string file=$"{Out}{tag}_wrists_{page+1}.png";File.WriteAllBytes(file,sheet.EncodeToPNG());Debug.Log("WRISTS page "+file);
        }
        foreach(var g in all.GroupBy(w=>w.kit+(w.hand==0?" left":" right")))Debug.Log(string.Format(CultureInfo.InvariantCulture,"WRISTS kit {0}: past in {1} of {2} movements, worst {3:0.00} in {4}, mean of the worsts {5:0.00}",g.Key,g.Count(w=>w.strain>1.05f),g.Count(),g.First().strain,g.First().what,g.Average(w=>w.strain)));
        Debug.Log($"WRISTS results {all.Length} movements of a hand, {all.Count(w=>w.strain>1)} past what is easy");
    }
}
