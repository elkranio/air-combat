using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // WATCHER03: original W0 geometry; refresh paint comparison in place.
    public static class WatcherPaintAuthoring
    {
        const string Root = "Assets/_Project/";
        const string Source = Root + "Art/Aircraft/Dominion/RE01_Watcher/";
        const string Output = Source + "PaintReview";
        const string ScenePath = Root + "Scenes/Sandboxes/WatcherPaintSandbox.unity";
        static readonly string[] Names = { "R1 / RED NOSE RECON", "R2 / THIN BARS", "R3 / RED SPINE" };
        static readonly string[] PreviousNames = { "P1 / RECON", "P2 / MILITARY", "P3 / DOMINION" };
        static readonly Color32 Burgundy = new Color32(112,37,54,255);
        static readonly Color32 Recon = new Color32(172,177,177,255);

        [MenuItem("Air Combat/Sandbox/Art/Watcher paint comparison")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("WATCHER03: use saved Edit Mode after successful compilation.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("WATCHER03: save dirty scenes first.");
            var existing = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if(existing) { RefreshExisting(); return; }
            RefuseUnimported(ScenePath);
            var original = Require<GameObject>(Source+"RE01_Watcher.prefab");
            var combat = Require<GameObject>(Root+"Prefabs/Aircraft/RE01_Watcher_Combat.prefab");
            var rotor = combat.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="PusherRotor");
            var hull = Require<Material>(Source+"RE01_Hull.mat");
            var upper = Require<Material>(Source+"RE01_Upper.mat");
            var gold = Require<Material>(Source+"RE01_Gold.mat");
            var lighting = Require<GameObject>(Root+"Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root+"Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            var floor = Require<Material>(Root+"Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            if(!sourceCamera || !rotor.GetComponent<MeshFilter>().sharedMesh || !rotor.GetComponent<MeshRenderer>().sharedMaterial)
                throw new InvalidOperationException("WATCHER03: missing camera or rotor.");
            if(!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder(Source.TrimEnd('/'),"PaintReview");
            // Reuse the exact original render geometry, including the original flat facets and split material slots.
            var filters = original.GetComponentsInChildren<MeshFilter>(true);
            var paintFilters = filters.Where(f=>f.GetComponent<MeshRenderer>() && f.GetComponent<MeshRenderer>().sharedMaterials.Any(m=>m==hull||m==upper||m==gold)).ToArray();
            if(paintFilters.Length!=3) throw new InvalidOperationException("WATCHER03: expected Hull, Upper and Gold render meshes.");
            var uvMeshes = paintFilters.ToDictionary(f=>f.name,f=>BakeUV(f,original.transform));
            var palettes = new Material[3];
            for(int i=0;i<3;i++) palettes[i]=BakeMaterial(hull,BakeMap(i),i);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lighting,scene);
            var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name="WATCHER03 / comparison floor";
            ground.transform.position=new Vector3(0,-4.5f,0);
            ground.transform.localScale=new Vector3(35,1,35);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<MeshRenderer>().sharedMaterial=floor;
            var displays=new Transform[4];
            for(int i=0;i<4;i++)
            {
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(original,scene);
                obj.name=i==0?"W0 / Original":Names[i-1];
                obj.transform.position=new Vector3(i%2==0?-19f:19f,0,i<2?18f:-18f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
                foreach(var f in obj.GetComponentsInChildren<MeshFilter>(true))
                {
                    var r=f.GetComponent<MeshRenderer>();
                    if(!r)continue;
                    var mats=r.sharedMaterials;
                    if(i==0)
                    {
                        // Match accepted W0 in WATCHER01, which neutralized the gold accent.
                        for(int k=0;k<mats.Length;k++)if(mats[k]==gold)mats[k]=upper;
                    }
                    else if(uvMeshes.TryGetValue(f.name,out var mesh))
                    {
                        f.sharedMesh=mesh;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(f);
                        for(int k=0;k<mats.Length;k++)if(mats[k]==hull||mats[k]==upper||mats[k]==gold)mats[k]=palettes[i-1];
                    }
                    r.sharedMaterials=mats;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                var prop=new GameObject("PusherRotor",typeof(MeshFilter),typeof(MeshRenderer));
                prop.transform.SetParent(obj.transform,false);
                prop.transform.localPosition=rotor.localPosition;
                prop.transform.localRotation=rotor.localRotation;
                prop.transform.localScale=rotor.localScale;
                prop.GetComponent<MeshFilter>().sharedMesh=rotor.GetComponent<MeshFilter>().sharedMesh;
                prop.GetComponent<MeshRenderer>().sharedMaterial=rotor.GetComponent<MeshRenderer>().sharedMaterial;
                prop.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                displays[i]=obj.transform;
            }
            var cameraObject=new GameObject("WATCHER03 / art camera",typeof(Camera),typeof(AudioListener));
            cameraObject.tag="MainCamera";
            var cam=cameraObject.GetComponent<Camera>();cam.CopyFrom(sourceCamera);cam.orthographic=true;
            new GameObject("WATCHER03 / controls").AddComponent<WatcherShapeComparison>()
                .Configure(cam,displays,new[]{"W0 / ORIGINAL",Names[0],Names[1],Names[2]},"WATCHER03 / RED NOSE RECON");
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new InvalidOperationException("WATCHER03: failed to save scene.");
            Selection.activeGameObject=displays[1].gameObject;
            Debug.Log("WATCHER03: three paint recipes and W0 saved; original shape scene preserved. F6 scale / F7 turn / F8 top / R reset.");
        }

        // A saved WATCHER02 scene already has the correct geometry, rotor, lighting and rig.
        // Validate its display slots before changing any asset or binding; keep its scene GUID.
        static void RefreshExisting()
        {
            var scene = SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var control = roots.SelectMany(r => r.GetComponentsInChildren<WatcherShapeComparison>(true)).Single();
            var cam = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single(c => c.CompareTag("MainCamera"));
            var displays = new Transform[4];
            displays[0] = roots.Single(r => r.name == "W0 / Original").transform;
            var paintNames = new[] { "Hull", "Upper", "Gold" };
            var slots = new MeshRenderer[3,3];
            var sourceMat = Require<Material>(Source + "RE01_Hull.mat");
            for(int i=0;i<3;i++)
            {
                var obj = roots.Single(r => r.name == PreviousNames[i] || r.name == Names[i]);
                displays[i+1] = obj.transform;
                string oldPath = Output + "/P" + (i+1) + "_Paint.mat";
                string newPath = Output + "/R" + (i+1) + "_Paint.mat";
                foreach(var name in paintNames)
                {
                    var f = obj.GetComponentsInChildren<MeshFilter>(true).Single(m => m.name == name);
                    var r = f.GetComponent<MeshRenderer>();
                    if(!r || r.sharedMaterials.Length != 1 ||
                        f.sharedMesh != Require<Mesh>(Output + "/" + name + "_PaintUV.asset"))
                        throw new InvalidOperationException("WATCHER03: unexpected paint mesh/slot on " + obj.name + "/" + name);
                    string current = AssetDatabase.GetAssetPath(r.sharedMaterial);
                    if(current != oldPath && current != newPath)
                        throw new InvalidOperationException("WATCHER03: unexpected material on " + obj.name + "/" + name);
                    slots[i,Array.IndexOf(paintNames,name)] = r;
                }
            }
            var palettes = new Material[3];
            for(int i=0;i<3;i++) palettes[i]=BakeMaterial(sourceMat,BakeMap(i),i);
            AssetDatabase.SaveAssets();
            for(int i=0;i<3;i++)
            {
                for(int k=0;k<3;k++)
                {
                    slots[i,k].sharedMaterial=palettes[i];
                    PrefabUtility.RecordPrefabInstancePropertyModifications(slots[i,k]);
                }
                displays[i+1].gameObject.name=Names[i];
                PrefabUtility.RecordPrefabInstancePropertyModifications(displays[i+1].gameObject);
            }
            control.Configure(cam,displays,new[]{"W0 / ORIGINAL",Names[0],Names[1],Names[2]},"WATCHER03 / RED NOSE RECON");
            EditorUtility.SetDirty(control);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new InvalidOperationException("WATCHER03: failed to save scene.");
            Selection.activeGameObject=displays[1].gameObject;
            Debug.Log("WATCHER03: existing comparison updated in place; W0 and geometry unchanged.");
        }

        static Mesh BakeUV(MeshFilter f,Transform root)
        {
            var source=f.sharedMesh;
            if(!source)throw new InvalidOperationException("WATCHER03: missing mesh "+f.name);
            var mesh=Object.Instantiate(source);
            // Imported OBJ assets have Read/Write disabled in players. Editor access is permitted outside Play Mode.
            var vertices=mesh.vertices;
            var uv=new Vector2[vertices.Length];
            var matrix=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
            for(int i=0;i<vertices.Length;i++)
            {
                var p=matrix.MultiplyPoint3x4(vertices[i]);
                uv[i]=new Vector2((p.x+13f)/26f,(p.z+10f)/20f);
            }
            mesh.uv=uv;
            mesh.name=f.name+"_PaintUV";
            string path=Output+"/"+mesh.name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}
            else {RefuseUnimported(path);AssetDatabase.CreateAsset(mesh,path);}
            EditorUtility.SetDirty(mesh);return mesh;
        }
        static Texture2D BakeMap(int variant)
        {
            const int size=512;
            string path=Output+"/R"+(variant+1)+"_Paint.asset";
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!tex){RefuseUnimported(path);tex=new Texture2D(size,size,TextureFormat.RGBA32,true,false);AssetDatabase.CreateAsset(tex,path);}
            if(tex.width!=size||tex.height!=size||!tex.isReadable)throw new InvalidOperationException("WATCHER03: invalid paint texture "+path);
            tex.name="Watcher_R"+(variant+1)+"_Paint";tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=4;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)pixels[y*size+x]=Paint(variant,(x+.5f)*26f/size-13f,(y+.5f)*20f/size-10f);
            tex.SetPixels32(pixels);tex.Apply(true,false);EditorUtility.SetDirty(tex);return tex;
        }
        static Color32 Paint(int variant,float x,float z)
        {
            float a=Mathf.Abs(x);
            // +Z is forward. Full red nose wraps across both sides and belly via the existing XZ UVs.
            if(z>=5f)return Burgundy;
            // One identification band per wing, with neutral tips; no logos or ivory on the UAV.
            if(variant==0 && a>=7.4f && a<=9.4f)return Burgundy;
            if(variant==1 && a>=8.25f && a<=9.25f)return Burgundy;
            if(variant==2 && ((a>=10.55f && a<=11.35f)||(a<=.23f && z>=-7.55f)))return Burgundy;
            return Recon;
        }
        static Material BakeMaterial(Material source,Texture2D texture,int variant)
        {
            string path=Output+"/R"+(variant+1)+"_Paint.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){RefuseUnimported(path);mat=new Material(source);AssetDatabase.CreateAsset(mat,path);}
            else mat.CopyPropertiesFromMaterial(source);
            mat.name="Watcher_R"+(variant+1)+"_Paint";
            mat.SetColor("_BaseColor",Color.white);if(mat.HasProperty("_Color"))mat.SetColor("_Color",Color.white);
            mat.SetTexture("_BaseMap",texture);mat.SetTextureScale("_BaseMap",Vector2.one);mat.SetTextureOffset("_BaseMap",Vector2.zero);
            if(mat.HasProperty("_MainTex")){mat.SetTexture("_MainTex",texture);mat.SetTextureScale("_MainTex",Vector2.one);mat.SetTextureOffset("_MainTex",Vector2.zero);}
            EditorUtility.SetDirty(mat);return mat;
        }
        static T Require<T>(string path) where T:Object
        {var o=AssetDatabase.LoadAssetAtPath<T>(path);if(!o)throw new InvalidOperationException("WATCHER03: missing "+path);return o;}
        static void RefuseUnimported(string path)
        {if(File.Exists(path)||File.Exists(path+".meta"))throw new InvalidOperationException("WATCHER03: refusing to overwrite unimported "+path);}
    }
}
