using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// How near a Vigil Saint comes, and what happens then: from every side, in both views.   batch: -executeMethod CathedralTrial.Saint
public static partial class CathedralTrial
{
    [MenuItem("Dungeon/Drowned Cathedral/Try the statue that follows")] public static void Saint()=>Begin("saint");
    static float Off(Component a){var d=a.transform.position-me.transform.position;d.y=0;return d.magnitude;}
    static void View(string name)
    {
        var cam=me.playerCamera;var target=RenderTexture.GetTemporary(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);var last=RenderTexture.active;var had=cam.targetTexture;
        cam.targetTexture=target;cam.Render();RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
        System.IO.Directory.CreateDirectory("Logs/Combat/Cathedral");System.IO.File.WriteAllBytes("Logs/Combat/Cathedral/"+name+".png",tex.EncodeToPNG());
        RenderTexture.active=last;cam.targetTexture=had;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(tex);
    }
    static IEnumerable Statue()
    {
        CathedralTide.Force=0;for(int n=0;n<4 && world.plan.day<3;n++){world.Grow();foreach(var _ in Wait(.7f))yield return null;}
        foreach(var _ in Wait(1))yield return null;Clear();var plan=world.plan;
        int dry=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>!plan.rooms[i].azure && CathedralPlan.Shape(plan,i).cut<.01f).OrderByDescending(i=>plan.rooms[i].module=="Choir Stalls"?99:plan.rooms[i].width*plan.rooms[i].length/1000).First();
        var floor=world.Rooms[dry];Vector3 At(float x,float z)=>Ground(floor.TransformPoint(x,0,z));var outside=me.GetComponent<ThirdPersonAnimationTest>();
        foreach(bool third in new[]{false,true})
        {
            outside.SetThirdPerson(third);string view=third?"from behind the shoulder":"through its own eyes";var got=new List<string>();int near=0,broke=0;
            foreach(int turn in new[]{0,40,-40,75,-75})
            {
                // The player looks along the hall; it comes from behind, and from either side of that.
                var stands=At(0,1);VigilSaint one=null;float least=99;var from=Ground(stands+Quaternion.Euler(0,turn,0)*-floor.forward*5);
                foreach(var _ in Turned(stands,from,floor.forward,9,(s,d)=>{one=s;least=d;},turn==0?"Close-"+(third?"Third":"First"):null))yield return null;
                if(least<1.45f)near++;if(one && one.Now!=VigilSaint.Phase.Vigil)broke++;got.Add($"{turn}: {least:0.00} m {(one?one.Now.ToString():"gone")}{(one && one.Watched?" watched":"")}");Clear();yield return null;
            }
            Ok(near==5,$"{view}: it comes right up to whoever does not look ({string.Join(", ",got)})");Ok(broke==5,$"{view}: and there what is in it breaks out by itself ({broke} of 5)");
        }
        outside.SetThirdPerson(false);
        foreach(var _ in Statue2(At,floor))yield return null;
    }
    // One is seen, whoever saw it looks another way, and it comes. How near it got while it was still a statue.
    static IEnumerable Turned(Vector3 stands,Vector3 from,Vector3 looks,float seconds,System.Action<VigilSaint,float> done,string shot)
    {
        Put(stands,from);var saint=Bring("VigilSaint",from,stands).GetComponent<VigilSaint>();foreach(var _ in Wait(.6f))yield return null;
        Put(stands,stands+looks*5);float near=99;bool taken=false;
        for(float until=Time.time+seconds;Time.time<until && saint && saint.Now==VigilSaint.Phase.Vigil;)
        {
            near=Mathf.Min(near,Off(saint));if(shot!=null && !taken && near<1.4f){taken=true;foreach(var _ in Wait(.2f))yield return null;View(shot+"-View");Shot(shot,saint.transform,new Vector3(2.6f,1.6f,1.2f),new Vector3(0,1.2f,.6f));}
            yield return null;
        }
        if(shot!=null && !taken && saint){View(shot+"-View");Shot(shot,saint.transform,new Vector3(2.6f,1.6f,1.2f),new Vector3(0,1.2f,.6f));}
        done(saint,near);
    }
    static IEnumerable Statue2(System.Func<float,float,Vector3> At,Transform floor)
    {
        // Whoever goes up to it with their eyes on it is safe, and may light a candle.
        var stands=At(0,1);var saint=Bring("VigilSaint",At(0,-2),stands).GetComponent<VigilSaint>();Put(stands,At(0,-2));foreach(var _ in Wait(.6f))yield return null;
        Put(Ground(saint.transform.position+saint.transform.forward*1.3f,1),saint.transform.position);foreach(var _ in Wait(4))yield return null;
        Ok(saint.Now==VigilSaint.Phase.Vigil && saint.Watched,$"stand {Off(saint):0.0} m before it and look at it, and it is a statue");
        // Turned round too late.
        Put(stands,stands+floor.forward*5);foreach(var _ in Until(()=>Off(saint)<1.35f,8))yield return null;foreach(var _ in Wait(.3f))yield return null;bool early=saint.Now==VigilSaint.Phase.Vigil;
        Put(stands,saint.transform.position);foreach(var _ in Wait(1.2f))yield return null;
        Ok(early && saint.Now==VigilSaint.Phase.Breaking && saint.ByItself,$"turn round once it is at your back, and it breaks open before your eyes (before {early}, now {saint.Now}, by itself {saint.ByItself}, {Off(saint):0.00} m, watched {saint.Watched})");View("Close-Turned-View");
        // Stand there all the while: what comes out has room, and hunts.
        var self=saint.GetComponent<MonsterBrain>();foreach(var _ in Until(()=>self.data.tribe==Tribe.Immured,9))yield return null;float gap=Off(self);View("Close-Out-View");
        Ok(self.data.tribe==Tribe.Immured && self.enabled && gap>.7f && gap<2.2f,$"what was in it stands {gap:0.00} m off, and lives");
        foreach(var _ in Until(()=>self.Strike!=null,9))yield return null;Ok(self.Strike!=null && self.Target,"and goes for whoever it came for");
        // A second one waits its turn.
        Put(stands,stands+floor.forward*5);var next=Bring("VigilSaint",At(1.5f,-2),stands).GetComponent<VigilSaint>();
        foreach(var _ in Until(()=>Off(next)<1.35f,10))yield return null;foreach(var _ in Wait(2.5f))yield return null;Ok(next.Now==VigilSaint.Phase.Vigil,$"while that one lives the next stays shut ({Off(next):0.00} m off)");
        life.Invulnerable=true;self.Life.ReceiveHit(Blow(self.transform.position+Vector3.up*.6f,9999));foreach(var _ in Until(()=>next.Now!=VigilSaint.Phase.Vigil,14)){if(Time.frameCount%30==0)Put(me.transform.position,me.transform.position+floor.forward*5);yield return null;}
        Ok(next.Now==VigilSaint.Phase.Breaking,"and when it is dead, it does not");Clear();
        // Away in time.
        var third=Bring("VigilSaint",At(0,-2),stands).GetComponent<VigilSaint>();Put(stands,At(0,-2));foreach(var _ in Wait(.6f))yield return null;Put(stands,stands+floor.forward*5);
        foreach(var _ in Until(()=>Off(third)<1.35f,8))yield return null;foreach(var _ in Wait(.3f))yield return null;Put(At(0,5),third.transform.position);foreach(var _ in Wait(2))yield return null;
        Ok(third.Now==VigilSaint.Phase.Vigil && Off(third)>2.4f,"get away from it in that moment, and turn, and it is a statue again");Clear();
    }
}
