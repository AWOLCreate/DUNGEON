using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// CastCheck.Sound: everything about the casting sounds that can be checked without hearing them. The batch runner starts
// Unity with its audio switched off, so nothing here is listened to: what is checked is that each cue names real clips,
// that the voice it is given is set up as intended (clip, mixer bus, level, spatial), how often cues are asked for, and
// that nothing is left sounding or looping when a cast, a channel, a toggle, a pause or a death ends it.
// CastCheck.SoundDevice repeats the one check that needs a live device (a voice really plays and its time advances) with
// Unity's audio switched on in this test copy only and the output silenced (editor master mute and listener volume 0).
public static partial class CastCheck
{
    sealed class Heard1 { public string key;public Bus bus;public AudioSource source;public AudioClip clip;public float volume,blend,at;public bool loop;public Vector3 where;public string group; }
    static readonly List<Heard1> played=new();
    static void OnPlayed(string key,Bus bus,AudioSource s)
        =>played.Add(new Heard1{key=key,bus=bus,source=s,clip=s.clip,volume=s.volume,blend=s.spatialBlend,loop=s.loop,at=Time.time,where=s.transform.position,group=s.outputAudioMixerGroup?s.outputAudioMixerGroup.name:"(none)"});
    static readonly string[] castKeys={"Primed","Arise","Swing","Release","Denied","Crush","Revive","Smash"};
    static bool Ours(Heard1 h,AbilityDefinition a)=>h.key==a.castCue || h.key==a.impactCue || h.key=="Primed" || h.key=="Release" || h.key=="Denied";

    static IEnumerator SoundRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        AudioCuePlayer.Played-=OnPlayed;AudioCuePlayer.Played+=OnPlayed;
        var config=AudioSettings.GetConfiguration();
        Note($"audio device in this run: sample rate {config.sampleRate}, listener volume {AudioListener.volume}, editor master mute {EditorUtility.audioMasterMute}");

        // 1. Every cue an ability names is in the bank, and so are the fixed ones.
        {
            var missing=new List<string>();int named=0;
            foreach(var a in AbilityLibrary.All)
            {
                if(a.unavailable!=null)continue;
                foreach(var key in new[]{a.castCue,a.impactCue})
                {
                    if(string.IsNullOrEmpty(key))continue;
                    named++;
                    if(!AudioCuePlayer.Has(key))missing.Add(a.id+":"+key);
                }
            }
            foreach(var key in new[]{"Primed","Release","Denied"})if(!AudioCuePlayer.Has(key))missing.Add("fixed:"+key);
            var keys=AbilityLibrary.All.Where(a=>a.unavailable==null).SelectMany(a=>new[]{a.castCue,a.impactCue}).Where(k=>!string.IsNullOrEmpty(k)).Distinct().OrderBy(k=>k).ToList();
            Ok(missing.Count==0,$"{named} cast and impact cues named by {AbilityLibrary.All.Count(a=>a.unavailable==null)} abilities, and the fixed Primed, Release and Denied, all resolve to clips in the bank ({keys.Count} distinct: {string.Join(", ",keys)}){(missing.Count>0?"; missing "+string.Join(", ",missing):"")}");
        }

