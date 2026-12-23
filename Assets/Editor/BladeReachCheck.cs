using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// 2026-12-23, the person: the small blades made them stand extremely close. How far off a foe may stand and still be struck, for the
// small blades as they are and as they were (their old hit data laid over the item while the game runs), beside the iron sword.
//   Unity -batchmode -executeMethod BladeReachCheck.Run     prints "REACH results N checks, M failures"
// The distance is from the middle of the player to the near side of a post, before the blow: the step the blow takes is in it.
[InitializeOnLoad]
public static class BladeReachCheck
{
    const string Key="BladeReach.batch";
    static IEnumerator job;static int frame=-1,count,errors;
    static BladeReachCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);SessionState.SetString(Key,"run");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;if(Time.time<.55f)return;
        try{Time.captureDeltaTime=1/60f;if(Time.time>900)throw new TimeoutException();job??=Steps();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");EditorApplication.update-=Tick;Time.captureDeltaTime=0;
        Debug.Log($"REACH results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static void Check(bool ok,string what){count++;if(!ok)errors++;Debug.Log("REACH "+(ok?"PASS ":"FAIL ")+what);}
    static readonly Vector3 arena=new(0,.12f,-16);
    static IEnumerator Steps()
    {
        foreach(var n in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))n.enabled=false;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var c=p.GetComponent<CombatController>();var bag=p.GetComponent<Inventory>();p.GetComponent<Health>().ConfigureState(5000,5000,false);bag.bonusMaxWeight+=500;
        const float radius=.25f;
        var post=new GameObject("Post");post.AddComponent<CapsuleCollider>().height=2;post.GetComponent<CapsuleCollider>().radius=radius;
        var life=post.AddComponent<Health>();life.ConfigureState(1000000,1000000,false);
        void Place(float off){var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(arena,Quaternion.identity);cc.enabled=true;post.transform.position=arena+new Vector3(0,1,off+radius);Physics.SyncTransforms();}
        IEnumerable Seconds(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
        IEnumerable Free(){for(float until=Time.time+4;!c.CanInteract && Time.time<until;)yield return null;}
        bool hit=false;
        IEnumerable Blow(float off,bool heavy)
        {
            Place(off);c.RefillReserves();foreach(var _ in Free())yield return null;foreach(var _ in Seconds(.5f))yield return null;Place(off);yield return null;
            int before=life.CurrentHealth;hit=false;if(!c.Request(heavy)){Debug.Log("REACH note a blow was refused");yield break;}
            for(float until=Time.time+5;c.Attack!=null && Time.time<until;)yield return null;
            hit=life.CurrentHealth<before;
        }
        float far=0;
        IEnumerable Far(bool heavy)
        {
            float near=.35f,out_=2.6f;foreach(var _ in Blow(near,heavy))yield return null;
            if(!hit){far=0;yield break;}
            while(out_-near>.03f){float mid=(near+out_)*.5f;foreach(var _ in Blow(mid,heavy))yield return null;if(hit)near=mid;else out_=mid;}
            far=near;
        }
        var all=new[]{"Armory","Loadout"}.SelectMany(f=>Resources.LoadAll<ItemDefinition>(f)).Distinct().ToArray();
        var blades=new (string name,float end,float reach,float range)[]{("ArmoryIronSword",0,0,0),("ArmoryIronDagger",.32f,1.15f,1.15f),("Dirk",.32f,1.1f,1.1f),("Dagger",.36f,1.15f,1.15f),("ArmoryIronShortsword",.57f,1.3f,0)};
        float sword=0;var took=new List<string>();
        // How far off each blow of the string still lands: the hits the body's own movement gives it, one after another.
        IEnumerable Each(string name)
        {
            var most=new Dictionary<string,float>();
            for(float stand=.5f;stand<1.15f;stand+=.08f){foreach(var _ in Whole(stand))yield return null;foreach(var t in took){string clip=t.Split(' ')[0];if(!most.ContainsKey(clip))most[clip]=0;if(!t.EndsWith(" 0"))most[clip]=stand;}}
            Debug.Log($"REACH note {name}: each blow of its string lands from {string.Join(", ",most.Select(m=>$"{m.Key} {m.Value:0.00} m"))}");
        }
        // Every blow of the string lands, and from where it is struck.
        IEnumerable Whole(float stand)
        {
            took.Clear();Place(stand);c.RefillReserves();foreach(var _ in Free())yield return null;foreach(var _ in Seconds(.5f))yield return null;Place(stand);yield return null;
            int before=life.CurrentHealth;AttackDefinition at=null;float from=0;c.Request(false);
            float Gap()=>new Vector2(p.transform.position.x-post.transform.position.x,p.transform.position.z-post.transform.position.z).magnitude-radius;
            void Note(){if(at!=null)took.Add($"{at.clip} from {from:0.00} m {before-life.CurrentHealth}");}
            for(float until=Time.time+9;c.Attack!=null && Time.time<until;)
            {
                if(c.Attack!=at){Note();before=life.CurrentHealth;at=c.Attack;from=Gap();}
                if(!c.Buffered)c.Request(false);c.RestoreStamina(100);yield return null;
            }
            Note();
        }
        foreach(var b in blades)
        {
            var d=all.First(x=>x.name==b.name);bag.ClearItems();foreach(var _ in Seconds(.5f))yield return null;
            bag.AddItem(d.Create());var it=bag.items.First(i=>i.definition==d);
            for(float until=Time.time+5;!it.equipped && Time.time<until;){bag.Equip(bag.items.IndexOf(it),GearSlot.MainHand);yield return null;}
            foreach(var _ in Seconds(.8f))yield return null;
            var said=new List<string>();var now=new float[2];var was=new float[2];
            for(int h=0;h<2;h++){foreach(var _ in Far(h==1))yield return null;now[h]=far;}
            if(b.end==0){sword=now[0];Check(now[0]>0 && now[1]>0,$"{b.name}: light from {now[0]:0.00} m, heavy from {now[1]:0.00} m");foreach(var _ in Each(b.name))yield return null;continue;}
            // As it was.
            float end=d.sweepEnd,reach=d.reach;var moves=c.Style.combo.Append(c.Style.heavy).Append(c.Style.rushLight).Append(c.Style.rushHeavy).Concat(c.Style.moves).Where(a=>a!=null).Distinct().ToArray();var ranges=moves.Select(a=>a.range).ToArray();
            d.sweepEnd=b.end;d.reach=b.reach;if(b.range>0)foreach(var a in moves)a.range=b.range;
            for(int h=0;h<2;h++){foreach(var _ in Far(h==1))yield return null;was[h]=far;}
            d.sweepEnd=end;d.reach=reach;for(int i=0;i<moves.Length;i++)moves[i].range=ranges[i];
            Check(now[0]>was[0]+.05f && now[1]>was[1]+.05f && now[0]<=sword+.03f,$"{b.name}: light from {now[0]:0.00} m (was {was[0]:0.00}), heavy from {now[1]:0.00} m (was {was[1]:0.00}); the iron sword {sword:0.00}; blows {string.Join(" ",c.Style.combo.Select(a=>a.clip))}");
            foreach(var _ in Each(b.name))yield return null;
            foreach(float stand in new[]{.5f})
            {
                foreach(var _ in Whole(stand))yield return null;
                Check(took.Count>=c.Style.combo.Length && took.All(t=>!t.EndsWith(" 0")),$"{b.name}: the whole string lands from {stand:0.00} m ({string.Join(", ",took)})");
            }
        }
    }
}
