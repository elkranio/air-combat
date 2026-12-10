using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Optional, idempotent scale references on the installed destruction range.
    // Copy rendering only: no objectives, scripts, physics or changes to source assets.
    public static class WatcherCrashScaleAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        private const string Label = "CRASH01 / ground scale references";
        private const string Art = "Assets/_Project/ArtLab/Generated/";

        [MenuItem("Air Combat/Sandbox/Combat/Watcher crash scale references (CRASH01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("CRASH01: use saved Edit Mode after successful compilation.");
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("CRASH01: save dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("CRASH01: install the existing Watcher destruction range first.");
            var tank = Require<GameObject>("Assets/_Project/Prefabs/Environment/TANK01_DominionPrototype.prefab");
            var house = Require<GameObject>("Assets/_Project/Prefabs/Environment/RuralInfrastructure/RoadHouse.prefab");
            var crown = Require<Mesh>(Art+"TreeCrown.asset");
            var bark = Require<Material>(Art+"Bark.mat");
            var leaf = new[] {Require<Material>(Art+"Foliage_0.mat"),Require<Material>(Art+"Foliage_1.mat"),Require<Material>(Art+"Foliage_2.mat")};
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            foreach (var existing in scene.GetRootGameObjects())
                if (existing.name == Label) { Debug.Log("CRASH01: scale references already installed."); return; }
            var root = new GameObject(Label);
            SceneManager.MoveGameObjectToScene(root,scene);
            try
            {
                // Groups near the three patrol areas; reference model sizes are unmodified.
                Vector3[] centers = {new Vector3(0f,0f,-112f),new Vector3(-105f,0f,18f),new Vector3(105f,0f,123f)};
                for (int i=0;i<centers.Length;i++)
                {
                    var group = new GameObject("Scale group " + (i+1)).transform;
                    group.SetParent(root.transform,false); group.position = centers[i];
                    PlaceVisual(tank,group,new Vector3(-10f,0f,-8f),25f+i*47f);
                    PlaceVisual(house,group,new Vector3(14f,0f,9f),i*30f);
                    Tree(group,new Vector3(-13f,0f,13f),7f,crown,bark,leaf[0]);
                    Tree(group,new Vector3(-6f,0f,19f),9f,crown,bark,leaf[1]);
                    Tree(group,new Vector3(3f,0f,17f),11f,crown,bark,leaf[2]);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("CRASH01: range save failed.");
                Selection.activeGameObject = root;
                Debug.Log("CRASH01: 3 visual scale groups installed; no colliders or gameplay scripts.");
            }
            catch
            {
                if (root) Object.DestroyImmediate(root);
                throw;
            }
        }
        private static T Require<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!a) throw new InvalidOperationException("CRASH01: missing " + path);
            return a;
        }
        private static void PlaceVisual(GameObject prefab, Transform parent, Vector3 position, float yaw)
        {
            var root = CopyVisual(prefab.transform,parent);
            root.localPosition = position;
            root.localRotation = Quaternion.Euler(0f,yaw,0f)*prefab.transform.localRotation;
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("CRASH01: no visual meshes on " + prefab.name);
            float bottom = float.PositiveInfinity;
            foreach (var r in renderers) bottom = Mathf.Min(bottom,r.bounds.min.y);
            root.position += Vector3.up*(-bottom);
        }
        private static Transform CopyVisual(Transform source, Transform parent)
        {
            var go = new GameObject(source.name);
            go.transform.SetParent(parent,false);
            go.transform.localPosition = source.localPosition;
            go.transform.localRotation = source.localRotation;
            go.transform.localScale = source.localScale;
            if (source.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh &&
                source.TryGetComponent<MeshRenderer>(out var mr) && mr.enabled)
            {
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mr.sharedMaterials;
                r.shadowCastingMode = mr.shadowCastingMode; r.receiveShadows = mr.receiveShadows;
            }
            foreach (Transform child in source)
                if (child.gameObject.activeSelf) CopyVisual(child,go.transform);
            return go.transform;
        }
        private static void Tree(Transform parent, Vector3 position, float height, Mesh crown, Material bark, Material leaves)
        {
            // Reuse project crown mesh/materials. Height bands are illustrative
            // test references (7/9/11 units), not a claim about mission forest placement.
            var root = new GameObject("Tree / " + height + " units").transform;
            root.SetParent(parent,false); root.localPosition = position;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk"; trunk.transform.SetParent(root,false);
            trunk.transform.localPosition = Vector3.up*(height*.22f);
            trunk.transform.localScale = new Vector3(height*.085f,height*.22f,height*.085f);
            Object.DestroyImmediate(trunk.GetComponent<Collider>());
            trunk.GetComponent<MeshRenderer>().sharedMaterial = bark;
            var canopy = new GameObject("Crown"); canopy.transform.SetParent(root,false);
            canopy.AddComponent<MeshFilter>().sharedMesh = crown;
            canopy.AddComponent<MeshRenderer>().sharedMaterial = leaves;
            Bounds b = crown.bounds;
            Vector3 scale = new Vector3(height*.64f/Mathf.Max(.01f,b.size.x),height*.74f/Mathf.Max(.01f,b.size.y),height*.64f/Mathf.Max(.01f,b.size.z));
            canopy.transform.localScale = scale;
            canopy.transform.localPosition = Vector3.up*(height*.63f)-Vector3.Scale(b.center,scale);
        }
    }
}
