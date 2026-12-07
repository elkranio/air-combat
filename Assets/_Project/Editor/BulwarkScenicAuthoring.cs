using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Separate cosmetic review; never modifies or rebakes the accepted Bulwark art.
    public static class BulwarkScenicAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/BulwarkScenicSandbox.unity";

        [MenuItem("Air Combat/Sandbox/Art/Bulwark/Bulwark scenic motion review (C04b)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("C04b: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("C04b: save or discard dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("C04b: refusing to overwrite an unimported scene.");
            var prefab = Require<GameObject>(Root + "Prefabs/Environment/Bulwark.prefab");
            foreach (var component in prefab.GetComponentsInChildren<Component>(true))
                if (!(component is Transform) && !(component is MeshFilter) && !(component is MeshRenderer))
                    throw new InvalidOperationException("C04b: expected a render-only Bulwark prefab.");
            var sourceBarrels = prefab.transform.Find("TurretYaw/GunPitch/BarrelCluster");
            if (!sourceBarrels || !sourceBarrels.GetComponent<MeshFilter>() || !sourceBarrels.GetComponent<MeshFilter>().sharedMesh)
                throw new InvalidOperationException("C04b: accepted decorative hierarchy missing.");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!sourceCamera) throw new InvalidOperationException("C04b: missing production camera.");
            var lighting = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var groundPaint = Require<Material>(Root + "Art/Environment/Trident/SAM03_Sentinel/SAM03_BaseDeck.mat");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lighting, scene);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "C04b / neutral ground";
            ground.transform.position = new Vector3(0f, -.05f, 0f);
            ground.transform.localScale = new Vector3(40f, 1f, 40f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundPaint;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var turret = model.transform.Find("TurretYaw");
            var pitch = turret.Find("GunPitch");
            var barrels = pitch.Find("BarrelCluster");
            var cameraObject = new GameObject("C04b / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.orthographic = true;
            var preview = new GameObject("C04b / scenic motion controls").AddComponent<BulwarkScenicPreview>();
            preview.Configure(camera, model.transform, turret, pitch, barrels);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("C04b: review scene save failed.");
            Selection.activeGameObject = model;
            Debug.Log("C04b: saved independent scenic review. Play, F6/F7, Space/arrows, R/F12.");
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("C04b: missing asset " + path);
            return asset;
        }
    }
}
