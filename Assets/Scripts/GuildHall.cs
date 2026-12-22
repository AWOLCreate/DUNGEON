using UnityEngine;
using UnityEngine.SceneManagement;

// RR-006: the guild was its stations standing on a grey plane under an open grey sky. This raises a stone hall
// round them from Kista's own kit (flagstone floor, walls, piers, a vaulted ceiling, fire cups), lit warm from
// inside, with the guildmaster's seat and two saints at the far end, a map table and bunks along the sides, and
// a great door behind the caravan bay. Nothing the stations do changes: they keep their places.
public sealed class GuildHall:MonoBehaviour
{
    // The hall's inside, in the scene's coordinates: it holds every station, the turn-in tray and the caravan.
    public const float West=-13,East=15,South=-10,North=18,Height=7;
    const float Module=4;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded+=(s,_)=>{if(s.name=="GuildScene")Raise();};
        if(SceneManager.GetActiveScene().name=="GuildScene")Raise();
    }

    public static GuildHall Live {get;private set;}

    static void Raise()
    {
        if(Live)return;
        var kit=Resources.Load<GameObject>("Kista/Court");
        if(!kit)return;
        Live=new GameObject("Guild Hall").AddComponent<GuildHall>();
        Live.Build();
    }

    Transform group;
    static Material flame;
    GameObject Piece(string key,Vector3 at,float yaw=0,float x=1,float y=1,float z=1)
    {
        var p=Resources.Load<GameObject>("Kista/"+key);
        if(!p)return null;
        var o=Instantiate(p,group,false);
        o.transform.localPosition=at;o.transform.localRotation=Quaternion.Euler(0,yaw,0);o.transform.localScale=new Vector3(x,y,z);
        return o;
    }
    void Solid(Vector3 at,Vector3 size,float yaw=0)
    {
        var o=new GameObject("Hall wall",typeof(BoxCollider));
        o.transform.SetParent(group,false);o.transform.localPosition=at;o.transform.localRotation=Quaternion.Euler(0,yaw,0);
        o.GetComponent<BoxCollider>().size=size;
    }
    void Lamp(Vector3 at,float range,float intensity)
    {
        var o=new GameObject("Hall light");o.transform.SetParent(group,false);o.transform.localPosition=at;
        var l=o.AddComponent<Light>();l.type=LightType.Point;l.range=range;l.intensity=intensity;
        l.color=new Color(1,.78f,.55f);
    }
    void Fire(Vector3 at)
    {
        Piece("FireCup",at);
        Solid(at+Vector3.up*.7f,new Vector3(.9f,1.4f,.9f));
        var o=new GameObject("Hall fire");o.transform.SetParent(group,false);o.transform.localPosition=at+Vector3.up*1.6f;
        var l=o.AddComponent<Light>();l.type=LightType.Point;l.range=11;l.intensity=7.5f;l.color=new Color(1,.62f,.3f);l.shadowNearPlane=.55f;   // as strong as a fire below, so that whoever stands by it throws a shadow
        // Flames as Kista's fires make them: small stretched spheres that rise and shrink, in a glowing unlit material.
        var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=.66f;main.startSpeed=1.43f;main.maxParticles=40;
        main.startSize3D=true;main.startSizeX=.27f;main.startSizeY=.54f;main.startSizeZ=.25f;
        main.startRotation=new ParticleSystem.MinMaxCurve(-.4f,.4f);
        var emission=ps.emission;emission.rateOverTime=34;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=10;shape.radius=.2f;
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
        o.transform.localRotation=Quaternion.Euler(-90,0,0);
        var r=o.GetComponent<ParticleSystemRenderer>();
        r.renderMode=ParticleSystemRenderMode.Mesh;r.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        // In the lit hall the fire's 2.4x lift over its pale lamp colour burned to white eggs (zone review):
        // a deeper colour and a gentler lift, as the title's braziers.
        bool made=flame;
        flame=KistaWorld.Heat(ps,new Color(1,.46f,.13f),flame);
        if(!made && flame.HasProperty("_BaseColor"))flame.SetColor("_BaseColor",Color.white*1.9f);
        r.sharedMaterial=flame;
        ps.Play();
    }

    void Build()
    {
        group=transform;
        // The old ground plane stays as the floor's collider; the flagstones are drawn over it.
        var plane=GameObject.Find("Plane");
        if(plane && plane.TryGetComponent<Renderer>(out var pr))pr.enabled=false;
        KistaApproach.Planks();
        float width=East-West,depth=North-South;
        int nx=Mathf.RoundToInt(width/Module),nz=Mathf.RoundToInt(depth/Module);
        for(int i=0;i<nx;i++)
            for(int j=0;j<nz;j++)
                Piece("Flags",new Vector3(West+Module*(i+.5f),.005f,South+Module*(j+.5f)));
        // Ceiling: the vault's stones, seen from below.
        for(int i=0;i<nx;i++)
            for(int j=0;j<nz;j++)
                Piece("Crypt",new Vector3(West+Module*(i+.5f),Height+.25f,South+Module*(j+.5f)));
        float rise=Height/5f;
        // Four walls. The north wall's middle bay holds the guildmaster's seat; the south wall's bay behind the
        // caravan is the great door the caravan leaves by.
        for(int i=0;i<nx;i++)
        {
            float x=West+Module*(i+.5f);
            Piece("Court",new Vector3(x,0,North+.42f),0,1,rise);
            if(Mathf.Abs(x-8)<Module*.5f)Piece("Seal",new Vector3(x,0,South-.3f),180,1,rise*5/5.5f);
            else Piece("Court",new Vector3(x,0,South-.42f),180,1,rise);
        }
        for(int j=0;j<nz;j++)
        {
            float z=South+Module*(j+.5f);
            Piece("Court",new Vector3(West-.42f,0,z),-90,1,rise);
            Piece("Court",new Vector3(East+.42f,0,z),90,1,rise);
        }
        // Piers at every module joint along the walls, and at the corners.
        for(int i=0;i<=nx;i++)
        {
            float x=West+Module*i;
            Piece("Pier",new Vector3(x,0,North-.2f),0,.6f,Height/6,.6f);
            Piece("Pier",new Vector3(x,0,South+.2f),0,.6f,Height/6,.6f);
        }
        for(int j=1;j<nz;j++)
        {
            float z=South+Module*j;
            Piece("Pier",new Vector3(West+.2f,0,z),0,.6f,Height/6,.6f);
            Piece("Pier",new Vector3(East-.2f,0,z),0,.6f,Height/6,.6f);
        }
        Solid(new Vector3((West+East)/2,Height/2,North+.6f),new Vector3(width+2,Height,1.2f));
        Solid(new Vector3((West+East)/2,Height/2,South-.6f),new Vector3(width+2,Height,1.2f));
        Solid(new Vector3(West-.6f,Height/2,(North+South)/2),new Vector3(1.2f,Height,depth+2));
        Solid(new Vector3(East+.6f,Height/2,(North+South)/2),new Vector3(1.2f,Height,depth+2));
        // The far end: the guildmaster's seat between two saints, with fires before them.
        Piece("Seat",new Vector3(1,0,North-1.4f),180,.7f,.7f,.7f);
        Solid(new Vector3(1,1.2f,North-1.4f),new Vector3(1.6f,2.4f,1.4f));
        foreach(int s in new[]{-1,1})
        {
            Piece("Saint",new Vector3(1+s*5,0,North-1.2f),180,.9f,1.1f,.9f);
            Solid(new Vector3(1+s*5,1.5f,North-1.2f),new Vector3(1.6f,3,1.6f));
            Fire(new Vector3(1+s*2.6f,0,North-3.4f));
        }
        // Along the sides: the map table where expeditions are planned, bunks for those back late.
        Piece("MapTable",new Vector3(West+2.4f,0,12),90);
        Solid(new Vector3(West+2.4f,.6f,12),new Vector3(1.2f,1.2f,2));
        for(int k=0;k<3;k++)
        {
            Piece("Bunks",new Vector3(East-1.1f,0,6+k*3.2f),-90);
            Solid(new Vector3(East-1.1f,1.1f,6+k*3.2f),new Vector3(1.1f,2.3f,2.3f));
        }
        Fire(new Vector3(West+1.4f,0,-6));
        Fire(new Vector3(East-1.4f,0,-1));
        // Light from inside: warm lamps under the vault, so the hall is lit wherever the sun is.
        for(int i=0;i<3;i++)
            for(int j=0;j<3;j++)
                Lamp(new Vector3(Mathf.Lerp(West+5,East-5,i/2f),Height-1.2f,Mathf.Lerp(South+5,North-5,j/2f)),13,1.1f);
        // The open sky's light would come through nothing now; dim the sun and let the lamps carry the hall.
        foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(l.type==LightType.Directional)l.intensity*=.35f;
        RenderSettings.ambientIntensity=Mathf.Min(RenderSettings.ambientIntensity,.8f);
    }
}
