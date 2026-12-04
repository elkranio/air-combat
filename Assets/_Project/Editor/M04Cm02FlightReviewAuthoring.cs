using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class M04Cm02FlightReviewAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Mission04_BridgeOperation.unity";
        private const string PrefabPath = "Assets/_Project/Prefabs/Environment/CM02_TridentCruise.prefab";

        [MenuItem("Air Combat/Missions/M04 - Install CM02 flight review")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var trial = roots.SelectMany(r => r.GetComponentsInChildren<M04ShipTrial>(true)).SingleOrDefault();
            var launch = trial ? trial.GetComponent<M04AirfieldLaunch>() : null;
            var model = roots.SingleOrDefault(r => r.name == "CM02 / visual review");
            var player = roots.SelectMany(r => r.GetComponentsInChildren<JetAssembly>(true)).SingleOrDefault(j => j.GetComponent<MissionCheats>() != null);
            var cameraFollow = roots.SelectMany(r => r.GetComponentsInChildren<ArcadeCameraFollow>(true)).SingleOrDefault();
            var view = cameraFollow ? cameraFollow.GetComponent<Camera>() : null;
            var env = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var water = env ? env.transform.Find("M04 Water04")?.GetComponent<MeshFilter>() : null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!trial || !launch || !launch.MapBridge || !model || !player || !view || !water || !water.sharedMesh || !water.sharedMesh.isReadable || !prefab || PrefabUtility.GetCorrespondingObjectFromSource(model) != prefab)
            { Debug.LogError("CM02-FLIGHT: missing saved M04 visual, bridge, camera or water. No changes."); return; }
            if (trial.GetComponent<M04Cm02FlightReview>()) { Debug.Log("CM02-FLIGHT already installed.", trial); return; }

            // Fixed fictional scenery keyframes for a camera/prop animation.
            // This is authored art, not a pathfinder or a weapon model.
            float y = water.transform.position.y + 12f;
            var knots = new[] {
                new Vector3(-1850,y,183), new Vector3(-1400,y,86), new Vector3(-1000,y,-32),
                new Vector3(-500,y,-107), new Vector3(-150,y,-70), new Vector3(50,y,5),
                new Vector3(300,y,145), new Vector3(700,y,461), new Vector3(1100,y,727),
                new Vector3(1350,y,886)
            };
            const int subdivisions = 32;
            var frames = new Vector3[(knots.Length-1)*subdivisions+1];
            frames[0] = knots[0];
            for (int i = 0; i < knots.Length-1; i++)
            for (int j = 1; j <= subdivisions; j++)
            {
                float t = (float)j/subdivisions;
                Vector3 a = knots[Mathf.Max(0,i-1)], b = knots[i], c = knots[i+1], d = knots[Mathf.Min(knots.Length-1,i+2)];
                frames[i*subdivisions+j] = .5f*((2f*b)+(-a+c)*t+(2f*a-5f*b+4f*c-d)*t*t+(-a+3f*b-3f*c+d)*t*t*t);
            }
            var vertices = water.sharedMesh.vertices.Select(water.transform.TransformPoint).ToArray();
            var triangles = water.sharedMesh.triangles;
            foreach (var frame in frames)
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
                if (!Contains(frame+new Vector3(x*8f,0f,z*8f), vertices, triangles))
                { Debug.LogError("CM02-FLIGHT: authored review frame outside water artwork near " + frame); return; }

            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install CM02 flight review");
            try
            {
                var review = Undo.AddComponent<M04Cm02FlightReview>(trial.gameObject);
                review.ConfigureForAuthoring(model,player.transform,view,launch,frames);
                Undo.RecordObject(model,"Hide parked CM02 review"); model.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(model);
                EditorUtility.SetDirty(review); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("CM02-FLIGHT: scene save failed.");
                Undo.CollapseUndoOperations(undo); Selection.activeGameObject=trial.gameObject;
                Debug.Log("CM02-FLIGHT: Play with normal takeoff (Skip Takeoff off); F8 from runway, F9 camera, R reset.",trial);
            }
            catch (Exception ex) { Undo.RevertAllDownToGroup(undo); Debug.LogException(ex); }
        }

        private static bool Contains(Vector3 p, Vector3[] vertices, int[] triangles)
        {
            for(int i=0;i<triangles.Length;i+=3)
            {
                var a=vertices[triangles[i]]; var b=vertices[triangles[i+1]]; var c=vertices[triangles[i+2]];
                if (Mathf.Abs(Cross(a,b,c)) < .00001f) continue;
                float u=Cross(a,b,p),v=Cross(b,c,p),w=Cross(c,a,p);
                if ((u>=-.001f&&v>=-.001f&&w>=-.001f)||(u<=.001f&&v<=.001f&&w<=.001f)) return true;
            }
            return false;
        }
        private static float Cross(Vector3 a,Vector3 b,Vector3 p)=>(b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);
    }
}
