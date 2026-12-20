using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// CastCheck.Look: the ability bar in each of its states, painted over the player's own view at 1920x1080 and written
// to CastLook/ beside the project (whole frame, and the bar four times larger), to be looked at.
// The bar is painted by the game's own Bar() through HudPaint's off-screen backend: boxes are exact, text is set in the
// built-in font rather than the game skin's.
public static partial class CastCheck
{
    static string LookOut=>Path.GetFullPath(Application.dataPath+"/../CastLook/");
    static void Shot(string name,bool world=false)
    {
        const int W=1920,H=1080;
        var cam=p.playerCamera;
        var last=RenderTexture.active;var old=cam.targetTexture;
        var rt=RenderTexture.GetTemporary(W,H,24);
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        try
        {
            cam.targetTexture=rt;cam.Render();cam.targetTexture=old;
            HudPaint.Begin(rt);
            try{caster.Bar(W,H);}finally{HudPaint.End();}
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,W,H),0,0);tex.Apply();
            Directory.CreateDirectory(LookOut);
            if(world)File.WriteAllBytes(LookOut+name+"_frame.png",tex.EncodeToPNG());
            // The bar, four times larger.
            const int cx=760,cy=40,cw=400,ch=150,k=4;
            var src=tex.GetPixels(cx,cy,cw,ch);
            var big=new Texture2D(cw*k,ch*k,TextureFormat.RGB24,false);
            var dst=new Color[cw*k*ch*k];
            for(int y=0;y<ch*k;y++)for(int x=0;x<cw*k;x++)dst[y*cw*k+x]=src[(y/k)*cw+x/k];
            big.SetPixels(dst);big.Apply();
            File.WriteAllBytes(LookOut+name+".png",big.EncodeToPNG());
            Object.DestroyImmediate(big);
            Debug.Log("CAST data captured "+name);
        }
        finally{RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
    }

    static IEnumerator LookRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        var ids=new[]{"power_strike","soul_drain","mage_light","fireball"};
        for(int i=0;i<4;i++)CharacterSkills.Equip(i,ids[i],out _);
        var strike=AbilityLibrary.Get(ids[0]);var drain=AbilityLibrary.Get(ids[1]);var lamp=AbilityLibrary.Get(ids[2]);var fire=AbilityLibrary.Get(ids[3]);
        hp.Invulnerable=true;
        var foe=Pinned(5);
        foreach(var _ in Frames(5))yield return null;
        Face(foe.Center);Fresh();foreach(var _ in Ready())yield return null;
        foreach(var _ in Seconds(.5f))yield return null;
        Shot("01_ready",true);

        // Wind-up, half way (Fireball, a Press spell).
        foreach(var _ in Tap(3))yield return null;
        foreach(var _ in Seconds(fire.castTime*.5f))yield return null;
        Shot("02_windup_half",true);
        foreach(var _ in Settle())yield return null;
        foreach(var _ in Seconds(.4f))yield return null;
        Shot("03_cooldown");

        // Refused while on cooldown: the red pulse, on the frame after the press.
        foreach(var _ in Seconds(1))yield return null;
        AbilityBindings.SimPress(3);yield return null;AbilityBindings.SimRelease(3);
        yield return null;yield return null;
        Shot("04_denied_pulse");

        // Charge: in the wind-up, half charged, nearly full.
        Fresh();foreach(var _ in Ready())yield return null;
        AbilityBindings.SimPress(0);
        foreach(var _ in Seconds(strike.castTime*.5f))yield return null;
        Shot("05_charge_windup");
        foreach(var _ in Seconds(strike.castTime*.5f+CastRules.For(strike).chargeTime*.5f))yield return null;
        Shot("06_charge_half",true);
        foreach(var _ in Seconds(CastRules.For(strike).chargeTime*.42f))yield return null;
        Shot("07_charge_nearly_full");
        AbilityBindings.SimRelease(0);
        foreach(var _ in Settle())yield return null;

        // Buffered: pressed in the last of another cast's recovery.
        Fresh();foreach(var _ in Ready())yield return null;
        int casts=caster.Casts;
        foreach(var _ in Tap(3))yield return null;
        for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
        foreach(var _ in Seconds(fire.recovery-.12f))yield return null;
        AbilityBindings.SimPress(1);yield return null;
        Shot("08_buffered");
        // Held on: the channel, drawing mana.
        for(float end=Time.time+2;Time.time<end && caster.Stage!=CastStage.Sustained;)yield return null;
        foreach(var _ in Seconds(.8f))yield return null;
        Shot("09_hold_sustained",true);
        AbilityBindings.SimRelease(1);
        foreach(var _ in Settle())yield return null;

        // Toggle on.
        Fresh();foreach(var _ in Ready())yield return null;
        foreach(var _ in Tap(2))yield return null;
        for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
        foreach(var _ in Seconds(.8f))yield return null;
        Shot("10_toggle_on",true);
        foreach(var _ in Tap(2))yield return null;
        foreach(var _ in Seconds(.5f))yield return null;

        // Unavailable: not enough mana; silenced; the hands do not fit (the staff swapped for a shield).
        Fresh();foreach(var _ in Ready())yield return null;
        SetMana(10);yield return null;yield return null;
        Shot("11_not_enough_mana");
        Fresh();
        StatusBearer.Apply(caster,StatusKind.Silenced);yield return null;yield return null;
        Shot("12_silenced");
        StatusBearer.Cleanse(caster);
        Unpin();
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Ward"))yield return null;
        Fresh();yield return null;yield return null;
        Shot("13_hands_do_not_fit");
        hp.Invulnerable=false;
        Ok(Directory.GetFiles(LookOut,"*.png").Length>=13,$"the bar was painted in {Directory.GetFiles(LookOut,"*.png").Length} images under {LookOut}");
    }
}
public static partial class CastCheck
{
    static IEnumerator SoundRun(){yield break;}
    static IEnumerator DeliveryRun(){yield break;}
}
