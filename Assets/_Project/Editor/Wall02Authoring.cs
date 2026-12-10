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
    public static class Wall02Authoring
    {
        private const string Source = "Assets/_Project/Scenes/Sandboxes/Wall01ChunkMassifSandbox.unity";
        private const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall02SculptSandbox.unity";
        private const string Parent = "Assets/_Project/Art/Environment";
        private const string Folder = "Wall02Sculpt";
        private const string Art = Parent + "/" + Folder;
        private static void Guard(Scene scene)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount!=1 || !scene.IsValid() || !scene.isLoaded || scene.isDirty || string.IsNullOrEmpty(scene.path))
                throw new InvalidOperationException($"WALL02: clean saved Edit Mode required. Playing={EditorApplication.isPlayingOrWillChangePlaymode}, Compiling={EditorApplication.isCompiling}, Updating={EditorApplication.isUpdating}, SceneCount={SceneManager.sceneCount}, Dirty={scene.isDirty}, Path={scene.path}");
        }
        // A rotated, irregular CL06 assembly does not touch the corners of
        // its AABB. Anchor the bevel to the actual live support in each
        // direction, and never permit a plane to remove an entire chunk.
        private static void SculptPlane(Wall02MeshSculpt[] edits,Vector3 normal,float desiredInset)
        {
            var ranges=edits.Select(e=>e.Projection(normal)).ToArray();
            float support=ranges.Max(r=>r.Max);
            // Every solid must retain positive thickness on the inside.
            float lower=ranges.Max(r=>r.Min)+2f;
            float available=support-lower;
            if(available<2f)throw new InvalidOperationException($"WALL02A: no safe inset for normal {normal}; support {support:F2}, lower bound {lower:F2}.");
            string lastFailure="no plane clear of existing vertices";
            // Retry slightly shallower cuts if a cap intersects an awkward
            // local feature. Never keep a partially applied assembly cut.
            foreach(float fraction in new[]{1f,.75f,.5f,.3f})
            {
                float inset=Mathf.Min(desiredInset*fraction,available*.85f);
                float target=support-inset;
                foreach(float offset in new[]{0f,.13f,-.13f,.31f,-.31f,.57f,-.57f})
                {
                    float distance=target+offset;
                    if(distance<=lower||support-distance<1f)continue;
                    var affected=edits.Where((e,i)=>ranges[i].Max>distance+.002f).ToArray();
                    if(affected.Length==0||affected.Any(e=>e.PlaneClearance(normal,distance)<.025f))continue;
                    var undo=affected.Select(e=>e.CutRollback()).ToArray();
                    try
                    {
                        int before=affected.Sum(e=>e.CutCount);
                        foreach(var e in affected)e.Cut(normal,distance);
                        if(affected.Sum(e=>e.CutCount)<=before)throw new InvalidOperationException("no triangles clipped");
                        Debug.Log($"WALL02A: normal {normal}, actual support {support:F2}, cut {distance:F2}, inset {support-distance:F2}, chunks {affected.Length}.");
                        return;
                    }
                    catch(InvalidOperationException ex)
                    {
                        foreach(var rollback in undo)rollback();
                        lastFailure=ex.Message;
                    }
                }
            }
            throw new InvalidOperationException($"WALL02A: could not safely sculpt normal {normal}: {lastFailure}. No output saved.");
        }
        [MenuItem("Air Combat/Authoring/Rocks/WALL02 - Sculpt outside corners")]
        public static void Install()
        {
            Scene initial=SceneManager.GetActiveScene();Guard(initial);
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)) { EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single); return; }
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source))throw new InvalidOperationException("WALL02: install/save WALL01 first.");
            if(File.Exists(Destination)||File.Exists(Destination+".meta")||AssetDatabase.IsValidFolder(Art)||Directory.Exists(Art))
                throw new InvalidOperationException("WALL02: partial output exists; inspect before retry.");
            bool copied=false,createdFolder=false,saved=false;Scene scene=default;string previous=initial.path;
            var temporary=new List<Mesh>();
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL02: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("WALL02: destination not active.");
                var root=scene.GetRootGameObjects().Single(r=>r.name.StartsWith("WALL01 - CL06 rectangular massif",StringComparison.Ordinal));
                var chunks=root.GetComponentsInChildren<RadarTerrainObstacle>(true);
                if(chunks.Length!=25||root.GetComponentsInChildren<MeshFilter>(true).Length!=25)
                    throw new InvalidOperationException("WALL02: expected 25 WALL01 pieces; review source layout first.");
                // Unpack only this scene's copied instances. Never edit a shared
                // prefab, FBX, material, or the saved WALL01 assembly.
                foreach(var chunk in chunks)
                {
                    var outer=PrefabUtility.GetOutermostPrefabInstanceRoot(chunk.gameObject);
                    if(outer)PrefabUtility.UnpackPrefabInstance(outer,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                }
                var filters=root.GetComponentsInChildren<MeshFilter>(true);
                if(filters.Any(f=>!f.sharedMesh||!f.GetComponent<MeshRenderer>()||!EditorUtility.IsPersistent(f.sharedMesh)))
                    throw new InvalidOperationException("WALL02: invalid source mesh binding.");
                var edits=filters.Select(f=>new Wall02MeshSculpt(f,root.transform)).ToArray();
                foreach(var e in edits)e.RemoveTriangularPockets();
                Bounds box=edits[0].Bounds;foreach(var e in edits)box.Encapsulate(e.Bounds);
                if(box.size.x<=box.size.z||box.max.y<=78f)throw new InvalidOperationException("WALL02: unexpected source bounds "+box.size);
                // Two planar cuts per outside corner, based on the real
                // support of the assembled meshes, not the empty AABB corners.
                // Keep the first pass shallow; no upper edge or plateau pass.
                float inset=Mathf.Min(16f,box.size.z*.065f);
                int affectedCorners=0;
                foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
                {
                    foreach(float angle in new[]{30f,60f})
                    {
                        float a=angle*Mathf.Deg2Rad;
                        var n=new Vector3(sx*Mathf.Cos(a),0,sz*Mathf.Sin(a));
                        SculptPlane(edits,n,inset);
                    }
                    affectedCorners++;
                }
                int pockets=edits.Sum(e=>e.PocketCount),cuts=edits.Sum(e=>e.CutCount);
                if(pockets==0)Debug.LogWarning("WALL02: no isolated three-triangle inward fans matched; marked recesses may have a different topology.");
                // Stage every mesh before any AssetDatabase writes. Unchanged
                // pieces retain all original vertex streams via Instantiate.
                for(int i=0;i<filters.Length;i++)
                {
                    var e=edits[i];e.Validate(filters[i].name);
                    string name=$"WALL02_Chunk_{i+1:00}";
                    Mesh mesh=e.PocketCount+e.CutCount==0?Object.Instantiate(filters[i].sharedMesh):e.Build(name);
                    mesh.name=name;temporary.Add(mesh);
                    Debug.Log($"WALL02 {i+1:00} {filters[i].transform.parent.name}/{filters[i].name}: pockets={e.PocketCount}, cuts={e.CutCount}");
                }
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("WALL02: art folder creation failed.");
                createdFolder=true;
                for(int i=0;i<filters.Length;i++)
                {
                    Mesh mesh=temporary[i];AssetDatabase.CreateAsset(mesh,Art+"/"+mesh.name+".asset");
                    filters[i].sharedMesh=mesh;EditorUtility.SetDirty(filters[i]);
                    if(!EditorUtility.IsPersistent(mesh))throw new InvalidOperationException("WALL02: mesh save failed.");
                }
                if(root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=25||filters.Any(f=>!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Art+"/",StringComparison.Ordinal)))
                    throw new InvalidOperationException("WALL02: copied mesh/obstacle ownership failed.");
                root.name="WALL02 - Sculpted CL06 massif (rotate this root)";
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL02: scene save failed.");
                saved=true;Selection.activeGameObject=root;
                Debug.Log($"WALL02: 25 independent meshes; {pockets} triangular pockets filled; {cuts} chunk/plane cuts, {affectedCorners}/4 corners changed, target inset {inset:F1}. WALL01 and M01 unchanged.");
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
            finally { foreach(var m in temporary)if(m&&!EditorUtility.IsPersistent(m))Object.DestroyImmediate(m); }
        }
    }
}
