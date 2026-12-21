using System.Collections.Generic;
using System.Diagnostics;

// Super-prompt section 15: every cast attempt has a number, and the first reason it failed or ended is kept with it.
// Development builds and the editor only: in a release build every call here compiles to nothing, and nothing of it is
// ever drawn for the player. Set CastTrace.Verbose to write each attempt to the log as it closes.
public static class CastTrace
{
    public sealed class Entry
    {
        public int id,slot,frame;
        public string ability,source,reason;
        public float opened,closed;
        public CastStage furthest;
        public CastEnd end;
        public readonly List<(CastStage stage,int frame,float time)> steps=new();
        public override string ToString()
        {
            var s=new System.Text.StringBuilder();
            s.Append($"cast#{id} {ability} slot {slot} via {source} frame {frame} t={opened:F3}:");
            foreach(var (stage,f,t) in steps)s.Append($" {stage}@{f}(+{t-opened:F3})");
            s.Append($" -> {end}{(string.IsNullOrEmpty(reason)?"":" ("+reason+")")}");
            return s.ToString();
        }
    }
    public static bool Verbose;
    const int Keep=128;
    static readonly List<Entry> log=new();
    static int next;
    public static IReadOnlyList<Entry> Recent=>log;
    public static Entry Last=>log.Count>0?log[log.Count-1]:null;
    public static Entry Find(int id){for(int i=log.Count-1;i>=0;i--)if(log[i].id==id)return log[i];return null;}

    [Conditional("UNITY_EDITOR"),Conditional("DEVELOPMENT_BUILD")]
    public static void Open(ref int id,AbilityDefinition a,int slot,string source)
    {
        id=++next;
        if(log.Count>=Keep)log.RemoveAt(0);
        var e=new Entry{id=id,slot=slot,frame=UnityEngine.Time.frameCount,ability=a!=null?a.id:"(empty)",source=source,opened=UnityEngine.Time.time,furthest=CastStage.Requested};
        e.steps.Add((CastStage.Requested,e.frame,e.opened));
        log.Add(e);
    }
    [Conditional("UNITY_EDITOR"),Conditional("DEVELOPMENT_BUILD")]
    public static void Step(int id,CastStage stage)
    {
        var e=Find(id);
        if(e==null || e.end!=CastEnd.None)return;
        e.steps.Add((stage,UnityEngine.Time.frameCount,UnityEngine.Time.time));
        if(stage>e.furthest)e.furthest=stage;
    }
    // The first close wins: the first reason an attempt failed or ended is the one that is kept.
    [Conditional("UNITY_EDITOR"),Conditional("DEVELOPMENT_BUILD")]
    public static void Close(int id,CastEnd end,string reason)
    {
        var e=Find(id);
        if(e==null || e.end!=CastEnd.None)return;
        e.end=end;e.reason=reason;e.closed=UnityEngine.Time.time;
        e.steps.Add((CastStage.Terminal,UnityEngine.Time.frameCount,e.closed));
        if(Verbose)UnityEngine.Debug.Log("CASTTRACE "+e);
    }
    [Conditional("UNITY_EDITOR"),Conditional("DEVELOPMENT_BUILD")]
    public static void Clear(){log.Clear();}
}
