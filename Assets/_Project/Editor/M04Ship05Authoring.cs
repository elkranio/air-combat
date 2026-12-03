using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class M04Ship05Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Mission04_BridgeOperation.unity";
        private const string BoatPath = Root + "Prefabs/Environment/SHIP01_PatrolBoat.prefab";

        [MenuItem("Air Combat/Missions/M04 - Install SHIP05 combat trial")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var session = roots.SelectMany(g => g.GetComponentsInChildren<FlightSession>(true)).SingleOrDefault();
            var boat = AssetDatabase.LoadAssetAtPath<GameObject>(BoatPath);
            var review = roots.SingleOrDefault(g => g.name == "SHIP01 / visual review");
            var environment = roots.SingleOrDefault(g => g.name == "M04 Environment");
            var water = environment ? environment.transform.Find("M04 Water04") : null;
            var ground = environment ? environment.transform.Find("M04 - LAYOUT02 riverbed") : null;
            var mesh = water ? water.GetComponent<MeshFilter>() : null;
            var groundCollider = ground ? ground.GetComponent<MeshCollider>() : null;
            if (!session || !boat || !review || !mesh || !mesh.sharedMesh || !mesh.sharedMesh.isReadable || !groundCollider ||
                boat.transform.Find("SHIP02 armament visual/SHIP04 twin tubes") == null ||
                boat.transform.Find("SHIP02 armament visual/Mantis vertical L/Vertical tube visual") == null ||
                boat.transform.Find("SHIP02 armament visual/Mantis vertical R/Vertical tube visual") == null)
            { Debug.LogError("SHIP05: expected saved SHIP04 and M04 LAYOUT02; scene unchanged."); return; }
            var current = session.GetComponent<M04ShipTrial>();
            if (current)
            { Selection.activeGameObject = session.gameObject; Debug.Log("SHIP05 already installed."); return; }
            if (session.GetComponent<IFlightSessionEncounter>() != null)
            { Debug.LogError("SHIP05: another encounter owns FlightSession; scene unchanged."); return; }

            float y = water.position.y;
            var routes = new[] {
                Route(-110f, -80f, 80f, 65f, 0f),
                Route(-570f, -105f, 90f, 90f, .25f),
                Route(380f, 210f, 48f, 90f, .5f),
                Route(440f, -380f, 125f, 90f, .75f)
            };
            // Validate the actual water mesh, not merely the design SVG. Sample
            // a footprint larger than the hull along every closed patrol path.
            var vertices = mesh.sharedMesh.vertices.Select(mesh.transform.TransformPoint).ToArray();
            var triangles = mesh.sharedMesh.triangles;
            foreach (var route in routes)
            {
                int count = Mathf.CeilToInt(route.Length / 2f);
                for (int i = 0; i < count; i++)
                {
                    route.Sample(route.Length * i / count, out Vector3 p, out Vector3 f);
                    Vector3 side = Vector3.Cross(Vector3.up, f);
                    for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
                    {
                        if (Contains(p + side * (a * 10f) + f * (b * 15f), vertices, triangles)) continue;
                        Debug.LogError($"SHIP05: route at {route.center} too close to bank near {p}; scene unchanged."); return;
                    }
                }
            }

            int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Install SHIP05 combat trial");
            try
            {
                var trial = Undo.AddComponent<M04ShipTrial>(session.gameObject);
                trial.Configure(boat, groundCollider, routes);
                EditorUtility.SetDirty(trial);
                Undo.RecordObject(review, "Hide SHIP01 visual review"); review.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(review);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("SHIP05: scene save failed.");
                Undo.CollapseUndoOperations(undo);
                Selection.activeGameObject = session.gameObject;
                Debug.Log("SHIP05 installed: four water-validated patrol routes, AC01 + JDAM, independent alternating tube attack. Play M04; R resets the trial.", trial);
            }
            catch (Exception ex) { Undo.RevertAllDownToGroup(undo); Debug.LogException(ex); }

            ShipPatrolRoute Route(float x, float z, float heading, float half, float start) => new ShipPatrolRoute
            { center = new Vector3(x,y,z), heading = heading, halfStraight = half, radius = 23f, startFraction = start };
        }

        private static bool Contains(Vector3 p, Vector3[] vertices, int[] triangles)
        {
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]]; var b = vertices[triangles[i+1]]; var c = vertices[triangles[i+2]];
                float u = Cross(a,b,p), v = Cross(b,c,p), w = Cross(c,a,p);
                if ((u >= -.001f && v >= -.001f && w >= -.001f) ||
                    (u <= .001f && v <= .001f && w <= .001f)) return true;
            }
            return false;
        }
        private static float Cross(Vector3 a, Vector3 b, Vector3 p) => (b.x-a.x)*(p.z-a.z) - (b.z-a.z)*(p.x-a.x);
    }
}
