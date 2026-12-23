using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// 2026-12-23, the person: two ways of fighting with fist weapons. While the left hand holds nothing both fists fight; while it holds
// something only the right one does.
//   Unity -batchmode -executeMethod FistStyleCheck.Run     prints "FISTS results N checks, M failures"
// On the combat lab's player, against a post that only has health: which hand each blow is thrown with is measured on the body.
[InitializeOnLoad]
public static class FistStyleCheck
{
    const string Key="FistStyle.batch";
    static IEnumerator job;static int frame=-1,count,errors;
    static FistStyleCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    // The body at the middle of every blow of a string, from the front and the side: Logs/Combat/Fists.
    public static void Pictures(){SessionState.SetBool(Key+".shots",true);Run();}
    static bool shots;static string tag="";
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);SessionState.SetString(Key,"run");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;if(Time.time<.55f)return;
        try{Time.captureDeltaTime=1/60f;if(Time.time>400)throw new TimeoutException();job??=Steps();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");EditorApplication.update-=Tick;Time.captureDeltaTime=0;
        Debug.Log($"FISTS results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static void Check(bool ok,string what){count++;if(!ok)errors++;Debug.Log("FISTS "+(ok?"PASS ":"FAIL ")+what);}
    static ItemDefinition Def(string path){var d=Resources.Load<ItemDefinition>("Loadout/"+path);if(!d)d=Resources.Load<ItemDefinition>(path);if(!d)throw new Exception("missing "+path);return d;}
    static IEnumerable<AttackDefinition> All(CombatMoveset m)=>m.combo.Append(m.heavy).Append(m.rushLight).Append(m.rushHeavy).Concat(m.moves);
    static readonly Vector3 arena=new(0,.12f,-16);

    static IEnumerator Steps()
    {
        shots=SessionState.GetBool(Key+".shots",false);if(shots)System.IO.Directory.CreateDirectory("Logs/Combat/Fists");
        foreach(var n in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))n.enabled=false;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var c=p.GetComponent<CombatController>();var bag=p.GetComponent<Inventory>();p.GetComponent<Health>().ConfigureState(5000,5000,false);bag.bonusMaxWeight+=500;
        var body=p.GetComponentInChildren<Animator>();
        Transform B(HumanBodyBones b)=>body.GetBoneTransform(b);
        var chest=B(HumanBodyBones.Chest);var lHand=B(HumanBodyBones.LeftHand);var rHand=B(HumanBodyBones.RightHand);
        // Something with health to strike, chest high, an arm's length ahead.
        var post=new GameObject("Post");post.AddComponent<CapsuleCollider>().height=2;post.GetComponent<CapsuleCollider>().radius=.25f;
        var life=post.AddComponent<Health>();life.ConfigureState(100000,100000,false);
        void Place(){var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(arena,Quaternion.identity);cc.enabled=true;post.transform.position=arena+new Vector3(0,1,.8f);Physics.SyncTransforms();}
        IEnumerable Seconds(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
        IEnumerable Free(){for(float until=Time.time+4;!c.CanInteract && Time.time<until;)yield return null;}
        LootItemData Of(ItemDefinition d)=>bag.items.FirstOrDefault(i=>i.definition==d);
        IEnumerable Equip(ItemDefinition d,GearSlot s)
        {
            if(Of(d)==null)bag.AddItem(d.Create());if(s==GearSlot.OffHand)Of(d).offHand=true;
            for(float until=Time.time+5;!Of(d).equipped && Time.time<until;){bag.Equip(bag.items.IndexOf(Of(d)),s);yield return null;}
            foreach(var _ in Seconds(.6f))yield return null;
        }
        IEnumerable Unequip(ItemDefinition d){for(float until=Time.time+5;Of(d).equipped && Time.time<until;){bag.Unequip(bag.items.IndexOf(Of(d)));yield return null;}foreach(var _ in Seconds(.6f))yield return null;}
        // A whole string of blows: for each its id, the hand its data names, the hand the body puts forward as it lands, and what it took.
        var said=new List<(string id,bool left,bool seen,int took,bool armed)>();
        IEnumerable String(bool heavy=false)
        {
            said.Clear();Place();c.RefillReserves();foreach(var _ in Free())yield return null;Place();
            if(!c.Request(heavy))yield break;
            AttackDefinition now=null,shot=null;int before=life.CurrentHealth;float left=0,right=0;bool armed=false;
            void Close(){if(now!=null)said.Add((now.id,now.source==StrikeSource.LeftHand,left>right,before-life.CurrentHealth,armed));before=life.CurrentHealth;left=right=-9;armed=false;}
            left=right=-9;
            for(float until=Time.time+8;c.Attack!=null && Time.time<until;)
            {
                if(c.Attack!=now){Close();now=c.Attack;}
                if(!heavy && !c.Buffered)c.Request(false);
                c.RestoreStamina(100);
                if(c.Progress>=now.active.x && c.Progress<=now.active.y)
                {
                    left=Mathf.Max(left,Vector3.Dot(lHand.position-chest.position,p.transform.forward));right=Mathf.Max(right,Vector3.Dot(rHand.position-chest.position,p.transform.forward));
                    armed|=c.Contact.Armed(now);
                    if(shots && shot!=now && c.Progress>=(now.active.x+now.active.y)*.5f)
                    {
                        shot=now;var centre=p.transform.position+Vector3.up*1.15f;string n=$"Fists/{tag}_{said.Count}_{now.clip}";
                        CombatLabCheck.Capture(p.playerCamera,n+"_front",centre,p.transform.eulerAngles.y+150,.85f);CombatLabCheck.Capture(p.playerCamera,n+"_side",centre,p.transform.eulerAngles.y+(now.source==StrikeSource.LeftHand?90:-90),.85f);
                    }
                }
                yield return null;
            }
            Close();
        }
        string Told()=>string.Join(", ",said.Select(s=>$"{s.id} {(s.left?"left":"right")}{(s.left==s.seen?"":" (the body throws the other)")} {s.took}"));

        var weapons=new (string name,ItemDefinition item,string free,string held)[]{("Iron Cestus",Def("Fist/Cestus"),"MovesFistBoth","MovesFist"),("Iron Claws",Def("Fist/Claws"),"MovesClawsBoth","MovesClaws"),
            ("Runic Gauntlet",Def("Conduits/ConduitGauntlet"),"Boxing","BoxingRight"),("bare fists",null,"Boxing","BoxingRight")};
        var others=new[]{Def("Torch"),Def("Armory/ArmoryWoodenShield"),Def("Conduits/ConduitTalisman")};
        foreach(var w in weapons)
        {
            bag.ClearItems();foreach(var _ in Seconds(.5f))yield return null;
            if(w.item)foreach(var _ in Equip(w.item,GearSlot.MainHand))yield return null;
            tag=w.name.Replace(" ","")+"_free";string style=c.Style.name;var both=c.Style;float wear=w.item?Of(w.item).wear:0;
            foreach(var _ in String())yield return null;
            bool turns=said.Count==c.Style.combo.Length;for(int i=1;i<said.Count;i++)turns&=said[i].left!=said[i-1].left;
            Check(style==w.free && turns && said.Any(s=>s.left),$"{w.name}, left hand free: both fists strike in turn ({style}: {Told()})");
            Check(said.All(s=>s.left==s.seen),$"{w.name}: the body throws each of them with the hand the blow is read from");
            Check(said.All(s=>s.took>0),$"{w.name}: every one of them lands ({string.Join(" ",said.Select(s=>s.took))})");
            if(w.item && w.item.conduit==ConduitKind.None)Check(said.All(s=>s.armed),$"{w.name}: the left blows land with the weapon on the left fist (wear taken {wear:0.0} to {Of(w.item).wear:0.0})");
            foreach(var _ in String(true))yield return null;Check(said.Count==1 && said[0].took>0,$"{w.name}: the heavy blow lands ({Told()})");
            foreach(var o in others)
            {
                foreach(var _ in Equip(o,GearSlot.OffHand))yield return null;
                // A shield with nothing in the other hand may be raised in both: that is its own set.
                if(c.Braced){foreach(var _ in Unequip(o))yield return null;Debug.Log($"FISTS note {w.name} with {o.name}: held in both hands, its own set");continue;}
                tag=w.name.Replace(" ","")+"_"+o.name;var one=c.Style;bool on=Of(o).equipped;
                foreach(var _ in String())yield return null;
                Check(on && one.name==w.held && said.Count==one.combo.Length && said.All(s=>!s.left && !s.seen && s.took>0) && All(one).All(a=>a.source!=StrikeSource.LeftHand),
                    $"{w.name} with {o.name} in the left hand: only the right fist strikes ({one.name}: {Told()}; of {All(one).Count()} blows {All(one).Count(a=>a.source==StrikeSource.LeftHand)} use the left)");
                if(o==others[0] && w.item && w.item.conduit==ConduitKind.None)
                {
                    float D(CombatMoveset m)=>m.combo.Sum(a=>a.damageScale)/m.combo.Sum(a=>a.duration);float S(CombatMoveset m)=>m.combo.Sum(a=>a.damageScale)/m.combo.Sum(a=>a.stamina);
                    Check(Mathf.Abs(D(both)/D(one)-1)<.01f && Mathf.Abs(S(both)/S(one)-1)<.01f,$"{w.name}: both ways hurt as much for the time ({D(both):0.00}, {D(one):0.00}) and the stamina ({S(both):0.000}, {S(one):0.000})");
                }
                foreach(var _ in Unequip(o))yield return null;
                Check(c.Style==both,$"{w.name}: with {o.name} put away both fists fight again ({c.Style.name})");
            }
        }
        // Taken up in the middle of a blow.
        bag.ClearItems();foreach(var _ in Seconds(.5f))yield return null;
        foreach(var _ in Equip(weapons[0].item,GearSlot.MainHand))yield return null;
        bag.AddItem(others[0].Create());Of(others[0]).offHand=true;Place();c.Request(false);
        for(float until=Time.time+3;!Of(others[0]).equipped && Time.time<until;){bag.Equip(bag.items.IndexOf(Of(others[0])),GearSlot.OffHand);yield return null;}
        foreach(var _ in Free())yield return null;
        Check(c.Style.name=="MovesFist" && c.CanInteract,$"a torch asked for during a blow: taken, and the right fist fights on ({c.Style.name})");
    }
}