        // 2. Every ability, cast once: the voices it is given.
        {
            kitNow=-1;
            bool mixerUp=Resources.Load<UnityEngine.Audio.AudioMixer>("Resonance/Dungeon") is {} mix && mix.FindMatchingGroups("Master").Length>0;
            int cast=0,voiced=0,wrong=0,silent=0;var bad=new List<string>();var quietOnes=new List<string>();var skipped=new List<string>();
            var groups=new HashSet<string>();float low=9,high=0;
            foreach(var a in AbilityLibrary.All.Where(x=>x.unavailable==null).OrderBy(KitOf).ToList())
            {
                // Resurrection needs a fallen companion; its cues are covered by check 1.
                if(a.id=="resurrection"){skipped.Add(a.displayName);continue;}
                foreach(var _ in KitFor(a))yield return null;
                Unpin();Home();
                bool moves=a.targeting==AbilityTargeting.Movement;
                var target=Pinned(a.id=="frozen_barrier" || moves?7:a.targeting==AbilityTargeting.Melee || a.targeting==AbilityTargeting.AroundSelf?1.6f:4);
                hp.Invulnerable=false;hp.RestoreFullHealth();
                if(a.Heals || a.id=="guardian_spirit")hp.TakeDamage(40);
                hp.Invulnerable=true;
                foreach(var _ in Frames(4))yield return null;
                CharacterSkills.Equip(0,a.id,out _);
                Fresh();foreach(var _ in Ready())yield return null;
                Face(target.Center);
                yield return null;
                played.Clear();
                int casts=caster.Casts;
                AbilityBindings.SimPress(0);
                yield return null;
                if(CastRules.Mode(a)==CastMode.Hold)foreach(var _ in Seconds(.3f))yield return null;
                AbilityBindings.SimRelease(0);
                for(float end=Time.time+a.castTime+1.5f;Time.time<end && caster.Casts==casts;)yield return null;
                foreach(var _ in Seconds(.6f))yield return null;
                if(caster.Sustaining(a)){foreach(var _ in Tap(0))yield return null;foreach(var _ in Frames(3))yield return null;}
                foreach(var _ in Settle())yield return null;
                if(caster.Casts==casts){skipped.Add(a.displayName+" (not cast here: "+Why+")");continue;}
                cast++;
                var mine=played.Where(h=>Ours(h,a)).ToList();
                if(mine.Count==0){silent++;quietOnes.Add(a.displayName);continue;}
                voiced++;
                foreach(var h in mine)
                {
                    groups.Add(h.bus+"->"+h.group);
                    low=Mathf.Min(low,h.volume);high=Mathf.Max(high,h.volume);
                    bool spatial=h.bus!=Bus.UI && h.bus!=Bus.Ambience;
                    bool ok=h.clip && h.clip.name.StartsWith(h.key) && (h.group==h.bus.ToString() || !mixerUp && h.group=="(none)") && h.volume>.02f && h.volume<=1 && !h.loop
                        && Mathf.Approximately(h.blend,spatial?1:0) && Mathf.Approximately(h.source.minDistance,2.6f) && Mathf.Approximately(h.source.maxDistance,24)
                        && (h.where-p.transform.position).magnitude<24;
                    if(!ok){wrong++;bad.Add($"{a.id}:{h.key} clip {(h.clip?h.clip.name:"none")} group {h.group} vol {h.volume:F2} blend {h.blend} loop {h.loop}");}
                }
            }
            Unpin();
            hp.Invulnerable=false;hp.RestoreFullHealth();hp.Invulnerable=true;
            if(skipped.Count>0)Note("not voiced in this pass: "+string.Join(", ",skipped));
            if(silent>0)Note("cast with no sound of their own asked for: "+string.Join(", ",quietOnes));
            Ok(wrong==0 && bad.Count==0 && cast>=44,
                $"{cast} abilities cast once each: {voiced} asked for at least one voice, {silent} for none{(silent>0?" ("+string.Join(", ",quietOnes)+")":"")}; every voice had a clip of its cue, {(mixerUp?"the cue's own mixer group":"its bus (the mixer does not load with the audio device off, so the group itself is checked in CastCheck.SoundDevice)")} ({string.Join(", ",groups.OrderBy(g=>g))}), level {low:F2} to {high:F2}, full 3-D with 2.6 to 24 m falloff, and no loop{(bad.Count>0?"; wrong: "+string.Join("; ",bad.Take(8)):"")}");
        }
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        var bolt=AbilityLibrary.Get("arcane_bolt");var drain=AbilityLibrary.Get("soul_drain");var lamp=AbilityLibrary.Get("mage_light");var fire=AbilityLibrary.Get("fireball");
        CharacterSkills.Equip(0,"arcane_bolt",out _);CharacterSkills.Equip(1,"fireball",out _);CharacterSkills.Equip(2,"soul_drain",out _);CharacterSkills.Equip(3,"mage_light",out _);
        Home();Face(home+Vector3.forward*6+Vector3.up*1.2f);

        // 3. One cast, one cast cue; where the two sounds are.
        {
            var target=Pinned(6);
            foreach(var _ in Frames(4))yield return null;
            Face(target.Center);Fresh();foreach(var _ in Ready())yield return null;
            played.Clear();
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Seconds(fire.castTime+1.2f))yield return null;
            var start=played.Where(h=>h.key==fire.castCue).ToList();var hit=played.Where(h=>h.key==fire.impactCue).ToList();
            Ok(start.Count==1 && hit.Count==1 && (start[0].where-p.transform.position).magnitude<2 && (hit[0].where-target.Center).magnitude<1.5f && hit[0].at>start[0].at,
                $"Fireball: one '{fire.castCue}' at the caster on acceptance ({(start.Count>0?(start[0].where-p.transform.position).magnitude:-1):F1} m from the feet, {(start.Count>0?start[0].bus.ToString():"-")} bus) and one '{fire.impactCue}' where it bursts ({(hit.Count>0?(hit[0].where-target.Center).magnitude:-1):F1} m from the target, {(hit.Count>0?hit[0].bus.ToString():"-")} bus, {(hit.Count>0 && start.Count>0?hit[0].at-start[0].at:0):F2} s later)");
            Unpin();
            foreach(var _ in Settle())yield return null;
        }

