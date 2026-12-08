using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // SUB05: fictional exterior and non-interactive launch presentation.
    public static class MorayAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string CarrierArt = Root + "Art/Environment/DC01_Carrier/";
        private const string Art = Root + "Art/Environment/Moray/";
        private const string MeshPath = Art + "Moray.asset";
        private const string LeftCoverPath = Art + "Moray_CoverLeft.asset";
        private const string RightCoverPath = Art + "Moray_CoverRight.asset";
        private const string PrefabPath = Root + "Prefabs/Environment/Moray.prefab";
        private const string RoundMeshPath = Art + "MorayRound.asset";
        private const string RoundPrefabPath = Root + "Prefabs/Environment/MorayRound.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/MoraySandbox.unity";
        private enum Ink { Dark, HullDark, Hull, Armor, Red, Glass, Panel }

        [MenuItem("Air Combat/Authoring/Carrier/Rebuild Moray (SUB05)")]
        public static void Rebuild()
        {
            CheckEditor();
            Bake();
        }

        [MenuItem("Air Combat/Sandbox/Art/Carrier/Moray (SUB05)")]
        public static void OpenOrCreate()
        {
            CheckEditor();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            GuardNew(ScenePath);
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!sourceCamera) throw new InvalidOperationException("SUB01: missing camera.");
            var lighting = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var model = Bake();
            var water = WaterMaterial();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lighting, scene);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "SUB01 / matte sea color reference";
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.GetComponent<MeshRenderer>().sharedMaterial = water;
            var display = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            // Waterline is local Y=0. Preview floor occludes the lower hull.
            display.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var cameraObject = new GameObject("SUB01 / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.orthographic = true;
            camera.orthographicSize = 24f;
            var rotation = Quaternion.Euler(50f, 0f, 0f);
            cameraObject.transform.SetPositionAndRotation(Vector3.up * 1.5f - rotation * Vector3.forward * 244f, rotation);
            new GameObject("SUB01 / review controls").AddComponent<MorayArtReview>().Configure(camera, display.transform, floor);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("SUB01: scene save failed.");
            Selection.activeGameObject = display;
            Debug.Log("SUB05: Play / F6 scale / F7 rotate / F8 sea / F9 launch preview / R reset.");
        }

        private static GameObject Bake()
        {
            if (!AssetDatabase.IsValidFolder(Art.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root + "Art/Environment", "Moray");
            if (!AssetDatabase.IsValidFolder(Art.TrimEnd('/')))
                throw new InvalidOperationException("SUB04: missing Moray art folder.");
            var palette = PaintPalette(false);
            var coverPalette = PaintPalette(true);
            var b = new Builder();
            // Fuller faceted upper hull, with a darker shoulder belt and a blunt wedge nose.
            b.Hull(new[] {
                new Section(-10.2f, 2.20f, 1.42f, -1.35f),
                new Section(-8.1f, 3.48f, 1.78f, -2.05f),
                new Section(-3.8f, 4.12f, 2.10f, -2.55f),
                new Section(4.0f, 3.98f, 2.02f, -2.48f),
                new Section(7.5f, 2.95f, 1.58f, -1.85f),
                new Section(10.8f, .60f, .72f, -.65f)
            });
            // Low armored spine; less of the flat boat-deck appearance.
            b.Prism(new[] { P(-2.16f,-7.55f), P(-2.84f,-5.0f), P(-2.85f,3.8f), P(-1.85f,6.45f),
                P(0f,8.35f), P(1.85f,6.45f), P(2.85f,3.8f), P(2.84f,-5.0f), P(2.16f,-7.55f) },
                1.12f, 2.35f, .30f, Ink.HullDark, Ink.Hull);
            // Stronger angular sail with a broad foot and tapered crown.
            b.Prism(new[] { P(-1.52f,-6.8f), P(-2.05f,-5.30f), P(-1.95f,-2.62f), P(-1.10f,-1.34f),
                P(1.10f,-1.34f), P(1.95f,-2.62f), P(2.05f,-5.30f), P(1.52f,-6.8f) },
                2.10f, 4.05f, .54f, Ink.HullDark, Ink.Armor);
            b.Prism(new[] { P(-1.08f,-4.43f), P(-.80f,-2.95f), P(.80f,-2.95f), P(1.08f,-4.43f) },
                4.04f, 4.11f, .06f, Ink.Glass, Ink.Glass);
            b.Prism(new[] { P(-.88f,-5.80f), P(-.98f,-5.05f), P(.98f,-5.05f), P(.88f,-5.80f) },
                4.04f, 4.16f, .08f, Ink.Dark, Ink.HullDark);
            // Abstract dark display patch beneath the animated decorative lids.
            // No internal geometry or functional equipment is modeled.
            b.Prism(new[] { P(-1.58f,-.15f), P(-1.58f,3.65f), P(-1.12f,4.52f), P(1.12f,4.52f), P(1.58f,3.65f), P(1.58f,-.15f) },
                2.30f, 2.43f, .04f, Ink.HullDark, Ink.Dark);
            // Angular bow identity and broad cheek panels.
            b.Prism(new[] { P(-1.62f,5.48f), P(-1.35f,5.94f), P(1.35f,5.94f), P(1.62f,5.48f) },
                2.33f, 2.40f, 0f, Ink.Red, Ink.Red);
            foreach (float side in new[] { -1f, 1f })
            {
                b.Prism(new[] { P(side*2.35f,-8.2f), P(side*4.85f,-8.75f), P(side*5.15f,-7.65f), P(side*3.1f,-4.85f), P(side*2.6f,-5.1f) },
                    -.35f, 1.05f, .22f, Ink.Dark, Ink.HullDark);
                b.Prism(new[] { P(side*3.78f,-8.45f), P(side*4.36f,-8.58f), P(side*4.72f,-7.65f), P(side*4.36f,-7.25f) },
                    1.04f, 1.10f, 0f, Ink.Red, Ink.Red);
                b.Prism(new[] { P(side*2.48f,-5.6f), P(side*3.65f,-5.95f), P(side*3.92f,-3.3f), P(side*3.72f,1.10f), P(side*2.83f,3.25f), P(side*2.45f,.5f) },
                    .72f, 2.02f, .22f, Ink.HullDark, Ink.Panel);
                b.Prism(new[] { P(side*2.53f,2.38f), P(side*3.11f,2.68f), P(side*2.75f,3.58f), P(side*2.30f,3.17f) },
                    1.65f, 2.03f, .04f, Ink.HullDark, Ink.Red);
            }
            b.Prism(new[] { P(-1.48f,-7.40f), P(-1.48f,-6.85f), P(1.48f,-6.85f), P(1.48f,-7.40f) },
                2.33f, 2.53f, .08f, Ink.HullDark, Ink.Dark);
            var mesh = SaveMesh(b, MeshPath, "Moray");
            var leftCover = BakeCover(-1f, LeftCoverPath, "CoverLeft");
            var rightCover = BakeCover(1f, RightCoverPath, "CoverRight");
            var roundPrefab = BakeRound();
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!existing) GuardNew(PrefabPath);
            var oldProfile = existing ? existing.GetComponent<MorayCombatProfile>() : null;
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var obj = new GameObject("Moray", typeof(MeshFilter), typeof(MeshRenderer));
                SceneManager.MoveGameObjectToScene(obj, preview);
                var profile = obj.AddComponent<MorayCombatProfile>();
                if (oldProfile) EditorUtility.CopySerialized(oldProfile, profile);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                obj.GetComponent<MeshRenderer>().sharedMaterials = palette;
                AddCover(obj.transform, "CoverLeft", leftCover, coverPalette);
                AddCover(obj.transform, "CoverRight", rightCover, coverPalette);
                var round = (GameObject)PrefabUtility.InstantiatePrefab(roundPrefab, preview);
                round.name = "MorayRound";
                round.transform.SetParent(obj.transform, false);
                // Decorative head peeks above the dark display bed, below closed lids.
                round.transform.localPosition = new Vector3(0f, -.34f, 2.10f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(round.transform);
                var prefab = PrefabUtility.SaveAsPrefabAsset(obj, PrefabPath);
                if (!prefab) throw new InvalidOperationException("SUB01: prefab save failed.");
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        // Independent, render-only arcade projectile prop. Not a functional model.
        private static GameObject BakeRound()
        {
            var b = new Builder();
            Vector2[] Octagon(float radius) => new[] {
                P(-radius*.4142f,-radius), P(radius*.4142f,-radius),
                P(radius,-radius*.4142f), P(radius,radius*.4142f),
                P(radius*.4142f,radius), P(-radius*.4142f,radius),
                P(-radius,radius*.4142f), P(-radius,-radius*.4142f) };
            b.Prism(Octagon(.30f), 0f, .32f, .045f, Ink.Dark, Ink.Dark);
            b.Prism(Octagon(.37f), .22f, 2.36f, 0f, Ink.Armor, Ink.Armor);
            b.Prism(Octagon(.38f), 2.12f, 2.32f, 0f, Ink.Red, Ink.Red);
            b.Prism(Octagon(.37f), 2.32f, 3.01f, .30f, Ink.Armor, Ink.Armor);
            var mesh = SaveMesh(b, RoundMeshPath, "MorayRound");
            var names = Enum.GetNames(typeof(Ink));
            var palette = new Material[names.Length];
            for (int i = 0; i < names.Length; i++)
                palette[i] = Require<Material>(CarrierArt + names[i] + ".mat");
            palette[(int)Ink.Armor] = PaintMaterial("SUB05_RoundLight", palette[(int)Ink.Armor],
                new Color32(218, 222, 214, 255), null);
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(RoundPrefabPath)) GuardNew(RoundPrefabPath);
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var obj = new GameObject("MorayRound", typeof(MeshFilter), typeof(MeshRenderer));
                SceneManager.MoveGameObjectToScene(obj, preview);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                obj.GetComponent<MeshRenderer>().sharedMaterials = palette;
                var prefab = PrefabUtility.SaveAsPrefabAsset(obj, RoundPrefabPath);
                if (!prefab) throw new InvalidOperationException("SUB05: round prefab save failed.");
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static Mesh SaveMesh(Builder builder, string path, string name)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                GuardNew(path);
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            builder.Write(mesh);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Mesh BakeCover(float side, string path, string name)
        {
            var b = new Builder();
            b.Prism(new[] { P(side*.07f,-.10f), P(side*1.52f,-.10f), P(side*1.52f,3.62f),
                P(side*1.08f,4.43f), P(side*.07f,4.43f) },
                2.43f, 2.76f, .08f, Ink.HullDark, Ink.Panel);
            // Broad visible marking moves with the entire lid.
            b.Prism(new[] { P(side*.25f,3.48f), P(side*1.25f,3.48f), P(side*1.04f,3.88f), P(side*.25f,3.88f) },
                2.75f, 2.80f, 0f, Ink.Red, Ink.Red);
            return SaveMesh(b, path, name);
        }

        private static void AddCover(Transform parent, string name, Mesh mesh, Material[] palette)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterials = palette;
        }

        // SUB04: paint only; fixed world-local XZ map so the sliding lids carry their markings.
        private static Material[] PaintPalette(bool lid)
        {
            var names = Enum.GetNames(typeof(Ink));
            var palette = new Material[names.Length];
            for (int i = 0; i < names.Length; i++)
                palette[i] = Require<Material>(CarrierArt + names[i] + ".mat");
            var map = BakePaintMap(lid);
            palette[(int)Ink.HullDark] = PaintMaterial("SUB04_Lower", palette[(int)Ink.HullDark],
                new Color32(61, 76, 88, 255), null);
            var painted = PaintMaterial(lid ? "SUB04_LidPaint" : "SUB04_HullPaint",
                palette[(int)Ink.Hull], Color.white, map);
            foreach (Ink ink in new[] { Ink.Hull, Ink.Armor, Ink.Panel, Ink.Red })
                palette[(int)ink] = painted;
            return palette;
        }

        private static Material PaintMaterial(string name, Material source, Color tint, Texture2D map)
        {
            string path = Art + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                GuardNew(path);
                mat = new Material(source);
                AssetDatabase.CreateAsset(mat, path);
            }
            else { mat.shader = source.shader; mat.CopyPropertiesFromMaterial(source); }
            mat.name = name;
            if (!mat.HasProperty("_BaseMap") || !mat.HasProperty("_BaseColor"))
                throw new InvalidOperationException("SUB04: expected URP base map and color.");
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BaseMap", map);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", map);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .16f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D BakePaintMap(bool lid)
        {
            const int size = 512;
            string path = Art + (lid ? "SUB04_LidMap.asset" : "SUB04_HullMap.asset");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                GuardNew(path);
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
                AssetDatabase.CreateAsset(texture, path);
            }
            if (texture.width != size || texture.height != size || !texture.isReadable)
                throw new InvalidOperationException("SUB04: unexpected paint map asset.");
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = PaintPixel((x + .5f) / size * 11f - 5.5f,
                        (y + .5f) / size * 22f - 11f, lid);
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            EditorUtility.SetDirty(texture);
            return texture;
        }

        private static Color32 PaintPixel(float x, float z, bool lid)
        {
            float a = Mathf.Abs(x);
            var steel = new Color32(126, 145, 158, 255);
            var light = new Color32(162, 176, 183, 255);
            var slate = new Color32(91, 108, 123, 255);
            var dark = new Color32(53, 67, 82, 255);
            var red = new Color32(191, 55, 52, 255);
            var white = new Color32(221, 224, 214, 255);
            if (lid)
            {
                // Contrast the moving plates with their dark bed, even at game zoom.
                Color32 c = z > .48f * a + 1.55f ? steel : slate;
                if (a < .24f || a > 1.30f) c = dark;
                float band = z - .82f * a;
                if (band > 2.45f && band < 2.95f) c = red;
                if (band > 3.08f && band < 3.27f) c = light;
                return c;
            }
            Color32 color = steel;
            // Angular, large paint zones: no dirt or tiny noise.
            if (a > 2.35f + .12f * z) color = light;
            if (a > 2.90f && z > -5.7f && z < 3.6f) color = slate;
            if (z > 7.30f - .43f * a || z < -8.15f + .28f * a) color = dark;
            if (a < 1.85f && z > -6.9f && z < -1.35f)
                color = z < -5.0f + .42f * a ? dark : slate;
            if (a > 1.9f && z > -6.5f && z < -3.1f + .55f * a) color = dark;
            // A broad swept pair of faction stripes on the forward shoulders.
            float stripe = z + .78f * a;
            if (a > 1.62f && stripe > 4.18f && stripe < 4.85f) color = red;
            if (a > 1.62f && stripe > 5.03f && stripe < 5.28f) color = red;
            // Muted outer fins, with a matching diagonal stripe instead of red tips.
            if (a > 3.1f && z < -5.0f)
            {
                color = dark;
                float finBand = z + .58f * a;
                if (finBand > -5.35f && finBand < -4.82f) color = red;
            }
            // Foredeck pennant and a large, simple fictional hull identifier.
            if (a < 1.60f && z > 5.25f && z < 7.55f) color = dark;
            if (Digit(x + .43f, z - 6.38f, false) || Digit(x - .43f, z - 6.38f, true)) color = white;
            if (a > .28f && a < 1.35f && z > 5.48f && z < 5.68f) color = red;
            // Small but readable crest on the aft deck, separate from the canopy.
            if (a < .72f && z > -8.95f && z < -7.65f &&
                (Mathf.Abs(z - (-7.82f - 1.25f * a)) < .11f || (a < .10f && z < -7.84f))) color = light;
            return color;
        }

        private static bool Digit(float x, float z, bool seven)
        {
            const float cell = .23f;
            int col = Mathf.FloorToInt((x + 1.5f * cell) / cell);
            int row = Mathf.FloorToInt((2.5f * cell - z) / cell);
            if (col < 0 || col >= 3 || row < 0 || row >= 5) return false;
            return seven ? row == 0 || col == 2 : row == 0 || row == 4 || col == 0 || col == 2;
        }

        private static Material WaterMaterial()
        {
            string path = Art + "SeaReview.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                GuardNew(path);
                mat = new Material(Require<Material>(CarrierArt + "Hull.mat")) { name = "Moray / sea review" };
                mat.SetColor("_BaseColor", new Color32(52, 97, 118, 255));
                mat.SetFloat("_Smoothness", .12f);
                AssetDatabase.CreateAsset(mat, path);
                AssetDatabase.SaveAssets();
            }
            return mat;
        }

        private static Vector2 P(float x, float z) => new Vector2(x, z);
        private readonly struct Section
        {
            public readonly float Z, W, Top, Bottom;
            public Section(float z, float w, float top, float bottom) { Z=z; W=w; Top=top; Bottom=bottom; }
            public Vector3[] Ring() => new[] {
                new Vector3(-W*.68f,Top,Z), new Vector3(W*.68f,Top,Z),
                new Vector3(W*.94f,Top*.56f,Z), new Vector3(W,0f,Z),
                new Vector3(W*.72f,Bottom*.67f,Z), new Vector3(W*.38f,Bottom,Z),
                new Vector3(-W*.38f,Bottom,Z), new Vector3(-W*.72f,Bottom*.67f,Z),
                new Vector3(-W,0f,Z), new Vector3(-W*.94f,Top*.56f,Z) };
        }
        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] slots = new List<int>[Enum.GetValues(typeof(Ink)).Length];
            public Builder() { for (int i=0;i<slots.Length;i++) slots[i]=new List<int>(); }
            private void Face(Vector3[] p, Vector3 inside, Ink ink)
            {
                for (int i=1;i<p.Length-1;i++)
                {
                    Vector3 a=p[0], b=p[i], c=p[i+1];
                    Vector3 n=Vector3.Cross(b-a,c-a);
                    if (n.sqrMagnitude < 1e-10f) throw new InvalidOperationException("SUB01: degenerate art face.");
                    if (Vector3.Dot(n,a-inside)<0f) { Vector3 t=b; b=c; c=t; }
                    int start=vertices.Count;
                    vertices.Add(a); vertices.Add(b); vertices.Add(c);
                    slots[(int)ink].Add(start); slots[(int)ink].Add(start+1); slots[(int)ink].Add(start+2);
                }
            }
            public void Hull(Section[] sections)
            {
                var first=sections[0].Ring(); var last=sections[sections.Length-1].Ring();
                Face(first,new Vector3(0,0,sections[0].Z+1),Ink.Dark);
                Face(last,new Vector3(0,0,sections[sections.Length-1].Z-1),Ink.HullDark);
                for(int k=0;k<sections.Length-1;k++)
                {
                    var a=sections[k].Ring(); var b=sections[k+1].Ring();
                    var inside=new Vector3(0,0,(sections[k].Z+sections[k+1].Z)*.5f);
                    for(int i=0;i<a.Length;i++)
                    {
                        int j=(i+1)%a.Length;
                        Ink ink=i==0?Ink.Hull:i==1||i==9?Ink.Armor:i==2||i==8?Ink.HullDark:Ink.Dark;
                        Face(new[]{a[i],a[j],b[j],b[i]},inside,ink);
                    }
                }
            }
            public void Prism(Vector2[] p,float low,float high,float bevel,Ink side,Ink top)
            {
                Vector2 center=Vector2.zero;
                foreach(var q in p) center+=q;
                center/=p.Length;
                var lower=new Vector3[p.Length]; var upper=new Vector3[p.Length];
                var inside=new Vector3(center.x,(low+high)*.5f,center.y);
                for(int i=0;i<p.Length;i++)
                {
                    Vector2 q=Vector2.MoveTowards(p[i],center,bevel);
                    lower[i]=new Vector3(p[i].x,low,p[i].y);
                    upper[i]=new Vector3(q.x,high,q.y);
                }
                Face(lower,inside,side); Face(upper,inside,top);
                for(int i=0;i<p.Length;i++) { int j=(i+1)%p.Length; Face(new[]{lower[i],lower[j],upper[j],upper[i]},inside,side); }
            }
            public void Write(Mesh mesh)
            {
                mesh.Clear(); mesh.SetVertices(vertices); mesh.subMeshCount=slots.Length;
                var uv = new Vector2[vertices.Count];
                for (int i = 0; i < uv.Length; i++)
                    uv[i] = new Vector2((vertices[i].x + 5.5f) / 11f, (vertices[i].z + 11f) / 22f);
                mesh.uv = uv;
                for(int i=0;i<slots.Length;i++) mesh.SetTriangles(slots[i],i,false);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                Debug.Log($"SUB01: {vertices.Count/3} triangles; bounds {mesh.bounds.size}.");
            }
        }
        private static void CheckEditor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("SUB01: exit Play Mode and finish compiling first.");
            for (int i=0;i<SceneManager.sceneCount;i++) if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("SUB01: save or discard dirty scenes first.");
        }
        private static void GuardNew(string path)
        {
            if (System.IO.File.Exists(path) || System.IO.File.Exists(path+".meta"))
                throw new InvalidOperationException("SUB01: refusing to overwrite unimported asset " + path);
        }
        private static T Require<T>(string path) where T:Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("SUB01: missing " + path);
            return asset;
        }
    }
}
