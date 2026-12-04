using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Decorative figure review. Joint hierarchy is ready for subsequent animation.
    internal static class M04Crew01Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Mission04_BridgeOperation.unity";
        private const string ArtParent = Root + "Art/Environment/Mission04_BridgeOperation";
        private const string Art = ArtParent + "/CREW01";
        private const string PrefabPath = Root + "Prefabs/Environment/CREW01_DominionCrew.prefab";
        private const string ModelPath = Root + "Editor/CREW01_Model.json";
        private const string ReviewName = "CREW01 / visual review";
        private static readonly string[] Names = { "Suit", "Vest", "Boot", "Helmet", "Skin", "Amber", "Visor" };
        private static readonly Color32[] Palette = {
            new Color32(83,92,99,255), new Color32(120,130,130,255), new Color32(43,48,54,255),
            new Color32(172,176,160,255), new Color32(185,145,111,255), new Color32(238,180,51,255), new Color32(48,56,62,255)
        };
        [Serializable] private sealed class Model { public Joint[] joints; public Part[] parts; }
        [Serializable] private sealed class Joint { public string name, parent; public float[] pivot; }
        [Serializable] private sealed class Part { public string name, parent, material; public float[] vertices; public int[] indices; }
        private static Vector3 Vec(float[] a, int i=0) => new Vector3(a[i],a[i+1],a[i+2]);

        [MenuItem("Air Combat/Missions/M04 - Install CREW01 visual review")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var review = roots.SingleOrDefault(r => r.name == ReviewName);
            if (review) { Selection.activeGameObject = review; return; }
            var tank = roots.SingleOrDefault(r => r.name == "TANK01 / visual review");
            var env = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var ground = env ? env.transform.Find("M04 - LAYOUT02 riverbed")?.GetComponent<MeshCollider>() : null;
            if (!tank || !ground) { Debug.LogError("CREW01: install TANK01 first; missing saved tank or terrain."); return; }
            Physics.SyncTransforms();
            Vector3 position = tank.transform.position + tank.transform.right * 5.2f - tank.transform.forward * .5f;
            if (!ground.Raycast(new Ray(position + Vector3.up * 150f, Vector3.down), out RaycastHit hit, 250f) || Mathf.Abs(hit.point.y) > .6f)
            { Debug.LogError("CREW01: review site not on dry terrain."); return; }
            position.y = hit.point.y;
            bool createdArt = false, createdPrefab = false;
            GameObject temporary = null, instance = null;
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!prefab)
                {
                    if (!AssetDatabase.IsValidFolder(ArtParent) || AssetDatabase.IsValidFolder(Art) || AssetDatabase.LoadMainAssetAtPath(PrefabPath))
                        throw new InvalidOperationException("CREW01: unexpected output folder or prefab; no overwrite.");
                    var data = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelPath);
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (!data || !shader) throw new InvalidOperationException("CREW01: missing model or URP Lit.");
                    var model = JsonUtility.FromJson<Model>(data.text);
                    Validate(model);
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(ArtParent, "CREW01"))) throw new InvalidOperationException("CREW01: art folder creation failed.");
                    createdArt = true;
                    temporary = new GameObject("CREW01_DominionCrew");
                    var visual = new GameObject("Visual"); visual.transform.SetParent(temporary.transform,false);
                    var joints = new Dictionary<string,Transform>();
                    var pivots = new Dictionary<string,Vector3>();
                    foreach (var j in model.joints)
                    {
                        var node = new GameObject(j.name).transform;
                        bool root = string.IsNullOrEmpty(j.parent);
                        node.SetParent(root ? visual.transform : joints[j.parent],false);
                        Vector3 pivot = Vec(j.pivot);
                        node.localPosition = pivot - (root ? Vector3.zero : pivots[j.parent]);
                        joints.Add(j.name,node); pivots.Add(j.name,pivot);
                    }
                    var materials = new Dictionary<string,Material>();
                    for (int i=0;i<Names.Length;i++)
                    {
                        var mat = new Material(shader) { name = "CREW01_" + Names[i] };
                        mat.SetColor("_BaseColor",Palette[i]); mat.SetFloat("_Metallic",0f); mat.SetFloat("_Smoothness",.04f);
                        AssetDatabase.CreateAsset(mat,Art+"/"+mat.name+".mat"); materials.Add(Names[i],mat);
                    }
                    foreach (var p in model.parts)
                    {
                        var verts = new Vector3[p.vertices.Length/3];
                        for (int i=0;i<verts.Length;i++) verts[i]=Vec(p.vertices,3*i);
                        var mesh = new Mesh { name = "CREW01_"+p.name, vertices=verts };
                        mesh.SetTriangles(p.indices,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                        AssetDatabase.CreateAsset(mesh,Art+"/"+mesh.name+".asset");
                        var node = new GameObject(p.name,typeof(MeshFilter),typeof(MeshRenderer));
                        node.transform.SetParent(joints[p.parent],false);
                        node.GetComponent<MeshFilter>().sharedMesh=mesh;
                        node.GetComponent<MeshRenderer>().sharedMaterial=materials[p.material];
                    }
                    prefab = PrefabUtility.SaveAsPrefabAsset(temporary,PrefabPath,out bool saved);
                    createdPrefab = AssetDatabase.LoadMainAssetAtPath(PrefabPath) != null;
                    if (!saved || !prefab) throw new InvalidOperationException("CREW01: prefab save failed.");
                    Object.DestroyImmediate(temporary); temporary=null; AssetDatabase.SaveAssets();
                }
                instance=PrefabUtility.InstantiatePrefab(prefab,scene) as GameObject;
                if (!instance) throw new InvalidOperationException("CREW01: instance creation failed.");
                instance.name=ReviewName;
                instance.transform.SetPositionAndRotation(position,Quaternion.LookRotation(-tank.transform.right,Vector3.up));
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                Undo.RegisterCreatedObjectUndo(instance,"CREW01 visual review");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("CREW01: scene save failed.");
                Selection.activeGameObject=instance;
                Debug.Log("CREW01: visual figure beside TANK01. No animation or gameplay yet.",instance);
            }
            catch (Exception ex)
            {
                if (temporary) Object.DestroyImmediate(temporary);
                if (instance) Object.DestroyImmediate(instance);
                if (createdPrefab) AssetDatabase.DeleteAsset(PrefabPath);
                if (createdArt) AssetDatabase.DeleteAsset(Art);
                Debug.LogException(ex);
            }
        }
        private static void Validate(Model m)
        {
            if (m == null || m.joints == null || m.parts == null || m.joints.Length == 0 || m.parts.Length == 0)
                throw new InvalidOperationException("CREW01: missing joints or parts.");
            var names = new HashSet<string>();
            foreach (var j in m.joints)
                if (j == null || string.IsNullOrEmpty(j.name) || (!string.IsNullOrEmpty(j.parent) && !names.Contains(j.parent)) ||
                    !names.Add(j.name) || j.pivot == null || j.pivot.Length != 3 || j.pivot.Any(v=>float.IsNaN(v)||float.IsInfinity(v)))
                    throw new InvalidOperationException("CREW01: invalid joint.");
            var partNames = new HashSet<string>();
            foreach (var p in m.parts)
                if (p == null || string.IsNullOrEmpty(p.name) || !partNames.Add(p.name) || !names.Contains(p.parent) || !Names.Contains(p.material) ||
                    p.vertices == null || p.vertices.Length == 0 || p.vertices.Length % 3 != 0 || p.vertices.Any(v=>float.IsNaN(v)||float.IsInfinity(v)) ||
                    p.indices == null || p.indices.Length == 0 || p.indices.Length % 3 != 0 || p.indices.Any(i=>i<0||i>=p.vertices.Length/3))
                    throw new InvalidOperationException("CREW01: invalid mesh part.");
        }
    }
}
