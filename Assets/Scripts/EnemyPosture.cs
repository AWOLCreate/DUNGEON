using UnityEngine;

[System.Serializable]
public sealed class EnemyPosture
{
    public float maximum,parry,light,heavy,delay,rate,duration;
    public float Value {get;private set;}
    public float Until {get;private set;}
    float last,protectedUntil;
    public bool Broken=>Until>Time.time;
    public EnemyPosture(int tribe)
    {
        (maximum,parry,light,heavy,delay,rate,duration)=tribe switch {
            0=>(100f,25f,5f,15f,3f,8f,2.5f),1=>(120f,30f,5f,18f,2f,12f,2.2f),
            2=>(200f,40f,5f,20f,4f,7f,3.5f),_=>(260f,55f,6f,24f,5f,7f,3.8f)};
    }
    public void Tick()
    {
        if(Broken)return;
        if(Until>0){Value=0;Until=0;}
        if(Time.time>last+delay)Value=Mathf.Max(0,Value-rate*Time.deltaTime);
    }
    public bool Add(float amount,Vector3 point)
    {
        if(Broken || amount<=0 || Time.time<protectedUntil)return false;
        if(Until>0){Value=0;Until=0;}
        last=Time.time;
        Value=Mathf.Min(maximum,Value+amount);
        if(Value<maximum)return false;
        Until=Time.time+duration;
        protectedUntil=Until+.6f;
        AudioCuePlayer.Play("Fracture",point,Bus.Attacks,.73f);
        HuntCue.Burst(point,new Color(1,.67f,.12f),13);
        return true;
    }
    public bool Hit(CombatImpact hit)
    {
        if(!hit.source || !hit.source.TryGetComponent<CombatController>(out var c))return false;
        return Add((c.ComboIndex<0?heavy:light)*c.PostureScale*(hit.pressure>0?hit.pressure:1),hit.point);
    }
    // A finishing strike already on its way keeps the break open until it arrives, and no longer.
    // Wipes the meter and any break, for scripted moments such as a boss changing phase.
    public void Clear(){Value=0;Until=0;}
    public void Extend(float until)
    {
        if(!Broken || until<=Until)return;
        Until=until;protectedUntil=Until+.6f;
    }
    public void Meter(float x,float y,float width,bool debug=false)
    {
        var col=GUI.color;
        GUI.color=new Color(.12f,.08f,.05f);GUI.DrawTexture(new(x,y,width,5),Texture2D.whiteTexture);
        GUI.color=Broken?Color.white:Value>=maximum*.8f?new(1,.43f,.08f):new(1,.78f,.25f);
        GUI.DrawTexture(new(x,y,width*Value/maximum,5),Texture2D.whiteTexture);
        if(Broken || debug)GUI.Label(new(x,y+5,width,22),Broken?$"BROKEN    {Until-Time.time:F1}s":$"Posture   {Value:F0} / {maximum}");
        GUI.color=col;
    }
}
