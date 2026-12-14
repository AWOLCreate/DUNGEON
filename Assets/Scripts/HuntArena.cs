using UnityEngine;
using Unity.AI.Navigation;

public sealed class HuntArena : MonoBehaviour
{
    static readonly Tribe[][] packs={
        new[]{Tribe.Scavenger},new[]{Tribe.Scavenger,Tribe.Scavenger,Tribe.Scavenger},
        new[]{Tribe.Hound},new[]{Tribe.Hound,Tribe.Hound},new[]{Tribe.Brute},
        new[]{Tribe.Brute,Tribe.Scavenger,Tribe.Scavenger}};
    public int Round {get;private set;}
    GameObject pack;
    PlayerAttack player;
    void Start()
    {
        GetComponent<NavMeshSurface>().BuildNavMesh();
        player=FindAnyObjectByType<PlayerAttack>();
        Select(0);
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.F11))
        {
            if(pack)pack.SetActive(false);
            var cc=player.GetComponent<CharacterController>();
            cc.enabled=false;
            player.transform.SetPositionAndRotation(new Vector3(-10,.14f,-11),Quaternion.identity);
            cc.enabled=true;
            var hp=player.GetComponent<Health>();
            if(hp.IsDead)hp.Revive(1);
            hp.RestoreFullHealth();
            foreach(var target in GetComponentsInChildren<Health>())target.RestoreFullHealth();
        }
        for(int i=0;i<6;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.F1+i)))Select(i);
    }
    public void Select(int id)
    {
        if(id<0 || id>=packs.Length)return;
        if(pack){pack.SetActive(false);Destroy(pack);}
        Round=id;
        pack=new GameObject("Trial "+(id+1));
        var hp=player.GetComponent<Health>();
        if(hp.IsDead)hp.Revive(1);
        hp.RestoreFullHealth();
        var cc=player.GetComponent<CharacterController>();
        cc.enabled=false;
        player.transform.SetPositionAndRotation(new Vector3(0,.14f,-6),Quaternion.identity);
        cc.enabled=true;
        for(int j=0;j<packs[id].Length;j++)
            HuntSpawner.Place(packs[id][j],new Vector3(j==0?0:j==1?-2:2,0,j==0?1:2),pack.transform);
    }
    void OnGUI()
    {
        GUI.Box(new Rect(Screen.width-335,68,325,26),"F9 Sound   /   F10 Preview   /   F11 Practice lane");
        GUI.Box(new Rect(12,Screen.height-101,480,48),
            $"Trial {Round+1}     F1 / F2  Scavengers     F3 / F4  Hounds     F5  Brute     F6  Mixed\nRepeat key to reset     RMB  Guard / perfect guard     E  Carve     F  Take     I  Pack");
    }
}
