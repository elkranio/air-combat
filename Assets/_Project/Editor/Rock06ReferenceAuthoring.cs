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
    // Art-only scene. All shape data comes from the imported Blender FBX.
    public static class Rock06ReferenceAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/Rock05ReferenceSandbox.unity";
        private const string Destination = Root + "Scenes/Sandboxes/Rock06ReferenceSandbox.unity";
        private const string OldModel = Root + "Art/Environment/Rock05Reference/ROCK05_Reference.fbx";
        private const string Art = Root + "Art/Environment/Rock06Reference";
        private const string Model = Art + "/ROCK06_Reference.fbx";
        private const string Materials = Art + "/FlightMaterials";
        private static readonly Dictionary<string,string> Palette = new Dictionary<string,string>
        {
            {"Stone", "#819398"}, {"Talus", "#8C9B94"}, {"Crown", "#8D9FA3"}
        };
        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("ROCK06: missing " + path);
            return asset;
        }

        [MenuItem("Air Combat/Authoring/Rocks/ROCK06 - Stepped massif fly-around")]
        public static void Install()
        {
            Scene initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException($"ROCK06: requires clean saved Edit Mode. Playing={EditorApplication.isPlayingOrWillChangePlaymode}, Compiling={EditorApplication.isCompiling}, Updating={EditorApplication.isUpdating}, SceneCount={SceneManager.sceneCount}, Valid={initial.IsValid()}, Loaded={initial.isLoaded}, Dirty={initial.isDirty}, Path={initial.path}");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            { EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single); return; }
            if (File.Exists(Destination) || File.Exists(Destination + ".meta") || Directory.Exists(Materials) || AssetDatabase.IsValidFolder(Materials))
                throw new InvalidOperationException("ROCK06: partial output exists; inspect first.");
            Require<SceneAsset>(Source); Require<GameObject>(Model); Require<GameObject>(OldModel);
            string previous = initial.path;
            Scene scene = default;
            bool copied = false, madeMaterials = false, saved = false;
            try
            {
                if (!AssetDatabase.CopyAsset(Source, Destination)) throw new InvalidOperationException("ROCK06: scene copy failed.");
                copied = true; scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                if (!scene.IsValid() || !scene.isLoaded || SceneManager.GetActiveScene() != scene || SceneManager.sceneCount != 1)
                    throw new InvalidOperationException("ROCK06: destination not active.");
                var roots = scene.GetRootGameObjects();
                var session = roots.Select(r=>r.GetComponent<FlightSession>()).Single(r=>r);
                var player = roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);
                var rig = roots.Select(r=>r.GetComponent<CombatCameraRig>()).Single(r=>r);
                var hud = roots.Select(r=>r.GetComponent<CombatHud>()).Single(r=>r);
                var original = roots.Single(r=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r)==OldModel);
                if (!session.GetComponent<Rock05ReferenceFlight>() || !RenderSettings.sun || roots.Any(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=0))
                    throw new InvalidOperationException("ROCK06: unexpected source scene.");
                var model = Require<GameObject>(Model);
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                if (!art) throw new InvalidOperationException("ROCK06: import failed.");
                art.name = "ROCK06 stepped massif (Blender FBX)";
                art.transform.SetPositionAndRotation(Vector3.zero, model.transform.rotation);
                art.transform.localScale = model.transform.localScale;
                var parts = new Dictionary<string,MeshRenderer>();
                foreach (var renderer in art.GetComponentsInChildren<MeshRenderer>(true))
                {
                    const string prefix = "ROCK06_";
                    string name = renderer.gameObject.name;
                    if (!name.StartsWith(prefix,StringComparison.Ordinal)) throw new InvalidOperationException("ROCK06: unexpected part " + name);
                    string key = name.Substring(prefix.Length); var filter = renderer.GetComponent<MeshFilter>();
                    if (!Palette.ContainsKey(key) || parts.ContainsKey(key) || !filter || !filter.sharedMesh || filter.sharedMesh.subMeshCount != 1)
                        throw new InvalidOperationException("ROCK06: invalid part " + name);
                    parts.Add(key, renderer);
                }
                if (parts.Count != Palette.Count) throw new InvalidOperationException("ROCK06: missing FBX material partitions.");
                Bounds combined = parts.Values.First().bounds;
                foreach (var renderer in parts.Values) combined.Encapsulate(renderer.bounds);
                if (combined.size.x < 1040 || combined.size.x > 1100 || combined.size.y < 270 || combined.size.y > 290 || combined.size.z < 580 || combined.size.z > 630)
                    throw new InvalidOperationException("ROCK06: unexpected full-scale FBX bounds " + combined.size + "; expected about 1070 x 281 x 606.");
                // The broad crown sits behind the foreground buttresses.
                if (parts["Crown"].bounds.center.z < 0)
                    art.transform.rotation = Quaternion.Euler(0,180,0) * art.transform.rotation;
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Art,"FlightMaterials"))) throw new InvalidOperationException("ROCK06: material folder creation failed.");
                madeMaterials = true;
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("ROCK06: missing URP Lit.");
                foreach (var pair in Palette)
                {
                    if (!ColorUtility.TryParseHtmlString(pair.Value,out Color color)) throw new InvalidOperationException("ROCK06: invalid palette.");
                    var mat = new Material(shader) {name="ROCK06 "+pair.Key};
                    mat.SetColor("_BaseColor",color);mat.SetFloat("_Metallic",0f);mat.SetFloat("_Smoothness",.05f);
                    AssetDatabase.CreateAsset(mat,Materials+"/"+pair.Key+".mat");
                    parts[pair.Key].sharedMaterial=mat;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(parts[pair.Key]);
                }
                // Old meadow, lights and flight rig are kept. Delete only the old
                // model instance from the copied scene, never the source assets.
                Object.DestroyImmediate(original);
                session.gameObject.name = "ROCK06 free flight";
                var review=session.gameObject.AddComponent<Rock06Review>();
                review.Configure(art.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(art);
                PrefabUtility.RecordPrefabInstancePropertyModifications(art.transform);
                var start = new Vector3(-275,78,-185);
                player.transform.SetPositionAndRotation(start, Quaternion.LookRotation(Vector3.right,Vector3.up));
                rig.transform.position=start+Vector3.up*244f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                session.Configure(player,rig,2000f);
                session.ConfigureHud(hud,Array.Empty<RadarAirContact>(),false);
                EditorUtility.SetDirty(session);EditorUtility.SetDirty(review);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("ROCK06: scene save failed.");
                saved=true;Selection.activeGameObject=art;
                Debug.Log($"ROCK06: imported {parts.Count} mesh partitions, full-scale bounds {combined.size}. Play: 1/2/3 scale, Q/E rotate, R retry; no collisions.");
            }
            catch
            {
                if (!saved)
                {
                    if (scene.IsValid() && scene.isLoaded && SceneManager.GetActiveScene()==scene) EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if (copied) AssetDatabase.DeleteAsset(Destination);
                    if (madeMaterials) AssetDatabase.DeleteAsset(Materials);
                }
                throw;
            }
        }
    }
}
