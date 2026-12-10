using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Narrow shading correction only: keep the closed 06G exterior and its section.
    public static class Wall06RampEdgeAuthoring
    {
        const string Source = "Assets/_Project/Scenes/Sandboxes/Wall06GFinalLocalSandbox.unity";
        const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall06HRampEdgeSandbox.unity";
        const string Parent = "Assets/_Project/Art/Environment";
        const string Folder = "Wall06HRampEdge";
        const float FlightY = 78f;

        [MenuItem("Air Combat/Authoring/Rocks/WALL06H - Ramp edge shading")]
        public static void Install()
        {
            var initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL06H: requires one clean saved Edit Mode scene.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            { EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single); return; }
            string art = Parent + "/" + Folder;
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source) || File.Exists(Destination) || File.Exists(Destination + ".meta") ||
                Directory.Exists(art) || AssetDatabase.IsValidFolder(art))
                throw new InvalidOperationException("WALL06H: missing 06G or partial output; inspect before retrying.");
            bool copied = false, folder = false, saved = false;
            string previous = initial.path; Scene scene = default; Mesh mesh = null;
            try
            {
                if (!AssetDatabase.CopyAsset(Source, Destination)) throw new InvalidOperationException("WALL06H: scene copy failed.");
                copied = true; scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var root = roots.Single(r => r.name == "WALL06G - Final local mesa");
                var rocks = roots.SelectMany(r => r.GetComponentsInChildren<RadarTerrainObstacle>(true)).ToArray();
                var filters = rocks.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                if (rocks.Length != 25 || filters.Length != 25 || filters.Distinct().Count() != 25 ||
                    rocks.Any(r => !r.isActiveAndEnabled || !r.transform.IsChildOf(root.transform)) ||
                    filters.Any(f => !f.sharedMesh || !f.sharedMesh.isReadable || !EditorUtility.IsPersistent(f.sharedMesh)))
                    throw new InvalidOperationException("WALL06H: unexpected 06G geometry ownership.");
                var target = filters.Single(f => f.sharedMesh.name == "WALL06E_Front_04_05_06_CleanShoulder");
                var original = target.sharedMesh;
                if (original.vertexCount != 2118 || original.subMeshCount != 4 || original.triangles.Length != 2118)
                    throw new InvalidOperationException("WALL06H: unexpected 06E mesh topology.");
                var vertices = original.vertices; var normals = original.normals;
                if (normals.Length != vertices.Length) throw new InvalidOperationException("WALL06H: missing source normals.");
                // The 06E installer emits three consecutive unique vertices per
                // source face before grouping index buffers into material slots.
                // Check the actual corners and normals, not just the face number.
                var toRoot = root.transform.worldToLocalMatrix * target.transform.localToWorldMatrix;
                for (int j = 0; j < 16; j++) if (Mathf.Abs(toRoot[j] - Matrix4x4.identity[j]) > .002f)
                    throw new InvalidOperationException("WALL06H: unexpected source transform.");
                void Check(int face, Vector3 a, Vector3 b, Vector3 c, Vector3 expected)
                {
                    var points = new[] {a,b,c};
                    for (int j = 0; j < 3; j++)
                        if ((vertices[face*3+j] - points[j]).sqrMagnitude > .0001f ||
                            Vector3.Dot(normals[face*3+j], expected.normalized) < .999f)
                            throw new InvalidOperationException("WALL06H: source face mismatch " + face);
                }
                Check(439, new Vector3(-46.25275040f, 115.60158539f, -118.18734741f), new Vector3(-32.50000000f, 106.25530243f, -128.05688477f), new Vector3(-32.50000000f, 106.13324738f, -128.08312988f), new Vector3(-0.48776508f, 0.18351838f, -0.85346718f));
                Check(440, new Vector3(-46.25275040f, 115.60158539f, -118.18734741f), new Vector3(-32.50000000f, 106.13324738f, -128.08312988f), new Vector3(-46.44364548f, 114.10562897f, -118.39978790f), new Vector3(-0.48780756f, 0.18344728f, -0.85345819f));
                Check(441, new Vector3(-32.50000000f, 106.25530243f, -128.05688477f), new Vector3(-31.36816406f, 106.30926514f, -128.86914062f), new Vector3(-32.50000000f, 106.13324738f, -128.08312988f), new Vector3(-0.57980486f, 0.17127936f, -0.79654862f));
                Check(442, new Vector3(-32.50000000f, 102.20277405f, -129.98753357f), new Vector3(-46.44364548f, 114.10562897f, -118.39978790f), new Vector3(-32.50000000f, 106.13324738f, -128.08312988f), new Vector3(-0.35166537f, 0.40818467f, -0.84244688f));
                Check(443, new Vector3(-32.18652344f, 102.16316223f, -130.24804688f), new Vector3(-32.50000000f, 102.20277405f, -129.98753357f), new Vector3(-32.50000000f, 106.13324738f, -128.08312988f), new Vector3(-0.56947425f, 0.35842570f, -0.73975002f));
                // Two narrow split facets along the roof edge differ by ~15 degrees
                // from the broad facet below them. The third is the tiny end facet.
                // Match only the adjacent shoulder shading, not the roof or wall.
                Vector3 broad = normals[442*3].normalized, end = normals[443*3].normalized;
                foreach (int i in new[] {439,440,441})
                    for (int j = 0; j < 3; j++) normals[i*3+j] = i == 441 ? end : broad;
                mesh = Object.Instantiate(original); mesh.name = "WALL06H_Front_04_05_06_RampEdge";
                mesh.normals = normals;
                if (!mesh.vertices.SequenceEqual(vertices) || mesh.subMeshCount != original.subMeshCount ||
                    Enumerable.Range(0,original.subMeshCount).Any(s => !mesh.GetIndices(s).SequenceEqual(original.GetIndices(s))))
                    throw new InvalidOperationException("WALL06H: geometry changed during normals pass.");
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder))) throw new InvalidOperationException("WALL06H: art folder creation failed.");
                folder = true; AssetDatabase.CreateAsset(mesh, art + "/" + mesh.name + ".asset");
                if (!EditorUtility.IsPersistent(mesh)) throw new InvalidOperationException("WALL06H: mesh asset save failed.");
                target.sharedMesh = mesh; EditorUtility.SetDirty(target); AssetDatabase.SaveAssets();
                // The dependency hash changes even though positions and indices
                // do not, so refresh the derived scene's radar snapshot explicitly.
                bool Valid(Vector2[] e,Vector2[] f) => e != null && f != null && e.Length > 0 && e.Length%2 == 0 && f.Length > 0 && f.Length%3 == 0 &&
                    !e.Concat(f).Any(p => float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.x) || float.IsInfinity(p.y));
                bool exact = TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count) && count == rocks.Length && Valid(edges,fill);
                if (!exact) WallRadarGridBake.Bake(filters,FlightY,out edges,out fill);
                if (!Valid(edges,fill)) throw new InvalidOperationException("WALL06H: invalid radar output.");
                var snapshot = root.GetComponent<WallRadarSnapshot>();
                if (!snapshot) throw new InvalidOperationException("WALL06H: missing source snapshot.");
                snapshot.Configure(FlightY,edges,fill,rocks,filters,!exact); snapshot.enabled = true; EditorUtility.SetDirty(snapshot);
                var flight = roots.Select(r => r.GetComponent<Wall01Flight>()).Single(r => r);
                root.name = "WALL06H - Ramp edge shading";
                flight.ConfigureReviewName("WALL06H / RAMP EDGE SHADING 04-06"); EditorUtility.SetDirty(flight);
                if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("WALL06H: scene save failed.");
                saved = true; Selection.activeGameObject = target.gameObject;
                Debug.Log("WALL06H: corrected three ramp shoulder face normals; all vertices, indices, materials, lights and 25 obstacle bodies retained. Visual check required.");
            }
            catch
            {
                if (!saved)
                {
                    if (scene.IsValid() && scene.isLoaded && SceneManager.GetActiveScene() == scene) EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if (copied) AssetDatabase.DeleteAsset(Destination);
                    if (folder) AssetDatabase.DeleteAsset(art);
                }
                throw;
            }
            finally { if (mesh && !EditorUtility.IsPersistent(mesh)) Object.DestroyImmediate(mesh); }
        }
    }
}
