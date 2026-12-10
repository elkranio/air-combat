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
    // One sculpting operation on the accepted pocket-repaired WALL02 meshes.
    // Preserve the saved baseline, source mesh assets, transforms and gameplay.
    public static class Wall02BAuthoring
    {
        private const string Source = "Assets/_Project/Scenes/Sandboxes/Wall02SculptSandbox.unity";
        private const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall02BEdgeBevelSandbox.unity";
        private const string Parent = "Assets/_Project/Art/Environment";
        private const string SourceArt = Parent + "/Wall02Sculpt/";
        private const string Folder = "Wall02BEdgeBevel";
        private const string Art = Parent + "/" + Folder;

        [MenuItem("Air Combat/Authoring/Rocks/WALL02B - Bevel individual cliff ribs")]
        public static void Install()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL02B: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            {EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source))throw new InvalidOperationException("WALL02B: install WALL02A first.");
            if(File.Exists(Destination)||File.Exists(Destination+".meta")||Directory.Exists(Art)||AssetDatabase.IsValidFolder(Art))
                throw new InvalidOperationException("WALL02B: partial output exists; inspect before retrying.");
            bool copied=false,createdFolder=false,saved=false;Scene scene=default;string previous=initial.path;
            var temporary=new List<Mesh>();
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL02B: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("WALL02B: destination not active.");
                var roots=scene.GetRootGameObjects();
                var root=roots.Single(r=>r.name.StartsWith("WALL02 - Sculpted CL06 massif",StringComparison.Ordinal));
                // Slash is a literal part of the WALL01 group name, not a hierarchy path.
                var front=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name=="01 Front cliff / south");
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var filters=root.GetComponentsInChildren<MeshFilter>(true);
                if(!front||front.GetComponentsInChildren<MeshFilter>(true).Length!=9||filters.Length!=25||
                    root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=25||
                    filters.Any(f=>!f.sharedMesh||!f.GetComponent<MeshRenderer>()||!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(SourceArt,StringComparison.Ordinal)))
                    throw new InvalidOperationException("WALL02B: expected the 25 independent, repaired WALL02 meshes.");
                // Bake all candidate meshes in memory before writing any asset.
                int total=0,beveled=0,skipped=0,frontBeveled=0,frontChunks=0,changedChunks=0;
                for(int i=0;i<filters.Length;i++)
                {
                    var filter=filters[i];
                    var sculpt=new Wall02MeshSculpt(filter,root.transform);
                    var result=sculpt.BevelSideRidges();
                    total+=result.Candidates;beveled+=result.Beveled;skipped+=result.Skipped;
                    bool isFront=filter.transform.IsChildOf(front);
                    if(result.Beveled>0){changedChunks++;if(isFront){frontChunks++;frontBeveled+=result.Beveled;}}
                    string name=$"WALL02B_Chunk_{i+1:00}";
                    Mesh mesh=result.Beveled>0?sculpt.Build(name):Object.Instantiate(filter.sharedMesh);
                    mesh.name=name;temporary.Add(mesh);
                    Debug.Log($"WALL02B {i+1:00} {filter.transform.parent.name}/{filter.name}: candidates {result.Candidates}, beveled {result.Beveled}, skipped {result.Skipped}.");
                }
                if(frontBeveled==0)throw new InvalidOperationException("WALL02B: no actual front-facing row side ridges could be beveled; no output saved. Inspect per-chunk candidates above.");
                if(frontChunks<9||skipped>0)Debug.LogWarning($"WALL02B: partial bevel coverage: {frontChunks}/9 front chunks, {skipped} skipped candidate ridges; review in flight.");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("WALL02B: art folder creation failed.");
                createdFolder=true;
                for(int i=0;i<filters.Length;i++)
                {
                    Mesh mesh=temporary[i];AssetDatabase.CreateAsset(mesh,Art+"/"+mesh.name+".asset");
                    filters[i].sharedMesh=mesh;EditorUtility.SetDirty(filters[i]);
                    if(!EditorUtility.IsPersistent(mesh))throw new InvalidOperationException("WALL02B: mesh save failed.");
                }
                if(filters.Any(f=>!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Art+"/",StringComparison.Ordinal))||
                    root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=25)
                    throw new InvalidOperationException("WALL02B: mesh/obstacle ownership failed.");
                root.name="WALL02B - Individual faceted ribs (rotate this root)";
                flight.ConfigureReviewName("WALL02B / FACETED RIBS");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL02B: scene save failed.");
                saved=true;Selection.activeGameObject=root;
                Debug.Log($"WALL02B: {beveled}/{total} candidate side ridges beveled, {changedChunks}/25 chunks changed, {frontBeveled} bevels on {frontChunks}/9 front chunks. {skipped} skipped. WALL02 baseline and M01 unchanged.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(createdFolder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
            finally {foreach(var mesh in temporary)if(mesh&&!EditorUtility.IsPersistent(mesh))Object.DestroyImmediate(mesh);}
        }
    }
}
