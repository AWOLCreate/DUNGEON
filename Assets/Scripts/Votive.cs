using System.Collections.Generic;
using UnityEngine;

// A Votive: a bell of jelly in the colours of the drowned windows, with a flame in it that is not a flame, adrift at the height
// of a man's face. It means no harm and comes to any light, and it stings whatever it touches. Over water the sting does not
// stop at whoever it touched: it runs through the whole basin. So does the last of it, when one is burst; and whatever is
// swimming there is stunned.
[RequireComponent(typeof(MonsterBrain))]
public sealed class Votive : MonoBehaviour
{
    public static readonly List<Votive> All=new();
    [Tooltip("How far a sting runs through water, and what it does there.")] public float reach=10;public int sting=14;
    public int Stings {get;private set;}
    public int Conducted {get;private set;}
    public bool Burst {get;private set;}
    MonsterBrain brain;MonsterStrike last;Light lamp;float glow,flare,seed;bool ready;
    void Awake(){brain=GetComponent<MonsterBrain>();All.Add(this);lamp=GetComponentInChildren<Light>();if(lamp){glow=lamp.intensity;LightLife.Skip.Add(lamp);}seed=Mathf.Abs(GetInstanceID())%97*.37f;}
    void OnDestroy(){All.Remove(this);if(brain && brain.Life!=null){brain.Life.Died-=Pop;brain.Life.Impact-=Struck;}}
    void Update()
    {
        if(!ready)
        {
            if(brain.Motion==null)return;
            ready=true;brain.Life.Died+=Pop;brain.Life.Impact+=Struck;if(brain.visual.GetComponentInChildren<TideSway>() is TideSway sway && sway)sway.Bind(brain.visual);
        }
        flare=Mathf.MoveTowards(flare,0,Time.deltaTime*2.2f);
        if(lamp)lamp.intensity=brain.Life.IsDead?Mathf.MoveTowards(lamp.intensity,0,Time.deltaTime*6):glow*(.8f+.25f*Mathf.Sin(Time.time*1.6f+seed))*(1+flare*2);
        if(brain.Life.IsDead)return;
        // Its own sting, the instant it lands, goes down into whatever water is under it.
        if(brain.Strike!=last){last=brain.Strike;stung=false;}
        if(last!=null && !stung && brain.AttackTime>=last.startup){stung=true;Stings++;Sting(sting);}
        if(brain.visual)brain.visual.transform.localPosition=Vector3.up*(.10f*Mathf.Sin(Time.time*1.1f+seed));
    }
    bool stung;
    void Struck(CombatImpact hit){flare=1;if(hit.source && hit.source.TryGetComponent<Health>(out var by) && (by.transform.position-transform.position).magnitude<2.2f && CathedralEcology.Depth(by.transform.position)>.1f)Sting(Mathf.CeilToInt(sting*.6f));}
    void Sting(int damage){flare=1.4f;AudioCuePlayer.Play("VotiveShock",transform.position+Vector3.up*brain.Aloft,Bus.Attacks,.5f,false,60);Conducted+=CathedralEcology.Conduct(transform.position,transform,damage,reach);}
    void Pop()
    {
        if(Burst)return;Burst=true;
        var at=transform.position+Vector3.up*brain.Aloft;SeaFoam.Splash(at,.5f,.3f,16,new Color(.7f,1,.95f,.8f));HuntCue.Burst(at,new Color(.6f,1,.95f),18);Sting(sting+6);
    }
}
