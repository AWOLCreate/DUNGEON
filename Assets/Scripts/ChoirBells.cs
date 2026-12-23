using System.Collections.Generic;
using UnityEngine;

// The Fallen Belfry's riddle (CathedralRooms). Four bells still hang in what came down, no two alike, and a shrine stands shut
// among them with four lamps on it. Put a hand to the shrine and the bells answer: four strokes, each bell lit as it sounds.
// Ring them back in that order and the lamps burn one after another; at the fourth the doors sink and it is open for good.
// Ring one out of turn and it cracks, the lamps go out, and whatever is near has heard it. It may be heard again as often as
// anybody likes. What order they sound in is the seed's, so it is the same after a reload.
public sealed class ChoirBells : MonoBehaviour
{
    public const string Room="Fallen Belfry";
    public const int Strokes=4;
    // Sizes from the great one down, and the note each gives against the first: a plain chord, low.
    public static readonly float[] Sizes={1,.88f,.77f,.67f},Notes={1,1.1892f,1.4983f,1.7818f};
    public static readonly List<ChoirBells> All=new();
    public readonly List<ChoirBell> Bells=new();
    public ChoirShrine shrine;public TreasureChest ark;
    public int[] Phrase {get;private set;}
    public int Done {get;private set;}
    public int Wrong {get;private set;}
    public bool Solved {get;private set;}
    public bool Sounding=>playing>=0;
    Transform door;readonly GameObject[] lamps=new GameObject[Strokes];Light glow;int playing=-1;float next,sunk,fade;
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    public static int[] Of(KistaPlan plan,int room)
    {
        var rng=new System.Random(CathedralPlan.Seed(plan,room,53));rng.Next();var p=new int[Strokes];
        // Never the same bell twice running, and never fewer than three of them.
        do for(int k=0;k<Strokes;k++)do p[k]=rng.Next(4);while(k>0 && p[k]==p[k-1]);
        while(new HashSet<int>(p).Count<3);
        return p;
    }
    public static ChoirBells Hang(KistaWorld world,Transform floor,int room,CathedralShape shape)
    {
        var id=world.plan.rooms[room].id;Transform At(string name,Vector3 at,Quaternion turn)
        {
            var o=new GameObject(id+name).transform;o.SetParent(world.transform,true);o.SetPositionAndRotation(floor.TransformPoint(at),floor.rotation*turn);
            o.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;return o;
        }
        var stand=shape.blocks.Find(b=>b.key=="Ark");if(stand.key==null)return null;
        var root=At(".choir",stand.at,Quaternion.Euler(0,stand.yaw,0));var c=root.gameObject.AddComponent<ChoirBells>();c.Phrase=Of(world.plan,room);
        int n=0;
        foreach(var b in shape.blocks)
        {
            if(b.key!="BellFrame" || n>=4)continue;
            // Which of them is the great one is the room's own luck.
            int note=(n+(c.Phrase[0]+c.Phrase[1]*3)%4)%4;
            var hold=At(".bell"+n,b.at,Quaternion.Euler(0,b.yaw,0));var box=hold.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,1.4f,0);box.size=new Vector3(2.44f,2.8f,1.1f);
            var pivot=new GameObject("Bell").transform;pivot.SetParent(hold,false);pivot.localPosition=new Vector3(0,2.36f,0);pivot.localScale=Vector3.one*Sizes[note]*1.12f;
            var bronze=new GameObject("Bronze").transform;bronze.SetParent(pivot,false);bronze.localPosition=new Vector3(0,-.12f,0);world.Part("ChoirBell",bronze);
            var tongue=new GameObject("Clapper").transform;tongue.SetParent(bronze,false);tongue.localPosition=Vector3.zero;world.Part("Clapper",tongue);
            var bell=hold.gameObject.AddComponent<ChoirBell>();bell.id=id+".bell"+n;bell.title="bell";bell.holdSeconds=.25f;bell.range=2.9f;bell.note=note;bell.choir=c;bell.swing=pivot;bell.tongue=tongue;
            var l=new GameObject("Glow").AddComponent<Light>();l.transform.SetParent(hold,false);l.transform.localPosition=new Vector3(0,1.5f,.9f);l.type=LightType.Point;l.color=new Color(1,.74f,.40f);l.range=6;l.intensity=0;l.shadows=LightShadows.None;l.enabled=false;bell.glow=l;
            c.Bells.Add(bell);n++;
        }
        c.door=new GameObject("Doors").transform;c.door.SetParent(root,false);c.door.localPosition=new Vector3(0,.87f,.41f);world.Part("ArkDoor",c.door);
        for(int k=0;k<Strokes;k++){var l=new GameObject("Lamp "+k).transform;l.SetParent(root,false);l.localPosition=new Vector3(-.6f+k*.4f,1.735f,.30f);world.Part("ArkLamp",l);l.gameObject.SetActive(false);c.lamps[k]=l.gameObject;}
        c.glow=new GameObject("Glow").AddComponent<Light>();c.glow.transform.SetParent(root,false);c.glow.transform.localPosition=new Vector3(0,1.95f,.75f);c.glow.type=LightType.Point;c.glow.color=new Color(1,.72f,.38f);c.glow.range=6;c.glow.intensity=0;c.glow.shadows=LightShadows.None;
        // The shrine itself: while it is shut a hand on it asks for the phrase; open, it is a chest like another.
        var face=new GameObject(id+".shrine").transform;face.SetParent(root,false);face.localPosition=new Vector3(0,0,.05f);
        var hull=face.gameObject.AddComponent<BoxCollider>();hull.center=new Vector3(0,.9f,0);hull.size=new Vector3(2.12f,1.8f,1.3f);
        c.shrine=face.gameObject.AddComponent<ChoirShrine>();c.shrine.id=id+".shrine";c.shrine.title="shrine";c.shrine.choir=c;c.shrine.holdSeconds=.4f;c.shrine.range=3;
        c.ark=root.gameObject.AddComponent<TreasureChest>();c.ark.id=id+".ark";c.ark.title="shrine";c.ark.holdSeconds=.9f;c.ark.range=3;c.ark.held=()=>c.Solved?null:"Shut";
        var rng=new System.Random(CathedralPlan.Seed(world.plan,room,59));rng.Next();
        // It always keeps a piece of the Tidewarden's harness, and more of the sea's own than any other box down here.
        CathedralWays.Fill(c.ark,world,room,59,4,1);
        DungeonFixtures.Recall(c.shrine);DungeonFixtures.Recall(c.ark);
        return c;
    }
    // The phrase from the start. Asking again while it sounds does nothing.
    public void Ask(){if(Solved || Sounding)return;Clear();playing=0;next=Time.time+.5f;}
    void Clear(){Done=0;foreach(var l in lamps)if(l)l.SetActive(false);}
    public void Rung(ChoirBell bell)
    {
        if(Solved || Sounding)return;
        if(bell.note!=Phrase[Done])
        {
            Wrong++;bool had=Done>0;Clear();
            // Its own first stroke may be the start of a new try.
            if(had && bell.note==Phrase[0]){Lamp();return;}
            AudioCuePlayer.Play("BellCrack",bell.swing.position,Bus.Environment,.45f);Stimulus.Emit(bell.transform.position+Vector3.up,bell.transform,NoiseKind.Mechanism,40);return;
        }
        Lamp();
        if(Done<Strokes)return;
        Open(false);shrine.solved=true;DungeonFixtures.Remember(shrine);
        AudioCuePlayer.Play("ArkOpen",transform.position+Vector3.up,Bus.Environment,.6f);FxWorks.Chest(transform,true);
    }
    void Lamp(){if(Done<Strokes && lamps[Done]){lamps[Done].SetActive(true);}Done++;}
    internal void Open(bool at){Solved=true;Done=Strokes;foreach(var l in lamps)if(l)l.SetActive(true);if(at)sunk=1;shrine.gameObject.SetActive(false);
        // The hand now meets the shrine itself.
        var hull=gameObject.AddComponent<BoxCollider>();hull.center=new Vector3(0,.9f,.05f);hull.size=new Vector3(2.12f,1.8f,1.3f);}
    void Update()
    {
        if(playing>=0 && Time.time>=next)
        {
            if(playing>=Strokes)playing=-1;
            else{var b=Bells.Find(x=>x.note==Phrase[playing]);if(b)b.Sound(.8f);playing++;next=Time.time+(playing<Strokes?1.05f:.7f);}
        }
        if(glow){glow.intensity=Mathf.MoveTowards(glow.intensity,Done*.45f,Time.deltaTime*1.5f);glow.enabled=glow.intensity>.02f;}
        if(Solved && sunk<1){sunk=Mathf.MoveTowards(sunk,1,Time.deltaTime/2.4f);}
        if(door)door.localPosition=new Vector3(0,.87f-1.0f*Mathf.SmoothStep(0,1,sunk),.41f);
    }
}

