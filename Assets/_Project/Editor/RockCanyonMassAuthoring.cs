using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class RockCanyonMassAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/RockCanyonLoopSandbox.unity";
        private const string ScenePath = Root + "Scenes/Sandboxes/RockCanyonMassSandbox.unity";
        private const string Parent = Root + "Art/Environment";
        private const string Folder = "RockCanyonMass03D";
        private const string Art = Parent + "/" + Folder;
        private const string Geometry = Root + "Editor/ROCK03D_Geometry.json";
        private const string Reference = Parent + "/RockCanyonRelief03C/G1B_";
        private static readonly string[] Names = {"Inner ridge", "Outer ridge"};
        [Serializable] private sealed class Data { public Variant[] variants; }
        [Serializable] private sealed class Variant { public Body[] bodies; }
        [Serializable] private sealed class Body { public Vector3[] points; public int[] faces; }

        private static T Require<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("ROCK03D: missing " + path);
            return asset;
        }

        private static Mesh Build(Body body, string name)
        {
            if (body == null || body.points == null || body.faces == null || body.faces.Length == 0 || body.faces.Length % 5 != 0)
                throw new InvalidOperationException("ROCK03D: invalid body " + name);
            var vertices = new List<Vector3>(); var normals = new List<Vector3>();
            var slots = Enumerable.Range(0,3).Select(_ => new List<int>()).ToArray();
            var edges = new Dictionary<(int,int),(int count,int direction)>();
            double volume = 0;
            void Edge(int a, int b)
            {
                var key = a < b ? (a,b) : (b,a);
                edges.TryGetValue(key, out var old);
                edges[key] = (old.count+1,old.direction+(a<b?1:-1));
            }
            for (int i = 0; i < body.faces.Length; i += 5)
            {
                int a=body.faces[i], b=body.faces[i+1], c=body.faces[i+2], slot=body.faces[i+3];
                if (a<0||b<0||c<0||a>=body.points.Length||b>=body.points.Length||c>=body.points.Length||slot<0||slot>=3||body.faces[i+4]!=0)
                    throw new InvalidOperationException("ROCK03D: invalid face " + name);
                Vector3 p=body.points[a], q=body.points[b], r=body.points[c];
                var normal=Vector3.Cross(q-p,r-p);
                if (normal.sqrMagnitude<1e-8f || float.IsNaN(normal.sqrMagnitude))
                    throw new InvalidOperationException("ROCK03D: degenerate face " + name);
                Edge(a,b); Edge(b,c); Edge(c,a);
                volume += Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                int k=vertices.Count; normal.Normalize();
                vertices.Add(p); vertices.Add(q); vertices.Add(r);
                normals.Add(normal); normals.Add(normal); normals.Add(normal);
                slots[slot].Add(k); slots[slot].Add(k+1); slots[slot].Add(k+2);
            }
            if (volume<=0 || edges.Values.Any(e=>e.count!=2||e.direction!=0))
                throw new InvalidOperationException("ROCK03D: non-closed or misoriented body " + name);
            var mesh = new Mesh {name=name,subMeshCount=3};
            mesh.SetVertices(vertices); mesh.SetNormals(normals);
            for (int s=0;s<3;s++) mesh.SetTriangles(slots[s],s,false);
            mesh.RecalculateBounds(); return mesh;
        }

        private static GameObject Group(string name)
        {
            var go = new GameObject(name); go.SetActive(false); return go;
        }

        private static void AddBodies(GameObject group, Variant data, string label, Material[] palette)
        {
            if (data == null || data.bodies == null || data.bodies.Length == 0)
                throw new InvalidOperationException("ROCK03D: empty variant " + label);
            // Keep each mesh separately registered. Combining overlapping closed
            // solids inside one RadarTerrainObstacle would cause even/odd holes.
            for (int i=0;i<data.bodies.Length;i++)
            {
                string name=label+"_"+i.ToString("D3");
                string path=Art+"/"+name+".asset";
                AssetDatabase.CreateAsset(Build(data.bodies[i],name),path);
                var mesh=Require<Mesh>(path);
                if (!EditorUtility.IsPersistent(mesh)) throw new InvalidOperationException("ROCK03D: mesh not saved " + name);
                var go=new GameObject(name); go.transform.SetParent(group.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials=palette;
                go.AddComponent<RadarTerrainObstacle>();
            }
        }

        private static MissionMapData Bake(Scene scene, GameObject[] groups, int choice)
        {
            for(int i=0;i<groups.Length;i++) groups[i].SetActive(i==choice);
            if (!TerrainSectionUnion.TryBakeForAuthoring(scene,78f,out var edges,out var fill,out int count) ||
                edges.Length==0 || fill.Length==0 || count!=groups[choice].GetComponentsInChildren<RadarTerrainObstacle>().Length)
                throw new InvalidOperationException("ROCK03D: terrain union bake failed for group " + choice);
            var data=ScriptableObject.CreateInstance<MissionMapData>();
            data.name="ROCK03D section "+choice;
            data.SetBake(AssetDatabase.AssetPathToGUID(ScenePath),new Rect(-1225,-1225,2450,2450),78f,null,count,fill.Length/3,false,Vector2.zero,Vector2.zero);
            data.SetTerrainSectionForAuthoring(edges,fill);
            string path=Art+"/Section_"+choice+".asset";
            AssetDatabase.CreateAsset(data,path);
            Debug.Log("ROCK03D: baked section "+choice+", solids="+count+", edges="+edges.Length/2);
            return Require<MissionMapData>(path);
        }

        [MenuItem("Air Combat/Authoring/Rocks/ROCK03D - Discrete masses")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount!=1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK03D: exit Play Mode; open one clean saved scene after compile.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            { EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single); Debug.Log("ROCK03D: opened existing review."); return; }
            if (AssetDatabase.IsValidFolder(Art)||Directory.Exists(Art)||File.Exists(ScenePath)||File.Exists(ScenePath+".meta"))
                throw new InvalidOperationException("ROCK03D: partial output exists; inspect first.");
            Require<SceneAsset>(Source); Require<TextAsset>(Geometry);
            Require<Mesh>(Reference+"Inner.asset"); Require<Mesh>(Reference+"Outer.asset");
            string previous=initial.path; Scene scene=default; bool copied=false,folder=false,saved=false;
            try
            {
                if (!AssetDatabase.CopyAsset(Source,ScenePath)) throw new InvalidOperationException("ROCK03D: copy failed.");
                copied=true; scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                if (!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("ROCK03D: destination scene not active.");
                var roots=scene.GetRootGameObjects();
                var session=roots.Select(r=>r.GetComponent<RockCanyonLoopFlight>()).Single(r=>r);
                var walls=Names.Select(n=>roots.Single(r=>r&&r.name==n).GetComponent<MeshFilter>()).ToArray();
                if (!session.GetComponent<FlightSession>()||!RenderSettings.sun) throw new InvalidOperationException("ROCK03D: missing flight or light.");
                foreach(var f in walls)
                    if (!f||!f.sharedMesh||!f.GetComponent<RadarTerrainObstacle>()||!f.GetComponent<MeshRenderer>()||
                        f.GetComponent<MeshRenderer>().sharedMaterials.Length!=3||f.GetComponentsInChildren<MeshFilter>(true).Length!=1||
                        f.transform.position!=Vector3.zero||f.transform.rotation!=Quaternion.identity||f.transform.lossyScale!=Vector3.one)
                        throw new InvalidOperationException("ROCK03D: unexpected original wall binding.");
                var palette=walls[0].GetComponent<MeshRenderer>().sharedMaterials;
                if (palette.Any(m=>!m)) throw new InvalidOperationException("ROCK03D: missing stone palette.");
                var data=JsonUtility.FromJson<Data>(Require<TextAsset>(Geometry).text);
                if (data==null||data.variants==null||data.variants.Length!=2) throw new InvalidOperationException("ROCK03D: expected H1 and H2.");
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder))) throw new InvalidOperationException("ROCK03D: art folder creation failed.");
                folder=true;
                var groups=new[]{Group("G1B reference"),Group("H1 buttress chain"),Group("H2 mixed towers")};
                for(int i=0;i<2;i++)
                {
                    var mesh=Require<Mesh>(Reference+(i==0?"Inner":"Outer")+".asset");
                    if (!mesh.isReadable||mesh.subMeshCount!=3) throw new InvalidOperationException("ROCK03D: reference layout changed.");
                    walls[i].transform.SetParent(groups[0].transform,false);
                    walls[i].sharedMesh=mesh;
                }
                AddBodies(groups[1],data.variants[0],"H1",palette);
                AddBodies(groups[2],data.variants[1],"H2",palette);
                var sections=new MissionMapData[3];
                for(int i=0;i<3;i++) sections[i]=Bake(scene,groups,i);
                var controller=session.gameObject.AddComponent<RockCanyonMassReview>();
                controller.Configure(groups,sections); EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("ROCK03D: scene save failed.");
                saved=true; Selection.activeGameObject=session.gameObject;
                Debug.Log("ROCK03D: 0 G1B / 1 H1 / 2 H2. Discrete closed bodies and pre-baked terrain unions.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene) EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied) AssetDatabase.DeleteAsset(ScenePath);
                    if(folder) AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
    }
}
