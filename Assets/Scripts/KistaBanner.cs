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
    public string Notice=>Awakening?"THE KING AWAKENS    /    He cannot be harmed until he rises"
        :Phase=="Decree"?"ROYAL DECREE    /    Hold    /    the reverse strike is coming"
        :Opening?"OPENING    /    Strike now"
        :Phase=="Reprisal"?"ROYAL REPRISAL    /    Heavy, running or leaping blows are answered    /    Strike light"
        :Attack!=null && Age<Attack.startup+Attack.active?Hint(Attack):"";
    public string Wire=>Phase+";"+Stage+";"+(Armored?1:0)+";"+(posture.Broken?1:0)+";"+Notice;
    public BossView View=>new BossView{shown=target && !target.IsDead && !Life.IsDead && Phase!="Throne",title=data.title,hint=Notice,phase=Phase,
        health=Life.HealthPercent,posture=posture.maximum>0?posture.Value/posture.maximum:0,stage=Stage,armored=Armored,broken=posture.Broken};

    // The same light, on a copy that has no KistaSovereign.
    public static GameObject KindleCopy(Transform king,MonsterMotion motion,List<GameObject> into)
    {
        var aura=new GameObject("Unbound aura");aura.transform.SetParent(king,false);
        var source=Resources.Load<Material>("ExpeditionUnlit");
        var azure=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        azure.color=new Color(.35f,.75f,1)*2.4f;
        foreach(var spot in Seams)
        {
            GameObject seam=null;
            if(spot.Bone(motion))
            {
                seam=GameObject.CreatePrimitive(PrimitiveType.Cube);
                DestroyImmediate(seam.GetComponent<Collider>());
                seam.name="Seam "+spot.joint;seam.transform.SetParent(aura.transform,false);
                seam.transform.localScale=spot.size;
                var r=seam.GetComponent<Renderer>();r.sharedMaterial=azure;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            into.Add(seam);
        }
        var heart=new GameObject("Unbound heart").AddComponent<Light>();
        heart.transform.SetParent(aura.transform,false);
        heart.type=LightType.Point;heart.color=new(.35f,.7f,1);heart.range=6;heart.intensity=3;heart.shadows=LightShadows.None;
        return aura;
    }
    public static void PlaceCopy(Transform king,MonsterMotion motion,List<GameObject> list,GameObject aura)
    {
        for(int i=0;i<list.Count && i<Seams.Length;i++)
        {
            var s=Seams[i];var b=s.Bone(motion);
            if(!b || !list[i])continue;
            var face=king.TransformDirection(s.outward).normalized;
            var flat=Vector3.ProjectOnPlane(face,b.up);
            list[i].transform.SetPositionAndRotation(s.Where(motion,king),Quaternion.LookRotation(flat.sqrMagnitude>.001f?flat:face,b.up));
        }
        var heart=aura?aura.GetComponentInChildren<Light>():null;
        if(heart)
        {
            heart.transform.position=Vector3.Lerp(motion.Point("Root"),motion.Point("Mask"),.6f)+king.forward*.2f;
            heart.intensity=2.6f+Mathf.PingPong(Time.time*1.5f,1.2f);
        }
    }
}

public sealed partial class KistaWorld
{
    public BossView Boss=>DungeonParty.Guest?DungeonParty.GuestBoss():King?King.View:default;
    public bool BannerShown {get;private set;}
    void Banner()
    {
        var v=Boss;
        BannerShown=v.shown;
        if(!v.shown)return;
        float width=Mathf.Min(Screen.width*.6f,540),x=(Screen.width-width)/2,y=Screen.height-118;
        var old=GUI.color;
        GUI.Box(new(x,y,width,42),v.title);
        // Phase marks: one lit for the armoured king, both once he is unbound.
        for(int i=0;i<2;i++)
        {
            GUI.color=i<v.stage?(v.stage==2?new Color(.4f,.78f,1):new Color(.91f,.73f,.43f)):new Color(.25f,.25f,.28f);
            GUI.DrawTexture(new(x+8+i*14,y+7,9,9),Texture2D.whiteTexture);
        }
        GUI.color=v.stage==2?new Color(.6f,.86f,1):new Color(.8f,.76f,.68f);
        GUI.Label(new(x+40,y+1,150,20),v.stage==2?"II   UNBOUND":"I   ENTHRONED");
        if(v.armored){GUI.color=new(.8f,.84f,.92f);GUI.Label(new(x+width-80,y+2,80,20),"ARMORED");}
        GUI.color=new(.83f,.16f,.12f);GUI.DrawTexture(new(x+5,y+23,(width-10)*Mathf.Clamp01(v.health),6),Texture2D.whiteTexture);
        GUI.color=new Color(.12f,.08f,.05f);GUI.DrawTexture(new(x+5,y+32,width-10,5),Texture2D.whiteTexture);
        GUI.color=v.broken?Color.white:v.posture>=.8f?new(1,.43f,.08f):new(1,.78f,.25f);
        GUI.DrawTexture(new(x+5,y+32,(width-10)*Mathf.Clamp01(v.broken?1:v.posture),5),Texture2D.whiteTexture);
        if(v.broken)GUI.Label(new(x+5,y+37,width,22),"BROKEN");
        GUI.color=old;
        if(!string.IsNullOrEmpty(v.hint))GUI.Box(new(x,y-32,width,29),v.hint);
    }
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
        var f=(x.state.state??"").Split(new[]{';'},5);
        bool lit=f.Length>1 && f[1]=="2" && x.state.hp>0 && x.motion!=null;
        if(lit && !x.glow)x.glow=KistaSovereign.KindleCopy(x.obj.transform,x.motion,x.seams=new List<GameObject>());
        if(!lit && x.glow){Destroy(x.glow);x.glow=null;}
        if(x.glow)KistaSovereign.PlaceCopy(x.obj.transform,x.motion,x.seams,x.glow);
    }
}
