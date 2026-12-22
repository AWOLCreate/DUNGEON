using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// The boss bar in a real player, where IMGUI is drawn: -uiScript boss. He is met in his own hall and struck for real.
//   -bossDestination kista|hollowdeep   -bossFilm: also a numbered frame every fifteenth of a second, for a clip
public sealed partial class UiShots
{
    IEnumerator BossBarStates()
    {
        string Said(string name,string other){var a=System.Environment.GetCommandLineArgs();int i=System.Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
        string where=Said("-bossDestination","kista");bool film=System.Environment.GetCommandLineArgs().Contains("-bossFilm");
        var place=DestinationDefinition.All().First(d=>d.id==where);
        place.biome.generation.seedOverride=where=="kista"?212:7;
        DestinationDefinition.Selected=place;
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);CharacterSkills.ResetCharacter();
        yield return new WaitForSecondsRealtime(3);
        yield return Load("DungeonScene");
        Quiet();
        var w=KistaWorld.Live;
        for(int i=0;i<12 && w.plan.boss<0;i++){w.Grow();yield return new WaitForSecondsRealtime(1);}
        if(w.plan.boss<0){Debug.LogError("No boss hall grew");yield break;}
        yield return new WaitForSecondsRealtime(1.5f);Quiet();
        if(w.Colossus && !w.Colossus.gameObject.activeSelf)w.Colossus.gameObject.SetActive(true);
        StartingArmory.Enabled=false;
        CharacterSkills.ChoosePreset(StartingPreset.Knight,Me.GetComponent<Inventory>(),out _);
        foreach(string id in new[]{"arcane_bolt","healing_light","whirlwind"})CharacterSkills.Learn(id,out _);
        var hall=w.Rooms[w.plan.boss];var boss=w.Colossus?w.Colossus.transform:w.King.transform;
        var life=w.Colossus?w.Colossus.Brain.Life:w.King.Life;
        Me.GetComponent<Health>().Invulnerable=true;
        void Look()
        {
            var to=Vector3.ProjectOnPlane(boss.position-Me.transform.position,Vector3.up);
            if(to.sqrMagnitude>.1f)Pose(Me.transform.position-Vector3.up*.05f,Quaternion.LookRotation(to).eulerAngles.y,-6);
        }
        var toward=Vector3.ProjectOnPlane(boss.position-hall.position,Vector3.up).normalized;
        Pose(hall.position-toward*2,Quaternion.LookRotation(toward).eulerAngles.y,-6);
        int frame=0;
        IEnumerator Go(float seconds)
        {
            float until=Time.realtimeSinceStartup+seconds;
            if(film)Directory.CreateDirectory(Path.Combine(folder,"film"));
            while(Time.realtimeSinceStartup<until)
            {
                Look();
                if(!film){yield return null;continue;}
                yield return new WaitForEndOfFrame();
                var shot=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,"film",$"f{frame++:0000}.jpg"),shot.EncodeToJPG(90));Destroy(shot);
            }
        }
        void Hit(float share){if(Life(out var h))h.ReceiveHit(new CombatImpact(Me.transform,boss.position+Vector3.up*1.6f,"Cut","Strike",Mathf.CeilToInt(h.maxHealth*share),0,0,null,Me.transform.forward,BodyPart.Body));}
        bool Life(out Health h){h=life;return h && !h.IsDead;}
        if(film)Time.captureFramerate=30;
        yield return null;Me.transform.position+=toward*.9f;
        for(int i=0;i<900 && !BossBar.Showing;i++){Me.transform.position+=toward*.01f;yield return null;}
        Line($"bar showing {BossBar.Showing}, title {BossBar.Live.Title}, sealed {w.HallSealed}");
        if(!BossBar.Showing)Debug.LogError("No boss bar");
        yield return Go(film?1.5f:2.2f);yield return Shot("boss_enter");
        for(int i=0;i<900 && (w.Colossus?w.Colossus.Now==IronColossus.Phase.Rising:w.King.Phase=="Rise");i++)yield return Go(.05f);
        yield return Go(film?12:4);
        // The flat colours as they reach the screen.
        Hit(.18f);yield return Go(.25f);yield return Shot("boss_hit");
        Line($"health {life.HealthPercent:0.00}, shown {BossBar.Live.Shown:0.00}, chip {BossBar.Live.Chip:0.00}, at {BossBar.Live.Drawn}");
        yield return Go(film?8:2.5f);yield return Shot("boss_fight");
        for(int i=0;i<20 && BossBar.Live.Stage<2 && life.HealthPercent>.5f;i++){Hit(.12f);yield return Go(film?1.6f:.8f);}
        for(int i=0;i<600 && BossBar.Live.Stage<2;i++)yield return Go(.05f);
        yield return Go(.12f);yield return Shot("boss_turn");yield return Go(.8f);yield return Shot("boss_second");
        for(int i=0;i<600 && life.Invulnerable;i++)yield return Go(.05f);
        yield return Go(film?14:5);yield return Shot("boss_second_fight");
        for(int i=0;i<60 && !life.IsDead;i++){Hit(.2f);yield return Go(film?1:.5f);}
        yield return Go(film?.02f:.45f);yield return Shot("boss_fall");
        yield return Go(3);yield return Shot("boss_after");
        if(BossBar.Showing)Debug.LogError("The bar stayed after his fall");
        Line($"dead {life.IsDead}, bar showing {BossBar.Showing}");
        Time.captureFramerate=0;CharacterSkills.ResetCharacter();
    }
}
