using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // STRIKEART01: editable native meshes and prefabs, not combat logic.
    public static class M05StrikeArtAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Art = Root + "Art/Aircraft/SB01_Gannet";
        private const string AirframePath = Root + "Prefabs/Chassis/SB01_Gannet.prefab";
        private const string RoundPath = Root + "Prefabs/Weapons/SB01_StrikeRound_Art.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/M05StrikeArtReview.unity";
        private enum Paint { Hull, Shadow, Ivory, Orange, Glass, Metal, Black }
        private static readonly string[] PaintNames = { "Hull", "Shadow", "Ivory", "Orange", "Glass", "Metal", "Black" };
        private static readonly Color32[] PaintColors = {
            new Color32(78, 112, 121, 255), new Color32(39, 57, 68, 255),
            new Color32(211, 217, 207, 255), new Color32(238, 112, 36, 255),
            new Color32(35, 101, 128, 255), new Color32(109, 128, 135, 255),
            new Color32(20, 28, 36, 255)
        };

        [MenuItem("Air Combat/Sandbox/Art/M05 Strike aircraft (STRIKEART01)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("STRIKEART01: exit Play Mode and finish compiling first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("STRIKEART01: save or discard dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("STRIKEART01: refusing to overwrite an unimported scene.");
            var lynx = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var lynxVisual = lynx.transform.Find("JetVisual");
            var lights = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!lynxVisual || !sourceCamera || lynxVisual.GetComponentsInChildren<MeshFilter>(true).Length == 0)
                throw new InvalidOperationException("STRIKEART01: missing shared reference geometry or camera.");
            Bake(out GameObject airframe, out GameObject round);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lights, scene);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "STRIKEART01 / neutral review floor";
            floor.transform.SetPositionAndRotation(new Vector3(0f, -3f, 0f), Quaternion.identity);
            floor.transform.localScale = new Vector3(35f, 1f, 35f);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.GetComponent<MeshRenderer>().sharedMaterial = Require<Material>(Art + "/Shadow.mat");

            var display = new GameObject("Gannet / display pivot");
            display.transform.position = new Vector3(-16f, 0f, 0f);
            var jet = (GameObject)PrefabUtility.InstantiatePrefab(airframe, scene);
            jet.transform.SetParent(display.transform, false);
            jet.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var socket = jet.GetComponent<JetChassis>().MissileMount;
            var payload = (GameObject)PrefabUtility.InstantiatePrefab(round, scene);
            payload.transform.SetParent(socket, false);
            payload.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(jet.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(payload.transform);

            var reference = new GameObject("Lynx / original scale reference");
            reference.transform.position = new Vector3(16f, 0f, 0f);
            CopyVisual(lynxVisual, reference.transform);
            var cameraObject = new GameObject("STRIKEART01 / review camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.enabled = true; camera.targetTexture = null; camera.orthographic = true;
            camera.farClipPlane = Mathf.Max(2000f, camera.farClipPlane);
            var review = new GameObject("STRIKEART01 / review controls").AddComponent<M05StrikeArtReview>();
            review.Configure(camera, display.transform, reference.transform, payload);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("STRIKEART01: save failed.");
            Selection.activeGameObject = jet;
            Debug.Log("STRIKEART01: Gannet and separate strike-round art saved. F6 scale / F7 yaw / F8 pitch / M payload / R reset.");
        }

        // Create once. Existing authored geometry, materials and prefabs are never overwritten.
        private static void Bake(out GameObject airframe, out GameObject round)
        {
            if (!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder(Root + "Art/Aircraft", "SB01_Gannet");
            if (!AssetDatabase.IsValidFolder(Root + "Prefabs/Weapons"))
                AssetDatabase.CreateFolder(Root + "Prefabs", "Weapons");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("STRIKEART01: missing URP/Lit shader.");
            var materials = new Material[PaintNames.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                string path = Art + "/" + PaintNames[i] + ".mat";
                materials[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (materials[i]) continue;
                GuardNew(path);
                var mat = new Material(shader) { name = PaintNames[i] };
                mat.SetColor("_BaseColor", PaintColors[i]);
                mat.SetFloat("_Metallic", i == (int)Paint.Metal ? .38f : .07f);
                mat.SetFloat("_Smoothness", i == (int)Paint.Glass ? .78f : .26f);
                AssetDatabase.CreateAsset(mat, path); materials[i] = mat;
            }
            airframe = AssetDatabase.LoadAssetAtPath<GameObject>(AirframePath);
            if (!airframe)
            {
                GuardNew(AirframePath);
                var mesh = MeshAsset("Gannet_Airframe", BuildAirframe);
                var obj = new GameObject("SB01_Gannet", typeof(MeshFilter), typeof(MeshRenderer));
                try
                {
                    obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                    obj.GetComponent<MeshRenderer>().sharedMaterials = materials;
                    var chassis = obj.AddComponent<JetChassis>();
                    var mounts = new GameObject("Hardpoints").transform;
                    mounts.SetParent(obj.transform, false);
                    // Visual contract only; unused gun sockets keep JetChassis compatible.
                    chassis.SetAuthoringSockets(Socket(mounts, "Autocannon_L", -1.05f, -.3f, 6.7f),
                        Socket(mounts, "Autocannon_R", 1.05f, -.3f, 6.7f),
                        Socket(mounts, "Gauss", 0f, -.25f, 8.7f),
                        Socket(mounts, "StrikeMount", 0f, 1.42f, -.65f),
                        Socket(mounts, "Engine_L", -3.2f, .22f, -7.65f),
                        Socket(mounts, "Engine_R", 3.2f, .22f, -7.65f));
                    airframe = PrefabUtility.SaveAsPrefabAsset(obj, AirframePath);
                }
                finally { Object.DestroyImmediate(obj); }
            }
            round = AssetDatabase.LoadAssetAtPath<GameObject>(RoundPath);
            if (!round)
            {
                GuardNew(RoundPath);
                var mesh = MeshAsset("Gannet_StrikeRound", BuildRound);
                var obj = new GameObject("SB01_StrikeRound_Art", typeof(MeshFilter), typeof(MeshRenderer));
                try
                {
                    obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                    obj.GetComponent<MeshRenderer>().sharedMaterials = materials;
                    round = PrefabUtility.SaveAsPrefabAsset(obj, RoundPath);
                }
                finally { Object.DestroyImmediate(obj); }
            }
            if (!airframe || !round || !airframe.GetComponent<JetChassis>() || !airframe.GetComponent<JetChassis>().HasRequiredSockets)
                throw new InvalidOperationException("STRIKEART01: incomplete generated prefabs.");
            AssetDatabase.SaveAssets();
        }
        private static Transform Socket(Transform parent, string name, float x, float y, float z)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false); node.localPosition = new Vector3(x,y,z); return node;
        }
        private static void GuardNew(string path)
        {
            if (File.Exists(path) || File.Exists(path + ".meta"))
                throw new InvalidOperationException("STRIKEART01: refusing to overwrite " + path);
        }
        private static Mesh MeshAsset(string name, Func<Mesh> build)
        {
            string path = Art + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh) return mesh;
            GuardNew(path); mesh = build(); mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path); return mesh;
        }
        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("STRIKEART01: missing " + path);
            return asset;
        }
        private static void CopyVisual(Transform source, Transform parent)
        {
            if (!source.gameObject.activeSelf) return;
            var node = new GameObject(source.name).transform;
            node.SetParent(parent, false);
            node.localPosition = source.localPosition; node.localRotation = source.localRotation; node.localScale = source.localScale;
            var filter = source.GetComponent<MeshFilter>(); var renderer = source.GetComponent<MeshRenderer>();
            if (filter && filter.sharedMesh && renderer && renderer.enabled)
            {
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            }
            foreach (Transform child in source) CopyVisual(child, node);
        }

        // +Z is forward, +Y up, same scale convention as Lynx. The strike aircraft
        // has a broad cranked wing, twin shoulder engines and a recessed dorsal bay.
        private static Mesh BuildAirframe()
        {
            var b = new Builder();
            b.Loft(0f, new[] {
                R(-7.3f,.03f,.42f,.25f), R(-5.4f,0f,1.05f,.52f), R(-1.6f,0f,1.60f,.76f),
                R(2.8f,.08f,1.50f,.80f), R(5.3f,.15f,1.16f,.66f), R(7.5f,.05f,.65f,.38f), R(9.25f,0f,.07f,.06f)
            }, Paint.Hull, Paint.Shadow, Paint.Ivory);
            // Low, long two-seat canopy on the projecting nose.
            b.Loft(0f, new[] { R(3.2f,.69f,.57f,.14f), R(4.05f,.98f,.77f,.53f),
                R(5.6f,.94f,.68f,.44f), R(7.05f,.55f,.29f,.10f) }, Paint.Glass, Paint.Shadow, Paint.Glass);
            b.Loft(0f, new[] { R(4.65f,1.06f,.79f,.43f), R(4.80f,1.06f,.78f,.43f) }, Paint.Shadow, Paint.Shadow, Paint.Shadow);
            // Exposed support rails and forward/aft saddle in the central bay.
            foreach (float s in new[] {-1f,1f})
            {
                b.Panel(s, new[] { P(.65f,2.4f),P(1.14f,2.1f),P(1.14f,-4.7f),P(.65f,-5.1f) }, .91f,.66f,Paint.Shadow,Paint.Shadow);
                b.Panel(s, new[] { P(1.25f,4.0f),P(5.4f,1.9f),P(5.4f,-5.1f),P(1.25f,-4.7f) }, .12f,-.42f,Paint.Hull,Paint.Shadow);
                b.Panel(s, new[] { P(5.4f,1.9f),P(10.4f,-2.4f),P(9.8f,-4.2f),P(5.4f,-5.1f) }, .12f,-.22f,Paint.Ivory,Paint.Shadow);
                // Broad contrasting swept panel; thin top paint, not a separate wing.
                b.Panel(s, new[] { P(5.6f,1.45f),P(8.95f,-1.47f),P(8.55f,-2.12f),P(5.6f,.25f) }, .145f,.125f,Paint.Hull,Paint.Hull);
                b.Panel(s, new[] { P(9.15f,-1.35f),P(10.4f,-2.4f),P(9.8f,-4.2f),P(8.7f,-4.42f) }, .15f,.125f,Paint.Orange,Paint.Orange);
                b.Panel(s, new[] { P(5.65f,-3.35f),P(8.45f,-2.78f),P(8.15f,-4.1f),P(5.65f,-4.65f) }, .15f,.125f,Paint.Shadow,Paint.Shadow);
                // Small forward chines/canards keep the narrow nose and broad shoulders distinct.
                b.Panel(s, new[] { P(.95f,6.35f),P(3.25f,4.25f),P(2.9f,3.55f),P(1.20f,4.45f) }, .22f,-.03f,Paint.Ivory,Paint.Shadow);
                b.Panel(s, new[] { P(2.7f,4.72f),P(3.25f,4.25f),P(2.9f,3.55f),P(2.45f,3.8f) }, .25f,.225f,Paint.Orange,Paint.Orange);
                float x=s*3.2f;
                // Thick angular nacelles, light upper armor and dark intake face.
                b.Loft(x, new[] { R(-7.5f,.22f,.72f,.60f), R(-6.7f,.22f,1.10f,.88f),
                    R(-1.0f,.33f,1.17f,.91f),R(2.35f,.34f,1.02f,.83f),R(3.05f,.35f,.80f,.58f) }, Paint.Hull, Paint.Shadow, Paint.Ivory);
                b.Loft(x, new[] { R(3.04f,.35f,.70f,.47f), R(3.11f,.35f,.67f,.44f) }, Paint.Black,Paint.Black,Paint.Black);
                b.Loft(x, new[] { R(-7.7f,.22f,.57f,.48f), R(-7.49f,.22f,.71f,.59f) }, Paint.Metal,Paint.Metal,Paint.Metal);
                b.Loft(x, new[] { R(-7.73f,.22f,.45f,.37f), R(-7.69f,.22f,.46f,.38f) }, Paint.Black,Paint.Black,Paint.Black);
                // Canted twin tails: wing-rooted, orange caps, no high-frequency decoration.
                b.Fin(s, new[] { new Vector2(.76f,-3.9f),new Vector2(3.35f,-5.55f),
                    new Vector2(3.35f,-6.55f),new Vector2(.76f,-7.0f) }, 3.52f,.40f,.25f,Paint.Hull);
                b.Fin(s, new[] { new Vector2(2.83f,-5.23f),new Vector2(3.35f,-5.55f),
                    new Vector2(3.35f,-6.55f),new Vector2(2.83f,-6.63f) },3.52f,.40f,.28f,Paint.Orange);
                b.Panel(s,new[] {P(4.0f,-5.3f),P(6.6f,-6.25f),P(6.15f,-7.05f),P(3.8f,-7.45f)}, .14f,-.12f,Paint.Ivory,Paint.Shadow);
            }
            return b.Mesh();
        }
        private static Mesh BuildRound()
        {
            var b = new Builder();
            b.Loft(0f,new[] {R(-4.45f,0f,.48f,.48f),R(-3.65f,0f,.67f,.67f),R(1.65f,0f,.67f,.67f),
                R(2.95f,0f,.46f,.46f),R(3.85f,0f,.06f,.06f)},Paint.Ivory,Paint.Hull,Paint.Ivory);
            b.Loft(0f,new[]{R(.65f,0f,.69f,.69f),R(.98f,0f,.69f,.69f)},Paint.Orange,Paint.Orange,Paint.Orange);
            b.Loft(0f,new[]{R(-4.52f,0f,.43f,.43f),R(-4.42f,0f,.49f,.49f)},Paint.Metal,Paint.Black,Paint.Metal);
            b.Loft(0f,new[]{R(-4.55f,0f,.31f,.31f),R(-4.51f,0f,.31f,.31f)},Paint.Black,Paint.Black,Paint.Black);
            foreach(float s in new[]{-1f,1f})
                b.Panel(s,new[]{P(.50f,-2.55f),P(1.35f,-3.58f),P(1.35f,-4.02f),P(.50f,-4.10f)},.055f,-.055f,Paint.Hull,Paint.Shadow);
            b.Fin(1f,new[]{new Vector2(.47f,-2.6f),new Vector2(1.22f,-3.5f),new Vector2(1.22f,-3.95f),new Vector2(.47f,-4.05f)},0f,0f,.10f,Paint.Hull);
            return b.Mesh();
        }
        private static Vector2 P(float x,float z) => new Vector2(x,z);
        private static Vector4 R(float z,float y,float rx,float ry) => new Vector4(z,y,rx,ry);

        // Flat-shaded native mesh builder. Each convex piece supplies its own
        // interior point so mirrored faces retain outward winding.
        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] triangles = new List<int>[PaintNames.Length];
            internal Builder() { for(int i=0;i<triangles.Length;i++) triangles[i]=new List<int>(); }
            private void Face(Vector3[] face,Vector3 inside,Paint paint)
            {
                for(int i=1;i+1<face.Length;i++)
                {
                    Vector3 a=face[0], b=face[i], c=face[i+1];
                    Vector3 normal=Vector3.Cross(b-a,c-a);
                    if(normal.sqrMagnitude<.00000001f) continue;
                    if(Vector3.Dot(normal,(a+b+c)/3f-inside)<0f) { Vector3 t=b;b=c;c=t; }
                    int n=vertices.Count; vertices.Add(a);vertices.Add(b);vertices.Add(c);
                    var slot=triangles[(int)paint];slot.Add(n);slot.Add(n+1);slot.Add(n+2);
                }
            }
            private static Vector3 Mean(Vector3[] a,Vector3[] b)
            {
                Vector3 p=Vector3.zero;foreach(var v in a)p+=v;foreach(var v in b)p+=v;
                return p/(a.Length+b.Length);
            }
            private void Join(Vector3[] a,Vector3[] b,Paint upper,Paint lower,bool caps=true)
            {
                Vector3 center=Mean(a,b);
                if(caps){Face(a,center,lower);Face(b,center,upper);}
                for(int i=0;i<a.Length;i++)
                {
                    int j=(i+1)%a.Length;
                    var face=new[]{a[i],a[j],b[j],b[i]};
                    Face(face,center,(a[i].y+a[j].y+b[j].y+b[i].y)*.25f>=center.y?upper:lower);
                }
            }
            internal void Loft(float x,Vector4[] rings,Paint upper,Paint lower,Paint cap)
            {
                const int n=8; var slices=new Vector3[rings.Length][];
                for(int i=0;i<rings.Length;i++)
                {
                    var r=rings[i];slices[i]=new Vector3[n];
                    for(int j=0;j<n;j++)
                    {
                        float theta=(j+.5f)*2f*Mathf.PI/n;
                        slices[i][j]=new Vector3(x+Mathf.Cos(theta)*r.z,r.y+Mathf.Sin(theta)*r.w,r.x);
                    }
                }
                for(int i=1;i<slices.Length;i++)Join(slices[i-1],slices[i],upper,lower,false);
                Face(slices[0],Mean(slices[0],slices[1]),cap);
                Face(slices[slices.Length-1],Mean(slices[slices.Length-2],slices[slices.Length-1]),cap);
            }
            internal void Panel(float sign,Vector2[] plan,float top,float bottom,Paint upper,Paint lower)
            {
                var a=new Vector3[plan.Length];var b=new Vector3[plan.Length];
                for(int i=0;i<plan.Length;i++){a[i]=new Vector3(sign*plan[i].x,bottom,plan[i].y);b[i]=new Vector3(sign*plan[i].x,top,plan[i].y);}
                Join(a,b,upper,lower);
            }
            internal void Fin(float sign,Vector2[] profile,float rootX,float cant,float thickness,Paint color)
            {
                var a=new Vector3[profile.Length];var b=new Vector3[profile.Length];
                for(int i=0;i<profile.Length;i++)
                {
                    float x=sign*(rootX+profile[i].x*cant);
                    a[i]=new Vector3(x-thickness*.5f,profile[i].x,profile[i].y);
                    b[i]=new Vector3(x+thickness*.5f,profile[i].x,profile[i].y);
                }
                Join(a,b,color,color);
            }
            internal Mesh Mesh()
            {
                var mesh=new Mesh();mesh.SetVertices(vertices);mesh.subMeshCount=triangles.Length;
                for(int i=0;i<triangles.Length;i++)mesh.SetTriangles(triangles[i],i,false);
                mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
            }
        }
    }
}
