using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The effect book, to be leafed through in the game itself: a page of the developer console (F5 steps to EFFECTS; [ and ] choose,
// Enter plays it three strides ahead). Development builds and the editor only, as the console is.
public static class FxGallery
{
    static readonly string[] areas={"Ambience","Dungeon","Character","Enemy","Weapon","Magic"};
    static int area,index;static string last="";
    static List<Fx.Effect> Some=>Fx.All.Where(e=>e.area==areas[area]).OrderBy(e=>e.name,StringComparer.Ordinal).ToList();
    public static string Text()
    {
        if(!Fx.Ready)return "The effect book is not here, or this machine cannot draw it.";
        var some=Some;index=Mathf.Clamp(index,0,Mathf.Max(0,some.Count-1));
        return $"{Fx.All.Count()} effects.  {areas[area]}: {some.Count}\nNow   {index+1} of {some.Count}   {(some.Count>0?some[index].name:"-")}\nLast  {last}\n"+
            $"Drawn {Fx.Played} so far.  Particle systems {Fx.Systems}, awake {Fx.Awake}.  Marks {FxMarks.Live}.";
    }
    static string Play(int step)
    {
        var some=Some;var cam=Camera.main;if(some.Count==0 || !cam)return "nothing to play";
        index=(index+step+some.Count)%some.Count;var e=some[index];last=e.name;
        var ahead=cam.transform.position+FxCast.Flat(cam.transform.forward)*3;
        var at=ahead+Vector3.down*.3f;
        if(e.at is "ground" or "feet" or "zone" && Physics.Raycast(ahead,Vector3.down,out var floor,5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))at=floor.point+Vector3.up*.05f;
        else if(e.at=="roof")at=FxWorks.Roof(ahead,8);
        // One that lasts is shown for two seconds.
        if(e.rate>0){int n=Mathf.Clamp(Mathf.RoundToInt(e.rate*2),2,60);for(int i=0;i<n;i++)Fx.After(i*2f/n,e.name,at+Fx.Any()*(e.at=="zone"?1.2f:.15f),e.Tint);}
        else Fx.Play(e.name,at,e.Tint,-cam.transform.forward*.6f+Vector3.up*.2f);
        return e.name+(string.IsNullOrEmpty(e.at)?"":"  ("+e.at+")");
    }
    public static List<(string,Func<string>)> Controls()=>new()
    {
        ("Play the next effect",()=>Play(1)),("Play it again",()=>Play(0)),("Play the one before",()=>Play(-1)),
        ("Next area",()=>{area=(area+1)%areas.Length;index=0;return areas[area];}),
        ("Play ten in a row",()=>{for(int i=0;i<10;i++)Play(1);return "ten";}),
    };
}
