using UnityEngine;

// One look for every panel the game draws: dark worn slate with a bronze edge and parchment lettering.
// The HUD, the menus and the prompts are drawn by many scripts; they all use the same skin, so the skin is
// themed once here instead of each script styling its own boxes.
[DefaultExecutionOrder(-20000)]
public sealed class HudTheme:MonoBehaviour
{
    public static readonly Color Parchment=new(.93f,.89f,.78f),Bronze=new(.62f,.47f,.24f),Slate=new(.075f,.07f,.065f,.9f),Ember=new(1,.62f,.3f);
    public static bool Applied {get;private set;}
    static HudTheme live;
    GUISkin themed;
    Texture2D panel,button,buttonHot,buttonDown,field;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("HUD Theme");
        DontDestroyOnLoad(o);
        live=o.AddComponent<HudTheme>();
    }
    // A small framed tile, stretched by its border: a dark edge, a bronze line inside it, then the fill.
    static Texture2D Frame(Color fill,Color line)
    {
        const int n=16;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        var edge=new Color(.015f,.012f,.01f,.95f);
        for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                int d=Mathf.Min(Mathf.Min(x,y),Mathf.Min(n-1-x,n-1-y));
                // The corners of the bronze line are cut, like a riveted plate.
                bool corner=(x<3 || x>n-4) && (y<3 || y>n-4);
                t.SetPixel(x,y,d==0?edge:d==1 && !corner?line:d==1?edge:fill);
            }
        t.Apply();
        return t;
    }
    void OnGUI()
    {
        var skin=GUI.skin;
        if(themed==skin && panel)return;
        themed=skin;
        panel=Frame(Slate,Bronze*.8f);
        button=Frame(new Color(.13f,.115f,.1f,.94f),Bronze*.75f);
        buttonHot=Frame(new Color(.2f,.165f,.12f,.96f),Bronze*1.25f);
        buttonDown=Frame(new Color(.05f,.045f,.04f,.96f),Bronze);
        field=Frame(new Color(.03f,.03f,.03f,.92f),Bronze*.55f);
        var border=new RectOffset(4,4,4,4);
        void Plate(GUIStyle s,Texture2D normal,Texture2D hot,Texture2D down)
        {
            s.border=border;
            s.normal.background=normal;s.onNormal.background=down;
            s.hover.background=hot;s.onHover.background=hot;
            s.active.background=down;s.onActive.background=down;
            s.focused.background=normal;s.onFocused.background=down;
            foreach(var state in new[]{s.normal,s.hover,s.active,s.focused,s.onNormal,s.onHover,s.onActive,s.onFocused})state.textColor=Parchment;
            s.hover.textColor=s.onHover.textColor=Color.Lerp(Parchment,Color.white,.5f);
            s.onNormal.textColor=Ember;
        }
        Plate(skin.box,panel,panel,panel);
        Plate(skin.window,panel,panel,panel);
        Plate(skin.button,button,buttonHot,buttonDown);
        Plate(skin.textField,field,field,field);
        Plate(skin.textArea,field,field,field);
        skin.label.normal.textColor=Parchment;
        skin.toggle.normal.textColor=skin.toggle.onNormal.textColor=Parchment;
        skin.box.padding=new RectOffset(6,6,4,4);
        Applied=true;
    }
}
