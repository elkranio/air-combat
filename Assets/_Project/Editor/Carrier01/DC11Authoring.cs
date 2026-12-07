using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class DC11Authoring
    {
        private const string Root = "Assets/_Project/";
        internal const string ScenePath = Root+"Scenes/Sandboxes/CarrierComparisonSandbox.unity";
        private const string ArtRoot = Root+"Art/Environment/DC11_Carriers";
        private const string PrefabA = Root+"Prefabs/Environment/DC11_A_NavalCarrier.prefab";
        private const string PrefabB = Root+"Prefabs/Environment/DC11_B_AssaultCarrier.prefab";
        private const string PrefabA2 = Root+"Prefabs/Environment/DC11_A2_NavalCarrierRefined.prefab";
        private const string Baseline = Root+"Prefabs/Environment/DC01_Carrier.prefab";
        private const string VtolPath = Root+"Prefabs/Aircraft/DC07_B_Harrier.prefab";
        private const string GameCamera = Root+"Prefabs/Camera/ArcadeCameraRig.prefab";

        [MenuItem("Air Combat/Sandbox/Art/Carrier/DC11 Carrier Comparison")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            BakeAndOpen();
        }

        // Batch entry. Existing authored scenes are opened as-is.
        public static void BakeAndOpen()
        {
            BakeVariants();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                EditorSceneManager.OpenScene(ScenePath);
            else CreateScene();
        }

        [MenuItem("Air Combat/Authoring/Carrier/DC11 Bake Variants")]
        public static void BakeVariants()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("DC11: URP Lit is unavailable.");
            var naval=DC11NavalGeometry.Build();
            var assault=DC11AssaultGeometry.Build();
            Bake(naval,ArtRoot+"/A_Naval",PrefabA,shader);
            Bake(assault,ArtRoot+"/B_Assault",PrefabB,shader);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Air Combat/Authoring/Carrier/DC11b Bake and Install A2")]
        public static void BakeRefinedFromMenu()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BakeRefinedAndInstall();
        }

        public static void BakeRefinedAndInstall()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("DC11b: URP Lit is unavailable.");
            var refined = DC11RefinedGeometry.Build(Require<GameObject>(Baseline));
            Bake(refined, ArtRoot+"/A2_Refined", PrefabA2, shader);
            var lamp = Require<Material>(ArtRoot+"/A2_Refined/Lamp.mat");
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(.22f,.58f,.52f));
            EditorUtility.SetDirty(lamp);
            AssetDatabase.SaveAssets();

            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var comparison = scene.GetRootGameObjects().Select(root => root.GetComponent<CarrierComparisonSandbox>()).Single(root => root);
            var serialized = new SerializedObject(comparison);
            var carriers = serialized.FindProperty("carriers");
            if (carriers.arraySize == 4)
            {
                var installed = (Transform)carriers.GetArrayElementAtIndex(3).objectReferenceValue;
                if (!installed || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(installed) != PrefabA2)
                    throw new InvalidOperationException("DC11b: fourth comparison slot is occupied.");
                return;
            }
            if (carriers.arraySize != 3)
                throw new InvalidOperationException("DC11b: comparison must contain the original three models.");
            var naval = (Transform)carriers.GetArrayElementAtIndex(1).objectReferenceValue;
            if (!naval) throw new InvalidOperationException("DC11b: original Naval Carrier is missing.");
            var model = PlaceCarrier(PrefabA2, 3, scene, naval.rotation);
            carriers.arraySize = 4;
            carriers.GetArrayElementAtIndex(3).objectReferenceValue = model;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("DC11b comparison scene save failed.");
        }

        private static void Bake(DC11Geometry source,string folder,string prefab,Shader shader)
        {
            EnsureFolder(folder);
            var materials=new Dictionary<string,Material>();
            foreach(var pair in source.Palette)
            {
                var finish=pair.Value;
                var mat=AssetDatabase.LoadAssetAtPath<Material>($"{folder}/{pair.Key}.mat");
                if (!mat)
                {
                    mat=new Material(shader);
                    AssetDatabase.CreateAsset(mat,$"{folder}/{pair.Key}.mat");
                }
                mat.name=pair.Key;
                if(!ColorUtility.TryParseHtmlString("#"+finish.Hex,out Color color))
                    throw new InvalidOperationException($"DC11: invalid palette {pair.Key}.");
                mat.SetColor("_BaseColor",color);
                mat.SetFloat("_Metallic",finish.Metal);
                mat.SetFloat("_Smoothness",finish.Smoothness);
                EditorUtility.SetDirty(mat);
                materials.Add(pair.Key,mat);
            }

            var root=new GameObject(Path.GetFileNameWithoutExtension(prefab));
            int triangles=0;
            try
            {
                foreach(var part in source.Parts)
                {
                    string path=$"{folder}/{part.Name}.asset";
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!mesh)
                    {
                        mesh=new Mesh();
                        AssetDatabase.CreateAsset(mesh,path);
                    }
                    mesh.Clear();
                    mesh.name=part.Name;
                    mesh.indexFormat=part.Vertices.Count>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.SetVertices(part.Vertices);
                    mesh.subMeshCount=part.Slots.Count;
                    int slot=0;
                    var paint=new Material[part.Slots.Count];
                    foreach(var materialSlot in part.Slots)
                    {
                        mesh.SetTriangles(materialSlot.Value,slot,false);
                        triangles+=materialSlot.Value.Count/3;
                        paint[slot++]=materials[materialSlot.Key];
                    }
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    var child=new GameObject(part.Name,typeof(MeshFilter),typeof(MeshRenderer));
                    child.transform.SetParent(root.transform,false);
                    child.transform.localPosition=part.Pivot;
                    child.GetComponent<MeshFilter>().sharedMesh=mesh;
                    child.GetComponent<MeshRenderer>().sharedMaterials=paint;
                }
                foreach(var socket in source.Sockets)
                {
                    Transform parent=string.IsNullOrEmpty(socket.parent) ? root.transform : root.transform.Find(socket.parent);
                    if (!parent) throw new InvalidOperationException($"DC11: missing socket parent for {socket.name}.");
                    var node=new GameObject(socket.name).transform;
                    node.SetParent(parent,false);
                    node.localPosition=socket.position;
                }
                if(!PrefabUtility.SaveAsPrefabAsset(root,prefab)) throw new IOException("DC11 prefab save failed: "+prefab);
                Debug.Log($"DC11 baked {root.name}: {source.Parts.Count} mesh assemblies, {triangles} triangles.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void CreateScene()
        {
            if (File.Exists(ScenePath) || File.Exists(ScenePath+".meta"))
                throw new IOException("DC11 will open an existing imported scene, or create a new one.");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var sea=GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name="Comparison / ocean";
            sea.transform.position=new Vector3(0,-.12f,0);
            sea.transform.localScale=new Vector3(360,1,360);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            var seaRenderer=sea.GetComponent<MeshRenderer>();
            seaRenderer.sharedMaterial=Require<Material>(Root+"Art/Environment/Mission05_Airshow/Sea.mat");
            seaRenderer.shadowCastingMode=ShadowCastingMode.Off;

            var light=Require<GameObject>(Root+"Prefabs/Environment/CombatLightingRig.prefab");
            PrefabUtility.InstantiatePrefab(light,scene);
            var models = new[] {Baseline,PrefabA,PrefabB}.Select((path,index)=>PlaceCarrier(path,index,scene)).ToArray();
            var lynx=new GameObject("Lynx / shared scale reference");
            lynx.transform.SetPositionAndRotation(new Vector3(-37,73,-80),Quaternion.Euler(0,24,0));
            CopyMeshes(Require<GameObject>(Root+"Prefabs/Aircraft/PlayerLynx_Combat.prefab").transform.Find("JetVisual"),lynx.transform);
            var cameraObject=new GameObject("Comparison / shared camera",typeof(Camera));
            cameraObject.tag="MainCamera";
            var camera=cameraObject.GetComponent<Camera>();
            camera.CopyFrom(Require<GameObject>(GameCamera).GetComponent<Camera>());
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.13f,.24f,.32f);
            camera.farClipPlane=Mathf.Max(1300f,camera.farClipPlane);
            new GameObject("DC11 / Carrier Comparison").AddComponent<CarrierComparisonSandbox>().Configure(models,camera,lynx);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("DC11 comparison scene save failed.");
        }

        private static Transform PlaceCarrier(string path,int index,Scene scene,Quaternion? authoredRotation=null)
        {
            var model=(GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(path),scene);
            // Same oblique yaw as the accepted flight preview, used in every shot.
            model.transform.rotation=authoredRotation ?? Quaternion.Euler(0,20,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            var lift=model.transform.Find("GroupLift");
            var vtol=Require<GameObject>(VtolPath);
            float seat=-vtol.GetComponent<MeshFilter>().sharedMesh.bounds.min.y;
            for(int i=1;i<=6;i++)
            {
                var socket=lift.Find($"VTOL_{i:00}");
                if (!socket) throw new InvalidOperationException($"DC11: missing {model.name}/VTOL_{i:00}.");
                var aircraft=(GameObject)PrefabUtility.InstantiatePrefab(vtol,scene);
                aircraft.name=$"VTOL / bay {i:00}";
                aircraft.transform.SetParent(socket,false);
                aircraft.transform.localPosition=new Vector3(0,seat,0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(aircraft.transform);
            }
            model.SetActive(index==0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            return model.transform;
        }

        private static void CopyMeshes(Transform source,Transform target)
        {
            if (!source) throw new InvalidOperationException("DC11: missing shared Lynx visual.");
            foreach(Transform child in source)
            {
                if(!child.gameObject.activeSelf) continue;
                var clone=new GameObject(child.name).transform;
                clone.SetParent(target,false);
                clone.localPosition=child.localPosition;
                clone.localRotation=child.localRotation;
                clone.localScale=child.localScale;
                if(child.TryGetComponent(out MeshFilter filter))
                    clone.gameObject.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                if(child.TryGetComponent(out MeshRenderer mesh))
                    clone.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mesh.sharedMaterials;
                CopyMeshes(child,clone);
            }
        }

        private static T Require<T>(string path) where T:Object
        {
            var item=AssetDatabase.LoadAssetAtPath<T>(path);
            return item ? item : throw new IOException("DC11 required asset missing: "+path);
        }

        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path)) return;
            int slash=path.LastIndexOf('/');
            EnsureFolder(path.Substring(0,slash));
            AssetDatabase.CreateFolder(path.Substring(0,slash),path.Substring(slash+1));
        }
    }
}
