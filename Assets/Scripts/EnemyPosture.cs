using UnityEngine;

[System.Serializable]
public sealed class EnemyPosture
{
    public float maximum,parry,light,heavy,delay,rate,duration;
    public float Value {get;private set;}
    public float Until {get;private set;}
    float last,protectedUntil,eased;
    // A creature that was just broken braces: each recent break makes pressure count for less, and one is forgiven
    // every `forgive` seconds without another. `respite` is how long it holds its attacks after getting back up.
    public float brace=.35f,forgive=14,respite=.9f;
    public int Breaks {get;private set;}
    // Any creature's posture breaking, where it broke (equipment set bonuses answer it).
    public static event System.Action<Vector3> Fractured;
    public int Recent {get;private set;}
    public float Give=>1/(1+brace*Recent);
    public bool Broken=>Until>Time.time;
    public EnemyPosture(int tribe)
    {
        (maximum,parry,light,heavy,delay,rate,duration)=tribe switch {
            0=>(100f,25f,5f,15f,3f,8f,2.5f),1=>(120f,30f,5f,18f,2f,12f,2.2f),
            2=>(200f,40f,5f,20f,4f,7f,3.5f),3=>(240f,45f,5f,20f,4.5f,7f,3.2f),4=>(140f,32f,5f,18f,2.5f,10f,2.4f),
            6=>(160f,34f,5f,18f,2.5f,10f,2.6f),7=>(180f,38f,6f,20f,3.5f,8f,3f),
            // The Drowned Cathedral: Relicback, Penitent, Sluice Eel, Vigil Saint, Votive; and what is in the Vigil Saint.
            15=>(90f,30f,6f,18f,2.5f,10f,2.4f),16=>(110f,28f,5f,16f,3f,8f,3f),17=>(130f,34f,5f,18f,2.5f,11f,2.4f),18=>(230f,45f,4f,22f,5f,6f,3.6f),19=>(60f,30f,8f,20f,2f,12f,2f),20=>(170f,36f,5f,20f,3f,9f,2.8f),_=>(260f,55f,6f,24f,5f,7f,3.8f)};
        respite=tribe switch {0=>.9f,1=>.7f,2=>1.2f,_=>1f};
    }
    public void Tick()
    {
        if(Broken)return;
        if(Until>0){Value=0;Until=0;}
        if(Time.time>last+delay)Value=Mathf.Max(0,Value-rate*Time.deltaTime);
        if(Recent>0 && Time.time>=eased){Recent--;eased=Time.time+forgive;}
    }
    // Pressure from a fight: a guard, a deflection or a blow. A braced creature takes less of it.
    public bool Press(float amount,Vector3 point)=>Add(amount*Give,point);
    public bool Add(float amount,Vector3 point)
    {
        if(Broken || amount<=0 || Time.time<protectedUntil)return false;
        if(Until>0){Value=0;Until=0;}
        last=Time.time;
        Value=Mathf.Min(maximum,Value+amount);
        if(Value<maximum)return false;
        Until=Time.time+duration;
        protectedUntil=Until+.6f;
        Breaks++;Recent++;eased=Until+forgive;
        Fractured?.Invoke(point);
        AudioCuePlayer.Play("Fracture",point,Bus.Attacks,.73f);
        HuntCue.Burst(point,new Color(1,.67f,.12f),13);
        return true;
    }
    public bool Hit(CombatImpact hit)
    {
        if(!hit.source || !hit.source.TryGetComponent<CombatController>(out var c))return false;
        return Press((c.ComboIndex<0?heavy:light)*c.PostureScale*(hit.pressure>0?hit.pressure:1),hit.point);
    }
    // A finishing strike already on its way keeps the break open until it arrives, and no longer.
    // Wipes the meter and any break, for scripted moments such as a boss changing phase.
    public void Clear(){Value=0;Until=0;}
    public void Extend(float until)
    {
        if(!Broken || until<=Until)return;
        Until=until;protectedUntil=Until+.6f;eased=Until+forgive;
    }
    // Gives back time a finishing strike held (sections 19-20): never earlier than now, never later than it already is.
    public void Shorten(float until)
    {
        if(!Broken || until>=Until)return;
        Until=Mathf.Max(Time.time+.01f,until);protectedUntil=Until+.6f;eased=Until+forgive;
    }
    public void Meter(float x,float y,float width,bool debug=false)
    {
        var col=GUI.color;
        GUI.color=new Color(.12f,.08f,.05f);GUI.DrawTexture(new(x,y,width,5),Texture2D.whiteTexture);
        GUI.color=Broken?new Color(.42f,.38f,.33f):Value>=maximum*.8f?new(1,.43f,.08f):new(1,.78f,.25f);
        GUI.DrawTexture(new(x,y,width*Value/maximum,5),Texture2D.whiteTexture);
        // Section 22: no words over a creature. A broken meter stays full and drains with the time the opening has left.
        if(Broken){GUI.color=new Color(1,.95f,.86f);GUI.DrawTexture(new(x,y,width*Mathf.Clamp01((Until-Time.time)/Mathf.Max(.1f,duration)),5),Texture2D.whiteTexture);}
        if(debug)GUI.Label(new(x,y+5,width,22),Broken?$"broken {Until-Time.time:F1}s":$"Posture   {Value:F0} / {maximum}");
        GUI.color=col;
    }
}
