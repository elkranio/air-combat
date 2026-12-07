using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // SUB01: fictional exterior art only. No operational systems or combat components.
    public static class MorayAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string CarrierArt = Root + "Art/Environment/DC01_Carrier/";
        private const string Art = Root + "Art/Environment/Moray/";
        private const string MeshPath = Art + "Moray.asset";
        private const string PrefabPath = Root + "Prefabs/Environment/Moray.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/MoraySandbox.unity";
        private enum Ink { Dark, HullDark, Hull, Armor, Red, Glass, Panel }

        [MenuItem("Air Combat/Authoring/Carrier/Rebuild Moray (SUB01)")]
        public static void Rebuild()
        {
            CheckEditor();
            Bake();
        }

        [MenuItem("Air Combat/Sandbox/Art/Carrier/Moray (SUB01)")]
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
            Debug.Log("SUB01: Play / F6 gameplay scale / F7 rotate / F8 hide sea / R reset.");
        }

        private static GameObject Bake()
        {
            var names = Enum.GetNames(typeof(Ink));
            var palette = new Material[names.Length];
            for (int i = 0; i < names.Length; i++) palette[i] = Require<Material>(CarrierArt + names[i] + ".mat");
            if (!AssetDatabase.IsValidFolder(Art.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root + "Art/Environment", "Moray");
            var b = new Builder();
            // Broad faceted silhouette, stern -Z, bow +Z. Hull is a closed exterior.
            b.Hull(new[] {
                new Section(-10.2f, 1.9f, 1.1f, -1.1f),
                new Section(-8.1f, 3.25f, 1.25f, -1.8f),
                new Section(-3.8f, 3.9f, 1.35f, -2.05f),
                new Section(4.0f, 3.8f, 1.35f, -2.05f),
                new Section(7.5f, 2.85f, 1.18f, -1.65f),
                new Section(10.8f, .34f, .55f, -.55f)
            });
            // Central raised deck, continuous broad beveled surfaces instead of clutter.
            b.Prism(new[] { P(-2.20f,-7.3f), P(-2.70f,-4.5f), P(-2.55f,4.0f), P(-1.85f,6.45f),
                P(0f,8.35f), P(1.85f,6.45f), P(2.55f,4.0f), P(2.70f,-4.5f), P(2.20f,-7.3f) },
                .70f, 1.85f, .20f, Ink.HullDark, Ink.Hull);
            // Low, compact sculpted cabin, dark panoramic paint panel.
            b.Prism(new[] { P(-1.55f,-5.75f), P(-1.85f,-4.6f), P(-1.70f,-2.25f), P(-.95f,-1.30f),
                P(.95f,-1.30f), P(1.70f,-2.25f), P(1.85f,-4.6f), P(1.55f,-5.75f) },
                1.80f, 3.05f, .28f, Ink.HullDark, Ink.Armor);
            b.Prism(new[] { P(-1.15f,-3.15f), P(-.88f,-2.02f), P(.88f,-2.02f), P(1.15f,-3.15f) },
                3.04f, 3.09f, 0f, Ink.Glass, Ink.Glass);
            // Large readable painted decorative deck panels. No internal machinery.
            b.Prism(new[] { P(-1.55f,.15f), P(-1.55f,3.8f), P(-.95f,4.75f), P(.95f,4.75f), P(1.55f,3.8f), P(1.55f,.15f) },
                1.84f, 2.05f, .13f, Ink.HullDark, Ink.Panel);
            b.Prism(new[] { P(-1.20f,1.92f), P(-1.20f,2.14f), P(1.20f,2.14f), P(1.20f,1.92f) },
                2.05f, 2.07f, 0f, Ink.Dark, Ink.Dark);
            b.Prism(new[] { P(-1.20f,3.20f), P(-1.20f,3.42f), P(1.20f,3.42f), P(1.20f,3.20f) },
                2.05f, 2.07f, 0f, Ink.Dark, Ink.Dark);
            b.Prism(new[] { P(-1.62f,5.48f), P(-1.35f,5.94f), P(1.35f,5.94f), P(1.62f,5.48f) },
                1.85f, 1.89f, 0f, Ink.Red, Ink.Red);
            // Twin stern shoulders, compact swept fins and mirrored red trim.
            foreach (float s in new[] { -1f, 1f })
            {
                b.Prism(new[] { P(s*2.35f,-8.2f), P(s*4.85f,-8.75f), P(s*5.15f,-7.65f), P(s*3.1f,-4.85f), P(s*2.6f,-5.1f) },
                    -.40f, .72f, .12f, Ink.Dark, Ink.HullDark);
                b.Prism(new[] { P(s*3.78f,-8.45f), P(s*4.36f,-8.58f), P(s*4.82f,-7.62f), P(s*4.44f,-7.08f) },
                    .72f, .75f, 0f, Ink.Red, Ink.Red);
                b.Prism(new[] { P(s*2.63f,-4.5f), P(s*3.2f,-4.5f), P(s*3.18f,-1.0f), P(s*2.65f,-.5f) },
                    1.15f, 1.47f, .08f, Ink.HullDark, Ink.Armor);
            }
            b.Prism(new[] { P(-1.55f,-7.1f), P(-1.55f,-6.15f), P(1.55f,-6.15f), P(1.55f,-7.1f) },
                1.84f, 2.05f, .08f, Ink.HullDark, Ink.Dark);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (!mesh) { GuardNew(MeshPath); mesh = new Mesh { name = "Moray" }; AssetDatabase.CreateAsset(mesh, MeshPath); }
            b.Write(mesh);
            EditorUtility.SetDirty(mesh);
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) GuardNew(PrefabPath);
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var obj = new GameObject("Moray", typeof(MeshFilter), typeof(MeshRenderer));
                SceneManager.MoveGameObjectToScene(obj, preview);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                obj.GetComponent<MeshRenderer>().sharedMaterials = palette;
                var prefab = PrefabUtility.SaveAsPrefabAsset(obj, PrefabPath);
                if (!prefab) throw new InvalidOperationException("SUB01: prefab save failed.");
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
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
