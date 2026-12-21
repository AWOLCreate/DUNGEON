using UnityEngine;

// One look for every panel the game draws: cut ink panels, ivory lettering and blue focus.
// The HUD, the menus and the prompts are drawn by many scripts; they all use the same skin, so the skin is
// themed once here instead of each script styling its own boxes.
[DefaultExecutionOrder(-20000)]
public sealed class HudTheme:MonoBehaviour
{
    public static readonly Color Parchment=UiGuild.Bone,Bronze=UiGuild.Sun,Slate=UiGuild.A(UiGuild.Ink,.93f),Ember=UiGuild.Sun;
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
        const int n=24;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        var edge=new Color(.015f,.012f,.01f,.95f);
        for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                int d=Mathf.Min(Mathf.Min(x,y),Mathf.Min(n-1-x,n-1-y));
                int cut=Mathf.Min(x+y,2*n-2-x-y);
                t.SetPixel(x,y,cut<7?Color.clear:cut==7 || d==0?edge:cut==8 || d==1?line:fill);
            }
        t.Apply();
        return t;
    }
    void OnGUI()
    {
        var skin=GUI.skin;
        if(themed==skin && panel)return;
        themed=skin;
        panel=Frame(Slate,UiGuild.A(UiGuild.Silver,.25f));
        button=Frame(new Color(.115f,.13f,.19f,.96f),UiGuild.A(UiGuild.Silver,.45f));
        buttonHot=Frame(UiGuild.Lapis,UiGuild.Sun);
        buttonDown=Frame(UiGuild.Sun,UiGuild.Bone);
        field=Frame(UiGuild.Ink,UiGuild.A(UiGuild.Silver,.5f));
        var border=new RectOffset(9,9,9,9);
        void Plate(GUIStyle s,Texture2D normal,Texture2D hot,Texture2D down)
        {
            s.border=border;
            s.normal.background=normal;s.onNormal.background=down;
            s.hover.background=hot;s.onHover.background=hot;
            s.active.background=down;s.onActive.background=down;
            s.focused.background=normal;s.onFocused.background=down;
            foreach(var state in new[]{s.normal,s.hover,s.active,s.focused,s.onNormal,s.onHover,s.onActive,s.onFocused})state.textColor=Parchment;
            s.hover.textColor=s.onHover.textColor=Color.Lerp(Parchment,Color.white,.5f);
            s.active.textColor=s.onActive.textColor=s.onNormal.textColor=s.onFocused.textColor=UiGuild.Ink;
        }
        Plate(skin.box,panel,panel,panel);
        Plate(skin.window,panel,panel,panel);
        Plate(skin.button,button,buttonHot,buttonDown);
        Plate(skin.textField,field,field,field);
        Plate(skin.textArea,field,field,field);
        skin.button.font=skin.window.font=UiGuild.Face;
        skin.button.fontSize=13;
        skin.window.fontSize=16;
        skin.button.padding=new RectOffset(5,5,3,3);
        skin.button.fontStyle=FontStyle.Bold;
        skin.label.normal.textColor=Parchment;
        skin.toggle.normal.textColor=skin.toggle.onNormal.textColor=Parchment;
        skin.box.padding=new RectOffset(6,6,4,4);
        Applied=true;
    }
}
