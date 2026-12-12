using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // One local derivative of Layout_12, sculpted against the accepted A7 crown.
    // Never edit source assets, the external east slope, or the rest of the massif.
    public static class M01RidgeInterior12AAuthoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string MapPath = Base + "Generated/MissionMaps/M01MountainAuthoringSandbox_f5b06ad1.asset";
        const string Source = Base + "Art/Environment/M01EastRidgePolish01/Layout_12.asset";
        const string SourceJson = "Resources/Blender/M01_EAST_RIDGE_POLISH01/Layout_12_mesh.json";
        const string Crown = Base + "Art/Environment/M01RidgeApex05B/A7_InnerRidges.asset";
        const string Art = Base + "Art/Environment/M01RidgeInterior12A";
        const string Target = Art + "/Layout_12_InnerShoulder.asset";
        const string ExportDir = "Resources/Blender/M01_RIDGE_INTERIOR12A";
        const string Export = ExportDir + "/Layout_12_mesh.json";
        const string Menu = "Air Combat/Authoring/Missions/M01 RIDGE_INTERIOR12A/";
        const float Y = 78f;
        const double AreaEps = .002;
        [Serializable] sealed class Face { public int a,b,c,slot,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene Scene; public MeshFilter Filter, Apex, South;
            public TacticalMapView View; public BakedGroundSurface Ground;
            public M01ChunkLayoutCorrect02Review Review; public Transform Player;
            public Camera Camera; public Rect Bounds;
        }
        // Measured ridge crest stations (Z,X). The existing outside/east side is pinned.
        static readonly float[,] Crest = {
            {500,930},{550,930},{600,913},{650,890},{700,882},
            {750,852},{800,815},{850,784},{900,787},{975,776}
        };
        // Individually placed internal rock masses, in widened world coordinates.
        // X,Z, ellipse radii, rotation, absolute crest target. Lower than the outer ridge.
        static readonly float[,] Peaks = {
            {756,646,47,83,-25,137},{704,728,45,63,18,144},
            {691,805,39,50,-15,129},{756,770,42,60,-25,128}
        };
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("RIDGE_INTERIOR12A: "+msg);}
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(x=>x&&x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        static Context Open()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&PrefabStageUtility.GetCurrentPrefabStage()==null&&SceneManager.sceneCount==1&&s.isLoaded&&!s.isDirty&&s.path==ScenePath,"open one clean saved mountain sandbox in idle Edit Mode");
            var rocks=Active<RadarTerrainObstacle>(s);Need(rocks.Length==14,"expected 14 active terrain solids");
            MeshFilter Find(string name)
            {
                var f=rocks.Single(r=>r.name==name).GetComponent<MeshFilter>();
                Need(f&&f.sharedMesh&&f.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"missing world-coordinate mesh "+name);
                return f;
            }
            var f12=Find("Layout_12");var apex=Find("M01 / RIDGE_APEX03");var south=Find("Layout_13");
            string path=AssetDatabase.GetAssetPath(f12.sharedMesh);
            Need(path==Source||path==Target,"expected the Codex Layout_12 or its 12A derivative");
            Need(AssetDatabase.GetAssetPath(apex.sharedMesh)==Crown,"select accepted A7 first");
            for(int i=13;i<=17;i++)Need(AssetDatabase.GetAssetPath(Find("Layout_"+i).sharedMesh)==Base+"Art/Environment/M01EastRidgePolish01/Layout_"+i+".asset","neighbor changed: Layout_"+i);
            var view=Active<TacticalMapView>(s).Single();var geo=view.GeographyData;
            Need(geo&&AssetDatabase.GetAssetPath(geo)==MapPath&&geo.SourceSceneGuid==AssetDatabase.AssetPathToGUID(ScenePath)&&geo.ObstacleCount==14&&geo.SectionAltitude==Y&&geo.HasBakedTerrainSection,"missing isolated Y78 map");
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            var ground=Active<MissionGroundSurface>(s).Single().Data;
            var camera=Active<ArcadeCameraFollow>(s).Single().GetComponent<Camera>();
            var mission=Active<Mission01LaunchSequence>(s).Single();
            Need(player&&ground&&ground.IsValid&&camera&&camera.orthographic&&mission.OperationBounds==Rect.MinMaxRect(-1100,-1400,2200,2550)&&new SerializedObject(mission).FindProperty("cruiseAltitude").floatValue==Y,"unexpected ground/player/camera/flight bounds");
            return new Context{Scene=s,Filter=f12,Apex=apex,South=south,View=view,Ground=ground,Camera=camera,Player=player,Review=Active<M01ChunkLayoutCorrect02Review>(s).Single(),Bounds=mission.OperationBounds};
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        static double Area(Vector3 a,Vector3 b,Vector3 c)=>(double)(b.z-a.z)*(c.x-a.x)-(double)(b.x-a.x)*(c.z-a.z);
        static float CrestX(float z)
        {
            for(int i=1;i<Crest.GetLength(0);i++)if(z<=Crest[i,0])return Mathf.Lerp(Crest[i-1,1],Crest[i,1],Mathf.InverseLerp(Crest[i-1,0],Crest[i,0],z));
            return Crest[Crest.GetLength(0)-1,1];
        }
        static float InnerRelief(float x,float z)
        {
            // Low, uneven connecting rock between the subsidiary crests; not a new cap or fill mesh.
            float h=115+7*Mathf.Sin((z-600)*.018f)+5*Mathf.Sin((x-700)*.055f);
            for(int i=0;i<Peaks.GetLength(0);i++)
            {
                float angle=Peaks[i,4]*Mathf.Deg2Rad,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                float dx=x-Peaks[i,0],dz=z-Peaks[i,1],u=(dx*c+dz*s)/Peaks[i,2],v=(-dx*s+dz*c)/Peaks[i,3];
                h=Mathf.Max(h,Peaks[i,5]*Mathf.Max(0,1-.75f*Mathf.Sqrt(u*u+v*v)));
            }
            return h;
        }
        // Query the actual upper surface of the neighboring A7, not its bounds or a hand-drawn plane.
        sealed class TopSurface
        {
            readonly Vector3[] v;readonly int[] t;
            public TopSurface(Mesh m){Need(m&&m.isReadable,"unreadable crown mesh");v=m.vertices;t=m.triangles;}
            public float Height(float x,float z)
            {
                double best=-1e9;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];
                    if(Mathf.Max(a.y,b.y,c.y)<=90||x<Mathf.Min(a.x,b.x,c.x)-.001f||x>Mathf.Max(a.x,b.x,c.x)+.001f||z<Mathf.Min(a.z,b.z,c.z)-.001f||z>Mathf.Max(a.z,b.z,c.z)+.001f)continue;
                    double det=-Area(a,b,c);if(det>=-AreaEps)continue;
                    double u=((double)(x-a.x)*(c.z-a.z)-(double)(z-a.z)*(c.x-a.x))/det;
                    double w=((double)(b.x-a.x)*(z-a.z)-(double)(b.z-a.z)*(x-a.x))/det;
                    if(u>=-1e-5&&w>=-1e-5&&u+w<=1.00001)best=Math.Max(best,a.y+u*(b.y-a.y)+w*(c.y-a.y));
                }
                return (float)best;
            }
        }
        static Mesh Build(Context c,out Data d)
        {
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(Source);Need(source&&source.isReadable&&source.subMeshCount==1,"missing readable original Layout_12");
            d=JsonUtility.FromJson<Data>(File.ReadAllText(SourceJson));
            Need(d!=null&&d.version==1&&d.vertices.Length==1490&&d.faces.Length==2976&&d.rim.Length==106&&d.cornerUV.Length==8928,"unexpected Codex mesh export");
            var old=(Vector3[])d.vertices.Clone();var flat=source.vertices;var tri=source.triangles;
            Need(flat.Length==8928&&tri.SequenceEqual(Enumerable.Range(0,flat.Length))&&source.uv.SequenceEqual(d.cornerUV),"source topology/UV differs from export");
            var top=new HashSet<int>();var bottom=new HashSet<int>();var rim=new HashSet<int>(d.rim);
            var sectionPinned=new HashSet<int>();
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];Need(f.slot==0&&f.label>=0&&f.label<=2,"invalid atlas label");
                Need(flat[3*i].Equals(old[f.a])&&flat[3*i+1].Equals(old[f.b])&&flat[3*i+2].Equals(old[f.c]),"native mesh/export mismatch at face "+i);
                double a=Area(old[f.a],old[f.b],old[f.c]);var set=a>AreaEps?top:a< -AreaEps?bottom:null;
                if(set!=null){set.Add(f.a);set.Add(f.b);set.Add(f.c);}
                float lo=Mathf.Min(old[f.a].y,old[f.b].y,old[f.c].y),hi=Mathf.Max(old[f.a].y,old[f.b].y,old[f.c].y);
                if(lo<=Y+.001f&&hi>=Y+.001f){sectionPinned.Add(f.a);sectionPinned.Add(f.b);sectionPinned.Add(f.c);}
            }
            Need(!top.Overlaps(bottom),"source top/bottom overlap; inspect before modifying");
            var eastPinned=EastPinned(source,d);
            var crown=new TopSurface(c.Apex.sharedMesh);int moved=0,raised=0,lowered=0,painted=0;
            for(int i=0;i<old.Length;i++)
            {
                var p=old[i];if(eastPinned.Contains(i))continue;
                float x=p.x,y=p.y,z=p.z;
                float inner=Smooth((CrestX(z)-12-x)/65);
                float amp=125*Smooth((z-520)/75)*Smooth((940-z)/115);
                float nx=x-amp*inner,ny=y;
                if(top.Contains(i)&&!rim.Contains(i)&&!bottom.Contains(i))
                {
                    float mask=inner*Smooth((z-525)/70)*Smooth((940-z)/90)*Smooth((y+11)/42);
                    ny+=Mathf.Max(0,InnerRelief(nx,z)-y)*mask;
                    // Fade the competing north spur under the *real* A7 surface.
                    // Only remove protruding material in the overlap, never below Y88.
                    float h=crown.Height(nx,z);
                    float join=Smooth((z-795)/60)*Smooth((h-94)/25)*Smooth((815-nx)/32);
                    if(!sectionPinned.Contains(i))ny-=Mathf.Max(0,ny-Mathf.Max(88,h-7))*join;
                }
                if(nx!=x)moved++;if(ny>y+.001f)raised++;if(ny<y-.001f)lowered++;
                d.vertices[i]=new Vector3(nx,ny,z);
                Need(nx<=x&&x-nx<=125.001f&&ny<=171.001f,"widening/height bound violated");
                if(rim.Contains(i))Need(ny==y,"buried rim height changed");
                if(x>=815&&inner==0)Need(d.vertices[i].Equals(p),"protected outer slope changed");
            }
            Need(moved>500&&raised>150&&lowered>20,"unexpected sculpt selection");
            for(int i=0;i<d.rim.Length;i++)
            {
                var a=d.vertices[d.rim[i]];var b=d.vertices[d.rim[(i+1)%d.rim.Length]];
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/3));
                for(int j=0;j<=steps;j++){var p=Vector3.Lerp(a,b,j/(float)steps);Need(c.Ground.TrySample(p,out float g,out _,out _)&&p.y<g-2,"expanded rim not buried at "+p);}
            }
            var output=new Vector3[flat.Length];
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];var a=d.vertices[f.a];var b=d.vertices[f.b];var e=d.vertices[f.c];
                double aa=Area(old[f.a],old[f.b],old[f.c]),bb=Area(a,b,e);
                Need(Math.Abs(aa)<=AreaEps||aa*bb>0,"projected triangle flipped: "+i);
                Need(Vector3.Cross(b-a,e-a).sqrMagnitude>1e-8f,"collapsed triangle: "+i);
                bool changed=!a.Equals(old[f.a])||!b.Equals(old[f.b])||!e.Equals(old[f.c]);
                if(changed&&aa>AreaEps&&f.label==0){f.label=1;painted++;for(int j=0;j<3;j++)d.cornerUV[i*3+j]+=new Vector2(.5f,0);}
                float lo=Mathf.Min(a.y,b.y,e.y),hi=Mathf.Max(a.y,b.y,e.y);
                Need(!(lo<=Y+.001f&&hi>=Y)||f.label==1,"Y78 crosses non-rock face: "+i);
                float minX=f.label%2*.5f,minY=f.label==2?0:.5f;
                for(int j=0;j<3;j++){var uv=d.cornerUV[i*3+j];Need(uv.x>minX&&uv.x<minX+.5f&&uv.y>minY&&uv.y<minY+.5f,"atlas UV escaped quadrant");}
                output[i*3]=a;output[i*3+1]=b;output[i*3+2]=e;
            }
            Need(painted>100,"no interior grass recolored");
            var mesh=new Mesh{name="Layout_12_InnerShoulder",indexFormat=source.indexFormat,vertices=output,uv=d.cornerUV};
            mesh.triangles=tri;mesh.RecalculateNormals();if(source.tangents.Length==source.vertexCount)mesh.RecalculateTangents();mesh.RecalculateBounds();
            try{VerifyGeometry(c,mesh);}catch{Object.DestroyImmediate(mesh);throw;}
            Debug.Log($"RIDGE_INTERIOR12A: {moved} widened, {raised} lifted, {lowered} lowered, {painted} grass faces changed to rock; {mesh.vertexCount/3} triangles.");
            return mesh;
        }
        // Compare both meshes' actual Y78.001 cuts over the combined section intervals.
        static List<(Vector2 a,Vector2 b)> Slice(Mesh m,List<int> faceIds=null)
        {
            var v=m.vertices;var t=m.triangles;var result=new List<(Vector2,Vector2)>();
            for(int i=0;i<t.Length;i+=3)
            {
                Vector2 a=default,b=default;int count=0;
                for(int j=0;j<3;j++)
                {
                    var p=v[t[i+j]];var q=v[t[i+(j+1)%3]];
                    if((p.y>Y+.001f)==(q.y>Y+.001f))continue;
                    if(p.y>q.y){var tmp=p;p=q;q=tmp;}
                    var h=Vector3.LerpUnclamped(p,q,(Y+.001f-p.y)/(q.y-p.y));
                    if(count++==0)a=new Vector2(h.x,h.z);else b=new Vector2(h.x,h.z);
                }
                if(count==2&&(a-b).sqrMagnitude>1e-10f){result.Add((a,b));faceIds?.Add(i/3);}
            }
            return result;
        }
        // Pin the original faces which actually determine the exterior section,
        // including the angled end caps where a crest-X mask alone is insufficient.
        static HashSet<int> EastPinned(Mesh source,Data data)
        {
            var ids=new List<int>();var cut=Slice(source,ids);var pinned=new HashSet<int>();
            var zs=cut.SelectMany(e=>new[]{(double)e.a.y,(double)e.b.y}).Distinct().OrderBy(z=>z).ToArray();
            for(int i=0;i+1<zs.Length;i++)
            {
                if(zs[i+1]-zs[i]<1e-6)continue;
                double z=(zs[i]+zs[i+1])*.5,best=double.NegativeInfinity;int face=-1;
                for(int j=0;j<cut.Count;j++)
                {
                    var e=cut[j];if((e.a.y>z)==(e.b.y>z))continue;
                    double x=e.a.x+(e.b.x-e.a.x)*(z-e.a.y)/(e.b.y-e.a.y);
                    if(x>best){best=x;face=ids[j];}
                }
                if(face>=0){var f=data.faces[face];pinned.Add(f.a);pinned.Add(f.b);pinned.Add(f.c);}
            }
            Need(pinned.Count>0,"no exterior section pins");return pinned;
        }
        static List<double> Crossings(List<(Vector2 a,Vector2 b)> cut,double z)
        {
            var result=new List<double>();foreach(var e in cut)if((e.a.y>z)!=(e.b.y>z))result.Add(e.a.x+(e.b.x-e.a.x)*(z-e.a.y)/(e.b.y-e.a.y));result.Sort();return result;
        }
        static bool Contains(List<(Vector2 a,Vector2 b)> cut,float x,float z)=>Crossings(cut,z).Count(q=>q>x)%2==1;
        static void VerifyGeometry(Context c,Mesh mesh)
        {
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(Source);Need(source&&mesh&&mesh.isReadable,"missing source/target mesh");
            var old=Slice(source);var next=Slice(mesh);Need(old.Count>0&&next.Count>0,"empty Y78 cut");
            var zs=old.Concat(next).SelectMany(e=>new[]{(double)e.a.y,(double)e.b.y}).Distinct().OrderBy(z=>z).ToArray();
            double maxDelta=0;int samples=0;
            for(int i=0;i+1<zs.Length;i++)
            {
                if(zs[i+1]-zs[i]<1e-6)continue;
                var a=Crossings(old,(zs[i]+zs[i+1])*.5);var b=Crossings(next,(zs[i]+zs[i+1])*.5);
                Need((a.Count==0)==(b.Count==0),"section appears/disappears outside original Z span");
                if(a.Count==0)continue;
                double delta=Math.Abs(a[a.Count-1]-b[b.Count-1]);maxDelta=Math.Max(maxDelta,delta);samples++;
                Need(delta<.02,"outer/east flight contour changed near Z="+((zs[i]+zs[i+1])*.5));
            }
            var apex=Slice(c.Apex.sharedMesh);var south=Slice(c.South.sharedMesh);
            foreach(var pair in new[]{(cut:apex,p:new Vector2(790,890)),(cut:south,p:new Vector2(920,580))})
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
                {
                    var p=pair.p+new Vector2(x*4,z*4);
                    Need(Contains(next,p.x,p.y)&&Contains(pair.cut,p.x,p.y),"lost real Y78 overlap at "+p);
                }
            Debug.Log($"RIDGE_INTERIOR12A: {samples} east contour interval samples; max delta {maxDelta:F6}; both 9-point joins retained.");
        }
        static (Vector2[] edges,Vector2[] fill) Section(Context c)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(c.Scene,Y,out var e,out var f,out int n)&&n==14&&e.Length>0&&f.Length>0,"14-solid exact Y78 union failed");return(e,f);
        }
        static bool Same(SerializedProperty p,Vector2[] v){if(p==null||p.arraySize!=v.Length)return false;for(int i=0;i<v.Length;i++)if(!p.GetArrayElementAtIndex(i).vector2Value.Equals(v[i]))return false;return true;}
        static void VerifyMap(Context c,(Vector2[] edges,Vector2[] fill) section)
        {
            var map=c.View.GeographyData;var so=new SerializedObject(map);
            Need(!c.Scene.isDirty&&AssetDatabase.GetAssetPath(map)==MapPath&&map.ObstacleCount==14&&map.HasBakedTerrainSection&&map.SectionAltitude==Y&&map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(ScenePath)&&Same(so.FindProperty("terrainEdges"),section.edges)&&Same(so.FindProperty("terrainFill"),section.fill),"saved map differs from exact geometry");
        }
        static void Switch(Context c,Mesh mesh,bool refined)
        {
            Need(mesh,"missing candidate");VerifyMap(c,Section(c));VerifyGeometry(c,mesh);
            byte[] scene=File.ReadAllBytes(ScenePath),map=File.ReadAllBytes(MapPath);
            string backup="Library/TridentElite/RidgeInterior12A/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            try
            {
                c.Filter.sharedMesh=mesh;new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("Layout_12 closed exterior");
                var after=Section(c);Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,after.fill,c.View);
                c.Review.SetLayoutLabel(refined?"M01 / INTERIOR12A + A7 (14 solids)":"M01 / APEX05B A7 Inner Ridges (14 solids)");
                EditorUtility.SetDirty(c.Review);EditorUtility.SetDirty(c.Filter);EditorSceneManager.MarkSceneDirty(c.Scene);
                Need(EditorSceneManager.SaveScene(c.Scene),"scene save failed");MissionAutoMap.Refresh(c.View,true);VerifyMap(c,after);
                Selection.activeGameObject=c.Filter.gameObject;Debug.Log("RIDGE_INTERIOR12A selected "+mesh.name+"; exact map and retained routes checked. Backup: "+backup);
            }
            catch
            {
                File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(MapPath,map);AssetDatabase.ImportAsset(MapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);throw;
            }
        }
        [MenuItem(Menu+"Install")]
        public static void Install()
        {
            var c=Open();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Target);
            if(existing){if(c.Filter.sharedMesh!=existing)Switch(c,existing,true);VerifySaved();return;}
            Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Source&&!Directory.Exists(Art)&&!File.Exists(Art+".meta")&&!Directory.Exists(ExportDir),"partial outputs or wrong source; inspect before retry");
            M01RidgeApex05BAuthoring.VerifySaved();
            var mesh=Build(c,out Data data);bool folder=false,export=false;
            try
            {
                folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeInterior12A"));Need(folder,"cannot create art folder");
                AssetDatabase.CreateAsset(mesh,Target);AssetDatabase.SaveAssetIfDirty(mesh);Directory.CreateDirectory(ExportDir);export=true;File.WriteAllText(Export,JsonUtility.ToJson(data));
                Switch(c,mesh,true);
            }
            catch{if(folder)AssetDatabase.DeleteAsset(Art);if(export)Directory.Delete(ExportDir,true);if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);throw;}
        }
        [MenuItem(Menu+"Original Layout_12")]
        public static void Original(){var c=Open();var m=AssetDatabase.LoadAssetAtPath<Mesh>(Source);if(c.Filter.sharedMesh!=m)Switch(c,m,false);M01RidgeApex05BAuthoring.VerifySaved();}
        [MenuItem(Menu+"Refined Layout_12")]
        public static void Refined(){var c=Open();var m=AssetDatabase.LoadAssetAtPath<Mesh>(Target);Need(m,"install first");if(c.Filter.sharedMesh!=m)Switch(c,m,true);VerifySaved();}
        [MenuItem(Menu+"Verify saved")]
        public static void VerifySaved()
        {
            var c=Open();Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Target,"12A not selected");
            new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("Layout_12 saved closed exterior");VerifyGeometry(c,c.Filter.sharedMesh);
            var section=Section(c);VerifyMap(c,section);Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,section.fill,c.View);
        }
        [MenuItem(Menu+"Capture current Layout_12")]
        public static void Capture()
        {
            var c=Open();string output="Library/TridentElite/RidgeInterior12A/Review_"+c.Filter.sharedMesh.name+"_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(output);
            string[] dirs={ArtCapture.CaptureFit("Layout_12"),ArtCapture.CaptureTop("Layout_12"),ArtCapture.CapturePoint(870,850,1,1600,900,Y),ArtCapture.CapturePoint(965,690,1,1600,900,Y),ArtCapture.CapturePoint(990,580,1,1600,900,Y)};
            string[] names={"01_Fit","02_Top","03_A7_Join","04_Outside","05_Layout13_Join"};
            for(int i=0;i<dirs.Length;i++)File.Copy(Directory.GetFiles(dirs[i],"*.png").Single(),Path.Combine(output,names[i]+".png"));
            Debug.Log("RIDGE_INTERIOR12A CAPTURE: "+Path.GetFullPath(output));
        }
    }
}
