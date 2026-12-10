using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Imports finished Blender geometry, validates actual FBX sections and
    // reuses the saved ROCK03A flight template. No terrain generated in Unity.
    public static class Canyon01Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/RockCanyonLoopSandbox.unity";
        private const string Destination = Root + "Scenes/Sandboxes/Canyon01SPassSandbox.unity";
        private const string Art = Root + "Art/Environment/Canyon01SPass";
        private const string Model = Art + "/CANYON01_SPass.fbx";
        private const string Materials = Art + "/FlightMaterials";
        private static readonly Dictionary<string,string> Palette = new Dictionary<string,string>
        {
            {"Stone", "#A66D46"}, {"Talus", "#B78357"}, {"Crown", "#AC7952"}, {"Sand", "#D1B589"}
        };
        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("CANYON01: missing " + path);
            return asset;
        }
        private static List<(Vector2,Vector2)> Slice(MeshFilter filter,float y)
        {
            var mesh=filter.sharedMesh; var points=mesh.vertices;
            for(int i=0;i<points.Length;i++) points[i]=filter.transform.TransformPoint(points[i]);
            var edges=new List<(Vector2,Vector2)>();
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                var tris=mesh.GetTriangles(s);
                for(int i=0;i<tris.Length;i+=3)
                {
                    Vector2 a=default,b=default; int n=0;
                    for(int j=0;j<3;j++)
                    {
                        Vector3 p=points[tris[i+j]],q=points[tris[i+(j+1)%3]];
                        if((p.y>y)==(q.y>y)) continue;
                        if(p.y>q.y){var temp=p;p=q;q=temp;}
                        var hit=Vector3.LerpUnclamped(p,q,(y-p.y)/(q.y-p.y));
                        if(n++==0)a=new Vector2(hit.x,hit.z);else b=new Vector2(hit.x,hit.z);
                    }
                    if(n==2&&(a-b).sqrMagnitude>1e-10f)edges.Add((a,b));
                }
            }
            return edges;
        }
        private static float Inner(List<(Vector2,Vector2)> edges,float z,bool left)
        {
            float best=left?float.NegativeInfinity:float.PositiveInfinity;
            foreach(var e in edges)
            {
                var a=e.Item1;var b=e.Item2;
                if((a.y>z)==(b.y>z))continue;
                float x=Mathf.LerpUnclamped(a.x,b.x,(z-a.y)/(b.y-a.y));
                best=left?Mathf.Max(best,x):Mathf.Min(best,x);
            }
            return best;
        }
        private static (float,float) Range(List<(Vector2,Vector2)> left,List<(Vector2,Vector2)> right,float z)
        {
            float a=Inner(left,z,true),b=Inner(right,z,false);
            if(float.IsInfinity(a)||float.IsInfinity(b)||float.IsNaN(a)||float.IsNaN(b)||b<=a)
                throw new InvalidOperationException($"CANYON01: imported section invalid at z={z:F1}, left={a}, right={b}.");
            return (a,b);
        }
        private static void Validate(List<(Vector2,Vector2)> left,List<(Vector2,Vector2)> right,float altitude,float minWidth)
        {
            float low=float.PositiveInfinity,high=0,clear=float.PositiveInfinity;
            for(int i=-600;i<=600;i+=2)
            {
                float z=i+.123f; var r=Range(left,right,z); float width=r.Item2-r.Item1;
                low=Mathf.Min(low,width);high=Mathf.Max(high,width);
                Vector2 c=new Vector2((r.Item1+r.Item2)*.5f,z);
                foreach(var list in new[]{left,right})foreach(var e in list)
                {
                    Vector2 d=e.Item2-e.Item1;
                    float t=Mathf.Clamp01(Vector2.Dot(c-e.Item1,d)/d.sqrMagnitude);
                    clear=Mathf.Min(clear,(c-e.Item1-d*t).magnitude);
                }
            }
            if(low<minWidth||clear<35f)throw new InvalidOperationException($"CANYON01: imported Y{altitude} too narrow {low:F1}, clearance {clear:F1}.");
            Debug.Log($"CANYON01: imported Y{altitude} widths {low:F1}–{high:F1}; minimum centre clearance {clear:F1}.");
        }
        [MenuItem("Air Combat/Authoring/Rocks/CANYON01 - S-Pass flight sandbox")]
        public static void Install()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount!=1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException($"CANYON01: requires clean saved Edit Mode. Playing={EditorApplication.isPlayingOrWillChangePlaymode}, Compiling={EditorApplication.isCompiling}, Updating={EditorApplication.isUpdating}, SceneCount={SceneManager.sceneCount}, Valid={initial.IsValid()}, Loaded={initial.isLoaded}, Dirty={initial.isDirty}, Path={initial.path}");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)) { EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single); return; }
            if(File.Exists(Destination)||File.Exists(Destination+".meta")||Directory.Exists(Materials)||AssetDatabase.IsValidFolder(Materials))
                throw new InvalidOperationException("CANYON01: partial output exists; inspect first.");
            Require<SceneAsset>(Source); Require<GameObject>(Model);
            var importer=AssetImporter.GetAtPath(Model) as ModelImporter;
            if(!importer)throw new InvalidOperationException("CANYON01: missing FBX importer.");
            if(!importer.isReadable || importer.meshCompression!=ModelImporterMeshCompression.Off)
            { importer.isReadable=true; importer.meshCompression=ModelImporterMeshCompression.Off; importer.SaveAndReimport(); }
            string previous=initial.path; Scene scene=default; bool copied=false,madeMaterials=false,saved=false;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("CANYON01: could not copy flight template.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("CANYON01: destination not active.");
                var roots=scene.GetRootGameObjects();
                var encounter=roots.Select(r=>r.GetComponent<RockCanyonLoopFlight>()).Single(r=>r);
                var session=encounter.GetComponent<FlightSession>();
                var player=roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);
                var rig=roots.Select(r=>r.GetComponent<CombatCameraRig>()).Single(r=>r);
                var hud=roots.Select(r=>r.GetComponent<CombatHud>()).Single(r=>r);
                var oldInner=roots.Single(r=>r.name=="Inner ridge");
                var oldOuter=roots.Single(r=>r.name=="Outer ridge");
                var oldGuide=roots.Single(r=>r.name=="Optional flight-plane guide (G)");
                var floor=roots.Single(r=>r.name=="Isolated Locked meadow");
                var floorRenderer=floor.GetComponent<MeshRenderer>();
                if(!session||!player||!rig||!hud||!RenderSettings.sun||!floorRenderer||!oldInner.GetComponent<RadarTerrainObstacle>()||!oldOuter.GetComponent<RadarTerrainObstacle>())
                    throw new InvalidOperationException("CANYON01: unexpected ROCK03A template.");
                var art=(GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(Model),scene);
                if(!art)throw new InvalidOperationException("CANYON01: FBX instantiation failed.");
                art.name="CANYON01 S-Pass (Blender FBX)";
                var filters=art.GetComponentsInChildren<MeshFilter>(true).OrderBy(f=>f.GetComponent<MeshRenderer>().bounds.center.x).ToArray();
                if(filters.Length!=2||filters.Any(f=>!f.sharedMesh||!f.sharedMesh.isReadable||!f.GetComponent<MeshRenderer>()||f.sharedMesh.subMeshCount!=3))
                    throw new InvalidOperationException("CANYON01: expected two readable complete banks with three material slots.");
                Bounds combined=filters[0].GetComponent<MeshRenderer>().bounds; combined.Encapsulate(filters[1].GetComponent<MeshRenderer>().bounds);
                if(combined.size.x<950||combined.size.x>1080||combined.size.y<180||combined.size.y>195||combined.size.z<1400||combined.size.z>1450)
                    throw new InvalidOperationException($"CANYON01: unexpected import scale/axes {combined.size}; expected about 1014 x 188 x 1428.");
                var l=Slice(filters[0],78.001f);var r=Slice(filters[1],78.001f);
                Validate(Slice(filters[0],.001f),Slice(filters[1],.001f),0,85f);
                Validate(l,r,78,120f);
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Art,"FlightMaterials")))throw new InvalidOperationException("CANYON01: material folder creation failed.");
                madeMaterials=true;
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                if(!shader)throw new InvalidOperationException("CANYON01: missing URP Lit.");
                var mats=new Dictionary<string,Material>();
                foreach(var pair in Palette)
                {
                    if(!ColorUtility.TryParseHtmlString(pair.Value,out Color color))throw new InvalidOperationException("CANYON01: invalid palette.");
                    var mat=new Material(shader){name=pair.Key};mat.SetColor("_BaseColor",color);mat.SetFloat("_Metallic",0f);mat.SetFloat("_Smoothness",.04f);
                    AssetDatabase.CreateAsset(mat,Materials+"/"+pair.Key+".mat");mats.Add(pair.Key,mat);
                }
                foreach(var f in filters)
                {
                    var renderer=f.GetComponent<MeshRenderer>();
                    var sourceMats=renderer.sharedMaterials;
                    // Preserve FBX material-slot ordering via names, not guessed indices.
                    // If the importer stripped names, use the common stone rather than
                    // silently assigning the wrong accent to a face.
                    var mapped=sourceMats.Select(m=>m&&mats.ContainsKey(m.name)&&m.name!="Sand"?mats[m.name]:mats["Stone"]).ToArray();
                    if(mapped.Length!=3)throw new InvalidOperationException("CANYON01: imported material slots changed.");
                    if(mapped.Distinct().Count()<3)Debug.LogWarning("CANYON01: FBX material names differ; unmapped slots use Stone.");
                    renderer.sharedMaterials=mapped;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    f.gameObject.AddComponent<RadarTerrainObstacle>();
                }
                floorRenderer.sharedMaterials=Enumerable.Repeat(mats["Sand"],floorRenderer.sharedMaterials.Length).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(floorRenderer);
                Object.DestroyImmediate(oldInner);Object.DestroyImmediate(oldOuter);Object.DestroyImmediate(oldGuide);Object.DestroyImmediate(encounter);
                session.gameObject.name="CANYON01 flight session";session.gameObject.AddComponent<Canyon01Flight>();
                // Derive approach from the actual imported section (FBX handedness
                // can flip depth); spawn outside the entrance and aim inside it.
                var entry=Range(l,r,-600.123f);var next=Range(l,r,-510.123f);
                float x=(entry.Item1+entry.Item2)*.5f, x2=(next.Item1+next.Item2)*.5f;
                Vector3 target=new Vector3(x,78,-600.123f);
                Vector3 direction=new Vector3(x2-x,0,90).normalized;
                Vector3 start=target-direction*150f;
                player.transform.SetPositionAndRotation(start,Quaternion.LookRotation(direction,Vector3.up));
                rig.transform.position=start+Vector3.up*244f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                session.Configure(player,rig,2000f);session.ConfigureHud(hud,Array.Empty<RadarAirContact>(),false);
                EditorUtility.SetDirty(session);
                if(scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count()!=2)
                    throw new InvalidOperationException("CANYON01: expected exactly two obstacle bodies in copied scene.");
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("CANYON01: scene save failed.");
                saved=true;Selection.activeGameObject=art;
                Debug.Log("CANYON01: Play to fly from the open entrance at Y78. Two real radar obstacles; sand, no weapons or route guide. R retry.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(madeMaterials)AssetDatabase.DeleteAsset(Materials);
                }
                throw;
            }
        }
    }
}
