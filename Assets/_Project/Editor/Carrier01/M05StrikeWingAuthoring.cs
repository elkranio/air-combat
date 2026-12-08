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
    // STRIKEART02: editable native meshes and prefabs, not combat logic.
    public static class M05StrikeWingAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Art = Root + "Art/Aircraft/SB02_StrikeWing";
        private const string AirframePath = Root + "Prefabs/Chassis/SB02_StrikeWing.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/M05StrikeWingReview.unity";
        private enum Paint { Hull, Shadow, Ivory, Orange, Glass, Metal, Black }
        private static readonly string[] PaintNames = { "Hull", "Shadow", "Ivory", "Orange", "Glass", "Metal", "Black" };
        private static readonly Color32[] PaintColors = {
            new Color32(53, 78, 91, 255), new Color32(32, 45, 54, 255),
            new Color32(161, 185, 190, 255), new Color32(238, 112, 36, 255),
            new Color32(29, 151, 172, 255), new Color32(109, 128, 135, 255),
            new Color32(20, 28, 36, 255)
        };

        [MenuItem("Air Combat/Sandbox/Art/M05 Strike aircraft (STRIKEART02)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("STRIKEART02: exit Play Mode and finish compiling first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("STRIKEART02: save or discard dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("STRIKEART02: refusing to overwrite an unimported scene.");
            var lynx = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var lynxVisual = lynx.transform.Find("JetVisual");
            var lights = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!lynxVisual || !sourceCamera || lynxVisual.GetComponentsInChildren<MeshFilter>(true).Length == 0)
                throw new InvalidOperationException("STRIKEART02: missing shared reference geometry or camera.");
            var airframe = Bake();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lights, scene);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "STRIKEART02 / neutral review floor";
            floor.transform.SetPositionAndRotation(new Vector3(0f, -3f, 0f), Quaternion.identity);
            floor.transform.localScale = new Vector3(35f, 1f, 35f);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.GetComponent<MeshRenderer>().sharedMaterial = Require<Material>(Art + "/Shadow.mat");

            var display = new GameObject("Strike Wing / display pivot");
            display.transform.position = new Vector3(-16f, 0f, 0f);
            var jet = (GameObject)PrefabUtility.InstantiatePrefab(airframe, scene);
            jet.transform.SetParent(display.transform, false);
            jet.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(jet.transform);

            var reference = new GameObject("Lynx / original scale reference");
            reference.transform.position = new Vector3(16f, 0f, 0f);
            CopyVisual(lynxVisual, reference.transform);
            var cameraObject = new GameObject("STRIKEART02 / review camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.enabled = true; camera.targetTexture = null; camera.orthographic = true;
            camera.farClipPlane = Mathf.Max(2000f, camera.farClipPlane);
            var review = new GameObject("STRIKEART02 / review controls").AddComponent<M05StrikeWingReview>();
            review.Configure(camera, display.transform, reference.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("STRIKEART02: save failed.");
            Selection.activeGameObject = jet;
            Debug.Log("STRIKEART02: Flying wing saved. F6 scale / F7 yaw / F8 pitch / R reset.");
        }

        // Intentional art revision only. Keep the saved scene, prefab, material
        // references, mesh GUID and chassis sockets; never rebake on scene load.
        [MenuItem("Air Combat/Authoring/Strike Wing/Rebuild integrated airframe")]
        public static void RebuildAirframe()
        {
            OpenOrCreate(); // clean Edit Mode guard; open existing review or create it once
            var prefab = Require<GameObject>(AirframePath);
            var mesh = Require<Mesh>(Art + "/StrikeWing_Airframe.asset");
            var filter = prefab.GetComponent<MeshFilter>();
            var renderer = prefab.GetComponent<MeshRenderer>();
            if (!filter || filter.sharedMesh != mesh || !renderer ||
                renderer.sharedMaterials.Length != PaintNames.Length)
                throw new InvalidOperationException("STRIKEART04: unexpected SB02 mesh/material binding.");
            var revision = BuildAirframe();
            try
            {
                // Copy geometry, not asset identity. Materials remain on the prefab.
                Undo.RecordObject(mesh, "STRIKEART04 swept wing");
                mesh.Clear();
                mesh.vertices = revision.vertices;
                mesh.subMeshCount = revision.subMeshCount;
                for (int i = 0; i < revision.subMeshCount; i++)
                    mesh.SetTriangles(revision.GetTriangles(i), i, false);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(revision); }
            SceneView.RepaintAll();
            Debug.Log("STRIKEART04: SB02 swept W-wing updated in place. Play to review.", prefab);
        }

        // Create once. Existing authored geometry, materials and prefabs are never overwritten automatically.
        private static GameObject Bake()
        {
            if (!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder(Root + "Art/Aircraft", "SB02_StrikeWing");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("STRIKEART02: missing URP/Lit shader.");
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
            var airframe = AssetDatabase.LoadAssetAtPath<GameObject>(AirframePath);
            if (!airframe)
            {
                GuardNew(AirframePath);
                var mesh = MeshAsset("StrikeWing_Airframe", BuildAirframe);
                var obj = new GameObject("SB02_StrikeWing", typeof(MeshFilter), typeof(MeshRenderer));
                try
                {
                    obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                    obj.GetComponent<MeshRenderer>().sharedMaterials = materials;
                    var chassis = obj.AddComponent<JetChassis>();
                    var mounts = new GameObject("Hardpoints").transform;
                    mounts.SetParent(obj.transform, false);
                    // Visual contract only; unused gun sockets keep JetChassis compatible.
                    chassis.SetAuthoringSockets(Socket(mounts, "Autocannon_L", -1.05f, -.3f, 5.0f),
                        Socket(mounts, "Autocannon_R", 1.05f, -.3f, 5.0f),
                        Socket(mounts, "Gauss", 0f, -.25f, 6.5f),
                        Socket(mounts, "StrikeMount", 0f, -.65f, -.55f),
                        Socket(mounts, "Engine_L", -2.35f, .08f, -6.08f),
                        Socket(mounts, "Engine_R", 2.35f, .08f, -6.08f));
                    airframe = PrefabUtility.SaveAsPrefabAsset(obj, AirframePath);
                }
                finally { Object.DestroyImmediate(obj); }
            }
            if (!airframe || !airframe.GetComponent<JetChassis>() || !airframe.GetComponent<JetChassis>().HasRequiredSockets)
                throw new InvalidOperationException("STRIKEART02: incomplete generated prefab.");
            AssetDatabase.SaveAssets();
            return airframe;
        }
        private static Transform Socket(Transform parent, string name, float x, float y, float z)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false); node.localPosition = new Vector3(x,y,z); return node;
        }
        private static void GuardNew(string path)
        {
            if (File.Exists(path) || File.Exists(path + ".meta"))
                throw new InvalidOperationException("STRIKEART02: refusing to overwrite " + path);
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
            if (!asset) throw new InvalidOperationException("STRIKEART02: missing " + path);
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

        // STRIKEART04: a wide swept blade with a deliberate W-shaped aft edge.
        // Span 23.6u; nose-to-exhaust length 12.73u. Each station is
        // (span X, leading Z, trailing Z, maximum thickness Y).
        private static readonly Vector4[] WingStations = {
            new Vector4(0f,6.6f,-3.65f,.91f),
            new Vector4(1.65f,5.19f,-6.08f,.96f),
            new Vector4(3.05f,4.0f,-6.08f,.84f),
            new Vector4(4.95f,2.38f,-3.68f,.56f),
            new Vector4(7.05f,.59f,-5.15f,.34f),
            new Vector4(9.6f,-1.58f,-4.32f,.16f),
            new Vector4(10.95f,-2.73f,-3.87f,.095f),
            new Vector4(11.8f,-3.45f,-3.62f,.035f)
        };
        private static Mesh BuildAirframe()
        {
            var b = new Builder();
            b.Wing(WingStations);
            // Small, low canopy, rather than a fighter-sized bubble on the wing.
            b.Loft(0f,new[]{R(2.1f,.91f,.38f,.12f),R(2.85f,.91f,.63f,.23f),
                R(3.65f,.81f,.60f,.22f),R(4.4f,.63f,.25f,.09f)},Paint.Glass,Paint.Shadow,Paint.Glass);
            b.Loft(0f,new[]{R(3.13f,.885f,.635f,.235f),R(3.20f,.88f,.632f,.235f)},Paint.Shadow,Paint.Shadow,Paint.Shadow);
            foreach(float sign in new[]{-1f,1f})
            {
                // Flush rectangular exhaust mouths at the aft edge. The wing's
                // dark upper exhaust ramp is part of the continuous airfoil.
                // Preserve both existing nozzle sockets (+/-2.35, .08, -6.08).
                b.Panel(sign,new[]{P(1.78f,-5.82f),P(2.92f,-5.82f),P(2.92f,-6.13f),P(1.78f,-6.13f)},
                    .12f,-.09f,Paint.Black,Paint.Black);
            }
            // No visible round or open dorsal bay. Belly release socket is authored
            // separately; two dark belly panels read as closed bay doors from below.
            foreach(float sign in new[]{-1f,1f})
                b.Panel(sign,new[]{P(.035f,2.0f),P(.70f,1.9f),P(.70f,-3.2f),P(.035f,-3.3f)},-.49f,-.63f,Paint.Shadow,Paint.Shadow);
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
            internal void Wing(Vector4[] stations)
            {
                foreach (float sign in new[]{-1f,1f})
                {
                    Vector3[] previous=null;
                    for(int i=0;i<stations.Length;i++)
                    {
                        var st=stations[i]; float x=sign*st.x, l=st.y, t=st.z, h=st.w;
                        Vector3 Point(float chord,float height) => new Vector3(x,h*height,Mathf.Lerp(l,t,chord));
                        var section=new[]{Point(0f,0f),Point(.15f,.60f),Point(.45f,1f),
                            Point(.78f,.40f),Point(1f,0f),Point(.74f,-.48f),Point(.30f,-.65f)};
                        if(previous!=null)
                        {
                            var center=Mean(previous,section);
                            for(int k=0;k<section.Length;k++)
                            {
                                int j=(k+1)%section.Length;
                                Paint paint=k>=4?Paint.Shadow:Paint.Hull;
                                // Restrained recognition band at each tip; contrasting
                                // leading-edge facets give the dark silhouette depth.
                                if(k<4 && i==stations.Length-1) paint=Paint.Orange;
                                else if(k==0 && i>=4) paint=Paint.Ivory;
                                // The inner straight aft edge is the exhaust bay.
                                // Split the rear facet along its chord, so the dark
                                // ramp follows the actual surface without a nacelle.
                                // A shorter, subtle strip marks the outer elevons.
                                if(k==3 && (i==2 || i==5 || i==6))
                                {
                                    float cut=i==2?.59f:.82f;
                                    var a=Vector3.Lerp(previous[k],previous[j],cut);
                                    var b=Vector3.Lerp(section[k],section[j],cut);
                                    Face(new[]{previous[k],a,b,section[k]},center,paint);
                                    Face(new[]{a,previous[j],section[j],b},center,i==2?Paint.Black:Paint.Shadow);
                                }
                                else Face(new[]{previous[k],previous[j],section[j],section[k]},center,paint);
                            }
                            if(i==stations.Length-1)Face(section,center,Paint.Shadow);
                        }
                        previous=section;
                    }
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
            internal Mesh Mesh()
            {
                var mesh=new Mesh();mesh.SetVertices(vertices);mesh.subMeshCount=triangles.Length;
                for(int i=0;i<triangles.Length;i++)mesh.SetTriangles(triangles[i],i,false);
                mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
            }
        }
    }
}
