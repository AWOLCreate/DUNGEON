using System.Collections.Generic;
using UnityEngine;

// The number every blow takes off a creature or a boss, rising from where it stands and fading within a second.
// Damage the player takes is not shown here: the health bar and the flash say that. Settings can turn the numbers off.
public sealed class DamageNumbers : MonoBehaviour
{
    public const string Pref="Hud.DamageNumbers";
    public static bool Enabled{get=>PlayerPrefs.GetInt(Pref,1)==1;set=>PlayerPrefs.SetInt(Pref,value?1:0);}
    // Numbers raised since the game started, for the trials.
    public static int Shown {get;private set;}
    struct Mark{public Vector3 at;public int amount;public float born;public bool heavy;public Transform on;}
    readonly List<Mark> marks=new();
    static DamageNumbers live;
    GUIStyle face,shade;
    const float Life=.95f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("Damage Numbers");
        DontDestroyOnLoad(o);
        live=o.AddComponent<DamageNumbers>();
    }
    void OnEnable()=>Health.AnyDamage+=Took;
    void OnDisable()=>Health.AnyDamage-=Took;
    void Took(Health who,int amount)
    {
        if(!who || amount<=0 || who.GetComponent<PlayerAttack>())return;
        bool creature=who.GetComponent<MonsterBrain>() || who.GetComponent<KistaSovereign>() || who.GetComponentInParent<MonsterBrain>();
        if(!creature)return;
        Shown++;
        if(!Enabled)return;
        // Above the body, a little to one side each time so quick hits do not stack into one figure.
        float rise=who.TryGetComponent<MonsterBrain>(out var b)?b.Size*2:1.8f;
        var side=Random.insideUnitCircle*.35f;
        marks.Add(new Mark{at=new Vector3(side.x,rise,side.y),amount=amount,born=Time.time,heavy=amount>=who.maxHealth*.15f,on=who.transform});
        if(marks.Count>48)marks.RemoveAt(0);
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || marks.Count==0)return;
        var eye=Camera.main;
        if(!eye){marks.Clear();return;}
        face??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=18};
        shade??=new GUIStyle(face);
        for(int i=marks.Count-1;i>=0;i--)
        {
            var m=marks[i];
            float age=(Time.time-m.born)/Life;
            if(age>=1 || !m.on){marks.RemoveAt(i);continue;}
            var world=m.on.position+m.at+Vector3.up*(age*.9f);
            var s=eye.WorldToScreenPoint(world);
            if(s.z<=0)continue;
            float alpha=age<.6f?1:1-(age-.6f)/.4f;
            int size=Mathf.RoundToInt((m.heavy?24:18)*GameSettings.HudScale);
            face.fontSize=shade.fontSize=size;
            face.normal.textColor=m.heavy?new Color(1,.62f,.3f,alpha):new Color(.97f,.94f,.86f,alpha);
            shade.normal.textColor=new Color(0,0,0,alpha*.8f);
            float k=GameSettings.HudScale;var r=new Rect(s.x-40*k,Screen.height-s.y-14*k,80*k,28*k);
            string text=m.amount.ToString();
            GUI.Label(new Rect(r.x+1.5f,r.y+1.5f,r.width,r.height),text,shade);
            GUI.Label(r,text,face);
        }
    }
}
