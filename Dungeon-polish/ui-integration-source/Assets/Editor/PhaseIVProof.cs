using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using Unity.Collections;
using Object=UnityEngine.Object;

public static partial class PhaseIIITest
{
    public static void Sound()=>Begin("sound",PhaseIIIBuild.Court);
    public static void Angles()=>Begin("angles",PhaseIIIBuild.Court);

    static void EmptyHall()
    {
        foreach(var actor in Pack())actor.gameObject.SetActive(false);
        foreach(var nest in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))nest.enabled=false;
    }
    static void PlacePlayer(Vector3 pos,float angle=0)
    {
        var ctrl=p.GetComponent<CharacterController>();
        ctrl.enabled=false;
        p.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,angle,0));
        ctrl.enabled=true;
    }
    static IEnumerator SoundRun()
    {
        EmptyHall();
        var mixer=Resources.Load<AudioMixer>("Resonance/Dungeon");
        foreach(Bus channel in System.Enum.GetValues(typeof(Bus)))
        {
            string key=channel.ToString();
            Check(mixer.FindMatchingGroups(key).Any(x=>x.name==key) && mixer.GetFloat(key,out float f) && f<=.01f,"route "+key);
        }
        var clips=Resources.LoadAll<AudioClip>("Resonance");
        var expected=UnityEditor.AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Resources/Resonance"})
            .Select(UnityEditor.AssetDatabase.GUIDToAssetPath).ToHashSet();
        Check(expected.Count>=313 && clips.Length==expected.Count && clips.All(a=>a.loadState==AudioDataLoadState.Loaded &&
            expected.Remove(UnityEditor.AssetDatabase.GetAssetPath(a))),"bank "+clips.Length);
        var traces=new List<string>();
        var steps=new HashSet<string>();
        int bad=0;
        void Record(string key,Bus bus,AudioSource source)
        {
            traces.Add(key);
            if(bus==Bus.Movement)steps.Add(key);
            if(source.outputAudioMixerGroup.name!=bus.ToString() || (bus==Bus.UI || bus==Bus.Ambience)!=(source.spatialBlend==0))bad++;
        }
        AudioCuePlayer.Played+=Record;
        var motor=p.GetComponent<StarterAssets.FirstPersonController>();
        var input=p.GetComponent<StarterAssets.StarterAssetsInputs>();
        PlacePlayer(new Vector3(-10,.16f,-11));
        for(int i=0;i<12;i++)yield return null;
        bool recording=AudioRenderer.Start();
        var pcm=new List<float>();
        void Capture()
        {
            if(!recording)return;
            int n=AudioRenderer.GetSampleCountForCaptureFrame();
            if(n<1)return;
            using var temp=new NativeArray<float>(2*n,Allocator.Temp);
            if(AudioRenderer.Render(temp))pcm.AddRange(temp.ToArray());
        }
        input.MoveInput(Vector2.up);
        for(int i=0;i<175 && p.transform.position.z<6.1f;i++){Capture();yield return null;}
        input.MoveInput(Vector2.zero);
        for(int i=0;i<15;i++){Capture();yield return null;}
        foreach(string surface in System.Enum.GetNames(typeof(SurfaceSound.Surface)))Check(steps.Contains(surface),"step "+surface);
        var panel=p.GetComponent<InventoryPanel>();
        panel.Toggle();
        for(int i=0;i<14;i++){Capture();yield return null;}
        panel.Close();
        Check(traces.Contains("PackOpen") && traces.Contains("PackClose"),"inventory");
        input.MoveInput(Vector2.down);
        input.SprintInput(true);
        for(int i=0;i<23;i++){Capture();yield return null;}
        motor.CrouchInput(true);
        for(int i=0;i<33;i++){Capture();yield return null;}
        motor.CrouchInput(false);
        input.MoveInput(Vector2.zero);
        input.SprintInput(false);
        for(int i=0;i<22;i++){Capture();yield return null;}
        Check(traces.Contains("Slide") && !Object.FindObjectsByType<AudioSource>().Any(a=>a.isPlaying && a.loop && a.clip.name.Contains("Slide")),"slide ended");
        input.JumpInput(true);
        yield return null;
        input.JumpInput(false);
        for(int i=0;i<48;i++){Capture();yield return null;}
        Check(traces.Contains("Jump") && traces.Contains("Land"),"jump land");
        Check(c.Guard(true),"empty parry");
        for(int i=0;i<26;i++){Capture();yield return null;}
        Check(!traces.Contains("Palm") && traces.Contains("Brace"),"no false positive");
        c.Guard(false);
        Check(c.Request(false),"miss");
        for(int i=0;i<22;i++){Capture();yield return null;}
        Check(traces.Contains("Jab") && !traces.Contains("Punch"),"air only");
        Debug.Log("IV action bus "+string.Join(" ",traces));
        if(recording)
        {
            AudioRenderer.Stop();
            float peak=pcm.Count==0?0:pcm.Max(x=>Mathf.Abs(x));
            Debug.Log($"IV stereo peak {peak} samples {pcm.Count} rate {AudioSettings.outputSampleRate}");
            Check(peak>.003f && peak<1,"signal");
            SaveMix(pcm,"Feedback");
        }
        var at=p.transform.position;
        var first=AudioCuePlayer.Play("Grass",at,Bus.Movement);
        var clip=first.clip;
        Check(!AudioCuePlayer.Play("Grass",at,Bus.Movement),"debounce");
        for(int i=0;i<5;i++)yield return null;
        Check(AudioCuePlayer.Play("Grass",at,Bus.Movement).clip!=clip,"variation");
        var unique=clips.Select(a=>a.name.Split('_')[0]).Distinct().ToArray();
        foreach(var key in unique)AudioCuePlayer.Play(key,at,Bus.World,.012f,false,192);
        var critical=AudioCuePlayer.Play("Steel",at+Vector3.right,Bus.Combat,.3f,false,12);
        Check(critical && AudioCuePlayer.Peak==32 && bad==0,"pool priority and routing "+AudioCuePlayer.Peak+" bad "+bad);
        AudioCuePlayer.Played-=Record;
    }
    static void SaveMix(List<float> pcm,string name)
    {
        using var file=new BinaryWriter(File.Create("Logs/Combat/Hunt/"+name+".wav"));
        void Tag(string value)=>file.Write(System.Text.Encoding.ASCII.GetBytes(value));
        Tag("RIFF");file.Write(36+pcm.Count*2);Tag("WAVEfmt ");file.Write(16);file.Write((short)1);
        file.Write((short)2);file.Write(AudioSettings.outputSampleRate);file.Write(4*AudioSettings.outputSampleRate);
        file.Write((short)4);file.Write((short)16);Tag("data");file.Write(2*pcm.Count);
        foreach(float sample in pcm)file.Write((short)(32767*Mathf.Clamp(sample,-1,1)));
    }
    static IEnumerator AngleRun()
    {
        EmptyHall();
        var look=p.playerCamera.transform.parent;
        var cam=p.GetComponent<ThirdPersonAnimationTest>();
        Check(bag.Collect(Items().First(x=>x.definition && x.definition.weapon==WeaponClass.Sword)),"collect");
        int hits=0;
        c.Hit+=(h,d)=>hits++;
        var barrier=GameObject.CreatePrimitive(PrimitiveType.Cube);
        barrier.transform.localScale=new Vector3(3,3,.075f);
        barrier.SetActive(false);
        foreach(bool blade in new[]{false,true})
        {
            if(blade)Check(bag.Equip(0,GearSlot.MainHand),"draw");
            foreach(string test in new[]{"low","side","wall","high miss","heavy","combo","upstairs","downstairs","ramp"})
            {
                cam.SetThirdPerson(test!="low" && test!="heavy");
                var pos=new Vector3(0,.14f,-5);
                float distance=blade?1.65f:1.26f;
                float yaw=0,height=0,angle=test=="high miss"?-36:35;
                if(test=="upstairs"){pos=new Vector3(9.85f,.2f,-5.55f);height=.42f;angle=14;}
                if(test=="downstairs"){pos=new Vector3(9.85f,.8f,-2.8f);height=.42f;angle=52;yaw=180;}
                if(test=="ramp"){pos=new Vector3(9.85f,.21f,3.4f);height=.28f;angle=22;yaw=180;}
                PlacePlayer(pos,yaw);
                look.localRotation=Quaternion.Euler(angle,0,0);
                for(int i=0;i<16;i++)yield return null;
                if(test=="low")
                {
                    look.localRotation=Quaternion.identity;
                    yield return null;
                    CombatLabCheck.Capture(p.playerCamera,blade?"Hunt/LevelSword":"Hunt/LevelHands",Vector3.zero,999,1);
                    look.localRotation=Quaternion.Euler(angle,0,0);
                    yield return null;
                }
                if(test=="low")CombatLabCheck.Capture(p.playerCamera,blade?"Hunt/Ready":"Hunt/Relaxed",Vector3.zero,999,1);
                var axis=test=="side"?Vector3.right:p.transform.forward;
                var target=p.transform.position+axis*distance;
                target.y=height;
                mob=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Hound").prefab,target,Quaternion.LookRotation(-axis)).GetComponent<MonsterBrain>();
                yield return null;
                mob.enabled=false;
                barrier.transform.position=pos+axis*.32f+Vector3.up;
                barrier.SetActive(test=="wall");
                Physics.SyncTransforms();
                int before=hits;
                var rotation=p.playerCamera.transform.rotation;
                Check(c.Request(test=="heavy"),"start "+test);
                int links=0;
                bool stable=true;
                while(c.Attack!=null)
                {
                    if(test=="combo" && !c.Buffered && c.Request(false))links++;
                    if(Quaternion.Angle(rotation,p.playerCamera.transform.rotation)>.05f)stable=false;
                    if(test=="downstairs" && c.Progress>=.45f && c.Progress<.51f)Snap(blade?"DownSword":"DownJab");
                    if(c.Progress>=.45f && c.Progress<.5f && test=="low")
                        CombatLabCheck.Capture(p.playerCamera,blade?"Hunt/FPSBlade":"Hunt/FPSJab",Vector3.zero,999,1);
                    yield return null;
                }
                bool miss=test=="wall" || test=="side" || test=="high miss";
                Check(stable && (miss?hits==before:hits>before) && hits-before<=links+1 && (test!="combo" || links==(blade?2:3)),
                    $"{test} blade={blade} hits={hits-before} chained={links} camera={stable}");
                mob.gameObject.SetActive(false);
                barrier.SetActive(false);
            }
        }
    }
}
