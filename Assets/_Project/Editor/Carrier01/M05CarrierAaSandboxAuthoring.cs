using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M05CarrierAaSandboxAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/M05CarrierAASandbox.unity";
        private const string MapPath = Root + "Scenes/Sandboxes/M05CarrierAASandbox_Map.asset";
        private const string SourceMissilePath = Root + "Prefabs/Enemies/SAM01_PicketMissile.prefab";
        private const string MissilePath = Root + "Prefabs/Enemies/DC11_CarrierAA_Missile.prefab";
        private const string LoadoutPath = Root + "Settings/DC11_CarrierAA_Loadout.asset";
        private const float Extent = 1000f;
        private const float CarrierYaw = 74f; // Saved M05 A2 exterior orientation.
        private static readonly Vector3 LynxStart = new Vector3(-710f,78f,0f);
        private static Quaternion LynxHeading => Quaternion.Euler(0f,90f,0f);

        [MenuItem("Air Combat/Sandbox/Combat/Carrier AA (CARRIERAA01)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("CARRIERAA01: exit Play Mode and finish compiling first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("CARRIERAA01: save or discard dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath+".meta") || File.Exists(MapPath) || File.Exists(MapPath+".meta"))
                throw new InvalidOperationException("CARRIERAA01: refusing to overwrite an existing/unimported scene or map.");
            var shipPrefab = Require<GameObject>(Root+"Prefabs/Environment/DC11_A2_NavalCarrierRefined.prefab");
            var playerPrefab = Require<GameObject>(Root+"Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var cameraPrefab = Require<GameObject>(Root+"Prefabs/Camera/ArcadeCameraRig.prefab");
            var lightPrefab = Require<GameObject>(Root+"Prefabs/Environment/CombatLightingRig.prefab");
            var hudPrefab = Require<GameObject>(Root+"Prefabs/UI/CombatHUD.prefab");
            var water = Require<Material>(Root+"Art/Environment/Mission05_Airshow/Sea.mat");
            var core = Require<Material>(Root+"Art/Aircraft/Dominion/Jackal/Jackal_Steel.mat");
            var trail = Require<Material>(Root+"Art/Weapons/AC01_TracerCore.mat");
            var loadout = EnsureLoadout();
            if (!loadout.IsConfigured || !shipPrefab.transform.Find("Hull") || !playerPrefab.GetComponent<JetAssembly>() ||
                !playerPrefab.GetComponent<FlightController>() || !playerPrefab.GetComponent<PlayerWeaponTrigger>() ||
                !playerPrefab.GetComponent<AircraftRadar>() || !playerPrefab.GetComponent<PlayerHitPoints>() ||
                !cameraPrefab.GetComponent<CombatCameraRig>() || !hudPrefab.GetComponent<CombatHud>())
                throw new InvalidOperationException("CARRIERAA01: incomplete shared assets.");
            for (int i = 1; i <= 4; i++)
                if (!shipPrefab.transform.Find($"DefenseModule_{i:00}") || !shipPrefab.transform.Find($"DefenseVisual_{i:00}"))
                    throw new InvalidOperationException($"CARRIERAA01: missing defense slot {i}.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(shipPrefab, scene);
            ship.name = "CARRIERAA01 / Dominion A2";
            ship.transform.rotation = Quaternion.Euler(0f,CarrierYaw,0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ship.transform);
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "CARRIERAA01 / practice sea";
            plane.transform.SetPositionAndRotation(new Vector3(0f,-.15f,0f), Quaternion.identity);
            plane.transform.localScale = new Vector3(400f,1f,400f);
            plane.GetComponent<MeshRenderer>().sharedMaterial = water;
            plane.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(LynxStart, LynxHeading);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            foreach (var component in player.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(component is ITriggeredWeapon)) continue;
                component.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
            var cheats = player.GetComponent<MissionCheats>();
            if (cheats) { cheats.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(cheats); }
            var gauss = player.AddComponent<GaussWeapon>(); gauss.ConfigureArt(core, trail);
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            trigger.enabled = true; trigger.SetAuthoringWeapon(gauss);
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            var camera = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab, scene);
            camera.transform.position = player.transform.position + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera.transform);
            PrefabUtility.InstantiatePrefab(lightPrefab, scene);
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            var root = new GameObject("CARRIERAA01 / flight session");
            root.AddComponent<CarrierAaSandboxEncounter>().Configure(ship.transform, plane.GetComponent<Collider>(), gauss, loadout);
            var session = root.AddComponent<FlightSession>();
            session.Configure(player.GetComponent<JetAssembly>(), camera.GetComponent<CombatCameraRig>(), Extent);
            session.ConfigureHud(hud.GetComponent<CombatHud>(), Array.Empty<RadarAirContact>());
            var mapView = root.AddComponent<TacticalMapView>();
            var mapSettings = new SerializedObject(mapView);
            mapSettings.FindProperty("autoBakeMap").boolValue = false;
            mapSettings.ApplyModifiedPropertiesWithoutUndo();
            var sites = new TacticalMapView.PlannedSam[4];
            for (int i = 0; i < sites.Length; i++) sites[i] = new TacticalMapView.PlannedSam
            { site = ship.transform.Find($"DefenseModule_{i+1:00}"), radius = loadout.EngagementRange, label = $"{i+1:00}" };
            // A static sandbox sea chart, not a terrain obstacle bake. Live AA
            // coverage and positions use the existing TacticalMapView overlays.
            var chart = MakeChart(ship.transform);
            var map = ScriptableObject.CreateInstance<MissionMapData>();
            var bounds = Rect.MinMaxRect(-Extent,-Extent,Extent,Extent);
            map.SetBake("", bounds, 78f, chart, 0, 0, false, Vector2.zero, Vector2.up);
            map.SetTerrainSectionForAuthoring(Array.Empty<Vector2>(), Array.Empty<Vector2>());
            AssetDatabase.CreateAsset(map, MapPath);
            AssetDatabase.AddObjectToAsset(chart, map);
            mapView.ConfigureForAuthoring(map, player.transform, sites, Array.Empty<Transform>(), null, "CARRIER AA / RANGE LAB");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("CARRIERAA01: scene save failed.");
            map.SetBake(AssetDatabase.AssetPathToGUID(ScenePath), bounds, 78f, chart, 0, 0, false, Vector2.zero, Vector2.up);
            map.SetTerrainSectionForAuthoring(Array.Empty<Vector2>(), Array.Empty<Vector2>());
            EditorUtility.SetDirty(map); AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            Debug.Log("CARRIERAA01: saved M05CarrierAASandbox. Play / RMB BOMB / Tab map / R retry.", root);
        }

        // Create a standalone copy once, then never copy/reseed over a tuned asset.
        private static CarrierAaLoadout EnsureLoadout()
        {
            var existing = AssetDatabase.LoadAssetAtPath<CarrierAaLoadout>(LoadoutPath);
            if (existing)
            {
                if (!existing.IsConfigured || AssetDatabase.GetAssetPath(existing.MissilePrefab.gameObject) != MissilePath)
                    throw new InvalidOperationException("CARRIERAA02: loadout must reference the independent DC11 missile.");
                return existing;
            }
            if (File.Exists(LoadoutPath) || File.Exists(LoadoutPath+".meta"))
                throw new InvalidOperationException("CARRIERAA02: unimported loadout exists.");
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(MissilePath))
            {
                if (File.Exists(MissilePath) || File.Exists(MissilePath+".meta") || !AssetDatabase.CopyAsset(SourceMissilePath, MissilePath))
                    throw new InvalidOperationException("CARRIERAA02: independent missile copy failed.");
                AssetDatabase.ImportAsset(MissilePath, ImportAssetOptions.ForceSynchronousImport);
            }
            var missile = Require<GameObject>(MissilePath).GetComponent<SurfaceToAirMissile>();
            if (!missile) throw new InvalidOperationException("CARRIERAA02: independent missile missing component.");
            var profile = ScriptableObject.CreateInstance<CarrierAaLoadout>();
            profile.SetMissileForAuthoring(missile);
            AssetDatabase.CreateAsset(profile, LoadoutPath);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // Migrate only the loadout binding of the existing saved lab. No map
        // rebake, pose reset, or modification of the Picket or carrier art assets.
        public static void InstallLoadout()
        {
            OpenOrCreate();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("CARRIERAA02: wrong active scene.");
            CarrierAaSandboxEncounter encounter = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var candidate = root.GetComponent<CarrierAaSandboxEncounter>();
                if (!candidate) continue;
                if (encounter) throw new InvalidOperationException("CARRIERAA02: duplicate encounter.");
                encounter = candidate;
            }
            if (!encounter) throw new InvalidOperationException("CARRIERAA02: missing encounter.");
            var profile = EnsureLoadout();
            var settings = new SerializedObject(encounter);
            var property = settings.FindProperty("loadout");
            if (property.objectReferenceValue != profile)
            {
                property.objectReferenceValue = profile;
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("CARRIERAA02: scene save failed.");
            }
            Selection.activeObject = profile;
            Debug.Log("CARRIERAA02: independent carrier loadout installed. Play / R retry.", encounter);
        }

        // Update the existing saved lab in place, keeping its tuning and asset identities.
        public static void UpdateApproach()
        {
            OpenOrCreate(); // clean Edit Mode guard and scene selection
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("CARRIERAA01: wrong active scene.");
            CarrierAaSandboxEncounter encounter = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var candidate = root.GetComponent<CarrierAaSandboxEncounter>();
                if (!candidate) continue;
                if (encounter) throw new InvalidOperationException("CARRIERAA01: duplicate encounter.");
                encounter = candidate;
            }
            if (!encounter) throw new InvalidOperationException("CARRIERAA01: missing encounter.");
            var session = encounter.GetComponent<FlightSession>();
            var view = encounter.GetComponent<TacticalMapView>();
            if (!session || !view) throw new InvalidOperationException("CARRIERAA01: missing session or map.");
            var ship = new SerializedObject(encounter).FindProperty("carrier").objectReferenceValue as Transform;
            var settings = new SerializedObject(session);
            var jet = settings.FindProperty("player").objectReferenceValue as JetAssembly;
            var camera = settings.FindProperty("cameraRig").objectReferenceValue as CombatCameraRig;
            var map = Require<MissionMapData>(MapPath);
            var chart = map.Geography;
            if (!ship || !jet || !camera || view.GeographyData != map || !chart || !chart.isReadable ||
                chart.width != 512 || chart.height != 512 || chart.format != TextureFormat.RGBA32 ||
                ship.gameObject.scene != scene || jet.gameObject.scene != scene || camera.gameObject.scene != scene ||
                !ship.Find("Hull") || !ship.Find("Hull").GetComponent<MeshFilter>() ||
                !ship.Find("Hull").GetComponent<MeshFilter>().sharedMesh ||
                !ship.Find("Hull").GetComponent<MeshFilter>().sharedMesh.isReadable)
                throw new InvalidOperationException("CARRIERAA01: incomplete saved lab references or chart.");
            Undo.RecordObjects(new Object[] {ship,jet.transform,camera.transform,chart}, "Carrier AA west approach");
            ship.rotation = Quaternion.Euler(0f,CarrierYaw,0f);
            jet.transform.SetPositionAndRotation(LynxStart,LynxHeading);
            camera.transform.position = LynxStart + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(ship);
            PrefabUtility.RecordPrefabInstancePropertyModifications(jet.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera.transform);
            // Live AA overlays follow their existing transforms; refresh only
            // the static hull silhouette, retaining the existing subasset reference.
            MakeChart(ship,chart);
            EditorUtility.SetDirty(chart);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("CARRIERAA01: scene save failed.");
            AssetDatabase.SaveAssets();
            Debug.Log("CARRIERAA01: M05 yaw 74, west approach, chart refreshed. Play / R retry.", encounter);
        }

        private static Texture2D MakeChart(Transform ship, Texture2D existing = null)
        {
            const int size = 512;
            var chart = existing ? existing : new Texture2D(size,size,TextureFormat.RGBA32,false) { name = "CARRIERAA01 / sea chart", filterMode = FilterMode.Bilinear };
            var colors = new Color32[size*size];
            for (int y=0; y<size; y++) for (int x=0; x<size; x++)
                colors[y*size+x] = x%64==0 || y%64==0 ? new Color32(42,72,83,255) : new Color32(46,83,98,255);
            var hull = ship.Find("Hull").GetComponent<MeshFilter>();
            if (!hull || !hull.sharedMesh || !hull.sharedMesh.isReadable) throw new InvalidOperationException("CARRIERAA01: unreadable hull chart mesh.");
            var vertices = hull.sharedMesh.vertices;
            var projected = new Vector2[vertices.Length];
            for (int i=0; i<vertices.Length; i++)
            {
                Vector3 p = hull.transform.TransformPoint(vertices[i]);
                projected[i] = new Vector2((p.x+Extent)/(2*Extent)*size,(p.z+Extent)/(2*Extent)*size);
            }
            var indices = hull.sharedMesh.triangles;
            for (int i=0; i+2<indices.Length; i+=3)
            {
                Vector2 a=projected[indices[i]], b=projected[indices[i+1]], c=projected[indices[i+2]];
                float area=Cross(b-a,c-a);
                if (Mathf.Abs(area)<.00001f) continue;
                int x0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x,b.x,c.x)),0,size-1);
                int x1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x,b.x,c.x)),0,size-1);
                int y0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y,b.y,c.y)),0,size-1);
                int y1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y,b.y,c.y)),0,size-1);
                for (int y=y0; y<=y1; y++) for (int x=x0; x<=x1; x++)
                {
                    Vector2 p=new Vector2(x+.5f,y+.5f);
                    if (Cross(b-a,p-a)/area>=0f && Cross(c-b,p-b)/area>=0f && Cross(a-c,p-c)/area>=0f)
                        colors[y*size+x]=new Color32(98,112,123,255);
                }
            }
            chart.SetPixels32(colors); chart.Apply(); return chart;
        }
        private static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;
        private static T Require<T>(string path) where T : Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("CARRIERAA01: missing "+path);
            return asset;
        }
    }
}
