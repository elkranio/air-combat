using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace M01GeographyStudy02
{
    public static partial class SectorNatureAuthoring
    {
        [Serializable] private sealed class StoneZonePlan { public StoneZone[] zones; }
        [Serializable] private sealed class StoneZone
        {
            public string name; public float x,z,search; public int minimum; public bool optional; public StonePlacement[] props;
        }
        [Serializable] private sealed class StonePlacement { public string prefab; public float x,z,scale,yaw; }
        private sealed class SeatedStone
        {
            public GameObject prefab; public Vector3 position; public float scale,yaw,radius; public string name;
        }
        private sealed class SeatedZone
        {
            public string name; public Vector2 center; public int requested; public List<SeatedStone> stones;
        }

        [MenuItem("Air Combat/Authoring/M01 Landscape Working/Bake F SW stone compositions")]
        public static void BakeSWStones()=>BakeStones("SW");

        [MenuItem("Air Combat/Authoring/M01 Landscape Working/Bake F NW stone compositions")]
        public static void BakeNWStones()=>BakeStones("NW");

        public static void BakeStones(string sector)
        {
            sector=DecorationGrid.StorageId(sector);
            var area=SectorArea(sector);
            string stoneRoot=sector+" Authored stone compositions";
            string stonePlan=Package+"Drafts/F/"+sector+"_Stones.json";
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
               SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty ||
               string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Use one saved scene in Edit Mode after compilation.");
            var plan=JsonUtility.FromJson<StoneZonePlan>(File.ReadAllText(stonePlan));
            if(plan==null || plan.zones==null || plan.zones.Length==0) throw new InvalidDataException(stonePlan);
            var shapes=StoneShapes().ToDictionary(s=>s.Name,StringComparer.Ordinal);
            var prefabs=new Dictionary<string,GameObject>(StringComparer.Ordinal);
            var names=new HashSet<string>(StringComparer.Ordinal);
            foreach(var zone in plan.zones)
            {
                if(string.IsNullOrWhiteSpace(zone.name) || !names.Add(zone.name) || zone.search<0 || zone.search>65 ||
                   zone.props==null || zone.minimum<1 || zone.minimum>zone.props.Length || zone.props.Length>12)
                    throw new InvalidDataException("Invalid stone zone: "+zone.name);
                foreach(var spec in zone.props)
                {
                    if(!shapes.ContainsKey(spec.prefab) || spec.scale<.55f || spec.scale>1.5f ||
                       Mathf.Abs(spec.x)>45 || Mathf.Abs(spec.z)>45)
                        throw new InvalidDataException("Invalid stone placement: "+spec.prefab);
                    if(prefabs.ContainsKey(spec.prefab)) continue;
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder+"Prefabs/"+spec.prefab+".prefab");
                    if(!prefab || !prefab.GetComponent<MeshFilter>() || !prefab.GetComponent<MeshRenderer>() ||
                       prefab.GetComponentsInChildren<Collider>(true).Length!=0 ||
                       prefab.GetComponentsInChildren<MonoBehaviour>(true).Length!=0)
                        throw new InvalidOperationException("Missing or invalid approved StoneKit prefab: "+spec.prefab);
                    prefabs.Add(spec.prefab,prefab);
                }
            }
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var roots=scene.GetRootGameObjects();
            var land=DecorationGrid.Ground(roots.Single(r=>r.name==GeographyAuthoring.LandRoot).transform,sector);
            var parent=roots.Single(r=>r.name==GeographyAuthoring.AnchorRoot).transform.Find(sector);
            if(!land || !parent) throw new InvalidOperationException("Expected restored sector terrain and anchors.");
            var nature=parent.Find(sector+" Baked nature");
            if(!nature) throw new InvalidOperationException("Bake sector nature before placing stones.");
            var old=parent.Find(stoneRoot);
            if(old && (old.GetComponentsInChildren<Collider>(true).Length!=0 || old.GetComponentsInChildren<MonoBehaviour>(true).Length!=0))
                throw new InvalidOperationException("Unexpected gameplay component in authored stone root.");
            var surface=new Surface(land,DecorationGrid.IsLegacy(sector)?(Rect?)null:area);var guard=new Protection(roots,area);
            if(surface.faces.Any(f=>f.id==28 || f.id==100)) throw new InvalidOperationException("Restore sector meadow before placing stones.");
            var occupied=new HashSet<Vector2Int>();
            foreach(var f in nature.GetComponentsInChildren<MeshFilter>())
                if(!f.name.StartsWith("Bed ",StringComparison.Ordinal))
                    foreach(var vertex in f.sharedMesh.vertices)
                    {
                        var p=f.transform.TransformPoint(vertex);occupied.Add(StoneCell(new Vector2(p.x,p.z)));
                    }
            bool ClearTrees(Vector2 p)
            {
                var cell=StoneCell(p);
                for(int dz=-1;dz<=1;dz++) for(int dx=-1;dx<=1;dx++)
                    if(occupied.Contains(cell+new Vector2Int(dx,dz))) return false;
                return true;
            }
            bool Safe(Vector2 p,out float h)
            {
                h=0;
                return p.x>area.xMin+12 && p.x<area.xMax-12 && p.y>area.yMin+12 && p.y<area.yMax-12 &&
                    !guard.Excluded(p) && ClearTrees(p) && surface.Sample(p,out h,out var n) && n.y>=.975f;
            }
            // Fixed authored offsets; only bounded editor-time seating adjustments are allowed.
            var nudges=StoneOffsets(8,2);
            var committed=new List<SeatedZone>();
            foreach(var zone in plan.zones)
            {
                SeatedZone best=null;
                var desired=new Vector2(zone.x,zone.z);
                foreach(var delta in StoneOffsets(zone.search,5))
                {
                    var center=desired+delta;
                    if(committed.Any(g=>(g.center-center).sqrMagnitude<65*65)) continue;
                    var placed=new List<SeatedStone>();
                    foreach(var spec in zone.props)
                    {
                        var shape=shapes[spec.prefab];
                        float radius=shape.Vertices.Max(v=>new Vector2(v.x,v.z).magnitude)*spec.scale;
                        var q=Quaternion.Euler(0,spec.yaw,0);
                        var vertices=shape.Vertices.Select(v=>q*(v*spec.scale)).ToArray();
                        foreach(var adjust in nudges)
                        {
                            var p=center+new Vector2(spec.x,spec.z)+adjust;
                            if(!Safe(p,out float y)) continue;
                            if(placed.Concat(committed.SelectMany(g=>g.stones)).Any(s=>
                                (new Vector2(s.position.x,s.position.z)-p).sqrMagnitude<Mathf.Pow(s.radius+radius+1.25f,2))) continue;
                            bool valid=true;float low=float.PositiveInfinity,high=float.NegativeInfinity;
                            foreach(var v in vertices)
                            {
                                if(!Safe(p+new Vector2(v.x,v.z),out float h) || Mathf.Abs(h-y)>.45f ||
                                   (v.y<-.3f*spec.scale && y+v.y>h-.03f) ||
                                   (v.y>=.20f*spec.scale && y+v.y<h+.08f)) {valid=false;break;}
                                low=Mathf.Min(low,h);high=Mathf.Max(high,h);
                            }
                            if(!valid || high-low>.58f) continue;
                            // Also sample radial interior points so the footprint cannot bridge a tree or steep dip.
                            foreach(float a in new[]{.33f,.66f})
                            {
                                foreach(var v in vertices)
                                    if(!Safe(p+new Vector2(v.x,v.z)*a,out float h) || Mathf.Abs(h-y)>.45f)
                                    {valid=false;break;}
                                if(!valid) break;
                            }
                            if(!valid) continue;
                            placed.Add(new SeatedStone{prefab=prefabs[spec.prefab],name=spec.prefab,
                                position=new Vector3(p.x,y,p.y),yaw=spec.yaw,scale=spec.scale,radius=radius});
                            break;
                        }
                    }
                    if(best==null || placed.Count>best.stones.Count)
                        best=new SeatedZone{name=zone.name,center=center,requested=zone.props.Length,stones=placed};
                    if(placed.Count==zone.props.Length) break;
                }
                if(best==null || best.stones.Count<zone.minimum)
                {
                    if(!zone.optional)
                        throw new InvalidOperationException("No coherent local site for "+zone.name+"; previous stone composition retained. Adjust "+stonePlan);
                    Debug.LogWarning($"{sector} STONES: optional pocket {zone.name} has no safe seating; omitted.");
                    continue;
                }
                committed.Add(best);
            }
            if(committed.Count==0)
                throw new InvalidOperationException("No safe optional stone pocket in "+sector+"; previous stone composition retained.");
            // Stage all instances before replacing the owned root. No terrain, forest or prefab asset writes.
            var staging=new GameObject(stoneRoot+" (staging)");
            SceneManager.MoveGameObjectToScene(staging,scene);
            staging.transform.SetParent(parent,true);
            try
            {
                foreach(var zone in committed)
                {
                    var group=new GameObject(zone.name);
                    group.transform.SetParent(staging.transform,true);
                    group.transform.position=new Vector3(zone.center.x,0,zone.center.y);
                    for(int i=0;i<zone.stones.Count;i++)
                    {
                        var s=zone.stones[i];
                        var obj=(GameObject)PrefabUtility.InstantiatePrefab(s.prefab,scene);
                        if(!obj) throw new InvalidOperationException("Failed to instantiate "+s.name);
                        obj.transform.SetParent(group.transform,true);
                        obj.transform.SetPositionAndRotation(s.position,Quaternion.Euler(0,s.yaw,0));
                        // The sector anchor hierarchy is identity in F; preserve prefab unit scale relative to it.
                        if(group.transform.lossyScale!=Vector3.one) throw new InvalidOperationException("Expected identity sector scale.");
                        obj.transform.localScale=Vector3.one*s.scale;
                        obj.name=$"{i+1:D2} {s.name}";
                    }
                    var msg=$"{sector} STONES / {zone.name}: {zone.stones.Count}/{zone.requested} groups at X{zone.center.x:F1} Z{zone.center.y:F1}.";
                    if(zone.stones.Count<zone.requested) Debug.LogWarning(msg);else Debug.Log(msg);
                }
                if(old) Object.DestroyImmediate(old.gameObject);
                staging.name=stoneRoot;
            }
            catch {if(staging) Object.DestroyImmediate(staging);throw;}
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save working F.");
            Selection.activeGameObject=staging;
            if(SceneView.lastActiveSceneView!=null)
            {
                var p=committed[0].center;
                SceneView.lastActiveSceneView.LookAt(new Vector3(p.x,0,p.y),Quaternion.Euler(50,0,0),95f);
            }
            Debug.Log($"{sector} STONES: {committed.Sum(g=>g.stones.Count)} prefab groups in {committed.Count} authored zones. Ground and nature untouched.");
        }

        private static Vector2[] StoneOffsets(float radius,float step)
        {
            var result=new List<Vector2>();int n=Mathf.FloorToInt(radius/step);
            for(int z=-n;z<=n;z++) for(int x=-n;x<=n;x++)
            {
                var p=new Vector2(x*step,z*step);if(p.sqrMagnitude<=radius*radius) result.Add(p);
            }
            return result.OrderBy(p=>p.sqrMagnitude).ThenBy(p=>p.x).ThenBy(p=>p.y).ToArray();
        }
    }
}
