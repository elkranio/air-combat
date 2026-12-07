using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace AirCombat
{
    public static class RiverStudyAuthoring
    {
        private const string Root="Assets/_Project/";
        private const string Source=Root+"Art/Environment/Mission04_BridgeOperation/";
        private const string Study=Root+"Art/Environment/WaterStudy/";
        private const string ScenePath=Root+"Scenes/Sandboxes/RiverStudySandbox.unity";
        private const string MapPath=Study+"BankField.asset", MaterialPath=Study+"RiverStudy.mat";
        private const int W=2048,H=1536;
        private const float WaterY=-16f;

        [MenuItem("Air Combat/Sandbox/Art/Water/River Study (WATERLAB01)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("WATERLAB01: exit Play Mode and finish compiling first.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("WATERLAB01: save or discard dirty scenes first.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if(SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().path!=ScenePath)
                    EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                return;
            }
            if(File.Exists(ScenePath)||File.Exists(ScenePath+".meta"))
                throw new InvalidOperationException("WATERLAB01: refusing to overwrite "+ScenePath);
            // A previous interrupted creation may have saved either or both
            // generated assets. Reuse compatible imported assets, never overwrite.
            var savedField=Existing<Texture2D>(MapPath);
            var savedMaterial=Existing<Material>(MaterialPath);
            if(savedMaterial && !savedField)
                throw new InvalidOperationException("WATERLAB01: incomplete generated assets; material exists without bank field.");
            if(savedField && (savedField.width!=W || savedField.height!=H || savedField.format!=TextureFormat.RGBA32 || savedField.mipmapCount!=1))
                throw new InvalidOperationException("WATERLAB01: existing bank field has unexpected format; inspect it before retrying.");
            var ground=Require<Mesh>(Source+"M04_Layout02_Ground.asset");
            var footprint=Require<Mesh>(Source+"M04_Layout02_Water.asset");
            var grass=Require<Material>(Source+"Grass04.mat");
            var earth=Require<Material>(Source+"Earth04.mat");
            var baseline=Require<Material>(Source+"Water09.mat");
            var shader=Require<Shader>(Study+"RiverStudy.shader");
            var light=Require<GameObject>(Root+"Prefabs/Environment/CombatLightingRig.prefab");
            if(!ground.isReadable || ground.subMeshCount!=2 || footprint.subMeshCount!=1)
                throw new InvalidOperationException("WATERLAB01: unexpected M04 mesh layout.");
            if(!shader.isSupported || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("WATERLAB01: RiverStudy shader is unsupported or has compiler errors. Inspect the shader Console messages before creating the scene.");
            Texture2D baked=Bake(ground,out Vector4 bounds,out Vector3[] spots);
            if(savedField)
                Object.DestroyImmediate(baked); // transient duplicate only
            else
            {
                AssetDatabase.CreateAsset(baked,MapPath);
                AssetDatabase.SaveAssets();
            }
            // Persist first, before NewScene(Single) unloads transient objects.
            var field=Require<Texture2D>(MapPath);
            var bankBounds=new Vector4(bounds.x,bounds.y,1f/(bounds.z-bounds.x),1f/(bounds.w-bounds.y));
            if(savedMaterial)
            {
                if(savedMaterial.shader!=shader || savedMaterial.GetTexture("_BankMap")!=field ||
                    (savedMaterial.GetVector("_BankBounds")-bankBounds).sqrMagnitude>0.00000001f)
                    throw new InvalidOperationException("WATERLAB01: existing material has incompatible bank field bindings; inspect it before retrying.");
            }
            else
            {
                var generated=new Material(shader){name="RiverStudy"};
                generated.SetTexture("_BankMap",field);
                generated.SetVector("_BankBounds",bankBounds);
                AssetDatabase.CreateAsset(generated,MaterialPath);
            }
            AssetDatabase.SaveAssets();
            Require<Material>(MaterialPath);
            // Only independent generated assets. Shared mission sources remain read-only.
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            // Reload every project asset after the old scene has been unloaded.
            ground=Require<Mesh>(Source+"M04_Layout02_Ground.asset");
            footprint=Require<Mesh>(Source+"M04_Layout02_Water.asset");
            grass=Require<Material>(Source+"Grass04.mat");
            earth=Require<Material>(Source+"Earth04.mat");
            baseline=Require<Material>(Source+"Water09.mat");
            light=Require<GameObject>(Root+"Prefabs/Environment/CombatLightingRig.prefab");
            var mat=Require<Material>(MaterialPath);
            var land=MeshObject("M04 / original riverbed",ground,new[]{grass,earth});
            var river=MeshObject("M04 / original water footprint",footprint,new[]{mat});
            river.transform.SetPositionAndRotation(new Vector3(0,WaterY,0),new Quaternion(0,.4461978f,0,.89493436f));
            river.shadowCastingMode=ShadowCastingMode.Off;
            PrefabUtility.InstantiatePrefab(light,scene);
            var camGo=new GameObject("River review camera",typeof(Camera),typeof(UniversalAdditionalCameraData));
            camGo.tag="MainCamera";
            var cam=camGo.GetComponent<Camera>();
            cam.orthographic=true; cam.orthographicSize=80f; cam.nearClipPlane=.3f; cam.farClipPlane=2500f;
            cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.18f,.25f,.30f);
            camGo.GetComponent<UniversalAdditionalCameraData>().requiresDepthTexture=true;
            var review=new GameObject("WATERLAB01 / A-B review").AddComponent<RiverStudyReview>();
            review.Configure(cam,river,baseline,mat,spots,bounds,
                AssetDatabase.LoadAssetAtPath<Material>(Study+"RiverStudy02.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Study+"RiverStudy03.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Study+"RiverStudy04.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Study+"RiverStudy05.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Study+"RiverStudy06.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Study+"RiverStudy07Upper.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Study+"RiverStudy07Lower.mat"));
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("WATERLAB01: scene save failed.");
            Selection.activeGameObject=river.gameObject;
            Debug.Log("WATERLAB01: saved isolated river review. 1/2/3/4/5 compare, F6 zoom, F7 bank, WASD pan. No mission edits.");
        }

        private static MeshRenderer MeshObject(string name,Mesh mesh,Material[] materials)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.GetComponent<MeshRenderer>(); r.sharedMaterials=materials; r.receiveShadows=true;
            return r;
        }
        private static T Require<T>(string path) where T:Object
        {
            var a=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!a) throw new InvalidOperationException("WATERLAB01: missing "+path);
            return a;
        }
        private static T Existing<T>(string path) where T:Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!asset && (File.Exists(path)||File.Exists(path+".meta")))
                throw new InvalidOperationException("WATERLAB01: refusing to overwrite incompatible or unimported asset "+path);
            return asset;
        }
        private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;

        // The saved bed is continuous in X/Z. Rasterize its heights once in world
        // coordinates, then measure approximate distance from wet pixels to dry pixels.
        // Unlike a screen-depth foam rim, this field is stable at an oblique camera angle.
        private static Texture2D Bake(Mesh mesh,out Vector4 bounds,out Vector3[] spots)
        {
            Bounds b=mesh.bounds; float minX=b.min.x,minZ=b.min.z;
            float dx=b.size.x/W,dz=b.size.z/H;
            bounds=new Vector4(minX,minZ,b.max.x,b.max.z);
            if(dx<=0||dz<=0) throw new InvalidOperationException("WATERLAB01: empty bed bounds.");
            var heights=new float[W*H]; for(int i=0;i<heights.Length;i++) heights[i]=float.NegativeInfinity;
            var vertices=mesh.vertices;
            var v=new Vector2[vertices.Length];
            for(int i=0;i<v.Length;i++) v[i]=new Vector2((vertices[i].x-minX)/dx,(vertices[i].z-minZ)/dz);
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                int[] tris=mesh.GetTriangles(sub);
                for(int t=0;t<tris.Length;t+=3)
                {
                    int ia=tris[t],ib=tris[t+1],ic=tris[t+2];
                    Vector2 a=v[ia],c=v[ib],d=v[ic];
                    float area=Cross(c-a,d-a); if(Mathf.Abs(area)<.00001f) continue;
                    int x0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(c.x,d.x))),0,W-1);
                    int x1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(c.x,d.x))),0,W-1);
                    int y0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(c.y,d.y))),0,H-1);
                    int y1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(c.y,d.y))),0,H-1);
                    for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
                    {
                        Vector2 p=new Vector2(x+.5f,y+.5f);
                        float u=Cross(c-p,d-p)/area, w=Cross(d-p,a-p)/area, q=1-u-w;
                        if(u<-.00001f||w<-.00001f||q<-.00001f) continue;
                        float h=u*vertices[ia].y+w*vertices[ib].y+q*vertices[ic].y;
                        int j=y*W+x; if(h>heights[j]) heights[j]=h;
                    }
                }
            }
            var distance=new float[heights.Length]; int wet=0,valid=0;
            for(int i=0;i<heights.Length;i++)
            {
                bool known=!float.IsNegativeInfinity(heights[i]); if(known) valid++;
                bool isWet=known&&heights[i]<WaterY;
                distance[i]=isWet?1000000f:0f; if(isWet) wet++;
            }
            if(valid<heights.Length*.98f || wet==0 || wet==valid)
                throw new InvalidOperationException($"WATERLAB01: invalid map coverage {valid}/{heights.Length}, wet {wet}.");
            float diag=Mathf.Sqrt(dx*dx+dz*dz);
            for(int y=0;y<H;y++) for(int x=0;x<W;x++)
            {
                int i=y*W+x; float d=distance[i];
                if(x>0) d=Mathf.Min(d,distance[i-1]+dx);
                if(y>0) { d=Mathf.Min(d,distance[i-W]+dz); if(x>0)d=Mathf.Min(d,distance[i-W-1]+diag); if(x<W-1)d=Mathf.Min(d,distance[i-W+1]+diag); }
                distance[i]=d;
            }
            for(int y=H-1;y>=0;y--) for(int x=W-1;x>=0;x--)
            {
                int i=y*W+x; float d=distance[i];
                if(x<W-1) d=Mathf.Min(d,distance[i+1]+dx);
                if(y<H-1) { d=Mathf.Min(d,distance[i+W]+dz); if(x>0)d=Mathf.Min(d,distance[i+W-1]+diag); if(x<W-1)d=Mathf.Min(d,distance[i+W+1]+diag); }
                distance[i]=d;
            }
            var desired=new[]{new Vector2(0,0),new Vector2(-1050,-600),new Vector2(1250,800)};
            spots=new Vector3[desired.Length]; var best=new float[desired.Length]; for(int n=0;n<best.Length;n++)best[n]=float.PositiveInfinity;
            var pixels=new Color32[heights.Length];
            for(int y=0;y<H;y++) for(int x=0;x<W;x++)
            {
                int i=y*W+x; float dep=float.IsNegativeInfinity(heights[i])?0:Mathf.Max(0,WaterY-heights[i]);
                float shore=Mathf.Max(0,distance[i]-.5f*Mathf.Min(dx,dz));
                pixels[i]=new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(dep/32f)*255),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(shore/64f)*255),0,255);
                if(dep<=0||shore>5f||x<25||x>W-26||y<25||y>H-26) continue;
                var p=new Vector2(minX+(x+.5f)*dx,minZ+(y+.5f)*dz);
                for(int n=0;n<desired.Length;n++)
                {
                    float score=(p-desired[n]).sqrMagnitude;
                    if(score<best[n]) {best[n]=score;spots[n]=new Vector3(p.x,WaterY,p.y);}
                }
            }
            foreach(float d in best) if(float.IsPositiveInfinity(d)) throw new InvalidOperationException("WATERLAB01: no interior bank found.");
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,false,true){name="BankField",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            tex.SetPixels32(pixels);tex.Apply(false,false);
            return tex;
        }
    }
}
