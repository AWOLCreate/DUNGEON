using System.Collections.Generic;
using UnityEngine;

// The saints of the cathedral that are only saints. They are cut from the same figures as the ones that walk (SaintFigure.cs) and nobody can tell them
// apart by looking: put an ear to the stone, or strike it. These take three blows, and then they come down, all of them, loudly enough for everything
// within three rooms to come and see. Some have been broken already, and there is nothing in them.
// The prefabs lie in Resources/World/Cathedral/Statues, to be set down anywhere; CathedralRooms sets some of them down in the dungeon by itself.
[RequireComponent(typeof(Breakable))]
public sealed class MarbleStatue : MonoBehaviour
{
    public const string Folder="World/Cathedral/Statues/";
    public static readonly List<MarbleStatue> All=new();
    // Every way the whole ones stand, and the figure each is.
    public static readonly (string name,string pose)[] Whole={("SaintBlessing","Idle"),("SaintPraying","StanceRest"),("SaintPointing","StancePoint"),("SaintReaching","StanceReach"),("SaintHushing","StanceHush"),("SaintClutching","StanceHold")};
    public const string Headless="SaintHeadless",Opened="SaintOpened",Heap="SaintRubble",Colossus="SaintColossus";
    public static bool Is(string key){if(key is Headless or Opened or Heap)return true;foreach(var w in Whole)if(w.name==key)return true;return false;}
    [Tooltip("What it comes apart into, and what is left standing where it stood.")] public StoneBits bits;public GameObject plinth;
    [Tooltip("Blows it takes. A heavy one counts for two.")] [Min(1)] public int blows=3;
    [Tooltip("How far off it is heard to fall.")] public float heard=70;
    public int Taken {get;private set;}
    public bool Down {get;private set;}
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    // A blow, before the last. True when that was the last.
    public bool Give(Vector3 point,Vector3 push,float force)
    {
        Taken+=force>1.2f?2:1;if(Taken>=blows)return true;
        AudioCuePlayer.Play("StatueStrike",point,Bus.Combat,.9f,false,30);HuntCue.Burst(point,new Color(.86f,.85f,.80f),10,-push);Stimulus.Emit(point,transform,NoiseKind.Combat,30);
        return false;
    }
    public void Fall(Vector3 point,Vector3 push,float force)
    {
        if(Down)return;Down=true;push=Vector3.ProjectOnPlane(push,Vector3.up).normalized;RoyalHazard.Share("saint","statue",transform.position,push.x,push.z);
        foreach(var r in GetComponentsInChildren<Renderer>())r.enabled=false;foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
        if(TryGetComponent<UnityEngine.AI.NavMeshObstacle>(out var block))block.enabled=false;
        if(TryGetComponent<SaintCandle>(out var candle))candle.Snuff();
        var middle=transform.position+Vector3.up*1.1f*transform.lossyScale.y;
        // From the place it was struck, and on along the blow; the lower half has only to give way under the rest.
        StoneFall.Throw(transform,bits,Vector3.Lerp(middle,point,.35f)-push*.3f,new(.7f*force,2.6f*force),new(-.2f,1.3f),push*1.5f*force,4.5f,95);
        if(plinth){plinth.transform.SetParent(transform.parent,true);plinth.SetActive(true);foreach(var c in plinth.GetComponentsInChildren<Collider>())c.enabled=true;}
        bool great=heard>40;var stone=new Color(.86f,.85f,.80f);
        AudioCuePlayer.Play(great?"SaintShatter":"SaintCrumble",middle,Bus.Combat,.9f,false,8);for(int i=0;i<3;i++)HuntCue.Burst(middle+Vector3.up*(.5f*(i-1)),stone,22,Vector3.up);
        Tremor.Emit(transform.position,great?26:12,transform);if(!DungeonParty.Guest)Stimulus.Emit(middle,transform,NoiseKind.Combat,heard);
        gameObject.SetActive(false);
    }
}
