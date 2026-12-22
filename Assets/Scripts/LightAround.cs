using UnityEngine;
using UnityEngine.Rendering;

// The light that comes from all round, with a direction in it. Unity's own three colours (above, round about, below) light a
// body the same on every side, so nobody had a shaded front. This lays the three as one probe and leans it: the side turned to
// the sun, the moon or a hall's windows gets more of the sky's light and the far side less, the sum staying what it was.
public static class LightAround
{
    static bool ready;static float plain,odd,pole,side;
    static readonly Vector3[] way=new Vector3[2];static readonly Color[] seen=new Color[2];
    static SphericalHarmonicsL2 One(Vector3 d,Color c){var s=new SphericalHarmonicsL2();s.AddDirectionalLight(d,c,1);return s;}
    static void Measure(SphericalHarmonicsL2 s,Vector3 a,Vector3 b,out float at,out float across){way[0]=a;way[1]=b;s.Evaluate(way,seen);at=seen[0].r;across=seen[1].r;}
    // What one unit of each building stone gives, read back from Unity once instead of trusting a constant.
    static void Ready()
    {
        if(ready)return;ready=true;
        var s=new SphericalHarmonicsL2();s.AddAmbientLight(Color.white);Measure(s,Vector3.up,Vector3.right,out plain,out _);
        Measure(One(Vector3.up,Color.white)+One(Vector3.down,Color.white),Vector3.up,Vector3.right,out pole,out side);
        Measure(One(Vector3.up,Color.white)+One(Vector3.down,Color.white)*-1f,Vector3.up,Vector3.right,out odd,out _);
    }
    static SphericalHarmonicsL2 Odd(Vector3 d,Color c)=>One(d,c)+One(-d,c)*-1f;
    // Linear colours. from: where the light comes from; lean: 0 none, up to 1 (the far side gets nothing).
    public static SphericalHarmonicsL2 Three(Color sky,Color round,Color ground,Vector3 from,float lean)
    {
        Ready();
        Color half=(sky+ground)*.5f,y=(half-round)*(1/(pole-side)),x=round-y*side,mean=(sky+ground+round*4)*(1f/6);
        var s=new SphericalHarmonicsL2();s.AddAmbientLight(x*(1/plain));
        s+=One(Vector3.up,y)+One(Vector3.down,y);
        s+=Odd(Vector3.up,(sky-ground)*(.5f/odd));
        if(lean>0)s+=Odd(from.normalized,mean*(lean/odd));
        return s;
    }
    // One unit of light from each of these directions by its weight; a surround of 1 on every side lights every side by 1.
    public static SphericalHarmonicsL2 Of(Vector3[] ways,float[] light)
    {
        var s=new SphericalHarmonicsL2();var even=new SphericalHarmonicsL2();
        for(int i=0;i<ways.Length;i++){s+=One(ways[i],Color.white*light[i]);even+=One(ways[i],Color.white);}
        Measure(even,Vector3.up,Vector3.right,out float a,out float b);
        return s*(2/(a+b));
    }
    public static SphericalHarmonicsL2 Tint(SphericalHarmonicsL2 s,Color c){for(int i=0;i<9;i++){s[0,i]*=c.r;s[1,i]*=c.g;s[2,i]*=c.b;}return s;}
}
