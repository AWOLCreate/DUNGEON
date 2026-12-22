using UnityEngine;

// The wagon round CaravanFloor. The floor, the cargo zone and everything that finds them by name stay exactly as they
// were; the floor is only no longer drawn. The deck is walked on and loaded from both long sides, as before.
public sealed class CaravanDressing : MonoBehaviour
{
    // The deck's walking surface above the wagon model's own ground.
    public const float Deck=.325f;
    public static CaravanDressing Live {get;private set;}
    public Transform Canopy {get;private set;}
    Transform lantern;
    public static CaravanDressing Dress()
    {
        if(Live)return Live;
        var floor=GameObject.Find("CaravanFloor");
        if(!floor || !CoreSet.Has("CaravanWagon"))return null;
        Physics.SyncTransforms();
        var top=floor.TryGetComponent<Collider>(out var c)?c.bounds.max.y:floor.transform.position.y+floor.transform.lossyScale.y*.5f;
        var root=new GameObject("Caravan Wagon");
        root.transform.SetParent(floor.transform.parent,true);
        root.transform.SetPositionAndRotation(new Vector3(floor.transform.position.x,top-Deck,floor.transform.position.z),Quaternion.identity);
        Live=root.AddComponent<CaravanDressing>();
        Live.Build(floor);
        return Live;
    }
    void Build(GameObject floor)
    {
        CoreSet.Unseen(floor.transform);
        CoreSet.Place("CaravanWagon",transform);
        Canopy=CoreSet.Place("CaravanCanopy",transform);
        lantern=CoreSet.Place("CaravanLantern",transform,new Vector3(-1.93f,2.98f,0));
        CoreSet.Glow(lantern?lantern:transform,"Lantern light",new Vector3(0,-.24f,0),new Color(1,.7f,.38f),4.5f,1.3f,.15f);
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
            CoreSet.Box(transform,"Wheel",new Vector3(sx*1.45f,.46f,sz*1.7f),new Vector3(.9f,.9f,.12f));
        CoreSet.Box(transform,"Headboard",new Vector3(1.97f,(.325f+1.3f)*.5f,0),new Vector3(.1f,1.3f-.325f,3));
        CoreSet.Box(transform,"Wagon step",new Vector3(-2.3f,.085f,-.55f),new Vector3(.5f,.17f,1.3f));
    }
    void Update()
    {
        if(!lantern)return;
        float swing=UiGuild.ReducedMotion?0:Mathf.Sin(Time.time*1.3f)*2;
        lantern.localRotation=Quaternion.Euler(swing*.6f,0,swing);
    }
    void OnDestroy(){if(Live==this)Live=null;}
}
