using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // SHIP02 is a visual revision of the existing saved SHIP01 prefab.
    // No scene regeneration, gameplay components or changes to the Mantis asset.
    internal static class M04Ship02Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string BoatPath = Root + "Prefabs/Environment/SHIP01_PatrolBoat.prefab";
        private const string MantisPath = Root + "Prefabs/Ground/AA02_Mantis_Rocket.prefab";
        private const string Art = Root + "Art/Environment/Dominion/SHIP01/";
        private const string Marker = "SHIP02 armament visual";

        [MenuItem("Air Combat/Missions/M04 - Apply SHIP02 armament visual")]
        private static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var boat = AssetDatabase.LoadAssetAtPath<GameObject>(BoatPath);
            var mantis = AssetDatabase.LoadAssetAtPath<GameObject>(MantisPath);
            if (boat == null || mantis == null)
            { Debug.LogError("SHIP02: expected SHIP01 and Mantis prefabs; nothing changed."); return; }
            if (boat.transform.Find(Marker) != null)
            { Selection.activeObject = boat; Debug.Log("SHIP02 already applied."); return; }

            var created = new List<string>();
            GameObject contents = null;
            bool saved = false;
            try
            {
                var launcher = mantis.transform.Find("Launcher");
                if (launcher == null || launcher.Find("LaunchSocket") == null)
                    throw new InvalidOperationException("Mantis Launcher / LaunchSocket missing.");
                var bounds = VisualBounds(launcher);
                if (bounds.size.x <= 0f || bounds.size.y <= 0f || bounds.size.z <= 0f)
                    throw new InvalidOperationException("Mantis launcher bounds invalid.");
                var armor = Material("Armor"); var dark = Material("Dark");
                var pale = Material("Pale"); var steel = Material("Steel"); var red = Material("Red");
                contents = PrefabUtility.LoadPrefabContents(BoatPath);
                var root = contents.transform;
                string[] oldNames = { "Forward pod L", "Forward pod R", "Aft pod L", "Aft pod R" };
                foreach (string name in oldNames)
                    if (root.Find(name) == null || root.Find(name).GetComponent<MeshFilter>() == null)
                        throw new InvalidOperationException("Expected SHIP01 child missing: " + name);
                if (root.Find("Forward platform") == null || root.Find("Aft platform") == null)
                    throw new InvalidOperationException("Expected SHIP01 platforms missing.");

                // Shared, deliberately fictional display geometry. The original four
                // SHIP01 mesh assets remain untouched until the visual is accepted.
                var missile = SaveNewMesh(BuildMissile(), "SHIP02_DefensiveDisplay", created);
                var cradle = SaveNewMesh(BuildCradle(), "SHIP02_Cradle", created);
                foreach (string name in oldNames) Object.DestroyImmediate(root.Find(name).gameObject);
                var group = Child(root, Marker, Vector3.zero);
                foreach (int side in new[] { -1, 1 })
                {
                    string suffix = side < 0 ? "L" : "R";
                    // Keep the actual Mantis geometry and material assignments.
                    // The launcher base is seated on the existing forward platform.
                    var mount = Child(group, "Mantis vertical " + suffix,
                        new Vector3(side * 1.1f, 2.7f, 4.3f));
                    float scale = Mathf.Min(2.04f / bounds.size.x, 3.45f / bounds.size.z, 3.85f / bounds.size.y);
                    var sourceSpace = Child(mount, "Mantis visual", new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale);
                    sourceSpace.localScale = Vector3.one * scale;
                    foreach (Transform child in launcher) CopyRenderTree(child, sourceSpace);

                    // Two exposed, long display rockets, with their bases inboard and
                    // their silhouettes extending to the sides of the wheelhouse.
                    var rear = Child(group, "Defensive rack " + suffix, new Vector3(side * 1.42f, 2.7f, -5.1f));
                    rear.localRotation = Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f);
                    AddMesh(rear, cradle, new[] { armor, dark });
                    var round = Child(group, "Defensive display " + suffix, new Vector3(side * 2.38f, 3.95f, -5.08f));
                    round.localRotation = Quaternion.Euler(-10f, side * 15f, 0f);
                    AddMesh(round, missile, new[] { pale, dark, steel, red });
                }
                if (group.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                    group.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new InvalidOperationException("SHIP02 must remain visual only.");
                PrefabUtility.SaveAsPrefabAsset(contents, BoatPath, out saved);
                if (!saved) throw new InvalidOperationException("SHIP02 prefab save failed.");
                AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(BoatPath);
                Debug.Log("SHIP02 applied to existing prefab; M04 instance inherits it. Inspect the saved scene in Play Mode.");
            }
            catch (Exception ex)
            {
                if (!saved) foreach (string path in created) AssetDatabase.DeleteAsset(path);
                Debug.LogException(ex);
            }
            finally { if (contents != null) PrefabUtility.UnloadPrefabContents(contents); }
        }

        private static Material Material(string name)
        {
            var value = AssetDatabase.LoadAssetAtPath<Material>(Art + "SHIP01_" + name + ".mat");
            if (value == null) throw new InvalidOperationException("Missing SHIP01 material: " + name);
            return value;
        }

        private static Mesh SaveNewMesh(Mesh mesh, string name, List<string> created)
        {
            string path = Art + name + ".asset";
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            { Object.DestroyImmediate(mesh); throw new InvalidOperationException("Refusing to overwrite " + path); }
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            created.Add(path);
            return mesh;
        }

        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false); t.localPosition = position;
            return t;
        }

        private static void AddMesh(Transform node, Mesh mesh, Material[] materials)
        {
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
        }

        private static Bounds VisualBounds(Transform source)
        {
            bool found = false;
            Bounds result = default;
            foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.GetComponent<MeshRenderer>() == null) continue;
                var b = filter.sharedMesh.bounds;
                var matrix = source.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            var p = matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(x,y,z)));
                            if (!found) { result = new Bounds(p, Vector3.zero); found = true; }
                            else result.Encapsulate(p);
                        }
            }
            if (!found) throw new InvalidOperationException("No Mantis visual meshes found.");
            return result;
        }

        private static void CopyRenderTree(Transform source, Transform parent)
        {
            var node = Child(parent, source.name, source.localPosition);
            node.localRotation = source.localRotation; node.localScale = source.localScale;
            node.gameObject.SetActive(source.gameObject.activeSelf);
            var filter = source.GetComponent<MeshFilter>(); var renderer = source.GetComponent<MeshRenderer>();
            if (filter != null && renderer != null && filter.sharedMesh != null)
            {
                AddMesh(node, filter.sharedMesh, renderer.sharedMaterials);
                var target = node.GetComponent<MeshRenderer>();
                target.enabled = renderer.enabled;
                target.shadowCastingMode = renderer.shadowCastingMode;
                target.receiveShadows = renderer.receiveShadows;
            }
            foreach (Transform child in source) CopyRenderTree(child, node);
        }

        private static Mesh BuildMissile()
        {
            var m = new Facets(4);
            // Flat-shaded, high contrast display prop; dimensions in game units only.
            m.Section(-2.28f, .29f, -1.91f, .44f, 1);
            m.Section(-1.91f, .44f, -1.60f, .47f, 2);
            m.Section(-1.60f, .47f, .95f, .47f, 0);
            m.Section(.95f, .47f, 1.14f, .47f, 3);
            m.Section(1.14f, .47f, 1.56f, .39f, 0);
            m.Section(1.56f, .39f, 2.30f, .06f, 1);
            m.Cap(-2.28f, .29f, false, 1); m.Cap(2.30f, .06f, true, 1);
            for (int i = 0; i < 4; i++)
            {
                var rotation = Quaternion.AngleAxis(i * 90f, Vector3.forward);
                m.Fin(rotation, -1.88f, -1.17f, .72f, 2);
                m.Fin(rotation, .24f, .88f, .62f, 2);
            }
            return m.Finish();
        }

        private static Mesh BuildCradle()
        {
            var m = new Facets(2);
            m.Box(new Vector3(0f,.12f,0f), new Vector3(1.12f,.24f,2.1f), Quaternion.identity, 1);
            // X-positive bracket; the other rack is rotated 180 degrees.
            for (int i = -1; i <= 1; i += 2)
            {
                float z = i * .72f;
                m.Box(new Vector3(.43f,.43f,z), new Vector3(1.36f,.42f,.52f), Quaternion.Euler(0f,0f,33f), 0);
                m.Box(new Vector3(.93f,.74f,z), new Vector3(.68f,.44f,.56f), Quaternion.identity, 1);
            }
            return m.Finish();
        }

        private sealed class Facets
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] indices;
            public Facets(int materials)
            {
                indices = new List<int>[materials];
                for (int i = 0; i < materials; i++) indices[i] = new List<int>();
            }
            private void Face(int material, Vector3 normal, params Vector3[] polygon)
            {
                bool flip = Vector3.Dot(Vector3.Cross(polygon[1]-polygon[0], polygon[2]-polygon[0]), normal) < 0f;
                int start = vertices.Count; vertices.AddRange(polygon);
                for (int i = 1; i < polygon.Length-1; i++)
                {
                    indices[material].Add(start);
                    indices[material].Add(start + (flip ? i+1 : i));
                    indices[material].Add(start + (flip ? i : i+1));
                }
            }
            private static Vector3 Ring(int i, float radius, float z)
            {
                float a = i * Mathf.PI / 4f;
                return new Vector3(Mathf.Cos(a)*radius, Mathf.Sin(a)*radius, z);
            }
            public void Section(float z0, float r0, float z1, float r1, int material)
            {
                for (int i = 0; i < 8; i++)
                    Face(material, Ring(i,1,0)+Ring(i+1,1,0), Ring(i,r0,z0), Ring(i+1,r0,z0), Ring(i+1,r1,z1), Ring(i,r1,z1));
            }
            public void Cap(float z, float r, bool forward, int material)
            {
                var p = new Vector3[8]; for (int i = 0; i < 8; i++) p[i] = Ring(i,r,z);
                Face(material, forward ? Vector3.forward : Vector3.back, p);
            }
            public void Box(Vector3 center, Vector3 size, Quaternion rotation, int material)
            {
                Vector3 P(float x, float y, float z) => center + rotation * Vector3.Scale(size*.5f, new Vector3(x,y,z));
                Face(material,rotation*Vector3.right,P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1));
                Face(material,rotation*Vector3.left,P(-1,-1,-1),P(-1,1,-1),P(-1,1,1),P(-1,-1,1));
                Face(material,rotation*Vector3.up,P(-1,1,-1),P(1,1,-1),P(1,1,1),P(-1,1,1));
                Face(material,rotation*Vector3.down,P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1));
                Face(material,rotation*Vector3.forward,P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1));
                Face(material,rotation*Vector3.back,P(-1,-1,-1),P(1,-1,-1),P(1,1,-1),P(-1,1,-1));
            }
            public void Fin(Quaternion rotation, float rear, float front, float radius, int material)
            {
                var a = new[] { new Vector3(.38f,0,rear), new Vector3(radius,0,rear+.08f), new Vector3(radius,0,rear+.29f), new Vector3(.38f,0,front) };
                var p = new Vector3[4]; var q = new Vector3[4];
                for (int i=0;i<4;i++) { p[i]=rotation*(a[i]+Vector3.up*.055f); q[i]=rotation*(a[i]-Vector3.up*.055f); }
                Face(material,rotation*Vector3.up,p); Face(material,rotation*Vector3.down,q);
                var center=(p[0]+p[1]+p[2]+p[3])*.25f;
                for (int i=0;i<4;i++) { int j=(i+1)%4; Face(material,(p[i]+p[j])*.5f-center,p[i],p[j],q[j],q[i]); }
            }
            public Mesh Finish()
            {
                var mesh = new Mesh(); mesh.SetVertices(vertices); mesh.subMeshCount = indices.Length;
                for (int i=0;i<indices.Length;i++) mesh.SetTriangles(indices[i],i,false);
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
            }
        }
    }
}
