using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // CLOUD02 uses precomputed, welded, volumetric geometry. No runtime mesh generation.
    public static class M01CloudVolumeAuthoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01CloudStudySandbox.unity";
        const string Parent = Base + "Art/Environment";
        const string Art = Parent + "/M01CloudStudy02";
        const string Source = "Resources/Blender/M01_CLOUD02/Shapes.json";
        const string RootName = "M01 / CLOUD02 comparison";
        const string Menu = "Air Combat/Authoring/M01 Clouds/CLOUD02/";
        [Serializable] sealed class Data { public int version; public Shape[] shapes; }
        [Serializable] sealed class Shape { public string name; public float[] vertices; public int[] triangles; }
        static void Need(bool ok, string why) { if (!ok) throw new InvalidOperationException("CLOUD02: " + why); }
        static Scene Idle()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating &&
                 PrefabStageUtility.GetCurrentPrefabStage()==null && SceneManager.sceneCount==1 && s.isLoaded && s.path==ScenePath,
                 "open the existing M01CloudStudySandbox in idle Edit Mode.");
            return s;
        }
        static T[] Find<T>(Scene s) where T:Component => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
        static M01CloudVolumeReview Review(Scene s)
        {
            var r=Find<M01CloudVolumeReview>(s);
            Need(r.Length==1 && r[0].gameObject.activeInHierarchy,"expected one active CLOUD02 root.");
            return r[0];
        }
        static string Hash(string path) { using(var sha=SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path))); }
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static long Edge(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        static Mesh Build(Shape shape)
        {
            Need(shape.vertices!=null && shape.vertices.Length%3==0 && shape.triangles!=null && shape.triangles.Length%3==0 &&
                shape.vertices.Length>0 && shape.triangles.Length>0 && shape.triangles.Length<60000,"invalid arrays for "+shape.name);
            var v=new Vector3[shape.vertices.Length/3];
            for(int i=0;i<v.Length;i++)
            {
                v[i]=new Vector3(shape.vertices[i*3],shape.vertices[i*3+1],shape.vertices[i*3+2]);
                Need(Finite(v[i].x)&&Finite(v[i].y)&&Finite(v[i].z),"nonfinite vertex");
            }
            Need(v.Distinct().Count()==v.Length,"duplicate source vertices");
            var t=shape.triangles;var edges=new Dictionary<long,Vector2Int>();
            var flat=new Vector3[t.Length];var normals=new Vector3[t.Length];var colors=new Color[t.Length];
            double volume=0;
            void Count(int a,int b){long key=Edge(a,b);edges.TryGetValue(key,out var n);edges[key]=n+new Vector2Int(1,a<b?1:-1);}
            for(int i=0;i<t.Length;i+=3)
            {
                int a=t[i],b=t[i+1],c=t[i+2];
                Need(a>=0&&a<v.Length&&b>=0&&b<v.Length&&c>=0&&c<v.Length,"invalid triangle index");
                var cross=Vector3.Cross(v[b]-v[a],v[c]-v[a]);Need(cross.sqrMagnitude>1e-16f,"degenerate triangle");
                var n=cross/Mathf.Sqrt(cross.sqrMagnitude);volume+=Vector3.Dot(v[a],Vector3.Cross(v[b],v[c]))/6.0;
                Count(a,b);Count(b,c);Count(c,a);
                // Separate vertices produce actual flat normals; normalized height gives broad tonal hierarchy.
                float tone=Mathf.Clamp01((v[a].y+v[b].y+v[c].y)/3f+.5f);
                for(int j=0;j<3;j++){flat[i+j]=v[t[i+j]];normals[i+j]=n;colors[i+j]=new Color(tone,0,0,1);}
            }
            Need(volume>0&&edges.Values.All(e=>e.x==2&&e.y==0)&&v.Length-edges.Count+t.Length/3==2,"source is not a closed oriented genus-zero surface");
            var mesh=new Mesh{name=shape.name};mesh.vertices=flat;mesh.normals=normals;mesh.colors=colors;
            mesh.SetTriangles(Enumerable.Range(0,flat.Length).ToArray(),0);mesh.RecalculateBounds();return mesh;
        }
        static void Add(Transform anchor, Mesh mesh, Material mat, Vector3 size, float yaw)
        {
            var go=new GameObject(mesh.name);go.transform.SetParent(anchor,false);go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            go.transform.localScale=size;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        }
        [MenuItem(Menu+"01 Install")]
        public static void Install()
        {
            var s=Idle();Need(!s.isDirty,"save the cloud study manually first.");
            var existing=Find<M01CloudVolumeReview>(s);
            if(existing.Length>0){Review(s);Debug.Log("CLOUD02 already installed; no regeneration.");return;}
            var old=Find<M01CloudStudyReview>(s);Need(old.Length==1&&old[0].gameObject.activeInHierarchy,"expected installed CLOUD01 baseline.");
            Need(!AssetDatabase.IsValidFolder(Art)&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"orphaned CLOUD02 art; inspect before retrying.");
            var data=JsonUtility.FromJson<Data>(File.ReadAllText(Source));Need(data!=null&&data.version==1&&data.shapes!=null&&data.shapes.Length==4,"invalid shape export");
            var shader=Shader.Find("TridentElite/MountainCloudVolume");Need(shader&&shader.isSupported,"opaque cloud shader unsupported");
            // Same actual terrain-derived CLOUD01 reference anchors, no new contour fitting.
            var seam=old[0].SeamCenter;
            var peak=old[0].PeakCenter+new Vector3(0,-5,-11);
            var protectedPaths=Find<MeshFilter>(s).Where(f=>f.gameObject.activeInHierarchy&&f.sharedMesh&&
                f.transform.parent&&f.transform.parent.name=="M01 / RIDGE_LAYOUT_CORRECT02")
                .Select(f=>AssetDatabase.GetAssetPath(f.sharedMesh)).Distinct().ToArray();
            Need(protectedPaths.Length>=2&&protectedPaths.All(p=>File.Exists(p)),"missing current mountain assets");
            var hashes=protectedPaths.Select(Hash).ToArray();
            var original=File.ReadAllBytes(ScenePath);
            bool madeArt=false;GameObject root=null;var temp=new List<Mesh>();
            try
            {
                foreach(var sh in data.shapes)temp.Add(Build(sh));
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"M01CloudStudy02")),"could not create isolated art folder");madeArt=true;
                var mat=new Material(shader){name="CLOUD02 cool daylight"};AssetDatabase.CreateAsset(mat,Art+"/CloudVolume.mat");
                for(int i=0;i<4;i++)AssetDatabase.CreateAsset(temp[i],Art+"/"+data.shapes[i].name+".asset");
                root=new GameObject(RootName);root.SetActive(false);
                var groups=new GameObject[4];var seams=new Transform[4];var peaks=new Transform[4];
                // Same envelope for a meaningful shape comparison. No horseshoes or cut-outs.
                var seamSizes=new[]{new Vector3(62,18,34),new Vector3(67,21,39),new Vector3(76,17,45),new Vector3(67,23,38)};
                var peakSizes=new[]{new Vector3(80,19,49),new Vector3(86,21,53),new Vector3(96,17,59),new Vector3(86,23,53)};
                for(int i=0;i<4;i++)
                {
                    var g=groups[i]=new GameObject(M01CloudVolumeReview.Names[i+1]);g.transform.SetParent(root.transform,false);
                    seams[i]=new GameObject("SeamCloud").transform;seams[i].SetParent(g.transform,false);seams[i].position=seam;
                    peaks[i]=new GameObject("PeakCloud").transform;peaks[i].SetParent(g.transform,false);peaks[i].position=peak;
                    Add(seams[i],temp[i],mat,seamSizes[i],-9);Add(peaks[i],temp[i],mat,peakSizes[i],-9);
                }
                var review=root.AddComponent<M01CloudVolumeReview>();review.Configure(groups,seams,peaks,seam,peak);
                old[0].gameObject.SetActive(false);root.SetActive(true);
                Need(protectedPaths.Select(Hash).SequenceEqual(hashes),"mountain asset changed");
                EditorSceneManager.MarkSceneDirty(s);Need(EditorSceneManager.SaveScene(s),"save failed");
                Selection.activeGameObject=root;
                Debug.Log("CLOUD02 INSTALLED: existing sandbox; 4 solid cloud shapes, F5-F9 variants, F10 height.\n"+
                    $"Seam {seam:F1}, peak bank {peak:F1}; 2 opaque renderers per variant; static.");
            }
            catch
            {
                if(root)Object.DestroyImmediate(root);if(old[0])old[0].gameObject.SetActive(true);
                // Restore saved scene bytes only if this invocation changed them.
                if(!File.ReadAllBytes(ScenePath).SequenceEqual(original))File.WriteAllBytes(ScenePath,original);
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                if(madeArt)AssetDatabase.DeleteAsset(Art);
                foreach(var m in temp)if(m&&!AssetDatabase.Contains(m))Object.DestroyImmediate(m);
                throw;
            }
        }
        public static void Select(int mode,int height=0)
        {
            var s=Idle();Review(s).Select(mode,height);EditorSceneManager.MarkSceneDirty(s);SceneView.RepaintAll();
        }
        [MenuItem(Menu+"02 Off")] public static void Off()=>Select(0);
        [MenuItem(Menu+"03 A Compact")] public static void A()=>Select(1);
        [MenuItem(Menu+"04 B Billows")] public static void B()=>Select(2);
        [MenuItem(Menu+"05 C Bank")] public static void C()=>Select(3);
        [MenuItem(Menu+"06 D Crown")] public static void D()=>Select(4);
        [MenuItem(Menu+"07 Capture pair")]
        public static void CapturePair()
        {
            var s=Idle();var r=Review(s);
            var follow=Find<ArcadeCameraFollow>(s).Single(f=>f.enabled&&f.gameObject.activeInHierarchy);
            var p=new SerializedObject(follow);var rot=Quaternion.Euler(p.FindProperty("pitch").floatValue,p.FindProperty("yaw").floatValue,0);
            var forward=rot*Vector3.forward;Need(forward.y<-.1f,"unexpected camera pose");
            // Keep identical screen framing at different tested elevations, not camera follow drift.
            Vector3 Project(Vector3 c)=>c+forward*((78f-c.y)/forward.y);
            var seam=Project(r.SeamCenter-Vector3.up*(r.Elevation*6f));var peak=Project(r.PeakCenter-Vector3.up*(r.Elevation*6f));
            var a=ArtCapture.CapturePoint(seam.x,seam.z,1f,1600,900,78f);
            var b=ArtCapture.CapturePoint(peak.x,peak.z,1f,1600,900,78f);
            Debug.Log("CLOUD02 "+M01CloudVolumeReview.Names[r.Selected]+" / height "+(r.Elevation*6)+"\nSEAM: "+a+"\nPEAK: "+b);
        }
        public static void Capture(int mode,int height=0){Select(mode,height);CapturePair();}
    }
}
