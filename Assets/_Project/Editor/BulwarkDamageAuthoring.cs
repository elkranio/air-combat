using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // BULWARK03: decorative, persistent wreck and cosmetic effects. Independent
    // assets; the accepted clean prefab and existing review scene are read-only.
    public static class BulwarkDamageAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Palette = Root + "Art/Environment/Trident/SAM03_Sentinel/SAM03_";
        private const string Folder = Root + "Art/Environment/Trident/BulwarkDamaged";
        private const string CleanPath = Root + "Prefabs/Environment/Bulwark.prefab";
        private const string DamagePath = Root + "Prefabs/Environment/BulwarkDamaged.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/BulwarkDamageSandbox.unity";

        [MenuItem("Air Combat/Sandbox/Art/Bulwark/Bulwark damaged review")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("Bulwark03: refusing to overwrite an unimported scene.");
            var clean = Require<GameObject>(CleanPath);
            var cameraSource = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!cameraSource) throw new InvalidOperationException("Bulwark03: missing camera.");
            var light = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var floor = Require<Material>(Palette + "BaseDeck.mat");
            var damaged = Bake();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(light, scene);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Bulwark03 / neutral ground";
            ground.transform.position = new Vector3(0, -.05f, 0);
            ground.transform.localScale = new Vector3(40, 1, 40);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<MeshRenderer>().sharedMaterial = floor;
            var a = (GameObject)PrefabUtility.InstantiatePrefab(clean, scene);
            var b = (GameObject)PrefabUtility.InstantiatePrefab(damaged, scene);
            var cameraObject = new GameObject("Bulwark03 / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(cameraSource);
            camera.orthographic = true;
            var preview = new GameObject("Bulwark03 / comparison controls").AddComponent<BulwarkDamagePreview>();
            preview.Configure(camera, a.transform, b.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(a.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(b.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Bulwark03: scene save failed.");
            Selection.activeGameObject = b;
        }

        [MenuItem("Air Combat/Authoring/Bulwark/Rebuild Bulwark damaged model")]
        private static void Rebuild()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Bake();
        }

        private static GameObject Bake()
        {
            var clean = Require<GameObject>(CleanPath);
            var hull = Require<Material>(Palette + "Hull.mat");
            var steel = Require<Material>(Palette + "Steel.mat");
            var effect = Require<Shader>(Root + "Shaders/SandboxEffect.shader");
            var paths = new[] { "Base", "TurretYaw", "TurretYaw/SensorHead",
                "TurretYaw/GunPitch", "TurretYaw/GunPitch/BarrelCluster" };
            foreach (string path in paths)
            {
                var t = clean.transform.Find(path);
                if (!t || !t.TryGetComponent(out MeshFilter f) || !f.sharedMesh || !f.sharedMesh.isReadable ||
                    !t.TryGetComponent(out MeshRenderer r) || r.sharedMaterials.Length != f.sharedMesh.subMeshCount)
                    throw new InvalidOperationException("Bulwark03: invalid clean part: " + path);
            }
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder(Root + "Art/Environment/Trident", "BulwarkDamaged");
            var charred = Paint(hull, "Charred", new Color32(42, 43, 42, 255));
            var scorched = Paint(hull, "Scorched", new Color32(83, 75, 69, 255));
            var bare = Paint(steel, "Exposed", new Color32(118, 112, 103, 255));
            var particleMaterial = MakeParticleMaterial(effect);
            var scrap = MakeScrapMesh();
            var root = new GameObject("BulwarkDamaged");
            try
            {
                var map = new Dictionary<string, Transform>();
                foreach (string path in paths)
                {
                    var original = clean.transform.Find(path);
                    int slash = path.LastIndexOf('/');
                    var parent = slash < 0 ? root.transform : map[path.Substring(0, slash)];
                    var node = new GameObject(original.name, typeof(MeshFilter), typeof(MeshRenderer));
                    node.transform.SetParent(parent, false);
                    node.transform.localPosition = original.localPosition;
                    node.transform.localRotation = original.localRotation;
                    node.transform.localScale = original.localScale;
                    var source = original.GetComponent<MeshFilter>().sharedMesh;
                    var slots = original.GetComponent<MeshRenderer>().sharedMaterials;
                    node.GetComponent<MeshFilter>().sharedMesh = DamageMesh(original.name, source);
                    var materials = new List<Material>(slots) { charred, scorched, bare };
                    node.GetComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
                    map.Add(path, node.transform);
                }
                // Only a visually damaged pose, not a functional articulation.
                var turret = map["TurretYaw"];
                turret.localPosition += new Vector3(.35f, -.3f, -.12f);
                turret.localRotation = Quaternion.Euler(4f, -8f, -6f);
                var sensor = map["TurretYaw/SensorHead"];
                sensor.localPosition += new Vector3(-.2f, -.28f, -.12f);
                sensor.localRotation = Quaternion.Euler(-14f, 21f, 26f);
                var gun = map["TurretYaw/GunPitch"];
                gun.localRotation = Quaternion.Euler(15f, 9f, -10f);
                map["TurretYaw/GunPitch/BarrelCluster"].localRotation = Quaternion.Euler(0, -8f, 13f);

                // Settled, visibly torn exterior panels on the existing foundation.
                var details = new GameObject("Settled scrap").transform;
                details.SetParent(root.transform, false);
                Piece(details, scrap, charred, "Scorch / left deck", new Vector3(-4.9f, 2.19f, -.6f),
                    new Vector3(4.1f, .045f, 5.2f), new Vector3(0, 17, 0));
                Piece(details, scrap, scorched, "Scorch / front deck", new Vector3(2.4f, 2.20f, 4.3f),
                    new Vector3(5.4f, .045f, 2.6f), new Vector3(0, -15, 0));
                Piece(details, scrap, bare, "Fallen outer panel", new Vector3(-5.4f, 2.44f, 1.65f),
                    new Vector3(2.7f, .42f, 2.15f), new Vector3(12, -22, -9));
                Piece(details, scrap, scorched, "Torn casing", new Vector3(5.1f, 2.50f, 3.2f),
                    new Vector3(2.6f, .7f, 1.5f), new Vector3(-13, 30, 17));
                Piece(details, scrap, charred, "Collapsed rear cover", new Vector3(-2.2f, 6.03f, -3.2f),
                    new Vector3(3.0f, .36f, 2.1f), new Vector3(9, -28, 12));
                var rng = new System.Random(3027);
                for (int i = 0; i < 9; i++)
                {
                    float x = Range(rng, 4.6f, 7.0f) * (i % 2 == 0 ? -1 : 1);
                    float z = Range(rng, -4.7f, 4.7f);
                    Piece(details, scrap, i % 3 == 0 ? bare : charred, "Scrap " + i,
                        new Vector3(x, 2.33f, z), new Vector3(Range(rng, .45f, 1.25f), .22f, Range(rng, .4f, 1.0f)),
                        new Vector3(Range(rng, -8, 8), Range(rng, 0, 360), Range(rng, -10, 10)));
                }
                var fx = new GameObject("Persistent FX").transform;
                fx.SetParent(root.transform, false);
                AddFocus(fx, particleMaterial, "Main", new Vector3(-2.15f, 6.5f, -2.25f), 1f, 3101);
                AddFocus(fx, particleMaterial, "Secondary", new Vector3(4.35f, 4.8f, 1.9f), .72f, 3201);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, DamagePath);
                if (!prefab) throw new InvalidOperationException("Bulwark03: damaged prefab save failed.");
                AssetDatabase.SaveAssets();
                Debug.Log("BULWARK03: damaged exterior and looping fire/smoke baked. Clean assets unchanged.");
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Mesh DamageMesh(string name, Mesh source)
        {
            var original = source.vertices;
            var vertices = new Vector3[original.Length];
            for (int i = 0; i < vertices.Length; i++) vertices[i] = Distort(name, original[i]);
            int count = source.subMeshCount;
            var groups = new List<int>[count + 3];
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<int>();
            for (int slot = 0; slot < count; slot++)
            {
                int[] triangles = source.GetTriangles(slot);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i+1], c = triangles[i+2];
                    var p = (original[a] + original[b] + original[c]) / 3f;
                    float noise = Mathf.PerlinNoise(p.x * .72f + 19.2f, p.z * .77f + p.y * .37f + 7.1f);
                    float burn = Burn(name, p) + (noise - .5f) * .34f;
                    int target = burn > .79f ? count : burn > .55f ? count + 1 :
                        burn > .38f && noise > .60f ? count + 2 : slot;
                    groups[target].Add(a); groups[target].Add(b); groups[target].Add(c);
                }
            }
            var mesh = MeshAsset("BulwarkDamaged_" + name);
            mesh.Clear(); mesh.vertices = vertices; mesh.subMeshCount = groups.Length;
            for (int i = 0; i < groups.Length; i++) mesh.SetTriangles(groups[i], i, false);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static float Burn(string name, Vector3 p)
        {
            switch (name)
            {
                case "Base": return Mathf.Max(0, 1f - Vector2.Distance(new Vector2(p.x,p.z), new Vector2(-4.8f,-.5f)) / 5.4f) * .82f + (p.y > 1.7f ? .13f : 0f);
                case "TurretYaw": return Mathf.Clamp01(.48f + .085f * p.y - .068f * p.x - .028f * p.z);
                case "SensorHead": return Mathf.Clamp01(.65f + .11f * p.y - .08f * p.x);
                case "GunPitch": return Mathf.Clamp01(.55f + .12f * p.z + .08f * p.x);
                case "BarrelCluster": return .69f + .04f * p.z;
                default: return 0f;
            }
        }

        private static Vector3 Distort(string name, Vector3 p)
        {
            // Position-dependent deformation is deterministic across duplicated
            // hard-normal vertices, avoiding cracks caused by mismatched copies.
            float n = Mathf.PerlinNoise(p.x * 1.17f + 30f, p.z * .83f + p.y * .42f + 19f) - .5f;
            switch (name)
            {
                case "Base": return p + new Vector3(0, p.y > 1.85f ? n * .12f : 0, 0);
                case "TurretYaw":
                    float d = Mathf.Clamp01((p.y - .3f) / 3f) * Mathf.Clamp01((1.2f - p.x) / 5f);
                    return p + new Vector3(d * n * 1.2f, -d * (.6f + n * .6f), d * n * .9f);
                case "SensorHead": return new Vector3(p.x + p.y * .12f, p.y * .68f + Mathf.Max(0,p.y) * n * .12f, p.z * .9f);
                case "GunPitch": return p + new Vector3(n * .34f, n * .2f, 0);
                case "BarrelCluster":
                    float t = Mathf.Clamp01(p.z / 5.65f);
                    return new Vector3(p.x + t*t*.7f + n*t*.22f, p.y - t*t*.55f, p.z * .81f);
                default: return p;
            }
        }

        private static Mesh MakeScrapMesh()
        {
            var mesh = MeshAsset("BulwarkDamaged_Scrap");
            // A closed irregular faceted slab, with a folded upper surface.
            var rim = new[] { new Vector2(-.5f,-.32f), new Vector2(-.22f,-.5f),
                new Vector2(.42f,-.36f), new Vector2(.5f,.14f), new Vector2(.22f,.49f),
                new Vector2(-.44f,.35f) };
            var v = new List<Vector3>(); var tr = new List<int>();
            for (int i=0;i<rim.Length;i++)
            {
                int j = (i+1)%rim.Length;
                var a = new Vector3(rim[i].x,-.5f,rim[i].y);
                var b = new Vector3(rim[j].x,-.5f,rim[j].y);
                var c = new Vector3(rim[j].x,.35f + .13f*(j%2),rim[j].y);
                var d = new Vector3(rim[i].x,.35f + .13f*(i%2),rim[i].y);
                Triangle(v,tr,a,d,c); Triangle(v,tr,a,c,b);
                Triangle(v,tr,new Vector3(0,-.5f,0),a,b);
                Triangle(v,tr,new Vector3(0,.55f,0),c,d);
            }
            mesh.Clear(); mesh.SetVertices(v); mesh.subMeshCount = 1; mesh.SetTriangles(tr,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh); return mesh;
        }

        private static void Triangle(List<Vector3> v, List<int> tr, Vector3 a, Vector3 b, Vector3 c)
        {
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c);
            tr.Add(i); tr.Add(i+1); tr.Add(i+2);
        }

        private static Mesh MeshAsset(string name)
        {
            string path = Folder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { mesh = new Mesh { name = name }; AssetDatabase.CreateAsset(mesh, path); }
            return mesh;
        }

        private static Material Paint(Material source, string name, Color color)
        {
            string path = Folder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(source) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .04f);
            EditorUtility.SetDirty(m); return m;
        }

        private static void Piece(Transform parent, Mesh mesh, Material material, string name,
            Vector3 position, Vector3 scale, Vector3 rotation)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(rotation); go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Material MakeParticleMaterial(Shader shader)
        {
            const int size = 64;
            string maskPath = Folder + "/BulwarkPuffMask.asset";
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            if (!mask)
            {
                mask = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { name = "BulwarkPuffMask" };
                AssetDatabase.CreateAsset(mask, maskPath);
            }
            var pixels = new Color32[size*size];
            for (int y=0;y<size;y++) for (int x=0;x<size;x++)
            {
                float u = (x+.5f)/size*2f-1f, v = (y+.5f)/size*2f-1f;
                float r = Mathf.Sqrt(u*u+v*v);
                float n = Mathf.PerlinNoise(x*.105f+18f,y*.105f+6f);
                float alpha = (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.30f,.91f,r+(n-.5f)*.18f))) * (.78f+.22f*n);
                pixels[y*size+x] = new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha*255));
            }
            mask.SetPixels32(pixels); mask.wrapMode = TextureWrapMode.Clamp; mask.filterMode = FilterMode.Bilinear;
            mask.Apply(); EditorUtility.SetDirty(mask);
            string path = Folder + "/BulwarkPlume.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(shader) { name = "BulwarkPlume" }; AssetDatabase.CreateAsset(material,path); }
            material.SetTexture("_ParticleMask", mask); EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddFocus(Transform parent, Material material, string label, Vector3 position, float scale, uint seed)
        {
            AddPlume(parent, material, label + " / flame", position, scale, seed, true);
            AddPlume(parent, material, label + " / smoke", position + Vector3.up * .8f, scale, seed+1, false);
        }

        private static void AddPlume(Transform parent, Material material, string name,
            Vector3 position, float scale, uint seed, bool fire)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent,false); go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(-90,0,0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed = false; ps.randomSeed = seed;
            var main = ps.main;
            main.duration = 5f; main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = fire ? 32 : 48;
            main.startLifetime = fire ? new ParticleSystem.MinMaxCurve(.65f,1.0f) : new ParticleSystem.MinMaxCurve(2.7f,3.8f);
            main.startSpeed = fire ? new ParticleSystem.MinMaxCurve(2.2f*scale,3.6f*scale) : new ParticleSystem.MinMaxCurve(2.8f*scale,4.5f*scale);
            main.startSize = fire ? new ParticleSystem.MinMaxCurve(1.7f*scale,2.7f*scale) : new ParticleSystem.MinMaxCurve(2.2f*scale,3.3f*scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0,Mathf.PI*2f);
            main.startColor = Color.white; main.gravityModifier = 0;
            var emission = ps.emission; emission.enabled = true; emission.rateOverTime = (fire ? 18f : 9f)*scale;
            var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = fire ? 20f : 12f; shape.radius = .68f*scale;
            var velocity = ps.velocityOverLifetime; velocity.enabled = !fire;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(.7f,1.5f); velocity.y = new ParticleSystem.MinMaxCurve(0f,.3f);
            velocity.z = new ParticleSystem.MinMaxCurve(.25f,.75f);
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(fire ? new[] { new GradientColorKey(new Color(1f,.88f,.36f),0),
                new GradientColorKey(new Color(1f,.43f,.06f),.34f), new GradientColorKey(new Color(.65f,.14f,.02f),1) }
                : new[] { new GradientColorKey(new Color(.13f,.12f,.11f),0),
                    new GradientColorKey(new Color(.21f,.20f,.19f),.55f), new GradientColorKey(new Color(.30f,.29f,.27f),1) },
                fire ? new[] { new GradientAlphaKey(.85f,0), new GradientAlphaKey(1,.17f), new GradientAlphaKey(0,1) }
                : new[] { new GradientAlphaKey(0,0), new GradientAlphaKey(.8f,.14f), new GradientAlphaKey(.58f,.58f), new GradientAlphaKey(0,1) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            var growth = ps.sizeOverLifetime; growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, fire ? new AnimationCurve(new Keyframe(0,.7f),new Keyframe(.28f,1f),new Keyframe(1,.35f))
                : AnimationCurve.Linear(0,.65f,1,1.85f));
            var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
        }

        private static float Range(System.Random rng,float min,float max) => Mathf.Lerp(min,max,(float)rng.NextDouble());
        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("Bulwark03: missing asset: " + path);
            return asset;
        }
    }
}
