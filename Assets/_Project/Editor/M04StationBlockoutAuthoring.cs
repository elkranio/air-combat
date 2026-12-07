using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // One-shot additive authoring of the saved M04 scene. No scene regeneration.
    internal static class M04StationBlockoutAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Missions/Mission04_BridgeOperation.unity";
        private const string Prefabs = Root + "Prefabs/Environment/";
        private const string StationName = "M04 / freight station blockout";
        private static readonly Vector3 Center = new Vector3(-1390f, 0f, 1120f);
        private static readonly Vector3 Forward = new Vector3(-.8f, 0f, .6f);
        private static readonly Vector3 Right = Vector3.Cross(Vector3.up, Forward);
        private const float ExitZ = 1410f;

        [MenuItem("Air Combat/Authoring/Legacy/Missions/M04 - Add station blockout")]
        private static void AddStation()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
            { Debug.LogError("STATION01: open the saved M04 scene in Edit Mode and save pending changes first."); return; }
            var roots = scene.GetRootGameObjects();
            var trial = roots.SelectMany(g => g.GetComponentsInChildren<M04ShipTrial>(true)).SingleOrDefault();
            var defense = trial ? trial.GetComponent<M04BastionDefense>() : null;
            var launch = trial ? trial.GetComponent<M04AirfieldLaunch>() : null;
            if (!trial || !defense || !launch || roots.Any(g => g.name == StationName) || trial.GetComponent<M04StationEvacuation>())
            { Debug.LogError("STATION01: missing M04 bindings or station already installed. No changes."); return; }
            var review = trial.GetComponent<M04CrewRunReview>();
            var oldTank = roots.SingleOrDefault(g => g.name == "TANK01 / visual review");
            var oldCrew = roots.SingleOrDefault(g => g.name == "CREW01 / visual review");
            var defenseSO = new SerializedObject(defense);
            var sites = defenseSO.FindProperty("siteVisuals");
            var loadout = defenseSO.FindProperty("loadout").objectReferenceValue as BastionSamLoadout;
            var ground = new SerializedObject(trial).FindProperty("groundMesh").objectReferenceValue as Collider;
            if (!review || !oldTank || !oldCrew || !ground || !loadout || sites == null || sites.arraySize != 4)
            { Debug.LogError("STATION01: expected accepted CREW03 and original four Bastions. No changes."); return; }
            var originals = Enumerable.Range(0,4).Select(i => sites.GetArrayElementAtIndex(i).objectReferenceValue as GameObject).ToArray();
            var barracks = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Base/CQ01_CrewQuarters.prefab");
            var tankPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "TANK01_DominionPrototype.prefab");
            var crewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "CREW01_DominionCrew.prefab");
            var samPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "SAM02_Bastion.prefab");
            var earth = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Environment/Mission04_BridgeOperation/Earth04.mat");
            if (!barracks || !tankPrefab || !crewPrefab || !samPrefab || !earth || originals.Any(g => !g))
            { Debug.LogError("STATION01: missing accepted prefabs/materials. No changes."); return; }

            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("M04 station blockout");
            try
            {
                Physics.SyncTransforms();
                var samPoints = new[] { new Vector3(-1770f,0f,620f), new Vector3(-1190f,0f,570f) };
                // Treat the drawn circles as an artistic layout. Check dry ground
                // and leave all four original game-defense actors unchanged.
                foreach (var p in samPoints) Dry(ground, p, 12f);
                var sitePositions = originals.Select(g => g.transform.position).Concat(samPoints).ToArray();
                // Validate the sketch's empty game-coverage corridor against the
                // actual saved positions and shared game radius, with 40u margin.
                CheckGap(sitePositions, loadout.EngagementRange + 40f, new Vector3(-680f,0f,0f), new Vector3(-680f,0f,1120f));
                CheckGap(sitePositions, loadout.EngagementRange + 40f, new Vector3(-680f,0f,1120f), Center);
                var station = new GameObject(StationName); Undo.RegisterCreatedObjectUndo(station, "Station");
                station.transform.position = Center;
                var rotation = Quaternion.LookRotation(Forward);
                Vector3 barracksPosition = Center - Forward * 31f;
                Dry(ground, barracksPosition, 16f);
                var building = Instance(barracks, station.transform, "Station / barracks", barracksPosition, Quaternion.LookRotation(Right));
                var renderers = building.GetComponentsInChildren<Renderer>(true);
                var wall = renderers.FirstOrDefault(r => r.name.IndexOf("Wall", StringComparison.OrdinalIgnoreCase) >= 0);
                var platformMaterial = wall && wall.sharedMaterial ? wall.sharedMaterial : earth;
                var spawn = barracksPosition + Forward * 15f;
                var entries = new M04StationEvacuation.Entry[3];
                float longest = 0f;
                for (int i = 0; i < entries.Length; i++)
                {
                    Vector3 parked = Center + Right * ((i-1)*16f);
                    Vector3 board = parked + Right*3.2f - Forward*.5f;
                    Vector3 approach = board - Forward*7f;
                    float length = (ExitZ - parked.z) / Forward.z;
                    Vector3 exit = parked + Forward * length;
                    longest = Mathf.Max(longest, length);
                    Dry(ground, parked, 7f);
                    SegmentDry(ground, spawn, approach, 1f);
                    SegmentDry(ground, approach, board, 1f);
                    SegmentDry(ground, parked, exit, 5f);
                    var tank = Instance(tankPrefab, station.transform, "Station / tank " + (i+1), parked, rotation);
                    var crew = Instance(crewPrefab, station.transform, "Station / crew " + (i+1), spawn, Quaternion.LookRotation(approach-spawn));
                    crew.SetActive(false); PrefabUtility.RecordPrefabInstancePropertyModifications(crew);
                    entries[i] = new M04StationEvacuation.Entry { tank = tank.transform, crew = crew.transform,
                        spawn = spawn, approach = approach, board = board, exit = exit };
                }
                // Only placeholder geometry. Full continuous rail from the bridge
                // and detailed station art are intentionally a later pass.
                Vector3 roadStart = Center - Forward*12f;
                Vector3 roadEnd = Center + Forward*(longest+4f);
                SegmentDry(ground, roadStart, roadEnd, 24f);
                Slab(station.transform, "Station / departure road", (roadStart+roadEnd)*.5f + Vector3.up*.015f,
                    rotation, new Vector3(46f,.03f,Vector3.Distance(roadStart,roadEnd)), earth);
                var railRotation = Quaternion.LookRotation(Vector3.right);
                var platform = Center - Vector3.forward*44f;
                SegmentDry(ground, platform-Vector3.right*38f, platform+Vector3.right*38f, 9f);
                Slab(station.transform, "Station / freight platform placeholder", platform+Vector3.up*.35f,
                    railRotation, new Vector3(14f,.7f,76f), platformMaterial);
                // East-west local track reservation follows the sketch; the full
                // rail connection around the airfield belongs to RAIL01.
                var rail = Center - Vector3.forward*60f;
                SegmentDry(ground, rail - Vector3.right*48f, rail + Vector3.right*48f, 4f);
                Slab(station.transform, "Station / railbed placeholder", rail+Vector3.up*.055f, railRotation, new Vector3(8f,.11f,96f), earth);
                for (int i = -1; i <= 1; i += 2)
                    Slab(station.transform, "Station / placeholder rail", rail+Vector3.forward*(i*1.7f)+Vector3.up*.16f,
                        railRotation, new Vector3(.35f,.2f,96f), platformMaterial);

                var newSites = samPoints.Select((p,i) => Instance(samPrefab, station.transform,
                    "SAM02 / station Bastion " + (i+5), p, Quaternion.identity)).ToArray();
                // Use the existing M04 defense owner, weapon asset, warning HUD and map binding.
                Undo.RecordObject(defense, "Extend M04 Bastion array");
                defenseSO.Update(); sites = defenseSO.FindProperty("siteVisuals"); sites.arraySize = 6;
                for (int i=0;i<2;i++) sites.GetArrayElementAtIndex(i+4).objectReferenceValue = newSites[i];
                defenseSO.ApplyModifiedProperties();
                var evac = Undo.AddComponent<M04StationEvacuation>(trial.gameObject);
                evac.ConfigureForAuthoring(launch, station.transform, entries); EditorUtility.SetDirty(evac);
                // Retire only the parked review scene objects; keep all accepted prefab/source assets.
                Undo.DestroyObjectImmediate(review); Undo.DestroyObjectImmediate(oldTank); Undo.DestroyObjectImmediate(oldCrew);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M04 scene save failed.");
                Undo.CollapseUndoOperations(undo);
                Selection.activeGameObject = station;
                Debug.Log("STATION01: added station, 3 TANK01, 3 crew, 2 additional Bastions; existing scene saved. Play / W / F3 or 90 s; R resets. Re-bake map using existing Auto Bake Map.", station);
            }
            catch (Exception ex)
            {
                Undo.RevertAllDownToGroup(undo);
                Debug.LogError("STATION01: rolled back station changes: " + ex);
            }
        }

        private static GameObject Instance(GameObject prefab, Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(go, name);
            go.name = name; go.transform.SetPositionAndRotation(position, rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go;
        }

        private static void Slab(Transform parent, string name, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); Undo.RegisterCreatedObjectUndo(go, name);
            go.name = name; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale; go.GetComponent<MeshRenderer>().sharedMaterial = material;
            // Flat cosmetic placeholder: do not introduce new combat/flight colliders.
            Undo.DestroyObjectImmediate(go.GetComponent<BoxCollider>());
        }

        private static void CheckGap(Vector3[] sites, float required, Vector3 a, Vector3 b)
        {
            Vector2 start = new Vector2(a.x,a.z), delta = new Vector2(b.x-a.x,b.z-a.z);
            foreach (var p in sites)
            {
                Vector2 site = new Vector2(p.x,p.z);
                float t = Mathf.Clamp01(Vector2.Dot(site-start,delta)/delta.sqrMagnitude);
                if (Vector2.Distance(site,start+delta*t) < required)
                    throw new InvalidOperationException("Station game-map corridor overlaps an existing coverage ring.");
            }
        }

        private static void Dry(Collider ground, Vector3 p, float radius)
        {
            for (int x=-1; x<=1; x++) for (int z=-1; z<=1; z++)
            {
                var origin = p + new Vector3(x*radius, 200f, z*radius);
                if (!ground.Raycast(new Ray(origin, Vector3.down), out var hit, 400f) || Mathf.Abs(hit.point.y) > .25f)
                    throw new InvalidOperationException("Station requires dry flat ground near " + p);
            }
        }

        private static void SegmentDry(Collider ground, Vector3 a, Vector3 b, float radius)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a,b)/12f));
            for(int i=0;i<=n;i++) Dry(ground,Vector3.Lerp(a,b,(float)i/n),radius);
        }
    }
}
