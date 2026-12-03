using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // SHIP04: two readable fictional vertical tube props, visual only.
    internal static class M04Ship04Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string BoatPath = Root + "Prefabs/Environment/SHIP01_PatrolBoat.prefab";
        private const string Art = Root + "Art/Environment/Dominion/SHIP01/";
        private const string GroupName = "SHIP02 armament visual";
        private const string Marker = "SHIP04 twin tubes";
        private const string MeshPath = Art + "SHIP04_VerticalTube.asset";

        [MenuItem("Air Combat/Missions/M04 - Apply SHIP04 twin tubes")]
        private static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BoatPath);
            var groupAsset = asset != null ? asset.transform.Find(GroupName) : null;
            if (groupAsset == null || groupAsset.Find("SHIP03 visual proportions") == null)
            { Debug.LogError("SHIP04: apply SHIP03 first; nothing changed."); return; }
            if (groupAsset.Find(Marker) != null)
            { Selection.activeObject = asset; Debug.Log("SHIP04 already applied."); return; }
            if (AssetDatabase.LoadMainAssetAtPath(MeshPath) != null)
            { Debug.LogError("SHIP04: refusing to overwrite existing tube mesh."); return; }

            GameObject contents = null;
            Mesh mesh = null;
            bool saved = false;
            try
            {
                var materials = new[] { Material("Armor"), Material("Dark"), Material("Steel"), Material("Hull") };
                contents = PrefabUtility.LoadPrefabContents(BoatPath);
                var root = contents.transform;
                var group = Required(root, GroupName);
                var platform = Required(root, "Forward platform");
                var platformFilter = platform.GetComponent<MeshFilter>();
                if (platformFilter == null || platformFilter.sharedMesh == null)
                    throw new InvalidOperationException("SHIP04: missing common forward platform.");
                var left = Required(group, "Mantis vertical L");
                var right = Required(group, "Mantis vertical R");
                var oldLeft = Required(left, "Mantis visual");
                var oldRight = Required(right, "Mantis visual");
                foreach (var mount in new[] { left, right })
                    if (mount.childCount != 1 || mount.GetComponent<MeshFilter>() != null || mount.GetComponent<MeshRenderer>() != null)
                        throw new InvalidOperationException("SHIP04: unexpected mount contents: " + mount.name);

                mesh = BuildTube();
                mesh.name = "SHIP04_VerticalTube";
                AssetDatabase.CreateAsset(mesh, MeshPath);
                // Keep the existing common armored platform and mount transforms.
                // Only replace the two SHIP03 Mantis visual subtrees.
                Object.DestroyImmediate(oldLeft.gameObject);
                Object.DestroyImmediate(oldRight.gameObject);
                InstallTube(left, -1.20f, mesh, materials);
                InstallTube(right, 1.20f, mesh, materials);
                new GameObject(Marker).transform.SetParent(group, false);
                PrefabUtility.SaveAsPrefabAsset(contents, BoatPath, out saved);
                if (!saved) throw new InvalidOperationException("SHIP04 prefab save failed.");
                AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(BoatPath);
                Debug.Log("SHIP04 applied: two separate vertical tube props on the original forward platform. Rear, wheelhouse, hull and scene placement unchanged.");
            }
            catch (Exception ex)
            {
                if (!saved && mesh != null)
                {
                    if (AssetDatabase.Contains(mesh)) AssetDatabase.DeleteAsset(MeshPath);
                    else Object.DestroyImmediate(mesh);
                }
                Debug.LogException(ex);
            }
            finally { if (contents != null) PrefabUtility.UnloadPrefabContents(contents); }
        }

        private static Transform Required(Transform parent, string path)
        {
            var node = parent.Find(path);
            if (node == null) throw new InvalidOperationException("SHIP04 missing child: " + path);
            return node;
        }

        private static Material Material(string suffix)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Art + "SHIP01_" + suffix + ".mat");
            if (mat == null) throw new InvalidOperationException("SHIP04 missing material: " + suffix);
            return mat;
        }

        private static void InstallTube(Transform mount, float x, Mesh mesh, Material[] materials)
        {
            var pos = mount.localPosition; pos.x = x; mount.localPosition = pos;
            var prop = new GameObject("Vertical tube visual", typeof(MeshFilter), typeof(MeshRenderer));
            prop.transform.SetParent(mount, false);
            prop.GetComponent<MeshFilter>().sharedMesh = mesh;
            prop.GetComponent<MeshRenderer>().sharedMaterials = materials;
        }

        private static Mesh BuildTube()
        {
            var m = new Facets();
            // Deliberately exaggerated low-poly silhouette and dark inset top.
            // All dimensions are game-art units, not a physical launcher design.
            m.Cap(0f, .95f, Vector3.down, 1);
            m.Band(0f, .95f, .24f, .95f, 3);
            m.Band(.24f, .95f, .39f, .76f, 3);
            m.Band(.39f, .76f, 2.48f, .76f, 0);
            m.Band(2.48f, .76f, 2.60f, .88f, 3);
            m.Band(2.60f, .88f, 2.93f, .88f, 0);
            m.Band(2.93f, .88f, 3.02f, .84f, 2);
            m.Rim(3.02f, .84f, .65f, 2);
            m.Band(2.73f, .65f, 3.02f, .65f, 1, true);
            m.Cap(2.73f, .65f, Vector3.up, 1);
            return m.Finish();
        }

        private sealed class Facets
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] indices = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };

            private static Vector3 Point(int i, float y, float radius)
            {
                float angle = (i + .5f) * Mathf.PI / 4f;
                return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            }

            private void Face(int material, Vector3 normal, params Vector3[] polygon)
            {
                bool flip = Vector3.Dot(Vector3.Cross(polygon[1] - polygon[0], polygon[2] - polygon[0]), normal) < 0f;
                int start = vertices.Count;
                vertices.AddRange(polygon);
                for (int i = 1; i < polygon.Length - 1; i++)
                {
                    indices[material].Add(start);
                    indices[material].Add(start + (flip ? i + 1 : i));
                    indices[material].Add(start + (flip ? i : i + 1));
                }
            }

            public void Band(float y0, float r0, float y1, float r1, int material, bool inward = false)
            {
                for (int i = 0; i < 8; i++)
                {
                    var normal = Point(i, 0f, 1f) + Point(i + 1, 0f, 1f);
                    Face(material, inward ? -normal : normal, Point(i, y0, r0), Point(i + 1, y0, r0),
                        Point(i + 1, y1, r1), Point(i, y1, r1));
                }
            }

            public void Rim(float y, float outer, float inner, int material)
            {
                for (int i = 0; i < 8; i++)
                    Face(material, Vector3.up, Point(i, y, outer), Point(i + 1, y, outer),
                        Point(i + 1, y, inner), Point(i, y, inner));
            }

            public void Cap(float y, float radius, Vector3 normal, int material)
            {
                var polygon = new Vector3[8];
                for (int i = 0; i < polygon.Length; i++) polygon[i] = Point(i, y, radius);
                Face(material, normal, polygon);
            }

            public Mesh Finish()
            {
                var mesh = new Mesh(); mesh.SetVertices(vertices); mesh.subMeshCount = indices.Length;
                for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i, false);
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
            }
        }
    }
}
