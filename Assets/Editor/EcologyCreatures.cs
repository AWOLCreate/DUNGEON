using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Sections 34 and 42: builds the creatures the ecology table names and the project did not have, as MonsterDefinitions with
// prefabs, attacks, spoils and their sense rows:   sp run EcologyCreatures.Build
//   Crypt Skeleton  wears the Scavenger's body (its rig and its motion), bone-pale and gaunt. Sight and hearing, no nose.
//   Vault Spider    wears the Deepcrawler's body with four pairs of legs and no tail. Feels every footfall.
//   Grave Knight    a Skeleton a quarter larger, in plate. Guards its ground and walks a round (GraveKnight).
//   Gloom Bat       a body of its own, built here: on the wing, so nothing set in the floor feels it.
// Everything is written under Assets/Resources/Hunt (HuntSpawner.Place finds a kind by its tribe's name there).
public static class EcologyCreatures
{
    const string Dir="Assets/Resources/Hunt/";
    const string Kinds="Assets/Resources/Hunt/Kinds/";
    static int count,errors;
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"KINDS PASS ":"KINDS FAIL ")+label);}
    static T Asset<T>(string path) where T:ScriptableObject
    {
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!value){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}
        EditorUtility.SetDirty(value);return value;
    }
    static MonsterDefinition Clone(string from,string name)
    {
        var origin=AssetDatabase.LoadAssetAtPath<MonsterDefinition>(from);
        var d=Asset<MonsterDefinition>(Dir+name+".asset");
        EditorUtility.CopySerialized(origin,d);d.name=name;
        return d;
    }
    static ItemDefinition Item(string from,string name,string id,string title,int value,float weight,string text)
    {
        var origin=AssetDatabase.LoadAssetAtPath<ItemDefinition>(from);
        var item=Asset<ItemDefinition>(Kinds+name+".asset");
        EditorUtility.CopySerialized(origin,item);item.name=name;
        item.id=id;item.displayName=title;item.value=value;item.weight=weight;item.description=text;
        return item;
    }
    static Material Mat(string name,Material like,Color tint,float strength,float metal=-1,float smooth=-1,float glow=0)
    {
        string path=Kinds+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        var made=like?new Material(like):new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if(!m){m=made;AssetDatabase.CreateAsset(m,path);}else{EditorUtility.CopySerialized(made,m);Object.DestroyImmediate(made);}
        m.name=name;
        var was=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):Color.white;
        var now=Color.Lerp(was,tint,strength);now.a=1;
        m.SetColor("_BaseColor",now);
        if(metal>=0)m.SetFloat("_Metallic",metal);
        if(smooth>=0)m.SetFloat("_Smoothness",smooth);
        if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*glow);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
        EditorUtility.SetDirty(m);
        return m;
    }
    // Every material on the figure, repainted toward one colour and kept as assets of this kind.
    static void Skin(GameObject figure,string kind,Color tint,float strength,float metal=-1,float smooth=-1)
    {
        var done=new Dictionary<Material,Material>();
        foreach(var r in figure.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials=r.sharedMaterials.Select(m=>!m?m:done.TryGetValue(m,out var had)?had:done[m]=Mat(kind+m.name.Replace(" ","").Replace("(Instance)",""),m,tint,strength,metal,smooth)).ToArray();
    }
    static GameObject Open(string prefab)
    {
        var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        return root;
    }
    static Transform Bone(GameObject root,string name)=>root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
    // Thins a bone across its length (the axis toward its first child), leaving the length alone.
    static void Gaunt(GameObject root,string name,float keep)
    {
        var b=Bone(root,name);
        if(!b || b.childCount==0)return;
        var along=b.GetChild(0).localPosition;
        int axis=Mathf.Abs(along.x)>Mathf.Abs(along.y)?(Mathf.Abs(along.x)>Mathf.Abs(along.z)?0:2):(Mathf.Abs(along.y)>Mathf.Abs(along.z)?1:2);
        var s=Vector3.one*keep;s[axis]=1;
        b.localScale=Vector3.Scale(b.localScale,s);
    }
    static void Finish(GameObject root,MonsterDefinition d,string name)
    {
        root.name=name;
        var brain=root.GetComponent<MonsterBrain>();brain.data=d;
        root.GetComponent<Health>().maxHealth=d.hp;
        float scale=root.transform.localScale.y;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=d.radius/scale;cap.height=Mathf.Max(d.height,d.radius*2)/scale;cap.center=Vector3.up*(d.aloft+cap.height*.5f);
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+name+".prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        Ok(Resources.Load<MonsterDefinition>("Hunt/"+name)==d && d.prefab && d.prefab.GetComponent<MonsterBrain>().data==d,$"the {d.title} loads as a creature (Hunt/{name}: {d.hp} hp, {d.attacks.Length} attacks, {d.harvest.Length} spoils)");
    }
    public static void Build()
    {
        count=errors=0;
        try
        {
            PhaseXProps.Folder("Assets/Resources/Hunt","Kinds");
            Skeleton();
            Spider();
            Knight();
            Bat();
            Brood();
            Rows();
            AssetDatabase.SaveAssets();
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-kindShots")>=0)Shots();
        }
        catch(System.Exception e){Ok(false,"build threw "+e);}
        Debug.Log($"KINDS results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    // ---- A figure of rigid pieces on a rig: one skinned mesh, every piece moving with one bone -----------------------
    sealed class Figure
    {
        readonly Transform root;
        readonly List<Transform> bones=new();
        readonly List<Vector3> v=new();
        readonly List<BoneWeight> w=new();
        readonly List<List<int>> tris=new();
        static Mesh ball,rod,box;
        public Figure(Transform figureRoot,int materials){root=figureRoot;for(int i=0;i<materials;i++)tris.Add(new List<int>());}
        static Mesh Lathe(int sides,float[] ys,float[] rs)
        {
            var m=new Mesh();var pts=new List<Vector3>();var t=new List<int>();
            for(int r=0;r<ys.Length;r++)for(int s=0;s<sides;s++){float a=s*Mathf.PI*2/sides;pts.Add(new Vector3(Mathf.Cos(a)*rs[r],ys[r],Mathf.Sin(a)*rs[r]));}
            for(int r=0;r<ys.Length-1;r++)for(int s=0;s<sides;s++)
            {
                int a=r*sides+s,b=r*sides+(s+1)%sides,c=a+sides,d=b+sides;
                t.AddRange(new[]{a,c,b,b,c,d});
            }
            m.SetVertices(pts);m.SetTriangles(t,0);return m;
        }
        static void Shapes()
        {
            if(ball)return;
            // A knobbed bone (thick at both ends), a faceted ball and a cube: few faces, like the rest of the dungeon's creatures.
            rod=Lathe(6,new[]{-1f,-.86f,-.6f,.6f,.86f,1f},new[]{.01f,.62f,.4f,.4f,.62f,.01f});
            ball=Lathe(8,new[]{-.5f,-.4f,-.2f,0,.2f,.4f,.5f},new[]{.01f,.3f,.46f,.5f,.46f,.3f,.01f});
            box=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        }
        void Add(Mesh m,Transform bone,Matrix4x4 place,int mat)
        {
            int b=bones.IndexOf(bone);if(b<0){bones.Add(bone);b=bones.Count-1;}
            int start=v.Count;
            foreach(var p in m.vertices){v.Add(place.MultiplyPoint3x4(p));w.Add(new BoneWeight{boneIndex0=b,weight0=1});}
            foreach(int i in m.triangles)tris[mat].Add(start+i);
        }
        // Places are in the figure's own space, in the pose the rig stands in when the figure is built.
        public void Ball(Transform bone,Vector3 c,Vector3 size,int mat,Quaternion? rot=null){Shapes();Add(ball,bone,Matrix4x4.TRS(c,rot??Quaternion.identity,size),mat);}
        public void Box(Transform bone,Vector3 c,Vector3 size,int mat,Quaternion? rot=null){Shapes();Add(box,bone,Matrix4x4.TRS(c,rot??Quaternion.identity,size),mat);}
        public void Rod(Transform bone,Vector3 a,Vector3 b,float r,int mat)
        {
            Shapes();var d=b-a;if(d.magnitude<.004f)return;
            Add(rod,bone,Matrix4x4.TRS((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,d),new Vector3(r*2,d.magnitude*.5f,r*2)),mat);
        }
        public Vector3 At(Transform t)=>root.InverseTransformPoint(t.position);
        public SkinnedMeshRenderer Build(string name,Material[] mats)
        {
            string path=Kinds+name+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
            mesh.Clear();mesh.name=name;
            mesh.SetVertices(v);mesh.subMeshCount=tris.Count;
            for(int i=0;i<tris.Count;i++)mesh.SetTriangles(tris[i],i);
            mesh.boneWeights=w.ToArray();
            mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*root.localToWorldMatrix).ToArray();
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var go=new GameObject("Figure");go.transform.SetParent(root,false);
            var smr=go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh=mesh;smr.bones=bones.ToArray();smr.sharedMaterials=mats;
            // No root bone: the bounds are in the figure's own space, wide enough for any pose.
            var bounds=mesh.bounds;bounds.Expand(1.2f);smr.localBounds=bounds;
            return smr;
        }
        public int Vertices=>v.Count;
    }
    // The Scavenger's rig stripped of its flesh and given bones: skull, spine, ribs, pelvis, limbs, and a blade in its hand.
    static int Bones(GameObject root,string name,float blade,Color steel)
    {
        var visual=root.GetComponent<MonsterBrain>().visual.transform;
        foreach(var r in visual.GetComponentsInChildren<Renderer>(true))
        {
            if(r.TryGetComponent<MeshFilter>(out var f))Object.DestroyImmediate(f);
            Object.DestroyImmediate(r);
        }
        var fig=new Figure(visual,3);
        Transform B(string n)=>Bone(root,n);
        Vector3 P(string n)=>fig.At(B(n));
        var bone=Mat(name+"Bone",null,new Color(.84f,.8f,.68f),1,0,.3f);
        var dark=Mat(name+"Hollow",null,new Color(.05f,.04f,.05f),1,0,.1f);
        var iron=Mat(name+"Blade",null,steel,1,.8f,.4f);
        Vector3 hip=P("Hip"),chest=P("Chest"),neck=P("Neck"),head=P("Head");
        // Skull: the cranium over the head joint, cheek, jaw, and the hollows of the eyes and nose.
        var crown=head+new Vector3(0,.15f,.02f);
        fig.Ball(B("Head"),crown,new Vector3(.3f,.3f,.34f),0);
        fig.Box(B("Head"),head+new Vector3(0,.03f,.1f),new Vector3(.17f,.09f,.12f),0);
        fig.Box(B("Head"),head+new Vector3(0,-.035f,.09f),new Vector3(.14f,.04f,.11f),0);
        foreach(float s in new[]{-1f,1f})fig.Ball(B("Head"),crown+new Vector3(s*.065f,-.02f,.135f),new Vector3(.085f,.08f,.06f),1);
        fig.Ball(B("Head"),crown+new Vector3(0,-.085f,.155f),new Vector3(.04f,.06f,.04f),1);
        for(int t=-2;t<=2;t++)fig.Box(B("Head"),head+new Vector3(t*.026f,-.005f,.155f),new Vector3(.018f,.03f,.012f),1);
        // Spine, and ribs round the chest in hoops that the eye can see through.
        fig.Rod(B("Hip"),hip,chest,.04f,0);fig.Rod(B("Chest"),chest,neck,.038f,0);fig.Rod(B("Neck"),neck,head,.032f,0);
        var up=neck-chest;float span=up.magnitude;up.Normalize();
        for(int r=0;r<4;r++)
        {
            var c=chest+up*(span*(.12f+r*.24f))+new Vector3(0,0,.035f);
            float rx=.15f+(r==1 || r==2?.02f:0),rz=.11f;
            for(int k=0;k<8;k++)
            {
                float a0=(k*45+22.5f)*Mathf.Deg2Rad,a1=((k+1)*45+22.5f)*Mathf.Deg2Rad;
                fig.Rod(B("Chest"),c+new Vector3(Mathf.Cos(a0)*rx,0,Mathf.Sin(a0)*rz),c+new Vector3(Mathf.Cos(a1)*rx,0,Mathf.Sin(a1)*rz),.016f,0);
            }
        }
        fig.Rod(B("Chest"),chest+up*span*.1f+Vector3.forward*.14f,chest+up*span*.86f+Vector3.forward*.14f,.022f,0);
        fig.Ball(B("Hip"),hip+new Vector3(0,-.01f,0),new Vector3(.3f,.13f,.2f),0);
        foreach(string s in new[]{"L","R"})
        {
            Vector3 arm=P("Arm"+s),elbow=P("Elbow"+s),palm=P("Palm"+s),thigh=P("Thigh"+s),shin=P("Shin"+s),foot=P("Foot"+s);
            fig.Rod(B("Chest"),neck-up*.03f,arm,.022f,0);
            fig.Rod(B("Arm"+s),arm,elbow,.03f,0);fig.Rod(B("Elbow"+s),elbow,palm,.026f,0);
            fig.Ball(B("Arm"+s),arm,Vector3.one*.085f,0);fig.Ball(B("Elbow"+s),elbow,Vector3.one*.07f,0);
            fig.Box(B("Palm"+s),palm,new Vector3(.06f,.075f,.03f),0);
            for(int k=0;k<3;k++){var digit=B("Digit"+s+k);if(digit)fig.Rod(B("Palm"+s),palm,fig.At(digit)+(fig.At(digit)-palm)*.6f,.011f,0);}
            fig.Rod(B("Hip"),hip,thigh,.03f,0);
            fig.Rod(B("Thigh"+s),thigh,shin,.036f,0);fig.Rod(B("Shin"+s),shin,foot,.03f,0);
            fig.Ball(B("Thigh"+s),thigh,Vector3.one*.09f,0);fig.Ball(B("Shin"+s),shin,Vector3.one*.08f,0);
            fig.Box(B("Foot"+s),foot+new Vector3(0,-.01f,.06f),new Vector3(.07f,.035f,.19f),0);
        }
        // The blade it was buried with, from its hand to the strike socket.
        Vector3 grip=P("PalmR"),tip=P("Tip");var along=(tip-grip).normalized;
        var turn=Quaternion.FromToRotation(Vector3.up,along);float length=(tip-grip).magnitude*blade;
        fig.Box(B("PalmR"),grip+along*(length*.5f+.05f),new Vector3(.055f,length,.012f),2,turn);
        fig.Box(B("PalmR"),grip+along*.05f,new Vector3(.17f,.025f,.03f),2,turn);
        fig.Rod(B("PalmR"),grip-along*.07f,grip+along*.05f,.016f,1);
        fig.Build(name+"Figure",new[]{bone,dark,iron});
        return fig.Vertices;
    }
    static void Skeleton()
    {
        var d=Clone(Dir+"Scavenger.asset","Skeleton");
        d.tribe=Tribe.Skeleton;d.borrowed=true;d.frame=Tribe.Scavenger;d.title="Crypt Skeleton";d.pitch=1.3f;
        d.hp=48;d.speed=3.1f;d.poise=10;d.sight=13;d.fov=120;d.hearing=.8f;d.darkSight=.9f;d.memory=4;d.leash=24;d.patrol=2.5f;
        d.thief=false;d.greed=0;d.callRange=12;d.fleeAt=0;d.fleeSeconds=0;d.ambush=0;d.stalk=0;d.opensDoors=false;d.lightCuriosity=.2f;d.lightShy=0;
        d.caution=.15f;d.fickle=.6f;d.preyOnWounded=0;d.groundSense=0;d.territory=0;d.carveSeconds=1.4f;
        d.parts=new[]{new PartRule(BodyPart.Head,1.6f,1.4f,1.6f),new PartRule(BodyPart.Limb,.9f,1,1)};
        foreach(var a in d.attacks)a.damage=a.id=="Overhead"?16:9;
        var bone=Item(Dir+"Bone.asset","BrittleBone","hunt.BrittleBone","Brittle Bone",9,.6f,"A long bone gone grey and light. It snaps cleanly; bonecarvers and glue-boilers both pay for them.");
        d.harvest=new[]{
            new Harvest{item=bone,min=1,max=2,chance=1,guaranteed=true},
            new Harvest{item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Pouch.asset"),min=1,max=1,chance=.15f}};
        var root=Open(Dir+"Scavenger.prefab");
        int verts=Bones(root,"Skeleton",.95f,new Color(.36f,.24f,.17f));
        Ok(Bone(root,"Tip") && Bone(root,"Head") && root.GetComponentsInChildren<Renderer>().Length==1 && verts>500,$"the Skeleton is bones on the Scavenger's rig: skull, spine, ribs, pelvis, limbs and a rusted blade, one skinned mesh of {verts} vertices");
        Finish(root,d,"Skeleton");
    }
    static void Knight()
    {
        const float size=1.28f;
        var d=Clone(Dir+"Scavenger.asset","Knight");
        d.tribe=Tribe.Knight;d.borrowed=true;d.frame=Tribe.Scavenger;d.title="Grave Knight";d.pitch=.6f;
        d.hp=190;d.speed=2.9f;d.radius*=size;d.height*=size;d.poise=40;d.resist=.2f;d.carveSeconds=2.5f;
        d.sight=14;d.fov=130;d.hearing=1;d.darkSight=.95f;d.memory=6;d.leash=20;d.patrol=0;d.turnSpeed=200;
        d.thief=false;d.greed=0;d.callRange=16;d.fleeAt=0;d.fleeSeconds=0;d.ambush=0;d.stalk=0;d.opensDoors=true;d.lightCuriosity=.3f;
        d.territory=9;d.warnSeconds=2.5f;d.warnRange=7;d.caution=.1f;d.fickle=.4f;d.preyOnWounded=0;d.finishGap=1.1f;
        d.parts=new[]{new PartRule(BodyPart.Body,.6f,.65f,.55f),new PartRule(BodyPart.Head,.85f,.85f,.85f),new PartRule(BodyPart.Limb,1.3f,1.2f,1.2f)};
        foreach(var a in d.attacks)
        {
            a.damage=a.id=="Overhead"?27:16;a.reach*=size;a.radius*=size;a.push*=1.4f;
            if(a.id=="Overhead")a.armor=14;
        }
        var plate=Item("Assets/Resources/Variants/ScrapPlate.asset","GravePlate","hunt.GravePlate","Grave Plate",42,3.2f,"A breastplate buried with its owner and worn by him since. The steel is good under the verdigris.");
        d.harvest=new[]{
            new Harvest{item=plate,min=1,max=1,chance=1,guaranteed=true},
            new Harvest{item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Kinds+"BrittleBone.asset"),min=1,max=3,chance=.8f},
            new Harvest{item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Relic.asset"),min=1,max=1,chance=.2f}};
        var root=Open(Dir+"Scavenger.prefab");
        var brain=root.GetComponent<MonsterBrain>();
        Bones(root,"Knight",1.1f,new Color(.42f,.46f,.5f));
        int worn=0;
        foreach(var key in new[]{"ScavHelm__Head","ScavPlate__Chest","ScavPauldronL__ArmL","ScavPauldronR__ArmR"})
        {
            var piece=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Variants/"+key+".prefab");
            var to=Bone(root,key.Substring(key.IndexOf("__")+2));
            if(!piece || !to)continue;
            var on=Object.Instantiate(piece,brain.visual.transform,false);on.name=key;
            on.transform.SetParent(to,true);
            Skin(on,"KnightPlate",new Color(.2f,.24f,.25f),.7f,.85f,.45f);
            worn++;
        }
        root.transform.localScale=Vector3.one*size;
        brain.posture=new EnemyPosture(2);
        var guard=root.AddComponent<CreatureVariant>();
        guard.rule=new VariantDefinition{id="knight",title="Grave Knight",tribe=Tribe.Knight,guard=.5f,guardArc=110};
        root.AddComponent<GraveKnight>();
        Ok(worn==4 && root.GetComponent<GraveKnight>(),$"the Grave Knight is a Skeleton a quarter larger in helm, breastplate and pauldrons ({worn} pieces) with a longer blade and a round to walk");
        Finish(root,d,"Knight");
    }

    // ---- Motion made here: every clip the shared brain plays, written as curves --------------------------------------
    static AnimationClip Clip(string kind,string name,float length,System.Func<float,Dictionary<string,(Vector3? p,Quaternion q)>> at)
    {
        PhaseXProps.Folder("Assets/Resources/Hunt/Kinds",kind);
        string path=Kinds+kind+"/"+name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
        // The clip asset carries the name and the length the brain reads. The motion itself is written straight into the
        // pose bank (Bank), which is what the game samples: curves for 18 clips of a 20-jointed body ran to megabytes of text.
        clip.ClearCurves();clip.frameRate=30;
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("Rig",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Constant(0,length,0));
        EditorUtility.SetDirty(clip);
        made.Add((name,length,at));
        return clip;
    }
    static readonly List<(string name,float length,System.Func<float,Dictionary<string,(Vector3? p,Quaternion q)>> at)> made=new();
    // The pose bank (MonsterPoseBank's format, as MonsterPoseBake writes it), sampled from the motions made above.
    static void Bank(GameObject model,string kind)
    {
        var joints=model.GetComponentsInChildren<Transform>();
        using var buffer=new MemoryStream();
        using var writer=new BinaryWriter(buffer);
        writer.Write(joints.Length);
        foreach(var joint in joints)writer.Write(AnimationUtility.CalculateTransformPath(joint,model.transform));
        writer.Write(made.Count);
        void Set(Dictionary<string,(Vector3? p,Quaternion q)> frame)
        {
            foreach(var k in frame)
            {
                var t=model.transform.Find(k.Key);
                if(k.Value.p is Vector3 p)t.localPosition=p;
                t.localRotation=k.Value.q;
            }
        }
        foreach(var clip in made)
        {
            int steps=Mathf.Max(1,Mathf.CeilToInt(clip.length*45));
            writer.Write(clip.name);writer.Write(steps);
            for(int i=0;i<=steps;i++)
            {
                Set(clip.at(i/(float)steps));
                foreach(var joint in joints)
                {
                    var p=joint.localPosition;var q=joint.localRotation;
                    writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);
                    writer.Write(q.x);writer.Write(q.y);writer.Write(q.z);writer.Write(q.w);
                }
            }
        }
        // The prefab stands in the first frame of its first motion (Idle).
        Set(made[0].at(0));
        writer.Flush();
        string file=Dir+kind+"Motion.bytes";
        File.WriteAllBytes(file,buffer.ToArray());
        AssetDatabase.ImportAsset(file);
        Debug.Log($"KINDS pose bank {file}: {joints.Length} joints, {made.Count} clips, {buffer.Length} bytes");
        made.Clear();
    }
    static Transform Part(Transform parent,string name,Vector3 at,Mesh mesh=null,Material mat=null,Vector3? scale=null)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=at;
        if(mesh)
        {
            var shape=new GameObject(name+" mesh").transform;shape.SetParent(t,false);shape.localScale=scale??Vector3.one;
            shape.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;shape.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        return t;
    }

    // ---- The Vault Spider: eight legs round a low body, made here ---------------------------------------------------
    const float SpiderHigh=.36f,Thigh=.46f,Shank=.78f,Bend=96,Rise=38;
    static float LegAngle(int i)=>38+i*34;
    // A hip turned to its place round the body (0 forward), swung by `swing` degrees and lifted by `lift`.
    static Quaternion Hip(int i,int s,float swing,float lift)
    {
        float phi=LegAngle(i)-swing;
        return Quaternion.Euler(0,s>0?phi-90:-(phi+90),Rise+lift);
    }
    static void Spider()
    {
        var d=Asset<MonsterDefinition>(Dir+"Spider.asset");
        var fresh=ScriptableObject.CreateInstance<MonsterDefinition>();EditorUtility.CopySerialized(fresh,d);Object.DestroyImmediate(fresh);d.name="Spider";
        d.tribe=Tribe.Spider;d.title="Vault Spider";d.voice="Deepcrawler";d.pitch=1.25f;
        d.hp=70;d.speed=4.6f;d.radius=.5f;d.height=.7f;d.poise=18;d.poiseDecay=8;d.resist=.1f;d.carveSeconds=2;d.concurrent=1;
        d.sight=6;d.fov=220;d.memory=5;d.leash=20;d.patrol=1.5f;d.turnSpeed=340;d.hearing=.7f;d.darkSight=1;d.peripheral=60;d.reachOut=1.3f;
        // Feet that read the floor: at 2 and over, a clear tread is a quarry, unseen (MonsterBrain.FeelGround).
        d.groundSense=2.4f;d.fleeAt=0;d.fleeSeconds=0;d.caution=.2f;d.fickle=.5f;d.finishGap=1.2f;d.finishUnarmed=true;d.executable=true;d.showHealth=true;
        d.parts=new[]{new PartRule(BodyPart.Head,1.5f,1.3f,1.4f),new PartRule(BodyPart.Limb,.8f,.9f,.9f),new PartRule(BodyPart.Body,1.1f,1,1.1f)};
        MonsterStrike Move(string id,int dmg,float reach,float min,float start,float active,float recovery,float advance,float weight)=>new(){
            id=id,socket="Fang",damage=dmg,reach=reach,minimum=min,startup=start,active=active,recovery=recovery,radius=.3f,weight=weight,advance=advance,
            stagger=dmg>=10?.6f:.3f,push=dmg*.06f,cooldown=recovery+.5f,blockable=true,clash=1.2f,defense=Defense.Either};
        d.attacks=new[]{Move("Lash",11,2.8f,1.3f,.5f,.2f,.55f,1.8f,1.2f),Move("Flurry",5,1.7f,0,.42f,.6f,.55f,0,1)};
        const string spoils="Assets/Resources/World/Hollowdeep/Creatures/";
        var fang=Item(spoils+"CrawlerMandible.asset","SpiderFang","hunt.SpiderFang","Spider Fang",9,.2f,"A hollow black fang as long as a finger. Apothecaries want the groove in it more than the point.");
        var plate=Item(spoils+"CrawlerCarapace.asset","SpiderChitin","hunt.SpiderChitin","Spider Chitin",16,.9f,"A curved plate of a Vault Spider's back. Light as horn and nearly as hard.");
        d.harvest=new[]{new Harvest{item=fang,min=1,max=2,chance=1,guaranteed=true},new Harvest{item=plate,min=1,max=1,chance=.5f}};
        var root=new GameObject("Spider");
        var visual=new GameObject("Body");visual.transform.SetParent(root.transform,false);
        var rig=Part(visual.transform,"Rig",Vector3.zero);
        var core=Part(rig,"Core",Vector3.up*SpiderHigh);
        var abdomen=Part(core,"Abdomen",new Vector3(0,.08f,-.42f));
        var skull=Part(core,"Skull",new Vector3(0,-.02f,.26f));
        Part(skull,"Fang",new Vector3(0,-.1f,.16f));
        var fig=new Figure(visual.transform,3);
        var shell=Mat("SpiderShell",null,new Color(.1f,.09f,.1f),1,.1f,.6f);
        var band=Mat("SpiderBand",null,new Color(.42f,.2f,.12f),1,0,.45f);
        var eyes=Mat("SpiderEye",null,new Color(.9f,.15f,.1f),1,0,.7f,2.2f);
        Vector3 c0=fig.At(core),ab=fig.At(abdomen),sk=fig.At(skull);
        fig.Ball(core,c0,new Vector3(.46f,.3f,.52f),0);
        fig.Ball(abdomen,ab,new Vector3(.62f,.52f,.76f),0);
        fig.Ball(abdomen,ab+new Vector3(0,.2f,.02f),new Vector3(.3f,.16f,.5f),1);
        fig.Ball(skull,sk,new Vector3(.3f,.22f,.26f),0);
        foreach(float s in new[]{-1f,1f})
        {
            fig.Rod(skull,sk+new Vector3(s*.07f,-.03f,.1f),sk+new Vector3(s*.05f,-.16f,.17f),.028f,0);
            for(int e=0;e<2;e++)fig.Ball(skull,sk+new Vector3(s*(.05f+e*.06f),.06f-e*.02f,.11f-e*.03f),Vector3.one*(.05f-e*.012f),2);
        }
        for(int i=0;i<4;i++)foreach(int s in new[]{-1,1})
        {
            string n=i+(s<0?"L":"R");
            float phi=LegAngle(i)*Mathf.Deg2Rad;
            var hip=Part(core,"Leg"+n,new Vector3(s*.17f*Mathf.Sin(phi),0,.17f*Mathf.Cos(phi)+.02f));
            hip.localRotation=Hip(i,s,0,0);
            var knee=Part(hip,"Shin"+n,new Vector3(Thigh,0,0));knee.localRotation=Quaternion.Euler(0,0,-Bend);
            var foot=Part(knee,"Foot"+n,new Vector3(Shank,0,0));
            fig.Rod(hip,fig.At(hip),fig.At(knee),.04f,0);
            fig.Ball(knee,fig.At(knee),Vector3.one*.09f,1);
            fig.Rod(knee,fig.At(knee),fig.At(foot),.028f,0);
        }
        fig.Build("SpiderFigure",new[]{shell,band,eyes});
        // Legs in two sets that step in turn; each set swings forward lifted while the other pushes back on the floor.
        Dictionary<string,(Vector3? p,Quaternion q)> Stand(float t,float beats,float swing,float lift,Vector3 at,Vector3 tilt,float curl=0,float splay=0)
        {
            var f=new Dictionary<string,(Vector3? p,Quaternion q)>{{"Rig/Core",(Vector3.up*SpiderHigh+at,Quaternion.Euler(tilt))},
                {"Rig/Core/Abdomen",(null,Quaternion.Euler(-tilt.x*.4f+Mathf.Sin(t*beats*Mathf.PI*2)*2,0,0))},{"Rig/Core/Skull",(null,Quaternion.identity)}};
            for(int i=0;i<4;i++)foreach(int s in new[]{-1,1})
            {
                string n=i+(s<0?"L":"R");
                float phase=t*beats*Mathf.PI*2+((i+(s>0?0:1))%2)*Mathf.PI;
                float sw=Mathf.Sin(phase)*swing,up=Mathf.Max(0,Mathf.Cos(phase))*lift;
                // The body's own rise and fall is taken out of the legs, so the feet stay on the floor.
                float reach=Mathf.Asin(Mathf.Clamp(-at.y/(Thigh+Shank*.5f),-1,1))*Mathf.Rad2Deg*.9f;
                f["Rig/Core/Leg"+n]=(null,Hip(i,s,sw+splay*(i<2?-1:1),up+reach+curl*.5f));
                f["Rig/Core/Leg"+n+"/Shin"+n]=(null,Quaternion.Euler(0,0,-(Bend+curl-up*.5f)));
            }
            return f;
        }
        var clips=new List<AnimationClip>{
            Clip("Spider","Idle",1.6f,t=>Stand(t,1,0,0,Vector3.up*Mathf.Sin(t*Mathf.PI*2)*.015f,Vector3.zero)),
            Clip("Spider","Alert",.8f,t=>Stand(t,1,0,0,new Vector3(0,.09f*Mathf.Sin(t*Mathf.PI),0),new Vector3(-12*Mathf.Sin(t*Mathf.PI),0,0))),
            Clip("Spider","Guard",1,t=>Stand(t,1,0,0,new Vector3(0,.05f,-.04f),new Vector3(-10,0,0))),
            Clip("Spider","TurnLeft",.5f,t=>Stand(t,1,10,12,Vector3.zero,new Vector3(0,0,3))),
            Clip("Spider","TurnRight",.5f,t=>Stand(t,1,-10,12,Vector3.zero,new Vector3(0,0,-3))),
            Clip("Spider","Start",.3f,t=>Stand(t*.5f,1,10*t,12*t,Vector3.zero,Vector3.zero)),
            Clip("Spider","Stop",.3f,t=>Stand(t*.5f,1,10*(1-t),12*(1-t),Vector3.zero,Vector3.zero)),
            Clip("Spider","Walk",.7f,t=>Stand(t,1,13,14,Vector3.up*Mathf.Sin(t*Mathf.PI*4)*.012f,Vector3.zero)),
            Clip("Spider","Run",.42f,t=>Stand(t,1,17,18,Vector3.up*Mathf.Sin(t*Mathf.PI*4)*.02f,new Vector3(4,0,0))),
            Clip("Spider","Flinch",.35f,t=>Stand(t,1,0,0,new Vector3(0,-.05f,-.12f)*Mathf.Sin(t*Mathf.PI),new Vector3(-14*Mathf.Sin(t*Mathf.PI),0,0))),
            Clip("Spider","HeavyHit",.6f,t=>Stand(t,1,0,0,new Vector3(0,-.12f,-.26f)*Mathf.Sin(t*Mathf.PI),new Vector3(-22*Mathf.Sin(t*Mathf.PI),0,12*Mathf.Sin(t*Mathf.PI)))),
            Clip("Spider","Parried",.7f,t=>Stand(t,1,0,0,new Vector3(0,.04f,-.3f)*Mathf.Sin(t*Mathf.PI),new Vector3(-30*Mathf.Sin(t*Mathf.PI),0,-10*Mathf.Sin(t*Mathf.PI)))),
            Clip("Spider","Stunned",1.2f,t=>Stand(t,1,0,0,new Vector3(0,-.16f,0),new Vector3(0,0,7*Mathf.Sin(t*Mathf.PI*4)),10)),
            Clip("Spider","Recover",.6f,t=>Stand(t,1,0,0,new Vector3(0,-.16f*(1-t),0),Vector3.zero,10*(1-t))),
            Clip("Spider","Death",.9f,t=>Stand(t,1,0,0,new Vector3(0,-.02f*t+.1f*Mathf.Sin(t*Mathf.PI),0),new Vector3(0,0,180*Mathf.SmoothStep(0,1,t)),70*t)),
            Clip("Spider","Dead",.5f,t=>Stand(0,1,0,0,new Vector3(0,-.02f,0),new Vector3(0,0,180),70)),
            Clip("Spider","Lash",1.25f,t=>{float s=Mathf.Clamp01(t/.4f),go=t<.4f?-.14f*s:t<.56f?.5f:.5f*(1-(t-.56f)/.44f);return Stand(t,1,0,0,new Vector3(0,t<.4f?.1f*s:.02f,go),new Vector3(t<.4f?-18*s:10,0,0),0,t<.4f?14*s:0);}),
            Clip("Spider","Flurry",1.57f,t=>{float jab=t>.27f && t<.65f?Mathf.Abs(Mathf.Sin((t-.27f)/.38f*Mathf.PI*3)):0;return Stand(t,1,0,0,new Vector3(0,.04f,.16f*jab),new Vector3(-8+10*jab,0,0),0,8);})};
        d.clips=clips.ToArray();
        var brain=root.AddComponent<MonsterBrain>();brain.visual=visual;
        brain.posture=new EnemyPosture(6);
        root.AddComponent<GroundSense>();
        Ok(Bone(root,"Fang") && Enumerable.Range(0,4).All(i=>Bone(root,"Foot"+i+"L") && Bone(root,"Foot"+i+"R")) && d.clips.Length==18 && root.GetComponent<GroundSense>(),
            $"the Vault Spider has a body of its own: eight jointed legs round a low trunk and a round abdomen, feet that feel the floor (tremor sense {d.groundSense}), and eighteen motions");
        float low=Enumerable.Range(0,4).Min(i=>Bone(root,"Foot"+i+"L").position.y),high=Enumerable.Range(0,4).Max(i=>Bone(root,"Foot"+i+"L").position.y);
        Ok(low>-.08f && high<.12f,$"standing, its feet are on the floor ({low:0.00} to {high:0.00} m)");
        Bank(visual,"Spider");
        Finish(root,d,"Spider");
    }

    // ---- The Gloom Bat: a body made here ----------------------------------------------------------------------------
    const float Aloft=1.45f;
    static Mesh Wing(string name,float length,float chord,float taper)
    {
        string path=Kinds+name+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
        mesh.Clear();mesh.name=name;
        // A membrane from the shoulder along +X: leading edge forward, a scalloped trailing edge. Both faces.
        var v=new[]{new Vector3(0,0,chord*.5f),new Vector3(0,0,-chord*.5f),new Vector3(length*.5f,0,chord*.45f),new Vector3(length*.5f,0,-chord*.32f),
            new Vector3(length,0,chord*taper*.5f),new Vector3(length,0,-chord*taper*.5f)};
        var verts=v.Concat(v).ToArray();
        int[] top={0,2,1,1,2,3,2,4,3,3,4,5};
        var tris=top.Concat(top.Select((t,i)=>top[i-i%3+(2-i%3)]+6)).ToArray();
        mesh.vertices=verts;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }
    struct Pose{public Vector3 core,tilt,skull;public float wing,tip;}
    static Dictionary<string,(Vector3? p,Quaternion q)> Wings(Pose p)=>new()
    {
        {"Rig/Core",(p.core,Quaternion.Euler(p.tilt))},{"Rig/Core/Skull",(null,Quaternion.Euler(p.skull))},
        {"Rig/Core/WingR",(null,Quaternion.Euler(0,0,p.wing))},{"Rig/Core/WingL",(null,Quaternion.Euler(0,180,p.wing))},
        {"Rig/Core/WingR/WingTipR",(null,Quaternion.Euler(0,0,p.tip))},{"Rig/Core/WingL/WingTipL",(null,Quaternion.Euler(0,0,p.tip))}
    };
    static void Bat()
    {
        var d=Asset<MonsterDefinition>(Dir+"Bat.asset");
        var fresh=ScriptableObject.CreateInstance<MonsterDefinition>();EditorUtility.CopySerialized(fresh,d);Object.DestroyImmediate(fresh);d.name="Bat";
        d.tribe=Tribe.Bat;d.title="Gloom Bat";d.voice="Burrower";d.pitch=1.9f;d.aloft=Aloft;
        d.hp=16;d.speed=4.6f;d.radius=.28f;d.height=.56f;d.poise=4;d.poiseDecay=8;d.carveSeconds=1.2f;d.concurrent=2;
        d.sight=9;d.fov=200;d.memory=3;d.leash=24;d.patrol=3.5f;d.turnSpeed=420;d.hearing=1.6f;d.darkSight=1;d.peripheral=60;
        d.fleeAt=.5f;d.fleeSeconds=3;d.caution=.5f;d.fickle=1.5f;d.nerve=2;d.finishUnarmed=true;d.executable=true;d.showHealth=true;d.callRange=10;
        d.parts=new[]{new PartRule(BodyPart.Head,1.5f,1.3f,1.5f),new PartRule(BodyPart.Limb,1,1,1)};
        MonsterStrike Move(string id,int dmg,float reach,float min,float start,float active,float recovery,float advance,float weight)=>new(){
            id=id,socket="Fang",damage=dmg,reach=reach,minimum=min,startup=start,active=active,recovery=recovery,radius=.24f,weight=weight,advance=advance,
            stagger=.25f,push=.3f,cooldown=recovery+.6f,blockable=true,clash=0,defense=Defense.Either};
        d.attacks=new[]{Move("Bite",5,1.5f,0,.32f,.16f,.5f,.6f,2),Move("Lunge",8,3.2f,1.6f,.5f,.2f,.6f,2.2f,1)};
        var wing=Item(Dir+"Tattered.asset","BatWing","hunt.BatWing","Bat Wing",6,.2f,"The membrane of a Gloom Bat's wing, thin as vellum and nearly as strong. Lantern-makers use it.");
        d.harvest=new[]{new Harvest{item=wing,min=1,max=2,chance=1,guaranteed=true},
            new Harvest{item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Crude.asset"),min=1,max=1,chance=.35f}};
        var hide=Mat("BatHide",null,new Color(.17f,.14f,.13f),1,0,.2f);
        var skin=Mat("BatMembrane",null,new Color(.38f,.17f,.14f),1,0,.35f);
        var eye=Mat("BatEye",null,new Color(1,.45f,.1f),1,0,.6f,2.5f);
        var ball=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        var inner=Wing("BatWingInner",.56f,.5f,.85f);var outer=Wing("BatWingOuter",.56f,.42f,.12f);
        var root=new GameObject("Bat");
        var visual=new GameObject("Body");visual.transform.SetParent(root.transform,false);visual.transform.localPosition=Vector3.up*Aloft;
        var rig=Part(visual.transform,"Rig",Vector3.zero);
        var core=Part(rig,"Core",Vector3.zero,ball,hide,new Vector3(.24f,.22f,.4f));
        var skull=Part(core,"Skull",new Vector3(0,.07f,.22f),ball,hide,new Vector3(.19f,.18f,.2f));
        Part(skull,"Fang",new Vector3(0,-.06f,.13f));
        Part(skull,"Snout",new Vector3(0,-.025f,.09f),ball,hide,new Vector3(.09f,.07f,.09f));
        foreach(var s in new[]{-1,1})
        {
            Part(skull,"Ear"+(s<0?"L":"R"),new Vector3(s*.075f,.13f,-.02f),ball,hide,new Vector3(.08f,.24f,.035f)).localRotation=Quaternion.Euler(-8,0,-s*18);
            Part(skull,"Eye"+(s<0?"L":"R"),new Vector3(s*.05f,.03f,.085f),ball,eye,Vector3.one*.06f);
            var w=Part(core,"Wing"+(s<0?"L":"R"),new Vector3(s*.09f,.05f,.03f),inner,skin);
            w.localRotation=Quaternion.Euler(0,s<0?180:0,0);
            // The left wing is the right one turned about: its mesh is flipped fore and aft so both leading edges face forward.
            if(s<0)w.GetChild(0).localScale=new Vector3(1,1,-1);
            var tip=Part(w,"WingTip"+(s<0?"L":"R"),new Vector3(.56f,0,0),outer,skin);
            if(s<0)tip.GetChild(0).localScale=new Vector3(1,1,-1);
            // The arm along the leading edge, so the wing reads from the front as well as from above.
            Part(w,"Arm"+(s<0?"L":"R"),new Vector3(.28f,0,(s<0?-1:1)*.22f),ball,hide,new Vector3(.58f,.03f,.035f));
        }
        Pose Fly(float t,float beats,float amp,float pitch,float bob=.04f,float roll=0)
        {
            float w=Mathf.Sin(t*beats*Mathf.PI*2);
            return new Pose{core=new Vector3(0,-w*bob,0),tilt=new Vector3(pitch,0,roll),skull=new Vector3(-pitch*.6f,0,0),wing=w*amp+6,tip=Mathf.Sin(t*beats*Mathf.PI*2-.9f)*amp*.7f};
        }
        float drop=-(Aloft-.14f);
        Pose Down(float fold)=>new Pose{core=new Vector3(0,drop,0),tilt=new Vector3(-8,0,172),skull=new Vector3(10,0,0),wing=fold,tip=-30};
        AnimationClip C(string name,float length,System.Func<float,Pose> at)=>Clip("Bat",name,length,t=>Wings(at(t)));
        var clips=new List<AnimationClip>{
            C("Idle",1,t=>Fly(t,3,36,4)),
            C("Alert",.8f,t=>Fly(t,3,50,-14,.05f)),
            C("Guard",1,t=>Fly(t,3,40,-8)),
            C("TurnLeft",.5f,t=>Fly(t,2,40,6,.03f,16)),
            C("TurnRight",.5f,t=>Fly(t,2,40,6,.03f,-16)),
            C("Start",.3f,t=>Fly(t,1,46,10*t)),
            C("Stop",.3f,t=>Fly(t,1,44,12*(1-t))),
            C("Walk",.8f,t=>Fly(t,3,42,12)),
            C("Run",.6f,t=>Fly(t,3,56,24,.05f)),
            C("Flinch",.35f,t=>{var p=Fly(t,1,20,-22*Mathf.Sin(t*Mathf.PI));p.core+=new Vector3(0,.05f,-.16f*Mathf.Sin(t*Mathf.PI));p.wing=48;return p;}),
            C("HeavyHit",.6f,t=>{var p=Fly(t,2,24,-34*Mathf.Sin(t*Mathf.PI),.03f,40*Mathf.Sin(t*Mathf.PI));p.core+=new Vector3(0,-.22f*Mathf.Sin(t*Mathf.PI),-.3f*Mathf.Sin(t*Mathf.PI));return p;}),
            C("Parried",.7f,t=>{var p=Fly(t,2,22,-30*Mathf.Sin(t*Mathf.PI),.03f,-36*Mathf.Sin(t*Mathf.PI));p.core+=new Vector3(0,-.15f*Mathf.Sin(t*Mathf.PI),-.34f*Mathf.Sin(t*Mathf.PI));return p;}),
            C("Stunned",1.2f,t=>{var p=Fly(t,5,18,10,.02f,24*Mathf.Sin(t*Mathf.PI*4));p.core+=new Vector3(0,-.4f,0);return p;}),
            C("Recover",.6f,t=>{var p=Fly(t,2,48,8*(1-t));p.core+=new Vector3(0,-.4f*(1-t),0);return p;}),
            C("Death",.9f,t=>{float f=t*t;var p=Fly(t,2,30*(1-t),-8*t,.02f,172*t);p.core=new Vector3(0,drop*f,0);p.wing=Mathf.Lerp(p.wing,-62,t);p.tip=Mathf.Lerp(p.tip,-30,t);p.skull=new Vector3(10*t,0,0);return p;}),
            C("Dead",.5f,t=>Down(-62)),
            C("Bite",.98f,t=>{float s=Mathf.Clamp01(t/.33f),hit=t<.33f?-s*.12f:t<.5f?.34f:.34f*(1-(t-.5f)/.5f);var p=Fly(t,3,44,t<.33f?-16*s:18);p.core+=new Vector3(0,t<.33f?.06f*s:-.08f,hit);p.skull=new Vector3(t>.3f && t<.52f?24:-6,0,0);return p;}),
            C("Lunge",1.3f,t=>{float s=Mathf.Clamp01(t/.385f),dive=t<.385f?0:t<.54f?1:1-(t-.54f)/.46f;var p=Fly(t,4,t<.385f?54:26,t<.385f?-22*s:34*dive);p.core+=new Vector3(0,t<.385f?.24f*s:.24f-.6f*dive,t<.385f?-.1f*s:.4f*dive);p.skull=new Vector3(dive>0?20:-8,0,0);return p;})};
        d.clips=clips.ToArray();
        var brain=root.AddComponent<MonsterBrain>();brain.visual=visual;
        brain.posture=new EnemyPosture(0){maximum=45,parry=20,light=5,heavy=15,delay=2,rate=10,duration=2};
        Ok(Bone(root,"Fang") && Bone(root,"WingTipL") && Bone(root,"WingTipR") && d.clips.Length==18 && root.GetComponent<Carvable>(),"the Gloom Bat has a body of its own: trunk, head, ears, eyes and two jointed wings, and eighteen motions");
        Bank(visual,"Bat");
        root.AddComponent<GloomBat>();
        Finish(root,d,"Bat");
        var made=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Bat.prefab");
        var cap=made.GetComponent<CapsuleCollider>();
        Ok(cap.height<1 && cap.center.y-cap.height*.5f>=Aloft-.01f && AssetDatabase.LoadAssetAtPath<TextAsset>(Dir+"BatMotion.bytes"),$"its body is in the air: the collider's foot is {cap.center.y-cap.height*.5f:0.00} m above the floor, and its poses are baked for a player build");
    }
    // The species rows of the tuning asset: the new kinds get theirs, the stand-ins keep rows under their own names.
    // ---- Section 51D.4, the Brood Mother: the Vault Spider's body half as large again, pale, with a brood to call ----
    static void Brood()
    {
        const float size=1.55f;
        var d=Clone(Dir+"Spider.asset","Broodmother");
        d.tribe=Tribe.Broodmother;d.borrowed=true;d.frame=Tribe.Spider;d.title="Brood Mother";d.voice="Deepcrawler";d.pitch=.72f;
        d.hp=260;d.speed=3.4f;d.radius*=size;d.height*=size;d.poise=45;d.resist=.15f;d.carveSeconds=3;d.leash=16;d.patrol=1;
        d.territory=7;d.warnSeconds=1.5f;d.warnRange=6;d.groundSense=3;d.turnSpeed=240;d.callRange=14;
        foreach(var a in d.attacks){a.damage=a.id=="Lash"?19:8;a.reach*=size;a.radius*=size;a.minimum*=size;a.push*=1.5f;}
        var gland=Item(Kinds+"SpiderChitin.asset","SilkGland","hunt.SilkGland","Silk Gland",58,.6f,"The spinning gland of a Brood Mother, still full. Bowyers and surgeons bid against each other for one.");
        d.harvest=new[]{
            new Harvest{item=gland,min=1,max=1,chance=1,guaranteed=true},
            new Harvest{item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Kinds+"SpiderChitin.asset"),min=1,max=2,chance=.9f},
            new Harvest{item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Kinds+"SpiderFang.asset"),min=2,max=2,chance=1}};
        var root=Open(Dir+"Spider.prefab");
        var figure=root.GetComponentInChildren<SkinnedMeshRenderer>();
        var eyes=figure.sharedMaterials.Length>2?figure.sharedMaterials[2]:null;
        figure.sharedMaterials=new[]{Mat("BroodShell",null,new Color(.62f,.58f,.5f),1,0,.5f),Mat("BroodBand",null,new Color(.5f,.08f,.08f),1,0,.5f),eyes};
        root.transform.localScale=Vector3.one*size;
        root.AddComponent<BroodMother>();
        Ok(figure && root.GetComponent<GroundSense>() && root.GetComponent<BroodMother>() && d.clips.Length==18,$"the Brood Mother is the Vault Spider's body {size} times the size, pale with a blood-red back, with a brood to call ({root.GetComponent<BroodMother>().brood} hatchlings at half her health)");
        Finish(root,d,"Broodmother");
    }
    static void Rows()
    {
        var tuning=AssetDatabase.LoadAssetAtPath<EcologyTuning>("Assets/Resources/Ecology/EcologyTuning.asset");
        if(!tuning){Ok(false,"no EcologyTuning asset");return;}
        var rows=tuning.senses.ToList();
        foreach(var row in EcologyTuning.Defaults())
        {
            int i=rows.FindIndex(r=>r.tribe==row.tribe);
            if(i<0)rows.Add(row);
            else if(row.tribe is Tribe.Brute or Tribe.Sentinel or Tribe.Deepcrawler)rows[i].archetype=row.archetype;
        }
        tuning.senses=rows.ToArray();
        EditorUtility.SetDirty(tuning);
        Ok(new[]{Tribe.Skeleton,Tribe.Spider,Tribe.Knight,Tribe.Bat,Tribe.Broodmother}.All(t=>tuning.senses.Any(r=>r.tribe==t)),"the tuning asset has a species row for the Skeleton, the Spider, the Knight, the Bat and the Brood Mother");
    }
    // What they look like: one sheet of three views each, for the person and for the audit.  -kindShots -shotFolder <dir>
    static void Shots()
    {
        var args=System.Environment.GetCommandLineArgs();int at=System.Array.IndexOf(args,"-shotFolder");
        string folder=at>=0?args[at+1]:"Art/Super/Logs/Kinds";Directory.CreateDirectory(folder);
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.42f,.42f,.46f);
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.3f;sun.transform.rotation=Quaternion.Euler(40,-35,0);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.localScale=Vector3.one*10;
        floor.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.3f,.3f,.33f)};
        var cam=new GameObject("Cam").AddComponent<Camera>();cam.fieldOfView=35;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.12f,.12f,.15f);
        foreach(var kind in new[]{"Skeleton","Spider","Knight","Bat","Broodmother"})
        {
            var def=Resources.Load<MonsterDefinition>("Hunt/"+kind);
            var o=(GameObject)PrefabUtility.InstantiatePrefab(def.prefab);
            o.transform.position=Vector3.zero;
            var model=o.GetComponent<MonsterBrain>().visual;
            var idle=def.clips.FirstOrDefault(c=>c.name.Split('|')[^1]=="Idle");
            if(idle)idle.SampleAnimation(model,idle.length*(kind=="Bat"?.08f:.3f));
            var rs=o.GetComponentsInChildren<Renderer>();
            var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
            float dist=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)*2.1f+1;
            var sheet=new Texture2D(1500,500,TextureFormat.RGB24,false);
            var rt=new RenderTexture(500,500,24);cam.targetTexture=rt;
            int k=0;
            foreach(var yaw in new[]{25f,100f,180f})
            {
                cam.transform.position=bounds.center+Quaternion.Euler(14,yaw+180,0)*Vector3.back*dist;cam.transform.LookAt(bounds.center);
                cam.Render();RenderTexture.active=rt;
                var tile=new Texture2D(500,500,TextureFormat.RGB24,false);tile.ReadPixels(new Rect(0,0,500,500),0,0);tile.Apply();
                sheet.SetPixels(k*500,0,500,500,tile.GetPixels());k++;
            }
            RenderTexture.active=null;cam.targetTexture=null;sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder,kind+".png"),sheet.EncodeToPNG());
            Debug.Log($"KINDS shot {kind}: size {bounds.size}, renderers {rs.Length} -> {Path.Combine(folder,kind+".png")}");
            Object.DestroyImmediate(o);
        }
    }
}
