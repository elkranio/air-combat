using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Lynx02Study
{
    // Review-only, editor-baked planar paint. Nothing is written to production aircraft.
    public static class LynxLiveryAuthoring
    {
        const string Root = "Assets/Experiments/Lynx02";
        const string Paint = Root + "/Generated/Livery01/";
        const string Art = "Assets/_Project/Art/Aircraft/PF02_Lynx/";
        const string ScenePath = "Assets/_Project/Scenes/Sandboxes/LynxLiverySandbox.unity";
        const string ReviewRoot = "LIVERY01 / generated comparison";
        static readonly string[] Slots = { "Hull", "Wing", "Dark", "Glass", "Mark" };
        [Serializable] sealed class Part { public string slot; public float[] vertices; }
        [Serializable] sealed class Airframe { public string name; public Part[] parts; }
        [Serializable] sealed class Layer { public string color; public bool mirror; public Vector2[] points; }
        [Serializable] sealed class Design { public string name, baseColor; public Layer[] layers; }
        [Serializable] sealed class Designs { public Design[] designs; }

        [MenuItem("Air Combat/Authoring/Phase 01/Lynx livery comparison")]
        public static void Install() => InstallPass(3);

        // Keep the previous paint study reproducible without overwriting its textures.
        public static void InstallFirstPass() => InstallPass(1);
        public static void InstallSecondPass() => InstallPass(2);

        private static void InstallPass(int pass)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("LIVERY01: use saved Edit Mode after successful compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("LIVERY01: save dirty scenes first.");
            var frame = JsonUtility.FromJson<Airframe>(Require<TextAsset>(Root + "/Models/L5_Vandal.json").text);
            string paintFile = $"Livery{pass:00}_Paint.json";
            var expectedNames = pass == 3 ? new[] { "RaptorA2", "RaptorA3", "SentinelC2" } :
                pass == 2 ? new[] { "Raptor", "Interceptor", "Sentinel" } : new[] { "Spearhead", "Vanguard", "Falcon" };
            var designs = JsonUtility.FromJson<Designs>(Require<TextAsset>(Root + "/Source/" + paintFile).text).designs;
            if (frame == null || frame.name != "L5_Vandal" || frame.parts == null || frame.parts.Length != 5 || designs == null || designs.Length != 3 ||
                !designs.Select(d => d.name).SequenceEqual(expectedNames)) throw new Exception("LIVERY01: invalid input.");
            var vertices = Slots.Select(s => ReadVertices(frame.parts.Single(p => p.slot == s))).ToArray();
            var all = vertices.SelectMany(v => v).ToArray();
            var bounds = new Bounds(all[0], Vector3.zero);
            foreach (var v in all) bounds.Encapsulate(v);
            var originals = Slots.Select(s => Require<Material>(Art + "PF02_" + s + ".mat")).ToArray();
            var sourceCamera = Require<GameObject>("Assets/_Project/Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!sourceCamera) throw new Exception("LIVERY01: shared camera missing.");
            var lighting = Require<GameObject>("Assets/_Project/Prefabs/Environment/CombatLightingRig.prefab");
            var floor = Require<Material>("Assets/_Project/Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            foreach (var d in designs) Validate(d);
            Design baseline = pass == 3 ? JsonUtility.FromJson<Designs>(
                Require<TextAsset>(Root + "/Source/Livery02_Paint.json").text).designs.Single(d => d.name == "Raptor") : null;
            if (baseline != null) Validate(baseline);
            if (!AssetDatabase.IsValidFolder(Root + "/Generated")) AssetDatabase.CreateFolder(Root, "Generated");
            if (!AssetDatabase.IsValidFolder(Paint.TrimEnd('/'))) AssetDatabase.CreateFolder(Root + "/Generated", "Livery01");
            var meshes = new Mesh[5];
            for (int i = 0; i < 5; i++) meshes[i] = BakeMesh(Slots[i], vertices[i], bounds);
            var painted = designs.Select(d => BakeMaterial(originals[0], d.name, BakeTexture(d, bounds))).ToArray();
            var baselinePaint = baseline != null ? BakeMaterial(originals[0], baseline.name, BakeTexture(baseline, bounds)) : null;
            var green = BakeMaterial(floor, "Meadow", null);
            SetColor(green, new Color32(145, 170, 98, 255));
            EditorUtility.SetDirty(green);
            var gray = BakeMaterial(floor, "NeutralGray", null);
            SetColor(gray, new Color32(135, 140, 142, 255));
            EditorUtility.SetDirty(gray);
            AssetDatabase.SaveAssets();

            bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            if (!exists) RefuseUnimported(ScenePath);
            var scene = exists ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (exists)
            {
                var roots = scene.GetRootGameObjects().Where(o => o.name == ReviewRoot).ToArray();
                if (roots.Length != 1) throw new InvalidOperationException("LIVERY01: owned comparison root missing or ambiguous; refusing to overwrite.");
                Object.DestroyImmediate(roots[0]); // Explicit rebuild of only this generated review root.
            }
            var root = new GameObject(ReviewRoot);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(lighting, scene);
            rig.transform.SetParent(root.transform, true);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Review ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localPosition = new Vector3(0, -2f, 0);
            ground.transform.localScale = new Vector3(36f, 1, 36f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            var groundRenderer = ground.GetComponent<MeshRenderer>();
            groundRenderer.sharedMaterial = green;
            var displays = new Transform[4];
            var names = pass == 3 ? new[] { "A / Raptor", "A2 / refined", "A3 / aggressive", "C2 / Sentinel" } :
                new[] { "L5 / original", "A / " + expectedNames[0], "B / " + expectedNames[1], "C / " + expectedNames[2] };
            for (int i = 0; i < 4; i++)
            {
                var model = new GameObject(names[i]);
                model.transform.SetParent(root.transform, false);
                model.transform.localPosition = new Vector3((i - 1.5f) * 22f, 0, 0);
                displays[i] = model.transform;
                for (int p = 0; p < 5; p++)
                {
                    var part = new GameObject(Slots[p], typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(model.transform, false);
                    part.GetComponent<MeshFilter>().sharedMesh = meshes[p];
                    part.GetComponent<MeshRenderer>().sharedMaterial = p == 2 || p == 3 ? originals[p] :
                        i == 0 ? (baselinePaint != null ? baselinePaint : originals[p]) : painted[i - 1];
                }
            }
            var camObject = new GameObject("LIVERY01 / camera", typeof(Camera), typeof(AudioListener));
            camObject.transform.SetParent(root.transform, false);
            camObject.tag = "MainCamera";
            var camera = camObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.targetTexture = null;
            camera.orthographic = true;
            var controller = root.AddComponent<LynxLiveryComparison>();
            controller.Configure(camera, displays, names, groundRenderer, green, gray, sourceCamera.orthographicSize);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("LIVERY01: save failed.");
            Selection.activeGameObject = displays[1].gameObject;
            Debug.Log($"LIVERY{pass:00}" + ": saved four L5 displays; F6 scale / F7 yaw / F8 top / F9 bank / F10 ground / R reset.");
        }

        static Vector3[] ReadVertices(Part p)
        {
            if (p.vertices == null || p.vertices.Length == 0 || p.vertices.Length % 9 != 0 || p.vertices.Any(x => float.IsNaN(x) || float.IsInfinity(x)))
                throw new Exception("LIVERY01: invalid part " + p.slot);
            var v = new Vector3[p.vertices.Length / 3];
            for (int i = 0; i < v.Length; i++) v[i] = new Vector3(p.vertices[3*i], p.vertices[3*i+1], p.vertices[3*i+2]);
            for (int i = 0; i < v.Length; i += 3)
                if (Vector3.Cross(v[i+1]-v[i], v[i+2]-v[i]).sqrMagnitude < 1e-10f) throw new Exception("LIVERY01: degenerate triangle " + p.slot);
            return v;
        }

        static Mesh BakeMesh(string slot, Vector3[] vertices, Bounds bounds)
        {
            string path = Paint + "L5_" + slot + "_UV.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { RefuseUnimported(path); mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            else mesh.Clear();
            mesh.name = "L5_" + slot + "_UV";
            mesh.vertices = vertices;
            mesh.triangles = Enumerable.Range(0, vertices.Length).ToArray();
            mesh.uv = vertices.Select(v => new Vector2(Mathf.InverseLerp(bounds.min.x,bounds.max.x,v.x), Mathf.InverseLerp(bounds.min.z,bounds.max.z,v.z))).ToArray();
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            // All painted slots use the same planar UV coordinates, including old orange tips.
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static Color32 Parse(string color)
        {
            if (!ColorUtility.TryParseHtmlString(color, out Color c)) throw new Exception("LIVERY01: bad color " + color);
            return c;
        }
        static void Validate(Design d)
        {
            Parse(d.baseColor);
            if (d.layers == null) throw new Exception("LIVERY01: no layers " + d.name);
            foreach (var l in d.layers)
            {
                Parse(l.color);
                if (l.points == null || l.points.Length < 3 || l.points.Any(v => float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsInfinity(v.x) || float.IsInfinity(v.y)))
                    throw new Exception("LIVERY01: invalid polygon " + d.name);
            }
        }
        static bool Inside(Vector2[] p, float x, float z)
        {
            bool inside = false;
            for (int i = 0, j = p.Length-1; i < p.Length; j = i++)
                if ((p[i].y > z) != (p[j].y > z) && x < (p[j].x-p[i].x)*(z-p[i].y)/(p[j].y-p[i].y)+p[i].x) inside = !inside;
            return inside;
        }
        static Texture2D BakeTexture(Design d, Bounds b)
        {
            const int size = 512;
            string path = Paint + d.name + "_Livery.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!tex) { RefuseUnimported(path); tex = new Texture2D(size,size,TextureFormat.RGBA32,true,false); AssetDatabase.CreateAsset(tex,path); }
            if (tex.width != size || tex.height != size || !tex.isReadable || tex.mipmapCount < 2) throw new Exception("LIVERY01: incompatible existing texture " + path);
            tex.name = d.name + "_Livery";
            tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Trilinear; tex.anisoLevel = 4;
            var colors = d.layers.Select(l => Parse(l.color)).ToArray();
            var baseColor = Parse(d.baseColor);
            var pixels = new Color32[size*size];
            for (int y=0;y<size;y++) for (int x=0;x<size;x++)
            {
                float u=Mathf.Lerp(b.min.x,b.max.x,(x+.5f)/size), z=Mathf.Lerp(b.min.z,b.max.z,(y+.5f)/size);
                var c=baseColor;
                for (int i=0;i<d.layers.Length;i++) if (Inside(d.layers[i].points,d.layers[i].mirror?Mathf.Abs(u):u,z)) c=colors[i];
                pixels[y*size+x]=c;
            }
            tex.SetPixels32(pixels); tex.Apply(true,false); EditorUtility.SetDirty(tex); return tex;
        }
        static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }
        static Material BakeMaterial(Material source, string name, Texture2D map)
        {
            string path=Paint+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { RefuseUnimported(path); m=new Material(source); AssetDatabase.CreateAsset(m,path); }
            else { m.shader=source.shader; m.CopyPropertiesFromMaterial(source); }
            m.name=name; SetColor(m,Color.white);
            if (map)
            {
                if (!m.HasProperty("_BaseMap")) throw new Exception("LIVERY01: source is not URP BaseMap material.");
                m.SetTexture("_BaseMap",map); m.SetTextureScale("_BaseMap",Vector2.one); m.SetTextureOffset("_BaseMap",Vector2.zero);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex",map);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic",0f);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",0f);
            }
            EditorUtility.SetDirty(m); return m;
        }
        static void RefuseUnimported(string path)
        {
            if (System.IO.File.Exists(path) || System.IO.File.Exists(path+".meta")) throw new Exception("LIVERY01: refusing to overwrite unimported " + path);
        }
        static T Require<T>(string path) where T : Object
        {
            var obj=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!obj) throw new Exception("LIVERY01: missing " + path);
            return obj;
        }
    }
}
