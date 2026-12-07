using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // AS02: a one-time, scene-local blockout. Never rebuild a saved M05 or
    // write to the source scene, its prefabs, or the shared material assets.
    public static class Mission05AirshowAuthoring
    {
        private const string SourceScene = "Assets/_Project/Scenes/Sandboxes/AirshowSandbox.unity";
        private const string Destination = "Assets/_Project/Scenes/Missions/Mission05_Airshow.unity";
        private const string ArtParent = "Assets/_Project/Art/Environment";
        private const string ArtFolder = ArtParent + "/Mission05_Airshow";
        private const string WaterArt = ArtParent + "/Mission04_BridgeOperation/";
        private const string BasePrefab = "Assets/_Project/Prefabs/Environment/Base/Airfield_B.prefab";
        private const string StandPrefab = "Assets/_Project/Prefabs/Environment/AS01_Grandstand.prefab";
        private const string VehiclePrefab = "Assets/_Project/Prefabs/Ground/AA02_Mantis.prefab";
        private const string CargoPrefab = "Assets/_Project/Prefabs/Environment/CG01_SpecialCargo.prefab";
        private const string FlagPrefab = "Assets/_Project/Prefabs/Environment/Base/HQ_B1c_Flag.prefab";
        private const string PlanterPrefab = "Assets/_Project/Prefabs/Environment/Base/HQ_B1c_Planter.prefab";
        private const string BoulderPrefab = "Assets/_Project/Prefabs/Environment/Cliffs/CL06_G_Boulder.prefab";
        private const string SlabPrefab = "Assets/_Project/Prefabs/Environment/Cliffs/CL06_H_Slab.prefab";
        private static readonly Vector3 RunwayCenter = new Vector3(-430f, 0f, -1430f);
        private static readonly Vector3 CourseStart = new Vector3(0f, 78f, -1000f);

        [MenuItem("Air Combat/Authoring/Legacy/Missions/M05 Airshow (AS02)")]
        private static void OpenFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Create();
        }

        // Batch entry: -executeMethod AirCombat.Mission05AirshowAuthoring.Create
        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("AS02: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("AS02: save or discard modified scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            {
                if (SceneManager.GetActiveScene().path != Destination)
                    EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                Debug.Log("AS02: existing M05 opened unchanged; authoring is create-only.");
                return;
            }
            if (File.Exists(Destination) || File.Exists(Destination + ".meta") ||
                Directory.Exists(ArtFolder) || File.Exists(ArtFolder + ".meta") ||
                AssetDatabase.IsValidFolder(ArtFolder))
                throw new InvalidOperationException("AS02: existing M05 files or orphan metas; refusing to overwrite.");

            Require<SceneAsset>(SourceScene);
            var airfieldPrefab = Require<GameObject>(BasePrefab);
            var standPrefab = Require<GameObject>(StandPrefab);
            var vehiclePrefab = Require<GameObject>(VehiclePrefab);
            var cargoPrefab = Require<GameObject>(CargoPrefab);
            var flagPrefab = Require<GameObject>(FlagPrefab);
            var planterPrefab = Require<GameObject>(PlanterPrefab);
            var boulderPrefab = Require<GameObject>(BoulderPrefab);
            var slabPrefab = Require<GameObject>(SlabPrefab);
            var grass = Require<Material>(WaterArt + "Grass04.mat");
            var earth = Require<Material>(WaterArt + "Earth04.mat");
            var river = Require<Material>(WaterArt + "Water09.mat");
            var standRenderer = standPrefab.GetComponent<MeshRenderer>();
            if (!standRenderer || !standPrefab.GetComponent<AirshowGrandstandCrowd>() ||
                standRenderer.sharedMaterials.Length != 7 || standRenderer.sharedMaterials.Any(m => !m))
                throw new InvalidOperationException("AS02: invalid accepted AS01 prefab or palette.");
            var palette = standRenderer.sharedMaterials;
            // Same mesh identity and runway centre convention as M03 authoring.
            FindPavement(airfieldPrefab);
            if (!AssetDatabase.IsValidFolder(ArtParent))
                throw new InvalidOperationException("AS02: existing environment art folder missing.");

            bool copied = false;
            bool artCreated = false;
            try
            {
                if (!AssetDatabase.CopyAsset(SourceScene, Destination))
                    throw new InvalidOperationException("AS02: could not copy the existing flight lab.");
                copied = true;
                var scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var lab = roots.SelectMany(r => r.GetComponentsInChildren<AirshowSandbox>(true)).Single();
                var player = roots.Single(r => r.name == "PlayerLynx_Combat");
                var oldGround = roots.Single(r => r.name == "Airshow / flat practice field");
                var originalStand = roots.SelectMany(r => r.GetComponentsInChildren<AirshowGrandstandCrowd>(true)).Single();
                if ((player.transform.position - CourseStart).sqrMagnitude > .0001f ||
                    Quaternion.Angle(player.transform.rotation, Quaternion.identity) > .01f ||
                    !lab.GetComponent<FlightSession>())
                    throw new InvalidOperationException("AS02: copied lab does not have the expected Staircase start/session.");

                // These overrides affect only the M05 copy. Sandbox defaults stay intact.
                var labData = new SerializedObject(lab);
                labData.FindProperty("showPracticeGrid").boolValue = false;
                labData.FindProperty("useScratchCandidate").boolValue = false;
                labData.ApplyModifiedPropertiesWithoutUndo();

                string folderGuid = AssetDatabase.CreateFolder(ArtParent, "Mission05_Airshow");
                if (string.IsNullOrEmpty(folderGuid) || AssetDatabase.GUIDToAssetPath(folderGuid) != ArtFolder)
                    throw new InvalidOperationException("AS02: failed to create the exact M05 art folder.");
                artCreated = true;
                var sand = Tint(grass, "Sand", new Color(.60f, .54f, .39f));
                var plaza = Tint(grass, "Promenade", new Color(.30f, .33f, .32f));
                var sea = new Material(river) { name = "M05 / Coastal water" };
                sea.SetColor("_DeepColor", new Color(.18f, .36f, .43f));
                sea.SetColor("_ShallowColor", new Color(.27f, .47f, .48f));
                sea.SetFloat("_FlowSpeed", 1.8f);
                AssetDatabase.CreateAsset(sea, ArtFolder + "/Sea.mat");
                var tentRoof = BuildTentRoof();
                AssetDatabase.CreateAsset(tentRoof, ArtFolder + "/TentRoof.asset");

                Object.DestroyImmediate(oldGround);
                CreateCoast(grass, sand, earth, sea);
                var airfield = PlaceAirfield(airfieldPrefab, scene);
                var phaseAnchors = Group("M05 / Phase anchors");
                Marker(phaseAnchors, "Staircase start (airborne)", CourseStart, Quaternion.identity);
                // The runway and takeoff anchors live on the airfield itself and
                // remain aligned if its layout is repositioned in a later atom.
                var venue = Group("M05 / Airshow venue");
                PopulateVenue(venue, originalStand, standPrefab, scene, palette, plaza, tentRoof,
                    flagPrefab.transform, planterPrefab.transform);
                PopulateDisplays(venue, airfield, player, vehiclePrefab, cargoPrefab, palette, plaza);
                PopulateLandscape(boulderPrefab.transform, slabPrefab.transform);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, Destination))
                    throw new InvalidOperationException("AS02: could not save the M05 scene.");
                Selection.activeGameObject = venue.gameObject;
                Debug.Log("AS02: M05 saved. Play, F9 or Shift+F8 for committed Staircase; F12 compares styles. " +
                    "Airborne preview only. Review and commit the new scene and M05 art including metas.");
            }
            catch
            {
                // Roll back only our newly created paths, never a pre-existing scene or asset.
                if (copied)
                {
                    if (SceneManager.GetActiveScene().path == Destination)
                        EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
                    if (!AssetDatabase.DeleteAsset(Destination))
                        Debug.LogError("AS02: could not remove incomplete M05 scene: " + Destination);
                }
                if (artCreated && !AssetDatabase.DeleteAsset(ArtFolder))
                    Debug.LogError("AS02: could not remove incomplete M05 art: " + ArtFolder);
                throw;
            }
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("AS02: required asset missing: " + path);
            return asset;
        }

        private static Material Tint(Material source, string name, Color color)
        {
            var mat = new Material(source) { name = "M05 / " + name };
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            AssetDatabase.CreateAsset(mat, ArtFolder + "/" + name + ".mat");
            return mat;
        }

        // Keep the entire reference flight area at Y0. The east beach curves
        // toward an already-authored sea; no terrain rebuild at phase change.
        private static float Shore(float z) => 475f + 50f * Mathf.Sin(z * .0029f + .7f) +
            22f * Mathf.Sin(z * .0067f);

        private static void CreateCoast(Material grass, Material sand, Material earth, Material sea)
        {
            const int rows = 66;
            const int cols = 10;
            const float edgeZ = 2600f;
            const float east = 6000f;
            var vertices = new List<Vector3>(rows * cols);
            var waterVertices = new List<Vector3>(rows * 2);
            var landIndices = new[] { new List<int>(), new List<int>(), new List<int>() };
            var waterIndices = new List<int>();
            for (int row = 0; row < rows; row++)
            {
                float z = Mathf.Lerp(-edgeZ, edgeZ, row / (float)(rows - 1));
                float x = Shore(z);
                vertices.Add(new Vector3(-2600f, 0f, z));
                vertices.Add(new Vector3(-1500f, 0f, z));
                vertices.Add(new Vector3(-500f, 0f, z));
                vertices.Add(new Vector3(100f, 0f, z));
                vertices.Add(new Vector3(x - 35f, 0f, z));
                vertices.Add(new Vector3(x, 0f, z));
                vertices.Add(new Vector3(x + 38f, -16f, z));
                vertices.Add(new Vector3(x + 100f, -42f, z));
                vertices.Add(new Vector3(x + 350f, -55f, z));
                vertices.Add(new Vector3(east, -65f, z));
                // Slight overlap onto the beach lets opaque depth hide the edge.
                waterVertices.Add(new Vector3(x + 36f, -16f, z));
                waterVertices.Add(new Vector3(east, -16f, z));
                if (row == 0) continue;
                for (int col = 0; col < cols - 1; col++)
                {
                    int a = (row - 1) * cols + col;
                    Quad(landIndices[col < 4 ? 0 : col < 6 ? 1 : 2], a, a + 1, a + cols, a + cols + 1);
                }
                int w = (row - 1) * 2;
                Quad(waterIndices, w, w + 1, w + 2, w + 3);
            }
            var groundMesh = SaveSurface("CoastalGround", vertices, landIndices);
            var waterMesh = SaveSurface("CoastalWater", waterVertices, new[] { waterIndices });
            var coast = Group("M05 / Coast and sea");
            var ground = MeshObject(coast, "M05 / Ground", groundMesh, new[] { grass, sand, earth });
            ground.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            ground.AddComponent<MeshCollider>().sharedMesh = groundMesh;
            var water = MeshObject(coast, "M05 / Water surface", waterMesh, new[] { sea });
            water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // Water has no collider. The continuous underlying bed owns ground collision.
        }

        private static void Quad(List<int> indices, int a, int b, int c, int d)
        {
            // X grows along a row, Z grows between rows: +Y winding.
            indices.Add(a); indices.Add(c); indices.Add(b);
            indices.Add(b); indices.Add(c); indices.Add(d);
        }

        private static Mesh SaveSurface(string name, List<Vector3> vertices, List<int>[] submeshes)
        {
            var mesh = new Mesh { name = "M05 / " + name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, vertices.Select(v => new Vector2(v.x * .02f, v.z * .02f)).ToList());
            mesh.subMeshCount = submeshes.Length;
            for (int i = 0; i < submeshes.Length; i++) mesh.SetTriangles(submeshes[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, ArtFolder + "/" + name + ".asset");
            return mesh;
        }

        private static Transform FindPavement(GameObject airfield) => airfield.GetComponentsInChildren<MeshFilter>(true)
            .Single(f => f.sharedMesh && f.sharedMesh.name == "Mission01_HangarPass").transform;

        private static GameObject PlaceAirfield(GameObject prefab, Scene scene)
        {
            var airfield = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            airfield.name = "M05 / Trident airfield";
            var pavement = FindPavement(airfield);
            var root = airfield.transform;
            float yaw = Mathf.Atan2(pavement.forward.x, pavement.forward.z) * Mathf.Rad2Deg;
            root.rotation = Quaternion.AngleAxis(45f - yaw, Vector3.up) * root.rotation;
            // Preserve the authored base height (including its thin pavement offsets).
            var offset = RunwayCenter - pavement.TransformPoint(new Vector3(125f, 0f, 0f));
            offset.y = 0f;
            root.position += offset;
            var heading = Quaternion.LookRotation(pavement.forward, Vector3.up);
            Marker(root, "M05 / friendly runway center", pavement.TransformPoint(new Vector3(125f, 0f, 0f)), heading);
            var spawn = pavement.TransformPoint(new Vector3(125f, 0f, -92f));
            spawn.y = root.position.y + .8857401f; // same Lynx ground pose as M03
            Marker(root, "M05 / takeoff spawn", spawn, heading);
            PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            PrefabUtility.RecordPrefabInstancePropertyModifications(airfield);
            return airfield;
        }

        private static void PopulateVenue(Transform venue, AirshowGrandstandCrowd original, GameObject prefab,
            Scene scene, Material[] m, Material plaza, Mesh roof, Transform flag, Transform planter)
        {
            var west = Group("West promenade", venue);
            Box(west, "Spectator plaza", new Vector3(-119f, .035f, -851f), new Vector3(166f, .07f, 264f), plaza);
            Box(west, "Public walkway", new Vector3(-100f, .065f, -851f), new Vector3(10f, .07f, 252f), m[0]);
            float[] westZ = { -944f, -882f, -820f, -758f };
            for (int i = 0; i < westZ.Length; i++)
            {
                var stand = i == 1 ? original.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                PlaceStand(stand, west, new Vector3(-66f, .075f, westZ[i]), 90f, i == 1 ? 517 : 521 + i * 31, i + 1);
                Tent(west, new Vector3(-134f, .075f, westZ[i] - 13f), roof, m, i);
                Tent(west, new Vector3(-153f, .075f, westZ[i] + 8f), roof, m, i + 1);
                DisplayVisual(west, flag, "Existing base flag", new Vector3(-91f, .075f, westZ[i] - 27f), 90f);
                DisplayVisual(west, planter, "Existing planter", new Vector3(-112f, .075f, westZ[i] + 20f), 0f);
            }
            Fence(west, new Vector3(-38f, .075f, -977f), new Vector3(-38f, .075f, -725f), m[1]);
            Fence(west, new Vector3(-201f, .075f, -977f), new Vector3(-201f, .075f, -725f), m[1]);
            Fence(west, new Vector3(-38f, .075f, -977f), new Vector3(-88f, .075f, -977f), m[1]);
            Fence(west, new Vector3(-151f, .075f, -977f), new Vector3(-201f, .075f, -977f), m[1]);

            var east = Group("Coastal viewing terrace", venue);
            Box(east, "Terrace pad", new Vector3(385f, .035f, -779f), new Vector3(54f, .07f, 124f), plaza);
            for (int i = 0; i < 2; i++)
            {
                var stand = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                PlaceStand(stand, east, new Vector3(382f, .075f, -810f + i * 62f), 270f, 801 + i * 37, i + 5);
                DisplayVisual(east, flag, "Existing base flag", new Vector3(402f, .075f, -831f + i * 62f), 270f);
            }
            Fence(east, new Vector3(360f, .075f, -839f), new Vector3(360f, .075f, -719f), m[1]);
            // Separate landward access strips; no extra gameplay colliders.
            Strip(venue, "Access road", new Vector3(-225f, .04f, -1190f), new Vector3(-190f, .04f, -1063f), 12f, plaza);
            Strip(venue, "Coastal footpath", new Vector3(390f, .04f, -712f), new Vector3(390f, .04f, -575f), 7f, plaza);
        }

        private static void PlaceStand(GameObject stand, Transform parent, Vector3 position, float yaw, int seed, int number)
        {
            stand.name = "AS01 / Stand " + number.ToString("00");
            stand.transform.SetParent(parent, false);
            stand.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var crowd = stand.GetComponent<AirshowGrandstandCrowd>();
            var data = new SerializedObject(crowd);
            data.FindProperty("seed").intValue = seed;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(crowd);
            PrefabUtility.RecordPrefabInstancePropertyModifications(stand.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(stand);
        }

        private static void PopulateDisplays(Transform venue, GameObject airfield, GameObject player,
            GameObject vehicle, GameObject cargo, Material[] m, Material plaza)
        {
            var display = Group("Static exhibition and service apron", venue);
            Box(display, "Display apron", new Vector3(-145f, .06f, -1024f), new Vector3(112f, .12f, 76f), plaza);
            var kestrel = airfield.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Kestrel 01");
            var lynx = player.GetComponent<FlightController>().Visual;
            DisplayVisual(display, kestrel, "Kestrel exhibit A", new Vector3(-176f, .13f, -1015f), 35f);
            DisplayVisual(display, lynx, "Lynx exhibit", new Vector3(-145f, .13f, -1015f), 35f);
            DisplayVisual(display, kestrel, "Kestrel exhibit B", new Vector3(-114f, .13f, -1015f), 35f);
            // Existing ground vehicle geometry as inert display hardware, not an encounter.
            DisplayVisual(display, vehicle.transform, "Ground equipment exhibit A", new Vector3(-176f, .13f, -1044f), 90f);
            DisplayVisual(display, vehicle.transform, "Ground equipment exhibit B", new Vector3(-148f, .13f, -1044f), 90f);
            DisplayVisual(display, cargo.transform, "Service cargo A", new Vector3(-117f, .13f, -1044f), 0f);
            DisplayVisual(display, cargo.transform, "Service cargo B", new Vector3(-105f, .13f, -1044f), 0f);
            Fence(display, new Vector3(-198f, .13f, -1058f), new Vector3(-92f, .13f, -1058f), m[1]);
            Fence(display, new Vector3(-92f, .13f, -1058f), new Vector3(-92f, .13f, -988f), m[1]);
        }

        private static void PopulateLandscape(Transform boulder, Transform slab)
        {
            // Low decorative silhouettes only. Do not copy RadarTerrainObstacle
            // or colliders from the cliff kit; keep the exhibition flight unobstructed.
            var landscape = Group("M05 / Low landscape accents");
            float[] coastZ = { -1180f, -1120f, -505f, -445f, -175f, -110f, 160f, 230f };
            for (int i = 0; i < coastZ.Length; i++)
            {
                float z = coastZ[i];
                DisplayVisual(landscape, i % 2 == 0 ? boulder : slab, "Coastal outcrop",
                    new Vector3(Shore(z) - 48f - (i % 3) * 9f, -.3f, z), i * 53f, 8f + i % 3 * 3f);
            }
            for (int i = 0; i < 6; i++)
                DisplayVisual(landscape, i % 2 == 0 ? slab : boulder, "Meadow outcrop",
                    new Vector3(-305f - (i % 2) * 45f, -.3f, -650f + i * 125f), 35f + i * 37f, 9f + i % 3 * 3f);
        }

        private static void DisplayVisual(Transform parent, Transform source, string name, Vector3 position, float yaw,
            float desiredHeight = 0f)
        {
            if (!source) throw new InvalidOperationException("AS02: missing visual source: " + name);
            // Copy only static geometry. No AI, weapon, radar, audio, collider,
            // Rigidbody, Animator or source prefab behaviour can enter the scene.
            var obj = CopyVisualTree(source, parent);
            obj.name = name;
            obj.transform.localPosition = position;
            obj.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * source.localRotation;
            var renderers = obj.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
                throw new InvalidOperationException("AS02: empty display geometry: " + name);
            if (desiredHeight > 0f)
            {
                float height = renderers.Max(r => r.bounds.max.y) - renderers.Min(r => r.bounds.min.y);
                if (height <= .001f) throw new InvalidOperationException("AS02: degenerate visual: " + name);
                obj.transform.localScale *= desiredHeight / height;
            }
            float minY = renderers.Min(r => r.bounds.min.y);
            obj.transform.position += Vector3.up * (position.y - minY);
        }

        private static GameObject CopyVisualTree(Transform source, Transform parent)
        {
            var obj = new GameObject(source.name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = source.localPosition;
            obj.transform.localRotation = source.localRotation;
            obj.transform.localScale = source.localScale;
            var filter = source.GetComponent<MeshFilter>();
            var renderer = source.GetComponent<MeshRenderer>();
            if (filter && filter.sharedMesh && renderer && renderer.enabled)
            {
                obj.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var copy = obj.AddComponent<MeshRenderer>();
                copy.sharedMaterials = renderer.sharedMaterials;
                copy.shadowCastingMode = renderer.shadowCastingMode;
                copy.receiveShadows = renderer.receiveShadows;
            }
            foreach (Transform child in source)
                if (child.gameObject.activeSelf) CopyVisualTree(child, obj.transform);
            return obj;
        }

        private static void Tent(Transform parent, Vector3 position, Mesh roof, Material[] m, int variant)
        {
            var tent = Group("Canvas tent", parent);
            tent.localPosition = position;
            MeshObject(tent, "Gabled canvas", roof, new[] { m[variant % 2 == 0 ? 5 : 2] });
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Box(tent, "Tent pole", new Vector3(x * 6.6f, 2.1f, z * 4.6f), new Vector3(.35f, 4.2f, .35f), m[1]);
            Box(tent, "Rear canvas", new Vector3(0f, 2.1f, 4.75f), new Vector3(13.6f, 4.2f, .22f), m[5]);
            Box(tent, "Front valance", new Vector3(0f, 3.95f, -4.9f), new Vector3(14f, .55f, .25f), m[3]);
        }

        private static Mesh BuildTentRoof()
        {
            var a = new Vector3(-7f, 4.2f, -5f); var b = new Vector3(7f, 4.2f, -5f);
            var c = new Vector3(-7f, 4.2f, 5f); var d = new Vector3(7f, 4.2f, 5f);
            var e = new Vector3(0f, 6.8f, -5f); var f = new Vector3(0f, 6.8f, 5f);
            // Flat roof planes and end caps, hard edges, outward winding.
            var mesh = new Mesh { name = "M05 / Tent roof" };
            mesh.vertices = new[] { a,c,f,e, e,f,d,b, a,e,b, c,d,f };
            mesh.triangles = new[] { 0,1,2, 0,2,3, 4,5,6, 4,6,7, 8,9,10, 11,12,13 };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static void Fence(Transform parent, Vector3 a, Vector3 b, Material material)
        {
            int segments = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 12f));
            for (int i = 0; i <= segments; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)segments);
                Box(parent, "Fence post", p + Vector3.up * 1.25f, new Vector3(.35f, 2.5f, .35f), material);
            }
            Strip(parent, "Fence upper rail", a + Vector3.up * 2.15f, b + Vector3.up * 2.15f, .24f, material, .24f);
            Strip(parent, "Fence lower rail", a + Vector3.up * .9f, b + Vector3.up * .9f, .24f, material, .24f);
        }

        private static void Strip(Transform parent, string name, Vector3 a, Vector3 b, float width, Material material, float height = .08f)
        {
            var delta = b - a;
            var obj = Box(parent, name, (a + b) * .5f, new Vector3(width, height, delta.magnitude), material);
            obj.transform.localRotation = Quaternion.LookRotation(delta, Vector3.up);
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            return obj;
        }

        private static GameObject MeshObject(Transform parent, string name, Mesh mesh, Material[] materials)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterials = materials;
            return obj;
        }

        private static Transform Group(string name, Transform parent = null)
        {
            var group = new GameObject(name).transform;
            if (parent) group.SetParent(parent, false);
            return group;
        }

        private static void Marker(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            var marker = Group(name, parent);
            marker.SetPositionAndRotation(position, rotation);
        }
    }
}
