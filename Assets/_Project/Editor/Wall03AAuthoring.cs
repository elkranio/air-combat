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
    // Top shoulder pass on the accepted WALL02B side-beveled meshes.
    // Preserve the saved baseline, source mesh assets, transforms and gameplay.
    public static class Wall03AAuthoring
    {
        private const string Source = "Assets/_Project/Scenes/Sandboxes/Wall02BEdgeBevelSandbox.unity";
        private const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall03AFineLipSandbox.unity";
        private const string Parent = "Assets/_Project/Art/Environment";
        private const string SourceArt = Parent + "/Wall02BEdgeBevel/";
        private const string Folder = "Wall03AFineLip";
        private const string Art = Parent + "/" + Folder;

        [MenuItem("Air Combat/Authoring/Rocks/WALL03A - Fine top lip pass (20%)")]
        public static void Install()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL03A: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            {EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source))throw new InvalidOperationException("WALL03A: install WALL02B first.");
            if(File.Exists(Destination)||File.Exists(Destination+".meta")||Directory.Exists(Art)||AssetDatabase.IsValidFolder(Art))
                throw new InvalidOperationException("WALL03A: partial output exists; inspect before retrying.");
            bool copied=false,createdFolder=false,saved=false;Scene scene=default;string previous=initial.path;
            var temporary=new List<Mesh>();
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL03A: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("WALL03A: destination not active.");
                var roots=scene.GetRootGameObjects();
                var root=roots.Single(r=>r.name.StartsWith("WALL02B - Individual faceted ribs",StringComparison.Ordinal));
                // Slash is a literal part of the WALL01 group name, not a hierarchy path.
                var front=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name=="01 Front cliff / south");
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var filters=root.GetComponentsInChildren<MeshFilter>(true);
                if(!front||front.GetComponentsInChildren<MeshFilter>(true).Length!=9||filters.Length!=25||
                    root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=25||
                    filters.Any(f=>!f.sharedMesh||!f.GetComponent<MeshRenderer>()||!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(SourceArt,StringComparison.Ordinal)))
                    throw new InvalidOperationException("WALL03A: expected the 25 independent WALL02B meshes.");
                // Bake all candidate meshes in memory before writing any asset.
                int total=0,beveled=0,skipped=0,frontChunks=0;
                var changedFilters=new List<MeshFilter>();
                for(int i=0;i<filters.Length;i++)
                {
                    var filter=filters[i];
                    if(!filter.transform.IsChildOf(front))continue;
                    var sculpt=new Wall02MeshSculpt(filter,root.transform);
                    var result=sculpt.BevelTopLip(i+1,.2f);
                    total+=result.Candidates;beveled+=result.Beveled;skipped+=result.Skipped;
                    Debug.Log($"WALL03A {i+1:00} {filter.name}: candidates {result.Candidates}, beveled {result.Beveled}, skipped {result.Skipped}.");
                    if(result.Beveled==0)continue;
                    string name=$"WALL03A_Front_{i+1:00}";
                    temporary.Add(sculpt.Build(name));changedFilters.Add(filter);frontChunks++;
                }
                if(beveled==0)throw new InvalidOperationException("WALL03A: no actual front upper breaks could be beveled. No output saved; inspect candidate logs.");
                if(frontChunks<9||skipped>0)Debug.LogWarning($"WALL03A: partial lip coverage: {frontChunks}/9 front chunks, {skipped} skipped candidate ridges; review in flight.");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("WALL03A: art folder creation failed.");
                createdFolder=true;
                for(int i=0;i<changedFilters.Count;i++)
                {
                    Mesh mesh=temporary[i];AssetDatabase.CreateAsset(mesh,Art+"/"+mesh.name+".asset");
                    changedFilters[i].sharedMesh=mesh;EditorUtility.SetDirty(changedFilters[i]);
                    if(!EditorUtility.IsPersistent(mesh))throw new InvalidOperationException("WALL03A: mesh save failed.");
                }
                if(changedFilters.Any(f=>!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Art+"/",StringComparison.Ordinal))||
                    filters.Except(changedFilters).Any(f=>!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(SourceArt,StringComparison.Ordinal))||
                    root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=25)
                    throw new InvalidOperationException("WALL03A: mesh/obstacle ownership failed.");
                root.name="WALL03A - Fine top lip (rotate this root)";
                flight.ConfigureReviewName("WALL03A / FINE LIP 20%");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL03A: scene save failed.");
                saved=true;Selection.activeGameObject=root;
                Debug.Log($"WALL03A: {beveled}/{total} candidate upper breaks beveled on {frontChunks}/9 front chunks; {skipped} skipped. Other 16 chunks and WALL02B baseline unchanged.");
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
