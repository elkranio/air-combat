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
    // One hand-shaped derivative of A5. Same closed shell, not a second rock or a fill plane.
    public static class M01RidgeApex05AAuthoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string MapPath = Base + "Generated/MissionMaps/M01MountainAuthoringSandbox_f5b06ad1.asset";
        const string Source = Base + "Art/Environment/M01RidgeApex04D/A5_LeftRockyShoulder.asset";
        const string SourceJson = "Resources/Blender/M01_RIDGE_APEX04/A5_LeftRockyShoulder_mesh.json";
        const string Art = Base + "Art/Environment/M01RidgeApex05A";
        const string Target = Art + "/A6_InnerPeaks.asset";
        const string ExportDir = "Resources/Blender/M01_RIDGE_APEX05A";
        const string Export = ExportDir + "/A6_InnerPeaks_mesh.json";
        const string Root = "M01 / RIDGE_APEX03";
        const string Menu = "Air Combat/Authoring/Missions/M01 APEX05A Interior/";
        const float Y = 78f;
        const double ProjectedAreaEps = .001; // float32 rounding on nearly vertical buried skirt faces
        [Serializable] sealed class Face { public int a,b,c,slot,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene Scene; public MeshFilter Filter; public TacticalMapView View;
            public M01ChunkLayoutCorrect02Review Review; public BakedGroundSurface Ground;
            public Transform Player; public Camera Camera; public Rect Bounds;
        }
        // Individually placed ridge controls in A5 SOURCE coordinates (x,z,rx,rz,height).
        // Narrower third/fourth masses give a broken southern end instead of an even slab.
        static readonly float[,] Peaks = {
            {578,827,62,54,143}, {655,849,57,58,150},
            {712,810,43,42,119}, {620,791,54,31,104}
        };
        static void Need(bool b,string msg) { if(!b) throw new InvalidOperationException("APEX05A: "+msg); }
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
            Need(path==Source||path==Target,"expected A5 or A6 crown binding");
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
            Need(source&&source.isReadable&&source.subMeshCount==1,"missing A5 native asset");
            d=JsonUtility.FromJson<Data>(File.ReadAllText(SourceJson));
            Need(d!=null&&d.version==1&&d.vertices.Length==3684&&d.faces.Length==7364&&d.rim.Length==216&&d.cornerUV.Length==22092,"unexpected A5 export");
            var old=(Vector3[])d.vertices.Clone(); var flat=source.vertices; var tri=source.triangles;
            Need(flat.Length==22092&&tri.SequenceEqual(Enumerable.Range(0,flat.Length))&&source.uv.SequenceEqual(d.cornerUV),"native A5 topology/UV differs from export");
            var top=new HashSet<int>(); var bottom=new HashSet<int>();
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i]; Need(f.slot==0&&f.label>=0&&f.label<=2,"invalid atlas label");
                Need(flat[3*i].Equals(old[f.a])&&flat[3*i+1].Equals(old[f.b])&&flat[3*i+2].Equals(old[f.c]),"native A5 positions differ at face "+i);
                double a=Area(old[f.a],old[f.b],old[f.c]);
                var set=a>ProjectedAreaEps?top:a< -ProjectedAreaEps?bottom:null;
                if(set!=null){set.Add(f.a);set.Add(f.b);set.Add(f.c);}
            }
            Need(!top.Overlaps(bottom),"source no longer has separate top and bottom surfaces");
            int moved=0,raised=0,painted=0;
            var rim=new HashSet<int>(d.rim);
            for(int i=0;i<old.Length;i++)
            {
                var p=old[i];float x=p.x,z=p.z;
                float south=75f*Smooth((x-505)/70)*Smooth((785-x)/70)*Smooth((980-z)/210);
                float mask=Smooth((x-505)/52)*Smooth((785-x)/52)*Smooth((940-z)/58);
                float h=0;
                for(int k=0;k<Peaks.GetLength(0);k++)
                {
                    float dx=(x-Peaks[k,0])/Peaks[k,2],dz=(z-Peaks[k,1])/Peaks[k,3];
                    h=Mathf.Max(h,Peaks[k,4]*Mathf.Max(0,1-Mathf.Sqrt(dx*dx+dz*dz)*.72f));
                }
                float goal=Mathf.Max(94+10*Mathf.Sin((x-530)*.025f+(z-800)*.033f),h);
                float rise=top.Contains(i)&&!rim.Contains(i)?Mathf.Max(0,goal-p.y)*Smooth((z-770)/26)*mask:0;
                if(south>.0001f)moved++;if(rise>.0001f)raised++;
                d.vertices[i]=new Vector3(x,p.y+rise,z-south);
                Need(d.vertices[i].y<=255f&&d.vertices[i].y>=p.y,"height constraint failed");
                if(x<=505||x>=785||z>=980)Need(d.vertices[i].Equals(p),"outside sculpt domain changed");
            }
            Need(moved>500&&raised>150,"unexpected sculpt selection");
            for(int i=0;i<d.rim.Length;i++)
            {
                var a=d.vertices[d.rim[i]];var b=d.vertices[d.rim[(i+1)%d.rim.Length]];
                Need(a.y==old[d.rim[i]].y,"rim height changed");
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
            Need(painted>100,"no interior grass recolored");
            var mesh=new Mesh{name="A6_InnerPeaks",indexFormat=source.indexFormat,vertices=output,uv=d.cornerUV};
            mesh.triangles=tri;mesh.RecalculateNormals();if(source.tangents.Length==source.vertexCount)mesh.RecalculateTangents();mesh.RecalculateBounds();
            Debug.Log($"APEX05A: {moved} widened vertices, {raised} lifted, {painted} grass faces converted to rock; {mesh.vertexCount/3} triangles, bounds {mesh.bounds}.");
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
            string backup="Library/TridentElite/RidgeApex05A/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            try
            {
                c.Filter.sharedMesh=mesh;new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("A6 closed exterior");
                float down=-c.Camera.transform.forward.y;
                float depth=(c.Camera.transform.position.y-c.Player.position.y-mesh.bounds.max.y+Y-c.Camera.orthographicSize*c.Camera.transform.up.y)/down;
                Need(down>.5f&&depth>c.Camera.nearClipPlane+5,"crest clipping risk");
                var after=Section(c);
                M01RidgeApex02Authoring.ValidateApex03Routes(c.Scene,c.View,c.Player,c.Bounds,before.fill,after.fill);
                Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,after.fill,c.View);
                c.Review.SetLayoutLabel(refined?"M01 / APEX05A A6 Inner Peaks (14 solids)":"M01 / EAST_RIDGE_POLISH01 (14 solids)");
                EditorUtility.SetDirty(c.Review);EditorUtility.SetDirty(c.Filter);EditorSceneManager.MarkSceneDirty(c.Scene);
                Need(EditorSceneManager.SaveScene(c.Scene),"scene save failed");MissionAutoMap.Refresh(c.View,true);VerifyMap(c,after);
                Selection.activeGameObject=c.Filter.gameObject;
                Debug.Log("APEX05A selected "+mesh.name+"; exact map and retained routes checked. Backup: "+backup);
            }
            catch
            {
                File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(MapPath,map);
                AssetDatabase.ImportAsset(MapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);throw;
            }
        }
        [MenuItem(Menu+"Install A6")]
        public static void Install()
        {
            var c=Open();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Target);
            if(existing){if(c.Filter.sharedMesh==existing){VerifySaved();return;}Switch(c,existing,true);return;}
            Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Source&&!Directory.Exists(Art)&&!File.Exists(Art+".meta")&&!Directory.Exists(ExportDir),"partial outputs or wrong source; inspect before retry");
            M01EastRidgePolish01Authoring.VerifySaved();
            var mesh=Build(c,out Data data);bool folder=false,export=false;
            try
            {
                folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeApex05A"));Need(folder,"cannot create art folder");
                AssetDatabase.CreateAsset(mesh,Target);AssetDatabase.SaveAssetIfDirty(mesh);
                Directory.CreateDirectory(ExportDir);export=true;File.WriteAllText(Export,JsonUtility.ToJson(data));
                Switch(c,mesh,true);
            }
            catch
            {
                if(folder)AssetDatabase.DeleteAsset(Art);if(export)Directory.Delete(ExportDir,true);if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);throw;
            }
        }
        [MenuItem(Menu+"Original A5")]
        public static void Original(){var c=Open();var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Source);if(c.Filter.sharedMesh!=mesh)Switch(c,mesh,false);M01EastRidgePolish01Authoring.VerifySaved();}
        [MenuItem(Menu+"Refined A6")]
        public static void Refined(){var c=Open();var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Target);Need(mesh,"install A6 first");if(c.Filter.sharedMesh!=mesh)Switch(c,mesh,true);VerifySaved();}
        [MenuItem(Menu+"Verify saved A6")]
        public static void VerifySaved()
        {
            var c=Open();Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Target,"A6 not selected");
            new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("A6 saved exterior");var section=Section(c);VerifyMap(c,section);
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,section.fill,c.View);
        }
        [MenuItem(Menu+"Capture current crown")]
        public static void Capture()
        {
            var c=Open();string output="Library/TridentElite/RidgeApex05A/Review_"+c.Filter.sharedMesh.name+"_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(output);
            string[] dirs={ArtCapture.CaptureFit(Root),ArtCapture.CaptureTop(Root),ArtCapture.CapturePoint(630,965,1,1600,900,135),ArtCapture.CapturePoint(643,810,1,1600,900,110)};
            string[] names={"01_Fit","02_Top","03_InnerSaddle","04_South"};
            for(int i=0;i<dirs.Length;i++)File.Copy(Directory.GetFiles(dirs[i],"*.png").Single(),Path.Combine(output,names[i]+".png"));
            Debug.Log("APEX05A CAPTURE: "+Path.GetFullPath(output));
        }
    }
}
