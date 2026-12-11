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
    // One closed, additional solid. Do not edit the existing fifteen ridge meshes.
    public static class M01RidgeApexMass01Authoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string RootName = "M01 / RIDGE_APEX_MASS01";
        const string AssetFolder = Base + "Art/Environment/M01RidgeApexMass01";
        const string MeshPath = AssetFolder + "/ApexMass.asset";
        const string ExportFolder = "Resources/Blender/M01_RIDGE_APEX_MASS01";
        const string ExportPath = ExportFolder + "/ApexMass_mesh.json";
        const string ShapePath = "Tools/Geometry/M01ApexMass01/shape.json";
        const string AtlasSource = "Resources/Blender/M01_RIDGE_APEX01/Layout_11_mesh.json";
        const string Menu = "Air Combat/Authoring/Missions/M01 RIDGE_APEX_MASS01/";
        const float FlightY = 78f;

        [Serializable] sealed class Point { public float x,z,fade,height; }
        [Serializable] sealed class Shape { public Point[] points; public int[] triangles,rim; }
        [Serializable] sealed class Face { public int a,b,c,slot,parent,label; }
        [Serializable] sealed class Data { public int version=1; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene scene;
            public GameObject ridge, mass;
            public TacticalMapView view;
            public M01ChunkLayoutCorrect02Review review;
            public MeshRenderer[] renderers;
            public Material[] atlas;
            public MissionGroundSurface ground;
            public Transform player;
            public Rect bounds;
            public string mapPath,guid;
        }
        static void Need(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException("RIDGE_APEX_MASS01: "+message);
        }
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<T>(false)).Where(x=>x&&x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        static Context Open()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"exit Play Mode; finish imports/compilation");
            var s=SceneManager.GetActiveScene();
            Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==ScenePath,"open one clean saved M01MountainAuthoringSandbox");
            var roots=s.GetRootGameObjects();var ridge=roots.SingleOrDefault(r=>r.name=="M01 / RIDGE_LAYOUT_CORRECT02");
            var mass=roots.SingleOrDefault(r=>r.name==RootName);
            Need(ridge&&ridge.activeInHierarchy&&ridge.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"missing current ridge");
            var obstacles=Active<RadarTerrainObstacle>(s);
            int expected=mass&&mass.activeInHierarchy?16:15;
            Need(obstacles.Length==expected&&obstacles.Count(o=>o.transform.IsChildOf(ridge.transform))==15,"unexpected active ridge obstacle count");
            var sourceRenderers=ridge.GetComponentsInChildren<MeshRenderer>(false);
            Need(sourceRenderers.Length==15,"expected fifteen original ridge renderers");
            var review=ridge.GetComponent<M01ChunkLayoutCorrect02Review>();Need(review&&review.enabled,"missing existing review");
            var mats=Enumerable.Range(0,3).Select(i=>AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Environment/M01MountainChunk02E/Faces_"+"ABC"[i]+".mat")).ToArray();
            Need(mats.All(m=>m),"missing approved ridge atlas");
            var view=Active<TacticalMapView>(s).Single();var map=view.GeographyData;
            var guid=AssetDatabase.AssetPathToGUID(s.path);var mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&!string.IsNullOrEmpty(guid)&&map.SourceSceneGuid==guid&&map.ObstacleCount==expected&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"missing or stale isolated map");
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            var bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds;
            var ground=Active<MissionGroundSurface>(s).Single();Need(player&&ground&&ground.Data&&ground.Data.IsValid,"missing player/F ground");
            Need(Mathf.Abs(bounds.xMin+1100)<.01f&&Mathf.Abs(bounds.xMax-2200)<.01f&&Mathf.Abs(bounds.yMin+1400)<.01f&&Mathf.Abs(bounds.yMax-2550)<.01f,"unexpected operation bounds");
            return new Context{scene=s,ridge=ridge,mass=mass,view=view,review=review,renderers=sourceRenderers,atlas=mats,ground=ground,player=player,bounds=bounds,mapPath=mapPath,guid=guid};
        }
        static float Ground(Context c,float x,float z)
        {
            Need(c.ground.Data.TrySample(new Vector3(x,0,z),out float h,out _,out _),"F ground sample missing at "+x+","+z);
            Need(h<70,"unexpected high F ground");return h;
        }
        static Mesh Build(Context c,out Data d)
        {
            var shape=JsonUtility.FromJson<Shape>(File.ReadAllText(ShapePath));
            Need(shape!=null&&shape.points!=null&&shape.points.Length>300&&shape.triangles!=null&&shape.triangles.Length%3==0&&shape.rim!=null&&shape.rim.Length>20,"invalid authored shape");
            var atlas=JsonUtility.FromJson<Data>(File.ReadAllText(AtlasSource));
            var atlasMesh=c.ridge.transform.Find("Layout_11").GetComponent<MeshFilter>().sharedMesh;
            Need(atlas!=null&&atlas.faces!=null&&atlas.cornerUV!=null&&atlas.cornerUV.Length==atlas.faces.Length*3&&atlasMesh&&atlasMesh.uv.SequenceEqual(atlas.cornerUV),"Layout_11 atlas/export mismatch");
            var pools=Enumerable.Range(0,3).Select(label=>Enumerable.Range(0,atlas.faces.Length).Where(i=>atlas.faces[i].label==label).ToArray()).ToArray();
            Need(pools.All(p=>p.Length>0),"atlas label missing");
            int n=shape.points.Length,r=shape.rim.Length;
            var verts=new List<Vector3>(n+r+1);float minGround=float.PositiveInfinity;
            foreach(var p in shape.points)
            {
                Need(p.x>=449&&p.x<=826&&p.z>=799&&p.z<=1230&&p.fade>=0&&p.fade<=1,"shape escaped approved crown envelope");
                float g=Ground(c,p.x,p.z);minGround=Mathf.Min(minGround,g);
                verts.Add(new Vector3(p.x,Mathf.Lerp(g-12f,p.height,p.fade),p.z));
            }
            float bottom=minGround-40;var center=Vector3.zero;
            for(int i=0;i<r;i++)
            {
                int k=shape.rim[i];Need(k>=0&&k<n&&shape.points[k].fade<.00001f,"invalid buried rim");
                var p=verts[k];center+=p;verts.Add(new Vector3(p.x,bottom,p.z));
                var q=verts[shape.rim[(i+1)%r]];
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(q.x,q.z))/3f));
                for(int j=0;j<=steps;j++){var a=Vector3.Lerp(p,q,j/(float)steps);Need(a.y<Ground(c,a.x,a.z)-2,"exposed upper rim at "+a);}
            }
            center/=r;center.y=bottom;verts.Add(center);
            var faces=new List<Face>();var uvs=new List<Vector2>();
            void Add(int a,int b,int e,int label)
            {
                Need(a>=0&&a<verts.Count&&b>=0&&b<verts.Count&&e>=0&&e<verts.Count,"bad triangle index");
                var normal=Vector3.Cross(verts[b]-verts[a],verts[e]-verts[a]);Need(normal.sqrMagnitude>1e-8f,"degenerate triangle");
                int i=faces.Count;faces.Add(new Face{a=a,b=b,c=e,slot=0,parent=i,label=label});
                // Reuse actual face-atlas UV islands of the accepted mountain, not a new palette.
                var pool=pools[label];int pick=(int)(((uint)i*2654435761u+167u)%(uint)pool.Length);
                int uv=pool[pick]*3;uvs.Add(atlas.cornerUV[uv]);uvs.Add(atlas.cornerUV[uv+1]);uvs.Add(atlas.cornerUV[uv+2]);
            }
            for(int i=0;i<shape.triangles.Length;i+=3)
            {
                int a=shape.triangles[i],b=shape.triangles[i+1],e=shape.triangles[i+2];
                var p=(verts[a]+verts[b]+verts[e])/3;
                var normal=Vector3.Cross(verts[b]-verts[a],verts[e]-verts[a]).normalized;
                Need(normal.y>0,"top is not an oriented height field");
                float snow=181+7*Mathf.Sin(p.x*.035f+p.z*.016f);
                int label=p.y>snow&&normal.y>.22f?2:p.y>60||(p.y>39&&normal.y<.56f)?1:0;
                Add(a,b,e,label);
            }
            for(int i=0;i<r;i++)
            {
                int j=(i+1)%r,a=shape.rim[i],b=shape.rim[j];
                Add(a,b,n+j,0);Add(a,n+j,n+i,0);Add(n+i,n+j,n+r,0);
            }
            d=new Data{vertices=verts.ToArray(),faces=faces.ToArray(),cornerUV=uvs.ToArray(),rim=Enumerable.Range(n,r).ToArray()};
            var flat=new Vector3[faces.Count*3];var indices=new int[flat.Length];
            for(int i=0;i<faces.Count;i++){var f=faces[i];flat[i*3]=verts[f.a];flat[i*3+1]=verts[f.b];flat[i*3+2]=verts[f.c];}
            for(int i=0;i<indices.Length;i++)indices[i]=i;
            var m=new Mesh{name="ApexMass01"};m.vertices=flat;m.uv=d.cornerUV;m.triangles=indices;m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            Debug.Log($"RIDGE_APEX_MASS01: {faces.Count} triangles; maximum Y{m.bounds.max.y:F1}; actual buried base Y{bottom:F1}.");return m;
        }
        static Vector2[] Section(Context c,int count)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(c.scene,FlightY,out var edges,out var fill,out int n)&&n==count&&edges.Length>0&&fill.Length>0&&fill.Length%3==0,"Y78 union bake failed for "+count+" solids");return fill;
        }
        static float Cross(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
        static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 d)
        {
            float u=Cross(a,b,p),v=Cross(b,d,p),w=Cross(d,a,p);return (u>=-.001f&&v>=-.001f&&w>=-.001f)||(u<=.001f&&v<=.001f&&w<=.001f);
        }
        // Sample actual baked geometry. Verify monotonic section and that no cell reachable
        // from the runway is lost. This is deliberately stricter than checking target points.
        sealed class Grid
        {
            const float Step=10f;readonly Rect b;readonly int nx,nz;
            public readonly bool[] raw;
            public Grid(Rect bounds,Vector2[] fill)
            {
                b=bounds;nx=Mathf.FloorToInt(b.width/Step);nz=Mathf.FloorToInt(b.height/Step);raw=new bool[nx*nz];
                for(int i=0;i<fill.Length;i+=3)
                {
                    var a=fill[i];var c=fill[i+1];var d=fill[i+2];
                    if(Mathf.Abs(Cross(a,c,d))<1e-5f)continue;
                    int x0=Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x,c.x,d.x)-b.xMin)/Step),0,nx-1),x1=Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.x,c.x,d.x)-b.xMin)/Step),0,nx-1);
                    int z0=Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.y,c.y,d.y)-b.yMin)/Step),0,nz-1),z1=Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.y,c.y,d.y)-b.yMin)/Step),0,nz-1);
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)if(Inside(Point(z*nx+x),a,c,d))raw[z*nx+x]=true;
                }
            }
            public Vector2 Point(int k)=>new Vector2(b.xMin+(k%nx+.5f)*Step,b.yMin+(k/nx+.5f)*Step);
            public int Index(Vector2 p)
            {
                if(!b.Contains(p))return -1;int x=Mathf.FloorToInt((p.x-b.xMin)/Step),z=Mathf.FloorToInt((p.y-b.yMin)/Step);return x>=0&&x<nx&&z>=0&&z<nz?z*nx+x:-1;
            }
            public bool[] Flood(Vector2 start,int buffer)
            {
                var blocked=(bool[])raw.Clone();
                if(buffer>0)for(int k=0;k<raw.Length;k++)if(raw[k])
                {int x=k%nx,z=k/nx;for(int dz=-buffer;dz<=buffer;dz++)for(int dx=-buffer;dx<=buffer;dx++)if(x+dx>=0&&x+dx<nx&&z+dz>=0&&z+dz<nz)blocked[(z+dz)*nx+x+dx]=true;}
                var seen=new bool[raw.Length];var q=new Queue<int>();int seed=Index(start);
                Need(seed>=0&&!blocked[seed],"runway is blocked in route check");seen[seed]=true;q.Enqueue(seed);
                void Visit(int k){if(!blocked[k]&&!seen[k]){seen[k]=true;q.Enqueue(k);}}
                while(q.Count>0){int k=q.Dequeue(),x=k%nx,z=k/nx;if(x>0)Visit(k-1);if(x<nx-1)Visit(k+1);if(z>0)Visit(k-nx);if(z<nz-1)Visit(k+nx);}
                return seen;
            }
        }
        static void CheckExpansion(Context c,Vector2[] before,Vector2[] after)
        {
            var a=new Grid(c.bounds,before);var b=new Grid(c.bounds,after);int added=0,removed=0;
            for(int i=0;i<a.raw.Length;i++)
            {
                if(a.raw[i]&&!b.raw[i])removed++;
                if(!a.raw[i]&&b.raw[i]){added++;var p=a.Point(i);Need(p.x>=449&&p.x<=826&&p.y>=799&&p.y<=1230,"new blockage outside crown envelope "+p);}
            }
            Need(removed==0&&added>100,"unexpected section delta: removed="+removed+" added="+added);
            var start=new Vector2(c.player.position.x,c.player.position.z);
            foreach(int buffer in new[]{0,2})
            {
                var old=a.Flood(start,buffer);var next=b.Flood(start,buffer);int lost=0;
                for(int i=0;i<old.Length;i++)if(old[i]&&!next[i])lost++;
                Need(lost==0,"new massif removes "+lost+" runway-reachable cells (buffer "+buffer+")");
            }
            foreach(var p in new[]{new Vector2(600,-900),new Vector2(700,-450),new Vector2(650,0),new Vector2(670,500),new Vector2(640,1500),new Vector2(640,2100)})
                Need(!b.raw[b.Index(p)],"valley/north passage blocked near "+p);
            Debug.Log("RIDGE_APEX_MASS01: "+added+" newly blocked interior samples, zero lost runway-reachable cells (10u grid, no buffer and 20u buffer).");
        }
        static void ConfigureReview(Context c,bool on)
        {
            var list=c.renderers.ToList();if(on)list.Add(c.mass.GetComponent<MeshRenderer>());
            c.review.Configure(list.ToArray(),c.atlas);EditorUtility.SetDirty(c.review);
        }
        static void SaveAndBake(Context c,int count)
        {
            EditorSceneManager.MarkSceneDirty(c.scene);Need(EditorSceneManager.SaveScene(c.scene),"scene save failed");
            MissionAutoMap.Refresh(c.view,true);var map=c.view.GeographyData;
            Need(map&&map.SourceSceneGuid==c.guid&&map.ObstacleCount==count&&map.HasBakedTerrainSection&&AssetDatabase.GetAssetPath(map)==c.mapPath,"isolated map rebake failed");
            if(c.scene.isDirty){Need(EditorSceneManager.SaveScene(c.scene),"map binding save failed");MissionAutoMap.Refresh(c.view,true);}
        }
        static string Backup(Context c,out byte[] scene,out byte[] map)
        {
            scene=File.ReadAllBytes(ScenePath);map=File.ReadAllBytes(c.mapPath);
            string folder="Library/TridentElite/RidgeApexMass01/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(folder,"OriginalMap.asset"),map);return folder;
        }
        static void Restore(Context c,byte[] scene,byte[] map)
        {
            File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(c.mapPath,map);AssetDatabase.ImportAsset(c.mapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        }
        [MenuItem(Menu+"Install")]
        public static void Install()
        {
            var c=Open();if(c.mass){Select(true);return;}
            Need(!AssetDatabase.IsValidFolder(AssetFolder)&&!File.Exists(AssetFolder+".meta")&&!Directory.Exists(ExportFolder),"partial outputs exist; inspect before retry");
            var before=Section(c,15);var backup=Backup(c,out var scene,out var map);Mesh mesh=null;bool folder=false;
            try
            {
                mesh=Build(c,out var data);c.mass=new GameObject(RootName);
                var mf=c.mass.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
                var mr=c.mass.AddComponent<MeshRenderer>();mr.sharedMaterial=c.atlas[2];mr.receiveShadows=true;
                c.mass.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(mf,c.mass.transform).Validate("ApexMass01 closed exterior");
                CheckExpansion(c,before,Section(c,16));
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeApexMass01")),"could not create asset folder");folder=true;
                AssetDatabase.CreateAsset(mesh,MeshPath);AssetDatabase.SaveAssetIfDirty(mesh);Directory.CreateDirectory(ExportFolder);File.WriteAllText(ExportPath,JsonUtility.ToJson(data));
                ConfigureReview(c,true);SaveAndBake(c,16);Selection.activeGameObject=c.mass;
                Debug.Log("RIDGE_APEX_MASS01 INSTALLED. Existing 15 meshes unchanged. Backup: "+backup);
            }
            catch
            {
                Restore(c,scene,map);if(folder){AssetDatabase.DeleteAsset(AssetFolder);if(Directory.Exists(ExportFolder))Directory.Delete(ExportFolder,true);}
                if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);throw;
            }
        }
        [MenuItem(Menu+"Show massif")]public static void Show()=>Select(true);
        [MenuItem(Menu+"Hide massif")]public static void Hide()=>Select(false);
        public static void Select(bool on)
        {
            var c=Open();Need(c.mass&&AssetDatabase.GetAssetPath(c.mass.GetComponent<MeshFilter>().sharedMesh)==MeshPath,"install massif first");
            if(c.mass.activeSelf==on){Debug.Log("RIDGE_APEX_MASS01 already "+(on?"ON":"OFF"));return;}
            var before=Section(c,on?15:16);var backup=Backup(c,out var scene,out var map);
            try
            {
                c.mass.SetActive(on);var after=Section(c,on?16:15);if(on)CheckExpansion(c,before,after);else CheckExpansion(c,after,before);
                ConfigureReview(c,on);SaveAndBake(c,on?16:15);Debug.Log("RIDGE_APEX_MASS01 "+(on?"ON":"OFF")+". Backup: "+backup);
            }
            catch{Restore(c,scene,map);throw;}
        }
        public static void Capture()
        {
            ArtCapture.CapturePoint(635,1015,1f,1600,900,130f);
            ArtCapture.CapturePoint(640,1115,1f,1600,900,130f);
            ArtCapture.CapturePoint(640,920,1f,1600,900,130f);
            ArtCapture.CaptureOverview(400,760,880,1320,1600,1200);
        }
    }
}
