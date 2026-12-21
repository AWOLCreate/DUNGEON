using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Section 23: the skull over an opening. A pooled, projected screen-space marker anchored at the body's core (chest or
// equivalent): it appears with a brief overshoot and the ink ring turning in, pulses gently while the opening lasts,
// grows and brightens when the body is the one a finishing strike would take and is in reach, and dissolves on use,
// timeout, death, loss of sight or when the body leaves the view. Hidden behind walls, behind the camera and inside the
// near plane. No words, keys or hearts: the emblem alone. Presentation only; it never decides who can be finished.
public sealed class ExecutionMark : MonoBehaviour
{
    sealed class Mark
    {
        public RectTransform root;
        public Image ink,bone;
        public IExecutable body;
        public float shown,fade=-1;   // fade >= 0: dissolving since that time
        public bool used;
    }
    static ExecutionMark on;
    readonly List<Mark> marks=new();
    readonly Stack<Mark> pool=new();
    readonly List<IExecutable> open=new();
    Canvas canvas;
    Sprite boneSprite,inkSprite;
    public static int Appeared {get;private set;}
    public static int Dissolved {get;private set;}
    public static int Pooled=>on?on.pool.Count+on.marks.Count:0;
    // For trials: whether a body carries a visible skull now, and its emphasis (1 normal, larger when in reach).
    public static bool Marked(IExecutable body){if(!on)return false;foreach(var m in on.marks)if(m.body==body && m.fade<0 && m.root.gameObject.activeSelf)return true;return false;}
    public static float Emphasis(IExecutable body){if(!on)return 0;foreach(var m in on.marks)if(m.body==body)return m.root.localScale.x;return 0;}
    public static Vector2 ScreenOf(IExecutable body){if(!on)return default;foreach(var m in on.marks)if(m.body==body)return m.root.anchoredPosition;return default;}
    public static float AlphaOf(IExecutable body){if(!on)return 0;foreach(var m in on.marks)if(m.body==body)return m.bone.color.a;return 0;}
    public static float InkAngleOf(IExecutable body){if(!on)return 0;foreach(var m in on.marks)if(m.body==body)return Mathf.DeltaAngle(0,m.ink.rectTransform.localEulerAngles.z);return 0;}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(on)return;
        var o=new GameObject("Execution Mark",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        DontDestroyOnLoad(o);
        on=o.AddComponent<ExecutionMark>();
    }
    void Awake()
    {
        canvas=GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=104;
        var scaler=GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
        boneSprite=Resources.Load<Sprite>("Art/UI/ExecutionSkullBone");
        inkSprite=Resources.Load<Sprite>("Art/UI/ExecutionSkullInk");
        for(int i=0;i<4;i++)pool.Push(Make());
    }
    Mark Make()
    {
        var root=new GameObject("Skull",typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform,false);
        root.anchorMin=root.anchorMax=Vector2.zero;root.pivot=new Vector2(.5f,.5f);
        Image Layer(string n,Sprite s)
        {
            var im=new GameObject(n,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            im.transform.SetParent(root,false);
            var rt=im.rectTransform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            im.sprite=s;im.raycastTarget=false;im.preserveAspect=true;
            return im;
        }
        var m=new Mark{root=root,ink=Layer("Ink",inkSprite),bone=Layer("Bone",boneSprite)};
        root.gameObject.SetActive(false);
        return m;
    }
    static Camera View(out CombatController c)
    {
        c=null;
        var who=DungeonParty.Local<PlayerAttack>();
        if(!who || !who.playerCamera || !who.playerCamera.isActiveAndEnabled)return null;
        c=who.GetComponent<CombatController>();
        return who.playerCamera;
    }
    void LateUpdate()
    {
        var cam=View(out var c);
        bool hidden=!cam || !c || !c.isActiveAndEnabled || c.MenuOpen || DungeonParty.Menu || c.GetComponent<Health>().IsDead || !boneSprite;
        open.Clear();
        IExecutable chosen=null;bool reach=false;
        if(!hidden)
        {
            chosen=c.Victim==null?c.Finishable(out reach):null;
            ExecutionLedger.Candidates(open);
        }
        var rules=ExecutionRules.Live;
        float now=Time.time;
        // Every open body in range and in sight gets a skull; everything else dissolves.
        foreach(var t in open)
        {
            if(!ExecutionLedger.Exists(t) || !t.Open || (t.Core-cam.transform.position).sqrMagnitude>rules.markRange*rules.markRange)continue;
            var free=ExecutionLedger.Holder(t);
            if(free && free!=c || c.Victim==t)continue;   // someone else is finishing it, or this player already is
            var m=Find(t);
            if(m==null || m.fade>=0)
            {
                if(m!=null)Retire(m);
                m=pool.Count>0?pool.Pop():Make();
                m.body=t;m.shown=now;m.fade=-1;m.used=false;
                m.root.gameObject.SetActive(true);
                marks.Add(m);Appeared++;
            }
        }
        for(int i=marks.Count-1;i>=0;i--)
        {
            var m=marks[i];
            var t=m.body;
            bool alive=ExecutionLedger.Exists(t) && t.Root && t.Life && !t.Life.IsDead;
            bool executing=!hidden && alive && c.Victim==t;
            if(executing && !m.used){m.used=true;m.fade=now;}
            Vector3 sp=default;
            bool seen=!hidden && alive && Place(cam,t,out sp);
            // Out of view (behind a wall, off screen) the skull hides and waits; it dissolves only when the opening ends.
            if(m.fade<0 && (!alive || !t.Open))m.fade=now;
            float age=now-m.shown,gone=m.fade>=0?(now-m.fade)/rules.dissolve:0;
            if(gone>=1 || hidden && m.fade>=0 && gone>=1){Retire(m);continue;}
            if(!seen && !m.used){m.root.gameObject.SetActive(false);if(m.fade>=0 && gone>=1)Retire(m);continue;}
            m.root.gameObject.SetActive(true);
            if(seen)m.root.anchoredPosition=sp;
            // Size by distance: readable at 32 px far away, never past 96 px up close.
            float dist=Mathf.Max(.5f,sp.z);
            float px=Mathf.Clamp(150f/dist,rules.markSize.x,Mathf.Max(rules.markSize.x,rules.markSize.y))*Mathf.Max(.75f,Screen.height/1080f)*GameSettings.HudScale;
            bool focus=t==chosen;
            bool inReach=focus && reach;
            // Appear: overshoot then settle. Valid: a slow pulse; quicker as the opening runs out. In reach: larger, brighter.
            float appear=age<.18f?Mathf.Lerp(1.35f,1,Mathf.SmoothStep(0,1,age/.18f)):1;
            float left=alive?t.OpenUntil-now:0;
            float pulse=1+(left<.6f?.09f:.05f)*Mathf.Sin(now*(left<.6f?14:6));
            float emphasis=inReach?1.22f:focus?1.08f:.92f;
            float scale=appear*pulse*emphasis*(m.fade>=0?Mathf.Lerp(1,m.used?1.7f:.85f,gone):1);
            float alpha=(inReach?1:focus?.9f:.7f)*(m.fade>=0?1-gone:1);
            // Very close, the mark thins so it never covers the strike itself.
            if(sp.z<1.1f)alpha*=Mathf.InverseLerp(.35f,1.1f,sp.z);
            m.root.sizeDelta=new Vector2(px,px);
            m.root.localScale=Vector3.one*scale;
            m.bone.color=new Color(1,1,1,alpha);
            m.ink.color=new Color(1,inReach?.92f:.8f,inReach?.92f:.8f,alpha*(m.fade>=0 && m.used?1:.95f));
            m.ink.rectTransform.localRotation=Quaternion.Euler(0,0,age<.25f?Mathf.Lerp(-40,0,age/.25f):0);
        }
    }
    Mark Find(IExecutable t){foreach(var m in marks)if(m.body==t)return m;return null;}
    void Retire(Mark m)
    {
        if(marks.Remove(m))Dissolved++;
        m.body=null;m.root.gameObject.SetActive(false);
        pool.Push(m);
    }
    // Projects the core. False behind the camera, inside the near plane, off screen, or behind a wall. Up close in first
    // person the chest can sit below the frame: the anchor then climbs the body's own centre line (never above its
    // height) until it is on screen, so the skull stays on the body rather than vanishing.
    static bool Place(Camera cam,IExecutable t,out Vector3 screen)
    {
        var core=t.Core;
        screen=cam.WorldToScreenPoint(core);
        if(screen.z>=cam.nearClipPlane+.15f && screen.y<40)
        {
            var top=t.Root.position+Vector3.up*t.Height*.95f;
            for(float k=.2f;k<=1.001f && screen.y<40;k+=.2f)
            {
                var up=Vector3.Lerp(core,top,k);
                var s=cam.WorldToScreenPoint(up);
                if(s.z<cam.nearClipPlane+.15f)break;
                screen=s;core=up;
            }
        }
        if(screen.z<cam.nearClipPlane+.15f)return false;
        if(screen.x<-40 || screen.y<-40 || screen.x>Screen.width+40 || screen.y>Screen.height+40)return false;
        var who=cam.GetComponentInParent<PlayerAttack>();
        return t.InSight(cam.transform.position,who?who.transform:cam.transform);
    }
}
