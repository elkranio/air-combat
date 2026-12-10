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
    public static class RockCanyonMonolithicAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/RockCanyonLoopSandbox.unity";
        private const string ScenePath = Root + "Scenes/Sandboxes/RockCanyonMonolithicSandbox.unity";
        private const string Parent = Root + "Art/Environment";
        private const string Folder = "RockCanyonMonolithic03B3";
        private const string Art = Parent + "/" + Folder;
        private const string Geometry = Root + "Editor/ROCK03B3_Geometry.json";
        private static readonly string[] Names = {"Inner ridge", "Outer ridge"};
        [Serializable] private sealed class Data { public Wall[] walls; }
        [Serializable] private sealed class Wall { public Vector3[] points; public int[] faces; }
        private static T Require<T>(string path) where T : UnityEngine.Object
        { var a=AssetDatabase.LoadAssetAtPath<T>(path); if(!a)throw new InvalidOperationException("ROCK03B3: missing "+path); return a; }
        private static string Reference(int i, bool directional) => Parent + (directional ? "/RockCanyonDirectional03B2/E2_" : "/RockCanyonAnatomy03B/D2_") + (i==0?"Inner":"Outer") + ".asset";

        // The serialized cage is generated and validated offline; validate again
        // at Unity float precision before creating any persistent art assets.
        private static Mesh Build(Wall wall, string name, bool capped)
        {
            if(wall == null || wall.points == null || wall.faces == null || wall.faces.Length % 5 != 0)
                throw new InvalidOperationException("ROCK03B3: invalid data "+name);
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
                    throw new InvalidOperationException("ROCK03B3: invalid face index "+name);
                var p=wall.points[a]; var q=wall.points[b]; var r=wall.points[c]; var normal=Vector3.Cross(q-p,r-p);
                if(normal.sqrMagnitude<1e-8f || float.IsNaN(normal.sqrMagnitude))throw new InvalidOperationException("ROCK03B3: degenerate face "+name);
                Edge(a,b);Edge(b,c);Edge(c,a);volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                int k=vertices.Count; normal.Normalize(); vertices.Add(p);vertices.Add(q);vertices.Add(r);
                normals.Add(normal);normals.Add(normal);normals.Add(normal);
                var list=indices[slot+3*cap];list.Add(k);list.Add(k+1);list.Add(k+2);capCount+=cap;
            }
            if(volume<=0||edges.Values.Any(e=>e.count!=2||e.direction!=0)||(capped&&capCount==0))
                throw new InvalidOperationException("ROCK03B3: invalid closed oriented wall "+name);
            var mesh=new Mesh{name=name,subMeshCount=indices.Length};mesh.SetVertices(vertices);mesh.SetNormals(normals);
            for(int s=0;s<indices.Length;s++)mesh.SetTriangles(indices[s],s,false);
            mesh.RecalculateBounds(); return mesh;
        }
        private static Material Pale(Material source,string label,Color color)
        {
            string path=Art+"/"+label+".mat";
            var m=new Material(source){name=label};
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
            if(m.HasProperty("_Color"))m.SetColor("_Color",color);
            AssetDatabase.CreateAsset(m,path);return Require<Material>(path);
        }
        [MenuItem("Air Combat/Authoring/Rocks/ROCK03B3 - Monolithic flow")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK03B3: exit Play Mode; open one clean saved scene after compile.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);Debug.Log("ROCK03B3: opened existing review.");return;}
            if(AssetDatabase.IsValidFolder(Art)||Directory.Exists(Art)||File.Exists(ScenePath)||File.Exists(ScenePath+".meta"))
                throw new InvalidOperationException("ROCK03B3: partial output exists; inspect first.");
            Require<SceneAsset>(Source); Require<TextAsset>(Geometry);
            for(int i=0;i<2;i++){Require<Mesh>(Reference(i,false));Require<Mesh>(Reference(i,true));}
            // Copy the known clean original flight scene, not the layered render-only
            // comparison scene. No original scene, prefab or asset is mutated.
            string previous=initial.path; Scene scene=default; bool copied=false,folder=false,saved=false;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,ScenePath))throw new InvalidOperationException("ROCK03B3: copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("ROCK03B3: destination scene not active.");
                var roots=scene.GetRootGameObjects();
                var session=roots.Select(r=>r.GetComponent<RockCanyonLoopFlight>()).Single(r=>r);
                var walls=Names.Select(n=>roots.Single(r=>r&&r.name==n).GetComponent<MeshFilter>()).ToArray();
                if(!session.GetComponent<FlightSession>()||!RenderSettings.sun)throw new InvalidOperationException("ROCK03B3: missing flight or light.");
                foreach(var f in walls)
                    if(!f||!f.sharedMesh||!f.sharedMesh.isReadable||!f.GetComponent<RadarTerrainObstacle>()||
                        !f.GetComponent<MeshRenderer>()||f.GetComponent<MeshRenderer>().sharedMaterials.Length!=3||
                        f.GetComponentsInChildren<MeshFilter>(true).Length!=1||f.transform.position!=Vector3.zero||
                        f.transform.rotation!=Quaternion.identity||f.transform.lossyScale!=Vector3.one)
                        throw new InvalidOperationException("ROCK03B3: unexpected original wall binding.");
                var palette=walls[0].GetComponent<MeshRenderer>().sharedMaterials;
                if(palette.Any(m=>!m))throw new InvalidOperationException("ROCK03B3: missing stone palette.");
                var data=JsonUtility.FromJson<Data>(Require<TextAsset>(Geometry).text);
                if(data==null||data.walls==null||data.walls.Length!=4)throw new InvalidOperationException("ROCK03B3: expected four cages.");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("ROCK03B3: art folder creation failed.");
                folder=true;
                var meshes=new Mesh[8];
                for(int i=0;i<2;i++)
                {
                    meshes[i]=Require<Mesh>(Reference(i,false));meshes[6+i]=Require<Mesh>(Reference(i,true));
                    if(!meshes[i].isReadable||!meshes[6+i].isReadable||meshes[i].subMeshCount!=3||meshes[6+i].subMeshCount!=3)
                        throw new InvalidOperationException("ROCK03B3: D2/E2 references have unexpected layout.");
                }
                for(int j=0;j<4;j++)
                {
                    string label="F"+(j/2+1)+"_"+(j%2==0?"Inner":"Outer"); string path=Art+"/"+label+".asset";
                    // Build after opening destination and save immediately.
                    AssetDatabase.CreateAsset(Build(data.walls[j],label,j>=2),path);
                    meshes[j+2]=Require<Mesh>(path);
                    if(!EditorUtility.IsPersistent(meshes[j+2]))throw new InvalidOperationException("ROCK03B3: mesh save failed "+label);
                }
                var caps=new[]{Pale(palette[0],"Pale_shadow",new Color(.72f,.73f,.70f)),
                    Pale(palette[1],"Pale_stone",new Color(.84f,.84f,.80f)),
                    Pale(palette[2],"Pale_crest",new Color(.90f,.90f,.86f))};
                var controller=session.gameObject.AddComponent<RockCanyonMonolithicReview>();controller.Configure(walls,meshes,palette,caps);
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("ROCK03B3: scene save failed.");
                saved=true;Selection.activeGameObject=session.gameObject;
                Debug.Log("ROCK03B3: F1/F2 whole-loop walls, F3 material-only caps near spawn. 0 D2 / 1 F1 / 2 F2 / 3 F3 / 4 E2. Each wall mesh is its own radar/contact geometry.");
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
