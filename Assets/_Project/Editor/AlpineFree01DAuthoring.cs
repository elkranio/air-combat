using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Art-first local slope correction; C remains the saved source of truth.
    public static class AlpineFree01DAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = AlpineFree01CReview.ScenePath;
        const string Study = AlpineFree01DReview.ScenePath;
        const string SourceMesh = Base + "Art/Environment/AlpineFree01C/Alpine01C.asset";
        const string Art = Base + "Art/Environment/AlpineFree01D";
        const string MeshPath = Art + "/Alpine01D.asset";
        const string Menu = "Air Combat/Authoring/ALPINE_FREE01D/";
        const int Triangles = 80784;
        const float Height = 78f + .001f;
        const float Radius = 32f;
        const float Step = 10f;
        const int GridSize = 101;
        static readonly Vector3 ToCamera = new Vector3(0f, Mathf.Sin(50f*Mathf.Deg2Rad), -Mathf.Cos(50f*Mathf.Deg2Rad));
        struct Sample
        {
            public Vector3 a,b,n;
            public int face;
            public float Length => new Vector2(b.x-a.x,b.z-a.z).magnitude;
            public float Slope => new Vector2(n.x,n.z).magnitude / n.y;
            public Vector3 Mid => (a+b)*.5f;
        }
        static void Need(bool condition,string why)
        { if(!condition)throw new InvalidOperationException("ALPINE_FREE01D: "+why); }
        static Scene Clean()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&
                SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&!string.IsNullOrEmpty(s.path)&&
                PrefabStageUtility.GetCurrentPrefabStage()==null,"open one clean saved scene in idle Edit Mode");
            return s;
        }
        static T One<T>(Scene s) where T:Component => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single();
        static List<Sample> Section(Vector3[] v,int[] indices)
        {
            var result=new List<Sample>();
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=v[indices[i]];var b=v[indices[i+1]];var c=v[indices[i+2]];
                if(Mathf.Min(a.y,b.y,c.y)>Height||Mathf.Max(a.y,b.y,c.y)<=Height)continue;
                var n=Vector3.Cross(b-a,c-a);Need(n.y>0f,"non-heightfield triangle at Y78");
                Vector3 p=default,q=default;int count=0;
                Add(a,b);Add(b,c);Add(c,a);
                if(count==2 && (p-q).sqrMagnitude>1e-10f)result.Add(new Sample{a=p,b=q,n=n.normalized,face=i});
                void Add(Vector3 u,Vector3 w)
                {
                    if((u.y>Height)==(w.y>Height))return;
                    if(u.y>w.y){var t=u;u=w;w=t;}
                    var hit=Vector3.LerpUnclamped(u,w,(Height-u.y)/(w.y-u.y));
                    if(count++==0)p=hit;else q=hit;
                }
            }
            Need(result.Count>0,"empty section");return result;
        }
        // Sample actual geometric slopes, not the stylized vertex normals.
        // Include good edges with zero demand to blend the repair into adjacent shapes.
        // The camera-facing cap avoids demanding an edge-on/back-facing north slope.
        static float Demand(Sample s)
        {
            float slope=s.Slope;
            float horizontal=new Vector2(s.n.x,s.n.z).magnitude;
            float away=horizontal>1e-6f?Mathf.Max(0f,s.n.z/horizontal):0f;
            float target=Mathf.Min(1.05f,.76f*Mathf.Tan(50f*Mathf.Deg2Rad)/Mathf.Max(.01f,away));
            return Mathf.Clamp(target/Mathf.Max(.20f,slope)-1f,0f,1.05f);
        }
        sealed class Field
        {
            readonly float[,] data=new float[GridSize,GridSize];
            public Field(List<Sample> section)
            {
                var weights=new float[GridSize,GridSize];
                foreach(var s in section)
                {
                    var p=s.Mid;float need=Demand(s),length=s.Length;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((p.x-Radius+500f)/Step));
                    int x1=Mathf.Min(GridSize-1,Mathf.CeilToInt((p.x+Radius+500f)/Step));
                    int z0=Mathf.Max(0,Mathf.FloorToInt((p.z-Radius+500f)/Step));
                    int z1=Mathf.Min(GridSize-1,Mathf.CeilToInt((p.z+Radius+500f)/Step));
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)
                    {
                        float dx=x*Step-500f-p.x,dz=z*Step-500f-p.z;
                        float t=1f-(dx*dx+dz*dz)/(Radius*Radius);
                        if(t<=0f)continue;
                        float w=length*t*t;data[x,z]+=need*w;weights[x,z]+=w;
                    }
                }
                for(int z=0;z<GridSize;z++)for(int x=0;x<GridSize;x++)data[x,z]/=weights[x,z]+6f;
            }
            // Positive cubic B-spline interpolation: smooth, bounded, no overshoot.
            static float W(int i,float t)
            {
                float u=1f-t;
                switch(i){case 0:return u*u*u/6f;case 1:return (3f*t*t*t-6f*t*t+4f)/6f;
                    case 2:return (-3f*t*t*t+3f*t*t+3f*t+1f)/6f;default:return t*t*t/6f;}
            }
            public float At(float x,float z)
            {
                float gx=(x+500f)/Step,gz=(z+500f)/Step;
                int ix=Mathf.FloorToInt(gx),iz=Mathf.FloorToInt(gz);float tx=gx-ix,tz=gz-iz,sum=0f;
                for(int j=0;j<4;j++)for(int i=0;i<4;i++)
                    sum+=W(i,tx)*W(j,tz)*data[Mathf.Clamp(ix+i-1,0,GridSize-1),Mathf.Clamp(iz+j-1,0,GridSize-1)];
                return sum;
            }
        }
        static Mesh Build(Mesh source)
        {
            Need(source&&source.isReadable&&source.subMeshCount==3&&source.vertexCount==Triangles*3&&
                Enumerable.Range(0,3).Sum(i=>(long)source.GetIndexCount(i))==Triangles*3L,"unexpected saved C mesh");
            var v=source.vertices;var n=source.normals;var indices=source.triangles;
            Need(n.Length==v.Length,"missing normals");
            var section=Section(v,indices);var field=new Field(section);
            var original=(Vector3[])v.Clone();float maxMove=0f;int moved=0;
            for(int i=0;i<v.Length;i++)
            {
                var p=v[i];if(p.y<=38f||p.y>=110f)continue;
                float span=p.y<Height?Height-38f:110f-Height;
                float t=(p.y-Height)/span,w=1f-t*t;
                float strength=field.At(p.x,p.z);if(strength<=1e-7f)continue;
                float shape=(p.y-Height)*w*w;
                p.y+=strength*shape;
                Need((p.y>Height)==(v[i].y>Height),"vertex crossed flight plane");
                float dy=1f+strength*w*(1f-5f*t*t);
                Need(dy>0f,"nonmonotone local remap");
                float dx=shape*(field.At(p.x+.25f,p.z)-field.At(p.x-.25f,p.z))*2f;
                float dz=shape*(field.At(p.x,p.z+.25f)-field.At(p.x,p.z-.25f))*2f;
                var old=n[i];n[i]=new Vector3(old.x*dy-old.y*dx,old.y,old.z*dy-old.y*dz).normalized;
                if(p.y!=v[i].y){moved++;maxMove=Mathf.Max(maxMove,Mathf.Abs(p.y-v[i].y));}v[i]=p;
            }
            Need(moved>0,"no local corrections");
            for(int i=0;i<indices.Length;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                var before=Vector3.Cross(original[b]-original[a],original[c]-original[a]);
                var after=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                Need(after.sqrMagnitude>1e-8f && before.y==after.y,"degenerate triangle or XZ winding changed");
            }
            var result=Object.Instantiate(source);result.name="ALPINE_FREE01D / Adaptive slopes";
            try
            {
                result.vertices=v;result.normals=n;result.RecalculateBounds();
                var changed=Section(v,indices);Need(changed.Count==section.Count,"section topology changed");
                Debug.Log($"ALPINE_FREE01D: {moved} render vertices moved, max {maxMove:F2}u; {changed.Count} Y78 segments; length-weighted slope {MeanSlope(section):F3} -> {MeanSlope(changed):F3}.");
                return result;
            }
            catch{Object.DestroyImmediate(result);throw;}
        }
        static float MeanSlope(List<Sample> s)=>s.Sum(x=>x.Slope*x.Length)/s.Sum(x=>x.Length);
        // Exact ray/triangle occlusion diagnostic in the fixed north-up camera direction.
        // Bucket by X since the ray's X is constant. Editor only, never on a flight frame.
        sealed class Occlusion
        {
            readonly Vector3[] v;readonly int[] indices;
            readonly List<int>[] bins=Enumerable.Range(0,GridSize).Select(_=>new List<int>()).ToArray();
            static int Bin(float x)=>Mathf.Clamp(Mathf.FloorToInt((x+500f)/Step),0,GridSize-1);
            public Occlusion(Vector3[] points,int[] triangles)
            {
                v=points;indices=triangles;
                for(int i=0;i<indices.Length;i+=3)
                {
                    var a=v[indices[i]];var b=v[indices[i+1]];var c=v[indices[i+2]];
                    if(Mathf.Max(a.y,b.y,c.y)<=Height)continue;
                    int lo=Bin(Mathf.Min(a.x,b.x,c.x)),hi=Bin(Mathf.Max(a.x,b.x,c.x));
                    for(int j=lo;j<=hi;j++)bins[j].Add(i);
                }
            }
            public bool Hidden(Sample s,float distance)
            {
                if(Vector3.Dot(s.n,ToCamera)<=.001f)return true;
                var p=s.Mid;
                foreach(int i in bins[Bin(p.x)])
                {
                    if(i==s.face)continue;
                    var a=v[indices[i]];var b=v[indices[i+1]];var c=v[indices[i+2]];
                    if(Mathf.Max(a.z,b.z,c.z)<p.z-distance*(-ToCamera.z)||Mathf.Min(a.z,b.z,c.z)>p.z||
                       Mathf.Max(a.x,b.x,c.x)<p.x||Mathf.Min(a.x,b.x,c.x)>p.x)continue;
                    var ab=b-a;var ac=c-a;var h=Vector3.Cross(ToCamera,ac);float det=Vector3.Dot(ab,h);
                    if(Mathf.Abs(det)<1e-6f)continue;
                    var q=p-a;float u=Vector3.Dot(q,h)/det;if(u<0f||u>1f)continue;
                    var cross=Vector3.Cross(q,ab);float w=Vector3.Dot(ToCamera,cross)/det;if(w<0f||u+w>1f)continue;
                    float t=Vector3.Dot(ac,cross)/det;if(t>.05f&&t<distance)return true;
                }
                return false;
            }
        }
        static void Diagnose(Mesh mesh,Vector3 offset,float cameraDistance,out Vector2[] outline,out Color32[] colors,string label)
        {
            var v=mesh.vertices;var indices=mesh.triangles;var section=Section(v,indices);var test=new Occlusion(v,indices);
            var e=new List<Vector2>();var c=new List<Color32>();var csv=new StringBuilder("x1,z1,x2,z2,slope,angle_deg,occluded,correction_demand\n");
            float shallow=0f,hidden=0f,total=0f;
            foreach(var s in section)
            {
                bool h=test.Hidden(s,cameraDistance);float slope=s.Slope,length=s.Length;total+=length;
                if(slope<.65f)shallow+=length;if(h)hidden+=length;
                var a=new Vector2(s.a.x+offset.x,s.a.z+offset.z);var b=new Vector2(s.b.x+offset.x,s.b.z+offset.z);
                e.Add(a);e.Add(b);
                c.Add(h?new Color32(237,73,230,255):slope<.65f?new Color32(255,66,55,255):slope<.95f?new Color32(255,203,60,255):new Color32(65,235,112,255));
                csv.AppendFormat(CultureInfo.InvariantCulture,"{0:R},{1:R},{2:R},{3:R},{4:R},{5:F3},{6},{7:F3}\n",a.x,a.y,b.x,b.y,slope,Mathf.Atan(slope)*Mathf.Rad2Deg,h?1:0,Demand(s));
            }
            string dir="Library/TridentElite/AlpineFree01D";Directory.CreateDirectory(dir);File.WriteAllText(dir+"/"+label+".csv",csv.ToString());
            Debug.Log($"ALPINE_FREE01D {label}: shallow {shallow/total:P1} of contour; camera-occluded {hidden/total:P1}; mean slope {MeanSlope(section):F3}; report {dir}/{label}.csv");
            outline=e.ToArray();colors=c.ToArray();
        }
        [MenuItem(Menu+"Install or open")]
        public static void Install()
        {
            string previous=Clean().path;
            if(File.Exists(Study)){Open();VerifySaved();return;}
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"saved C scene missing");
            Need(!File.Exists(Study+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial outputs; inspect before retry");
            Need(!EditorBuildSettings.scenes.Any(x=>x.path==Study),"review scene must not be in build");
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(SourceMesh);Need(source,"install C first");
            bool folder=false,copied=false,saved=false;
            try
            {
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","AlpineFree01D")),"art folder creation failed");folder=true;
                var mesh=Build(source);
                try{AssetDatabase.CreateAsset(mesh,MeshPath);AssetDatabase.SaveAssetIfDirty(mesh);}
                finally{if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);}
                Need(AssetDatabase.CopyAsset(Source,Study),"scene copy failed");copied=true;
                var scene=EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                var root=scene.GetRootGameObjects().Single(r=>r.name=="ALPINE_FREE01C / mountain district");
                var rock=root.GetComponent<RadarTerrainObstacle>();var filter=root.GetComponent<MeshFilter>();var renderer=root.GetComponent<MeshRenderer>();
                Need(rock&&filter&&renderer&&AssetDatabase.GetAssetPath(filter.sharedMesh)==SourceMesh&&
                    root.transform.position==AlpineFree01AReview.Center&&root.transform.rotation==Quaternion.identity&&root.transform.localScale==Vector3.one&&
                    renderer.sharedMaterials.Length==3&&renderer.sharedMaterials.All(m=>m),"unexpected C mesh/transform");
                var player=One<JetAssembly>(scene);var follow=One<ArcadeCameraFollow>(scene);var session=One<FlightSession>(scene);
                var reviewC=One<AlpineFree01CReview>(scene);Need(reviewC.HasSavedSection(rock,filter),"invalid C source section");
                var cameraProps=new SerializedObject(follow);Need(Mathf.Abs(cameraProps.FindProperty("pitch").floatValue-50f)<.001f&&
                    Mathf.Abs(cameraProps.FindProperty("yaw").floatValue)<.001f,"diagnostic requires original pitch/yaw");
                float cameraDistance=Mathf.Max(20f,follow.transform.position.y-player.transform.position.y)/ToCamera.y;
                // Only asset references are kept across scene open; reload explicitly.
                Diagnose(filter.sharedMesh,root.transform.position,cameraDistance,out _,out _,"C_before");
                filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);Need(filter.sharedMesh,"mesh reload failed");
                root.name="ALPINE_FREE01D / mountain district";
                Diagnose(filter.sharedMesh,root.transform.position,cameraDistance,out var diagnosticEdges,out var colors,"D_after");
                Object.DestroyImmediate(reviewC);
                Need(TerrainSectionUnion.TryBakeForAuthoring(scene,78f,out var unionEdges,out var fill,out int count)&&count==1&&
                    unionEdges.Length>0&&fill.Length>0,"invalid Y78 union");
                var exact=rock.CopyExactOutlineForAuthoring(78f);
                Need(exact.Length>0&&exact.Length%2==0,"invalid exact section");
                var review=session.gameObject.AddComponent<AlpineFree01DReview>();
                review.Configure(player.transform,follow,rock,filter,exact,fill,diagnosticEdges,colors);
                session.gameObject.name="ALPINE_FREE01D / flight session";
                EditorSceneManager.MarkSceneDirty(scene);Need(EditorSceneManager.SaveScene(scene),"cannot save D scene");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);VerifySaved();saved=true;
                Debug.Log($"ALPINE_FREE01D installed: {exact.Length/2} exact segments, {fill.Length/3} radar triangles; F10 x-ray diagnostic, F1-F6 views, N/Q/R.");
            }
            catch
            {
                if(!saved)
                {
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied&&File.Exists(Study))AssetDatabase.DeleteAsset(Study);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
        [MenuItem(Menu+"Open saved study")]
        public static void Open(){Clean();Need(File.Exists(Study),"install first");EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);}
        [MenuItem(Menu+"Verify saved study")]
        public static void VerifySaved()
        {
            var scene=Clean();Need(scene.path==Study,"wrong scene");var rock=One<RadarTerrainObstacle>(scene);var filter=rock.GetComponent<MeshFilter>();
            var mesh=filter.sharedMesh;Need(rock.enabled&&rock.gameObject.activeInHierarchy&&mesh&&AssetDatabase.GetAssetPath(mesh)==MeshPath&&
                mesh.vertexCount==Triangles*3&&mesh.subMeshCount==3&&Enumerable.Range(0,3).Sum(i=>(long)mesh.GetIndexCount(i))==Triangles*3L&&
                !rock.GetComponentsInChildren<Collider>(true).Any(),"invalid isolated mesh");
            Need(One<AlpineFree01DReview>(scene).HasSavedSection(rock,filter)&&One<ArcadeCameraFollow>(scene)&&One<FlightSession>(scene),"invalid review bindings");
        }
    }
}
