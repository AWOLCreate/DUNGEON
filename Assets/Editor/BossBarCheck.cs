using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The boss bar (BossBar.cs) in each boss's real hall: it comes with the fight for whoever is inside, follows his health
// and his turn, goes when the player leaves or dies, comes back with him, is cut when he falls, and keeps clear of the
// rest of the HUD at common screen sizes.
//   -executeMethod BossBarCheck.Run [-boss king|colossus|bishop] [-end player]    pictures to Logs/BossBar/<boss>_*.png
// Prints "BOSSBAR results N checks, M failures".
[InitializeOnLoad]
public static class BossBarCheck
{
    const string Key="Dungeon.BossBarCheck";
    static int count,errors,last=-1;static float started;
    static readonly Stack<IEnumerator> stack=new();
    static BossBarCheck()
    {
        if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;
        // Beside the save trial of a boss (BossResumeCheck): only says when the bar comes and goes.
        else if(SessionState.GetString("Dungeon.BossResumeCheck","")!="")EditorApplication.update+=Watch;
    }
    static bool was;
    static void Watch(){if(!EditorApplication.isPlaying || was==BossBar.Showing)return;was=!was;Debug.Log($"BOSSBAR {(was?"shown":"away")} {BossBar.Live.Title} defeated {KistaWorld.Live?.plan?.defeated}");}
    static string Arg(string name,string other){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static bool Iron=>Arg("-boss","king")=="colossus";
    static bool Sea=>Arg("-boss","king")=="bishop";
    static MonsterBrain Beast=>w.Colossus?w.Colossus.Brain:w.Bishop?w.Bishop.Brain:null;
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log("BOSSBAR "+(pass?"PASS ":"FAIL ")+what);}
    public static void Run()
    {
        SessionState.SetBool(Key,true);SessionState.SetInt("Kista.Seed",Iron || Sea?7:212);SessionState.SetInt("Kista.Force",2);SessionState.SetString(BossVariants.Force,"standard");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount==last)return;
        last=Time.frameCount;
        if(started==0)started=Time.realtimeSinceStartup;
        bool over=Time.realtimeSinceStartup-started>600;
        if(stack.Count==0)
        {
            if(!over && (!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()))return;
            stack.Push(Play());
        }
        try
        {
            if(over)throw new TimeoutException();
            for(int guard=0;guard<200;guard++)
            {
                var top=stack.Peek();
                if(!top.MoveNext()){stack.Pop();if(stack.Count==0)break;continue;}
                if(top.Current is IEnumerator inner){stack.Push(inner);continue;}
                return;
            }
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        Time.captureFramerate=0;SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.EraseInt("Kista.Force");SessionState.EraseString(BossVariants.Force);
        Debug.Log($"BOSSBAR results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerator For(float s){float until=Time.time+s;while(Time.time<until)yield return null;}
    static KistaWorld w;static PlayerAttack me;static Health life,his;static Transform hall,boss;
    static BossBar Bar=>BossBar.Live;
    static void Put(Vector3 at)
    {
        if(UnityEngine.AI.NavMesh.SamplePosition(at,out var g,3,UnityEngine.AI.NavMesh.AllAreas))at=g.position;
        var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=at+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();
    }
    static void Look()
    {
        var eye=me.playerCamera.transform;var to=boss.position+Vector3.up*2.3f-eye.position;
        me.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(to,Vector3.up));
        eye.parent.localRotation=Quaternion.Euler(-Mathf.Asin(to.normalized.y)*Mathf.Rad2Deg,0,0);
    }
    // What the player sees: his own camera, the HUD, the ability slots, the bar.
    static int reel;
    // -film: his fight as it is played, a frame every fifteenth of a second, to Logs/BossBar/film_<boss>/.
    static IEnumerator Film(float seconds)
    {
        float until=Time.time+seconds;bool odd=false;
        while(Time.time<until){odd=!odd;if(odd)Shot("",1280,720);yield return null;}
    }
    static IEnumerator Reel(Vector3 toward)
    {
        yield return Film(2.4f);
        for(int i=0;i<900 && !Settled;i++)yield return null;
        yield return Film(3);
        for(int i=0;i<4;i++){Hit(.09f);yield return Film(1.4f);}
        his.ConfigureState(his.maxHealth,Mathf.CeilToInt(his.maxHealth*.55f),false);yield return Film(1);
        for(int i=0;i<30 && his.HealthPercent>.5f;i++){Hit(.08f);yield return Film(.1f);}
        for(int i=0;i<900 && Bar.Stage<2;i++)yield return null;
        yield return Film(4);
        for(int i=0;i<900 && (!Settled || his.Invulnerable);i++)yield return null;
        yield return Film(2);
        for(int i=0;i<60 && !his.IsDead;i++){Hit(i<3?.13f:1);yield return Film(i<3?1.1f:.1f);}
        yield return Film(2.6f);
        Ok(!BossBar.Showing,$"the bar is gone after the fall; filmed {reel} frames");
    }
    static void Shot(string name,int W=1920,int H=1080)
    {
        Look();
        var rt=new RenderTexture(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var cam=me.playerCamera;var keep=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=keep;
        HudPaint.Begin(rt);me.GetComponent<AbilityCaster>().Bar(W,H);HudPaint.End();
        UiGuild.Begin(rt);GuildHud.Live.Paint(W,H);UiGuild.End();
        Bar.PaintTo(rt);
        RenderTexture.active=rt;var t=new Texture2D(W,H,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,W,H),0,0);t.Apply();RenderTexture.active=null;
        Directory.CreateDirectory("Logs/BossBar");if(name!="")File.WriteAllBytes($"Logs/BossBar/{Arg("-boss","king")}_{name}.png",t.EncodeToPNG());
        else{string into="Logs/BossBar/film_"+Arg("-boss","king");Directory.CreateDirectory(into);File.WriteAllBytes($"{into}/f{reel++:0000}.jpg",t.EncodeToJPG(92));}
        Object.DestroyImmediate(t);rt.Release();Object.DestroyImmediate(rt);
    }
    static void Hit(float share){his.ReceiveHit(new CombatImpact(me.transform,boss.position+Vector3.up*1.6f,"Cut","Strike",Mathf.CeilToInt(his.maxHealth*share),0,0,null,me.transform.forward,BodyPart.Body));}
    static bool Settled=>w.Bishop?w.Bishop.Now is SeaBishop.Phase.Chapel or SeaBishop.Phase.Bishop:w.Colossus?w.Colossus.Now is IronColossus.Phase.Fighting or IronColossus.Phase.Uncontained:w.King.Phase is not ("Throne" or "Rise" or "Kneel" or "Awaken");
    static IEnumerator Play()
    {
        Time.captureFramerate=30;
        w=KistaWorld.Live;
        if(Iron || Sea)
        {
            var root=w.transform.parent;var at=w.transform.position;Object.DestroyImmediate(w.gameObject);
            w=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>(Sea?"World/Cathedral":"World/Hollowdeep"));
        }
        for(int i=0;i<300 && w.plan.boss<0;i++){if(w.plan.day<3 && i%20==5)w.Grow();yield return null;}
        yield return For(1);
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();hall=w.Rooms[w.plan.boss];
        boss=Beast?Beast.transform:w.King.transform;his=Beast?Beast.Life:w.King.Life;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!Beast || m!=Beast)Object.DestroyImmediate(m.gameObject);
        foreach(var h in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))h.enabled=false;
        life.Invulnerable=true;NightProwlers.Enabled=false;
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);CharacterSkills.ResetCharacter();
        foreach(string id in new[]{"arcane_bolt","healing_light","whirlwind"})CharacterSkills.Learn(id,out _);
        Put(w.HallDoor(0,6));yield return For(.3f);
        Ok(!BossBar.Showing,"no bar outside the hall");
        var toward=Vector3.ProjectOnPlane(boss.position-hall.position,Vector3.up).normalized;
        Put(hall.position-toward*2);yield return For(.5f);
        if(w.Colossus){Ok(!BossBar.Showing,"no bar while he only listens");Put(hall.position-toward*.8f);}
        for(int i=0;i<200 && !BossBar.Showing;i++)yield return null;
        Ok(BossBar.Showing && w.HallSealed && Bar.Title.Length>0,$"the bar comes with the fight: {Bar.Title}");
        Ok(w.BannerShown,"the world reports the bar");
        if(Environment.GetCommandLineArgs().Contains("-film")){yield return Reel(toward);yield break;}
        Shot("enter0");for(int i=1;i<=5;i++){yield return For(.1f);Shot("enter"+i);}
        yield return For(1);Ok(w.Colossus?!Bar.Naming:Bar.Naming,w.Colossus?"his second name is kept back":"his second name shows as he rises");Shot("named");
        if(w.Colossus)w.Colossus.Puppet=true;else if(w.Bishop)w.Bishop.Only("CrabPincer");else w.King.Puppet=true;
        for(int i=0;i<900 && !Settled;i++)yield return null;
        yield return For(3);
        Ok(Mathf.Abs(Bar.Shown-his.HealthPercent)<.001f && !Bar.Naming,"a full bar, and quiet: name and health only");Shot("quiet");

        // ---- a blow
        for(int i=0;i<4 && his.HealthPercent>.8f;i++){Hit(.09f);yield return null;}
        Ok(Bar.Shown<1 && Mathf.Abs(Bar.Shown-his.HealthPercent)<.001f && Bar.Chip>Bar.Shown,$"a blow shows at once ({Bar.Shown:0.00}) and what was lost stays a moment ({Bar.Chip:0.00})");
        yield return For(.15f);Shot("hit");yield return For(2);
        Ok(Mathf.Abs(Bar.Chip-Bar.Shown)<.002f,"then it follows");
        var posture=Beast?Beast.posture:w.King.posture;
        posture.Clear();yield return For(.4f);Ok(Bar.Posture<=0,"no posture line when there is nothing to press");
        posture.Add(posture.maximum*.7f,boss.position);yield return For(.4f);Ok(Bar.Posture>=1,"the posture line comes when he is near breaking");Shot("posture");posture.Clear();

        // ---- sizes
        foreach(var z in new[]{(1920,1080),(2560,1440),(1280,720),(3440,1440),(1280,800),(1366,768),(1024,768),(3840,2160)})
        {
            var (W,H)=z;var rt=new RenderTexture(W,H,0,RenderTextureFormat.ARGB32);Bar.PaintTo(rt);RenderTexture.active=null;rt.Release();Object.DestroyImmediate(rt);
            var r=Bar.Drawn;float k=Mathf.Max(1,H/1080f);
            Ok(r.xMin>=0 && r.xMax<=W && r.yMax<=H-174*k && r.yMin>H*.5f && Mathf.Abs(r.center.x-W*.5f)<W*.03f,
                $"{W}x{H}: on the screen, centred, above the ability slots ({r.width/W:P0} wide, {r.yMin/H:P0} to {r.yMax/H:P0} down; {r})");
        }
        Shot("small",1280,720);Shot("wide",3440,1440);

        // ---- leaving and coming back
        var stone=Resources.Load<ItemDefinition>("Loadout/PassageStone");me.GetComponent<Inventory>().AddItem(stone.Create());
        Put(w.HallDoor(0,5));yield return For(.6f);
        Ok(!w.InHall(me.transform.position,-2) && !BossBar.Showing,"it goes when the player leaves the hall");
        Put(hall.position-toward*2);yield return For(.6f);
        Ok(BossBar.Showing && Mathf.Abs(Bar.Shown-his.HealthPercent)<.001f,$"and comes back with them, at his health ({Bar.Shown:0.00})");

        if(Arg("-end","")=="player")
        {
            life.Invulnerable=false;life.TakeDamage(999999);yield return For(.7f);
            Ok(life.IsDead && !BossBar.Showing,"it goes when the player dies");yield break;
        }
        // ---- his turn
        yield return For(3);
        for(int i=0;i<30 && his.HealthPercent>.5f;i++){his.Invulnerable=false;Hit(.1f);yield return For(.1f);}
        for(int i=0;i<900 && Bar.Stage<2;i++)yield return null;
        Ok(Bar.Stage==2,"his turn at half health changes the bar");
        for(int i=0;i<4;i++){Shot("turn"+i);yield return For(.1f);}
        yield return For(.8f);Ok(Bar.Naming,"his new name shows");Shot("second");
        for(int i=0;i<900 && (!Settled || his.Invulnerable);i++)yield return null;
        yield return For(4);Shot("secondquiet");
        // ---- his fall
        for(int i=0;i<200 && !his.IsDead;i++){his.Invulnerable=false;Hit(1);yield return null;}
        yield return null;
        Ok(his.IsDead && Bar.Now==BossBar.Moment.Falling,"his fall cuts the bar");
        for(int i=0;i<6;i++){Shot("fall"+i);yield return For(.2f);}
        yield return For(1.2f);Ok(!BossBar.Showing,"and then it is gone");
        yield return For(2);Ok(!BossBar.Showing,"and stays gone in the hall of a boss who has fallen");
        CharacterSkills.ResetCharacter();
    }
}
