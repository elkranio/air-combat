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
    // WATCHER02: original W0 geometry; all UV/material changes are review assets.
    public static class WatcherPaintAuthoring
    {
        const string Root = "Assets/_Project/";
        const string Source = Root + "Art/Aircraft/Dominion/RE01_Watcher/";
        const string Output = Source + "PaintReview";
        const string ScenePath = Root + "Scenes/Sandboxes/WatcherPaintSandbox.unity";
        static readonly string[] Names = { "P1 / RECON", "P2 / MILITARY", "P3 / DOMINION" };
        static readonly Color32 Burgundy = new Color32(112,37,54,255);
        static readonly Color32 Ivory = new Color32(217,206,180,255);
        static readonly Color32[] Base = { new Color32(172,177,177,255), new Color32(115,112,107,255), new Color32(149,155,155,255) };
        // Exact Docs/Dominion_A3.svg outline, nose-up; no separate decal geometry.
        static readonly Vector2[] Bull = { V(50,27),V(39,27),V(30,31),V(19,25),V(13,6),V(8,18),V(9,37),V(19,48),V(31,49),V(32,65),V(40,78),V(50,78),V(60,78),V(68,65),V(69,49),V(81,48),V(91,37),V(92,18),V(87,6),V(81,25),V(70,31),V(61,27) };
        static Vector2 V(float x,float y) => new Vector2(x,y);

        [MenuItem("Air Combat/Sandbox/Art/Watcher paint comparison")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("WATCHER02: use saved Edit Mode after successful compilation.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("WATCHER02: save dirty scenes first.");
            var existing = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if(existing) { EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single); return; }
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
                throw new InvalidOperationException("WATCHER02: missing camera or rotor.");
            if(!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder(Source.TrimEnd('/'),"PaintReview");
            // Reuse the exact original render geometry, including the original flat facets and split material slots.
            var filters = original.GetComponentsInChildren<MeshFilter>(true);
            var paintFilters = filters.Where(f=>f.GetComponent<MeshRenderer>() && f.GetComponent<MeshRenderer>().sharedMaterials.Any(m=>m==hull||m==upper||m==gold)).ToArray();
            if(paintFilters.Length!=3) throw new InvalidOperationException("WATCHER02: expected Hull, Upper and Gold render meshes.");
            var uvMeshes = paintFilters.ToDictionary(f=>f.name,f=>BakeUV(f,original.transform));
            var palettes = new Material[3];
            for(int i=0;i<3;i++) palettes[i]=BakeMaterial(hull,BakeMap(i),i);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lighting,scene);
            var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name="WATCHER02 / comparison floor";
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
            var cameraObject=new GameObject("WATCHER02 / art camera",typeof(Camera),typeof(AudioListener));
            cameraObject.tag="MainCamera";
            var cam=cameraObject.GetComponent<Camera>();cam.CopyFrom(sourceCamera);cam.orthographic=true;
            new GameObject("WATCHER02 / controls").AddComponent<WatcherShapeComparison>()
                .Configure(cam,displays,new[]{"W0 / ORIGINAL",Names[0],Names[1],Names[2]},"WATCHER02 / RE01 PAINT");
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new InvalidOperationException("WATCHER02: failed to save scene.");
            Selection.activeGameObject=displays[1].gameObject;
            Debug.Log("WATCHER02: three paint recipes and W0 saved; original shape scene preserved. F6 scale / F7 turn / F8 top / R reset.");
        }

        static Mesh BakeUV(MeshFilter f,Transform root)
        {
            var source=f.sharedMesh;
            if(!source)throw new InvalidOperationException("WATCHER02: missing mesh "+f.name);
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
            string path=Output+"/P"+(variant+1)+"_Paint.asset";
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!tex){RefuseUnimported(path);tex=new Texture2D(size,size,TextureFormat.RGBA32,true,false);AssetDatabase.CreateAsset(tex,path);}
            if(tex.width!=size||tex.height!=size||!tex.isReadable)throw new InvalidOperationException("WATCHER02: invalid paint texture "+path);
            tex.name="Watcher_P"+(variant+1)+"_Paint";tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=4;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)pixels[y*size+x]=Paint(variant,(x+.5f)*26f/size-13f,(y+.5f)*20f/size-10f);
            tex.SetPixels32(pixels);tex.Apply(true,false);EditorUtility.SetDirty(tex);return tex;
        }
        static Color32 Paint(int variant,float x,float z)
        {
            float a=Mathf.Abs(x);
            bool red,mark;
            if(variant==0)
            {
                red=a>=9.05f && z<2.2f && z>-2.4f;
                mark=red&&InBull(a,z,10.8f,-.35f,1.70f);
            }
            else if(variant==1)
            {
                red=a>=5.6f&&a<=8.65f&&z<2.2f&&z>-2.4f;
                mark=red&&InBull(a,z,7.1f,-.38f,2.25f);
            }
            else
            {
                // Long, restrained dorsal ID field, with small mirrored wing bars for game-scale reading.
                red=(a<1.17f&&z>=-2.7f&&z<=3.35f)||(a>=8.25f&&a<=9.25f&&z<2.2f&&z>-2.4f);
                mark=red&&InBull(x,z,0f,1.2f,1.75f);
            }
            if(mark)return Ivory;
            if(red)return Burgundy;
            return Base[variant];
        }
        static bool InBull(float x,float z,float cx,float cz,float width)
        {
            // A3 source uses x=8..92, y=6..78. Preserve its aspect ratio and orient toward +Z.
            float px=50f+(x-cx)*84f/width,py=42f-(z-cz)*84f/width;
            if(px<8||px>92||py<6||py>78)return false;
            bool inside=false;
            for(int i=0,j=Bull.Length-1;i<Bull.Length;j=i++)
            {
                var a=Bull[i];var b=Bull[j];
                if((a.y>py)!=(b.y>py)&&px<(b.x-a.x)*(py-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            return inside;
        }
        static Material BakeMaterial(Material source,Texture2D texture,int variant)
        {
            string path=Output+"/P"+(variant+1)+"_Paint.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){RefuseUnimported(path);mat=new Material(source);AssetDatabase.CreateAsset(mat,path);}
            else mat.CopyPropertiesFromMaterial(source);
            mat.name="Watcher_P"+(variant+1)+"_Paint";
            mat.SetColor("_BaseColor",Color.white);if(mat.HasProperty("_Color"))mat.SetColor("_Color",Color.white);
            mat.SetTexture("_BaseMap",texture);mat.SetTextureScale("_BaseMap",Vector2.one);mat.SetTextureOffset("_BaseMap",Vector2.zero);
            if(mat.HasProperty("_MainTex")){mat.SetTexture("_MainTex",texture);mat.SetTextureScale("_MainTex",Vector2.one);mat.SetTextureOffset("_MainTex",Vector2.zero);}
            EditorUtility.SetDirty(mat);return mat;
        }
        static T Require<T>(string path) where T:Object
        {var o=AssetDatabase.LoadAssetAtPath<T>(path);if(!o)throw new InvalidOperationException("WATCHER02: missing "+path);return o;}
        static void RefuseUnimported(string path)
        {if(File.Exists(path)||File.Exists(path+".meta"))throw new InvalidOperationException("WATCHER02: refusing to overwrite unimported "+path);}
    }
}
