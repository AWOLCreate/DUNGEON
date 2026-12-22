using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X milestone 2: the world's destination and biome definitions, and the check that guards them.
public static class PhaseXWorld
{
    const string Dir="Assets/Resources/World/";
    static T Asset<T>(string path) where T:ScriptableObject
    {
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!value){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}
        EditorUtility.SetDirty(value);return value;
    }
    static DepthRegion Region(string id,string title,int from,int to,string hex,string identity,params string[] themes)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out var light);
        return new DepthRegion{id=id,title=title,fromBand=from,toBand=to,light=light,identity=identity,themes=themes};
    }
    static DestinationDefinition Place(string file,string id,string title,int order,int min,int max,GuildRank rank,
        string description,string danger,string loot,string identity,string[] mechanics,DepthRegion[] regions,string signal,string[] events)
    {
        var d=Asset<DestinationDefinition>(Dir+file+".asset");
        d.id=id;d.title=title;d.order=order;d.difficultyMin=min;d.difficultyMax=max;d.requiredRank=rank;
        d.description=description;d.danger=danger;d.loot=loot;d.identity=identity;d.mechanics=mechanics;
        d.unlocked=true;d.days=3;d.travelCost=0;
        // Charted only once its kit, generation profile and architecture exist. Never flipped by hand here.
        d.playable=false;
        var b=d.biome=Asset<BiomeDefinition>(Dir+file+"Biome.asset");
        b.architecture=id;b.regions=regions;b.bossSignal=signal;b.events=events;
        b.kit??=new GameObject[0];b.spoils??=new ItemDefinition[0];b.residents??=new MonsterDefinition[0];
        return d;
    }
    // Hollowdeep goes on the expedition table once milestone 4 has validated it (tour, build and two-process rehearsal).
    public const bool Charted=true;
    // Hollowdeep had no boss sites until the Iron Colossus existed (milestone 14); it does now.
    public const bool Colossus=true;
    // The third destination. Its rooms, tide and kit come from CathedralBuild, its creatures, boss and spoils from
    // CathedralBestiary. It goes on the expedition table, and gets its boss site, once both have been imported; set this to
    // false to keep it off the table all the same.
    public const bool CathedralCharted=true;
    public static DestinationDefinition Cathedral()
    {
        var d=Place("Cathedral","cathedral","The Drowned Cathedral",2,3,5,GuildRank.C,
            "A sanctuary the sea took room by room. Its glass still holds colour under the water.",
            "High. The water rises and falls","Sacred artifacts, drowned silver and relic glass",
            "Flooded religious sanctuary: submerged naves, stained glass, half-drowned chambers and old tidal mechanisms.",
            new[]{"Rising and falling water","Water-dependent routes","Sluices, bells and floodgates","Statues that move unwatched","The drowned in procession","Aquatic creatures"},
            new[]{
                Region("narthex","The Tide Steps",0,1,"9fd6c8","Entrance stairs and porches the tide still uncovers.",CathedralRooms.Themes[0]),
                Region("nave","The Sunken Nave",2,4,"4fb0c0","Flooded aisles under intact glass.",CathedralRooms.Themes[1]),
                Region("crypt","The Reliquary Deep",5,5,"7fe0ff","Chambers that are only dry when the mechanisms say so.",CathedralRooms.Themes[2])},
            "Bells sounding under water",
            new[]{"Tide change","Sluice failure","Procession"});
        var depths=Asset<GenerationProfile>(Dir+"CathedralDepths.asset");
        // Alive: a boss, and residents of its own. No boss site without them.
        bool alive=d.biome.boss && d.biome.boss.prefab && d.biome.residents.Length>=3 && d.biome.residents.All(m=>m && m.prefab && CathedralEcology.Native(m.tribe));
        depths.spine=9;depths.additions=new[]{1,.35f,.45f};depths.opportunity=alive?new[]{.04f,.12f,.28f,.50f}:new[]{0f,0f,0f,0f};
        EditorUtility.SetDirty(depths);d.biome.generation=depths;
        d.biome.responses=StoneResponse.Cathedral();
        d.playable=CathedralCharted && alive && d.biome.kit.Any(k=>k);d.preview=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"CathedralPreview.png");
        d.contracts=new[]{"Hunting","Exploration","Artifact Recovery","Boss Contract","Survival"};EditorUtility.SetDirty(d);
        // Until it has creatures and treasure of its own, Kista's stand in.
        var fortress=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/Kista/Ruins.asset").biome;
        if(d.biome.residents.Length==0)d.biome.residents=fortress.residents;
        if(d.biome.spoils.Length==0)d.biome.spoils=fortress.spoils;
        EditorUtility.SetDirty(d.biome);
        return d;
    }
    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources/World"))AssetDatabase.CreateFolder("Assets/Resources","World");

        var kista=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/Kista/Ruins.asset");
        kista.order=0;kista.playable=true;kista.difficultyMin=1;kista.difficultyMax=3;kista.requiredRank=GuildRank.F;
        kista.identity="Nature-reclaimed medieval ruins over intact royal halls.";
        kista.mechanics=new[]{"Overnight passages","Flame colours mark depth","The sovereign's azure fire"};
        kista.contracts=new[]{"Hunting","Exploration","Artifact Recovery","Boss Contract","Survival"};
        EditorUtility.SetDirty(kista);
        var fortress=kista.biome;
        fortress.architecture="";fortress.bossSignal="Azure flame";
        fortress.boss=AssetDatabase.LoadAssetAtPath<MonsterDefinition>("Assets/Resources/Kista/Regent.asset");
        fortress.regions=new[]{
            Region("gate","The Gatehouse",0,0,"ff630e","Open, overgrown entrance court.","Gate"),
            Region("outer","The Outer Ruins",1,1,"ff630e","Roofless halls taken back by fern and ivy.","Gallery","Den","Barracks","Shrine","Guard","Cloister"),
            Region("buried","The Buried Halls",2,2,"ff630e","Intact halls under the earth.","Guard","Cloister","Prison","Shrine","Barracks","Ossuary","Chapel","Den","Treasury"),
            Region("crimson","The Crimson Depths",3,4,"ff0c06","Red-lit lower halls.","Prison","Ossuary","Chapel","Den","Treasury","Barracks"),
            Region("abyss","The Royal Abyss",5,5,"0d75ff","The deepest halls, where the sovereign may wait.","Ossuary","Chapel","Treasury","Vigil","Throne")};
        EditorUtility.SetDirty(fortress);

        Place("Hollowdeep","hollowdeep","The Hollowdeep Mines",1,2,4,GuildRank.D,
            "The mines of a people who dug until they broke into something older than themselves. Their tunnels, lifts and foundries still stand. The seams are rich, and anything that strikes the rock is heard a long way off.",
            "Moderate to high. The rock carries every blow","Ore, crystal, hollowsteel and what the miners left behind",
            "Abandoned underground mining civilization: narrow timbered tunnels, cart tracks, vast crystal caverns, vertical shafts and a buried foundry.",
            new[]{"Mining","Minecarts","Ladders and lifts","Vibration-sensing creatures","Unstable ground","Ancient machinery"},
            new[]{
                Region("works","The Abandoned Works",0,1,"ffb04a","Timbered stone tunnels, carts, tools, shelters and common ore.","Adit","Tunnel","Shelter","Store","Seam","CartYard"),
                Region("hollows","The Crystal Hollows",2,3,"52c8ff","Great natural caverns lit by crystal, crossed by platforms and hanging bridges.","Cavern","Span","Shaft","Ledge","Grotto","CrystalSeam"),
                Region("foundry","The Buried Foundry",4,4,"ff7a1c","Stone-and-iron works: furnaces, gates, walkways and molten channels.","Forge","Workshop","GateHall","Walkway","Engine","Vault"),
                Region("below","The Excavation Below",5,5,"e8f4ff","The dig that found something. Monumental machinery over exposed ancient structure.","Dig","Exposure","Pit","Approach","EternalFoundry")},
            "Machinery running white-hot amber and a furnace rumble through the rock",
            new[]{"Cave-in","Gas pocket","Machinery waking","Burrower hunt"});
        var hollow=AssetDatabase.LoadAssetAtPath<DestinationDefinition>(Dir+"Hollowdeep.asset");
        hollow.playable=Charted;hollow.unlockContract="intro.hollowdeep";EditorUtility.SetDirty(hollow);
        // Deeper and longer than Kista: one more spine room on the first day and larger overnight additions.
        var depths=Asset<GenerationProfile>(Dir+"HollowdeepDepths.asset");
        depths.spine=9;depths.additions=new[]{1,.35f,.45f};
        // No boss site until the Iron Colossus exists (milestone 14); then .04 / .12 / .28 / .50 by band.
        depths.opportunity=Colossus?new[]{.04f,.12f,.28f,.50f}:new[]{0f,0f,0f,0f};
        EditorUtility.SetDirty(depths);
        AssetDatabase.LoadAssetAtPath<BiomeDefinition>(Dir+"HollowdeepBiome.asset").generation=depths;

        Cathedral();

        Place("Grove","grove","The Weeping Grove",3,3,5,GuildRank.C,
            "A forest that grew down instead of up. Its roots hold the ceiling, and some of what glows there is watching.",
            "High. Much of it is alive","Spores, heartwood, luminous resins and natural catalysts",
            "Corrupted underground forest: giant roots, bioluminescent growth, spore clouds and organic interlinked passages.",
            new[]{"Poisonous spores","Living hazards","Deceptive plants","Camouflaged creatures","Natural magical resources"},
            new[]{
                Region("canopy","The Root Canopy",0,1,"7fe08a","Root-bound upper hollows."),
                Region("glow","The Lantern Wood",2,3,"5af0d0","Bioluminescent groves and spore fields."),
                Region("heart","The Weeping Heart",4,5,"c05aff","The corrupted trees themselves.")},
            "Light draining out of the growth around it",
            new[]{"Spore bloom","Root shift","Mimic bloom"});

        Place("Citadel","citadel","The Shattered Citadel",4,5,7,GuildRank.B,
            "A fortress broken across an abyss and never allowed to fall. Its bridges end in air.",
            "Severe. The ground is not always down","Arcane machinery, citadel steel and suspended treasuries",
            "Fractured fortress suspended above an abyss: floating keeps, broken bridges, vertical drops and gravity anomalies.",
            new[]{"Dangerous traversal","Gravity anomalies","Ancient magical machinery","Armoured and supernatural defenders"},
            new[]{
                Region("bridgehead","The Bridgehead",0,1,"d0d8ff","The last piece still joined to the cliff."),
                Region("shards","The Drifting Keeps",2,3,"a0a8ff","Fortress fragments linked by what bridges remain."),
                Region("core","The Anchor Engine",4,5,"ffffff","The machinery that holds it all up.")},
            "Masonry rising instead of falling",
            new[]{"Gravity turn","Bridge failure","Garrison muster"});

        Place("Abyss","abyss","The Nameless Abyss",5,7,10,GuildRank.A,
            "Nobody built it for people. The rooms do not agree with each other about where they are.",
            "Extreme","Artifacts with no known maker",
            "Eldritch architecture and supernatural anomalies: deceptive geometry, spatial faults and unfamiliar things.",
            new[]{"Spatial anomalies","Deceptive geometry","Endgame expedition conditions","Rare powerful artifacts"},
            new[]{
                Region("threshold","The Threshold",0,1,"8a7aff","Where the architecture stops being familiar."),
                Region("fold","The Folded Halls",2,3,"5a3aff","Rooms that connect in more ways than they should."),
                Region("nameless","The Nameless",4,5,"ff3ad0","What the halls were built around.")},
            "Sound arriving before its source",
            new[]{"Fold","Echo of the party","Silence"});

        AssetDatabase.SaveAssets();
        Debug.Log("X world built "+DestinationDefinition.All().Length);
    }

    // Edit mode. Rebuilds the definitions, then checks what a player can be shown and can enter.
    // Sizes of the shell and dressing pieces the builder asks for by name, so another biome's kit can match them.
    public static void Measure()
    {
        var fortress=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/Kista/Ruins.asset").biome;
        foreach(var o in fortress.kit)
        {
            if(!o)continue;
            var parts=o.GetComponentsInChildren<Renderer>(true);
            if(parts.Length==0){Debug.Log("X kit "+o.name+" no renderer");continue;}
            var b=parts[0].bounds;foreach(var p in parts)b.Encapsulate(p.bounds);
            int tris=o.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.sharedMesh).Sum(m=>m.sharedMesh.triangles.Length/3);
            Debug.Log($"X kit {o.name} | size {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} | min {b.min.x:0.00} {b.min.y:0.00} {b.min.z:0.00} | tris {tris} | colliders {o.GetComponentsInChildren<Collider>(true).Length} | materials {string.Join(",",parts.SelectMany(p=>p.sharedMaterials).Where(m=>m).Select(m=>m.name).Distinct())}");
        }
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    // Milestone 3: bring the Blender kit in as one prefab per slot. Does not chart the destination.
    const string KitDir="Assets/Resources/World/Hollowdeep/";
    static Bounds Extent(GameObject o)
    {
        var parts=o.GetComponentsInChildren<Renderer>(true);
        var b=parts[0].bounds;foreach(var p in parts)b.Encapsulate(p.bounds);return b;
    }
    public static void ImportKit()
    {
        int errors=0,count=0;
        void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
        bool wasPlayable=AssetDatabase.LoadAssetAtPath<DestinationDefinition>(Dir+"Hollowdeep.asset") is var before && before && before.playable;
        var source=new[]{"Art/PhaseX/Hollowdeep/Hollowdeep.fbx","../Art/PhaseX/Hollowdeep/Hollowdeep.fbx"}.FirstOrDefault(System.IO.File.Exists);
        if(source==null){Debug.LogError("X FAIL no Hollowdeep.fbx: run Art/PhaseX/Hollowdeep/kit.py");if(Application.isBatchMode)EditorApplication.Exit(1);return;}
        if(!AssetDatabase.IsValidFolder("Assets/Resources/World/Hollowdeep"))AssetDatabase.CreateFolder("Assets/Resources/World","Hollowdeep");
        System.IO.File.Copy(source,KitDir+"Kit.fbx",true);
        AssetDatabase.ImportAsset(KitDir+"Kit.fbx",ImportAssetOptions.ForceUpdate);
        var importer=(ModelImporter)AssetImporter.GetAtPath(KitDir+"Kit.fbx");
        if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        Material Paint(Material from)
        {
            var path=KitDir+from.name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(lit);AssetDatabase.CreateAsset(m,path);}
            // Colours, textures, metal and glow come from Art/PhaseX/Hollowdeep/palette.json (the one palette, read by kit.py too).
            HollowdeepArt.Dress(m,from.name);
            return m;
        }
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(KitDir+"Kit.fbx");
        var pieces=new List<GameObject>();
        var all=model.GetComponentsInChildren<MeshFilter>();
        foreach(var mesh in all.Where(f=>!f.name.EndsWith("_LOD1")))
        {
            var o=new GameObject(mesh.name);
            o.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            var mats=mesh.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
            o.AddComponent<MeshRenderer>().sharedMaterials=mats;
            var far=all.FirstOrDefault(f=>f.name==mesh.name+"_LOD1");
            if(far)HollowdeepArt.AddLod(o,far.sharedMesh,far.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray());
            HollowdeepArt.Remade(o);
            pieces.Add(PrefabUtility.SaveAsPrefabAsset(o,KitDir+o.name+".prefab"));
            Object.DestroyImmediate(o);
        }
        var biome=AssetDatabase.LoadAssetAtPath<BiomeDefinition>(Dir+"HollowdeepBiome.asset");
        biome.kit=pieces.OrderBy(p=>p.name).ToArray();
        EditorUtility.SetDirty(biome);AssetDatabase.SaveAssets();
        var kista=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/Kista/Ruins.asset").biome.kit.Where(k=>k).ToDictionary(k=>k.name);
        var mine=biome.kit.ToDictionary(k=>k.name);
        Ok(kista.Keys.All(mine.ContainsKey),"the Hollowdeep kit fills every slot the builder asks for ("+string.Join(",",kista.Keys.Where(k=>!mine.ContainsKey(k)))+")");
        foreach(var slot in new[]{"Court","Vault","Moss","Flags","Crypt","Rib","Crown","Pier","Ruin","Seal"})
        {
            if(!mine.ContainsKey(slot) || !kista.ContainsKey(slot)){Ok(false,slot+" missing");continue;}
            var a=Extent(kista[slot]);var b=Extent(mine[slot]);
            var size=a.size-b.size;var min=a.min-b.min;
            float worst=Mathf.Max(Mathf.Abs(size.x),Mathf.Abs(size.y),Mathf.Abs(size.z),Mathf.Abs(min.x),Mathf.Abs(min.y),Mathf.Abs(min.z));
            Ok(worst<=.06f,$"{slot} matches the Kista slot within 6 cm (size {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00}, worst difference {worst:0.000})");
        }
        var all_=biome.kit.SelectMany(k=>k.GetComponent<MeshRenderer>().sharedMaterials).Distinct().ToArray();
        var remade=all_.Where(m=>AssetDatabase.GetAssetPath(m).StartsWith(HollowdeepArt.RemadeDir)).ToArray();
        var paints=all_.Except(remade).ToArray();
        Ok(paints.Length<=9 && paints.Length>=5 && paints.All(m=>HollowdeepArt.Known(m.name)),$"the hand-built kit materials all come from the palette ({paints.Length}: {string.Join(",",paints.Select(m=>m.name))})");
        Ok(remade.All(m=>m.GetTexture("_BaseMap") && m.GetTexture("_BumpMap") && m.GetTexture("_MetallicGlossMap")),$"every Pixal3D remake carries its base, normal and mask maps ({remade.Length} remade)");
        Ok(paints.Where(m=>!string.IsNullOrEmpty(HollowdeepArt.Palette[m.name].texture)).All(m=>m.GetTexture("_BaseMap") && m.GetTexture("_BumpMap")),
            "every textured palette entry carries its albedo and normal map ("+string.Join(",",paints.Where(m=>!m.GetTexture("_BaseMap")).Select(m=>m.name))+" flat)");
        Ok(biome.kit.All(k=>k.GetComponent<LODGroup>() && k.GetComponent<LODGroup>().GetLODs().Length==2),"every Hollowdeep piece has a distance LOD");
        Ok(biome.kit.All(k=>k.GetComponentsInChildren<MeshFilter>().Where(f=>f.gameObject!=k).All(f=>f.sharedMesh.bounds.size.x<=k.GetComponent<MeshFilter>().sharedMesh.bounds.size.x+.06f)),"distance meshes keep the piece's size");
        Ok(biome.kit.All(k=>k.GetComponent<MeshFilter>().sharedMesh.isReadable && k.GetComponent<MeshRenderer>().sharedMaterials.All(m=>m && m.shader==lit)),
            "every Hollowdeep piece has a readable mesh and URP Lit materials");
        var place=AssetDatabase.LoadAssetAtPath<DestinationDefinition>(Dir+"Hollowdeep.asset");
        // Milestone 3 asked that the import not chart Hollowdeep; it has been charted since, so the import must leave that as it was.
        Ok(place.playable==wasPlayable,"importing the kit leaves Hollowdeep's charting as it was ("+(place.Built?"charted":"uncharted")+")");
        Debug.Log($"X results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    public static void Check()
    {
        int count=0,errors=0;
        void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log("X "+(pass?"PASS ":"FAIL ")+what);}
        Build();
        var all=DestinationDefinition.All();
        var charted=DestinationDefinition.Charted();
        Ok(all.Length==6,"six destinations are defined ("+all.Length+")");
        Ok(all.Select(d=>d.id).Distinct().Count()==all.Length,"destination ids are unique");
        Ok(all.Select(d=>d.order).Distinct().Count()==all.Length,"destination order is unique");
        Ok(all.Select(d=>d.title).SequenceEqual(new[]{"The Ruins of Kista","The Hollowdeep Mines","The Drowned Cathedral",
            "The Weeping Grove","The Shattered Citadel","The Nameless Abyss"}),"roadmap order matches the specification");
        var ranges=new Dictionary<string,(int,int)>{{"kista",(1,3)},{"hollowdeep",(2,4)},{"cathedral",(3,5)},{"grove",(3,5)},{"citadel",(5,7)},{"abyss",(7,10)}};
        Ok(all.All(d=>ranges[d.id]==(d.difficultyMin,d.difficultyMax)),"difficulty ranges match the specification");
        Ok(charted.Length>=1 && charted[0].id=="kista","Kista is first on the expedition table");
        Ok(charted[0].Available(out var why),"Kista can be entered by a new adventurer ("+why+")");
        Ok(DestinationDefinition.Active.id=="kista","with nothing selected the active destination is Kista");
        var sea=all.First(d=>d.id==CathedralPlan.Id);
        Ok(charted.Contains(sea)==(CathedralCharted && sea.biome.boss && sea.biome.kit.Any(k=>k)),"the Drowned Cathedral is on the expedition table exactly when its kit and its creatures are in ("+(sea.Built?"it is":"it is not")+")");
        Ok(sea.requiredRank==GuildRank.C && sea.biome.regions.Length==3 && sea.biome.bossSignal!="","the Drowned Cathedral asks for rank C and carries its design definition");
        foreach(var d in all.Where(d=>d.id is "grove" or "citadel" or "abyss"))
        {
            Ok(!charted.Contains(d),d.title+" is not shown on the expedition table");
            Ok(!d.Available(out var reason) && reason=="Uncharted",d.title+" cannot be entered ("+reason+")");
            Ok(d.identity!="" && d.mechanics.Length>=4 && d.biome.regions.Length>=3 && d.biome.bossSignal!="",d.title+" carries its design definition");
        }
        var mines=all.First(d=>d.id=="hollowdeep");
        Ok(mines.biome.regions.Select(r=>r.title).SequenceEqual(new[]{"The Abandoned Works","The Crystal Hollows","The Buried Foundry","The Excavation Below"}),
            "Hollowdeep has its four depth regions in order");
        Ok(Enumerable.Range(0,6).All(band=>mines.biome.Region(band)!=null),"every Hollowdeep depth band belongs to a region");
        Ok(mines.biome.bossSignal!=all[0].biome.bossSignal,"Hollowdeep's boss signal differs from Kista's");
        Ok(mines.requiredRank==GuildRank.D,"Hollowdeep asks for rank D");
        // Rank gate, exercised on a throwaway copy that is otherwise complete.
        var probe=Object.Instantiate(all[0]);probe.requiredRank=GuildRank.D;probe.unlockContract="intro.hollowdeep";
        Ok(!probe.Available(out var gate) && gate=="Requires guild rank D","an Initiate is refused a rank D destination ("+gate+")");
        var standing=DestinationDefinition.Standing;var done=DestinationDefinition.ContractDone;
        DestinationDefinition.Standing=()=>GuildRank.D;
        Ok(probe.Available(out _),"a rank D adventurer is admitted");
        DestinationDefinition.Standing=()=>GuildRank.F;DestinationDefinition.ContractDone=c=>c=="intro.hollowdeep";
        Ok(probe.Available(out _),"the introductory contract admits an Initiate");
        DestinationDefinition.Standing=standing;DestinationDefinition.ContractDone=done;
        probe.playable=false;
        Ok(!probe.Available(out gate) && gate=="Uncharted","an unfinished destination is refused whatever the rank");
        Object.DestroyImmediate(probe);
        var fortress=all[0].biome;
        Ok(fortress.boss && fortress.boss.title.Contains("Sovereign"),"Kista's boss comes from its biome definition");
        Ok(Enumerable.Range(0,6).All(band=>fortress.Region(band)!=null),"every Kista depth band belongs to a region");
        // Generation dressing: structure is unchanged by a biome, modules come from the region of each room's band.
        var strata=Resources.Load<GenerationProfile>("Kista/Strata");
        bool same=true,inRegion=true,repeat=true,bare=true,entrance=true,arena=true;int dressed=0,thrones=0;
        var used=new System.Collections.Generic.HashSet<string>();
        for(int seed=0;seed<40;seed++)
        {
            int force=seed%4==0?2:-1;
            var plain=new KistaPlan(seed,"kista");
            var mine=new KistaPlan(seed,"hollowdeep"){expedition=plain.expedition};
            var again=new KistaPlan(seed,"hollowdeep"){expedition=plain.expedition};
            for(int day=1;day<=3;day++)
            {
                plain.Extend(strata,force,fortress);mine.Extend(strata,force,mines.biome);again.Extend(strata,force,mines.biome);
            }
            repeat&=JsonUtility.ToJson(mine)==JsonUtility.ToJson(again);
            same&=plain.rooms.Count==mine.rooms.Count && plain.ways.Count==mine.ways.Count && plain.boss==mine.boss &&
                plain.rooms.Zip(mine.rooms,(a,b)=>a.center==b.center && a.theme==b.theme && a.band==b.band).All(x=>x);
            bare&=plain.rooms.All(r=>string.IsNullOrEmpty(r.module) && string.IsNullOrEmpty(r.region));
            entrance&=mine.rooms[0].module=="Adit";
            foreach(var r in mine.rooms)
            {
                bool court=r.theme=="Throne" || r.theme=="Vigil";
                var region=court?mines.biome.regions[^1]:mines.biome.Region(r.band);
                inRegion&=region!=null && r.region==region.id && region.themes.Contains(r.module);
                dressed++;used.Add(r.module);
                if(r.theme=="Throne"){thrones++;arena&=r.module=="EternalFoundry";}
                else if(r.theme=="Vigil")arena&=r.module=="Approach";
                else arena&=r.module!="EternalFoundry" && r.module!="Approach";
            }
        }
        // Hollowdeep's own profile: every seed must lay out, validate and grow for three days.
        bool sound=mines.biome.generation && mines.biome.generation!=strata;int most=0,least=int.MaxValue,deep=0;
        for(int seed=100;sound && seed<160;seed++)
        {
            var dig=new KistaPlan(seed,"hollowdeep");
            try{for(int day=1;day<=3;day++){dig.Extend(mines.biome.generation,-1,mines.biome);sound&=dig.ValidLayout(out _);}}
            catch(System.Exception){sound=false;}
            most=Mathf.Max(most,dig.rooms.Count);least=Mathf.Min(least,dig.rooms.Count);
            if(dig.rooms.Any(r=>r.region=="foundry" || r.region=="below"))deep++;
        }
        Ok(sound,$"Hollowdeep's generation profile lays out and validates for 60 seeds over 3 days ({least} to {most} rooms)");
        Ok(deep>=30,$"most three-day Hollowdeep expeditions reach the foundry or below ({deep} of 60)");
        Ok(mines.Built==Charted && DestinationDefinition.Charted().Contains(mines)==Charted,"Hollowdeep is on the expedition table exactly when charted ("+Charted+")");
        if(Charted)
        {
            Ok(DestinationDefinition.Charted()[1]==mines,"Hollowdeep is second on the expedition table, after Kista");
            Ok(!mines.Available(out var lockReason) && lockReason=="Requires guild rank D",$"a new adventurer is refused Hollowdeep until rank D ({lockReason})");
            var standing0=DestinationDefinition.Standing;DestinationDefinition.Standing=()=>GuildRank.D;
            Ok(mines.Available(out _),"a rank D adventurer may enter Hollowdeep");
            DestinationDefinition.Standing=standing0;
        }
        Ok(same,"a biome's dressing never changes the generated layout (40 seeds, 3 days)");
        Ok(repeat,"the same seed dresses the same way twice");
        Ok(bare,"Kista rooms carry no biome module");
        Ok(entrance,"every Hollowdeep expedition starts at the adit");
        Ok(inRegion && dressed>0,$"every Hollowdeep room takes a module from its own depth region ({dressed} rooms)");
        Ok(arena && thrones>0,$"the boss arena takes its region's arena module and nothing else does ({thrones} arenas)");
        Ok(used.Count>=12,$"generation uses a spread of Hollowdeep modules ({used.Count} distinct)");
        Debug.Log($"X results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
}
