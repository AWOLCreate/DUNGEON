using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase VIII+ item 149: the camp ready-up menu. It is the camp page of the F2 party panel: one row per member
// with the preset they chose and whether they are ready, the destination, the one thing that still blocks
// departure, a ready button, and for the host (or a lone player) the order to depart. Everything shown is the
// live party state; guests read it from the roster the host sends.
public sealed partial class DungeonParty
{
    public struct MusterRow
    {
        public string name,preset;
        public bool host,ready,you;
    }
    const string Gap="   /   ";
    static string PresetName(int p)=>p>0 && p<=(int)StartingPreset.Priest?((StartingPreset)p).ToString():"no preset";
    // One roster line per member: name / [host /] preset / ready|waiting.
    string Members()=>Clean(display)+Gap+"host"+Gap+PresetName((int)CharacterSkills.Preset)+Gap+(ready?"ready":"waiting")+"\n"+
        string.Join("\n",peers.Select(p=>(p.name??"Connecting")+Gap+PresetName(p.preset)+Gap+(p.ready?"ready":"waiting")));
    int[] rosterIds;
    int[] MemberIds()=>new[]{0}.Concat(peers.Select(p=>p.id)).ToArray();
    // "You" is found by player id, never by name: two players may both be called Delver.
    internal static List<MusterRow> ReadRoster(string text,int[] ids,int me)
    {
        var rows=new List<MusterRow>();
        var lines=(text??"").Split('\n');
        for(int n=0;n<lines.Length;n++)
        {
            var line=lines[n];
            var parts=line.Split(new[]{Gap},System.StringSplitOptions.None).Select(p=>p.Trim()).ToArray();
            if(parts.Length<2 || parts[0]=="")continue;
            rows.Add(new MusterRow{name=parts[0],host=parts.Skip(1).Contains("host"),ready=parts[^1]=="ready",
                preset=parts.Length>=3?parts[^2]=="host"?"":parts[^2]:"",you=ids!=null && n<ids.Length && ids[n]==me});
        }
        return rows;
    }
    public static List<MusterRow> MusterRows()
    {
        if(!live)return new();
        if(Host)return ReadRoster(live.Members(),live.MemberIds(),0);
        if(Guest)return ReadRoster(live.roster,live.rosterIds,live.own);
        return new(){new MusterRow{name=Clean(live.display),preset=PresetName((int)CharacterSkills.Preset),host=true,ready=true,you=true}};
    }
    // Why the party cannot leave camp yet, or "" when it can. Unlike CanDepart this posts no notice.
    public static string DepartBlock()
    {
        if(!live)return "";
        if(Guest)
        {
            var rows=MusterRows();
            var waiting=rows.Where(r=>!r.ready).Select(r=>r.you?"you":r.name).ToArray();
            return waiting.Length>0?"Waiting for "+string.Join(", ",waiting)+".":"All ready. The host gives the order to depart.";
        }
        if(!Host || live.peers.Count==0)return "";
        if(live.frozen)return "The party is still arriving.";
        var late=new List<string>();
        if(!live.ready)late.Add("you");
        late.AddRange(live.peers.Where(p=>!p.ready || p.acknowledged!=live.epoch).Select(p=>p.name??"a new arrival"));
        return late.Count>0?"Waiting for "+string.Join(", ",late)+".":"";
    }
    public static bool MusterOpen=>live && live.menu && live.scene==Camp;
    public static void OpenMuster(){if(live && live.local && !live.menu)live.Panel(true);}
    // Departure from the menu goes through the same door as the map table and the caravan.
    public static bool DepartFromMuster()
    {
        if(!live || Guest || live.scene!=Camp || DepartBlock()!="")return false;
        live.Panel(false);
        RunManager.Instance.GoToDungeon();
        return true;
    }
    GUIStyle musterCell,musterHead;
    void MusterPanel()
    {
        musterCell??=new GUIStyle(GUI.skin.label){richText=true,wordWrap=false};
        musterHead??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold};
        GUILayout.Label("CAMP MUSTER",musterHead);
        foreach(var r in MusterRows())
        {
            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label((r.you?"> ":"   ")+r.name+(r.host && (Host || Guest)?"  (host)":""),musterCell,GUILayout.Width(150));
            GUILayout.Label(r.preset,musterCell,GUILayout.Width(80));
            GUILayout.FlexibleSpace();
            GUILayout.Label(r.ready?"<color=#8fe08f>READY</color>":"<color=#e0b060>waiting</color>",musterCell,GUILayout.Width(64));
            GUILayout.EndHorizontal();
        }
        GUILayout.Label("Destination:  "+DestinationDefinition.Active.title);
        if(CharacterSkills.Preset==StartingPreset.None)GUILayout.Label("You have not chosen a preset. Visit the Muster Roll first.");
        string block=DepartBlock();
        if(Host || Guest)
        {
            if(GUILayout.Button(ready?"Withdraw readiness":"Ready up",GUILayout.Height(28))){ready=!ready;AudioCuePlayer.UI(ready?"Confirm":"PackClose");}
            GUILayout.Label(Guest?block:block==""?"Everyone is ready.":block);
        }
        if(!Guest)
        {
            GUI.enabled=block=="";
            if(GUILayout.Button("Depart for "+DestinationDefinition.Active.title,GUILayout.Height(30)) && !DepartFromMuster())AudioCuePlayer.UI("Denied");
            GUI.enabled=true;
            if(Host)GUILayout.Label("You can also depart from the map table or the caravan.");
        }
    }
}
