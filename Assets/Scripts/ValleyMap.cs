using System;
using UnityEngine;
public class ValleyMap : MonoBehaviour {
 [Serializable] public class Point { public float x,y,z; public Vector3 V => new Vector3(x,y,z); }
 [Serializable] public class Feature { public string id,name,kind,heightSource,bridge,tunnel,layer; public float width,height; public bool elevationKnown; public Point[] points; }
 [Serializable] public class Map { public Feature[] roads,buildings; public RoadSurface.Data surface; public bool requiresElevation; }
 readonly System.Collections.Generic.List<Mesh> generatedBuildings = new System.Collections.Generic.List<Mesh>();
 void OnDestroy(){foreach(var mesh in generatedBuildings) if(mesh) Destroy(mesh);}
 public TextAsset mapJson;
 public Material roadMaterial, footprintMaterial;
 public bool previewUnknownHeights=false; public float previewHeight=6f;
 public float unknownRoadWidth=4f;
 void Start(){ if(!mapJson){Debug.LogError("Assign imported map JSON");return;} var map=JsonUtility.FromJson<Map>(mapJson.text); Render(map); }
 public GameObject RenderSurface(RoadSurface.Data surface){
     if(surface.vertices == null || surface.vertices.Length == 0) return null;
     var obj = new GameObject("Road surface");
     obj.transform.SetParent(transform,false);
     obj.AddComponent<RoadSurface>().Build(surface,roadMaterial);
     return obj;
 }
 public void Render(Map map){
 if(map.surface != null) RenderSurface(map.surface);
 else foreach(var road in map.roads){ if(map.requiresElevation && !road.elevationKnown)continue; if(!string.IsNullOrEmpty(road.bridge) && road.bridge!="no" || !string.IsNullOrEmpty(road.tunnel) && road.tunnel!="no" || road.layer!="0" && !string.IsNullOrEmpty(road.layer))continue; for(int i=1;i<road.points.Length;i++){var a=road.points[i-1].V;var b=road.points[i].V;var d=b-a;if(d.sqrMagnitude<0.001f)continue;var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Road "+road.id;go.transform.SetParent(transform,false);go.transform.localPosition=(a+b)/2+Vector3.down*0.1f;go.transform.localRotation=Quaternion.LookRotation(d);go.transform.localScale=new Vector3(road.width>0?road.width:unknownRoadWidth,0.2f,d.magnitude);if(roadMaterial)go.GetComponent<Renderer>().sharedMaterial=roadMaterial;}}
 foreach(var building in map.buildings){if(map.requiresElevation && !building.elevationKnown)continue;var h=building.height>0?building.height:previewUnknownHeights?previewHeight:0;var mesh=BuildingMesh.Create(building.points,h);if(mesh!=null){generatedBuildings.Add(mesh);var solid=new GameObject("Building "+building.id+" "+building.heightSource);solid.transform.SetParent(transform,false);solid.AddComponent<MeshFilter>().sharedMesh=mesh;solid.AddComponent<MeshRenderer>().sharedMaterial=footprintMaterial;solid.AddComponent<MeshCollider>().sharedMesh=mesh;continue;}var go=new GameObject("Footprint "+building.id);go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=building.points.Length;line.startWidth=line.endWidth=0.15f;if(footprintMaterial)line.sharedMaterial=footprintMaterial;for(int i=0;i<building.points.Length;i++)line.SetPosition(i,building.points[i].V+Vector3.up*0.1f);}
 }
}