        // 4. Refusals: hammering a spell that cannot be cast does not hammer the ear.
        {
            Fresh();foreach(var _ in Ready())yield return null;
            StatusBearer.Apply(caster,StatusKind.Silenced);
            played.Clear();var before=Counts();
            float began=Time.unscaledTime,real=Time.realtimeSinceStartup,game=Time.time;
            int pressed=0;
            for(;pressed<40 || Time.unscaledTime-began<1.5f;pressed++){StatusBearer.Apply(caster,StatusKind.Silenced);AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);yield return null;yield return null;}
            float took=Time.unscaledTime-began;
            var d=Since(before);
            int denied=played.Count(h=>h.key=="Denied"),other=played.Count(h=>h.key!="Denied" && castKeys.Contains(h.key));
            float gap=CastTuning.Live.denySoundEvery;
            var ui=played.FirstOrDefault(h=>h.key=="Denied");
            Ok(d[7]==pressed && denied>=2 && denied<=Mathf.CeilToInt(took/gap)+1 && other==0 && ui!=null && ui.bus==Bus.UI && Mathf.Approximately(ui.blend,0),
                $"silenced, {pressed} presses in {took:F1} s (real time, which the limit runs on) are refused {d[7]} times and the refusal sound is asked for {denied} times (at most one each {gap} s), on the UI bus, not placed in the world; no casting sound");
            StatusBearer.Cleanse(caster);
            foreach(var _ in Frames(3))yield return null;
            // Out of mana.
            for(float until=Time.realtimeSinceStartup+.6f;Time.realtimeSinceStartup<until;)yield return null;
            SetMana(1);
            played.Clear();began=Time.unscaledTime;
            for(int i=0;i<20 || Time.unscaledTime-began<1;i++){SetMana(1);AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);yield return null;yield return null;}
            took=Time.unscaledTime-began;
            denied=played.Count(h=>h.key=="Denied");
            Ok(denied>=1 && denied<=Mathf.CeilToInt(took/gap)+1 && played.All(h=>h.key!=bolt.castCue),$"with no mana, presses for {took:F1} s give {denied} refusal sounds and no cast sound");
            Fresh();
        }

        // 5. A held channel: sound by the pull, nothing looping, nothing after the key is let go.
        {
            var target=Pinned(4);
            foreach(var _ in Frames(4))yield return null;
            Face(target.Center);Fresh();foreach(var _ in Ready())yield return null;
            played.Clear();
            int paid=caster.PulsesPaid;
            AbilityBindings.SimPress(2);
            foreach(var _ in Seconds(drain.castTime+2.2f))yield return null;
            int pulls=caster.PulsesPaid-paid;
            int starts=played.Count(h=>h.key==drain.castCue),hits=played.Count(h=>h.key==drain.impactCue);
            bool looping=Looping();
            AbilityBindings.SimRelease(2);
            yield return null;yield return null;
            float let=Time.time;int after0=played.Count;
            foreach(var _ in Seconds(1.5f))yield return null;
            var late=played.Skip(after0).Where(h=>Ours(h,drain)).ToList();
            Ok(pulls>=3 && starts==1 && hits==pulls+1 && !looping && late.Count==0 && !Looping(),
                $"Soul Drain held for {drain.castTime+2.2f:F1} s: one '{drain.castCue}' as it begins and one '{drain.impactCue}' with the first pull and each of the {pulls} paid ones after it ({hits}); there is no looping bed to stop; after the key is let go no further casting sound is asked for ({late.Count} in 1.5 s)");
            Unpin();
            foreach(var _ in Settle())yield return null;
        }

        // 6. A toggle: a sound when it is lit, one when it is let go, none in between; pause and death.
        {
            Fresh();foreach(var _ in Ready())yield return null;
            played.Clear();
            foreach(var _ in Tap(3))yield return null;
            for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
            foreach(var _ in Settle())yield return null;
            int lit=played.Count(h=>h.key==lamp.castCue);
            played.Clear();
            foreach(var _ in Seconds(2))yield return null;
            int during=played.Count(h=>Ours(h,lamp));
            foreach(var _ in Tap(3))yield return null;
            foreach(var _ in Frames(3))yield return null;
            int let=played.Count(h=>h.key=="Release");
            played.Clear();
            foreach(var _ in Seconds(1))yield return null;
            Ok(lit==1 && during==0 && let==1 && !caster.Sustaining(lamp) && played.Count(h=>Ours(h,lamp))==0 && !Looping(),
                $"Mage's Light: '{lamp.castCue}' once when lit ({lit}), nothing while it burns for 2 s ({during}), 'Release' once on the frame it is let go ({let}), nothing after; no loop runs with it");

            // The pause: a wind-up under way when the game is paused makes no sound until it resumes.
            // The pause menu does not open in the middle of a wind-up, so a cast cannot be paused half-way.
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Frames(6))yield return null;
            SettingsMenu.Live.Show(true);
            yield return null;
            bool refusedMidCast=!SettingsMenu.Live.Open && Time.timeScale>0;
            if(SettingsMenu.Live.Open)SettingsMenu.Live.Show(false);
            foreach(var _ in Seconds(fire.castTime+1.2f))yield return null;
            foreach(var _ in Settle())yield return null;
            // With the light lit the game can be paused: nothing of the caster's sounds while it is.
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(3))yield return null;
            for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
            foreach(var _ in Ready())yield return null;
            SettingsMenu.Live.Show(true);
            yield return null;
            bool paused=SettingsMenu.Live.Open && Time.timeScale==0;int mark=played.Count;
            float wait=Time.realtimeSinceStartup+.6f;int frames=0;
            while(Time.realtimeSinceStartup<wait || frames<30){frames++;AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);yield return null;}
            int whilePaused=played.Skip(mark).Count(h=>castKeys.Contains(h.key));
            bool listenerPaused=AudioListener.pause,stillLit=caster.Sustaining(lamp);
            SettingsMenu.Live.Show(false);
            foreach(var _ in Frames(3))yield return null;
            int onResume=played.Skip(mark).Count(h=>castKeys.Contains(h.key));
            foreach(var _ in Tap(3))yield return null;
            foreach(var _ in Frames(3))yield return null;
            Ok(refusedMidCast && paused && whilePaused==0 && stillLit && onResume==0,
                $"pause: the pause menu does not open in the middle of a wind-up ({refusedMidCast}); paused with the light lit and the ability key hammered for {frames} frames, no casting or refusal sound is asked for ({whilePaused}), none on resuming ({onResume}), and the light is still lit; AudioListener.pause is {listenerPaused} (the game does not pause the listener: a one-shot already sounding runs out, the longest casting clip is {LongestCastClip():F2} s)");

            // Death: the light's 'Release' is not played over the death, and nothing follows.
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(3))yield return null;
            for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
            foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Frames(4))yield return null;
            played.Clear();
            hp.Invulnerable=false;
            hp.TakeDamage(9999999);
            foreach(var _ in Frames(3))yield return null;
            for(int i=0;i<10;i++){AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);yield return null;}
            foreach(var _ in Seconds(1))yield return null;
            int deadCast=played.Count(h=>h.key==fire.castCue || h.key==fire.impactCue || h.key==bolt.castCue || h.key=="Primed"),deadDenied=played.Count(h=>h.key=="Denied"),rel=played.Count(h=>h.key=="Release");
            Ok(hp.IsDead && !caster.Sustaining(lamp) && deadCast==0 && deadDenied==0 && rel<=1 && !Looping(),
                $"killed in a wind-up with the light lit: both end, no cast or impact sound follows ({deadCast}), dead presses ask for no refusal sound ({deadDenied}), the light's 'Release' is asked for {rel} time(s), nothing loops");
            hp.Revive(1);hp.Invulnerable=true;
            foreach(var _ in Seconds(1.2f))yield return null;
        }

        // 7. The same cue many times at once is thinned by the player, not stacked.
        {
            played.Clear();int asked=0;
            for(int i=0;i<12;i++){asked++;AudioCuePlayer.Play("Primed",p.transform.position+Vector3.up,Bus.Combat,.4f);}
            yield return null;
            Note($"12 identical cues asked for in one frame: {played.Count(h=>h.key=="Primed")} voices given (with the audio device off no voice counts as playing, so the thinning by voices already sounding is only exercised in CastCheck.SoundDevice)");
        }
        AudioCuePlayer.Played-=OnPlayed;
        hp.Invulnerable=false;
    }
    static bool Looping()=>Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(s=>s.loop && s.clip && castKeys.Any(k=>s.clip.name.StartsWith(k)));
    static float LongestCastClip()
    {
        float most=0;
        foreach(var clip in Resources.LoadAll<AudioClip>("Resonance"))if(castKeys.Any(k=>clip.name.StartsWith(k+"_") || clip.name==k))most=Mathf.Max(most,clip.length);
        return most;
    }
    // 0 a sword with a staff beside it, 1 sword and shield, 2 bare hands (as CastCheck.Spells has them).
    static int KitOf(AbilityDefinition a)=>a.requirement==AbilityRequirement.Shield?1:a.requirement==AbilityRequirement.Unarmed?2:0;
    static int kitNow=-1;
    static IEnumerable KitFor(AbilityDefinition a)
    {
        int want=KitOf(a);
        if(want==kitNow)yield break;
        kitNow=want;
        foreach(var _ in Kit(want==2?null:"Armory/ArmoryIronSword",want==0?"Loadout/Staff":want==1?"Loadout/Ward":null))yield return null;
    }

    // --- The one check that needs a device ------------------------------------------------------------------------------
    const string AudioManagerPath="ProjectSettings/AudioManager.asset";
    static void SetUnityAudio(bool disabled)
    {
        var manager=AssetDatabase.LoadAllAssetsAtPath(AudioManagerPath).FirstOrDefault();
        if(!manager)return;
        var so=new SerializedObject(manager);
        var off=so.FindProperty("m_DisableAudio");
        if(off==null)return;
        off.boolValue=disabled;so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }
    public static void SoundDevice()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        // This test copy only: the device on, the output silent twice over.
        EditorUtility.audioMasterMute=true;EditorApplication.quitting+=QuietPlay.Release; // the mute is shared by every editor: give it back on quit
        AudioListener.volume=0;
        SetUnityAudio(false);
        Begin("sounddevice");
    }
    static IEnumerator SoundDeviceRun()
    {
        AudioListener.volume=0;EditorUtility.audioMasterMute=true;
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        AudioListener.volume=0;
        Time.captureFramerate=0;
        hp.Invulnerable=true;
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        AudioCuePlayer.Played-=OnPlayed;AudioCuePlayer.Played+=OnPlayed;
        var config=AudioSettings.GetConfiguration();
        Note($"audio device: sample rate {config.sampleRate}, speaker mode {config.speakerMode}, dsp buffer {config.dspBufferSize}; listener volume {AudioListener.volume}, editor master mute {EditorUtility.audioMasterMute}");
        IEnumerable Real(float seconds){for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end;)yield return null;}
        // Is the device alive at all? A plain source of our own answers that.
        var probe=new GameObject("Trial probe").AddComponent<AudioSource>();
        probe.clip=Resources.LoadAll<AudioClip>("Resonance").OrderByDescending(c=>c.length).First();probe.volume=0;probe.spatialBlend=0;probe.Play();
        double dsp=AudioSettings.dspTime;
        foreach(var _ in Real(.4f))yield return null;
        bool alive=probe.isPlaying && probe.timeSamples>0 && AudioSettings.dspTime>dsp;
        Note($"device probe: isPlaying {probe.isPlaying}, time {probe.time:F3} s, dsp clock advanced {AudioSettings.dspTime-dsp:F3} s -> device {(alive?"live":"NOT live")}");
        probe.Stop();Object.Destroy(probe.gameObject);
        if(!alive)
        {
            Ok(false,"the audio device did not come up in this run, so playing voices could not be observed");
            yield break;
        }
        var fire=AbilityLibrary.Get("fireball");var drain=AbilityLibrary.Get("soul_drain");var lamp=AbilityLibrary.Get("mage_light");
        CharacterSkills.Equip(0,"arcane_bolt",out _);CharacterSkills.Equip(1,"fireball",out _);CharacterSkills.Equip(2,"soul_drain",out _);CharacterSkills.Equip(3,"mage_light",out _);
        var target=Pinned(6);
        foreach(var _ in Frames(4))yield return null;
        Home();Face(target.Center);Fresh();foreach(var _ in Ready())yield return null;

        // A cast: its two voices play, their time advances, and they end by themselves.
        {
            played.Clear();
            foreach(var _ in Tap(1))yield return null;
            Heard1 start=null,hit=null;float startTime=-1,hitTime=-1;bool startPlayed=false,hitPlayed=false;
            for(float end=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<end;)
            {
                yield return null;
                start??=played.FirstOrDefault(h=>h.key==fire.castCue);hit??=played.FirstOrDefault(h=>h.key==fire.impactCue);
                if(start!=null && start.source.clip==start.clip && start.source.isPlaying){startPlayed=true;startTime=Mathf.Max(startTime,start.source.time);}
                if(hit!=null && hit.source.clip==hit.clip && hit.source.isPlaying){hitPlayed=true;hitTime=Mathf.Max(hitTime,hit.source.time);}
            }
            bool ended=start!=null && hit!=null && !(start.source.clip==start.clip && start.source.isPlaying) && !(hit.source.clip==hit.clip && hit.source.isPlaying);
            Ok(startPlayed && hitPlayed && startTime>.02f && hitTime>.02f && ended && start.group=="Combat" && hit.group=="Attacks",
                $"device on, output silent: Fireball's '{fire.castCue}' voice played (time reached {startTime:F2} s of {(start!=null?start.clip.length:0):F2} s) and its '{fire.impactCue}' voice played (reached {hitTime:F2} s of {(hit!=null?hit.clip.length:0):F2} s); both had stopped by themselves 3 s after the press; routed to the mixer groups {(start!=null?start.group:"-")} and {(hit!=null?hit.group:"-")}");
            foreach(var _ in Settle())yield return null;
        }
        // The same cue asked for many times at once is thinned.
        {
            played.Clear();
            for(int i=0;i<12;i++)AudioCuePlayer.Play("Primed",p.transform.position+Vector3.up,Bus.Combat,.4f);
            yield return null;
            int given=played.Count(h=>h.key=="Primed");
            Ok(given>=1 && given<=5,$"12 identical cues asked for in one frame at one spot: {given} voice(s) given, the rest dropped");
            foreach(var _ in Real(1))yield return null;
        }
        // Refusals with the device on: never more than one refusal voice sounding per interval.
        {
            StatusBearer.Apply(caster,StatusKind.Silenced);
            played.Clear();int most=0;float began=Time.unscaledTime;
            for(int i=0;i<60;i++)
            {
                AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);yield return null;
                most=Mathf.Max(most,Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count(s=>s.isPlaying && s.clip && s.clip.name.StartsWith("Denied")));
            }
            float took=Time.unscaledTime-began;
            int denied=played.Count(h=>h.key=="Denied");
            var deny=played.FirstOrDefault(h=>h.key=="Denied");
            Ok(denied>=1 && denied<=Mathf.CeilToInt(took/CastTuning.Live.denySoundEvery)+1 && most<=2 && deny!=null && deny.group=="UI",$"60 refused presses in {took:F1} s: {denied} refusal voice(s) started on the {(deny!=null?deny.group:"-")} group, never more than {most} sounding at once");
            StatusBearer.Cleanse(caster);
            foreach(var _ in Real(.6f))yield return null;
        }
        // Channel and toggle: no voice of theirs is still sounding a moment after they end; death silences nothing it should not.
        {
            Fresh();foreach(var _ in Ready())yield return null;
            Face(target.Center);
            AbilityBindings.SimPress(2);
            foreach(var _ in Real(drain.castTime+1.6f))yield return null;
            int sounding=Sounding();
            AbilityBindings.SimRelease(2);
            foreach(var _ in Real(LongestCastClip()+.3f))yield return null;
            int afterHold=Sounding();
            foreach(var _ in Settle())yield return null;
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(3))yield return null;
            foreach(var _ in Real(1.5f))yield return null;
            int whileLit=Sounding();bool lit=caster.Sustaining(lamp);
            foreach(var _ in Tap(3))yield return null;
            foreach(var _ in Real(LongestCastClip()+.3f))yield return null;
            int afterLight=Sounding();
            Ok(afterHold==0 && lit && whileLit==0 && afterLight==0 && !Looping(),
                $"device on: {sounding} casting voice(s) sounding while Soul Drain is held, {afterHold} once its last clip has run out after the key is let go; {whileLit} while Mage's Light burns, {afterLight} after it is let go; nothing loops");
            // Pause with a voice sounding.
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Frames(3))yield return null;
            int before=Sounding();
            SettingsMenu.Live.Show(true);
            yield return null;
            foreach(var _ in Real(LongestCastClip()+.4f))yield return null;
            int pausedSounding=Sounding();bool listenerPaused=AudioListener.pause;
            SettingsMenu.Live.Show(false);
            foreach(var _ in Real(fire.castTime+1.5f))yield return null;
            Note($"paused {before} casting voice(s) into a Fireball wind-up: AudioListener.pause {listenerPaused}; {pausedSounding} still reported as playing {LongestCastClip()+.4f:F1} s into the pause (a paused listener holds voices, they resume with the game)");
            Ok(Time.timeScale>0 && (listenerPaused || pausedSounding==0),"paused: either the listener is paused (voices are held) or every casting voice has run out; none plays on through the pause");
        }
        Unpin();
        AudioCuePlayer.Played-=OnPlayed;
        hp.Invulnerable=false;
        SetUnityAudio(true);
    }
    static int Sounding()=>Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count(s=>s.isPlaying && s.clip && castKeys.Any(k=>s.clip.name.StartsWith(k)));
}
