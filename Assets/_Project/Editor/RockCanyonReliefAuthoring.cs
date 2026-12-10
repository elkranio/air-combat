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
    public static class RockCanyonReliefAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/RockCanyonLoopSandbox.unity";
        private const string ScenePath = Root + "Scenes/Sandboxes/RockCanyonReliefSandbox.unity";
        private const string Parent = Root + "Art/Environment";
        private const string Folder = "RockCanyonRelief03C";
        private const string Art = Parent + "/" + Folder;
        private const string Geometry = Root + "Editor/ROCK03C_Geometry.json";
        private static readonly string[] Names = {"Inner ridge", "Outer ridge"};
        [Serializable] private sealed class Data { public Wall[] walls; }
        [Serializable] private sealed class Wall { public Vector3[] points; public int[] faces; }
        private static T Require<T>(string path) where T : UnityEngine.Object
        { var a=AssetDatabase.LoadAssetAtPath<T>(path); if(!a)throw new InvalidOperationException("ROCK03C: missing "+path); return a; }
        private static string Reference(int i, int pair)
        {
            string suffix = i == 0 ? "Inner" : "Outer";
            return Parent + (pair == 0 ? "/RockCanyonMonolithic03B3/F1_" :
                pair == 1 ? "/RockCanyonAnatomy03B/D2_" : "/RockCanyonMonolithic03B3/F2_") + suffix + ".asset";
        }

        // The serialized cage is generated and validated offline; validate again
        // at Unity float precision before creating any persistent art assets.
        private static Mesh Build(Wall wall, string name, bool capped)
        {
            if(wall == null || wall.points == null || wall.faces == null || wall.faces.Length % 5 != 0)
                throw new InvalidOperationException("ROCK03C: invalid data "+name);
            var vertices=new List<Vector3>(); var normals=new List<Vector3>();
            var indices=Enumerable.Range(0,capped?6:3).Select(_=>new List<int>()).ToArray();
            var edges=new Dictionary<(int,int),(int count,int direction)>(); double volume=0; int capCount=0;
            void Edge(int a,int b)
            {
                var key=a<b?(a,b):(b,a); edges.TryGetValue(key,out var old);
                edges[key]=(old.count+1,old.direction+(a<b?1:-1));
            }
            for(int i=0;i<wall.faces.Length;i+=5)
            {
                int a=wall.faces[i],b=wall.faces[i+1],c=wall.faces[i+2],slot=wall.faces[i+3],cap=wall.faces[i+4];
                if(a<0||b<0||c<0||a>=wall.points.Length||b>=wall.points.Length||c>=wall.points.Length||slot<0||slot>2||cap<0||cap>1||(!capped&&cap!=0))
                    throw new InvalidOperationException("ROCK03C: invalid face index "+name);
                var p=wall.points[a]; var q=wall.points[b]; var r=wall.points[c]; var normal=Vector3.Cross(q-p,r-p);
                if(normal.sqrMagnitude<1e-8f || float.IsNaN(normal.sqrMagnitude))throw new InvalidOperationException("ROCK03C: degenerate face "+name);
                Edge(a,b);Edge(b,c);Edge(c,a);volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                int k=vertices.Count; normal.Normalize(); vertices.Add(p);vertices.Add(q);vertices.Add(r);
                normals.Add(normal);normals.Add(normal);normals.Add(normal);
                var list=indices[slot+3*cap];list.Add(k);list.Add(k+1);list.Add(k+2);capCount+=cap;
            }
            if(volume<=0||edges.Values.Any(e=>e.count!=2||e.direction!=0)||(capped&&capCount==0))
                throw new InvalidOperationException("ROCK03C: invalid closed oriented wall "+name);
            var mesh=new Mesh{name=name,subMeshCount=indices.Length};mesh.SetVertices(vertices);mesh.SetNormals(normals);
            for(int s=0;s<indices.Length;s++)mesh.SetTriangles(indices[s],s,false);
            mesh.RecalculateBounds(); return mesh;
        }
        [MenuItem("Air Combat/Authoring/Rocks/ROCK03C - Secondary relief")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK03C: exit Play Mode; open one clean saved scene after compile.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);Debug.Log("ROCK03C: opened existing review.");return;}
            if(AssetDatabase.IsValidFolder(Art)||Directory.Exists(Art)||File.Exists(ScenePath)||File.Exists(ScenePath+".meta"))
                throw new InvalidOperationException("ROCK03C: partial output exists; inspect first.");
            Require<SceneAsset>(Source); Require<TextAsset>(Geometry);
            for(int i=0;i<2;i++) for(int pair=0;pair<3;pair++) Require<Mesh>(Reference(i,pair));
            // Copy the known clean original flight scene, not the layered render-only
            // comparison scene. No original scene, prefab or asset is mutated.
            string previous=initial.path; Scene scene=default; bool copied=false,folder=false,saved=false;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,ScenePath))throw new InvalidOperationException("ROCK03C: copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("ROCK03C: destination scene not active.");
                var roots=scene.GetRootGameObjects();
                var session=roots.Select(r=>r.GetComponent<RockCanyonLoopFlight>()).Single(r=>r);
                var walls=Names.Select(n=>roots.Single(r=>r&&r.name==n).GetComponent<MeshFilter>()).ToArray();
                if(!session.GetComponent<FlightSession>()||!RenderSettings.sun)throw new InvalidOperationException("ROCK03C: missing flight or light.");
                foreach(var f in walls)
                    if(!f||!f.sharedMesh||!f.sharedMesh.isReadable||!f.GetComponent<RadarTerrainObstacle>()||
                        !f.GetComponent<MeshRenderer>()||f.GetComponent<MeshRenderer>().sharedMaterials.Length!=3||
                        f.GetComponentsInChildren<MeshFilter>(true).Length!=1||f.transform.position!=Vector3.zero||
                        f.transform.rotation!=Quaternion.identity||f.transform.lossyScale!=Vector3.one)
                        throw new InvalidOperationException("ROCK03C: unexpected original wall binding.");
                var palette=walls[0].GetComponent<MeshRenderer>().sharedMaterials;
                if(palette.Any(m=>!m))throw new InvalidOperationException("ROCK03C: missing stone palette.");
                var data=JsonUtility.FromJson<Data>(Require<TextAsset>(Geometry).text);
                if(data==null||data.walls==null||data.walls.Length!=4)throw new InvalidOperationException("ROCK03C: expected four cages.");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("ROCK03C: art folder creation failed.");
                folder=true;
                var meshes=new Mesh[10];
                for(int i=0;i<2;i++)
                {
                    meshes[i]=Require<Mesh>(Reference(i,0));
                    meshes[6+i]=Require<Mesh>(Reference(i,1));
                    meshes[8+i]=Require<Mesh>(Reference(i,2));
                    if(!meshes[i].isReadable||!meshes[6+i].isReadable||!meshes[8+i].isReadable||
                       meshes[i].subMeshCount!=3||meshes[6+i].subMeshCount!=3||meshes[8+i].subMeshCount!=6)
                        throw new InvalidOperationException("ROCK03C: reference layout changed.");
                }
                for(int j=0;j<4;j++)
                {
                    string label="G1"+(j<2?"A":"B")+"_"+(j%2==0?"Inner":"Outer");
                    string path=Art+"/"+label+".asset";
                    AssetDatabase.CreateAsset(Build(data.walls[j],label,false),path);
                    meshes[j+2]=Require<Mesh>(path);
                    if(!EditorUtility.IsPersistent(meshes[j+2]))throw new InvalidOperationException("ROCK03C: mesh save failed "+label);
                }
                var controller=session.gameObject.AddComponent<RockCanyonReliefReview>();
                controller.Configure(walls,meshes,palette);
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("ROCK03C: scene save failed.");
                saved=true;Selection.activeGameObject=session.gameObject;
                Debug.Log("ROCK03C: 0 F1 / 1 G1A / 2 G1B / 3 D2 / 4 F2. Actual render geometry drives radar and contact.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(ScenePath);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
    }
}
