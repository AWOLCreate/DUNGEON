using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The throne hall from Art/ThroneHall into the game: one binary asset, Resources/Kista/Hall/Hall.asset, with every mesh, picture
// and material the hall needs.
//   Unity -batchmode -executeMethod ThroneHallImport.Run -hall <Hall.bytes from export.py> -grain <folder of grain.py> -fire <Hall_Flame.png> -dust <Hall_Dust.png>
public static class ThroneHallImport
{
    const string Home="Assets/Resources/Kista/Hall/Hall.asset";
    [StructLayout(LayoutKind.Sequential)] struct Point{public Vector3 at;public short nx,ny,nz,kind;public Color32 paint;public Vector2 uv;}
    static string Arg(string key){var a=System.Environment.GetCommandLineArgs();int i=System.Array.IndexOf(a,key);return i>=0 && i+1<a.Length?a[i+1]:null;}
    public static void Run(){Make(Arg("-hall"),Arg("-grain"),Arg("-fire"),Arg("-dust"));}
    static string Text(BinaryReader r)=>System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    static Texture2D Picture(string file,TextureFormat format,FilterMode filter=FilterMode.Trilinear,TextureWrapMode wrap=TextureWrapMode.Repeat,int aniso=8)
    {
        var t=new Texture2D(2,2,TextureFormat.RGBA32,true,true);if(!t.LoadImage(File.ReadAllBytes(file)))throw new IOException(file);
        EditorUtility.CompressTexture(t,format,TextureCompressionQuality.Normal);t.name=Path.GetFileNameWithoutExtension(file);t.filterMode=filter;t.wrapMode=wrap;t.anisoLevel=aniso;return t;
    }
    public static void Make(string hall,string grain,string fire,string dust)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Home));
        var parts=new List<Object>();var kit=AssetDatabase.LoadAssetAtPath<ThroneHallKit>(Home);bool fresh=!kit;
        if(fresh)kit=ScriptableObject.CreateInstance<ThroneHallKit>();
        else foreach(var o in AssetDatabase.LoadAllAssetsAtPath(Home))if(o && o!=kit){AssetDatabase.RemoveObjectFromAsset(o);Object.DestroyImmediate(o,true);}
        var stone=new Material(Shader.Find("Dungeon/RoyalStone")){name="Hall stone"};
        using(var r=new BinaryReader(File.OpenRead(hall)))
        {
            if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(5))!="HALL3")throw new IOException("not a hall: "+hall);
            stone.SetVector("_Tops",new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
            int n=r.ReadInt32();kit.names=new string[n];kit.meshes=new Mesh[n];long points=0,faces=0;
            for(int i=0;i<n;i++)
            {
                string name=Text(r);int nv=r.ReadInt32(),ni=r.ReadInt32();var v=new NativeArray<Point>(nv,Allocator.Temp);
                var pos=MemoryMarshal.Cast<byte,Vector3>(r.ReadBytes(nv*12)).ToArray();var nor=MemoryMarshal.Cast<byte,short>(r.ReadBytes(nv*8)).ToArray();var col=MemoryMarshal.Cast<byte,Color32>(r.ReadBytes(nv*4)).ToArray();var uv=MemoryMarshal.Cast<byte,Vector2>(r.ReadBytes(nv*8)).ToArray();var tri=MemoryMarshal.Cast<byte,int>(r.ReadBytes(ni*4)).ToArray();
                for(int k=0;k<nv;k++)v[k]=new Point{at=pos[k],nx=nor[k*4],ny=nor[k*4+1],nz=nor[k*4+2],kind=nor[k*4+3],paint=col[k],uv=uv[k]};
                var m=new Mesh{name=name,indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                m.SetVertexBufferParams(nv,new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm16,4),new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                m.SetVertexBufferData(v,0,0,nv);m.SetTriangles(tri,0,true);
                // Only the order of the triangles may change: the measured light is found by the number of the point.
                m.OptimizeIndexBuffers();m.RecalculateBounds();m.UploadMeshData(false);kit.names[i]=name;kit.meshes[i]=m;parts.Add(m);points+=nv;faces+=ni/3;v.Dispose();
            }
            n=r.ReadInt32();kit.places=new ThroneHallKit.Place[n];long drawn=0;
            for(int i=0;i<n;i++)
            {
                string name=Text(r);int piece=System.Array.IndexOf(kit.names,name);kit.places[i]=new ThroneHallKit.Place{piece=piece,at=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),turn=r.ReadSingle(),mirrored=r.ReadSingle()<0,light=r.ReadInt32()};drawn+=kit.meshes[piece].GetIndexCount(0)/3;
            }
            int count=r.ReadInt32(),rows=(count+2047)/2048;var light=new Texture2D(2048,rows,TextureFormat.RGBA32,false,true){name="Measured light",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,anisoLevel=0};
            var raw=new byte[2048*rows*4];r.Read(raw,0,count*4);light.SetPixelData(raw,0);light.Apply(false,true);parts.Add(light);stone.SetTexture("_Light",light);
            Vector3[] Points(){var a=new Vector3[r.ReadInt32()];for(int i=0;i<a.Length;i++)a[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());return a;}
            kit.fires=Points();kit.candles=Points();
            int size=r.ReadInt32(),mips=r.ReadInt32();var round=new Cubemap(size,TextureFormat.RGHalf,mips){name="The hall all round",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
            for(int m=0;m<mips;m++)for(int f=0;f<6;f++)round.SetPixelData(r.ReadBytes((size>>m)*(size>>m)*4),m,(CubemapFace)f);
            round.Apply(false,true);parts.Add(round);stone.SetTexture("_Round",round);
            int q=r.ReadInt32();var mask=r.ReadBytes(q*q);var cookie=new Texture2D(q,q,TextureFormat.RGBA32,false,true){name="Windows",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};cookie.SetPixels32(mask.Select(b=>new Color32(b,b,b,b)).ToArray());cookie.Apply(false,true);parts.Add(cookie);kit.cookie=cookie;
            Debug.Log($"HALL {kit.meshes.Length} pieces {points} points {faces} faces, {kit.places.Length} places {drawn} faces drawn, light {2048}x{rows}, fires {kit.fires.Length} candles {kit.candles.Length}");
        }
        var looks=new[]{"Dressed","Paved","Polished","Cast"}.Select(x=>Picture(grain+"/Hall_"+x+".png",TextureFormat.BC7)).ToArray();
        var stack=new Texture2DArray(looks[0].width,looks[0].height,looks.Length,TextureFormat.BC7,looks[0].mipmapCount,true){name="Hall grain",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat,anisoLevel=8};
        for(int i=0;i<looks.Length;i++){for(int m=0;m<looks[i].mipmapCount;m++)stack.SetPixelData(looks[i].GetPixelData<byte>(m),m,i);Object.DestroyImmediate(looks[i]);}
        stack.Apply(false,true);parts.Add(stack);stone.SetTexture("_Grain",stack);
        // Which way the armour of the stone kings faces (statues.py).
        var kings=new[]{"Ward","Judge","Broken"}.Select(x=>Picture(grain+"/Statue_"+x+".png",TextureFormat.BC7)).ToArray();
        var carved=new Texture2DArray(kings[0].width,kings[0].height,kings.Length,TextureFormat.BC7,kings[0].mipmapCount,true){name="Stone kings",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
        for(int i=0;i<kings.Length;i++){for(int m=0;m<kings[i].mipmapCount;m++)carved.SetPixelData(kings[i].GetPixelData<byte>(m),m,i);Object.DestroyImmediate(kings[i]);}
        carved.Apply(false,true);parts.Add(carved);stone.SetTexture("_Carved",carved);
        var banner=Picture(grain+"/Hall_Banner.png",TextureFormat.BC7,FilterMode.Trilinear,TextureWrapMode.Clamp);parts.Add(banner);stone.SetTexture("_Banner",banner);
        stone.SetTexture("_Weave",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Kista/Sovereign/Royal_Weave.png"));stone.SetTexture("_WeaveN",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Kista/Sovereign/Royal_Weave_N.png"));
        var flame=new Material(Shader.Find("Dungeon/HallFlame")){name="Hall flame"};var burning=Picture(fire,TextureFormat.BC7,FilterMode.Bilinear,TextureWrapMode.Clamp,1);parts.Add(burning);flame.SetTexture("_Fire",burning);
        var beam=new Material(Shader.Find("Dungeon/HallBeam")){name="Hall moonbeam"};parts.Add(stone);parts.Add(flame);parts.Add(beam);kit.stone=stone;kit.flame=flame;kit.beam=beam;
        var cloud=new Material(Shader.Find("Dungeon/HallDust")){name="Hall dust"};var puffs=Picture(dust,TextureFormat.BC7,FilterMode.Trilinear,TextureWrapMode.Clamp,1);parts.Add(puffs);cloud.SetTexture("_Puff",puffs);parts.Add(cloud);kit.dust=cloud;
        if(fresh)AssetDatabase.CreateAsset(kit,Home);
        foreach(var p in parts)AssetDatabase.AddObjectToAsset(p,kit);
        EditorUtility.SetDirty(kit);AssetDatabase.SaveAssets();ThroneHallKit.Forget();Debug.Log($"HALL saved {new FileInfo(Home).Length/1e6f:F1} MB");
    }
}
