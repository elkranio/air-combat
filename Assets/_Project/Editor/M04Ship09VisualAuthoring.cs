using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Art-only hierarchy revision. No targeting, firing, physics or encounter changes.
    internal static class M04Ship09VisualAuthoring
    {
        private const string BoatPath = "Assets/_Project/Prefabs/Environment/SHIP01_PatrolBoat.prefab";
        private const string GroupName = "SHIP02 armament visual";
        private const string PivotName = "Defensive swivel";

        [MenuItem("Air Combat/Missions/M04 - Apply SHIP09 aft swivel visual")]
        private static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoatPath);
            if (!prefab) { Debug.LogError("SHIP09: missing saved patrol boat prefab."); return; }
            GameObject contents = null;
            try
            {
                contents = PrefabUtility.LoadPrefabContents(BoatPath);
                var group = contents.transform.Find(GroupName);
                if (!group) throw new InvalidOperationException("SHIP09: missing SHIP02 visual group.");
                if (group.Find(PivotName))
                { Debug.Log("SHIP09 already installed.", prefab); Selection.activeObject = prefab; return; }

                // Check the accepted visual layout before touching the prefab.
                var left = RequireMesh(group, "Defensive display L");
                var right = RequireMesh(group, "Defensive display R");
                var rackL = RequireMesh(group, "Defensive rack L");
                var rackR = RequireMesh(group, "Defensive rack R");
                RequireMesh(group, "Mantis vertical L/Vertical tube visual");
                RequireMesh(group, "Mantis vertical R/Vertical tube visual");
                var materials = rackR.GetComponent<MeshRenderer>().sharedMaterials;
                if (materials.Length < 2 || !materials[0] || !materials[1])
                    throw new InvalidOperationException("SHIP09: expected existing rack materials.");
                var baseNode = Child(group, "Defensive swivel base", new Vector3(0f,2.7f,-5.55f));
                Disc(baseNode, "Fixed pedestal", new Vector3(0f,.16f,0f), new Vector3(4.5f,.16f,4.5f), materials[1]);
                var swivel = Child(group, PivotName, new Vector3(0f,3.02f,-5.55f));
                Disc(swivel, "Rotating deck", new Vector3(0f,.12f,0f), new Vector3(4.9f,.12f,4.9f), materials[0]);

                // Reuse the authored mesh/material assets and existing object names.
                // Compact the display props for a clear common silhouette. +Z is
                // the default artistic facing. The pivot itself has unit scale.
                Place(rackL, swivel, new Vector3(-.32f,.24f,0f), rackL.localRotation, rackL.localScale * .85f);
                Place(rackR, swivel, new Vector3(.32f,.24f,0f), rackR.localRotation, rackR.localScale * .85f);
                Place(left, swivel, new Vector3(-1.38f,1.43f,.02f), Quaternion.Euler(-10f,0f,0f), left.localScale * .9f);
                Place(right, swivel, new Vector3(1.38f,1.43f,.02f), Quaternion.Euler(-10f,0f,0f), right.localScale * .9f);

                if (swivel.GetComponentsInChildren<Collider>(true).Length != 0 ||
                    swivel.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                    throw new InvalidOperationException("SHIP09: swivel must remain decorative.");
                PrefabUtility.SaveAsPrefabAsset(contents, BoatPath, out bool saved);
                if (!saved) throw new InvalidOperationException("SHIP09: prefab save failed.");
                AssetDatabase.SaveAssets();
                Selection.activeObject = prefab;
                Debug.Log("SHIP09: existing prefab updated; inspect Defensive swivel in Prefab Mode. Reset local Y rotation after visual testing.", prefab);
            }
            catch (Exception ex) { Debug.LogException(ex); }
            finally { if (contents) PrefabUtility.UnloadPrefabContents(contents); }
        }

        private static Transform RequireMesh(Transform parent, string path)
        {
            var node = parent.Find(path);
            var filter = node ? node.GetComponent<MeshFilter>() : null;
            if (!filter || !filter.sharedMesh || !node.GetComponent<MeshRenderer>())
                throw new InvalidOperationException("SHIP09: missing visual " + path);
            return node;
        }

        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false); t.localPosition = position;
            return t;
        }

        private static void Place(Transform t, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            t.SetParent(parent, false);
            t.localPosition = position; t.localRotation = rotation; t.localScale = scale;
        }

        private static void Disc(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            // Unity's built-in primitive mesh only. No generated asset, collider,
            // runtime behavior or new material; existing prefab owns the node.
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            try
            {
                var mesh = primitive.GetComponent<MeshFilter>().sharedMesh;
                if (!mesh) throw new InvalidOperationException("SHIP09: missing built-in cylinder mesh.");
                var node = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                var t = node.transform;
                t.SetParent(parent, false); t.localPosition = position; t.localScale = scale;
                node.GetComponent<MeshFilter>().sharedMesh = mesh;
                node.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            finally { Object.DestroyImmediate(primitive); }
        }
    }
}
