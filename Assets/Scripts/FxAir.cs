using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The air of each place, round whoever is looking: dust that a torch picks out of the dark, ash and embers over the crimson deep
// and the foundry, cold motes in the crystal hollows and by the throne, a low mist in the abyss, fireflies in camp after dusk.
// It follows the mood the place already has (WorldMood). The dust is lit where it hangs, so in the dark there is nothing to
// see, and a light carried into a room shows the room's air. No text, no sign: it gives nothing away.
public sealed class FxAir : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin(){var o=new GameObject("Fx air");DontDestroyOnLoad(o);o.AddComponent<FxAir>();}
    readonly object[] slots={new(),new(),new(),new()};
    // What else a place has is written in the effect book, with where it is found (areas.py, Ambience): which places, day or
    // night, how many a second, how near, how high, and whether it hangs from the roof, seeps from a wall or lies on the floor.
    string kept;readonly List<Fx.Effect> here=new();
    void Rest(string place,bool night,Transform eye,float k)
    {
        string now=place+(night?" night":" day");
        if(now!=kept)
        {
            foreach(var e in here)Fx.Forget(e);
            kept=now;here.Clear();
            foreach(var e in Fx.All)
                if(e.rate>0 && !string.IsNullOrEmpty(e.places) && System.Array.IndexOf(e.places.Split(','),place)>=0 && (string.IsNullOrEmpty(e.when) || e.when==(night?"night":"day")))here.Add(e);
        }
        foreach(var e in here)
            for(int n=Fx.Owed(e,e.rate*k,2);n>0;n--)
            {
                float turn=Fx.R01()<.8f?Fx.R(-55,55):Fx.R(-180,180);
                var way=Quaternion.Euler(0,eye.eulerAngles.y+turn,0)*Vector3.forward;
                var at=eye.position+way*Mathf.Lerp(e.zone[0],e.zone[1],Mathf.Sqrt(Fx.R01()));
                // Not through a wall: what would be beyond one is this side of it.
                bool wall=Physics.Raycast(eye.position,way,out var face,Vector3.Distance(eye.position,at)+(e.at=="wall"?6:0),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if(wall && e.at!="wall"){if(face.distance<e.zone[0])continue;at=eye.position+way*(face.distance-.35f);}
                Vector3 toward=default;
                if(e.at=="wall")
                {
                    if(!wall || face.distance<e.zone[0] || Mathf.Abs(face.normal.y)>.4f || face.collider.GetComponentInParent<Health>())continue;
                    at=face.point+face.normal*.05f+Vector3.up*Fx.R(e.zone[2],e.zone[3]);toward=face.normal;
                }
                else if(e.at=="roof")
                {
                    if(!Physics.Raycast(at,Vector3.up,out var roof,14,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                    at=roof.point+Vector3.down*.05f;
                }
                else if(e.at=="ground"){if(!Under(at,out at))continue;}
                else at.y=eye.position.y+Fx.R(e.zone[2],e.zone[3]);
                Fx.Play(e.name,at,e.Tint,toward);
                // A drop that falls lands, when it would.
                if(!string.IsNullOrEmpty(e.then) && Under(at+Vector3.down*.1f,out var floor,16))
                    Fx.After(Mathf.Sqrt(2*Mathf.Max(.1f,at.y-floor.y)/(9.81f*.9f)),e.then,floor,Fx.Get(e.then)?.Tint??Color.white);
            }
    }
    static bool Under(Vector3 at,out Vector3 floor,float most=5)
    {
        floor=at;if(!Physics.Raycast(at,Vector3.down,out var hit,most,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.normal.y<.7f)return false;
        floor=hit.point+Vector3.up*.04f;return true;
    }
    static bool Night(float h)=>h>19.6f || h<5.2f;
    void Update()
    {
        if(!Fx.On || !GameSettings.Atmosphere)return;
        var mood=WorldMood.Live;var cam=Camera.main;
        if(!mood || !cam || string.IsNullOrEmpty(mood.Place))return;
        float k=(GameSettings.ReducedMotion?.4f:1)*(GameSettings.Lighting==0?.5f:1);
        var eye=cam.transform;
        string place=mood.Place;
        Rest(place,Night(mood.Hour),eye,k);
        void Some(int slot,string name,float rate,Color tint,float near,float far,float low,float high)
        {
            for(int n=Fx.Owed(slots[slot],rate*k,3);n>0;n--)
            {
                // Three in four before the eye, the rest round about, so a turn of the head finds the air already there.
                float turn=Fx.R01()<.75f?Fx.R(-58,58):Fx.R(-180,180);
                var way=Quaternion.Euler(0,eye.eulerAngles.y+turn,0)*Vector3.forward;
                var at=eye.position+way*Mathf.Lerp(near,far,Mathf.Sqrt(Fx.R01()));at.y=eye.position.y+Fx.R(low,high);
                Fx.Play(name,at,tint);
            }
        }
        bool open=place is "day" or "guild" && SceneManager.GetActiveScene().name!="GuildScene";
        if(open)
        {
            if(Night(mood.Hour))Some(0,"air_firefly",1.3f,new Color(.75f,1,.32f),3,12,-1.3f,1.2f);
            else Some(0,"air_mote",5,new Color(1,.97f,.85f),1.2f,7,-1.2f,1.6f);
            return;
        }
        // Dust hangs everywhere under a roof.
        Some(0,"air_mote",place=="guild"?9:16,new Color(1,.95f,.86f),.8f,6.5f,-1.4f,1.5f);
        switch(place)
        {
            case "crimson":Some(1,"air_ash",7,Color.white,1.5f,8,-.4f,2.6f);Some(2,"air_ember",7,new Color(1,.24f,.10f),2,10,-1.4f,1.4f);break;
            case "foundry" or "eternal":Some(1,"air_ash",5,Color.white,1.5f,8,-.4f,2.6f);Some(2,"air_ember",13,new Color(1,.46f,.13f),2,11,-1.4f,1.6f);break;
            case "works":Some(2,"air_ember",.8f,new Color(1,.5f,.16f),3,11,-1.4f,1);break;
            case "hollows":Some(1,"air_snow",9,new Color(.35f,.85f,1),1.5f,9,-1.3f,2);break;
            case "throne":Some(1,"air_snow",11,new Color(.42f,.68f,1),1.5f,10,-1,3);Some(3,"air_mist",1,new Color(.62f,.74f,1),3,10,-1.5f,-1.1f);break;
            case "abyss" or "below":Some(3,"air_mist",1.6f,new Color(.75f,.82f,1),3,11,-1.5f,-1);break;
            case "buried":Some(1,"air_mote",9,new Color(1,.86f,.6f),1,7,-.2f,2.4f);break;
        }
    }
}
