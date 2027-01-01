using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

public sealed class ValleyGT : MonoBehaviour
{
    readonly List<Mesh> meshes = new List<Mesh>();
    readonly Transform[] wheels = new Transform[4];
    readonly Transform[] calipers = new Transform[2];
    Material finish;

    public void Assemble(WheelCollider[] suspension)
    {
        finish = new Material(Resources.Load<Shader>("Racing/Street"));
        var asset = Resources.Load<TextAsset>("Yatra/ValleyGT");
        using (var input = new MemoryStream(asset.bytes))
        using (var gzip = new GZipStream(input, CompressionMode.Decompress))
        using (var reader = new BinaryReader(gzip))
        {
            int parts = reader.ReadInt32();
            for (int i=0; i<parts; i++)
            {
                int kind = reader.ReadByte();
                Vector3 pivot = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                Mesh mesh = Decode(reader,pivot);
                meshes.Add(mesh);
                var part = new GameObject(kind==0 ? "Valley GT" : kind==1 ? "Wheel" : "Caliper");
                part.transform.SetParent(transform,false);
                part.transform.localPosition = pivot - Vector3.up*.41f;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = finish;
                int slot = (pivot.z>0 ? 0 : 2) + (pivot.x<0 ? 0 : 1);
                if (kind==2) calipers[slot] = part.transform;
                if (kind!=1) continue;
                wheels[slot] = part.transform;
                var mount = new GameObject("Suspension "+slot).transform;
                mount.SetParent(transform,false);
                mount.localPosition = part.transform.localPosition + Vector3.up*.16f;
                var wheel = mount.gameObject.AddComponent<WheelCollider>();
                wheel.radius = pivot.y;
                wheel.suspensionDistance = .25f;
                wheel.mass = 28;
                var spring = wheel.suspensionSpring;
                spring.spring = 62000;
                spring.damper = 6500;
                wheel.suspensionSpring = spring;
                wheel.ConfigureVehicleSubsteps(5,6,4);
                suspension[slot] = wheel;
            }
        }
    }

    static Mesh Decode(BinaryReader reader, Vector3 pivot)
    {
        int count = reader.ReadInt32();
        int[] indices = new int[reader.ReadInt32()*3];
        var points = new Vector3[count];
        var normals = new Vector3[count];
        var colors = new Color32[count];
        for (int i=0;i<count;i++)
        {
            points[i] = new Vector3(reader.ReadInt16(),reader.ReadInt16(),reader.ReadInt16())*.0002f-pivot;
            normals[i] = new Vector3(reader.ReadSByte(),reader.ReadSByte(),reader.ReadSByte()).normalized;
            colors[i] = new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
        }
        for (int i=0;i<indices.Length;i++) indices[i] = reader.ReadUInt16();
        var mesh = new Mesh { vertices=points, normals=normals, colors32=colors, triangles=indices };
        mesh.UploadMeshData(true);
        return mesh;
    }

    public void Pose(int slot, WheelCollider wheel)
    {
        wheel.GetWorldPose(out var position,out var rotation);
        wheels[slot].SetPositionAndRotation(position,rotation);
        if (slot<2)
            calipers[slot].SetPositionAndRotation(position,transform.rotation*Quaternion.Euler(0,wheel.steerAngle,0));
    }

    void OnDestroy()
    {
        foreach (var mesh in meshes) Destroy(mesh);
        Destroy(finish);
    }
}
