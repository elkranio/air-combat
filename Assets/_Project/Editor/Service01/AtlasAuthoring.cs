using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // SERVICE01: a visual asset and isolated scale/door trial. No M05 changes.
    public static class AtlasAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Editor/Service01/AT01Geometry.json";
        private const string Art = Root + "Art/Aircraft/AT01_Atlas";
        private const string Prefab = Root + "Prefabs/Aircraft/AT01_Atlas.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/AtlasSandbox.unity";

        [Serializable] private sealed class Paint { public string name; public int[] rgb; }
        [Serializable] private sealed class Slot { public string material; public int[] triangles; }
        [Serializable] private sealed class Assembly
        {
            public string name; public Vector3 pivot; public Vector3[] vertices; public Slot[] slots;
        }
        [Serializable] private sealed class Socket { public string name; public Vector3 position; }
        [Serializable] private sealed class Model
        {
            public Paint[] palette; public Assembly[] assemblies; public Socket[] sockets;
        }

        [MenuItem("Air Combat/Sandbox/Flight/Atlas (SERVICE01)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var atlas = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!atlas) atlas = Bake();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("SERVICE01: existing scene is not imported; refusing to overwrite.");

            var lynx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var camera = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
            var light = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/UI/CombatHUD.prefab");
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            if (!lynx || !lynx.GetComponent<JetAssembly>() || !lynx.GetComponent<FlightController>() ||
                !lynx.GetComponent<Afterburner>() || !lynx.GetComponent<PlayerWeaponTrigger>() ||
                !camera || !camera.GetComponent<CombatCameraRig>() || !camera.GetComponent<ArcadeCameraFollow>() ||
                !light || !hud || !hud.GetComponent<CombatHud>() || !groundMat)
                throw new InvalidOperationException("SERVICE01: missing shared flight prefab or ground material.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Atlas / practice field";
            ground.transform.localScale = new Vector3(400f, 1f, 400f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;
            var player = (GameObject)PrefabUtility.InstantiatePrefab(lynx, scene);
            player.transform.SetPositionAndRotation(new Vector3(0, 78, -55), Quaternion.identity);
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            trigger.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(camera, scene);
            rig.transform.position = player.transform.position + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            PrefabUtility.InstantiatePrefab(light, scene);
            var display = (GameObject)PrefabUtility.InstantiatePrefab(hud, scene);
            var session = new GameObject("Atlas / flight session").AddComponent<FlightSession>();
            session.Configure(player.GetComponent<JetAssembly>(), rig.GetComponent<CombatCameraRig>(), 2000f);
            session.ConfigureHud(display.GetComponent<CombatHud>(), Array.Empty<RadarAirContact>(), showWeapons: false);
            var service = (GameObject)PrefabUtility.InstantiatePrefab(atlas, scene);
            service.transform.SetPositionAndRotation(new Vector3(0, 92, 0), Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(service.transform);
            var controls = new GameObject("Atlas / preview controls").AddComponent<AtlasPreview>();
            controls.Configure(service.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("SERVICE01: sandbox save failed.");
            Selection.activeGameObject = service;
            Debug.Log("SERVICE01: Atlas sandbox created. Play: fly around; F6 rear doors, F7 belly doors, R retry. Static visual only.", service);
        }

        [MenuItem("Air Combat/Authoring/Legacy/Sandbox/Atlas Docking (SERVICE02)")]
        public static void BindDocking()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("SERVICE02: create the SERVICE01 sandbox first.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var sessions = new List<FlightSession>();
            var previews = new List<AtlasPreview>();
            foreach (var root in roots)
            {
                sessions.AddRange(root.GetComponentsInChildren<FlightSession>(true));
                previews.AddRange(root.GetComponentsInChildren<AtlasPreview>(true));
            }
            if (sessions.Count != 1 || previews.Count != 1)
                throw new InvalidOperationException("SERVICE02: expected one shared session and one visual preview.");
            var session = sessions[0];
            var existing = session.GetComponent<AtlasDocking>();
            if (existing)
            {
                Selection.activeGameObject = session.gameObject;
                Debug.Log("SERVICE02: already bound; preserved authored scene and tuning.", existing);
                return;
            }
            var data = new SerializedObject(session);
            var player = data.FindProperty("player").objectReferenceValue as JetAssembly;
            var rig = data.FindProperty("cameraRig").objectReferenceValue as CombatCameraRig;
            GameObject service = null;
            foreach (var root in roots)
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == Prefab)
                {
                    if (service) throw new InvalidOperationException("SERVICE02: more than one Atlas.");
                    service = root;
                }
            if (!player || !rig || !service || session.GetComponent<IFlightSessionEncounter>() != null)
                throw new InvalidOperationException("SERVICE02: missing shared scene references or existing encounter.");
            var mouth = service.transform.Find("RearMouth");
            if (!mouth || !service.transform.Find("Berth") || !service.transform.Find("DropExit"))
                throw new InvalidOperationException("SERVICE02: missing Atlas sockets.");
            // Start aligned just outside the corridor for immediate repeatable
            // testing. Preserve flight altitude and original camera clearance.
            Vector3 spawn = mouth.position - service.transform.forward * 122f;
            spawn.y = player.transform.position.y;
            Vector3 offset = spawn - player.transform.position;
            Undo.RecordObject(player.transform, "SERVICE02 approach spawn");
            Undo.RecordObject(rig.transform, "SERVICE02 camera spawn");
            Undo.RecordObject(previews[0], "SERVICE02 suspend visual controls");
            player.transform.SetPositionAndRotation(spawn, service.transform.rotation);
            rig.transform.position += offset;
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            previews[0].enabled = false;
            var docking = Undo.AddComponent<AtlasDocking>(session.gameObject);
            docking.Configure(service.transform);
            EditorUtility.SetDirty(docking);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("SERVICE02: sandbox save failed.");
            Selection.activeGameObject = session.gameObject;
            Debug.Log("SERVICE02: docking bound in place. Play; fly along the guide, R retry. Inspect AtlasDocking for tuning.", docking);
        }

        [MenuItem("Air Combat/Authoring/Atlas/Rebuild Atlas model (SERVICE01)")]
        private static void RebuildFromMenu()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) Bake();
        }

        private static GameObject Bake()
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Source);
            var data = source ? JsonUtility.FromJson<Model>(source.text) : null;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (data == null || data.assemblies == null || data.assemblies.Length == 0 ||
                data.palette == null || data.sockets == null || !shader)
                throw new InvalidOperationException("SERVICE01: invalid geometry source or missing URP Lit.");
            EnsureFolder(Art);
            var materials = new Dictionary<string, Material>();
            foreach (var paint in data.palette)
            {
                string path = Art + "/" + paint.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                mat.name = "AT01_" + paint.name;
                mat.shader = shader;
                Color color = new Color32((byte)paint.rgb[0], (byte)paint.rgb[1], (byte)paint.rgb[2], 255);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", paint.name == "Glass" ? .4f : .14f);
                mat.SetFloat("_Metallic", 0f);
                if (paint.name == "Light")
                {
                    mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", color * .7f);
                }
                else mat.DisableKeyword("_EMISSION");
                EditorUtility.SetDirty(mat);
                materials.Add(paint.name, mat);
            }
            var root = new GameObject("AT01_Atlas");
            try
            {
                foreach (var a in data.assemblies)
                {
                    // Split face vertices for flat shading, with material slots and hinge origins intact.
                    var vertices = new List<Vector3>();
                    var triangles = new int[a.slots.Length][];
                    var palette = new Material[a.slots.Length];
                    for (int i = 0; i < a.slots.Length; i++)
                    {
                        var slot = a.slots[i];
                        palette[i] = materials[slot.material];
                        triangles[i] = new int[slot.triangles.Length];
                        for (int k = 0; k < slot.triangles.Length; k++)
                        {
                            triangles[i][k] = vertices.Count;
                            vertices.Add(a.vertices[slot.triangles[k]]);
                        }
                    }
                    string path = Art + "/" + a.name + ".asset";
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
                    mesh.Clear(); mesh.name = "AT01_" + a.name;
                    mesh.SetVertices(vertices);
                    mesh.subMeshCount = triangles.Length;
                    for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, false);
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    var child = new GameObject(a.name, typeof(MeshFilter), typeof(MeshRenderer));
                    child.transform.SetParent(root.transform, false);
                    child.transform.localPosition = a.pivot;
                    child.GetComponent<MeshFilter>().sharedMesh = mesh;
                    child.GetComponent<MeshRenderer>().sharedMaterials = palette;
                }
                foreach (var socket in data.sockets)
                {
                    var child = new GameObject(socket.name);
                    child.transform.SetParent(root.transform, false);
                    child.transform.localPosition = socket.position;
                }
                var result = PrefabUtility.SaveAsPrefabAsset(root, Prefab);
                if (!result) throw new InvalidOperationException("SERVICE01: Atlas prefab save failed.");
                AssetDatabase.SaveAssets();
                Debug.Log("SERVICE01: baked reusable AT01 Atlas with independent rear/belly doors and four docking sockets.", result);
                return result;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
