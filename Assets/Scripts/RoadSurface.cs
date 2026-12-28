using System;
using UnityEngine;

public class RoadSurface : MonoBehaviour {
    [Serializable] public class Data {
        public ValleyMap.Point[] vertices;
        public int[] indices;
    }

    Mesh mesh;
    public void Build(Data data, Material material) {
        var vertices = Array.ConvertAll(data.vertices, p => p.V);
        mesh = new Mesh { name = "At-grade carriageway" };
        if (vertices.Length > 65535)
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.uv = Array.ConvertAll(vertices, p => new Vector2(p.x, p.z));
        mesh.triangles = data.indices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
    }
    void OnDestroy() { if (mesh) Destroy(mesh); }
}
