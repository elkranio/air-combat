using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class M04Scramble01Authoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Mission04_BridgeOperation.unity";
        private const string AirfieldGuid = "834d7689a10c43f0b9837327ed03c4a1";
        private const string JackalGuid = "1bbab3c5a3813d34e92e85e9cbd47672";
        private const string InstanceName = "M04 / Dominion airfield";
        private static readonly Vector3 LocalRunway = new Vector3(108.25314f,.052f,-62.500027f);
        private static readonly Vector3 RunwayCenter = new Vector3(650f,.052f,1000f);
        private static readonly Vector3 ZoneCenter = new Vector3(0f,0f,-85f);

        [MenuItem("Air Combat/Missions/M04 - Install SCRAMBLE01 mixed encounter")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var trial = roots.SelectMany(r => r.GetComponentsInChildren<M04ShipTrial>(true)).SingleOrDefault();
            var environment = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var ground = environment ? environment.transform.Find("M04 - LAYOUT02 riverbed")?.GetComponent<MeshCollider>() : null;
            var water = environment ? environment.transform.Find("M04 Water04")?.GetComponent<MeshFilter>() : null;
            var fieldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(AirfieldGuid));
            var jackal = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(JackalGuid));
            if (!trial || !trial.GetComponent<M04AirfieldLaunch>() || !ground || !water || !water.sharedMesh || !water.sharedMesh.isReadable || !fieldPrefab || !jackal)
            { Debug.LogError("SCRAMBLE01: missing installed AIRFIELD01, terrain, water or existing prefabs. Nothing changed."); return; }
            if (trial.GetComponent<M04Scramble>() || roots.Any(r=>r.name==InstanceName))
            { Debug.Log("SCRAMBLE01 already installed or partially present; no duplicate created."); return; }
            var serialized = new SerializedObject(trial);
            var routesProperty = serialized.FindProperty("routes");
            if (routesProperty == null || !routesProperty.isArray || routesProperty.arraySize != 4)
            { Debug.LogError("SCRAMBLE01: expected four SHIP06 routes. No changes."); return; }
            float y = water.transform.position.y;
            var routes = new[] {
                Route(-240f,-90f,90f,65f,0f),
                Route(210f,88f,48f,70f,.33f),
                Route(260f,-242f,125f,70f,.66f)
            };
            var vertices = water.sharedMesh.vertices.Select(water.transform.TransformPoint).ToArray();
            var triangles = water.sharedMesh.triangles;
            foreach (var route in routes)
            {
                int count = Mathf.CeilToInt(route.Length / 2f);
                for (int i=0;i<count;i++)
                {
                    route.Sample(route.Length*i/count,out Vector3 p,out Vector3 f);
                    Vector3 side = Vector3.Cross(Vector3.up,f);
                    for(int a=-1;a<=1;a++) for(int b=-1;b<=1;b++)
                        if(!Contains(p+side*(a*10f)+f*(b*15f),vertices,triangles))
                        { Debug.LogError("SCRAMBLE01: boat path too near bank at " + p); return; }
                }
            }
            Vector3 direction = ZoneCenter - RunwayCenter; direction.y=0f; direction.Normalize();
            Quaternion rotation = Quaternion.LookRotation(direction,Vector3.up);
            Quaternion rootRotation = rotation * Quaternion.Euler(0f,-30f,0f);
            Vector3 rootPosition = RunwayCenter - rootRotation * LocalRunway;
            Undo.IncrementCurrentGroup();
            int undo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Install M04 SCRAMBLE01");
            try
            {
                var field = PrefabUtility.InstantiatePrefab(fieldPrefab,scene) as GameObject;
                if (!field) throw new InvalidOperationException("Could not instantiate enemy airfield.");
                Undo.RegisterCreatedObjectUndo(field,"Create M04 enemy airfield");
                field.name=InstanceName; field.transform.SetPositionAndRotation(rootPosition,rootRotation);
                PrefabUtility.RecordPrefabInstancePropertyModifications(field);
                PrefabUtility.RecordPrefabInstancePropertyModifications(field.transform);
                Physics.SyncTransforms();
                foreach(var renderer in field.GetComponentsInChildren<Renderer>(true))
                {
                    if(!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    Bounds b=renderer.bounds;
                    for(int ix=-1;ix<=1;ix++) for(int iz=-1;iz<=1;iz++)
                        CheckDry(new Vector3(b.center.x+ix*b.extents.x,0f,b.center.z+iz*b.extents.z),ground);
                }
                // All three queued aircraft and their shared ground roll fit the dry runway.
                for(float d=-100f;d<=95f;d+=5f) CheckDry(RunwayCenter+direction*d,ground);
                var marker = new GameObject("M04 / enemy runway center");
                Undo.RegisterCreatedObjectUndo(marker,"Create enemy runway reference");
                marker.transform.SetParent(field.transform,false);
                marker.transform.localPosition=LocalRunway; marker.transform.localRotation=Quaternion.Euler(0f,30f,0f);
                Undo.RecordObject(trial,"Replace ship routes at junction");
                routesProperty.arraySize=routes.Length;
                for(int i=0;i<routes.Length;i++)
                {
                    var dst=routesProperty.GetArrayElementAtIndex(i); var src=routes[i];
                    dst.FindPropertyRelative("center").vector3Value=src.center;
                    dst.FindPropertyRelative("heading").floatValue=src.heading;
                    dst.FindPropertyRelative("halfStraight").floatValue=src.halfStraight;
                    dst.FindPropertyRelative("radius").floatValue=src.radius;
                    dst.FindPropertyRelative("startFraction").floatValue=src.startFraction;
                }
                serialized.ApplyModifiedProperties();
                var scramble=Undo.AddComponent<M04Scramble>(trial.gameObject);
                scramble.ConfigureForAuthoring(jackal,marker.transform);
                EditorUtility.SetDirty(scramble); EditorUtility.SetDirty(trial);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M04 scene save failed.");
                Undo.CollapseUndoOperations(undo); Selection.activeGameObject=field;
                Debug.Log("SCRAMBLE01: three boats and three staged Jackals installed. Tab patrol zone; W launch; R retry.",field);
            }
            catch(Exception ex) { Undo.RevertAllDownToGroup(undo); Debug.LogException(ex); }
            ShipPatrolRoute Route(float x,float z,float heading,float half,float fraction) => new ShipPatrolRoute
            { center=new Vector3(x,y,z),heading=heading,halfStraight=half,radius=23f,startFraction=fraction };
        }
        private static void CheckDry(Vector3 p, MeshCollider ground)
        {
            p.y=150f;
            if(!ground.Raycast(new Ray(p,Vector3.down),out RaycastHit hit,250f) || Mathf.Abs(hit.point.y)>.6f)
                throw new InvalidOperationException("SCRAMBLE01: enemy field footprint not on dry level terrain near " + p);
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
