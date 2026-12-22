using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 23: character appearance in the guild. The player wears pieces on the right bones, hoods and helms
// tuck the hair away, colours and skin tones apply, locked pieces can be tried but not kept, gold pieces are bought,
// the mirror opens, previews, cancels and saves, presets keep looks, and pieces stay with the body while it moves.
// Photographs the looks through the mirror's own camera (Logs/Appearance/Looks.png, Motion.png).
//   -executeMethod AppearanceCheck.Run   prints "APPEARANCE results N checks, M failures"
[InitializeOnLoad]
public static class AppearanceCheck
{
    const string Key="Dungeon.AppearanceCheck";
    static int checks,fails;
    static IEnumerator job;
    static readonly Dictionary<string,string> kept=new();
    static AppearanceCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("APPEARANCE FAIL "+what);}else Debug.Log("APPEARANCE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        Restore();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"APPEARANCE results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    // The check changes the player's saved look and guild record; both are put back afterwards.
    static readonly string[] Keys={"Dungeon.Look","Dungeon.Look.Bought","Dungeon.Look.Preset0","Dungeon.Look.Preset1","Dungeon.Look.Preset2",GuildStanding.StorageKey+".Done",GuildStanding.StorageKey+".Reputation"};
    static void Remember(){foreach(var k in Keys)kept[k]=PlayerPrefs.HasKey(k)?(k.EndsWith("Reputation")?"#"+PlayerPrefs.GetInt(k):PlayerPrefs.GetString(k)):null;}
    static void Restore()
    {
        foreach(var k in Keys)
        {
            if(!kept.TryGetValue(k,out var v))continue;
            if(v==null)PlayerPrefs.DeleteKey(k);else if(v.StartsWith("#"))PlayerPrefs.SetInt(k,int.Parse(v.Substring(1)));else PlayerPrefs.SetString(k,v);
        }
        PlayerPrefs.Save();
    }
    static IEnumerable<object> Wait(float seconds){for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end;)yield return null;}
    static Transform Bone(WornLook w,string name)=>w.Skin.bones.FirstOrDefault(b=>b && b.name==name);
    static GameObject Piece(WornLook w,string id)=>w.Worn.FirstOrDefault(g=>g && g.name=="Look "+id);
    // A piece that bends has the whole body's bounds, so its mesh is measured as it stands.
    static Bounds Box(GameObject g)
    {
        Bounds? all=null;
        void Add(Bounds b){if(all is Bounds a){a.Encapsulate(b);all=a;}else all=b;}
        foreach(var r in g.GetComponentsInChildren<Renderer>())
        {
            if(!(r is SkinnedMeshRenderer s)){Add(r.bounds);continue;}
            var m=new Mesh();s.BakeMesh(m,true);var to=s.transform.localToWorldMatrix;var v=m.vertices;
            var b=new Bounds(to.MultiplyPoint3x4(v[0]),Vector3.zero);foreach(var p in v)b.Encapsulate(to.MultiplyPoint3x4(p));
            UnityEngine.Object.Destroy(m);Add(b);
        }
        return all??new Bounds(g.transform.position,Vector3.zero);
    }
    // On a bone: riding it, or skinned to it among others.
    static bool On(GameObject g,Transform bone)=>g && bone && (g.transform.parent==bone || g.TryGetComponent<SkinnedMeshRenderer>(out var s) && s.bones.Contains(bone));
    static bool Shows(WornLook w,string id){var g=Piece(w,id);return g && g.activeInHierarchy;}
    static Color Base(Renderer r,string mat)=>r.materials.First(m=>m.name.StartsWith(mat)).GetColor("_BaseColor");
    static IEnumerator Play()
    {
        while(!DungeonParty.Local<PlayerAttack>())yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        foreach(var _ in Wait(1.5f))yield return null;
        Remember();
        Appearance.ResetAppearance();GuildStanding.ResetStanding();
        foreach(var _ in Wait(.3f))yield return null;
        var w=me.GetComponent<WornLook>();
        Ok(w && w.Skin,"the player body wears a look (WornLook installed and bound)");
        if(!w || !w.Skin)yield break;
        Ok(AppearanceParts.Set && Appearance.Pieces.All(p=>AppearanceParts.Set.Of(p.id).Any()) && AppearanceParts.Set.pieces.All(n=>AppearanceParts.Set.transform.Find(n)),
            $"every piece in the catalogue is in the built model ({Appearance.Pieces.Length} pieces, {AppearanceParts.Set?.pieces.Length} meshes)");
        var first=Appearance.Saved;
        Ok(w.Worn.Count==1 && Shows(w,"Face_Drawn") && first.eyes==0 && first.brows==0 && first.pupil==0 && first.eyeColour==0,$"a new character has the drawn face and nothing else ({w.Worn.Count} worn)");
        // A look kept without a face stays without one.
        Ok(JsonUtility.FromJson<Appearance.Look>("{\"hair\":\"Hair_Crop\"}").face=="" && JsonUtility.FromJson<Appearance.Look>("{\"face\":\"\"}").face=="","a look kept without a face loads without one");
        var clay=w.Skin.material.GetColor("_BaseColor");
        Ok(clay==Appearance.Skins[0].colour,$"the default skin is the natural first tone, not the grey-blue clay ({clay})");
        var head=Bone(w,"Head");var chest=Bone(w,"Chest");var hips=Bone(w,"Hips");
        var look=new Appearance.Look{hair="Hair_Topknot",face="Face_Brows",cloak="Cloak_Short",extra="Acc_Pouch",skin=2,hairColour=3,dye=2,trim=1};
        Appearance.Preview(look);
        yield return null;yield return null;
        // A piece can come in several cuts, one of them shown (LookLayers): the pieces are counted, not their cuts.
        string[] four={look.hair,look.face,look.cloak,look.extra};
        Ok(four.All(id=>w.Worn.Any(g=>g.name.Contains(id))) && w.Worn.All(g=>four.Any(id=>g.name.Contains(id))),$"four pieces worn, and no other ({string.Join(", ",w.Worn.Select(g=>g.name))})");
        var hair=Piece(w,"Hair_Topknot");var cloak=Piece(w,"Cloak_Short");var pouch=Piece(w,"Acc_Pouch");
        Ok(On(hair,head) && On(cloak,chest) && On(pouch,hips),"each piece is on its own bone");
        if(!hair || !cloak || !pouch)yield break;
        var hb=Box(hair);float scale=me.transform.lossyScale.y;
        Ok(hb.center.y>head.position.y && Vector3.Distance(hb.center,head.position)<.45f*scale,$"the hair sits on the head ({Vector3.Distance(hb.center,head.position):0.00} m from the head bone, above it)");
        var fwd=me.transform.forward;
        Ok(Vector3.Dot(Box(cloak).center-chest.position,fwd)<-.05f,"the cloak hangs behind");
        Ok(Box(Piece(w,"Face_Brows")).center.y>chest.position.y && Vector3.Dot(Box(Piece(w,"Face_Brows")).center-head.position,fwd)>.05f,"the face is on the front of the head");
        var hr=hair.GetComponentInChildren<Renderer>();
        Ok(Base(hr,"Hair")==Appearance.HairColours[3].colour,"hair colour applied");
        Ok(Base(cloak.GetComponentInChildren<Renderer>(),"Cloth")==Appearance.Dyes[2].colour,"cloth dye applied");
        Ok(w.Skin.material.GetColor("_BaseColor")==Appearance.Skins[2].colour,"skin tone applied");
        // Hoods and helmets tuck the hair away.
        look.head="Hood_Cowl";Appearance.Preview(look);yield return null;yield return null;
        Ok(!Piece(w,"Hair_Topknot") && Piece(w,"Hood_Cowl"),"a hood hides the hair under it");
        // Locked: rank D helm with a new guild record cannot be kept, only tried.
        look.head="Helm_Kettle";Appearance.Preview(look);yield return null;yield return null;
        Ok(Piece(w,"Helm_Kettle"),"a locked helm can be tried on");
        Ok(!Appearance.Keep(look,out var msg) && msg.Contains("Kettle"),"a locked helm cannot be kept ("+msg+")");
        GuildStanding.Award("appearance-check",120,"check");
        Ok(Appearance.Owns("rank:D",""),"rank D unlocks the kettle helm");
        // Bought with gold at the guild.
        var bag=me.GetComponent<Inventory>();bag.gold=200;
        var pauldron=Appearance.Find("Acc_Pauldron").Value;
        Ok(!Appearance.Owns(pauldron.unlock,pauldron.id),"the shoulder guard starts unowned");
        Ok(Appearance.Buy(bag,pauldron.unlock,pauldron.id,out msg) && bag.gold==50 && Appearance.Owns(pauldron.unlock,pauldron.id),"buying the shoulder guard takes 150 gold ("+msg+")");
        Ok(!Appearance.Buy(bag,pauldron.unlock,pauldron.id,out _) && bag.gold==50,"it is not sold twice");
        look.extra="Acc_Pauldron";
        Ok(Appearance.Keep(look,out msg),"the look is kept once everything in it is owned ("+msg+")");
        Ok(PlayerPrefs.GetString("Dungeon.Look").Contains("Acc_Pauldron") && Appearance.Saved.head=="Helm_Kettle","the look is saved");
        yield return null;yield return null;
        Ok(On(Piece(w,"Acc_Pauldron"),Bone(w,"LeftShoulderHelp")),"the shoulder guard goes with the shoulder");
        foreach(var _ in Layers(me,w))yield return null;
        // The mirror: open, try, cancel; open, try, save.
        var mirror=AppearanceMirror.Live;
        Ok(mirror && mirror.Open() && mirror.IsOpen && me.GetComponent<CombatController>().MenuOpen && mirror.Preview,"the mirror opens with its own camera and holds the player still");
        var trial=mirror.Editing.Copy();trial.head="";trial.hair="Hair_Long";trial.cloak="Cloak_Mantle";
        mirror.Choose(trial);yield return null;yield return null;
        Ok(Piece(w,"Hair_Long") && Piece(w,"Cloak_Mantle"),"choices show at once on the real character");
        mirror.Cancel();yield return null;yield return null;
        Ok(!mirror.IsOpen && !me.GetComponent<CombatController>().MenuOpen && Piece(w,"Helm_Kettle") && !Piece(w,"Cloak_Mantle"),"cancel puts the kept look back");
        mirror.Open();trial=mirror.Editing.Copy();trial.cloak="Cloak_Long";trial.dye=0;mirror.Choose(trial);
        Ok(!mirror.Save() && mirror.IsOpen,"the mirror refuses to keep a cloak not yet earned");
        GuildStanding.Award("appearance-check-2",120,"check");
        Ok(mirror.Save() && !mirror.IsOpen && Appearance.Saved.cloak=="Cloak_Long","after rank C the long cloak is kept");
        // The mirror's pages: the camera comes close for the head and stands back for the clothes.
        mirror.Open();mirror.GoTo(AppearanceMirror.Page.Head);foreach(var _ in Wait(.8f))yield return null;float near=mirror.Zoom;
        mirror.GoTo(AppearanceMirror.Page.Clothes);foreach(var _ in Wait(.8f))yield return null;
        Ok(near>.85f && mirror.Zoom<.2f,$"the mirror comes close for the head and stands back for the clothes ({near:0.00}, {mirror.Zoom:0.00})");
        mirror.Cancel();yield return null;
        // Presets.
        Appearance.StorePreset(1,new Appearance.Look{hair="Hair_Braid",face="Face_Eyes",extra="Acc_Scarf",hairColour=4});
        Ok(Appearance.Preset(1)?.hair=="Hair_Braid" && Appearance.Preset(0)==null,"a preset keeps a look in its slot");
        Ok(Appearance.Pieces.All(p=>p.unlock=="" || Appearance.Describe(p.unlock)!=""),"every locked piece says how it is earned");
        // Stays with the body: hair on the head and cloak on the back through a turn and a sprint.
        Appearance.Preview(new Appearance.Look{hair="Hair_Long",cloak="Cloak_Long",face="Face_Beard"});yield return null;yield return null;
        var cc=me.GetComponent<CharacterController>();float worst=0,turned=0;
        for(int f=0;f<90;f++)
        {
            me.transform.Rotate(0,4,0);turned+=4;
            if(cc && cc.enabled)cc.Move(me.transform.forward*.06f+Vector3.down*.05f);
            yield return null;
            var hl=Piece(w,"Hair_Long");if(!hl)break;
            worst=Mathf.Max(worst,Vector3.Distance(Box(hl).center,head.position));
        }
        Ok(worst>0 && worst<.6f*scale,$"the hair stays on the head while turning and moving (worst {worst:0.00} m)");
        // Photographs through the mirror camera.
        Directory.CreateDirectory("Logs/Appearance");
        var looks=new[]
        {
            new Appearance.Look(),
            new Appearance.Look{hair="Hair_Crop",face="Face_Eyes",skin=1,hairColour=1},
            new Appearance.Look{hair="Hair_Topknot",face="Face_Brows",extra="Acc_Scarf",skin=3,hairColour=3,dye=0},
            new Appearance.Look{hair="Hair_Long",face="Face_Beard",cloak="Cloak_Long",skin=2,hairColour=0,dye=1},
            new Appearance.Look{head="Hood_Cowl",face="Face_Eyes",cloak="Cloak_Mantle",extra="Acc_Pouch",skin=4,dye=3,trim=2},
            new Appearance.Look{head="Hood_Peaked",face="Face_Brows",cloak="Cloak_Short",skin=5,dye=6},
            new Appearance.Look{head="Helm_Kettle",face="Face_Beard",extra="Acc_Pauldron",skin=1,dye=2,trim=1},
            new Appearance.Look{head="Helm_Nasal",face="Face_Eyes",cloak="Cloak_Mantle",skin=0,dye=4,trim=3},
            new Appearance.Look{head="Helm_Crested",face="Face_Brows",cloak="Cloak_Long",skin=3,dye=7,trim=0},
            new Appearance.Look{hair="Hair_Spikes",face="Face_Brows",extra="Acc_Pouch",skin=2,hairColour=5,dye=5},
            new Appearance.Look{hair="Hair_Braid",face="Face_Eyes",extra="Acc_Scarf",skin=1,hairColour=4,dye=1},
            new Appearance.Look{hair="Hair_Bob",face="Face_Drawn",outfit="Outfit_Tunic",dye2=1,head="Hat_Pointed",extra="Acc_Satchel",hairColour=7},
            new Appearance.Look{hair="Hair_Swept",face="Face_Drawn",beard="Beard_Full",outfit="Outfit_Shirt",dye2=2,wear="Wear_Spectacles",skin=8,hairColour=6,eyes=2},
            new Appearance.Look{hair="Hair_Curls",face="Face_Drawn",beard="Beard_Goatee",outfit="Outfit_Doublet",dye2=6,cloak="Cloak_Mantle",dye=6,skin=9,hairColour=1,eyes=1,brows=3},
            new Appearance.Look{hair="Hair_Crest",face="Face_Drawn",outfit="Outfit_Wraps",dye2=8,dye=2,wear="Wear_Eyepatch",skin=10,hairColour=1,eyes=3,brows=2},
            new Appearance.Look{hair="Hair_Long",face="Face_Drawn",beard="Beard_Braided",head="Hat_Crown",cloak="Cloak_Fur",outfit="Outfit_Doublet",dye2=4,dye=4,hairColour=9,brows=5},
            new Appearance.Look{hair="Hair_Crop",face="Face_Drawn",head="Hat_Bandana",wear="Wear_Kerchief",cloak="Cloak_Ragged",outfit="Outfit_Wraps",dye=2,dye2=0,eyes=5,brows=1},
        };
        mirror.Open();
        var shots=new List<Texture2D>();
        foreach(var l in looks)
        {
            mirror.Choose(l);mirror.Zoom=.15f;
            foreach(var turn in new[]{180f,225f,0f})
            {
                mirror.Turn=turn;
                foreach(var _ in Wait(.15f))yield return null;
                shots.Add(Shoot(mirror.Preview));
            }
        }
        Sheet(shots,6,"Logs/Appearance/Looks.png");
        Ok(shots.Count==looks.Length*3,$"{shots.Count} mirror photographs");
        mirror.Cancel();
        Ok(Appearance.Shown.Same(Appearance.Saved),"closing the mirror leaves the kept look on");
        Ok(clay.a>0,"the default colour was read");
        Appearance.ResetAppearance();yield return null;yield return null;
        Ok(w.Worn.Count==1 && Shows(w,"Face_Drawn") && w.Skin.material.GetColor("_BaseColor")==clay,"a reset look is the drawn face in the default tone again");
    }
    // What a look does under hats, hoods and armour (LookLayers), and that a look kept before the newer slots still loads.
    static IEnumerable<object> Layers(PlayerAttack me,WornLook w)
    {
        var kept_=Appearance.Shown.Copy();
        var old=JsonUtility.FromJson<Appearance.Look>("{\"hair\":\"Hair_Topknot\",\"face\":\"Face_Beard\",\"cloak\":\"Cloak_Long\",\"skin\":2,\"dye\":7}");
        Ok(old.hair=="Hair_Topknot" && old.dye==7 && old.beard=="" && old.outfit=="" && old.wear=="" && old.dye2==0,"a look saved without the newer slots loads with nothing in them");
        var look=new Appearance.Look{hair="Hair_Bob",face="Face_Drawn",beard="Beard_Full",head="Hat_Wide",outfit="Outfit_Wraps",extra="Acc_Pauldron",dye2=4};
        Appearance.Preview(look);yield return null;yield return null;
        Ok(Shows(w,"Hair_Bob_Brim") && !Piece(w,"Hair_Bob"),"under a brimmed hat the hair is the cut made for it");
        Ok(Shows(w,"Beard_Full") && Piece(w,"Beard_Full"+LookLayers.Tucked) && !Shows(w,"Beard_Full"+LookLayers.Tucked),"a beard hangs free under a hat");
        Ok(Appearance.OutfitParts.All(p=>Shows(w,"Outfit_Wraps"+p)),"an outfit shows in all its parts");
        var top=Piece(w,"Outfit_Wraps_Top");var legs=Piece(w,"Outfit_Wraps_Legs");
        Ok(top && legs && Box(top).min.y>Box(legs).center.y && Box(legs).size.y>.3f,"its top is above its legs");
        Ok(Base(legs.GetComponentInChildren<Renderer>(),"Wear")==Appearance.Dyes[4].colour,"outfit dye applied");
        // Dressed in armour part by part, as WornArmor tells it.
        var root=w.Skin.transform.parent;string helm=null,chest=null;
        void Under()=>LookLayers.Settle(root,s=>s==GearSlot.Head?helm:s==GearSlot.Chest?chest:null);
        chest="LeatherChestModel";Under();
        Ok(!Shows(w,"Outfit_Wraps_Top") && !Shows(w,"Outfit_Wraps_Legs") && Shows(w,"Outfit_Wraps_Slim") && !Shows(w,"Acc_Pauldron"),"a chest piece puts away the clothes under it and the sash at its belt, and its own shoulder plates the shoulder guard");
        var face=Piece(w,"Face_Drawn").GetComponentInChildren<Renderer>();int parts=face.sharedMaterials.Length;
        helm="ChainmailHeadModel";Under();
        Ok(!Shows(w,"Hair_Bob_Brim") && !Shows(w,"Hat_Wide") && !Shows(w,"Beard_Full") && Shows(w,"Beard_Full"+LookLayers.Tucked),"a mail coif covers hair and hat and tucks the beard in");
        Ok(face.sharedMaterials.Length==parts-1,"the brows are not drawn under a helmet");
        helm=chest=null;Under();
        Ok(face.sharedMaterials.Length==parts && Shows(w,"Hair_Bob_Brim") && Shows(w,"Outfit_Wraps_Top"),"all of it is back when the armour comes off");
        look.head="Hood_Cowl";Appearance.Preview(look);yield return null;yield return null;
        Ok(!Piece(w,"Hair_Bob_Brim") && Shows(w,"Beard_Full"+LookLayers.Tucked) && !Shows(w,"Beard_Full"),"a hood tucks the beard in");
        // The cuts: one of each piece shows, and the right one.
        var set=AppearanceParts.Set;
        var missing=Appearance.Pieces.SelectMany(p=>LookLayers.Cuts(p.id).Select(c=>p.id+c)).Where(n=>set.Bone(n)==null).ToList();
        Ok(missing.Count==0,"every cut a piece can be asked for is in the model"+(missing.Count>0?": no "+string.Join(", ",missing):""));
        look=new Appearance.Look{face="Face_Drawn",head="Hood_Cowl",cloak="Cloak_Long",extra="Acc_Pouch",outfit="Outfit_Shirt"};
        Appearance.Preview(look);yield return null;yield return null;root=w.Skin.transform.parent;
        string Cuts(string id)=>string.Join(" ",new[]{id}.Concat(LookLayers.Cuts(id).Select(c=>id+c)).Where(n=>Shows(w,n)));
        void Cut(string id,string want,string what){string got=Cuts(id);Ok(got==id+want,what+(got==id+want?"":$" (shows \"{got}\")"));}
        Under();Cut("Hood_Cowl","","a hood lies over the shoulders");Cut("Cloak_Long",LookLayers.Tucked,"a cloak hangs from under it");Cut("Acc_Pouch","","pouches bring their own belt");
        chest="IronPlateChestModel";Under();
        Cut("Hood_Cowl",LookLayers.Inside,"over armour the hood goes down into the collar");Cut("Cloak_Long",LookLayers.Plate,"over armour the cloak hangs between the shoulders");Cut("Acc_Pouch",LookLayers.Hung,"the pouches hang on the armour's belt");
        helm="IronPlateHeadModel";Under();Ok(Cuts("Hood_Cowl")=="","a helmet hides the hood");
        helm=chest=null;Under();Cut("Cloak_Long",LookLayers.Tucked,"without the armour the cloak is as it was");
        Appearance.Preview(kept_);yield return null;yield return null;
    }
    static Texture2D Shoot(Camera cam)
    {
        var rt=cam.targetTexture;cam.Render();
        var prev=RenderTexture.active;RenderTexture.active=rt;
        var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();
        RenderTexture.active=prev;return t;
    }
    static void Sheet(List<Texture2D> shots,int across,string path)
    {
        int w=shots[0].width/2,h=shots[0].height/2,down=(shots.Count+across-1)/across;
        var sheet=new Texture2D(w*across,h*down,TextureFormat.RGB24,false);
        for(int i=0;i<shots.Count;i++)
        {
            int x=i%across,y=down-1-i/across;
            for(int py=0;py<h;py++)for(int px=0;px<w;px++)sheet.SetPixel(x*w+px,y*h+py,shots[i].GetPixelBilinear((px+.5f)/w,(py+.5f)/h));
        }
        sheet.Apply();File.WriteAllBytes(path,sheet.EncodeToPNG());
    }
}
