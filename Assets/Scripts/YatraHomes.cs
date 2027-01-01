using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

// Decode the original mobile vertex stream once. Instances share the same meshes and atlas.
public sealed class YatraHomes : MonoBehaviour
{
    [System.Serializable] class Site
    {
        public string id;
        public int model;
        public float x,y,z,sx,sy,sz,yaw,bottom;
    }
    [System.Serializable] class Sites { public Site[] items; }
    readonly Dictionary<string,Site> lots = new Dictionary<string,Site>();
    readonly List<Mesh[]> models = new List<Mesh[]>();
    Material paint, foundation;
    static readonly float[] ScreenSizes = { .26f, .105f, .045f, .008f };
    static readonly Vector2[] Bodies = {
        new Vector2(7.1f,7.8f), new Vector2(8.74f,7.2f), new Vector2(6.42f,7.72f),
        new Vector2(7.7f,6.12f), new Vector2(9.34f,7.2f), new Vector2(7.57f,6.94f),
        new Vector2(9.3f,5.66f), new Vector2(10.59f,7.2f), new Vector2(9.32f,7.168f),
        new Vector2(9.115f,6.6f), new Vector2(9.86f,10.15f)
    };

    public void Initialize()
    {
        var shader = Resources.Load<Shader>("Yatra/House");
        var atlas = Resources.Load<Texture2D>("Yatra/Atlas");
        if (!shader || !atlas || !shader.isSupported) return;
        paint = new Material(shader) { enableInstancing = true, mainTexture = atlas };
        foundation = Resources.Load<Material>("Racing/Brick");
        using (var packed = new MemoryStream())
        {
            foreach (string part in new[]{"HomesA","HomesB"})
            {
                var data = Resources.Load<TextAsset>("Yatra/"+part).bytes;
                packed.Write(data,0,data.Length);
            }
            packed.Position = 0;
            using (var stream = new GZipStream(packed,CompressionMode.Decompress))
            using (var reader = new BinaryReader(stream))
            {
                int count = reader.ReadInt32();
                for (int i=0;i<count;i++) models.Add(Decode(reader));
            }
        }
        var catalogue = Resources.Load<TextAsset>("Yatra/Sites");
        foreach (var site in JsonUtility.FromJson<Sites>(catalogue.text).items) lots.Add(site.id,site);
    }

    static Mesh[] Decode(BinaryReader reader)
    {
        string name = reader.ReadString();
        int count = reader.ReadInt32();
        int length = reader.ReadInt32();
        var vertices = new Vector3[count];
        var normals = new Vector3[count];
        var colors = new Color32[count];
        var tiles = new List<Vector3>(count);
        for (int i=0;i<count;i++)
        {
            vertices[i] = new Vector3(reader.ReadInt16(),reader.ReadInt16(),reader.ReadInt16())*.001f;
            normals[i] = new Vector3(reader.ReadSByte(),reader.ReadSByte(),reader.ReadSByte()).normalized;
            colors[i] = new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
            tiles.Add(new Vector3(reader.ReadInt16()/1024f,reader.ReadInt16()/1024f,reader.ReadByte()));
            reader.ReadByte();
        }
        var indices = new int[length];
        for (int i=0;i<length;i++) indices[i] = reader.ReadUInt16();
        int[] limits = {length,4800,1320,336};
        var variants = new Mesh[limits.Length];
        for (int level=0;level<limits.Length;level++)
        {
            var mesh = new Mesh { name=name, vertices=vertices, normals=normals, colors32=colors };
            mesh.SetUVs(0,tiles);
            mesh.SetTriangles(indices,0,Mathf.Min(length,limits[level]),0);
            mesh.UploadMeshData(true);
            variants[level] = mesh;
        }
        return variants;
    }

    public bool Place(string id, Transform block)
    {
        if (!lots.TryGetValue(id,out var site)) return false;
        var meshes = models[site.model];
        var home = new GameObject(meshes[0].name+" "+id).transform;
        home.SetParent(block,false);
        home.localPosition = new Vector3(site.x,site.y,site.z);
        home.localRotation = Quaternion.Euler(0,site.yaw,0);
        home.localScale = new Vector3(site.sx,site.sy,site.sz);
        var group = home.gameObject.AddComponent<LODGroup>();
        var levels = new LOD[meshes.Length];
        for (int i=0;i<levels.Length;i++)
        {
            var child = new GameObject("LOD "+i);
            child.transform.SetParent(home,false);
            child.AddComponent<MeshFilter>().sharedMesh = meshes[i];
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            levels[i] = new LOD(ScreenSizes[i],new Renderer[]{renderer});
        }
        group.SetLODs(levels);
        group.RecalculateBounds();

        // Yatra's collision envelopes exclude eaves and leave the courtyard passage open.
        void Body(float x,float z,float width,float depth)
        {
            float drop = (site.y-site.bottom)/site.sy;
            var basePart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePart.name = "Foundation";
            basePart.transform.SetParent(home,false);
            basePart.transform.localPosition = new Vector3(x,-drop*.5f,z);
            basePart.transform.localScale = new Vector3(width,drop,depth);
            basePart.GetComponent<Renderer>().sharedMaterial = foundation;
            var box = basePart.GetComponent<BoxCollider>();
            float floors = meshes[0].bounds.size.y/drop;
            box.center = Vector3.up*(floors*.5f);
            box.size = new Vector3(1,1+floors,1);
        }
        if (site.model == 10)
        {
            for (int side=-1;side<=1;side+=2)
            {
                Body(side*3.107f,-1.51f,3.64f,3.02f);
                Body(side*3.761f,-5.24f,2.396f,4.44f);
            }
            Body(0,-8.806f,9.855f,2.697f);
        }
        else if (site.model == 6)
        {
            Body(-.98f,-2.831f,6.774f,5.662f);
            Body(3.68f,-2.952f,2.572f,5.436f);
        }
        else
        {
            var size = Bodies[site.model];
            Body(0,-size.y*.5f,size.x,size.y);
        }
        return true;
    }

    void OnDestroy()
    {
        foreach (var variants in models) foreach (var mesh in variants) Destroy(mesh);
        Destroy(paint);
    }
}
