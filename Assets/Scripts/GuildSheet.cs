using UnityEngine;

// Draw in the menu's own coordinate system. All click targets use the same transform as the paint.
public static class GuildSheet
{
    public readonly struct Scale : System.IDisposable
    {
        readonly Matrix4x4 previous;
        public Scale(float width,float height,float wanted=1)
        {
            previous=GUI.matrix;
            float s=Mathf.Min(wanted,Screen.width/(width+32),Screen.height/(height+32));
            var mid=new Vector3(Screen.width*.5f,Screen.height*.5f,0);
            GUI.matrix=Matrix4x4.TRS(mid*(1-s),Quaternion.identity,new Vector3(s,s,1));
        }
        public void Dispose()=>GUI.matrix=previous;
    }
    public static void Frame(Rect r)
    {
        if(Event.current.type!=EventType.Repaint)return;
        UiGuild.Field(r,1,.97f);
        UiGuild.Rule(r.x+18,r.y+1,r.width*.55f,1,UiGuild.Sun);
        UiGuild.Draw(new Rect(r.x+5,r.y+7,149,28),"slash",UiGuild.A(UiGuild.Lapis,.7f));
    }
    public static void Header(Rect r,string title,string summary)
    {
        Frame(r);
        if(Event.current.type!=EventType.Repaint)return;
        float end=UiGuild.Heading(r.x+22,r.y+9,title,null,22,1);
        UiGuild.Text(r.xMax-21,r.y+15,UiGuild.Fit(summary,14,true,r.xMax-end-38),14,UiGuild.Sun,true,1);
        UiGuild.Rule(r.x+18,r.y+42,r.width-36,.6f,UiGuild.A(UiGuild.Silver,.5f));
    }
    public static bool Tab(Rect r,string text,bool selected)
    {
        bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
        if(Event.current.type==EventType.Repaint)
        {
            if(selected)UiGuild.Pennant(r,.7f);
            else if(r.Contains(Event.current.mousePosition))UiGuild.Field(r,.45f,.74f);
            float size=16;
            while(size>11 && UiGuild.Width(text,size,true)>r.width-14)size--;
            UiGuild.Text(r.center.x,r.center.y-UiGuild.LineHeight(size)*.5f,UiGuild.Fit(text,size,true,r.width-10),size,selected?UiGuild.Ink:UiGuild.Bone,true,0);
        }
        if(hit && !selected)AudioCuePlayer.UI("Select",.12f);
        return hit;
    }
    public static void Stripe(Rect r,int index)
    {
        if(Event.current.type==EventType.Repaint)
            UiGuild.Fill(r,r.Contains(Event.current.mousePosition)?UiGuild.A(UiGuild.Lapis,.26f):UiGuild.A(UiGuild.Silver,index%2==0?.07f:.02f));
    }
}
