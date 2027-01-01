using System.Collections.Generic;
using UnityEngine;
public static class BuildingMesh {
 public static Mesh Create(ValleyMap.Point[] points,float height) {
  var verts = new List<Vector3>();
  var tris = new List<int>();
  var uv = new List<Vector2>();
  if(!Append(points,height,verts,tris,uv)) return null;
  var mesh=new Mesh();if(verts.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
 }
 public static bool Append(ValleyMap.Point[] points, float height, List<Vector3> verts,
                           List<int> tris, List<Vector2> uv = null) {
  var p=new List<Vector3>(); foreach(var q in points){var v=q.V;if(p.Count==0 || (v-p[p.Count-1]).sqrMagnitude>0.000001f)p.Add(v);}
  if(p.Count>1 && (p[0]-p[p.Count-1]).sqrMagnitude<0.000001f)p.RemoveAt(p.Count-1);
  if(p.Count<3 || height<=0)return false;
  float area=0;for(int i=0;i<p.Count;i++){var a=p[i];var b=p[(i+1)%p.Count];area+=a.x*b.z-b.x*a.z;}if(area<0)p.Reverse();
  int firstVertex = verts.Count; int firstIndex = tris.Count;
  for(int i=0;i<p.Count;i++){var a=p[i];var b=p[(i+1)%p.Count];int j=verts.Count;verts.AddRange(new[]{a,b,b+Vector3.up*height,a+Vector3.up*height});float w=Vector3.Distance(a,b);uv?.AddRange(new[]{Vector2.zero,new Vector2(w,0),new Vector2(w,height),new Vector2(0,height)});tris.AddRange(new[]{j,j+2,j+1,j,j+3,j+2});}
  int roof=verts.Count;var indices=new List<int>();for(int i=0;i<p.Count;i++){verts.Add(p[i]+Vector3.up*height);uv?.Add(new Vector2(p[i].x,p[i].z));indices.Add(i);}
  int guard=p.Count*p.Count;while(indices.Count>2 && guard-->0){bool found=false;for(int i=0;i<indices.Count;i++){int a=indices[(i+indices.Count-1)%indices.Count],b=indices[i],c=indices[(i+1)%indices.Count];if(Cross(p[a],p[b],p[c])<=0.000001f)continue;bool inside=false;foreach(int k in indices){if(k==a||k==b||k==c)continue;if(Cross(p[a],p[b],p[k])>=0 && Cross(p[b],p[c],p[k])>=0 && Cross(p[c],p[a],p[k])>=0){inside=true;break;}}if(inside)continue;tris.AddRange(new[]{roof+a,roof+c,roof+b});indices.RemoveAt(i);found=true;break;}if(!found){
    verts.RemoveRange(firstVertex,verts.Count-firstVertex);
    tris.RemoveRange(firstIndex,tris.Count-firstIndex);
    return false;
   }}
  return true;
 }
 static float Cross(Vector3 a,Vector3 b,Vector3 c){return (b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);}
}
