using System;
using System.Collections.Generic;
using UnityEngine;
// Put generated JSON files in Assets/Resources/ValleyTiles. Uses reference counts
// to avoid duplicate geometry where a road or building crosses a tile boundary.
public class TileStreamer : MonoBehaviour {
 [Serializable] class Tile { public int x,z; }
 [Serializable] class Manifest { public float tileSize; public Tile[] tiles; }
 class Entry { public GameObject obj; public int refs; }
 public Transform player; public ValleyMap rendererPrefab; public int radius=1; public Material terrainMaterial;
 Dictionary<Vector2Int,GameObject> terrain=new Dictionary<Vector2Int,GameObject>();
 Dictionary<Vector2Int,GameObject> roads=new Dictionary<Vector2Int,GameObject>();
 Manifest manifest; HashSet<Vector2Int> available=new HashSet<Vector2Int>();
 Dictionary<Vector2Int,List<string>> loaded=new Dictionary<Vector2Int,List<string>>();
 Dictionary<string,Entry> entries=new Dictionary<string,Entry>();
 Vector2Int previous=new Vector2Int(int.MinValue,int.MinValue);
 ShopStreet street;
 public bool proceduralShops;
 void Start(){if(manifest==null)InitializeAtPlayer();}
 public void InitializeAtPlayer(){var a=Resources.Load<TextAsset>("ValleyTiles/manifest");if(!a||!player||!rendererPrefab){Debug.LogError("Tile streamer missing inputs");enabled=false;return;}if(proceduralShops && !street)
 {
     var plans = Resources.Load<TextAsset>("Racing/Frontages");
     var shader = Resources.Load<Shader>("Racing/Street");
     if(plans && shader)
     {
         street = gameObject.AddComponent<ShopStreet>();
         street.Initialize(plans,shader);
     }
 }
 manifest=JsonUtility.FromJson<Manifest>(a.text);if(manifest.tileSize<=0){enabled=false;return;}foreach(var t in manifest.tiles)available.Add(new Vector2Int(t.x,t.z));Update();Physics.SyncTransforms();}
 public bool HasGround(Vector3 position)
 {
     Vector3 p = transform.InverseTransformPoint(position);
     return terrain.ContainsKey(new Vector2Int(Mathf.FloorToInt(p.x/manifest.tileSize),
                                               Mathf.FloorToInt(p.z/manifest.tileSize)));
 }
 void Update() => StreamAt(player.position);
 public void StreamAt(Vector3 position)
 {
 if(manifest == null) return;
 var p=transform.InverseTransformPoint(position);if(street) street.Stream(p);var c=new Vector2Int(Mathf.FloorToInt(p.x/manifest.tileSize),Mathf.FloorToInt(p.z/manifest.tileSize));if(c==previous)return;previous=c;var wanted=new HashSet<Vector2Int>();for(int x=-radius;x<=radius;x++)for(int z=-radius;z<=radius;z++){var k=c+new Vector2Int(x,z);if(available.Contains(k)){wanted.Add(k);if(!loaded.ContainsKey(k))Load(k);}}foreach(var k in new List<Vector2Int>(loaded.Keys))if(!wanted.Contains(k))Unload(k);}
 void Load(Vector2Int k){var a=Resources.Load<TextAsset>($"ValleyTiles/{k.x}_{k.y}");if(!a)return;var m=JsonUtility.FromJson<ValleyMap.Map>(a.text);if(m.requiresElevation && !LoadTerrain(k))return;var keys=new List<string>();if(m.surface != null){
 if(m.surface.vertices != null && m.surface.vertices.Length > 0){
 var obj = new GameObject("Road surface "+k);
 obj.transform.SetParent(transform,false);
 obj.AddComponent<RoadSurface>().Build(m.surface,rendererPrefab.roadMaterial);
 roads.Add(k,obj);
 }
 } else foreach(var f in m.roads)Add(f,true,keys,m.requiresElevation);if(!street) foreach(var f in m.buildings)Add(f,false,keys,m.requiresElevation);loaded.Add(k,keys);}
 bool LoadTerrain(Vector2Int k){
 var a=Resources.Load<TextAsset>($"TerrainTiles/{k.x}_{k.y}");if(!a)return false;
 var d=JsonUtility.FromJson<TerrainTile.Data>(a.text);
 if(d==null || d.x!=k.x || d.z!=k.y || !Mathf.Approximately(d.size,manifest.tileSize))return false;
 var go=new GameObject("Terrain "+k);go.transform.SetParent(transform,false);
 try {var t=go.AddComponent<TerrainTile>();t.material=terrainMaterial;t.Build(d);terrain.Add(k,go);return true;}
 catch(Exception e){Debug.LogWarning(e.Message);Destroy(go);return false;}
 }
 void Add(ValleyMap.Feature f,bool road,List<string> keys,bool requiresElevation){string key=(road?"roads:":"buildings:")+f.id;keys.Add(key);if(entries.TryGetValue(key,out var e)){e.refs++;return;}var r=Instantiate(rendererPrefab,transform);r.transform.localPosition=Vector3.zero;r.transform.localRotation=Quaternion.identity;r.transform.localScale=Vector3.one;r.enabled=false;r.Render(new ValleyMap.Map{requiresElevation=requiresElevation,roads=road?new[]{f}:new ValleyMap.Feature[0],buildings=road?new ValleyMap.Feature[0]:new[]{f}});entries.Add(key,new Entry{obj=r.gameObject,refs=1});}
 void Unload(Vector2Int k){foreach(var key in loaded[k]){var e=entries[key];if(--e.refs==0){Destroy(e.obj);entries.Remove(key);}}loaded.Remove(k);if(roads.TryGetValue(k,out var surface)){Destroy(surface);roads.Remove(k);}if(terrain.TryGetValue(k,out var ground)){Destroy(ground);terrain.Remove(k);}}
}
