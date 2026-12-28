using System;
using UnityEngine;
public class TerrainTile : MonoBehaviour {
 [Serializable] public class Data { public int x,z,n; public float size,step; public float[] heights; }
 Mesh owned;
 void OnDestroy(){if(owned)Destroy(owned);}
 public TextAsset tileJson; public Material material;
 void Start(){if(tileJson)Build(JsonUtility.FromJson<Data>(tileJson.text));}
 public void Build(Data d){if(d==null || d.n<2 || d.heights==null || d.heights.Length!=d.n*d.n)throw new ArgumentException("Invalid terrain tile");int n=d.n;var v=new Vector3[n*n];var uv=new Vector2[n*n];var t=new int[(n-1)*(n-1)*6];int k=0;for(int z=0;z<n;z++)for(int x=0;x<n;x++){int i=z*n+x;v[i]=new Vector3(x*d.step,d.heights[i],z*d.step);uv[i]=new Vector2(x*d.step,z*d.step);if(x<n-1&&z<n-1){t[k++]=i;t[k++]=i+n;t[k++]=i+1;t[k++]=i+1;t[k++]=i+n;t[k++]=i+n+1;}}var m=new Mesh();owned=m;if(v.Length>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;m.vertices=v;m.uv=uv;m.triangles=t;m.RecalculateNormals();m.RecalculateBounds();transform.localPosition=new Vector3(d.x*d.size,0,d.z*d.size);gameObject.AddComponent<MeshFilter>().sharedMesh=m;gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;gameObject.AddComponent<MeshCollider>().sharedMesh=m;}
}
