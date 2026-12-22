using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The Last Sovereign's hall. It stands on the measurements of the old one (KistaWorld.GrandHall sets the solids), but every
// piece is its own work and carries light that was measured in place. This keeps the measured light in step with the fires,
// which flicker in play, flare when he rises and sink when he falls, and holds the moon behind the end windows.
public sealed class ThroneHall : MonoBehaviour
{
    public static ThroneHall Live {get;private set;}
    // Rendering layers that tell the hall's shaders what a lamp is: a brazier, whose shadows are measured (RoyalStone.shader),
    // or the moon (HallBeam.shader looks for it).
    public const uint Brazier=1u<<5,Moon=1u<<4;
    public static readonly Color Azure=new(.26f,.62f,1),Moonlight=new(.80f,.88f,1);
    // The braziers of so large a hall are larger fires than a corridor's: how much brighter, and how far each one reaches
    // (metres; export.py RANGE: what lies beyond comes from the measurement).
    public const float Power=1.7f,Reach=16;
    // The stone is paler than the one the light was measured on, so it gives more of it back.
    const float Pale=2.1f;
    // Where the moon was when the light was measured (Art/ThroneHall/light.py), and how strongly it lights a stone it meets
    // squarely.
    static readonly Vector3 MoonAt=new(0,48.2f,90),MoonAim=new(0,0,-1);
    public const float Cone=15,Beam=1.2f,FlameHeight=1.95f;
    public readonly List<Light> lamps=new();
    public readonly List<Transform> leaves=new();
    public Light moon {get;private set;}
    Mesh cards,shaft;Material[] own;float fire=5;
    static readonly int X=Shader.PropertyToID("_HallX"),Y=Shader.PropertyToID("_HallY"),Z=Shader.PropertyToID("_HallZ"),Fire=Shader.PropertyToID("_HallFire"),
        FlameInk=Shader.PropertyToID("_HallFlame"),MoonInk=Shader.PropertyToID("_HallMoon"),CandleInk=Shader.PropertyToID("_HallCandle");
    // What the rest of the game knows the pieces by.
    static string Known(string piece)=>piece switch{"Leaf"=>"Seal","Brazier"=>"FireCup","Throne"=>"Seat","Rib"=>"Crown","Ward" or "Judge" or "Broken"=>"Saint","Dais"=>"Dais","Floor"=>"Paving",_=>piece};
    // These stand in the moonlight and must throw a shadow; everything else is only ever behind it.
    static bool Shades(string piece)=>piece is "Throne" or "Judge" or "Brazier";
    // Sets every piece in its place under the room, with its lamps.
    public static ThroneHall Raise(Transform room)
    {
        var kit=ThroneHallKit.Live;var hall=room.gameObject.AddComponent<ThroneHall>();
        for(int i=0;i<kit.places.Length;i++)
        {
            var p=kit.places[i];string piece=kit.names[p.piece];
            var o=new GameObject(Known(piece)+(piece is "Leaf" or "Brazier" or "Throne"?"":" "+piece));o.transform.SetParent(room,false);
            o.transform.localPosition=p.at;o.transform.localRotation=Quaternion.Euler(0,p.turn,0);if(p.mirrored)o.transform.localScale=new Vector3(-1,1,1);
            o.AddComponent<MeshFilter>().sharedMesh=kit.meshes[p.piece];
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=kit.stone;r.shadowCastingMode=Shades(piece)?ShadowCastingMode.On:ShadowCastingMode.Off;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;r.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
            r.SetShaderUserValue((uint)p.light);
            if(piece=="Leaf")hall.leaves.Add(o.transform);
            if(piece=="Brazier")hall.Kindle(o.transform);
            if(piece=="Pier")Shade(o.transform,kit.stone);
        }
        // Polished armour mirrors the hall that is there (Royal.shader).
        Shader.SetGlobalTexture(RoundInk,kit.stone.GetTexture("_Round"));Shader.SetGlobalFloat(Mirrored,1);
        hall.Cards(kit);hall.Moonrise(kit);hall.LateUpdate();
        return hall;
    }
    // What a pier hides from a brazier is measured for the stones. For whoever walks behind it a plain drum inside the pier throws
    // the shadow: too deep in to touch the shafts' own light, and a few faces instead of thousands.
    static void Shade(Transform pier,Material ink)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name="Pier's shade";DestroyImmediate(o.GetComponent<Collider>());o.transform.SetParent(pier,false);o.transform.localPosition=Vector3.up*5;o.transform.localScale=new Vector3(2.1f,5,2.1f);
        var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=ink;r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
    void Kindle(Transform cup)
    {
        var source=new GameObject("Embers");source.transform.SetParent(cup,false);source.transform.localPosition=Vector3.up*FlameHeight;
        var lamp=source.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=Azure;lamp.range=Reach;lamp.intensity=5*Power;lamp.shadows=LightShadows.None;lamp.shadowNearPlane=1.15f;   // ShadowBudget lets the nearest throw the shadows of who walks here; its own bowl is nearer than that
        source.AddComponent<UniversalAdditionalLightData>().renderingLayers=1u|Brazier;LightLife.Skip.Add(lamp);lamps.Add(lamp);
    }
    // One card for every fire and every candle that burns, all in one mesh.
    void Cards(ThroneHallKit kit)
    {
        var at=new List<Vector3>();var corner=new List<Vector2>();var make=new List<Vector4>();var tris=new List<int>();var dice=new System.Random(7);
        void Card(Vector3 foot,float wide,float tall,float candle)
        {
            int k=at.Count;var m=new Vector4(wide,tall,(float)dice.NextDouble(),candle);
            for(int c=0;c<4;c++){at.Add(foot);corner.Add(new Vector2(c&1,c>>1));make.Add(m);}
            tris.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});
        }
        foreach(var f in kit.fires){Card(f+Vector3.up*1.40f,1.24f,2.2f,0);Card(f+new Vector3(.15f,1.40f,.09f),1.08f,1.6f,0);Card(f+new Vector3(-.14f,1.40f,-.08f),1.0f,1.35f,0);}
        foreach(var c in kit.candles)Card(c-Vector3.up*.085f,.34f,.34f,1);
        cards=new Mesh{name="Flames"};cards.SetVertices(at);cards.SetUVs(0,corner);cards.SetUVs(1,make);cards.SetTriangles(tris,0);cards.bounds=new Bounds(new Vector3(0,9,0),new Vector3(40,18,60));
        Show("Flames",cards,kit.flame);
    }
    GameObject Show(string name,Mesh mesh,Material ink)
    {
        var o=new GameObject(name);o.transform.SetParent(transform,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=ink;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;return o;
    }
    void Moonrise(ThroneHallKit kit)
    {
        var o=new GameObject("High window");o.transform.SetParent(transform,false);o.transform.localPosition=MoonAt;o.transform.localRotation=Quaternion.LookRotation(MoonAim-MoonAt);
        moon=o.AddComponent<Light>();moon.type=LightType.Spot;moon.color=Moonlight;moon.spotAngle=Cone;moon.innerSpotAngle=Cone-.3f;moon.range=420;moon.intensity=Beam*(MoonAim-MoonAt).sqrMagnitude;
        moon.shadows=LightShadows.Soft;moon.shadowNearPlane=40;moon.shadowBias=.06f;moon.shadowNormalBias=.35f;moon.cookie=kit.cookie;LightLife.Skip.Add(moon);ShadowBudget.Key.Add(moon);
        var more=o.AddComponent<UniversalAdditionalLightData>();more.renderingLayers=1u|Moon;
        // It ends at the floor: there are other rooms below.
        var under=GameObject.CreatePrimitive(PrimitiveType.Cube);under.name="Under the floor";DestroyImmediate(under.GetComponent<Collider>());under.transform.SetParent(transform,false);under.transform.localPosition=new Vector3(0,-.75f,0);under.transform.localScale=new Vector3(90,.5f,110);
        var r=under.GetComponent<MeshRenderer>();r.sharedMaterial=kit.stone;r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        // The air it falls through.
        shaft=Shafts();beam=Show("Moonbeam",shaft,kit.beam);
    }
    GameObject beam;
    // The three lights of the end wall drawn out along the moon's rays, down to the floor. HallBeam.shader finds how much of the
    // lit air lies along each line of sight.
    static Mesh Shafts()
    {
        var at=new List<Vector3>();var which=new List<Vector4>();var tris=new List<int>();var ray=(MoonAim-MoonAt).normalized;
        foreach(var (x,half,sill,spring,apex) in new[]{(0f,1.55f,9.6f,17.4f,21f),(-4.7f,1.22f,9.6f,15f,18f),(4.7f,1.22f,9.6f,15f,18f)})
        {
            int k=at.Count;var w=new Vector4(x,half,sill,apex);
            // A box round it, sheared along the ray: eight corners.
            foreach(float s in new[]{-1f,1f})foreach(float y in new[]{sill,apex})
            {
                var a=new Vector3(x+s*(half+.45f),y+(y>sill?.45f:-.45f),29.2f);at.Add(a);which.Add(w);
                float t=(a.y+.05f)/-ray.y;at.Add(a+ray*t);which.Add(w);
            }
            // Looking outwards: the far side is the one that is drawn, so that it is there for an eye within the beam as well.
            void Quad(int a,int b,int c,int d)=>tris.AddRange(new[]{k+a,k+c,k+b,k+a,k+d,k+c});
            Quad(0,1,3,2);Quad(4,6,7,5);Quad(0,4,5,1);Quad(2,3,7,6);Quad(0,2,6,4);Quad(1,5,7,3);
        }
        var m=new Mesh{name="Moonbeam"};m.SetVertices(at);m.SetUVs(0,which);m.SetTriangles(tris,0);m.RecalculateBounds();return m;
    }
    // What reaches a body in the middle of the hall from above, from its sides and from below: the fires' share and the windows'
    // (from the measured picture of the hall all round). Whoever stands here is lit by it as the stones are; WorldMood hands it on.
    static readonly Vector2[] Round={new(.0053f,.0126f),new(.0065f,.0245f),new(.0032f,.0544f)};
    public static readonly Color[] Lent=new Color[3];
    public static bool Lends=>Live && Live.here;
    bool here;
    // How much of the light here is the hall's own: none at the far end of the way to its doors, all of it past them.
    public static float Share {get;private set;}
    public static Color Lend(Color own,int side)=>Lends?Color.Lerp(own,new(Mathf.Max(own.r,Lent[side].r),Mathf.Max(own.g,Lent[side].g),Mathf.Max(own.b,Lent[side].b)),Share):own;
    void OnEnable(){Live=this;}
    // The same with its direction: how bright the fires and the windows look from the middle of the hall, four ways to each side
    // of a cube, in the hall's own axes (ShadowCheck.Around reads them from the measured picture). The windows are at +z.
    static readonly Vector3[] Ways={new(.869f,.35f,.35f),new(.869f,.35f,-.35f),new(.869f,-.35f,.35f),new(.869f,-.35f,-.35f),new(-.869f,.35f,-.35f),new(-.869f,.35f,.35f),new(-.869f,-.35f,-.35f),new(-.869f,-.35f,.35f),
        new(-.35f,.869f,-.35f),new(.35f,.869f,-.35f),new(-.35f,.869f,.35f),new(.35f,.869f,.35f),new(-.35f,-.869f,.35f),new(.35f,-.869f,.35f),new(-.35f,-.869f,-.35f),new(.35f,-.869f,-.35f),
        new(-.35f,.35f,.869f),new(.35f,.35f,.869f),new(-.35f,-.35f,.869f),new(.35f,-.35f,.869f),new(.35f,.35f,-.869f),new(-.35f,.35f,-.869f),new(.35f,-.35f,-.869f),new(-.35f,-.35f,-.869f)};
    static readonly float[] FiresFrom={.00714f,.0064f,.00938f,.00817f,.00645f,.00782f,.00816f,.00946f,.00546f,.00546f,.00546f,.00546f,.00219f,.00223f,.00245f,.00232f,.00607f,.00609f,.00487f,.00492f,.00725f,.00717f,.00596f,.00596f},
        WindowsFrom={.00742f,.00641f,.02523f,.0121f,.00642f,.00753f,.01179f,.02567f,.00802f,.00802f,.00904f,.00911f,.06721f,.06676f,.07826f,.07614f,.04734f,.04737f,.0418f,.04364f,.00604f,.00604f,.02089f,.02101f};
    SphericalHarmonicsL2 byFire,byWindow;bool rounded;
    public SphericalHarmonicsL2 Around()
    {
        // Whoever has his back to the windows stands before his own shadow: little comes back to him from the paving there.
        if(!rounded){rounded=true;var windows=(float[])WindowsFrom.Clone();for(int i=0;i<Ways.Length;i++)windows[i]*=Ways[i].y<-.8f?.5f:Ways[i].z<-.8f?.45f:1;var turned=System.Array.ConvertAll(Ways,w=>transform.TransformDirection(w));byFire=LightAround.Of(turned,FiresFrom);byWindow=LightAround.Of(turned,windows);}
        return LightAround.Tint(byFire,Azure.linear*(fire*Power*Pale*.8f))+LightAround.Tint(byWindow,Moonlight.linear*(Pale*.85f));
    }
    static readonly int RoundInk=Shader.PropertyToID("_HallRound"),Mirrored=Shader.PropertyToID("_HallMirrored");
    void LateUpdate()
    {
        var m=transform.worldToLocalMatrix;Shader.SetGlobalVector(X,m.GetRow(0));Shader.SetGlobalVector(Y,m.GetRow(1));Shader.SetGlobalVector(Z,m.GetRow(2));
        float sum=0;int n=0;foreach(var l in lamps)if(l){sum+=l.intensity;n++;}
        float now=n>0?sum/n/Power:5;fire=Application.isPlaying?Mathf.Lerp(fire,now,1-Mathf.Exp(-Time.deltaTime*9)):now;
        // With the moon's colour goes how far the great doors stand open: so far the fires of the passage shine in.
        Vector4 pale=Moonlight.linear;pale.w=leaves.Count>0 && leaves[0]?Mathf.Clamp01((leaves[0].localPosition.x-2)/4.1f):0;
        Shader.SetGlobalVector(Fire,new Vector4(fire,KistaWorld.RoyalSurge,Pale,Power));Shader.SetGlobalVector(FlameInk,(Vector4)Azure.linear);Shader.SetGlobalVector(MoonInk,pale);
        // Somebody still lights candles for the dead kings: the only warm light in the hall.
        float t=Application.isPlaying?Time.time:0;Shader.SetGlobalVector(CandleInk,new Vector4(1,.43f,.115f,0)*(.55f*(1+.10f*Mathf.Sin(t*3.1f)+.06f*Mathf.Sin(t*7.7f+1))));
        // The moon shines for the hall alone, not into the rooms that lie under it or beyond.
        for(int i=0;i<3;i++){var c=Azure.linear*(Round[i].x*fire*Power*Pale)+Moonlight.linear*(Round[i].y*Pale*1.45f);c.a=1;Lent[i]=c.gamma;}
        var cam=Camera.main;here=!cam || Within(m.MultiplyPoint3x4(cam.transform.position));
        Share=!here?0:!cam?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(-52,-29,m.MultiplyPoint3x4(cam.transform.position).z));
        if(moon && moon.enabled!=here)moon.enabled=here;
        if(here)Stand(m);else Shader.SetGlobalFloat(BodyCount,0);
        if(beam){bool show=here && VolumetricTuning.Live.Tier>=2;if(beam.activeSelf!=show)beam.SetActive(show);}
    }
    // Who stands here, for the stones: the measured light of the windows cannot know of them (RoyalStone.shader, Bodies).
    static readonly int BodyInk=Shader.PropertyToID("_HallBodies"),BodyCount=Shader.PropertyToID("_HallBodyCount");
    readonly List<(Transform at,Health life,float tall,float there)> bodies=new();readonly Vector4[] stand=new Vector4[6];float look;
    void Stand(Matrix4x4 m)
    {
        float now=Application.isPlaying?Time.time:look;
        if(now>=look)
        {
            look=now+.5f;var had=bodies.ToArray();bodies.Clear();
            void Add(Component c,Health life)
            {
                if(bodies.Count>=stand.Length || !Within(m.MultiplyPoint3x4(c.transform.position)))return;
                foreach(var b in bodies)if(b.at==c.transform || c.transform.IsChildOf(b.at) || b.at.IsChildOf(c.transform))return;
                float tall=1.8f;if(c.TryGetComponent<CharacterController>(out var cc))tall=cc.height*c.transform.lossyScale.y;
                foreach(var r in c.GetComponentsInChildren<SkinnedMeshRenderer>())tall=Mathf.Max(tall,Mathf.Min(r.bounds.size.y,4));
                float there=0;foreach(var b in had)if(b.at==c.transform)there=b.there;
                bodies.Add((c.transform,life,tall,Application.isPlaying?there:1));
            }
            foreach(var s in FindObjectsByType<SovereignLight>(FindObjectsSortMode.None))Add(s,s.GetComponentInParent<Health>());
            foreach(var h in FindObjectsByType<Health>(FindObjectsSortMode.None))if(!h.IsDead)Add(h,h);
        }
        int n=0;
        for(int i=0;i<bodies.Count;i++)
        {
            var b=bodies[i];if(!b.at)continue;
            b.there=Application.isPlaying?Mathf.MoveTowards(b.there,b.life && b.life.IsDead?0:1,Time.deltaTime*2):1;bodies[i]=b;
            var p=m.MultiplyPoint3x4(b.at.position);float half=b.tall*.5f*b.there;stand[n++]=new Vector4(p.x,p.y+half,p.z,Mathf.Max(.01f,half));
        }
        Shader.SetGlobalVectorArray(BodyInk,stand);Shader.SetGlobalFloat(BodyCount,n);
    }
    static bool Within(Vector3 p)=>Mathf.Abs(p.x)<24 && p.z>-52 && p.z<34 && p.y>-2.5f && p.y<30;
    void OnDestroy(){if(cards)DestroyImmediate(cards);if(shaft)DestroyImmediate(shaft);if(Live==this){Live=null;Shader.SetGlobalFloat(Mirrored,0);Shader.SetGlobalFloat(BodyCount,0);}}
}
