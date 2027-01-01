using System.Collections.Generic;
using UnityEngine;

// One opaque mesh and a simpler collision mesh per occupied street block.
public sealed class ShopStreet : MonoBehaviour
{
    [System.Serializable] public class Plan
    {
        public string id;
        public float[] ring;
        public float y, height, depth;
        public int edge;
        public bool shop;
    }
    [System.Serializable] class Catalogue { public Plan[] items; }

    const int Block = 64;
    const int Radius = 4;
    readonly Dictionary<Vector2Int,List<Plan>> blocks = new Dictionary<Vector2Int,List<Plan>>();
    readonly Dictionary<Vector2Int,GameObject> visible = new Dictionary<Vector2Int,GameObject>();
    Material shared;
    YatraHomes homes;
    Vector2Int last = new Vector2Int(int.MinValue,int.MinValue);

    static Vector2Int Cell(float x,float z) =>
        new Vector2Int(Mathf.FloorToInt(x/Block), Mathf.FloorToInt(z/Block));

    public void Initialize(TextAsset plans, Shader shader)
    {
        shared = new Material(shader);
        homes = gameObject.AddComponent<YatraHomes>();
        homes.Initialize();
        foreach (var plan in JsonUtility.FromJson<Catalogue>(plans.text).items)
        {
            var key = Cell(plan.ring[0],plan.ring[1]);
            if (!blocks.TryGetValue(key,out var list))
                blocks[key] = list = new List<Plan>();
            list.Add(plan);
        }
    }

    public void Stream(Vector3 position)
    {
        var center = Cell(position.x,position.z);
        if (center == last) return;
        last = center;
        foreach (var pair in blocks)
        {
            var delta = pair.Key-center;
            bool near = Mathf.Abs(delta.x)<=Radius && Mathf.Abs(delta.y)<=Radius;
            if (visible.TryGetValue(pair.Key,out var obj))
            {
                if (near) continue;
                Release(obj);
                visible.Remove(pair.Key);
            }
            else if (near)
            {
                obj = new GameObject("Street "+pair.Key);
                obj.transform.SetParent(transform,false);
                visible.Add(pair.Key,obj);
                var batch = new ShopGeometry();
                foreach (var plan in pair.Value)
                    if (!homes.Place(plan.id,obj.transform)) batch.Build(plan);
                if (batch.VertexCount == 0) continue;
                obj.AddComponent<MeshFilter>().sharedMesh = batch.Mesh(false);
                obj.AddComponent<MeshRenderer>().sharedMaterial = shared;
                obj.AddComponent<MeshCollider>().sharedMesh = batch.Mesh(true);
            }
        }
    }

    static void Release(GameObject obj)
    {
        if (!obj) return;
        obj.SetActive(false);
        if (obj.TryGetComponent<MeshFilter>(out var filter)) Destroy(filter.sharedMesh);
        if (obj.TryGetComponent<MeshCollider>(out var collider)) Destroy(collider.sharedMesh);
        Destroy(obj);
    }

    void OnDestroy()
    {
        foreach (var obj in visible.Values) Release(obj);
        Destroy(shared);
    }
}
