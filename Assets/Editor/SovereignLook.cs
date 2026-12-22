using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Pictures of the Last Sovereign in his own hall: for each action a strip from beside him and a strip through the player's
// own eyes, at even steps through the whole of it.
//   Unity -batchmode -executeMethod PhaseIIITest.SovereignLook [-look Throne,Rise,Decree,...]   ->  Logs/Combat/King/<name>.png
//   -behind over his shoulder, -before close in front of him, -near close behind him; -frames, -seconds, -cell width,height of one picture.
public static partial class PhaseIIITest
{
    public static void SovereignLook()
    {
        SessionState.SetInt("Kista.Seed",212);SessionState.SetInt("Kista.Force",2);
        Begin("kinglook","Assets/Scenes/CampScene.unity");
    }
    static string Arg(string name,string other)
    {
        var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);
        return i>=0 && i+1<a.Length?a[i+1]:other;
    }
    const int LCols=6;
    static IEnumerator SovereignLookRun(KistaWorld w,Transform hall)
    {
        var king=w.King;var life=p.GetComponent<Health>();var fight=p.GetComponent<CombatController>();
        life.Invulnerable=true;
        var asked=Arg("-look","Throne,Rise,March,Decree,Advance,Thronebreaker,Reprisal,Crownfall,Descent,Break,Awakening,Unbound,Fall,AzureThree,Blades,Procession,Echo,Shatter,Coronation,Death").Split(',').ToList();
        int steps=int.Parse(Arg("-frames","6"));var cell=Arg("-cell","480,360").Split(',').Select(int.Parse).ToArray();int LW=cell[0],LH=cell[1];
        Directory.CreateDirectory("Logs/Combat/King");
        float Flat(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        void Face(float distance,float side=0)
        {
            var f=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;
            var at=king.transform.position+f*distance+Vector3.Cross(Vector3.up,f)*side;
            if(NavMesh.SamplePosition(at,out var g,2,NavMesh.AllAreas))at=g.position;
            MoveK(at);p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-at,Vector3.up));
        }
        Texture2D page=null;
        void Page(){page=new Texture2D(LW*LCols,LH*2*Mathf.CeilToInt(steps/(float)LCols),TextureFormat.RGB24,false);}
        void Grab(Camera cam,int x,int y)
        {
            var rt=RenderTexture.GetTemporary(LW,LH,24,RenderTextureFormat.ARGB32);var keep=cam.targetTexture;var last=RenderTexture.active;
            try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;page.ReadPixels(new Rect(0,0,LW,LH),x*LW,page.height-(y+1)*LH);}
            finally{cam.targetTexture=keep;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);}
        }
        Vector3 eye=default,look=default;
        void Stage(Vector3 from,Vector3 to){eye=from;look=to;}
        void Frame(int k)
        {
            var cam=new GameObject("Observer").AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=52;cam.nearClipPlane=.1f;
            // The player's own camera decides how the picture is finished; the observer copies it.
            var mine=p.playerCamera;
            cam.CopyFrom(mine);cam.fieldOfView=52;cam.enabled=false;cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
            Grab(cam,k%LCols,k/LCols*2);Object.DestroyImmediate(cam.gameObject);
            Grab(mine,k%LCols,k/LCols*2+1);
        }
        void Save(string name){page.Apply();File.WriteAllBytes("Logs/Combat/King/"+name+".png",page.EncodeToPNG());Object.DestroyImmediate(page);Debug.Log("III look "+name);}
        bool before=Environment.GetCommandLineArgs().Contains("-before"),near=Environment.GetCommandLineArgs().Contains("-near");
        void Beside(float away=8.5f,float height=2.6f)
        {
            var f=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;var r=Vector3.Cross(Vector3.up,f);
            // -behind: from over his shoulder, where the mantle is.
            bool behind=System.Environment.GetCommandLineArgs().Contains("-behind");
            // -near: close behind him.
            if(near){Stage(king.transform.position+r*2.2f-f*5.6f+Vector3.up*2.6f,king.transform.position+Vector3.up*1.9f);return;}
            if(before){Stage(king.transform.position+r*2.6f+f*5.6f+Vector3.up*2.3f,king.transform.position+Vector3.up*2.35f);return;}
            var mid=king.transform.position+f*(behind?-.8f:1.6f);
            var from=mid+r*away*(behind?.62f:.8f)+f*away*(behind?-.72f:.6f)+Vector3.up*height;
            var local=hall.InverseTransformPoint(from);local.x=Mathf.Clamp(local.x,-11.5f,11.5f);local.z=Mathf.Clamp(local.z,-26,27);
            Stage(hall.TransformPoint(local),mid+Vector3.up*2.1f);
        }
        void Watch(){var to=king.Motion.Point("Core")-p.playerCamera.transform.position;p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(to,Vector3.up));p.playerCamera.transform.parent.localRotation=Quaternion.Euler(-Mathf.Asin(to.normalized.y)*Mathf.Rad2Deg*.75f,0,0);}
        IEnumerator Settle()
        {
            for(int i=0;i<900 && (king.Phase!="Idle" || RoyalHazard.Count>0 || fight.Phase!=CombatPhase.Ready);i++)yield return null;
            life.ConfigureState(life.BaseMaxHealth,life.BaseMaxHealth,false);king.posture.Clear();
            if(king.Puppet && king.Phase=="Idle" && NavMesh.SamplePosition(hall.TransformPoint(0,0,4),out var mid,2,NavMesh.AllAreas))
            {king.transform.SetPositionAndRotation(mid.position,Quaternion.LookRotation(-hall.forward));yield return null;}
        }
        IEnumerator Film(string name,float seconds,Action each=null)
        {
            Page();float began=Time.time,trail=0,high=0,under=9,tight=0,stir=0;int k=0;var buried=new Dictionary<string,(int n,float deep,int at)>();int seen=0;
            while(k<steps)
            {
                each?.Invoke();Watch();
                {
                    var f=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;var hem=king.Cape.Hem-king.transform.position;
                    trail=Mathf.Max(trail,-Vector3.Dot(hem,f));high=Mathf.Max(high,hem.y);under=Mathf.Min(under,hem.y);tight=Mathf.Max(tight,king.Cape.Worst);stir+=king.Cape.Travel;
                }
                if(Time.time-began>=seconds*k/(steps-1)-.001f)
                {
                    yield return new WaitForEndOfFrame();Frame(k++);
                    // Every corner of his cloth, as it is drawn, against every plate.
                    foreach(var c in king.GetComponentsInChildren<SovereignCape>())
                    {
                        var skin=c.GetComponent<SkinnedMeshRenderer>();var baked=new Mesh();skin.BakeMesh(baked,true);var to=skin.transform.localToWorldMatrix;
                        var worn=skin.sharedMesh.vertices;int nth=-1;float most=0;string into="";Vector3 lies=default;
                        foreach(var v in baked.vertices)
                        {
                            nth++;
                            float d=c.Buried(to.MultiplyPoint3x4(v),out var plate);seen++;if(d>most){most=d;into=plate;lies=worn[nth];}if(d<.02f)continue;
                            string key=c.name+" in "+plate;buried.TryGetValue(key,out var b);buried[key]=(b.n+1,Mathf.Max(b.deep,d),d>b.deep?k:b.at);
                        }
                        Object.DestroyImmediate(baked);
                        // Where on the cloth that was, and how its own points lie.
                        if(most>.06f)
                        {
                            var deep=new List<string>();for(int r=0;r<c.down;r++)for(int q=0;q<c.across;q++){float d=c.Buried(c.Point(q,r),out var plate);if(d>0)deep.Add($"{q},{r} {plate} {d:F2}");}
                            Debug.Log($"III clip at {name} {k}: {c.name} {most:F2} m in {into} at {lies.x:F2} {lies.y:F2}; points within: {string.Join("; ",deep.Take(14))}");
                        }
                    }
                }
                yield return null;
            }
            Save(name);
            Debug.Log($"III clip {name}: {100f*buried.Values.Sum(b=>b.n)/Mathf.Max(1,seen):F2}% of his cloth is more than 2 cm in his plates; "+string.Join(", ",buried.OrderByDescending(b=>b.Value.n).Take(8).Select(b=>$"{b.Key} {b.Value.n} ({b.Value.deep:F2} m, picture {b.Value.at})")));
            // The cloth follows, holds together, and stays off the stone.
            Check(tight<1.45f && (name=="Fall" || name=="Descent" || under>-.05f),$"the mantle holds together and lies on the floor, not in it ({name})");
            if(name=="March")Check(trail>1f && trail<4.8f && high<2.2f,"it trails behind him as he walks, low and heavy");
            if(name=="Descent")Check(high>3.5f,"it opens in the air");
            Debug.Log($"III cape {name}: trails {trail:F2} m, hem {under:F2} to {high:F2} m, longest link {tight:F2}, mean speed {stir/Mathf.Max(.01f,Time.time-began):F2} m/s");
        }
        king.Puppet=true;
        MoveK(king.Doorway(0,3));for(int i=0;i<6;i++)yield return null;
        if(asked.Contains("Throne"))
        {
            Stage(king.transform.position+king.transform.forward*6.5f+Vector3.Cross(Vector3.up,king.transform.forward)*3f+Vector3.up*1.2f,king.transform.position+Vector3.up*2.1f);
            var film=Film("Throne",3);while(film.MoveNext())yield return film.Current;
        }
        MoveK(king.transform.position+king.transform.forward*9.5f-Vector3.up*2);
        for(int i=0;i<60 && king.Phase=="Throne";i++)yield return null;
        Check(king.Phase=="Rise","he rises for whoever stands in the hall");
        if(asked.Contains("Rise"))
        {
            Stage(king.transform.position+king.transform.forward*7f+Vector3.Cross(Vector3.up,king.transform.forward)*3.4f+Vector3.up*.6f,king.transform.position+Vector3.up*2.3f);
            if(before)Beside();
            var film=Film("Rise",king.Motion.Length("Rise"));while(film.MoveNext())yield return film.Current;
        }
        for(int i=0;i<600 && king.Phase=="Rise";i++)yield return null;
        if(asked.Contains("March"))
        {
            MoveK(hall.TransformPoint(0,0,2));yield return null;Beside(8);
            var film=Film("March",3.2f,()=>Beside(8));while(film.MoveNext())yield return film.Current;
        }
        MoveK(hall.TransformPoint(0,0,-4));
        for(int i=0;i<900 && hall.InverseTransformPoint(king.transform.position).z>6;i++)yield return null;
        // Whoever steps round him is followed by the helm before the feet.
        if(asked.Contains("Gaze"))
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            var gaze=king.Gaze;float to=0,most=0,quick=0,last=gaze.Turned;Face(4.2f,2.1f);yield return null;
            var film=Film("Gaze",3.4f,()=>{Beside(5.4f,2.9f);king.transform.rotation=Quaternion.LookRotation(-hall.forward);quick=Mathf.Max(quick,Mathf.Abs(gaze.Turned-last)/Mathf.Max(.001f,Time.deltaTime));last=gaze.Turned;most=Mathf.Max(most,Mathf.Abs(last));to=last;});while(film.MoveNext())yield return film.Current;
            Debug.Log($"III gaze: turned {to:F0} degrees at the end, {most:F0} at most, {quick:F0} degrees a second at most");
            Check(Mathf.Abs(to)>12 && Mathf.Abs(to)<40 && quick<110,"his helm comes round after whoever stands to his side, slowly");
        }
        foreach(var id in asked)
        {
            if(id is "Throne" or "Rise" or "March" or "Gaze" or "Death")continue;
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            // Several blows as one movement: Decree>Reverse>Execute, one page to a string.
            if(id.Contains('>'))
            {
                var parts=id.Split('>');int stage=parts.Any(c=>king.Book.links.Any(l=>l.beats[0].clip==c && l.phase==2)) && !king.Book.links.Any(l=>l.beats[0].clip==parts[1] && l.phase!=2)?2:1;
                if(stage==2 && king.Stage==1){king.DevAwaken();for(int i=0;i<900 && king.Awakening;i++)yield return null;{var s=Settle();while(s.MoveNext())yield return s.Current;}}
                Face(3);yield return null;Beside(7.5f);int at=1,had=king.Linked;king.Flow=true;king.Onward=parts[1];king.Command(parts[0]);
                var film=Film(id.Replace('>','-'),float.Parse(Arg("-seconds","6")),()=>{Beside(7.5f);if(king.Linked>had){had=king.Linked;at++;king.Onward=at<parts.Length?parts[at]:"none";}});
                while(film.MoveNext())yield return film.Current;
                king.Flow=false;king.Onward="";continue;
            }
            if(king.Book.Action(id) is RoyalAction a)
            {
                if(a.phase==2 && king.Stage==1){king.DevAwaken();for(int i=0;i<900 && king.Awakening;i++)yield return null;{var s=Settle();while(s.MoveNext())yield return s.Current;}}
                Face(a.id is "Advance"?8:a.id is "Descent" or "Fall" or "Azure" or "AzurePair" or "AzureThree"?8.5f:a.id is "Procession" or "Thronebreaker" or "Echo" or "Blades" or "Shatter" or "Coronation"?6:3);
                yield return null;Beside(a.far>6?11:7.5f,a.beats[0].motion==RoyalMotion.Leap?3.6f:2.6f);
                float all=a.beats.Sum(b=>b.motion==RoyalMotion.Rush?.6f:b.strike!=""?Resources.Load<MonsterDefinition>("Kista/Regent").attacks.First(x=>x.id==b.strike).Duration:king.Motion.Length(b.clip));
                king.Command(id);Check(king.Act==a,id+" begins");
                var film=Film(id,all,before || near?()=>Beside():null);while(film.MoveNext())yield return film.Current;
                continue;
            }
            Face(4);yield return null;Beside(7.5f);
            float length=5;
            if(id=="Break"){king.posture.Clear();king.posture.Add(9999,king.transform.position);typeof(KistaSovereign).GetMethod("Break",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(king,null);length=6;}
            if(id=="Awakening"){king.DevAwaken();length=king.Motion.Length("Kneel")+king.Motion.Length("Awaken")+.6f;}
            {var film=Film(id,length,before || near?()=>Beside():null);while(film.MoveNext())yield return film.Current;}
        }
        if(asked.Contains("Death"))
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(4.5f);yield return null;Beside(7.5f);
            king.Life.Invulnerable=false;king.Life.TakeDamage(99999);
            var film=Film("Death",king.Motion.Length("Death")+.8f,before || near?()=>Beside():null);while(film.MoveNext())yield return film.Current;
        }
        life.Invulnerable=false;
    }
}
