using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase VIII item 155: contact sheets of the Sovereign's abilities, in the real throne hall.
// Each move gets two rows: seven keys from three-quarter view over its whole length, then at contact the
// front, rear, left and right views, a wide view from above for the marked ground, and the player's own view.
//   Unity -batchmode -executeMethod PhaseIIITest.BossSheet   ->  Logs/Combat/Anim/Boss.png and Boss.txt
public static partial class PhaseIIITest
{
    public static void BossSheet()
    {
        SessionState.SetInt("Kista.Sheet",1);
        Unbound();
    }
    const int SW=200,SH=200,SCols=7;
    static readonly float[] sheetMarks={.06f,.2f,.34f,.46f,.58f,.74f,.92f};
    static Texture2D bossSheet;
    static IEnumerator BossSheetRun(KistaWorld w,Transform hall)
    {
        var king=w.King;
        var life=p.GetComponent<Health>();
        var fight=p.GetComponent<CombatController>();
        life.Invulnerable=true;
        var lines=new List<string>();
        var ids=new List<string>{"Descent","Thronebreaker","Advance","Reap","Crownfall1","Judgment","Reprisal","Awakening",
            "Reap","Crownfall1","Procession","WaveHigh","Fall","Blades","Echo","Shatter","Coronation"};
        bossSheet=new Texture2D(SW*SCols,SH*ids.Count*2,TextureFormat.RGB24,false);
        {var px=bossSheet.GetPixels32();for(int i=0;i<px.Length;i++)px[i]=new Color32(30,30,34,255);bossSheet.SetPixels32(px);}
        int row=0;
        float Flat(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        void Face(float distance)
        {
            var f=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;
            var at=king.transform.position+f*distance;
            if(NavMesh.SamplePosition(at,out var g,2,NavMesh.AllAreas))at=g.position;
            MoveK(at);
            p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-at,Vector3.up));
        }
        IEnumerator Settle()
        {
            for(int i=0;i<600 && (king.Awakening || fight.Phase==CombatPhase.Stagger || fight.Phase==CombatPhase.Hit || king.Attack!=null || RoyalHazard.Count>0 || king.Phase=="Hit" || king.Phase=="Recoil" || king.Phase=="Reprisal");i++)yield return null;
            for(int i=0;i<3;i++)yield return null;
            if(fight.Guarding)fight.Guard(false);
            life.ConfigureState(life.BaseMaxHealth,life.BaseMaxHealth,false);
        }
        void View(Vector3 look,float size,float yaw,float pitch,int x,int y)
        {
            var cam=new GameObject("Boss sheet view").AddComponent<Camera>();
            cam.enabled=false;cam.orthographic=true;cam.orthographicSize=size;cam.farClipPlane=200;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.17f,.19f);
            cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            cam.transform.position=look-cam.transform.forward*40;
            // The hall is closed: clip away anything more than a few metres in front of the subject, walls included.
            cam.nearClipPlane=40-Mathf.Max(5,size*1.3f);
            Grab(cam,x,y);Object.DestroyImmediate(cam.gameObject);
        }
        void Grab(Camera cam,int x,int y)
        {
            var rt=RenderTexture.GetTemporary(SW,SH,24);var keep=cam.targetTexture;var last=RenderTexture.active;
            try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;bossSheet.ReadPixels(new Rect(0,0,SW,SH),x*SW,bossSheet.height-(y+1)*SH);bossSheet.Apply();}
            finally{cam.targetTexture=keep;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);}
        }
        float Yaw(float about)=>Quaternion.LookRotation(-(Quaternion.Euler(0,about,0)*Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized)).eulerAngles.y;
        Vector3 Body()=>king.transform.position+Vector3.up*2.4f;
        void Contact(int y)
        {
            View(Body(),3.4f,Yaw(0),6,0,y);View(Body(),3.4f,Yaw(180),6,1,y);View(Body(),3.4f,Yaw(-90),6,2,y);View(Body(),3.4f,Yaw(90),6,3,y);
            View((king.transform.position+p.transform.position)*.5f,11,Yaw(40),62,4,y);
            if(p.playerCamera)Grab(p.playerCamera,5,y);
        }
        // Brings him to his feet in the hall.
        MoveK(hall.TransformPoint(0,0,8));
        for(int i=0;i<9;i++)yield return null;
        king.Challenge();
        for(int i=0;i<600 && king.Phase=="Rise";i++)yield return null;
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");
        MonsterStrike S(string id)=>System.Array.Find(regent.attacks,a=>a.id==id);
        foreach(var id in ids)
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            bool unbound=row>=16;
            if(id=="Awakening")
            {
                king.Life.TakeDamage(king.Life.CurrentHealth-Mathf.FloorToInt(king.Life.BaseMaxHealth*.49f));
                float from=Time.time;int k=0;
                for(int i=0;i<1200 && (king.Stage==1 || king.Awakening);i++)
                {
                    if(k<SCols && Time.time-from>=k*.9f){if(k==3)Contact(row+1);View(Body(),3.4f,Yaw(50),6,k++,row);}
                    yield return null;
                }
                lines.Add($"rows {row}-{row+1}: awakening into the Unbound ({Time.time-from:F1}s)");
                Check(king.Stage==2,"the awakening photographed and the Unbound stands");
                king.Puppet=true;row+=2;continue;
            }
            Face(id=="Descent" || id=="Fall" || id=="Procession" || id=="WaveHigh"?9:4.5f);
            yield return null;
            var move=S(id);
            float length=move==null?2.2f:move.startup+move.active+move.recovery;
            float contact=move==null?.5f:move.startup/length;
            if(unbound)king.Unleash(id);else king.Command(id);
            float began=Time.time;int mark=0;bool shotContact=false;
            while(Time.time-began<length*1.05f)
            {
                float t=(Time.time-began)/length;
                while(mark<SCols && t>=sheetMarks[mark]){View(Body(),3.4f,Yaw(50),6,mark,row);mark++;}
                if(!shotContact && t>=contact){Contact(row+1);shotContact=true;}
                yield return null;
            }
            lines.Add($"rows {row}-{row+1}: {(unbound?"Unbound ":"")}{id}  ({length:F2}s, contact at {contact*length:F2}s)");
            Check(mark==SCols && shotContact,$"{(unbound?"Unbound ":"")}{id} photographed");
            row+=2;
        }
        Directory.CreateDirectory("Logs/Combat/Anim");
        File.WriteAllBytes("Logs/Combat/Anim/Boss.png",bossSheet.EncodeToPNG());
        File.WriteAllLines("Logs/Combat/Anim/Boss.txt",lines);
        life.Invulnerable=false;
    }
}
