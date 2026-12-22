using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase VIII+ items 144/148: one boss banner for every player, and the Unbound light on a guest's copy of the King.
// The host owns the King. A guest has only a posed copy, so everything the banner needs rides in that copy's state
// string (KistaSovereign.Wire): phase, stage, armoured, posture broken, the line of advice.
public struct BossView
{
    public bool shown,armored,broken;
    public string title,hint,phase;
    public float health,posture;
    public int stage;
}

public sealed partial class KistaSovereign
{
    // Section 22: names only, no combat instructions (no "strike now", "unblockable", "guard").
    public string Notice=>Awakening?"THE KING AWAKENS"
        :Act!=null && !string.IsNullOrEmpty(Act.title) && (Attack==null || Age<Attack.startup+Attack.active)?Act.title.ToUpperInvariant():"";
    public string Wire=>Phase+";"+Stage+";"+(Armored?1:0)+";"+(posture.Broken?1:0)+";"+Notice;
    public BossView View=>new BossView{shown=target && !target.IsDead && !Life.IsDead && Phase!="Throne",title=data.title,hint=Notice,phase=Phase,
        health=Life.HealthPercent,posture=posture.maximum>0?posture.Value/posture.maximum:0,stage=Stage,armored=Armored,broken=posture.Broken};
}

public sealed partial class KistaWorld
{
    public BossView Boss=>DungeonParty.Guest?DungeonParty.GuestBoss():King?King.View:default;
    // The bar itself is drawn by BossBar, for whoever stands in the hall.
    public bool BannerShown=>BossBar.Showing;
}

public sealed partial class DungeonParty
{
    Copy KingCopy()=>objects.Values.FirstOrDefault(o=>o.obj && o.state!=null && o.state.monster=="@king");
    public static bool GuestGlow=>live && live.KingCopy()?.glow;
    public static BossView GuestBoss()
    {
        if(!live || !Guest)return default;
        var x=live.KingCopy();
        if(x==null)return default;
        var e=x.state;var f=(e.state??"").Split(new[]{';'},5);
        if(f.Length<5)return default;
        return new BossView{shown=e.hp>0 && f[0]!="Throne",title=live.creatures.TryGetValue("@king",out var d) && d?d.title:"",phase=f[0],
            stage=f[1]=="2"?2:1,armored=f[2]=="1",broken=f[3]=="1",hint=f[4],
            health=e.max>0?e.hp/(float)e.max:0,posture=e.limit>0?e.posture/e.limit:0};
    }
    void DressKing(Copy x)
    {
        if(x.motion==null)return;
        var f=(x.state.state??"").Split(new[]{';'},5);
        var light=SovereignLight.On(x.obj);
        light.Eyes=x.state.hp>0 && f[0]!="Throne"?1:0;
        bool lit=f.Length>1 && f[1]=="2" && x.state.hp>0 && f[0]!="Kneel";
        if(lit && !x.glow)x.glow=light.Ignite(true);
        if(!lit && x.glow){light.Restore();x.glow=null;}
    }
}
