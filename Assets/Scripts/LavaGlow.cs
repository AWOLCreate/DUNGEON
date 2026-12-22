using UnityEngine;

// The fire in it: an overlay that is drawn over every place where it is open (Resources/Shaders/Lava), and a lamp in its breast. This only says how hot, and
// keeps the beat: quicker the hotter it is, and never a beat dropped when that changes.
public sealed class LavaGlow : MonoBehaviour
{
    public Renderer[] skins={};public Light lamp;
    [Tooltip("How hot it is at rest; what a flare adds; beats a second, at rest and in a rage.")] public float rest=1,flares=.95f,slow=.85f,quick=2.1f,shines=1.5f;
    public float Flare {get;set;}
    public float Heat {get;private set;}
    float phase,dying=-1,span=1,now=1;static MaterialPropertyBlock block;
    static readonly int heat=Shader.PropertyToID("_Heat"),beat=Shader.PropertyToID("_Beat"),shift=Shader.PropertyToID("_Phase");
    void Awake(){if(lamp)LightLife.Skip.Add(lamp);}
    // It goes black from the outside in, and does not catch again.
    public void Die(float seconds){if(dying>=0)return;dying=Time.time;span=Mathf.Max(.1f,seconds);}
    void LateUpdate()
    {
        float out_=dying<0?1:Mathf.Clamp01(1-(Time.time-dying)/span);now=Mathf.MoveTowards(now,rest+flares*Flare,Time.deltaTime*6);Heat=now*out_*out_;
        phase=(phase+Time.deltaTime*Mathf.Lerp(slow,quick,Mathf.Clamp01(Flare)))%1;
        block??=new MaterialPropertyBlock();
        foreach(var r in skins)if(r && r.enabled){r.GetPropertyBlock(block);block.SetFloat(heat,Heat);block.SetFloat(beat,0);block.SetFloat(shift,phase);r.SetPropertyBlock(block);}
        // Two strokes and a rest, as a heart has them.
        float a=phase*7,b=(phase-.16f)*7,pulse=Mathf.Exp(-a*a)+.6f*Mathf.Exp(-b*b);
        if(lamp)lamp.intensity=shines*Heat*(.72f+.42f*pulse+.10f*Mathf.PerlinNoise(Time.time*7,transform.position.x));
    }
}