public sealed class ChoirBell : Interactable
{
    public int note;public ChoirBells choir;public Transform swing,tongue;public Light glow;
    public int Strokes {get;private set;}
    float struck=-9;
    public override string Verb(PlayerAttack who)=>note==0?"Ring the great bell":note==3?"Ring the smallest bell":"Ring the bell";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!base.Usable(who,out why))return false;
        if(choir && choir.Sounding){why="Listen";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who){Sound(1);Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Mechanism,18);if(choir)choir.Rung(this);}
    public void Sound(float gain)
    {
        Strokes++;struck=Time.time;var s=AudioCuePlayer.Play("ChoirBell",swing?swing.position+Vector3.down:transform.position,Bus.Environment,.55f*gain);if(s)s.pitch=ChoirBells.Notes[note];
    }
    void Update()
    {
        float t=Time.time-struck;bool on=t<4;float k=on?Mathf.Exp(-t*.9f):0;
        if(swing)swing.localRotation=Quaternion.Euler(k*13*Mathf.Sin(t*3.4f),0,0);
        if(tongue)tongue.localRotation=Quaternion.Euler(k*-16*Mathf.Sin(t*3.4f+.5f),0,0);
        if(glow){glow.enabled=on;glow.intensity=2.6f*Mathf.Exp(-t*1.8f)*Mathf.Clamp01(t*14);}
    }
}

public sealed class ChoirShrine : Interactable
{
    public ChoirBells choir;public bool solved;
    public override string Verb(PlayerAttack who)=>"Lay a hand on the shrine";
    public override string Clue=>choir && choir.Sounding?"":"Four lamps, none lit. Four bells hang round it";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!base.Usable(who,out why))return false;
        if(choir && choir.Sounding){why="Listen";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who)=>choir.Ask();
    public override int State=>solved?1:0;
    public override void Restore(int state){solved=state!=0;if(solved)choir.Open(true);}
}
