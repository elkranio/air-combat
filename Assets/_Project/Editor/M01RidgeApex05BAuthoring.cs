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
    // A7: local vertical sculpt of the accepted A6 topology. No added solid or XZ warp.
    public static class M01RidgeApex05BAuthoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string MapPath = Base + "Generated/MissionMaps/M01MountainAuthoringSandbox_f5b06ad1.asset";
        const string Source = Base + "Art/Environment/M01RidgeApex05A/A6_InnerPeaks.asset";
        const string SourceJson = "Resources/Blender/M01_RIDGE_APEX05A/A6_InnerPeaks_mesh.json";
        const string Art = Base + "Art/Environment/M01RidgeApex05B";
        const string Target = Art + "/A7_InnerRidges.asset";
        const string ExportDir = "Resources/Blender/M01_RIDGE_APEX05B";
        const string Export = ExportDir + "/A7_InnerRidges_mesh.json";
        const string Root = "M01 / RIDGE_APEX03";
        const string Menu = "Air Combat/Authoring/Missions/M01 APEX05B Interior/";
        const float Y = 78f;
        const double ProjectedAreaEps = .002; // float32 rounding on nearly vertical buried skirt faces
        [Serializable] sealed class Face { public int a,b,c,slot,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene Scene; public MeshFilter Filter; public TacticalMapView View;
            public M01ChunkLayoutCorrect02Review Review; public BakedGroundSurface Ground;
            public Transform Player; public Camera Camera; public Rect Bounds;
        }
        // A6 world coordinates: x,z, ellipse radii, angle (degrees), relief.
        // Two primary peaks, one subordinate south spur, one diagonal connecting
        // ridge and an asymmetric small shoulder. Separate negative saddle fields.
        static readonly float[,] Peaks = {
            {575,765,48,57,-22,46}, {650,790,46,74,25,57},
            {708,764,39,49,-18,45}, {621,864,38,92,32,42}, {684,848,31,43,-30,26}
        };
        static readonly float[,] Saddles = {
            {611,782,30,63,-12,32}, {682,760,25,58,18,27}, {639,888,31,35,-28,17}
        };
        static float Bump(float x,float center,float radius)=>Smooth(1-Mathf.Abs(x-center)/radius);
        static float Relief(float x,float z,float[,] controls)
        {
            float h=0;
            for(int k=0;k<controls.GetLength(0);k++)
            {
                float angle=controls[k,4]*Mathf.Deg2Rad, c=Mathf.Cos(angle), s=Mathf.Sin(angle);
                float dx=x-controls[k,0], dz=z-controls[k,1];
                float u=(dx*c+dz*s)/controls[k,2], v=(-dx*s+dz*c)/controls[k,3];
                h=Mathf.Max(h,controls[k,5]*Mathf.Max(0,1-Mathf.Sqrt(u*u+v*v)));
            }
            return h;
        }
        static void Need(bool b,string msg) { if(!b) throw new InvalidOperationException("APEX05B: "+msg); }
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(x=>x&&x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        static Context Open()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&
                PrefabStageUtility.GetCurrentPrefabStage()==null&&SceneManager.sceneCount==1&&s.isLoaded&&!s.isDirty&&s.path==ScenePath,"open one clean saved mountain sandbox in idle Edit Mode");
            var rocks=Active<RadarTerrainObstacle>(s);
            Need(rocks.Length==14,"expected the restored 14-solid east-polish baseline, not MASSIF_INTERIOR01");
            var f=rocks.Single(r=>r.name==Root).GetComponent<MeshFilter>();
            Need(f&&f.sharedMesh&&f.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"missing identity crown");
            string path=AssetDatabase.GetAssetPath(f.sharedMesh);
            Need(path==Source||path==Target,"expected A6 or A7 crown binding");
            for(int i=12;i<=17;i++)
            {
                var e=rocks.Single(r=>r.name=="Layout_"+i).GetComponent<MeshFilter>();
                Need(e&&AssetDatabase.GetAssetPath(e.sharedMesh)==Base+"Art/Environment/M01EastRidgePolish01/Layout_"+i+".asset","east baseline changed: "+i);
            }
            var view=Active<TacticalMapView>(s).Single();var geo=view.GeographyData;
            Need(geo&&AssetDatabase.GetAssetPath(geo)==MapPath&&geo.SourceSceneGuid==AssetDatabase.AssetPathToGUID(ScenePath)&&geo.ObstacleCount==14&&geo.SectionAltitude==Y&&geo.HasBakedTerrainSection,"missing isolated Y78 map");
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            var ground=Active<MissionGroundSurface>(s).Single().Data;
            var cam=Active<ArcadeCameraFollow>(s).Single().GetComponent<Camera>();
            Need(player&&ground&&ground.IsValid&&cam&&cam.orthographic,"missing camera/player/F ground");
            return new Context{Scene=s,Filter=f,View=view,Player=player,Ground=ground,Camera=cam,Review=Active<M01ChunkLayoutCorrect02Review>(s).Single(),Bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds};
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        static double Area(Vector3 a,Vector3 b,Vector3 c)=>(double)(b.z-a.z)*(c.x-a.x)-(double)(b.x-a.x)*(c.z-a.z);
        static Mesh Build(Context c,out Data d)
        {
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(Source);
            Need(source&&source.isReadable&&source.subMeshCount==1,"missing A6 native asset");
            d=JsonUtility.FromJson<Data>(File.ReadAllText(SourceJson));
            Need(d!=null&&d.version==1&&d.vertices.Length==3684&&d.faces.Length==7364&&d.rim.Length==216&&d.cornerUV.Length==22092,"unexpected A6 export");
            var old=(Vector3[])d.vertices.Clone(); var flat=source.vertices; var tri=source.triangles;
            Need(flat.Length==22092&&tri.SequenceEqual(Enumerable.Range(0,flat.Length))&&source.uv.SequenceEqual(d.cornerUV),"native A6 topology/UV differs from export");
            var top=new HashSet<int>(); var bottom=new HashSet<int>();
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i]; Need(f.slot==0&&f.label>=0&&f.label<=2,"invalid atlas label");
                Need(flat[3*i].Equals(old[f.a])&&flat[3*i+1].Equals(old[f.b])&&flat[3*i+2].Equals(old[f.c]),"native A6 positions differ at face "+i);
                double a=Area(old[f.a],old[f.b],old[f.c]);
                var set=a>ProjectedAreaEps?top:a< -ProjectedAreaEps?bottom:null;
                if(set!=null){set.Add(f.a);set.Add(f.b);set.Add(f.c);}
            }
            // The buried skirt can have almost vertical faces after A6's warp.
            // Never lift a shared top/bottom point or a rim point; only edit Y.
            int raised=0,lowered=0,painted=0;
            var rim=new HashSet<int>(d.rim);
            for(int i=0;i<old.Length;i++)
            {
                var p=old[i];float x=p.x,z=p.z;
                if(!top.Contains(i)||bottom.Contains(i)||rim.Contains(i))continue;
                float mask=Smooth((x-505)/48)*Smooth((785-x)/48)*Smooth((957-z)/32)*Smooth((p.y+18)/55);
                if(mask<=0)continue;
                float y=p.y+(Relief(x,z,Peaks)-Relief(x,z,Saddles))*mask;
                // Three unequal descending spurs, with intervening gullies.
                // Keep the existing buried XZ outline and vary the visible toe
                // slope instead of pushing a non-linear warp through the skirt.
                float rate=2.1f+1.15f*Bump(x,575,34)+.95f*Bump(x,650,32)+.8f*Bump(x,710,29)
                    -.65f*Bump(x,611,24)-.55f*Bump(x,683,23);
                float cap=-18+Mathf.Max(0,z-695)*rate;
                y-=Mathf.Max(0,y-cap)*mask*Smooth((778-z)/43);
                y=Mathf.Max(-18,y);
                if(y>p.y+.0001f)raised++;if(y<p.y-.0001f)lowered++;
                d.vertices[i]=new Vector3(x,y,z);
                Need(y<=255f&&x>505&&x<785&&z<957,"height or domain constraint failed");
            }
            Need(raised>100&&lowered>40,"unexpected local sculpt selection");
            for(int i=0;i<old.Length;i++)
                Need(d.vertices[i].x==old[i].x&&d.vertices[i].z==old[i].z,"XZ footprint changed");
            for(int i=0;i<d.rim.Length;i++)
            {
                var a=d.vertices[d.rim[i]];var b=d.vertices[d.rim[(i+1)%d.rim.Length]];
                Need(a.Equals(old[d.rim[i]]),"buried rim changed");
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/3));
                for(int k=0;k<=steps;k++)
                {
                    var p=Vector3.Lerp(a,b,k/(float)steps);
                    Need(c.Ground.TrySample(p,out float g,out _,out _)&&p.y<g-2,"expanded rim not buried at "+p);
                }
            }
            var output=new Vector3[flat.Length];
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];var a=d.vertices[f.a];var b=d.vertices[f.b];var e=d.vertices[f.c];
                double originalArea=Area(old[f.a],old[f.b],old[f.c]),nextArea=Area(a,b,e);
                Need(Math.Abs(originalArea)<=ProjectedAreaEps||originalArea*nextArea>0,"projected triangle flipped: "+i);
                Need(Vector3.Cross(b-a,e-a).sqrMagnitude>1e-8f,"collapsed triangle: "+i);
                bool changed=!a.Equals(old[f.a])||!b.Equals(old[f.b])||!e.Equals(old[f.c]);
                if(changed&&originalArea>ProjectedAreaEps&&f.label==0)
                {
                    // The atlas uses adjacent grass and rock quadrants. Preserve
                    // the source UV distribution/noise, change just the material cell.
                    f.label=1;painted++;
                    for(int j=0;j<3;j++)d.cornerUV[i*3+j]+=new Vector2(.5f,0);
                }
                float lo=Mathf.Min(a.y,b.y,e.y),hi=Mathf.Max(a.y,b.y,e.y);
                Need(!(lo<=Y+.001f&&hi>=Y)||f.label==1,"Y78 crosses non-rock face: "+i);
                float minX=f.label%2*.5f,minY=f.label==2?0:.5f;
                for(int j=0;j<3;j++){var uv=d.cornerUV[i*3+j];Need(uv.x>minX&&uv.x<minX+.5f&&uv.y>minY&&uv.y<minY+.5f,"atlas UV escaped quadrant");}
                output[i*3]=a;output[i*3+1]=b;output[i*3+2]=e;
            }
            var mesh=new Mesh{name="A7_InnerRidges",indexFormat=source.indexFormat,vertices=output,uv=d.cornerUV};
            mesh.triangles=tri;mesh.RecalculateNormals();if(source.tangents.Length==source.vertexCount)mesh.RecalculateTangents();mesh.RecalculateBounds();
            Debug.Log($"APEX05B: {raised} lifted, {lowered} lowered, {painted} grass faces converted to rock; {mesh.vertexCount/3} triangles, bounds {mesh.bounds}.");
            return mesh;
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
            Need(mesh,"missing crown candidate");
            var before=Section(c);VerifyMap(c,before);
            byte[] scene=File.ReadAllBytes(ScenePath),map=File.ReadAllBytes(MapPath);
            string backup="Library/TridentElite/RidgeApex05B/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            try
            {
                c.Filter.sharedMesh=mesh;new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("A7 closed exterior");
                float down=-c.Camera.transform.forward.y;
                float depth=(c.Camera.transform.position.y-c.Player.position.y-mesh.bounds.max.y+Y-c.Camera.orthographicSize*c.Camera.transform.up.y)/down;
                Need(down>.5f&&depth>c.Camera.nearClipPlane+5,"crest clipping risk");
                var after=Section(c);
                M01RidgeApex02Authoring.ValidateApex03Routes(c.Scene,c.View,c.Player,c.Bounds,before.fill,after.fill);
                Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,after.fill,c.View);
                c.Review.SetLayoutLabel(refined?"M01 / APEX05B A7 Inner Ridges (14 solids)":"M01 / APEX05A A6 Inner Peaks (14 solids)");
                EditorUtility.SetDirty(c.Review);EditorUtility.SetDirty(c.Filter);EditorSceneManager.MarkSceneDirty(c.Scene);
                Need(EditorSceneManager.SaveScene(c.Scene),"scene save failed");MissionAutoMap.Refresh(c.View,true);VerifyMap(c,after);
                Selection.activeGameObject=c.Filter.gameObject;
                Debug.Log("APEX05B selected "+mesh.name+"; exact map and retained routes checked. Backup: "+backup);
            }
            catch
            {
                File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(MapPath,map);
                AssetDatabase.ImportAsset(MapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);throw;
            }
        }
        [MenuItem(Menu+"Install A7")]
        public static void Install()
        {
            var c=Open();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Target);
            if(existing){if(c.Filter.sharedMesh==existing){VerifySaved();return;}Switch(c,existing,true);return;}
            Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Source&&!Directory.Exists(Art)&&!File.Exists(Art+".meta")&&!Directory.Exists(ExportDir),"partial outputs or wrong source; inspect before retry");
            M01RidgeApex05AAuthoring.VerifySaved();
            var mesh=Build(c,out Data data);bool folder=false,export=false;
            try
            {
                folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeApex05B"));Need(folder,"cannot create art folder");
                AssetDatabase.CreateAsset(mesh,Target);AssetDatabase.SaveAssetIfDirty(mesh);
                Directory.CreateDirectory(ExportDir);export=true;File.WriteAllText(Export,JsonUtility.ToJson(data));
                Switch(c,mesh,true);
            }
            catch
            {
                if(folder)AssetDatabase.DeleteAsset(Art);if(export)Directory.Delete(ExportDir,true);if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);throw;
            }
        }
        [MenuItem(Menu+"Original A6")]
        public static void Original(){var c=Open();var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Source);if(c.Filter.sharedMesh!=mesh)Switch(c,mesh,false);M01RidgeApex05AAuthoring.VerifySaved();}
        [MenuItem(Menu+"Refined A7")]
        public static void Refined(){var c=Open();var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Target);Need(mesh,"install A7 first");if(c.Filter.sharedMesh!=mesh)Switch(c,mesh,true);VerifySaved();}
        [MenuItem(Menu+"Verify saved A7")]
        public static void VerifySaved()
        {
            var c=Open();Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Target,"A7 not selected");
            new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("A7 saved exterior");var section=Section(c);VerifyMap(c,section);
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,section.fill,c.View);
        }
        [MenuItem(Menu+"Capture current crown")]
        public static void Capture()
        {
            var c=Open();string output="Library/TridentElite/RidgeApex05B/Review_"+c.Filter.sharedMesh.name+"_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(output);
            string[] dirs={ArtCapture.CaptureFit(Root),ArtCapture.CaptureTop(Root),ArtCapture.CapturePoint(630,965,1,1600,900,135),ArtCapture.CapturePoint(643,810,1,1600,900,110),ArtCapture.CapturePoint(640,760,1,1600,900,115)};
            string[] names={"01_Fit","02_Top","03_InnerSaddle","04_South","05_InnerPeaks"};
            for(int i=0;i<dirs.Length;i++)File.Copy(Directory.GetFiles(dirs[i],"*.png").Single(),Path.Combine(output,names[i]+".png"));
            Debug.Log("APEX05B CAPTURE: "+Path.GetFullPath(output));
        }
    }
}
