using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Extend the current M04 scene in place. No rebuild or shared asset mutation.
    internal static class M04Ship07Authoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Mission04_BridgeOperation.unity";
        private const float BridgeZoneRadius = 520f;

        [MenuItem("Air Combat/Missions/M04 - Install SHIP07 bridge encounter")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var trial = roots.SelectMany(r => r.GetComponentsInChildren<M04ShipTrial>(true)).SingleOrDefault();
            var launch = trial ? trial.GetComponent<M04AirfieldLaunch>() : null;
            var scramble = trial ? trial.GetComponent<M04Scramble>() : null;
            var defense = trial ? trial.GetComponent<M04BastionDefense>() : null;
            var environment = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var water = environment ? environment.transform.Find("M04 Water04")?.GetComponent<MeshFilter>() : null;
            if (!trial || !launch || !launch.MapBridge || !scramble || !scramble.MapRunway || !defense ||
                !water || !water.sharedMesh || !water.sharedMesh.isReadable)
            { Debug.LogError("SHIP07: missing installed SCRAMBLE01, BASTION01, bridge or readable water. Nothing changed."); return; }
            var data = new SerializedObject(trial);
            var routes = data.FindProperty("routes");
            if (routes == null || !routes.isArray) { Debug.LogError("SHIP07: missing route array."); return; }
            if (routes.arraySize == 7 && scramble.BridgeWaveEnabled)
            { Debug.Log("SHIP07 / SCRAMBLE02 already installed.", trial); return; }
            if (routes.arraySize != 3 || scramble.BridgeWaveEnabled)
            { Debug.LogError("SHIP07: expected three accepted junction routes and no bridge wave; no overwrite."); return; }
            float y = water.transform.position.y;
            ShipPatrolRoute Route(float x, float z, float fraction) => new ShipPatrolRoute
            { center = new Vector3(x,y,z), heading = 57f, halfStraight = 65f, radius = 23f, startFraction = fraction };
            var extra = new[] { Route(990f,655f,.12f), Route(1190f,785f,.58f),
                Route(1585f,1036f,.29f), Route(1810f,1182f,.81f) };
            var vertices = water.sharedMesh.vertices.Select(water.transform.TransformPoint).ToArray();
            var triangles = water.sharedMesh.triangles;
            // Same footprint check as SCRAMBLE01, plus a no-under-bridge reserve.
            foreach (var route in extra)
            {
                int samples = Mathf.CeilToInt(route.Length / 2f);
                for (int i=0;i<samples;i++)
                {
                    route.Sample(route.Length*i/samples, out Vector3 p, out Vector3 f);
                    Vector3 side = Vector3.Cross(Vector3.up,f);
                    for(int a=-1;a<=1;a++) for(int b=-1;b<=1;b++)
                    {
                        Vector3 q = p+side*(a*10f)+f*(b*15f);
                        if (!Contains(q,vertices,triangles) || Mathf.Abs(launch.MapBridge.InverseTransformPoint(q).x)<40f)
                        { Debug.LogError("SHIP07: invalid water or bridge clearance at " + q, trial); return; }
                    }
                }
            }
            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Install M04 SHIP07 / SCRAMBLE02");
            try
            {
                Undo.RecordObject(trial,"Append bridge boat routes");
                routes.arraySize=7;
                for (int i=0;i<extra.Length;i++)
                {
                    var dst=routes.GetArrayElementAtIndex(i+3); var src=extra[i];
                    dst.FindPropertyRelative("center").vector3Value=src.center;
                    dst.FindPropertyRelative("heading").floatValue=src.heading;
                    dst.FindPropertyRelative("halfStraight").floatValue=src.halfStraight;
                    dst.FindPropertyRelative("radius").floatValue=src.radius;
                    dst.FindPropertyRelative("startFraction").floatValue=src.startFraction;
                }
                data.ApplyModifiedProperties();
                Undo.RecordObject(scramble,"Enable second Jackal scramble");
                scramble.EnableBridgeWave(launch.MapBridge.position,BridgeZoneRadius);
                EditorUtility.SetDirty(scramble); EditorUtility.SetDirty(trial);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M04 scene save failed.");
                Undo.CollapseUndoOperations(undo); Selection.activeGameObject=trial.gameObject;
                Debug.Log("SHIP07: seven boats total, second three-Jackal scramble at bridge. Existing junction, airfields and Bastion unchanged.",trial);
            }
            catch (Exception ex) { Undo.RevertAllDownToGroup(undo); Debug.LogException(ex); }
        }

        private static bool Contains(Vector3 p,Vector3[] vertices,int[] triangles)
        {
            for(int i=0;i<triangles.Length;i+=3)
            {
                var a=vertices[triangles[i]]; var b=vertices[triangles[i+1]]; var c=vertices[triangles[i+2]];
                float u=Cross(a,b,p),v=Cross(b,c,p),w=Cross(c,a,p);
                if((u>=-.001f&&v>=-.001f&&w>=-.001f)||(u<=.001f&&v<=.001f&&w<=.001f)) return true;
            }
            return false;
        }
        private static float Cross(Vector3 a,Vector3 b,Vector3 p)=>(b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);
    }
}
